using McSource.Core;
using McSource.Models.Vmf;

namespace McSource.Tests;

/// <summary>The script that lets players step up half blocks.</summary>
public sealed class StepHeightTests : ConversionTestBase
{
  private static SchematicFile Build(string block) => new(3, 1, 1) { [0, 0, 0] = block, [1, 0, 0] = block };

  private static IEnumerable<VmfFile.Node> Scripts(VmfFile vmf) => vmf.Root.All("entity").Where(e => e["classname"] == "lua_run");

  [Theory]
  [InlineData("sponge3")]
  [InlineData("structure")]
  public void AMapWithBrushEntitiesSetsTheStepHeightOnce(string format)
  {
    var script = Assert.Single(Scripts(Convert(Build("minecraft:oak_fence"), format)));

    Assert.Equal("1", script["spawnflags"]); // the indexer also fails on a duplicate key
    Assert.Contains("p:GetStepSize() < 20 then p:SetStepSize(20)", script["Code"]); // never lowers it
    Assert.DoesNotContain('"', script["Code"]);
    Assert.True(script["Code"].Length < 1024, "vbsp limits a value to MAX_VALUE");
  }

  [Fact]
  public void AMapWithoutBrushEntitiesHasNoScript() => Assert.Empty(Scripts(Convert(Build("minecraft:stone"))));

  [Fact]
  public void AProfileWithoutAScriptAddsNone()
  {
    var input = Build("minecraft:oak_fence").Save(Path.Combine(Dir, "build.schem"));
    var output = Path.Combine(Dir, "map.vmf");
    var converter = new Converter { Limits = new EngineLimits("Other", 16384, 8192, 65536) };

    Assert.True(converter.Convert(input, output, ConfigPath));
    Assert.Empty(Scripts(new VmfFile(output)));
  }
}
