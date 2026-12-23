using System.Collections.Generic;
using System.Linq;
using McSource.Models.Nbt.BlockEntities;
using McSource.Models.Nbt.Blocks.Abstract;
using McSource.Models.Nbt.Schematic;
using McSource.Models.Nbt.Structs;

namespace McSource.Models.Nbt.Blocks
{
  /// <summary>
  /// Single slab, half a block high. A double slab is a <see cref="SolidBlock"/>.
  /// </summary>
  public class SlabBlock : DetailBlock
  {
    public SlabBlock(ISchematic parent, BlockInfo info, Coordinates coordinates, Config.Block? config,
      BlockEntity? blockEntity = default) : base(parent, info, coordinates, config, blockEntity)
    {
    }

    public override IEnumerable<Box> GetBoxes()
    {
      const int size = Common.Constants.BlockSize;
      var bottom = Info.Properties.Any(p => p.Name == "type" && p.Value == "top") ? size / 2 : 0;
      return new[] {new Box(new Coordinates(0, bottom, 0), new Coordinates(size, bottom + size / 2, size))};
    }
  }
}
