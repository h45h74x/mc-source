using fNbt;
using fNbt.Tags;

namespace McSource.Models.Nbt.Schematic
{
  /// <summary>
  /// Reads <a href="https://minecraft.wiki/w/Schematic_file_format">.schematic</a> files, which MCEdit, Schematica and WorldEdit used before Minecraft 1.13
  /// </summary>
  public class LegacySchematic : Schematic<NbtCompound>
  {
    public LegacySchematic(Config.Config config, NbtCompound rootTag, Region? region = null) : base(config, rootTag, region)
    {
    }

    protected override void LoadFromSource(NbtCompound rootTag)
    {
      var width = Require<NbtShort>(rootTag, "Width").Value;
      var height = Require<NbtShort>(rootTag, "Height").Value;
      var length = Require<NbtShort>(rootTag, "Length").Value;
      Initialize(width, height, length);

      var ids = Require<NbtByteArray>(rootTag, "Blocks").Value;
      var data = Require<NbtByteArray>(rootTag, "Data").Value;
      var highBits = rootTag.Get<NbtByteArray>("AddBlocks")?.Value;
      for (var i = 0; i < ids.Length; i++)
      {
        Place(i % width, i / width / length, i / width % length, LegacyBlocks.Get(ids, highBits, i, data[i]));
      }
    }
  }
}
