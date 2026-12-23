using fNbt;
using fNbt.Tags;

namespace McSource.Tests;

/// <summary>Writes small builds in every supported format. Blocks are addressed in Minecraft order.</summary>
public sealed class SchematicFile
{
  private readonly string[,,] _blocks;

  public SchematicFile(int width, int height, int length)
  {
    _blocks = new string[width, height, length];
  }

  public int Width => _blocks.GetLength(0);
  public int Height => _blocks.GetLength(1);
  public int Length => _blocks.GetLength(2);

  public string this[int x, int y, int z]
  {
    get => _blocks[x, y, z] ?? "minecraft:air";
    set => _blocks[x, y, z] = value;
  }

  public string Save(string path, int version = 3)
  {
    var names = new List<string>();
    var data = new List<byte>();
    for (var y = 0; y < Height; y++)
    for (var z = 0; z < Length; z++)
    for (var x = 0; x < Width; x++)
    {
      if (!names.Contains(this[x, y, z]))
      {
        names.Add(this[x, y, z]);
      }

      data.Add((byte) names.IndexOf(this[x, y, z])); // one VarInt byte is enough below 128 block types
    }

    var palette = new NbtCompound("Palette", names.Select((name, i) => new NbtInt(name, i)));
    var root = new NbtCompound("Schematic")
    {
      new NbtInt("Version", version),
      new NbtShort("Width", (short) Width),
      new NbtShort("Height", (short) Height),
      new NbtShort("Length", (short) Length)
    };

    if (version >= 3)
    {
      root.Add(new NbtCompound("Blocks") { palette, new NbtByteArray("Data", data.ToArray()) });
      root = new NbtCompound("") { root };
    }
    else
    {
      root.Add(palette);
      root.Add(new NbtByteArray("BlockData", data.ToArray()));
      root.Add(new NbtList(version == 2 ? "BlockEntities" : "TileEntities", NbtTagType.Compound));
    }

    new NbtFile(root).SaveToFile(path, NbtCompression.GZip);
    return path;
  }

  /// <summary>Splits the build into two regions along X. The second is stored with a negative size.</summary>
  public string SaveLitematica(string path, int? dataVersion = null)
  {
    var split = Width / 2;
    var regions = new NbtCompound("Regions")
    {
      LitematicaRegion("a", 0, split, 100, split),
      LitematicaRegion("b", split, Width, 100 + Width - 1, -(Width - split))
    };
    var root = new NbtCompound("") { new NbtInt("Version", 6), regions };
    if (dataVersion != null)
    {
      root.Add(new NbtInt("MinecraftDataVersion", dataVersion.Value));
    }

    new NbtFile(root).SaveToFile(path, NbtCompression.GZip);
    return path;
  }

  private NbtCompound LitematicaRegion(string name, int fromX, int toX, int position, int size)
  {
    var names = new List<string>();
    var bits = new List<bool>();
    var indices = new List<int>();
    for (var y = 0; y < Height; y++)
    for (var z = 0; z < Length; z++)
    for (var x = fromX; x < toX; x++)
    {
      if (!names.Contains(this[x, y, z]))
      {
        names.Add(this[x, y, z]);
      }

      indices.Add(names.IndexOf(this[x, y, z]));
    }

    var width = Math.Max(2, (int) Math.Ceiling(Math.Log2(names.Count)));
    foreach (var index in indices)
    {
      for (var bit = 0; bit < width; bit++)
      {
        bits.Add((index >> bit & 1) == 1);
      }
    }

    var data = bits.Chunk(64).Select(word => word.Select((bit, i) => bit ? 1L << i : 0).Aggregate(0L, (a, b) => a | b)).ToArray();
    return new NbtCompound(name)
    {
      Position("Position", position, -5, 7),
      Position("Size", size, Height, Length),
      new NbtList("BlockStatePalette", names.Select(State)),
      new NbtLongArray("BlockStates", data)
    };
  }

