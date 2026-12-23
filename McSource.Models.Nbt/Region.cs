using System;
using System.Linq;

namespace McSource.Models.Nbt
{
  /// <summary>
  /// Box of blocks in Minecraft coordinates, both corners included
  /// </summary>
  public class Region
  {
    public Coordinates Min { get; }
    public Coordinates Max { get; }

    public Region(Coordinates a, Coordinates b)
    {
      Min = new Coordinates(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z));
      Max = new Coordinates(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z));
    }

    /// <summary>
    /// Parses two opposite corners, e.g. "0,0,0,15,10,15"
    /// </summary>
    public static bool TryParse(string text, out Region? region)
    {
      region = null;
      var parts = text.Split(',');
      var n = new int[6];
      if (parts.Length != 6 || !parts.Select((part, i) => int.TryParse(part, out n[i])).All(ok => ok))
      {
        return false;
      }

      region = new Region(new Coordinates(n[0], n[1], n[2]), new Coordinates(n[3], n[4], n[5]));
      return true;
    }

    public override string ToString() => $"({Min}) to ({Max})";
  }
}
