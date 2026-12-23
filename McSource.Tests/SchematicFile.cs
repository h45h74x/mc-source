using fNbt;
using fNbt.Tags;

namespace McSource.Tests;

/// <summary>Writes small Sponge schematics in each version's layout. Blocks are addressed in Minecraft order.</summary>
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
}
