using System.Collections.Generic;
using System.IO;
using McSource.Models.Nbt.Structs;

namespace McSource.Models.Nbt.Schematic
{
  /// <summary>
  /// Translates the numeric block ids from before Minecraft 1.13
  /// </summary>
  internal static class LegacyBlocks
  {
    private static readonly Dictionary<int, BlockInfo> Blocks = Load();

    /// <param name="ids">Lower 8 bits of the ids</param>
    /// <param name="highBits">Upper 4 bits of the ids, two per byte. Only present with modded blocks.</param>
    public static BlockInfo Get(byte[] ids, byte[]? highBits, int index, int data)
    {
      var id = ids[index] | (highBits == null ? 0 : GetNibble(highBits, index) << 8);
      return Blocks.TryGetValue(id << 4 | data & 15, out var block) || Blocks.TryGetValue(id << 4, out block)
        ? block
        : new BlockInfo("legacy", id.ToString());
    }

    public static int GetNibble(byte[] data, int index) => data[index / 2] >> index % 2 * 4 & 15;

    private static Dictionary<int, BlockInfo> Load()
    {
      var blocks = new Dictionary<int, BlockInfo>();
      using var reader = new StreamReader(typeof(LegacyBlocks).Assembly.GetManifestResourceStream("legacy-blocks.txt")!);
      while (reader.ReadLine() is { } line)
      {
        if (line.StartsWith("#"))
        {
          continue;
        }

        var parts = line.Split(' ');
        var id = parts[0].Split(':');
        blocks[int.Parse(id[0]) << 4 | int.Parse(id[1])] = BlockInfo.FromString(parts[1]);
      }

      return blocks;
    }
  }
}
