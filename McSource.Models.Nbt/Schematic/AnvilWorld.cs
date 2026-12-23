using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using fNbt;
using fNbt.Tags;
using McSource.Logging;
using McSource.Models.Nbt.Structs;

namespace McSource.Models.Nbt.Schematic
{
  /// <summary>
  /// Reads a region of a Minecraft Java Edition world (1.2 and later), from its folder or a .zip of it.
  /// Reads the Overworld, unless the path is the folder of another dimension.
  /// </summary>
  public class AnvilWorld : Schematic<string>
  {
    private const int SectorSize = 4096;

    // Region files cover 32x32 chunks and are named after their position
    private static readonly Regex RegionFileName = new Regex(@"(?:^|[\\/])r\.(-?\d+)\.(-?\d+)\.mca$");

    // Most specific first: the Overworld moved in Minecraft 26.1
    private static readonly string[] RegionFolders = {"dimensions/minecraft/overworld/region", "region", ""};

    public AnvilWorld(Config.Config config, string path, Region? region = null) : base(config, path, region)
    {
    }

    public static bool IsWorld(string path)
    {
      return Directory.Exists(path)
             || path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
             || path.EndsWith(".mca", StringComparison.OrdinalIgnoreCase)
             || Path.GetFileName(path) == "level.dat";
    }

    protected override void LoadFromSource(string path)
    {
      using var zip = path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? ZipFile.OpenRead(path) : null;
      var files = zip != null ? FindInZip(zip) : FindInFolder(Directory.Exists(path) ? path : Path.GetDirectoryName(Path.GetFullPath(path))!);
      if (files.Count == 0)
      {
        throw new ArgumentException("No Minecraft world found here. Expected a folder or .zip with 'level.dat' and region files (.mca).");
      }

      if (Selection == null)
      {
        throw new ArgumentException("A world needs a region, e.g. --region 0,60,0,99,120,99. "
                                    + $"This world has blocks between x {files.Keys.Min(k => k.X) * 512} and {files.Keys.Max(k => k.X) * 512 + 511}, "
                                    + $"z {files.Keys.Min(k => k.Z) * 512} and {files.Keys.Max(k => k.Z) * 512 + 511}.");
      }

      var (min, max) = (Selection.Min, Selection.Max);
      Initialize(min, max);

      // Shifting rounds down for negative coordinates too, unlike dividing
      int found = 0, missing = 0;
      for (var regionX = min.X >> 9; regionX <= max.X >> 9; regionX++)
      for (var regionZ = min.Z >> 9; regionZ <= max.Z >> 9; regionZ++)
      {
        var file = files.TryGetValue((regionX, regionZ), out var read) ? read() : Array.Empty<byte>();
        for (var x = Math.Max(min.X >> 4, regionX * 32); x <= Math.Min(max.X >> 4, regionX * 32 + 31); x++)
        for (var z = Math.Max(min.Z >> 4, regionZ * 32); z <= Math.Min(max.Z >> 4, regionZ * 32 + 31); z++)
        {
          var chunk = ReadChunk(file, x, z);
          if (chunk == null)
          {
            missing++;
            continue;
          }

          found++;
          LoadChunk(chunk, x * 16, z * 16);
        }
      }

      if (found == 0)
      {
        throw new ArgumentException($"The world has no blocks in the region {Selection}");
      }

      if (missing > 0)
      {
        Log.Warning($"{missing} of {found + missing} chunks in the region do not exist in the world and are left empty");
      }
    }

    private static Dictionary<(int X, int Z), Func<byte[]>> FindInFolder(string path)
    {
      var folder = RegionFolders.Select(f => Path.Combine(path, f)).FirstOrDefault(f => Directory.Exists(f) && Directory.EnumerateFiles(f, "*.mca").Any());
      return folder == null
        ? new Dictionary<(int X, int Z), Func<byte[]>>()
        : ToRegions(Directory.EnumerateFiles(folder, "*.mca").Select(file => (file, new Func<byte[]>(() =>
        {
          // The game may have the world open
          using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
          return ReadAll(stream);
        }))));
    }

