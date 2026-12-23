using System.Collections.Generic;
using McSource.Models.Nbt.Blocks.Abstract;
using McSource.Models.Vmf;
using VmfSharp;
using VmfSharp.Interfaces;

namespace McSource.Models.Nbt.Schematic
{
  /// <summary>
  /// Box of blocks that is drawn as a single brush, with the textures of its first block
  /// </summary>
  public class BlockGroup : IVmfModelConvertible<Solid>
  {
    private readonly SolidBlock _start;

    public Dimensions3D Dimensions { get; }

    public BlockGroup(SolidBlock start, Dimensions3D dimensions, IEnumerable<Block> blocks)
    {
      _start = start;
      Dimensions = dimensions;
      foreach (var block in blocks)
      {
        block.ParentBlockGroup = this;
      }
    }

    public Solid ToModel(IVmfRoot root)
    {
      _start.Resize(Dimensions);
      return _start.ToModel(root);
    }

    public override string ToString() => $"[{Dimensions}] {_start}";
  }
}
