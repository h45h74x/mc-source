using System.Collections.Generic;
using System.Linq;

namespace McSource.Models.Nbt
{
  /// <summary>
  /// Axis-aligned box in map units, relative to the grid origin, with the axes of <see cref="Coordinates"/>
  /// </summary>
  public readonly struct Box
  {
    internal static readonly int[][] AxisOrders =
    {
      new[] {0, 1, 2}, new[] {0, 2, 1}, new[] {1, 0, 2}, new[] {1, 2, 0}, new[] {2, 0, 1}, new[] {2, 1, 0}
    };

    public Coordinates Min { get; }
    public Coordinates Max { get; }

    public Box(Coordinates min, Coordinates max)
    {
      Min = min;
      Max = max;
    }

    /// <summary>
    /// The box that whole blocks fill
    /// </summary>
    public static Box OfBlocks(Coordinates from, Dimensions3D size) => new Box(
      from * Common.Constants.BlockSize,
      (from + new Coordinates(size.DX, size.DY, size.DZ)) * Common.Constants.BlockSize);

    public Box Move(Coordinates by) => new Box(Min + by, Max + by);

    /// <summary>
    /// Joins boxes that touch and have the same cross-section. The boxes must not overlap, the result does not either.
    /// </summary>
    public static IReadOnlyList<Box> Merge(IReadOnlyCollection<Box> boxes)
    {
      // Which order of axes gives the fewest boxes depends on the shape
      return AxisOrders
        .Select(axes => axes.Aggregate((IEnumerable<Box>) boxes, Join).ToList())
        .OrderBy(merged => merged.Count)
        .First();
    }

    private static IEnumerable<Box> Join(IEnumerable<Box> boxes, int axis)
    {
      foreach (var row in boxes.GroupBy(box => (Flatten(box.Min, axis), Flatten(box.Max, axis))))
      {
        Box? current = null;
        foreach (var next in row.OrderBy(box => Along(box.Min, axis)))
        {
          if (current is {} previous && Along(previous.Max, axis) == Along(next.Min, axis))
          {
            current = new Box(previous.Min, next.Max);
            continue;
          }

          if (current is {} done)
          {
            yield return done;
          }

          current = next;
        }

        yield return current!.Value;
      }
    }

    private static int Along(Coordinates c, int axis) => axis == 0 ? c.X : axis == 1 ? c.Y : c.Z;

    private static Coordinates Flatten(Coordinates c, int axis) =>
      new Coordinates(axis == 0 ? 0 : c.X, axis == 1 ? 0 : c.Y, axis == 2 ? 0 : c.Z);

    public override string ToString() => $"({Min}) - ({Max})";
  }
}
