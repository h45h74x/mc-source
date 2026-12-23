using System.Globalization;
using System.IO.Compression;
using McSource.Core;
using McSource.Models.Nbt;
using McSource.Models.Vmf;

namespace McSource.Tests;

/// <summary>Converts generated schematics and checks the resulting maps.</summary>
public sealed class ConversionTests : IDisposable
{
  private const string Air = "minecraft:air";
  private static readonly string ConfigPath = Path.Combine(AppContext.BaseDirectory, "config.yml");
  private readonly string _dir = Directory.CreateTempSubdirectory("mcsource-tests").FullName;

  public void Dispose() => Directory.Delete(_dir, true);

  private VmfFile Convert(SchematicFile schematic, string format = "sponge3", Region? region = null)
  {
    var input = Path.Combine(_dir, "build");
    var output = Path.Combine(_dir, "map.vmf");
    if (format.StartsWith("world"))
    {
      // Crosses the borders of chunks, sections and region files
      schematic.SaveWorld(input, int.Parse(format[5..]), -3, 14, -2);
      Region.TryParse($"-3,14,-2,{schematic.Width - 4},{schematic.Height + 13},{schematic.Length - 3}", out region);
    }

    _ = format switch
    {
      var world when world.StartsWith("world") => input,
      "legacy" => schematic.SaveLegacy(input),
      "litematica" => schematic.SaveLitematica(input),
      "structure" => schematic.SaveStructure(input),
      _ => schematic.Save(input, format[^1] - '0')
    };
    Assert.True(new Converter().Convert(input, output, ConfigPath, region: region));
    var vmf = new VmfFile(output);
    vmf.AssertCompilable();
    return vmf;
  }

  private static SchematicFile RandomBuild()
  {
    var random = new Random(1);
    var blocks = new[] { Air, "minecraft:stone", "minecraft:stone", "minecraft:cobblestone", "minecraft:oak_slab", "minecraft:oak_planks" }; // 5 kinds: 3 bits each, some span two longs
    var build = new SchematicFile(7, 4, 5);
    for (var x = 0; x < build.Width; x++)
    for (var y = 0; y < build.Height; y++)
    for (var z = 0; z < build.Length; z++)
    {
      build[x, y, z] = blocks[random.Next(blocks.Length)];
    }

    return build;
  }

  [Theory]
  [InlineData("sponge1")]
  [InlineData("sponge2")]
  [InlineData("sponge3")]
  [InlineData("litematica")]
  [InlineData("structure")]
  [InlineData("legacy")]
  [InlineData("world12")]
  [InlineData("world13")]
  [InlineData("world16")]
  [InlineData("world18")]
  [InlineData("world26")]
  public void EveryVisibleBlockEndsUpInItsPlace(string format)
  {
    var build = RandomBuild();
    var vmf = Convert(build, format);

    var actual = vmf.Solids
      .Where(s => s.All("side").First()["material"] != "tools/toolsskybox")
      .SelectMany(s => VmfFile.Cells(s).Select(cell => (cell, Material: s.All("side").First()["material"])))
      .ToDictionary(c => c.cell, c => c.Material); // throws if two brushes overlap

    for (var x = 0; x < build.Width; x++)
    for (var y = 0; y < build.Height; y++)
    for (var z = 0; z < build.Length; z++)
    {
      // North (-Z) in Minecraft is north (+Y) in Source. The map is centred, with two layers of air on top.
      var cell = (x - build.Width / 2, build.Length - 1 - z - build.Length / 2, y - (build.Height + 2) / 2);
      if (build[x, y, z] == Air)
      {
        Assert.DoesNotContain(cell, actual.Keys);
      }
      else if (!IsHidden(build, x, y, z)) // hidden blocks may be left out, or be part of a neighbor's brush
      {
        Assert.True(actual.TryGetValue(cell, out var material), $"{build[x, y, z]} at {x},{y},{z} is missing");
        Assert.Equal(Material(build[x, y, z]), material);
      }
    }
  }

  private static string Material(string block) => block == "minecraft:oak_slab" ? "minecraft/oak_planks" : block.Replace(':', '/');

