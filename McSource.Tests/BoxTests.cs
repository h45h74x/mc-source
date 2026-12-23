using McSource.Core;
using McSource.Models.Nbt;

namespace McSource.Tests;

/// <summary>Merging of the boxes that detail blocks are built of.</summary>
public sealed class BoxTests
{
  private static Box Cube(int x, int y, int z, int height = 40) =>
    new(new Coordinates(x * 40, y * 40, z * 40), new Coordinates((x + 1) * 40, y * 40 + height, (z + 1) * 40));

  [Fact]
  public void TouchingBoxesWithTheSameCrossSectionMerge()
  {
    var floor = from x in Enumerable.Range(0, 3) from z in Enumerable.Range(0, 4) select Cube(x, 0, z, 20);
    Assert.Equal(new Box(new Coordinates(0, 0, 0), new Coordinates(120, 20, 160)), Assert.Single(Box.Merge(floor.ToArray())));

    Assert.Equal(2, Box.Merge(new[] { Cube(0, 0, 0), Cube(1, 0, 0, 20) }).Count); // different height
    Assert.Equal(2, Box.Merge(new[] { Cube(0, 0, 0), Cube(2, 0, 0) }).Count); // gap
  }

  [Fact]
  public void AnLBecomesTwoBoxesWithoutOverlap()
  {
    var merged = Box.Merge(new[] { Cube(0, 0, 0), Cube(1, 0, 0), Cube(0, 0, 1) });

    Assert.Equal(2, merged.Count);
    Assert.Equal(3 * 40 * 40 * 40, merged.Sum(b => (b.Max.X - b.Min.X) * (b.Max.Y - b.Min.Y) * (b.Max.Z - b.Min.Z)));
  }

  [Fact]
  public void EqualDetailBlocksBecomeOneBrush()
  {
    var build = new SchematicFile(4, 1, 3);
    for (var x = 0; x < build.Width; x++)
    for (var z = 0; z < build.Length; z++)
    {
      build[x, 0, z] = "minecraft:oak_fence";
    }

    Assert.Single(Details(build));

    for (var x = 0; x < build.Width; x++)
    {
      build[x, 0, 0] = "minecraft:acacia_fence";
    }

    var materials = Details(build).Select(s => s.All("side").First()["material"]).Order();
    Assert.Equal(new[] { "minecraft/acacia_planks", "minecraft/oak_planks" }, materials);
  }

  [Fact]
  public void AnLOfDetailBlocksFillsItsCellsOnce()
  {
    var build = new SchematicFile(2, 1, 2)
    {
      [0, 0, 0] = "minecraft:oak_fence", [1, 0, 0] = "minecraft:oak_fence", [0, 0, 1] = "minecraft:oak_fence"
    };

    var details = Details(build);

    Assert.Equal(2, details.Count);
    var cells = details.SelectMany(VmfFile.Cells).ToArray();
    Assert.Equal(3, cells.Length);
    Assert.Equal(3, cells.Distinct().Count());
  }

  /// <summary>Converts the build and returns the brushes of its func_detail entities.</summary>
  private static List<VmfFile.Node> Details(SchematicFile build)
  {
    var dir = Directory.CreateTempSubdirectory("mcsource-tests").FullName;
    try
    {
      var input = build.Save(Path.Combine(dir, "build.schem"));
      var output = Path.Combine(dir, "map.vmf");
      Assert.True(new Converter().Convert(input, output, Path.Combine(AppContext.BaseDirectory, "config.yml")));
      var vmf = new VmfFile(output);
      vmf.AssertCompilable();
      return vmf.Root.All("entity").Where(e => e["classname"] == "func_detail").SelectMany(e => e.All("solid")).ToList();
    }
    finally
    {
      Directory.Delete(dir, true);
    }
  }
}