  private static NbtCompound Position(string name, int x, int y, int z) =>
    new(name) { new NbtInt("x", x), new NbtInt("y", y), new NbtInt("z", z) };

  /// <summary>A block without its own properties gets one that means nothing</summary>
  private static NbtCompound State(string block)
  {
    var parts = block.TrimEnd(']').Split('[');
    var properties = (parts.Length > 1 ? parts[1] : "some=value").Split(',').Select(p => p.Split('='));
    return new()
    {
      new NbtString("Name", parts[0]),
      new NbtCompound("Properties", properties.Select(p => new NbtString(p[0], p[1])))
    };
  }

  private static readonly Dictionary<string, (byte Id, byte Data)> LegacyIds = new()
  {
    ["minecraft:air"] = (0, 0), ["minecraft:stone"] = (1, 0), ["minecraft:cobblestone"] = (4, 0),
    ["minecraft:oak_planks"] = (5, 0), ["minecraft:oak_slab"] = (126, 0),
    ["minecraft:oak_stairs[facing=east,half=bottom]"] = (53, 0),
    ["minecraft:oak_stairs[facing=west,half=bottom]"] = (53, 1),
    ["minecraft:oak_stairs[facing=south,half=bottom]"] = (53, 2),
    ["minecraft:oak_stairs[facing=north,half=bottom]"] = (53, 3),
    ["minecraft:oak_stairs[facing=east,half=top]"] = (53, 4),
    ["minecraft:oak_stairs[facing=west,half=top]"] = (53, 5),
    ["minecraft:oak_stairs[facing=south,half=top]"] = (53, 6),
    ["minecraft:oak_stairs[facing=north,half=top]"] = (53, 7)
  };

  public string SaveLegacy(string path)
  {
    var blocks = (from y in Enumerable.Range(0, Height) from z in Enumerable.Range(0, Length) from x in Enumerable.Range(0, Width)
      select LegacyIds[this[x, y, z]]).ToArray();
    new NbtFile(new NbtCompound("Schematic")
    {
      new NbtShort("Width", (short) Width),
      new NbtShort("Height", (short) Height),
      new NbtShort("Length", (short) Length),
      new NbtString("Materials", "Alpha"),
      new NbtByteArray("Blocks", blocks.Select(b => b.Id).ToArray()),
      new NbtByteArray("Data", blocks.Select(b => b.Data).ToArray())
    }).SaveToFile(path, NbtCompression.GZip);
    return path;
  }

