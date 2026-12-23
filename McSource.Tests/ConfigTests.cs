using McSource.Models.Config;
using McSource.Models.Config.Enums;

namespace McSource.Tests;

/// <summary>Slab and stair entries, resolved with the shipped config.yml.</summary>
public class ConfigTests
{
  private readonly Textures _textures = Config.FromFile(Path.Combine(AppContext.BaseDirectory, "config.yml"))!.Textures;

  private string? Texture(Block block, SidePosition side) => block.Texture!.Get("default", "default", "default", side);

  [Theory]
  [InlineData("cobblestone_slab", BlockType.Slab, "cobblestone")]
  [InlineData("stone_brick_stairs", BlockType.Stairs, "stone_bricks")]
  [InlineData("deepslate_tile_slab", BlockType.Slab, "deepslate_tiles")]
  [InlineData("end_stone_brick_slab", BlockType.Slab, "end_bricks")]
  [InlineData("cherry_stairs", BlockType.Stairs, "cherry_planks")]
  [InlineData("waxed_cut_copper_stairs", BlockType.Stairs, "cut_copper")]
  [InlineData("quartz_stairs", BlockType.Stairs, "quartz_block_side")]
  [InlineData("sandstone_slab", BlockType.Slab, "sandstone")]
  [InlineData("smooth_sandstone_slab", BlockType.Slab, "sandstone_top")]
  [InlineData("smooth_sandstone_stairs", BlockType.Stairs, "sandstone_top")]
  [InlineData("smooth_red_sandstone_slab", BlockType.Slab, "red_sandstone_top")]
  [InlineData("smooth_red_sandstone_stairs", BlockType.Stairs, "red_sandstone_top")]
  public void SlabsAndStairsGetTheTextureOfTheirMaterial(string id, BlockType type, string side)
  {
    var block = _textures.GetBlock("minecraft", id)!;

    Assert.Equal(type, block.Type);
    Assert.Equal(side, Texture(block, SidePosition.Front));
  }

  [Fact]
  public void SlabsOfModsNeedNoConfiguration()
  {
    var block = _textures.GetBlock("somemod", "marble_slab")!;

    Assert.Equal(BlockType.Slab, block.Type);
    Assert.Equal("marble", Texture(block, SidePosition.Top));
    Assert.Null(_textures.GetBlock("somemod", "marble"));
  }

  [Fact]
  public void AnExplicitEntryWins()
  {
    var textures = Config.FromStream(new StringReader("""
      materialsPath: x
      textures:
        minecraft:
          odd_slab: { texture: own }
          odd: { texture: base }
      """))!.Textures;

    var block = textures.GetBlock("minecraft", "odd_slab")!;

    Assert.Equal(BlockType.Block, block.Type);
    Assert.Equal("own", Texture(block, SidePosition.Top));
  }
}
