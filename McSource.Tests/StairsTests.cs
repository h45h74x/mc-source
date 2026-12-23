namespace McSource.Tests;

public sealed class StairsTests : ConversionTestBase
{
  private static readonly string[] Quarters = ["NW", "NE", "SE", "SW"];
  private static readonly string[] Halves = ["bottom", "top"];

  private static string Stairs(string facing, string half, string? shape = null) =>
    $"minecraft:oak_stairs[facing={facing},half={half}{(shape == null ? "" : ",shape=" + shape)}]";

  /// <summary>Half-block cells of the stairs. Overlapping brushes would list a cell twice.</summary>
  private static HashSet<(int X, int Y, int Z)> Cells(VmfFile vmf)
  {
    var cells = vmf.Root.All("entity").Where(e => e["classname"] == "func_detail")
      .SelectMany(e => e.All("solid")).SelectMany(s => VmfFile.Cells(s, 20)).ToList();
    var distinct = cells.ToHashSet();
    Assert.Equal(cells.Count, distinct.Count);
    return distinct;
  }

  /// <summary>
  /// Filled quarters of the lower (0) or upper (1) half of the block at the given column and row (from the north),
  /// in a build of the given size that is one block high
  /// </summary>
  private static string Filled(HashSet<(int X, int Y, int Z)> cells, int layer, int column = 0, int row = 0, int width = 1, int length = 1)
  {
    var x = 2 * (column - width / 2);
    var y = 2 * (length - 1 - row - length / 2);
    var z = -2 + layer; // the build is 3 blocks high with the air on top, so its lowest block is at -40
    return string.Join(" ", Quarters.Where(q => cells.Contains((x + (q[1] == 'E' ? 1 : 0), y + (q[0] == 'N' ? 1 : 0), z))));
  }

  private static string Sorted(string quarters) => string.Join(" ", Quarters.Where(quarters.Split(' ').Contains));

  [Theory] // the table of spec.md
  [InlineData("north", "NW NE", "NW", "NE", "NW NE SW", "NW NE SE")]
  [InlineData("east", "NE SE", "NE", "SE", "NW NE SE", "NE SE SW")]
  [InlineData("south", "SE SW", "SE", "SW", "NE SE SW", "NW SE SW")]
  [InlineData("west", "NW SW", "SW", "NW", "NW SE SW", "NW NE SW")]
  public void EveryShapeFillsItsCells(string facing, string straight, string outerLeft, string outerRight, string innerLeft, string innerRight)
  {
    var shapes = new[]
    {
      ("straight", straight), ("outer_left", outerLeft), ("outer_right", outerRight),
      ("inner_left", innerLeft), ("inner_right", innerRight)
    };
    foreach (var half in Halves)
    foreach (var (shape, step) in shapes)
    {
      var cells = Cells(Convert(new SchematicFile(1, 1, 1) {[0, 0, 0] = Stairs(facing, half, shape)}));

      var (baseLayer, stepLayer) = half == "bottom" ? (0, 1) : (1, 0);
      Assert.Equal((half, shape, "NW NE SE SW"), (half, shape, Filled(cells, baseLayer)));
      Assert.Equal((half, shape, Sorted(step)), (half, shape, Filled(cells, stepLayer)));
      Assert.Equal(4 + step.Split(' ').Length, cells.Count);
    }
  }

  [Theory]
  [InlineData("north", true)]
  [InlineData("south", true)]
  [InlineData("east", false)]
  [InlineData("west", false)]
  public void AStraightRowIsTwoBrushes(string facing, bool alongX)
  {
    var schematic = new SchematicFile(alongX ? 5 : 1, 1, alongX ? 1 : 5);
    for (var i = 0; i < 5; i++)
    {
      schematic[alongX ? i : 0, 0, alongX ? 0 : i] = Stairs(facing, "bottom");
    }

    var vmf = Convert(schematic);

    Assert.Equal(2, vmf.Root.All("entity").Count(e => e["classname"] == "func_detail"));
    Assert.Equal(5 * 6, Cells(vmf).Count);
  }

