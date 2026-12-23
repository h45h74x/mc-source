using System;
using System.Collections.Generic;
using System.Linq;
using fNbt;
using fNbt.Tags;
using McSource.Logging;
using McSource.Models.Nbt.BlockEntities;
using McSource.Models.Nbt.Blocks;
using McSource.Models.Nbt.Blocks.Abstract;
using McSource.Models.Nbt.Enums;
using McSource.Models.Nbt.Face;
using McSource.Models.Nbt.Structs;
using McSource.Models.Vmf;
using VmfSharp.Interfaces;

namespace McSource.Models.Nbt.Schematic
{
  /// <summary>
  /// Base class of all input formats. A format calls <see cref="Initialize"/> and then <see cref="Place"/> for each of its blocks.
  /// </summary>
  public abstract class Schematic<T> : ISchematic
  {
    /// <summary>
    /// Layers of air added on top, so that a player fits on the highest block
    /// </summary>
    private const int Headroom = 2;

    // shortcut: every block is an object of about 300 bytes, store palette indices to raise this
    private const int MaxVolume = 32_000_000;

    /// <summary>
    /// Part of the source to load, null for everything
    /// </summary>
    protected Region? Selection { get; }

    private Coordinates _origin;

    public Config.Config Config { get; }
    public Block[,,] Blocks { get; protected set; }
    public Coordinates Offset { get; protected set; }
    public Dimensions3D Dimensions { get; protected set; }

    protected Schematic(Config.Config config)
    {
      Config = config;
      Blocks = new Block[0, 0, 0];
      Dimensions = new Dimensions3D();
      Offset = new Coordinates(0, 0, 0);
    }

    protected Schematic(Config.Config config, T src, Region? region = null) : this(config)
    {
      Selection = region;
      Load(src);
    }


    #region Data Loading

    /// <summary>
    /// Loads the schematic data from the provided source object.
    /// </summary>
    /// <param name="src"></param>
    /// <returns></returns>
    public void Load(T src)
    {
      try
      {
        LoadFromSource(src);
        OnLoaded();
      }
      catch (Exception e)
      {
        Log.Error($"Could not read Schematic '{this.GetType().Name}' ", e);
        throw;
      }
    }

    /// <summary>
    /// Called after the schematic was loaded
    /// </summary>
    public virtual void OnLoaded()
    {
      foreach (var block in Blocks)
      {
        block.Prepare();
      }
    }

    /// <summary>
    /// Load the schematic data from a source object
    /// </summary>
    /// <param name="src"></param>
    /// <returns></returns>
    protected abstract void LoadFromSource(T src);

    /// <summary>
    /// Allocates the blocks for a source of the given size, or for the selected region of it
    /// </summary>
    protected void Initialize(int width, int height, int length)
    {
      Initialize(new Coordinates(0, 0, 0), new Coordinates(width - 1, height - 1, length - 1));
    }

    /// <summary>
    /// Allocates the blocks for a source that spans the given corners, or for the selected region of it
    /// </summary>
    protected void Initialize(Coordinates min, Coordinates max)
    {
      var bounds = new Region(min, max);
      _origin = min;
      if (Selection != null)
      {
        _origin = new Coordinates(Math.Max(min.X, Selection.Min.X), Math.Max(min.Y, Selection.Min.Y), Math.Max(min.Z, Selection.Min.Z));
        max = new Coordinates(Math.Min(max.X, Selection.Max.X), Math.Min(max.Y, Selection.Max.Y), Math.Min(max.Z, Selection.Max.Z));
      }

      if (max.X < _origin.X || max.Y < _origin.Y || max.Z < _origin.Z)
      {
        throw new ArgumentException($"No blocks to convert: the build spans {bounds}, the region is {Selection?.ToString() ?? "not set"}");
      }

      Dimensions = new Dimensions3D(max.X - _origin.X + 1, max.Y - _origin.Y + 1 + Headroom, max.Z - _origin.Z + 1);
      if ((long) Dimensions.DX * Dimensions.DY * Dimensions.DZ > MaxVolume)
      {
        throw new ArgumentException($"The build is too big to convert at once ({Dimensions}). Choose a smaller region.");
      }

      Offset = new Coordinates(-(Dimensions.DX / 2), -(Dimensions.DY / 2), -(Dimensions.DZ / 2));
      Blocks = new Block[Dimensions.DX, Dimensions.DY, Dimensions.DZ];

      var air = new IgnoredBlock(this, new BlockInfo("air"), default);
      for (var x = 0; x < Dimensions.DX; x++)
      for (var y = 0; y < Dimensions.DY; y++)
      for (var z = 0; z < Dimensions.DZ; z++)
      {
        Blocks[x, y, z] = air;
      }
    }

