namespace McSource.Tests;

/// <summary>Converts slabs and checks the half blocks they fill.</summary>
public sealed class SlabTests : ConversionTestBase
{
  private const string Slab = "minecraft:oak_slab";

  private static bool IsSkybox(VmfFile.Node solid) => solid.All("side").First()["material"] == "tools/toolsskybox";

  /// <summary>Half blocks (20 units) filled by the build. Throws if two brushes overlap.</summary>
  private static HashSet<(int X, int Y, int Z)> Filled(VmfFile vmf) => vmf.Solids
    .Where(s => !IsSkybox(s))
    .SelectMany(s => VmfFile.Cells(s, 20))
    .ToDictionary(c => c)
    .Keys.ToHashSet();

  private static int Brushes(VmfFile vmf) => vmf.Solids.Count(s => !IsSkybox(s));

  [Theory]
  [InlineData("sponge3", Slab + "[type=bottom]", 0, 1)]
  [InlineData("sponge3", Slab + "[type=top]", 1, 1)]
  [InlineData("sponge3", Slab + "[type=double]", 0, 2)]
  [InlineData("sponge3", Slab, 0, 1)]
  // A mod's own kind of slab stays a full cube
  [InlineData("sponge3", "somemod:marble_vertical_slab[type=north]", 0, 2)]
  // Before 1.13, structures store the half, and double slabs are blocks of their own
  [InlineData("structure", "minecraft:stone_slab[half=bottom,variant=stone]", 0, 1)]
  [InlineData("structure", "minecraft:wooden_slab[half=top,variant=oak]", 1, 1)]
  [InlineData("structure", "minecraft:purpur_slab[half=top,variant=default]", 1, 1)]
  [InlineData("structure", "minecraft:double_stone_slab[seamless=false,variant=stone]", 0, 2)]
  [InlineData("structure", "minecraft:double_stone_slab2[seamless=false,variant=red_sandstone]", 0, 2)]
  [InlineData("structure", "minecraft:double_wooden_slab[variant=oak]", 0, 2)]
  [InlineData("structure", "minecraft:purpur_double_slab[variant=default]", 0, 2)]
  public void SlabFillsItsHalfOfTheBlock(string format, string block, int bottom, int height)
  {
    var vmf = Convert(new SchematicFile(1, 1, 1) { [0, 0, 0] = block }, format);

    // A 1x1x1 build has two layers of air on top, so the block spans half cells 0 to 1, -2 to -1 in height
    var expected =
      from x in Enumerable.Range(0, 2)
      from y in Enumerable.Range(0, 2)
      from z in Enumerable.Range(bottom - 2, height)
      select (x, y, z);
    Assert.Equal(expected.ToHashSet(), Filled(vmf));
    Assert.Equal(height == 2 ? 0 : 1, vmf.Root.All("entity").Count(e => e["classname"] == "func_detail"));
  }

  [Fact]
  public void FloorIsOneBrushWithTheSpawnOnIt()
  {
    var build = new SchematicFile(5, 1, 4);
    for (var x = 0; x < build.Width; x++)
    for (var z = 0; z < build.Length; z++)
    {
      build[x, 0, z] = Slab;
    }

    var vmf = Convert(build);
    Assert.Equal(1, Brushes(vmf));

    var (sx, sy, sz) = VmfFile.Cell(VmfFile.Vector(vmf.Entity("info_player_start")["origin"]));
    Assert.Contains((2 * sx, 2 * sy, 2 * (sz - 1)), Filled(vmf));
    Assert.DoesNotContain((2 * sx, 2 * sy, 2 * sz), Filled(vmf));
  }

  [Fact]
  public void BottomAndTopSlabSideBySideStaySeparate()
  {
    var vmf = Convert(new SchematicFile(2, 1, 1) { [0, 0, 0] = Slab, [1, 0, 0] = Slab + "[type=top]" });
    Assert.Equal(2, Brushes(vmf));
    Assert.Equal(8, Filled(vmf).Count);
  }

  [Theory]
  [InlineData(Slab)]
  [InlineData("minecraft:oak_stairs[facing=north,half=bottom,shape=straight]")]
  public void ABlockHiddenOnAllSidesIsLeftOut(string block)
  {
    var build = new SchematicFile(3, 3, 3);
    for (var x = 0; x < 3; x++)
    for (var y = 0; y < 3; y++)
    for (var z = 0; z < 3; z++)
    {
      build[x, y, z] = "minecraft:stone";
    }

    build[1, 1, 1] = block;

    Assert.DoesNotContain(Convert(build).Root.All("entity"), e => e["classname"] == "func_detail");
  }

  [Theory]
  [InlineData("[type=double]", true)]
  [InlineData("[type=bottom]", false)]
  public void OnlyADoubleSlabHidesTheBlockBelow(string state, bool hides)
  {
    // Dirt below the middle block of a flat cross: stone around it, the slab above it
    var build = new SchematicFile(3, 2, 3);
    for (var x = 0; x < 3; x++)
    for (var z = 0; z < 3; z++)
    {
      build[x, 0, z] = "minecraft:stone";
      build[x, 1, z] = "minecraft:stone";
    }

    build[1, 0, 1] = "minecraft:dirt";
    build[1, 1, 1] = Slab + state;

    var materials = Convert(build).Solids.SelectMany(s => s.All("side")).Select(s => s["material"]);
    Assert.Equal(!hides, materials.Contains("minecraft/dirt"));
  }
}