  /// <summary>
  /// Writes a world folder with the build's lowest corner at the given position, in the layout of a Minecraft version
  /// </summary>
  public string SaveWorld(string path, int version, int originX, int originY, int originZ)
  {
    var folder = Path.Combine(path, version >= 26 ? "dimensions/minecraft/overworld/region" : "region");
    Directory.CreateDirectory(folder);
    File.WriteAllText(Path.Combine(path, "level.dat"), "");

    var chunks = (from x in Enumerable.Range(originX, Width) from z in Enumerable.Range(originZ, Length) select (X: x >> 4, Z: z >> 4)).Distinct();
    foreach (var region in chunks.GroupBy(c => (X: c.X >> 5, Z: c.Z >> 5)))
    {
      using var file = File.Create(Path.Combine(folder, $"r.{region.Key.X}.{region.Key.Z}.mca"));
      file.SetLength(8192);
      foreach (var (x, z) in region)
      {
        var data = new NbtFile(Chunk(x, z)).SaveToBuffer(NbtCompression.ZLib);
        var sector = (int) (file.Length / 4096);
        file.Position = 4 * ((x & 31) + (z & 31) * 32);
        file.Write([(byte) (sector >> 16), (byte) (sector >> 8), (byte) sector, (byte) (data.Length / 4096 + 1)]);
        file.Position = sector * 4096;
        var length = data.Length + 1;
        file.Write([(byte) (length >> 24), (byte) (length >> 16), (byte) (length >> 8), (byte) length, 2]);
        file.Write(data);
        file.SetLength((file.Length + 4095) / 4096 * 4096);
      }
    }

    return path;

    NbtCompound Chunk(int chunkX, int chunkZ)
    {
      var sections = new NbtList(version >= 18 ? "sections" : "Sections", NbtTagType.Compound);
      for (var sectionY = originY >> 4; sectionY <= originY + Height - 1 >> 4; sectionY++)
      {
        var blocks = Enumerable.Range(0, 4096).Select(i =>
        {
          var (x, y, z) = (chunkX * 16 + i % 16 - originX, sectionY * 16 + i / 256 - originY, chunkZ * 16 + i / 16 % 16 - originZ);
          return x >= 0 && y >= 0 && z >= 0 && x < Width && y < Height && z < Length ? this[x, y, z] : "minecraft:air";
        }).ToArray();
        var section = new NbtCompound { new NbtByte("Y", (byte) sectionY) };
        if (version <= 12)
        {
          section.Add(new NbtByteArray("Blocks", blocks.Select(b => LegacyIds[b].Id).ToArray()));
          section.Add(new NbtByteArray("Data", new byte[2048]));
        }
        else
        {
          // 17 or more kinds of blocks need 5 bits each, which do not fit evenly into a long
          var names = Enumerable.Range(0, 16).Select(i => $"minecraft:unused_{i}").Concat(blocks.Distinct()).ToList();
          var palette = new NbtList(version >= 18 ? "palette" : "Palette", names.Select(name => version >= 26 ? State26(name) : State(name)));
          var data = new NbtLongArray(version >= 18 ? "data" : "BlockStates", Pack(blocks.Select(b => names.IndexOf(b)), version <= 15));
          if (version >= 18)
          {
            section.Add(new NbtCompound("block_states") { palette, data });
          }
          else
          {
            section.Add(palette);
            section.Add(data);
          }
        }

        sections.Add(section);
      }

      return version >= 18 ? new NbtCompound("") { sections } : new NbtCompound("") { new NbtCompound("Level") { sections } };
    }

    static long[] Pack(IEnumerable<int> values, bool spans)
    {
      var bits = values.SelectMany(v => Enumerable.Range(0, 5).Select(bit => (v >> bit & 1) == 1));
      var longs = spans ? bits.Chunk(64) : bits.Chunk(60);
      return longs.Select(word => word.Select((bit, i) => bit ? 1L << i : 0).Aggregate(0L, (a, b) => a | b)).ToArray();
    }
  }

  /// <summary>The notations of 26.3: a bare name in a list with other kinds of tags, or renamed tags</summary>
  private static NbtCompound State26(string block) => block == "minecraft:stone"
    ? new() { new NbtString("", block) }
    : new() { new NbtString("id", block), new NbtCompound("properties") { new NbtString("some", "value") } };

  public string SaveStructure(string path, int? dataVersion = null)
  {
    var names = new List<string>();
    var blocks = new NbtList("blocks", NbtTagType.Compound);
    for (var x = 0; x < Width; x++)
    for (var y = 0; y < Height; y++)
    for (var z = 0; z < Length; z++)
    {
      if (!names.Contains(this[x, y, z]))
      {
        names.Add(this[x, y, z]);
      }

      blocks.Add(new NbtCompound
      {
        new NbtInt("state", names.IndexOf(this[x, y, z])),
        new NbtList("pos", new[] { new NbtInt(x), new NbtInt(y), new NbtInt(z) })
      });
    }

    var root = new NbtCompound("")
    {
      new NbtList("size", new[] { new NbtInt(Width), new NbtInt(Height), new NbtInt(Length) }),
      new NbtList("palette", names.Select(State)),
      blocks
    };
    if (dataVersion != null)
    {
      root.Add(new NbtInt("DataVersion", dataVersion.Value));
    }

    new NbtFile(root).SaveToFile(path, NbtCompression.GZip);
    return path;
  }
}