    /// <summary>
    /// Adds a block at its position in the source. Blocks outside the selected region are skipped.
    /// </summary>
    protected void Place(int x, int y, int z, BlockInfo info, BlockEntity? blockEntity = null)
    {
      // Minecraft's Z axis points south, the map's points north
      var coordinates = new Coordinates(x - _origin.X, y - _origin.Y, Dimensions.DZ - 1 - (z - _origin.Z));
      if (!Dimensions.IsInBounds(coordinates) || coordinates.Y >= Dimensions.DY - Headroom)
      {
        return;
      }

      var block = Block.Create(this, info, coordinates, blockEntity);
      if (!(block is IgnoredBlock)) // these share one instance, builds are mostly air
      {
        this.Add(block, coordinates);
      }
    }

    #endregion

    /// <summary>
    /// Gets a tag the format cannot be read without
    /// </summary>
    protected static TTag Require<TTag>(NbtCompound parent, string name) where TTag : NbtTag
    {
      return parent.Get<TTag>(name) ?? throw new ArgumentException($"Not a supported schematic: '{name}' is missing");
    }

    #region Block Array Operations

    public void Add(Block block, int x, int y, int z)
    {
      Blocks[x, y, z] = block;
    }

    public Block Get(int x, int y, int z)
    {
      return Blocks[x, y, z];
    }

    public Block? GetOrDefault(int x, int y, int z)
    {
      return TryGet(x, y, z, out var block) ? block : default;
    }

    public bool TryGet(int x, int y, int z, out Block? block)
    {
      if (Dimensions.IsInBounds(x, y, z))
      {
        block = Get(x, y, z);
        return true;
      }

      block = null;
      return false;
    }

    #endregion

    #region Conversion

    /// <summary>
    /// Creates a skybox around the schematic
    /// </summary>
    /// <param name="map"></param>
    /// <returns></returns>
    private ICollection<Solid> MakeSkyBox(IVmfRoot map)
    {
      return new[]
      {
        // Skybox: South
        new SkyboxBlock(this, new Coordinates(0, 0, -1), new Dimensions3D(Dimensions.DX, Dimensions.DY, 1)).ToModel(map),
        // Skybox: North
        new SkyboxBlock(this, new Coordinates(0, 0, Dimensions.DZ), new Dimensions3D(Dimensions.DX, Dimensions.DY, 1)).ToModel(map),

        // Skybox: West
        new SkyboxBlock(this, new Coordinates(-1, 0, 0), new Dimensions3D(1, Dimensions.DY, Dimensions.DZ)).ToModel(map),
        // Skybox: East
        new SkyboxBlock(this, new Coordinates(Dimensions.DX, 0, 0), new Dimensions3D(1, Dimensions.DY, Dimensions.DZ)).ToModel(map),

        // Skybox: Top
        new SkyboxBlock(this, new Coordinates(0, Dimensions.DY, 0), new Dimensions3D(Dimensions.DX, 1, Dimensions.DZ)).ToModel(map), // Top
        // Skybox: Bottom
        new SkyboxBlock(this, new Coordinates(0, -1, 0), new Dimensions3D(Dimensions.DX, 1, Dimensions.DZ)).ToModel(map),
      };
    }

    /// <summary>
    /// Merges a block with its neighbors into the box that covers the most visible blocks
    /// </summary>
    private BlockGroup Group(SolidBlock start)
    {
      var best = new[] {1, 1, 1};
      var bestVisible = 0;
      foreach (var axes in Box.AxisOrders)
      {
        var size = new[] {1, 1, 1};
        foreach (var axis in axes)
        {
          while (CanGrow(start, size, axis))
          {
            size[axis]++;
          }
        }

        var visible = GetBlocks(start.Coordinates, size).Count(block => block!.CanDraw);
        if (visible > bestVisible)
        {
          best = size;
          bestVisible = visible;
        }
      }

      return new BlockGroup(start, new Dimensions3D(best[0], best[1], best[2]), GetBlocks(start.Coordinates, best)!);
    }

    /// <summary>
    /// Whether every block in the next layer along the axis is equal, or hidden so that its look does not matter
    /// </summary>
    private bool CanGrow(SolidBlock start, int[] size, int axis)
    {
      var from = start.Coordinates;
      var layer = (int[]) size.Clone();
      layer[axis] = 1;
      switch (axis)
      {
        case 0:
          from.X += size[axis];
          break;
        case 1:
          from.Y += size[axis];
          break;
        default:
          from.Z += size[axis];
          break;
      }

      return GetBlocks(from, layer).All(block =>
        block is SolidBlock {ParentBlockGroup: null} && (!block.CanDraw || block.Equals(start)));
    }

