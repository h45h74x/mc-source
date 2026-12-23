using System.Collections.Generic;
using System.Linq;
using McSource.Models.Nbt.BlockEntities;
using McSource.Models.Nbt.Blocks.Abstract;
using McSource.Models.Nbt.Schematic;
using McSource.Models.Nbt.Structs;

namespace McSource.Models.Nbt.Blocks
{
  /// <summary>
  /// Stairs: a half-height base and a step on the other half
  /// </summary>
  public class StairsBlock : DetailBlock
  {
    public StairsBlock(ISchematic parent, BlockInfo info, Coordinates coordinates, Config.Block? config, BlockEntity? blockEntity = default)
      : base(parent, info, coordinates, config, blockEntity)
    {
    }

    /// <summary>
    /// The shape the source stores, null before Minecraft 1.13
    /// </summary>
    public string? StoredShape => GetProperty("shape");

    public override IEnumerable<Box> GetBoxes()
    {
      const int size = Common.Constants.BlockSize;
      var top = GetProperty("half") == "top";
      var baseY = top ? size / 2 : 0;
      var stepY = size / 2 - baseY;
      yield return HalfHigh(baseY, (0, 0));

      var facing = Direction();
      var left = (X: -facing.Z, Z: facing.X);
      var shape = StoredShape ?? CalculateShape();
      var side = shape.EndsWith("_left") ? left : (X: -left.X, Z: -left.Z);

      // The half towards two perpendicular directions is a quarter
      var quarter = (facing.X + side.X, facing.Z + side.Z);
      if (shape.StartsWith("outer"))
      {
        yield return HalfHigh(stepY, quarter);
        yield break;
      }

      yield return HalfHigh(stepY, facing);
      if (shape.StartsWith("inner"))
      {
        yield return HalfHigh(stepY, (side.X - facing.X, side.Z - facing.Z));
      }
    }

    /// <summary>
    /// The shape Minecraft gives this stair next to its neighbors. Neighbors outside the map count as absent.
    /// </summary>
    public string CalculateShape()
    {
      var facing = Direction();
      var left = (X: -facing.Z, Z: facing.X);

      // A stair turned by 90 degrees in front makes an outer corner, behind an inner one
      foreach (var (shape, ahead) in new[] {("outer", 1), ("inner", -1)})
      {
        var other = Neighbor((ahead * facing.X, ahead * facing.Z))?.Direction();
        if (!(other is {} turned) || turned.X * facing.X + turned.Z * facing.Z != 0)
        {
          continue;
        }

        // A stair in line with this one on the open side of the corner blocks it
        if (Neighbor((-ahead * turned.X, -ahead * turned.Z))?.Direction() != facing)
        {
          return shape + (turned == left ? "_left" : "_right");
        }
      }

      return "straight";
    }

    /// <summary>
    /// The stair with the same half next to this one
    /// </summary>
    private StairsBlock? Neighbor((int X, int Z) direction) =>
      Parent.GetOrDefault(Coordinates.X + direction.X, Coordinates.Y, Coordinates.Z + direction.Z) is StairsBlock stairs
      && stairs.GetProperty("half") == GetProperty("half")
        ? stairs
        : null;

    // Not McDirection3D: its East and North are the wrong way round for this
    private (int X, int Z) Direction() => GetProperty("facing") switch
    {
      "east" => (1, 0),
      "west" => (-1, 0),
      "south" => (0, -1),
      _ => (0, 1)
    };

    private string? GetProperty(string name) => Info.Properties.FirstOrDefault(p => p.Name == name).Value;

    /// <summary>
    /// A half-high box that covers the whole block, or only the side towards the direction on each axis
    /// </summary>
    private static Box HalfHigh(int y, (int X, int Z) towards)
    {
      const int size = Common.Constants.BlockSize;
      var (minX, maxX) = Range(towards.X);
      var (minZ, maxZ) = Range(towards.Z);
      return new Box(new Coordinates(minX, y, minZ), new Coordinates(maxX, y + size / 2, maxZ));

      static (int, int) Range(int direction) =>
        (direction > 0 ? size / 2 : 0, direction < 0 ? size / 2 : size);
    }
  }
}