    private static Dictionary<(int X, int Z), Func<byte[]>> FindInZip(ZipArchive zip)
    {
      // The world may be in a folder inside the archive
      var level = zip.Entries.Where(e => e.Name == "level.dat").OrderBy(e => e.FullName.Length).FirstOrDefault();
      var root = level?.FullName.Substring(0, level.FullName.Length - level.Name.Length) ?? "";
      return RegionFolders
        .Select(folder => folder == "" ? root : $"{root}{folder}/")
        .Select(folder => ToRegions(zip.Entries.Where(e => e.FullName == folder + e.Name).Select(e => (e.Name, new Func<byte[]>(() =>
        {
          using var stream = e.Open();
          return ReadAll(stream);
        })))))
        .FirstOrDefault(regions => regions.Count > 0) ?? new Dictionary<(int X, int Z), Func<byte[]>>();
    }

    private static Dictionary<(int X, int Z), Func<byte[]>> ToRegions(IEnumerable<(string Name, Func<byte[]> Read)> files)
    {
      return files
        .Select(file => (Match: RegionFileName.Match(file.Name), file.Read))
        .Where(file => file.Match.Success)
        .ToDictionary(file => (int.Parse(file.Match.Groups[1].Value), int.Parse(file.Match.Groups[2].Value)), file => file.Read);
    }

    private static byte[] ReadAll(Stream stream)
    {
      using var memory = new MemoryStream();
      stream.CopyTo(memory);
      return memory.ToArray();
    }

    /// <returns>Null if the chunk was never generated</returns>
    private static NbtCompound? ReadChunk(byte[] file, int x, int z)
    {
      var entry = 4 * ((x & 31) + (z & 31) * 32);
      if (file.Length < 2 * SectorSize)
      {
        return null;
      }

      var start = (file[entry] << 16 | file[entry + 1] << 8 | file[entry + 2]) * SectorSize;
      if (start == 0)
      {
        return null;
      }

      var length = file[start] << 24 | file[start + 1] << 16 | file[start + 2] << 8 | file[start + 3];
      var compression = file[start + 4];
      if (compression > 3)
      {
        // 4 is LZ4, a server setting. 128 and above are chunks over 1 MB, which are stored in a separate file.
        throw new NotSupportedException($"Chunk {x}, {z} uses storage type {compression}, which is not supported");
      }

      var nbt = new NbtFile();
      nbt.LoadFromBuffer(file, start + 5, length - 1, NbtCompression.AutoDetect);
      return nbt.RootTag;
    }

    private void LoadChunk(NbtCompound root, int chunkX, int chunkZ)
    {
      var chunk = root.Get<NbtCompound>("Level") ?? root; // until 1.17
      foreach (var section in (chunk.Get<NbtList>("sections") ?? chunk.Get<NbtList>("Sections") ?? new NbtList()).Cast<NbtCompound>())
      {
        var sectionY = (section["Y"] is NbtByte y ? (sbyte) y.Value : section["Y"]!.IntValue) * 16;
        if (sectionY > Selection!.Max.Y || sectionY + 15 < Selection.Min.Y || !(GetReader(section) is { } getBlock))
        {
          continue;
        }

        for (var i = 0; i < 4096; i++)
        {
          Place(chunkX + i % 16, sectionY + i / 256, chunkZ + i / 16 % 16, getBlock(i));
        }
      }
    }

    /// <summary>
    /// Handles the different ways Minecraft versions store the blocks of a section
    /// </summary>
    /// <returns>Function to get a block by index, null if the section is empty</returns>
    private static Func<int, BlockInfo>? GetReader(NbtCompound section)
    {
      if (section.Get<NbtByteArray>("Blocks") is { } ids) // until 1.12
      {
        var data = Require<NbtByteArray>(section, "Data").Value;
        var highBits = section.Get<NbtByteArray>("Add")?.Value;
        return i => LegacyBlocks.Get(ids.Value, highBits, i, LegacyBlocks.GetNibble(data, i));
      }

      var states = section.Get<NbtCompound>("block_states"); // since 1.18
      var paletteTag = states?.Get<NbtList>("palette") ?? section.Get<NbtList>("Palette");
      if (paletteTag == null)
      {
        return null;
      }

      // A section with a palette is from 1.13 or later
      var palette = paletteTag.Select(state => BlockInfo.FromTag(state, int.MaxValue)).ToArray();
      var packed = (states?.Get<NbtLongArray>("data") ?? section.Get<NbtLongArray>("BlockStates"))?.Value;
      if (packed == null)
      {
        return i => palette[0]; // since 1.18, if there is only one kind of block
      }

      var bits = PackedArray.GetBits(palette.Length, 4);
      var spans = packed.Length == 4096 * bits / 64; // until 1.15. Leaving bits unused takes more space.
      return i => palette[PackedArray.Get(packed, bits, i, spans)];
    }
  }
}
