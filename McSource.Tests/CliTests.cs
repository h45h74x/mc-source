using fNbt;
using fNbt.Tags;
using McSource.Core.Cli;

// Some tests capture the console, which is shared
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace McSource.Tests;

/// <summary>Runs the CLI end to end: schematic file in, .vmf file out, using the shipped config.yml.</summary>
public sealed class CliTests : IDisposable
{
  private readonly string _dir = Directory.CreateTempSubdirectory("mcsource-tests").FullName;

  public void Dispose() => Directory.Delete(_dir, true);

  /// <summary>Row of four stone blocks with air above, in the Sponge v2 layout.</summary>
  private string WriteSchematic()
  {
    var root = new NbtCompound("Schematic")
    {
      new NbtInt("Version", 2),
      new NbtShort("Width", 4),
      new NbtShort("Height", 2),
      new NbtShort("Length", 1),
      new NbtCompound("Palette") { new NbtInt("minecraft:air", 0), new NbtInt("minecraft:stone", 1) },
      new NbtByteArray("BlockData", new byte[] { 1, 1, 1, 1, 0, 0, 0, 0 }),
      new NbtList("BlockEntities", NbtTagType.Compound)
    };
    var path = Path.Combine(_dir, "build.schem");
    new NbtFile(root).SaveToFile(path, NbtCompression.GZip);
    return path;
  }

  [Fact]
  public void ConvertsSchematicNextToInputByDefault()
  {
    Assert.Equal(0, Program.Main(new[] { WriteSchematic() }));

    var lines = File.ReadAllLines(Path.Combine(_dir, "build.vmf")).Select(l => l.Trim()).ToArray();
    Assert.Contains("\"classname\" \"worldspawn\"", lines);
    Assert.Equal(1 + 6, lines.Count(l => l == "solid")); // the stone row merged into one brush, plus the skybox
    Assert.Equal(6, lines.Count(l => l == "\"material\" \"minecraft/stone\""));
    Assert.Contains(lines, l => l.StartsWith("\"plane\"") && l.Contains("(80 40 -40)")); // 4 blocks long, 40 units each
    Assert.Equal(lines.Count(l => l == "{"), lines.Count(l => l == "}"));
  }

  [Fact]
  public void WritesToRequestedOutput()
  {
    var output = Path.Combine(_dir, "new", "folder", "map.vmf");
    Assert.Equal(0, Program.Main(new[] { WriteSchematic(), "-o", output }));
    Assert.True(File.Exists(output));
  }

  [Fact]
  public void ReportsTexturesMissingFromMaterialsFolder()
  {
    var schematic = WriteSchematic();
    var original = Console.Out;
    var log = new StringWriter();
    Console.SetOut(log);
    try
    {
      Assert.Equal(0, Program.Main(new[] { schematic, "--check-missing-textures", _dir }));
      Assert.Contains("minecraft/stone", log.ToString());

      Directory.CreateDirectory(Path.Combine(_dir, "minecraft"));
      File.WriteAllText(Path.Combine(_dir, "minecraft", "stone.vmt"), "");
      log.GetStringBuilder().Clear();
      Assert.Equal(0, Program.Main(new[] { schematic, "--check-missing-textures", _dir }));
      Assert.DoesNotContain("minecraft/stone", log.ToString());
    }
    finally
    {
      Console.SetOut(original);
    }
  }

  [Fact]
  public void FailedConversionReturnsOne()
  {
    Assert.Equal(1, Program.Main(new[] { Path.Combine(_dir, "missing.schem") }));
    Assert.Equal(1, Program.Main(new[] { WriteSchematic(), "-c", Path.Combine(_dir, "missing.yml") }));
    Assert.False(File.Exists(Path.Combine(_dir, "build.vmf")));
  }

  [Theory]
  [InlineData]
  [InlineData("a.schem", "b.schem")]
  [InlineData("a.schem", "-o")]
  [InlineData("a.schem", "--nope")]
  [InlineData("a.schem", "-r", "1,2,3")]
  public void WrongUsageReturnsTwo(params string[] args) => Assert.Equal(2, Program.Main(args));
}