  [Theory]
  [InlineData("sponge3", "bottom")]
  [InlineData("sponge3", "top")]
  [InlineData("legacy", "bottom")]
  [InlineData("legacy", "top")]
  // Before 1.13, structures store a shape that says nothing about the neighbors
  [InlineData("structure", "bottom", "outer_right")]
  [InlineData("structure", "top", "straight")]
  public void RingsWithoutStoredShapeGetCorners(string format, string half, string? shape = null)
  {
    var stepLayer = half == "bottom" ? 1 : 0;

    // Facing the middle: one quarter at each corner, towards the middle
    var outer = Cells(Convert(Ring(half, shape, "south", "north", "east", "west"), format));
    Assert.Equal("SE", Filled(outer, stepLayer, 0, 0, 3, 3));
    Assert.Equal("SW", Filled(outer, stepLayer, 2, 0, 3, 3));
    Assert.Equal("NE", Filled(outer, stepLayer, 0, 2, 3, 3));
    Assert.Equal("NW", Filled(outer, stepLayer, 2, 2, 3, 3));
    Assert.Equal("SE SW", Filled(outer, stepLayer, 1, 0, 3, 3));

    // Facing away: everything but the quarter towards the middle
    var inner = Cells(Convert(Ring(half, shape, "north", "south", "west", "east"), format));
    Assert.Equal("NW NE SW", Filled(inner, stepLayer, 0, 0, 3, 3));
    Assert.Equal("NW NE SE", Filled(inner, stepLayer, 2, 0, 3, 3));
    Assert.Equal("NW SE SW", Filled(inner, stepLayer, 0, 2, 3, 3));
    Assert.Equal("NE SE SW", Filled(inner, stepLayer, 2, 2, 3, 3));
    Assert.Equal("NW NE", Filled(inner, stepLayer, 1, 0, 3, 3));
  }

  /// <summary>A 3x3 ring. The corners have the facing of the north or south side.</summary>
  private static SchematicFile Ring(string half, string? shape, string north, string south, string west, string east)
  {
    var schematic = new SchematicFile(3, 1, 3);
    for (var x = 0; x < 3; x++)
    {
      schematic[x, 0, 0] = Stairs(north, half, shape);
      schematic[x, 0, 2] = Stairs(south, half, shape);
    }

    schematic[0, 0, 1] = Stairs(west, half, shape);
    schematic[2, 0, 1] = Stairs(east, half, shape);
    return schematic;
  }

  [Fact]
  public void AStructureSinceMinecraft113KeepsItsStoredShape()
  {
    var block = "minecraft:oak_stairs[facing=north,half=bottom,shape=outer_left,waterlogged=false]";

    var cells = Cells(Convert(new SchematicFile(1, 1, 1) {[0, 0, 0] = block}, "structure"));

    Assert.Equal("NW", Filled(cells, 1));
  }

  [Theory]
  // A stair in front turns the corner outwards, unless one in line with this stair is on the open side
  [InlineData(1, 0, 0, 1, "bottom", "NW NE")]
  [InlineData(1, 0, 0, 1, "top", "NE")]
  // The same behind, for an inner corner
  [InlineData(1, 2, 2, 1, "bottom", "NW NE")]
  [InlineData(1, 2, 2, 1, "top", "NW NE SE")]
  public void AStairInLineBlocksACorner(int turnedX, int turnedZ, int lineX, int lineZ, string halfInLine, string step)
  {
    var schematic = new SchematicFile(3, 1, 3)
    {
      [1, 0, 1] = Stairs("north", "bottom"),
      [turnedX, 0, turnedZ] = Stairs("east", "bottom"),
      [lineX, 0, lineZ] = Stairs("north", halfInLine)
    };

    Assert.Equal(step, Filled(Cells(Convert(schematic)), 1, 1, 1, 3, 3));
  }
}
