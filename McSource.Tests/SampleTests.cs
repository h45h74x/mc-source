using McSource.Core;
using McSource.Models.Nbt;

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
    var folder = AppContext.BaseDirectory;
    while (folder != null && !Directory.Exists(Path.Combine(folder, "samples")))
    {
      folder = Path.GetDirectoryName(folder);
    }

    var output = Path.GetTempFileName();
    try
    {
      foreach (var sample in folder == null ? [] : Directory.GetFileSystemEntries(Path.Combine(folder, "samples")))
      {
        var name = Path.GetFileName(sample);
        if (name is "fetch.sh" or "sources.tsv")
        {
          continue;
        }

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
}
