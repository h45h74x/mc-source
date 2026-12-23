using fNbt;
using McSource.Models.Nbt.Blocks.Abstract;
using McSource.Models.Nbt.Enums;
using McSource.Models.Nbt.Schematic;
using McSource.Models.Nbt.Structs;

namespace McSource.Models.Nbt.Blocks
{
  public class SkyboxBlock : SolidBlock
  {
    private static readonly BlockInfo BlockInfo = new BlockInfo("tools", "toolsskybox");
    private static readonly string MaterialPath = BlockInfo.ToPath();

    public SkyboxBlock([NotNull] ISchematic parent, Coordinates coordinates, Dimensions3D dimensions) : base(parent, BlockInfo, coordinates,
      null)
    {
      Translucent = true;
      Dimensions = dimensions;
    }

    public override void Prepare()
    {
    }

    protected override string GetMaterial(McDirection3D pos) => MaterialPath;
  }
}