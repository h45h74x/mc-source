using McSource.Core;
using McSource.Models.Nbt;

namespace McSource.Tests;

/// <summary>Base class for tests that convert generated schematics. Each test gets its own temporary folder.</summary>
public abstract class ConversionTestBase : IDisposable
{
  protected static readonly string ConfigPath = Path.Combine(AppContext.BaseDirectory, "config.yml");
  protected string Dir { get; } = Directory.CreateTempSubdirectory("mcsource-tests").FullName;

  public void Dispose() => Directory.Delete(Dir, true);

  /// <summary>Converts a schematic saved in <paramref name="format"/> and checks that the map compiles.</summary>
  protected VmfFile Convert(SchematicFile schematic, string format = "sponge3", Region? region = null)
  {
    var input = Path.Combine(Dir, "build");
    var output = Path.Combine(Dir, "map.vmf");
    if (format.StartsWith("world"))
    {
      // Crosses the borders of chunks, sections and region files
      schematic.SaveWorld(input, int.Parse(format[5..]), -3, 14, -2);
      Region.TryParse($"-3,14,-2,{schematic.Width - 4},{schematic.Height + 13},{schematic.Length - 3}", out region);
    }

    _ = format switch
    {
      var world when world.StartsWith("world") => input,
      "legacy" => schematic.SaveLegacy(input),
      "litematica" => schematic.SaveLitematica(input),
      "structure" => schematic.SaveStructure(input),
      _ => schematic.Save(input, format[^1] - '0')
    };
    Assert.True(new Converter().Convert(input, output, ConfigPath, region: region));
    var vmf = new VmfFile(output);
    vmf.AssertCompilable();
    return vmf;
  }
}
