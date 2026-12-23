using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace McSource.Tests;

/// <summary>Reads .vmf files independently of the code that writes them, and checks what the map compiler needs.</summary>
public sealed class VmfFile
{
  public const int BlockSize = 40;

  public sealed record Node(string Name, List<(string Key, string Value)> Properties, List<Node> Children)
  {
    public string this[string key] => Properties.Single(p => p.Key == key).Value;
    public IEnumerable<Node> All(string name) => Children.Where(c => c.Name == name);
  }

  public Node Root { get; } = new("", [], []);
  public Node World => Root.All("world").Single();
  public IEnumerable<Node> Solids => World.All("solid").Concat(Root.All("entity").SelectMany(e => e.All("solid")));

  public VmfFile(string path)
  {
    var stack = new Stack<Node>([Root]);
    string? name = null;
    foreach (var line in File.ReadLines(path).Select(l => l.Trim()).Where(l => l != ""))
    {
      var property = Regex.Match(line, "^\"([^\"]*)\" \"([^\"]*)\"$");
      if (property.Success)
      {
        stack.Peek().Properties.Add((property.Groups[1].Value, property.Groups[2].Value));
      }
      else if (line == "{")
      {
        var node = new Node(name ?? throw new FormatException("Block without a name"), [], []);
        stack.Peek().Children.Add(node);
        stack.Push(node);
        name = null;
      }
      else if (line == "}")
      {
        stack.Pop();
      }
      else
      {
        name = Regex.IsMatch(line, "^[a-z]+$") ? line : throw new FormatException($"Unexpected line: {line}");
      }
    }

    Assert.Same(Root, Assert.Single(stack));
  }

  public Node Entity(string className) => Root.All("entity").Single(e => e["classname"] == className);

  public static Vector3 Vector(string text)
  {
    var n = text.Split(' ').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
    return new Vector3(n[0], n[1], n[2]);
  }

  /// <summary>Corners of a brush. Fails if its planes do not enclose a valid convex solid facing outwards.</summary>
  private static List<Vector3> Corners(Node solid)
  {
    var planes = solid.All("side").Select(side =>
    {
      var p = Regex.Matches(side["plane"], @"\(([^)]*)\)").Select(m => Vector(m.Groups[1].Value)).ToArray();
      Assert.Equal(3, p.Length);
      var normal = Vector3.Cross(p[0] - p[1], p[2] - p[1]); // same formula as the map compiler; points outwards
      Assert.NotEqual(Vector3.Zero, normal);
      normal = Vector3.Normalize(normal);

      var axes = new[] { "uaxis", "vaxis" }.Select(a => Vector(side[a].Trim('[').Split(']')[0])).ToArray();
      Assert.True(MathF.Abs(Vector3.Dot(normal, Vector3.Cross(axes[0], axes[1]))) > 0.01f, "Texture is edge-on to its face");
      return (Normal: normal, Distance: Vector3.Dot(normal, p[0]));
    }).ToArray();

    var corners = new HashSet<Vector3>();
    for (var a = 0; a < planes.Length; a++)
    for (var b = a + 1; b < planes.Length; b++)
    for (var c = b + 1; c < planes.Length; c++)
    {
      var (na, nb, nc) = (planes[a].Normal, planes[b].Normal, planes[c].Normal);
      var det = Vector3.Dot(na, Vector3.Cross(nb, nc));
      if (MathF.Abs(det) < 1e-4f)
      {
        continue;
      }

      var point = (planes[a].Distance * Vector3.Cross(nb, nc) + planes[b].Distance * Vector3.Cross(nc, na)
                   + planes[c].Distance * Vector3.Cross(na, nb)) / det;
      if (planes.All(p => Vector3.Dot(p.Normal, point) <= p.Distance + 0.01f))
      {
        corners.Add(new Vector3(MathF.Round(point.X), MathF.Round(point.Y), MathF.Round(point.Z)));
      }
    }

    Assert.All(planes, p => Assert.True(corners.Count(v => MathF.Abs(Vector3.Dot(p.Normal, v) - p.Distance) < 0.01f) >= 3,
      $"Solid {solid["id"]} has a side without a surface"));
    return corners.ToList();
  }

  /// <summary>Block cells covered by a brush, in map coordinates.</summary>
  public static IEnumerable<(int X, int Y, int Z)> Cells(Node solid) => Cells(solid, BlockSize);

  /// <summary>Cells of <paramref name="size"/> units covered by a brush, e.g. 20 for half blocks.</summary>
  // uint: an int does not convert to it, so SelectMany(Cells) cannot pass the element index as the size.
  public static IEnumerable<(int X, int Y, int Z)> Cells(Node solid, uint size)
  {
    var corners = Corners(solid);
    var min = corners.Aggregate(Vector3.Min) / size;
    var max = corners.Aggregate(Vector3.Max) / size;
    for (var x = (int) MathF.Floor(min.X); x < max.X; x++)
    for (var y = (int) MathF.Floor(min.Y); y < max.Y; y++)
    for (var z = (int) MathF.Floor(min.Z); z < max.Z; z++)
    {
      yield return (x, y, z);
    }
  }

  public static (int X, int Y, int Z) Cell(Vector3 point) => (
    (int) MathF.Floor(point.X / BlockSize), (int) MathF.Floor(point.Y / BlockSize), (int) MathF.Floor(point.Z / BlockSize));

  /// <summary>Valid brushes, unique ids, and no path from any point entity to the outside of the map.</summary>
  public void AssertCompilable()
  {
    foreach (var (kind, nodes) in new[]
             {
               ("solid", Solids), ("side", Solids.SelectMany(s => s.All("side"))), ("entity", Root.All("entity"))
             })
    {
      var ids = nodes.Select(n => n["id"]).ToArray();
      Assert.True(ids.Length == ids.Distinct().Count(), $"Duplicate {kind} ids");
    }

    Assert.All(Solids, solid => Assert.NotEmpty(Cells(solid)));
    Assert.False(Leaks(), "Map leaks");
  }

  public bool Leaks()
  {
    var walls = World.All("solid").SelectMany(Cells).ToHashSet(); // only world brushes seal a map
    var (minX, maxX) = (walls.Min(c => c.X) - 1, walls.Max(c => c.X) + 1);
    var (minY, maxY) = (walls.Min(c => c.Y) - 1, walls.Max(c => c.Y) + 1);
    var (minZ, maxZ) = (walls.Min(c => c.Z) - 1, walls.Max(c => c.Z) + 1);

    var starts = Root.All("entity").Where(e => !e.All("solid").Any()).Select(e => Cell(Vector(e["origin"]))).ToArray();
    Assert.NotEmpty(starts);
    Assert.All(starts, start => Assert.DoesNotContain(start, walls));

    var seen = starts.ToHashSet();
    var queue = new Queue<(int X, int Y, int Z)>(seen);
    while (queue.TryDequeue(out var c))
    {
      if (c.X <= minX || c.X >= maxX || c.Y <= minY || c.Y >= maxY || c.Z <= minZ || c.Z >= maxZ)
      {
        return true;
      }

      foreach (var next in new[]
               {
                 (c.X + 1, c.Y, c.Z), (c.X - 1, c.Y, c.Z), (c.X, c.Y + 1, c.Z), (c.X, c.Y - 1, c.Z), (c.X, c.Y, c.Z + 1), (c.X, c.Y, c.Z - 1)
               })
      {
        if (!walls.Contains(next) && seen.Add(next))
        {
          queue.Enqueue(next);
        }
      }
    }

    return false;
  }
}