  /// <summary>Enclosed by opaque blocks or the sides and bottom of the map.</summary>
  private static bool IsHidden(SchematicFile b, int x, int y, int z) =>
    new[] { (x + 1, y, z), (x - 1, y, z), (x, y + 1, z), (x, y - 1, z), (x, y, z + 1), (x, y, z - 1) }.All(n =>
    {
      var (nx, ny, nz) = n;
      var outside = nx < 0 || ny < 0 || nz < 0 || nx >= b.Width || ny >= b.Height || nz >= b.Length;
      return outside ? ny < b.Height : b[nx, ny, nz] is "minecraft:stone" or "minecraft:cobblestone" or "minecraft:oak_planks";
    });

  [Fact]
  public void PlayerSpawnsStandingOnABlockInDaylight()
  {
    var vmf = Convert(RandomBuild());
    var occupied = vmf.Solids.SelectMany(VmfFile.Cells).ToHashSet();
    var (x, y, z) = VmfFile.Cell(VmfFile.Vector(vmf.Entity("info_player_start")["origin"]));

    Assert.Contains((x, y, z - 1), occupied);
    Assert.DoesNotContain((x, y, z), occupied);
    Assert.DoesNotContain((x, y, z + 1), occupied);
    Assert.NotNull(vmf.Entity("light_environment")["_light"]);
  }

  [Fact]
  public void EqualBlocksMergeIntoOneBrush()
  {
    // A stone floor on top of a hidden layer
    var build = new SchematicFile(5, 2, 4);
    for (var x = 0; x < build.Width; x++)
    for (var z = 0; z < build.Length; z++)
    {
      build[x, 0, z] = "minecraft:cobblestone";
      build[x, 1, z] = "minecraft:stone";
    }

    Assert.Equal(1 + 6, Convert(build).Solids.Count());

    // Two kinds of blocks side by side stay separate
    for (var z = 0; z < build.Length; z++)
    {
      build[0, 1, z] = "minecraft:dirt";
    }

    Assert.Equal(2 + 6, Convert(build).Solids.Count());
  }

  [Fact]
  public void SolidAndEmptyBuildsStillGetASpawn()
  {
    var solid = new SchematicFile(3, 3, 3);
    for (var i = 0; i < 27; i++)
    {
      solid[i % 3, i / 3 % 3, i / 9] = "minecraft:stone";
    }

    Convert(solid).Entity("info_player_start");
    Convert(new SchematicFile(3, 1, 3)).Entity("info_player_start");
  }

  [Fact]
  public void RegionKeepsOnlyTheSelectedBlocks()
  {
    var build = new SchematicFile(5, 1, 5);
    build[1, 0, 3] = "minecraft:stone";
    build[2, 0, 3] = "minecraft:cobblestone";
    build[1, 0, 2] = "minecraft:dirt";

    Assert.True(Region.TryParse("0,0,4,1,0,3", out var region)); // corners in any order
    var vmf = Convert(build, region: region);

    var material = Assert.Single(vmf.Solids.Select(s => s.All("side").First()["material"]), m => m != "tools/toolsskybox");
    Assert.Equal("minecraft/stone", material);
  }

  [Fact]
  public void RegionOutsideTheBuildFails()
  {
    Region.TryParse("10,0,0,12,0,0", out var region);
    var input = new SchematicFile(5, 1, 5).Save(Path.Combine(_dir, "build.schem"));
    Assert.False(new Converter().Convert(input, Path.Combine(_dir, "map.vmf"), ConfigPath, region: region));
  }

  [Fact]
  public void ReadsZippedWorldsBelowSeaLevelButNotOtherDimensions()
  {
    var stone = new SchematicFile(2, 2, 2) { [0, 0, 0] = "minecraft:stone" };
    stone.SaveWorld(Path.Combine(_dir, "zip", "My.World"), 18, 0, -40, 0);
    new SchematicFile(2, 2, 2) { [0, 0, 0] = "minecraft:dirt" }.SaveWorld(Path.Combine(_dir, "zip", "My.World", "DIM1"), 18, 0, -40, 0);
    var zip = Path.Combine(_dir, "world.zip");
    ZipFile.CreateFromDirectory(Path.Combine(_dir, "zip"), zip);

    Region.TryParse("0,-40,0,1,-39,1", out var region);
    foreach (var input in new[] { zip, Path.Combine(_dir, "zip", "My.World"), Path.Combine(_dir, "zip", "My.World", "level.dat") })
    {
      var output = Path.Combine(_dir, "map.vmf");
      Assert.True(new Converter().Convert(input, output, ConfigPath, region: region));
      var material = Assert.Single(new VmfFile(output).Solids.Select(s => s.All("side").First()["material"]), m => m != "tools/toolsskybox");
      Assert.Equal("minecraft/stone", material);
    }
  }