    /// <summary>
    /// All blocks in a box, null for those outside the map
    /// </summary>
    private IEnumerable<Block?> GetBlocks(Coordinates from, int[] size)
    {
      for (var x = from.X; x < from.X + size[0]; x++)
      for (var y = from.Y; y < from.Y + size[1]; y++)
      for (var z = from.Z; z < from.Z + size[2]; z++)
      {
        yield return GetOrDefault(x, y, z);
      }
    }

    public Map ToModel()
    {
      var map = new Map();
      var solids = new List<Solid>();
      var entities = new List<Entity>();
      var details = new List<DetailBlock>();

      foreach (var block in Blocks)
      {
        if (!block.IsUngroupedDrawable())
        {
          continue;
        }

        switch (block)
        {
          case SolidBlock solidBlock:
            solids.Add(Group(solidBlock).ToModel(map));
            break;
          case DetailBlock detailBlock:
            details.Add(detailBlock);
            break;
          default:
            Log.Error($"Failed to add block-type '{block.GetType().Name}' to map");
            break;
        }
      }

      entities.AddRange(MakeDetails(map, details));
      Log.Info("Solids (blocks):".PadRight(20) + solids.Count.ToString().PadLeft(5));
      Log.Info("Brushes (details):".PadRight(20) + entities.Count.ToString().PadLeft(5));

      // Surround with skybox
      var solidsSkyBox = MakeSkyBox(map);
      solids.AddRange(solidsSkyBox);
      Log.Info("Solids (skybox):".PadRight(20) + solidsSkyBox.Count.ToString().PadLeft(5));
      
      Log.Info("Solids (total):".PadRight(20) + solids.Count.ToString().PadLeft(5));

      var spawn = FindSpawn();
      entities.Add(PointEntity(map, "info_player_start", spawn, new Dictionary<string, string> {["angles"] = "0 0 0"}));
      entities.Add(PointEntity(map, "light_environment", spawn.MoveY(1), new Dictionary<string, string>
      {
        ["angles"] = "-50 35 0",
        ["pitch"] = "-50",
        ["_light"] = "255 250 235 300",
        ["_ambient"] = "190 205 230 120"
      }));
      Log.Info("Entities (total):".PadRight(20) + entities.Count.ToString().PadLeft(5));

      // Assign to world and return map
      map.Entities = entities;
      map.World = new World(map, solids);
      return map;
    }

    /// <summary>
    /// Merges the boxes of detail blocks with equal textures, one func_detail per box
    /// </summary>
    private IEnumerable<Entity> MakeDetails(IVmfRoot map, IEnumerable<DetailBlock> blocks)
    {
      var looks = blocks
        .Select(block => (block, materials: block.GetMaterials()))
        .GroupBy(b => string.Join("\n", b.materials));

      foreach (var look in looks)
      {
        var materials = look.First().materials;
        var boxes = look.SelectMany(b => b.block.GetBoxes().Select(box => box.Move(b.block.Coordinates * Common.Constants.BlockSize)));
        foreach (var box in Box.Merge(boxes.ToList()))
        {
          var entity = new Entity(map, "func_detail");
          entity.Solid = SolidFace.ToSolid(entity, box, Offset, materials);
          yield return entity;
        }
      }
    }

    /// <summary>
    /// Finds the highest free spot on top of a block, as close to the center as possible
    /// </summary>
    private Coordinates FindSpawn()
    {
      var columns =
        from x in Enumerable.Range(0, Dimensions.DX)
        from z in Enumerable.Range(0, Dimensions.DZ)
        orderby Math.Pow(x - Dimensions.DX / 2, 2) + Math.Pow(z - Dimensions.DZ / 2, 2)
        select (x, z);

      foreach (var (x, z) in columns)
      {
        for (var y = Dimensions.DY - Headroom; y > 0; y--)
        {
          if (IsFree(x, y, z) && IsFree(x, y + 1, z) && !IsFree(x, y - 1, z))
          {
            return new Coordinates(x, y, z);
          }
        }
      }

      return new Coordinates(Dimensions.DX / 2, 0, Dimensions.DZ / 2);
    }

    private bool IsFree(int x, int y, int z) => Get(x, y, z) is IgnoredBlock;

    private Entity PointEntity(IVmfRoot map, string className, Coordinates block, IDictionary<string, string> properties)
    {
      const int size = Common.Constants.BlockSize;
      return new Entity(map, className)
      {
        Properties = properties,
        Origin = ((block + Offset) * size).ToVertex(size / 2, 1, size / 2)
      };
    }

    #endregion
  }
}