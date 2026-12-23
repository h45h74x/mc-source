using System;
using System.Collections.Generic;
using System.Linq;

namespace McSource.Models.Vmf
{
  /// <summary>
  /// What the map compiler of a game can handle
  /// </summary>
  public class EngineLimits
  {
    // Counts are those of the classic Source 2013 compiler. Garry's Mod may allow more, so exceeding them only warns.
    public static readonly EngineLimits GarrysMod = new EngineLimits("Garry's Mod", 16384, 8192, 65536);

    public string Name { get; }

    /// <summary>Largest distance from the origin on each axis, in units</summary>
    public int MaxCoordinate { get; }

    public int MaxBrushes { get; }
    public int MaxBrushSides { get; }

    public EngineLimits(string name, int maxCoordinate, int maxBrushes, int maxBrushSides)
    {
      Name = name;
      MaxCoordinate = maxCoordinate;
      MaxBrushes = maxBrushes;
      MaxBrushSides = maxBrushSides;
    }

    /// <summary>
    /// Describes every limit the map exceeds
    /// </summary>
    public IEnumerable<string> Check(Map map)
    {
      var sides = map.Solids.SelectMany(solid => solid.Sides).ToArray();
      var furthest = sides
        .SelectMany(side => new[] {side.Plane.TopLeft, side.Plane.TopRight, side.Plane.BottomLeft})
        .Select(v => Math.Max(Math.Abs(v.X), Math.Max(Math.Abs(v.Y), Math.Abs(v.Z))))
        .DefaultIfEmpty()
        .Max();
      if (furthest > MaxCoordinate)
      {
        yield return $"The map is too large for {Name}: it reaches {furthest} units from the center, the limit is {MaxCoordinate}";
      }

      var brushes = map.Solids.Count();
      if (brushes > MaxBrushes)
      {
        yield return $"The map may not compile: it has {brushes} brushes, {Name} allows about {MaxBrushes}";
      }

      if (sides.Length > MaxBrushSides)
      {
        yield return $"The map may not compile: it has {sides.Length} brush sides, {Name} allows about {MaxBrushSides}";
      }
    }
  }
}
