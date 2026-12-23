using System.Numerics;

namespace McSource.Tests;

public sealed class VmfFileTests : ConversionTestBase
{
  [Fact]
  public void CellsFindsHalfBlocksOnBothSidesOfTheOrigin()
  {
    var brush = Box(new Vector3(-20, -20, -60), new Vector3(20, 20, -20));

    var expected = from x in new[] { -1, 0 } from y in new[] { -1, 0 } from z in new[] { -3, -2 } select (x, y, z);
    Assert.Equal(expected, VmfFile.Cells(brush, 20));
    // Full blocks: every block the brush reaches into, also below the origin
    var blocks = from x in new[] { -1, 0 } from y in new[] { -1, 0 } from z in new[] { -2, -1 } select (x, y, z);
    Assert.Equal(blocks, VmfFile.Cells(brush));
  }

  [Fact]
  public void HalfCellsOfAConvertedBlockFillIt()
  {
    var vmf = Convert(new SchematicFile(1, 1, 1) { [0, 0, 0] = "minecraft:stone" });
    var stone = Assert.Single(vmf.Solids, s => s.All("side").First()["material"] == "minecraft/stone");

    // One layer below the origin: two layers of air sit on top of the build
    var expected = from x in new[] { 0, 1 } from y in new[] { 0, 1 } from z in new[] { -2, -1 } select (x, y, z);
    Assert.Equal(expected, VmfFile.Cells(stone, 20));
  }

  /// <summary>An axis-aligned brush written by hand, so that any size and position can be tested.</summary>
  private static VmfFile.Node Box(Vector3 min, Vector3 max)
  {
    var solid = new VmfFile.Node("solid", [("id", "1")], []);
    var size = max - min;
    var axes = new[] { Vector3.UnitX * size.X, Vector3.UnitY * size.Y, Vector3.UnitZ * size.Z };
    for (var i = 0; i < 3; i++)
    {
      var (u, v) = (axes[(i + 1) % 3], axes[(i + 2) % 3]);
      // The order of u and v turns the face outwards
      Side(max - u - v, u, v);
      Side(min, v, u);
    }

    return solid;

    void Side(Vector3 origin, Vector3 u, Vector3 v) => solid.Children.Add(new VmfFile.Node("side",
    [
      ("plane", $"({Text(origin + u)}) ({Text(origin)}) ({Text(origin + v)})"),
      ("uaxis", $"[{Text(Vector3.Normalize(u))} 0] 1"),
      ("vaxis", $"[{Text(Vector3.Normalize(v))} 0] 1")
    ], []));

    static string Text(Vector3 p) => FormattableString.Invariant($"{p.X} {p.Y} {p.Z}");
  }
}
