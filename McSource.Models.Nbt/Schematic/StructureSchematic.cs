using System.Linq;
using fNbt;
using fNbt.Tags;
using McSource.Models.Nbt.Structs;

namespace McSource.Models.Nbt.Schematic
{
  /// <summary>
  /// Reads .nbt files saved by Minecraft's <a href="https://minecraft.wiki/w/Structure_file">structure blocks</a>
  /// </summary>
  public class StructureSchematic : Schematic<NbtCompound>
  {
    public StructureSchematic(Config.Config config, NbtCompound rootTag, Region? region = null) : base(config, rootTag, region)
    {
    }

    protected override void LoadFromSource(NbtCompound rootTag)
    {
      var size = ToCoordinates(Require<NbtList>(rootTag, "size"));
      Initialize(size.X, size.Y, size.Z);

      // Structures with random variants have several palettes, the first is as good as any
      var paletteTag = rootTag.Get<NbtList>("palette") ?? (NbtList) Require<NbtList>(rootTag, "palettes")[0];
      var dataVersion = rootTag.Get<NbtInt>("DataVersion")?.Value ?? 0;
      var palette = paletteTag.Select(state => BlockInfo.FromTag(state, dataVersion)).ToArray();

      foreach (var block in Require<NbtList>(rootTag, "blocks").Cast<NbtCompound>())
      {
        var position = ToCoordinates(Require<NbtList>(block, "pos"));
        Place(position.X, position.Y, position.Z, palette[Require<NbtInt>(block, "state").Value]);
      }
    }

    private static Coordinates ToCoordinates(NbtList tag)
    {
      return new Coordinates(tag.Select(value => ((NbtInt) value).Value).ToArray());
    }
  }
}
