using System.Collections.Generic;
using fNbt;
using McSource.Models.Nbt.BlockEntities;
using McSource.Models.Nbt.Schematic;
using McSource.Models.Nbt.Structs;

namespace McSource.Models.Nbt.Blocks.Abstract
{
  /// <summary>
  /// Minecraft Block data model, built of boxes and serialized as func_detail entities
  /// </summary>
  public class DetailBlock : Block
  {
    public DetailBlock([NotNull] ISchematic parent, [NotNull] BlockInfo info, Coordinates coordinates, [CanBeNull] Config.Block? config,
      [CanBeNull] BlockEntity? blockEntity = default) : base(parent, info, coordinates, config, blockEntity)
    {
      Translucent = true;
    }

    /// <summary>
    /// The boxes this block is built of, inside one block: 0 to <see cref="Common.Constants.BlockSize"/> units
    /// on each axis, with the axes of <see cref="Coordinates"/> (Y up, Z north)
    /// </summary>
    public virtual IEnumerable<Box> GetBoxes()
    {
      const int size = Common.Constants.BlockSize;
      return new[] {new Box(new Coordinates(0, 0, 0), new Coordinates(size, size, size))};
    }
  }
}