  [Fact]
  public void WorldsNeedARegionThatExists()
  {
    var world = new SchematicFile(2, 2, 2).SaveWorld(Path.Combine(_dir, "world"), 18, 0, 0, 0);
    Region.TryParse("5000,0,5000,5010,10,5010", out var nowhere);
    Assert.False(new Converter().Convert(world, Path.Combine(_dir, "map.vmf"), ConfigPath));
    Assert.False(new Converter().Convert(world, Path.Combine(_dir, "map.vmf"), ConfigPath, region: nowhere));
  }

  [Theory]
  [InlineData("")]
  [InlineData("1,2,3")]
  [InlineData("1,2,3,4,5,x")]
  public void MalformedRegionIsRejected(string text) => Assert.False(Region.TryParse(text, out _));

  [Fact]
  public void RenamedBlockUsesTheSameTexture()
  {
    var build = new SchematicFile(1, 1, 1) { [0, 0, 0] = "minecraft:dirt_path" };
    var materials = Convert(build).Solids.SelectMany(s => s.All("side")).Select(s => s["material"]);
    Assert.Contains("minecraft/grass_path_top", materials);
  }

  [Fact]
  public void MapDoesNotDependOnTheCulture()
  {
    var output = Path.Combine(_dir, "map.vmf");
    Convert(RandomBuild());
    var expected = File.ReadAllBytes(output);

    var original = CultureInfo.CurrentCulture;
    try
    {
      CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");
      Assert.Equal("\u2212", CultureInfo.CurrentCulture.NumberFormat.NegativeSign);
      // Not the Convert helper: only the writer runs under this culture, not the checks
      Assert.True(new Converter().Convert(Path.Combine(_dir, "build"), output, ConfigPath));
    }
    finally
    {
      CultureInfo.CurrentCulture = original;
    }

    Assert.Equal(expected, File.ReadAllBytes(output));
  }

  [Fact]
  public void UnwritableTextureNameKeepsTheExistingMap()
  {
    var input = new SchematicFile(1, 1, 1) { [0, 0, 0] = "minecraft:stone" }.Save(Path.Combine(_dir, "build.schem"));
    var config = Path.Combine(_dir, "config.yml");
    File.WriteAllText(config, "materialsPath: x\ntextures:\n  minecraft:\n    stone:\n      texture: 'a\"b'\n");
    var output = Path.Combine(_dir, "map.vmf");
    File.WriteAllText(output, "old map");

    Assert.False(new Converter().Convert(input, output, config));
    Assert.Equal("old map", File.ReadAllText(output));
  }

  [Fact]
  public void LeakCheckNoticesAMissingWall()
  {
    var vmf = Convert(new SchematicFile(2, 2, 2));
    Assert.False(vmf.Leaks());
    vmf.World.Children.Remove(vmf.World.All("solid").First());
    Assert.True(vmf.Leaks());
  }

  [Fact]
  public void WarnsOnlyWhenAMapExceedsTheEngineLimits()
  {
    var build = new SchematicFile(820, 1, 1) { [0, 0, 0] = "minecraft:stone" };
    var path = build.Save(Path.Combine(_dir, "long.schem"));
    var log = new StringWriter();
    var original = Console.Out;
    Console.SetOut(log);
    try
    {
      new Converter().Convert(path, Path.Combine(_dir, "map.vmf"), ConfigPath);
      Assert.Contains("too large for Garry's Mod", log.ToString());
      log.GetStringBuilder().Clear();

      Region.TryParse("0,0,0,799,0,0", out var region);
      new Converter().Convert(path, Path.Combine(_dir, "map.vmf"), ConfigPath, region: region);
      Assert.DoesNotContain("Garry's Mod", log.ToString());

      new Converter { Limits = new EngineLimits("Tiny", 16384, 3, 100) }.Convert(path, Path.Combine(_dir, "map.vmf"), ConfigPath, region: region);
      Assert.Contains("7 brushes, Tiny allows about 3", log.ToString());
    }
    finally
    {
      Console.SetOut(original);
    }
  }
}
