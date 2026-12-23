using System.Collections.Generic;
using System.IO;
using System.Linq;
using McSource.Models.Nbt.Structs;

namespace McSource.Models.Nbt.Schematic
{
  /// <summary>
  /// Translates the numeric block ids and the block names from before Minecraft 1.13
  /// </summary>
  internal static class LegacyBlocks
  {
    private static readonly Dictionary<int, BlockInfo> Blocks = new Dictionary<int, BlockInfo>();

    /// <summary>Old name to the states it can mean, each with the properties it needs for that</summary>
    private static readonly Dictionary<string, List<(BlockInfo Old, BlockInfo Block)>> Names =
      new Dictionary<string, List<(BlockInfo, BlockInfo)>>();

    static LegacyBlocks() => Load();

    /// <param name="ids">Lower 8 bits of the ids</param>
    /// <param name="highBits">Upper 4 bits of the ids, two per byte. Only present with modded blocks.</param>
    public static BlockInfo Get(byte[] ids, byte[]? highBits, int index, int data)
    {
      var id = ids[index] | (highBits == null ? 0 : GetNibble(highBits, index) << 8);
      return Blocks.TryGetValue(id << 4 | data & 15, out var block) || Blocks.TryGetValue(id << 4, out block)
        ? block
        : new BlockInfo("legacy", id.ToString());
    }

    /// <returns>What a named state from before 1.13 is called since then, null if it kept its name</returns>
    public static BlockInfo? Find(string name, IDictionary<string, string> properties) =>
      Names.TryGetValue(name, out var states)
        ? states
          .Where(s => s.Old.Properties.All(p => properties.TryGetValue(p.Name, out var value) ? value == p.Value : p.Value.Length == 0))
          .OrderByDescending(s => s.Old.Properties.Count)
          .Select(s => s.Block)
          .FirstOrDefault()
        : null;

    public static int GetNibble(byte[] data, int index) => data[index / 2] >> index % 2 * 4 & 15;

    private static void Load()
    {
      using var reader = new StreamReader(typeof(LegacyBlocks).Assembly.GetManifestResourceStream("legacy-blocks.txt")!);
      while (reader.ReadLine() is { } line)
      {
        if (line.StartsWith("#"))
        {
          continue;
        }

        var parts = line.Split(' ');
        var id = parts[0].Split(':');
        var block = BlockInfo.FromString(parts[1]);
        Blocks[int.Parse(id[0]) << 4 | int.Parse(id[1])] = block;
        foreach (var old in parts.Skip(2).Select(BlockInfo.FromString))
        {
          if (!Names.TryGetValue(old.Id, out var states))
          {
            Names[old.Id] = states = new List<(BlockInfo, BlockInfo)>();
          }

          states.Add((old, block));
        }
      }
    }
  }
}
