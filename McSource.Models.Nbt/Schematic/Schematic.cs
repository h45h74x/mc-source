using System;
using System.Collections.Generic;
using System.Linq;
using McSource.Logging;
using McSource.Models.Nbt.BlockEntities;
using McSource.Models.Nbt.Blocks;
using McSource.Models.Nbt.Blocks.Abstract;
using McSource.Models.Nbt.Enums;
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

    private readonly Region? _region;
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
      _region = region;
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
        Log.Error($"Could not read Schematic '{this.GetType().Name}' from source {nameof(T)}", e);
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
      var max = new Coordinates(width - 1, height - 1, length - 1);
      if (_region != null)
      {
        _origin = new Coordinates(Math.Max(0, _region.Min.X), Math.Max(0, _region.Min.Y), Math.Max(0, _region.Min.Z));
        max = new Coordinates(Math.Min(max.X, _region.Max.X), Math.Min(max.Y, _region.Max.Y), Math.Min(max.Z, _region.Max.Z));
      }

      if (max.X < _origin.X || max.Y < _origin.Y || max.Z < _origin.Z)
      {
        throw new ArgumentException($"No blocks to convert: the size is {width}x{height}x{length}, the region is {_region?.ToString() ?? "not set"}");
      }

      Dimensions = new Dimensions3D(max.X - _origin.X + 1, max.Y - _origin.Y + 1 + Headroom, max.Z - _origin.Z + 1);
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

    private bool TryGroup(SolidBlock block, int x, int y, int z, McDirection3D direction, out BlockGroup? blockGroup)
    {
      var blocks = new List<SolidBlock>();
      switch (direction)
      {
        case McDirection3D.East:
        case McDirection3D.West:
          var tx = x;
          while (this.TryGet(++tx, y, z, out var nextBlock) 
                 && nextBlock.IsUngroupedDrawable<SolidBlock>(out var solidBlock) 
                 && block.Equals(nextBlock))
          {
            blocks.Add(solidBlock);
          }

          break;
        case McDirection3D.North:
        case McDirection3D.South:
          var tz = z;
          while (this.TryGet(x, y, ++tz, out var nextBlock) 
                 && nextBlock.IsUngroupedDrawable<SolidBlock>(out var solidBlock) 
                 && block.Equals(nextBlock))
          {
            blocks.Add(solidBlock);
          }

          break;
        case McDirection3D.Top:
        case McDirection3D.Bottom:
          var ty = y;
          while (this.TryGet(x, ++ty, z, out var nextBlock) 
                 && nextBlock.IsUngroupedDrawable<SolidBlock>(out var solidBlock) 
                 && block.Equals(nextBlock))
          {
            blocks.Add(solidBlock);
          }

          break;
        default:
          throw new ArgumentOutOfRangeException(nameof(direction), direction, null);
      }

      if (!blocks.Any())
      {
        blockGroup = default;
        return false;
      }

      blockGroup = new BlockGroup(direction, block, blocks.ToArray());
      return blockGroup.CanDraw;
    }

    public Map ToModel()
    {
      var map = new Map();
      var solids = new List<Solid>();
      var entities = new List<Entity>();

      // todo inefficient
      // Try to group blocks into BlockGroups
      for (var z = 0; z < Dimensions.DZ; z++)
      for (var x = 0; x < Dimensions.DX; x++)
      for (var y = 0; y < Dimensions.DY; y++)
      {
        if (!TryGet(x, y, z, out var block) || !block.IsUngroupedDrawable<SolidBlock>(out var solidBlock))
        {
          continue;
        }

        if (TryGroup(solidBlock, x, y, z, McDirection3D.Top, out var yGroup) && yGroup != null)
        {
          solids.Add(yGroup.ToModel(map));
          continue;
        }

        if (TryGroup(solidBlock, x, y, z, McDirection3D.East, out var xGroup) && xGroup != null)
        {
          solids.Add(xGroup.ToModel(map));
          continue;
        }

        if (TryGroup(solidBlock, x, y, z, McDirection3D.North, out var zGroup) && zGroup != null)
        {
          solids.Add(zGroup.ToModel(map));
        }
      }

      Log.Info("Solids (grouped):".PadRight(20) + solids.Count.ToString().PadLeft(5));

      var ungroupedCount = 0;
      foreach (var block in Blocks)
      {
        if (!block.IsUngroupedDrawable())
        {
          continue;
        }

        switch (block)
        {
          case SolidBlock solidBlock:
            // Add remaining ungrouped blocks to solids
            ungroupedCount++;
            solids.Add(solidBlock.ToModel(map));
            continue;
          case DetailBlock entityBlock:
            // Add entities to map
            entities.Add(entityBlock.ToModel(map));
            continue;
          default:
            Log.Error($"Failed to add block-type '{block.GetType().Name}' to map");
            break;
        }
      }
      
      Log.Info("Solids (ungrouped):".PadRight(20) + ungroupedCount.ToString().PadLeft(5));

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
      return new Entity(map)
      {
        ClassName = className,
        Properties = properties,
        Origin = ((block + Offset) * size).ToVertex(size / 2, 1, size / 2),
        Editor = Editor.Default(map)
      };
    }

    #endregion
  }
}