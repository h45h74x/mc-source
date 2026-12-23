using fNbt;
using McSource.Core;
using McSource.Models.Nbt;
using McSource.Models.Nbt.Blocks;
using McSource.Models.Nbt.Schematic;
using Xunit.Abstractions;
using Config = McSource.Models.Config.Config;

namespace McSource.Tests;

/// <summary>Converts the real files that samples/fetch.sh downloads. Passes without doing anything if they are not there.</summary>
public sealed class SampleTests
{
  /// <summary>Worlds need a region, these contain generated chunks</summary>
  private static readonly Dictionary<string, string> Regions = new()
  {
    ["world-1.8.9"] = "-192,40,48,-161,110,79",
    ["world-1.12.2"] = "16,40,-80,47,110,-49",
    ["world-1.13.2"] = "-32,40,-400,-1,110,-369",
    ["world-1.14.4"] = "64,40,-208,95,110,-177",
    ["world-1.16"] = "48,40,-176,79,110,-145",
    ["world-1.17.1"] = "0,40,0,31,110,31",
    ["world-1.18.2"] = "0,40,0,31,110,31",
    ["world-1.20.6"] = "0,40,0,31,110,31",
    ["world-1.21.1"] = "0,40,0,31,110,31",
    ["world-new-layout"] = "0,-64,0,31,110,31",
    ["world-eternal-ruins.zip"] = "0,40,0,63,110,63"
  };

  [Fact]
  public void RealFilesBecomeCompilableMaps()
  {
    var output = Path.GetTempFileName();
    try
    {
      foreach (var sample in Samples())
      {
        var name = Path.GetFileName(sample);
        Region.TryParse(Regions.GetValueOrDefault(name, ""), out var region);
        Assert.True(new Converter().Convert(sample, output, Path.Combine(AppContext.BaseDirectory, "config.yml"), region: region), name);
        var vmf = new VmfFile(output);
        vmf.AssertCompilable();
        Assert.True(vmf.Solids.Count() > 6, $"{name} is empty");
      }
    }
    finally
    {
      File.Delete(output);
    }
  }

  private readonly ITestOutputHelper _log;

  public SampleTests(ITestOutputHelper log) => _log = log;

  [Fact]
  public void CalculatedStairShapesMatchTheStoredOnes()
  {
    var config = Config.FromFile(Path.Combine(AppContext.BaseDirectory, "config.yml"))!;
    var total = 0;
    var wrong = new List<string>();
    foreach (var sample in Samples())
    {
      var name = Path.GetFileName(sample);
      Region.TryParse(Regions.GetValueOrDefault(name, ""), out var region);
      var schematic = Read(config, sample, region);
      var size = schematic.Dimensions;
      var compared = 0;
      foreach (var stairs in schematic.Blocks.OfType<StairsBlock>())
      {
        var at = stairs.Coordinates;
        // At the edge a neighbor can be missing; old formats store no shape
        if (stairs.StoredShape == null || at.X == 0 || at.Z == 0 || at.X == size.DX - 1 || at.Z == size.DZ - 1)
        {
          continue;
        }

        compared++;
        if (stairs.CalculateShape() != stairs.StoredShape)
        {
          wrong.Add($"{name} {at}: stored {stairs.StoredShape}, calculated {stairs.CalculateShape()}");
        }
      }

      total += compared;
      _log.WriteLine($"{name}: {compared} stairs compared");
    }

    _log.WriteLine($"{total - wrong.Count} of {total} stairs match");
    Assert.True(total > 0 || !Samples().Any(), "no stair was compared");
    Assert.Empty(wrong);
  }

  /// <summary>The downloaded files, none if there are none</summary>
  private static IEnumerable<string> Samples()
  {
    var folder = AppContext.BaseDirectory;
    while (folder != null && !Directory.Exists(Path.Combine(folder, "samples")))
    {
      folder = Path.GetDirectoryName(folder);
    }

    return folder == null
      ? []
      : Directory.GetFileSystemEntries(Path.Combine(folder, "samples"))
        .Where(sample => Path.GetFileName(sample) is not ("fetch.sh" or "sources.tsv"));
  }

  private static ISchematic Read(Config config, string path, Region? region)
  {
    if (AnvilWorld.IsWorld(path))
    {
      return new AnvilWorld(config, path, region);
    }

    var file = new NbtFile();
    file.LoadFromFile(path);
    var root = file.RootTag;
    return root.Contains("Regions") ? new LitematicaSchematic(config, root, region)
      : root.Contains("blocks") ? new StructureSchematic(config, root, region)
      : root.Contains("Materials") ? new LegacySchematic(config, root, region)
      : new SpongeSchematic(config, root, region);
  }
}
