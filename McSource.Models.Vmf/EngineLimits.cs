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
    // Half a block is 20 units, but a Source player only steps up 18. No double quotes: a VMF value cannot hold them.
    // PlayerSpawn hooks run before the gamemode and player class spawn code, so the zero timer lets ours win.
    // The loop covers players who joined before the map entity ran.
    private const string GarrysModStepHeight =
      "local function f(p) timer.Simple(0, function() if IsValid(p) and p:GetStepSize() < 20 then p:SetStepSize(20) end end) end " +
      "hook.Add([[PlayerSpawn]], [[McSourceStepSize]], f) for _, p in ipairs(player.GetAll()) do f(p) end";

    // Counts are those of the classic Source 2013 compiler. Garry's Mod may allow more, so exceeding them only warns.
    public static readonly EngineLimits GarrysMod = new EngineLimits("Garry's Mod", 16384, 8192, 65536, GarrysModStepHeight);

    public string Name { get; }

    /// <summary>Largest distance from the origin on each axis, in units</summary>
    public int MaxCoordinate { get; }

    public int MaxBrushes { get; }
    public int MaxBrushSides { get; }

    /// <summary>Lua that maps with brush entities run on load. Null if the game needs none or cannot run it.</summary>
    public string? MapScript { get; }

    public EngineLimits(string name, int maxCoordinate, int maxBrushes, int maxBrushSides, string? mapScript = null)
    {
      Name = name;
      MaxCoordinate = maxCoordinate;
      MaxBrushes = maxBrushes;
      MaxBrushSides = maxBrushSides;
      MapScript = mapScript;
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
