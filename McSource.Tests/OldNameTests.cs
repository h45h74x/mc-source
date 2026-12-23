using fNbt;
using McSource.Models.Nbt.Schematic;
using McSource.Models.Nbt.Structs;
using Config = McSource.Models.Config.Config;

namespace McSource.Tests;

/// <summary>Block names from before 1.13 in named palettes: structure and Litematica files</summary>
public sealed class OldNameTests : ConversionTestBase
{
  private const int Old = 1343; // 1.12.2
  private const int Modern = 3953; // 1.21

  private static readonly Config Config = Config.FromFile(ConfigPath)!;

  [Theory]
  [InlineData("wooden_slab[variant=birch,half=top]", "birch_slab", "type=top")]
  [InlineData("stone_slab[variant=cobblestone,half=bottom]", "cobblestone_slab", "type=bottom")]
  [InlineData("stone_slab[variant=wood_old,half=top]", "petrified_oak_slab", "type=top")]
  [InlineData("stone_slab2[variant=red_sandstone,half=top]", "red_sandstone_slab", "type=top")]
  [InlineData("double_stone_slab[variant=brick,seamless=false]", "brick_slab", "type=double")]
  [InlineData("double_stone_slab[variant=stone,seamless=true]", "smooth_stone", "variant=stone")]
  [InlineData("planks[variant=birch]", "birch_planks", "")]
  [InlineData("log[variant=spruce,axis=x]", "spruce_log", "axis=x")]
  [InlineData("log2[variant=dark_oak,axis=none]", "dark_oak_wood", "")]
  [InlineData("wool[color=red]", "red_wool", "")]
  [InlineData("stained_hardened_clay[color=silver]", "light_gray_terracotta", "")]
  [InlineData("stonebrick[variant=mossy_stonebrick]", "mossy_stone_bricks", "")]
  [InlineData("brick_block", "bricks", "")]
  [InlineData("grass[snowy=true]", "grass_block", "snowy=true")]
  [InlineData("skull[facing=up,nodrop=false]", "skeleton_skull", "")]
  [InlineData("skull[facing=west,nodrop=false]", "skeleton_wall_skull", "facing=west")]
  [InlineData("red_mushroom_block[variant=all_stem]", "mushroom_stem", "")]
  [InlineData("quartz_block[variant=lines_x]", "quartz_pillar", "axis=x")]
  [InlineData("torch[facing=west]", "wall_torch", "facing=west")]
  [InlineData("torch[facing=up]", "torch", "facing=up")]
  [InlineData("lit_furnace[facing=south]", "furnace", "lit=true,facing=south")]
  [InlineData("stone_stairs[facing=east,half=top,shape=straight]", "cobblestone_stairs", "facing=east,half=top")]
  [InlineData("standing_sign[rotation=4]", "oak_sign", "rotation=4")]
  [InlineData("trapdoor[half=top,facing=east]", "trapdoor", "half=top")] // config.yml knows the old name only
  public void OldNamesBecomeTheModernBlock(string state, string id, string properties)
  {
    foreach (var block in Read(state, Old))
    {
      Assert.Equal(id, block.Id);
      var actual = block.Properties.ToDictionary(p => p.Name, p => p.Value);
      foreach (var expected in properties.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=')))
      {
        Assert.Equal(expected[1], actual[expected[0]]);
      }

      Assert.DoesNotContain("shape", actual.Keys);
    }
  }

  /// <summary>Names that both worlds have, with another meaning. Without properties where Minecraft has none.</summary>
  [Theory]
  [InlineData("grass[snowy=false]", "grass_block", "grass", "air")] // short grass, which config.yml ignores
  [InlineData("stone[variant=granite]", "granite", "stone", "stone")]
  [InlineData("dirt[variant=coarse_dirt,snowy=false]", "coarse_dirt", "dirt", "dirt")]
  [InlineData("sand[variant=red_sand]", "red_sand", "sand", "sand")]
  [InlineData("sandstone[type=smooth_sandstone]", "cut_sandstone", "sandstone", "sandstone")]
  [InlineData("snow", "snow_block", "snow[layers=1]", "snow")]
  [InlineData("snow", "snow_block", "snow", "snow")]
  [InlineData("pumpkin[facing=north]", "carved_pumpkin", "pumpkin", "pumpkin")]
  [InlineData("stone_slab[variant=stone,half=bottom]", "smooth_stone_slab", "stone_slab[type=bottom]", "stone_slab")]
  [InlineData("stone_stairs[facing=east,half=bottom]", "cobblestone_stairs", "stone_stairs[facing=east,half=bottom]", "stone_stairs")]
  public void SharedNamesKeepTheirModernMeaning(string oldState, string oldId, string modernState, string modernId)
  {
    Assert.All(Read(oldState, Old), block => Assert.Equal(oldId, block.Id));
    Assert.All(Read(modernState, Modern), block => Assert.Equal(modernId, block.Id));
  }

  /// <summary>A property that only one of the two worlds has decides for that world</summary>
  [Theory]
  [InlineData("grass", "air")] // short grass, which config.yml ignores
  [InlineData("snow[layers=1]", "snow")]
  [InlineData("pumpkin", "pumpkin")]
  [InlineData("stone_stairs[facing=east,half=bottom,waterlogged=false]", "stone_stairs")]
  public void ModernStatesStayWithoutADataVersion(string state, string id)
  {
    Assert.All(Read(state, null), block => Assert.Equal(id, block.Id));
  }

  [Fact]
  public void AFileWithoutDataVersionIsOld()
  {
    Assert.All(Read("planks[variant=oak]", null), block => Assert.Equal("oak_planks", block.Id));
  }

  [Theory]
  [InlineData("structure")]
  [InlineData("litematica")]
  public void OldBlocksGetTheirTextureAndShape(string format)
  {
    var schematic = new SchematicFile(4, 1, 1);
    schematic[0, 0, 0] = "minecraft:planks[variant=birch]";
    schematic[1, 0, 0] = "minecraft:wooden_slab[variant=oak,half=bottom]";
    schematic[2, 0, 0] = "minecraft:grass[snowy=false]";
    schematic[3, 0, 0] = "minecraft:brick_block";

    var vmf = Convert(schematic, format);
    // Half blocks: the slab fills the lower half of the second block, the others are full
    var filled = vmf.Solids
      .Where(s => s.All("side").First()["material"] != "tools/toolsskybox")
      .SelectMany(s => VmfFile.Cells(s, 20))
      .ToList();
    Assert.Equal(28, filled.Count);
    var min = filled.Min(c => c.X);
    Assert.All(filled.Where(c => c.X - min is 2 or 3), c => Assert.Equal(-2, c.Z));

    var materials = string.Join(' ', File.ReadAllLines(Path.Combine(Dir, "map.vmf")).Where(l => l.Contains("\"material\"")));

    foreach (var expected in new[] {"minecraft/birch_planks", "minecraft/oak_planks", "minecraft/grass_block_top", "minecraft/bricks"})
    {
      Assert.Contains(expected, materials);
    }

    Assert.DoesNotContain("minecraft/planks", materials);
    Assert.DoesNotContain("wooden_slab", materials);
  }

  /// <summary>Lines of the table: the name from before 1.13 and the block it becomes</summary>
  private static IEnumerable<(string Old, string New)> Table()
  {
    using var reader = new StreamReader(typeof(StructureSchematic).Assembly.GetManifestResourceStream("legacy-blocks.txt")!);
    while (reader.ReadLine() is { } line)
    {
      var parts = line.Split(' ');
      foreach (var old in line.StartsWith('#') ? [] : parts.Skip(2))
      {
        yield return (BlockInfo.FromString(old).Id, BlockInfo.FromString(parts[1]).Id);
      }
    }
  }

  private static bool Configured(string id) => Config.Textures.GetBlock("minecraft", id) != null;

  [Fact]
  public void EveryTargetHasAConfigEntryOrIsAKnownGap()
  {
    var gaps = Table().Select(t => t.New).Where(id => !Configured(id)).Distinct().Order(StringComparer.Ordinal);

    // These get the material that has their name. A block that gets an entry may stay on the list.
    Assert.Empty(gaps.Except(KnownGaps.Split(' ', StringSplitOptions.RemoveEmptyEntries)));
  }

  [Fact]
  public void NoOldNameLosesItsConfigEntry()
  {
    var lost = Table().Where(t => Configured(t.Old) && !Configured(t.New)).Select(t => t.Old).Distinct();

    // These blocks had the entry of their old base block, which now belongs to one variant only. The material that
    // has their name is right for them. "bed" has textures per part, which the converter does not set yet.
    // config.yml knows "trapdoor", "waterlily" and the redstone wall torch by their old names only, so the table keeps those.
    Assert.Empty(lost.Except("anvil bed double_stone_slab prismarine red_sandstone sandstone".Split(' ')));
  }

  private const string KnownGaps =
    "acacia_planks acacia_wood birch_planks birch_wood black_carpet black_concrete black_concrete_powder " +
    "black_stained_glass_pane black_terracotta black_wool blue_carpet blue_concrete blue_concrete_powder " +
    "blue_stained_glass_pane blue_terracotta blue_wool bricks brown_carpet brown_concrete " +
    "brown_concrete_powder brown_stained_glass_pane brown_terracotta brown_wool chipped_anvil " +
    "chiseled_red_sandstone chiseled_sandstone cut_red_sandstone cut_sandstone cyan_carpet cyan_concrete " +
    "cyan_concrete_powder cyan_stained_glass_pane cyan_terracotta cyan_wool damaged_anvil dark_oak_planks " +
    "dark_oak_sapling dark_oak_wood gray_carpet gray_concrete gray_concrete_powder gray_stained_glass_pane " +
    "gray_terracotta gray_wool green_carpet green_concrete green_concrete_powder green_stained_glass_pane " +
    "green_terracotta green_wool infested_chiseled_stone_bricks infested_cobblestone " +
    "infested_cracked_stone_bricks infested_mossy_stone_bricks infested_stone infested_stone_bricks " +
    "jack_o_lantern jungle_planks jungle_wood light_blue_carpet light_blue_concrete " +
    "light_blue_concrete_powder light_blue_stained_glass_pane light_blue_terracotta light_blue_wool " +
    "light_gray_carpet light_gray_concrete light_gray_concrete_powder light_gray_glazed_terracotta " +
    "light_gray_shulker_box light_gray_stained_glass light_gray_stained_glass_pane light_gray_terracotta " +
    "light_gray_wool lime_carpet lime_concrete lime_concrete_powder lime_stained_glass_pane " +
    "lime_terracotta lime_wool magenta_carpet magenta_concrete magenta_concrete_powder " +
    "magenta_stained_glass_pane magenta_terracotta magenta_wool mossy_cobblestone_wall moving_piston mushroom_stem " +
    "oak_planks oak_pressure_plate oak_wood orange_carpet orange_concrete orange_concrete_powder " +
    "orange_stained_glass_pane orange_terracotta orange_wool pink_carpet pink_concrete " +
    "pink_concrete_powder pink_stained_glass_pane pink_terracotta pink_wool prismarine_bricks " +
    "purple_carpet purple_concrete purple_concrete_powder purple_stained_glass_pane purple_terracotta " +
    "purple_wool red_bed red_carpet red_concrete red_concrete_powder red_sand red_stained_glass_pane " +
    "red_terracotta red_wool redstone_ore redstone_wall_torch skeleton_skull skeleton_wall_skull smooth_quartz snow snow_block " +
    "spruce_planks spruce_wood stone_bricks white_banner white_carpet white_concrete white_concrete_powder " +
    "white_stained_glass_pane white_terracotta white_wall_banner white_wool yellow_carpet yellow_concrete " +
    "yellow_concrete_powder yellow_stained_glass_pane yellow_terracotta yellow_wool";

  /// <summary>One block of the state, read from a structure file and from a Litematica file</summary>
  private IEnumerable<BlockInfo> Read(string state, int? dataVersion)
  {
    var schematic = new SchematicFile(2, 1, 1);
    schematic[0, 0, 0] = schematic[1, 0, 0] = "minecraft:" + state;
    var path = Path.Combine(Dir, "build");

    var file = new NbtFile();
    file.LoadFromFile(schematic.SaveStructure(path, dataVersion));
    var structure = new StructureSchematic(Config, file.RootTag).Blocks.OfType<McSource.Models.Nbt.Blocks.Abstract.Block>().First(b => b.Coordinates.X == 0).Info;

    file = new NbtFile();
    file.LoadFromFile(schematic.SaveLitematica(path, dataVersion));
    var litematica = new LitematicaSchematic(Config, file.RootTag).Blocks.OfType<McSource.Models.Nbt.Blocks.Abstract.Block>().First(b => b.Coordinates.X == 0).Info;

    return [structure, litematica];
  }
}
