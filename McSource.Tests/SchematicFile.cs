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
  public string SaveLitematica(string path)
  {
    var split = Width / 2;
    var regions = new NbtCompound("Regions")
    {
      LitematicaRegion("a", 0, split, 100, split),
      LitematicaRegion("b", split, Width, 100 + Width - 1, -(Width - split))
    };
    new NbtFile(new NbtCompound("") { new NbtInt("Version", 6), regions }).SaveToFile(path, NbtCompression.GZip);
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

  private static NbtCompound State(string block) =>
    new() { new NbtString("Name", block), new NbtCompound("Properties") { new NbtString("some", "value") } };

  public string SaveStructure(string path)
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

    new NbtFile(new NbtCompound("")
    {
      new NbtList("size", new[] { new NbtInt(Width), new NbtInt(Height), new NbtInt(Length) }),
      new NbtList("palette", names.Select(State)),
      blocks
    }).SaveToFile(path, NbtCompression.GZip);
    return path;
  }
}
