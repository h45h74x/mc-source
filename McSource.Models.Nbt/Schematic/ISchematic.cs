using System.Collections.Generic;
using McSource.Models.Nbt.Blocks;
using McSource.Models.Nbt.Blocks.Abstract;
using McSource.Models.Nbt.Enums;
using VmfSharp;

namespace McSource.Models.Nbt.Schematic
{
  public interface ISchematic
  {
    public Config.Config Config { get; }
    public Block[,,] Blocks { get; }
    /// <summary>
    /// Map position of the block at 0, 0, 0, in blocks
    /// </summary>
    public Coordinates Offset { get; }
    public Dimensions3D Dimensions { get; }

    public void Add(Block block, int x, int y, int z);
    public Block? GetOrDefault(int x, int y, int z);
    public Block Get(int x, int y, int z);
    public bool TryGet(int x, int y, int z, out Block? block);
    
    public void OnLoaded();

    public Vmf.Map ToModel();
  }
}