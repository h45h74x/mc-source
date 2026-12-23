using McSource.Models.Nbt.Blocks;
using McSource.Models.Nbt.Enums;
using McSource.Models.Vmf;
using VmfSharp;
using VmfSharp.Interfaces;

namespace McSource.Models.Nbt.Face
{
  public abstract class Face : IVmfModelConvertible<Vmf.Side>
  {
    /// <summary>
    /// Brush this is a face of, in map units
    /// </summary>
    public Box Box { get; }

    public McDirection3D FaceDirection { get; set; }

    public string MaterialPath { get; set; } = "tools/toolsnodraw";

    protected Face(Box box, McDirection3D faceDirection)
    {
      Box = box;
      FaceDirection = faceDirection;
    }

    protected Face(Box box, McDirection3D faceDirection, string materialPath)
      : this(box, faceDirection)
    {
      MaterialPath = materialPath;
    }

    public abstract Side ToModel(IVmfRoot root);
  }
}