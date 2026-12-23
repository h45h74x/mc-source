using System;
using System.Collections.Generic;
using System.Linq;
using McSource.Models.Nbt.Enums;
using McSource.Models.Vmf;
using McSource.Models.Vmf.Axis;
using VmfSharp;
using VmfSharp.Interfaces;
using Constants = McSource.Common.Constants;

namespace McSource.Models.Nbt.Face
{
  public class SolidFace : Face
  {
    public SolidFace(Box box, McDirection3D faceDirection, string materialPath)
      : base(box, faceDirection, materialPath)
    {
    }

    /// <summary>
    /// Creates the brush that fills a box
    /// </summary>
    /// <param name="box">In units from the grid origin</param>
    /// <param name="offset">Map position of the grid origin, in blocks</param>
    /// <param name="materials">One per face, in the order of <see cref="McDirection3D"/></param>
    public static Solid ToSolid(IVmfRoot root, Box box, Coordinates offset, IReadOnlyList<string> materials)
    {
      var moved = box.Move(offset * Constants.BlockSize);
      var solid = new Solid(root);
      solid.Sides = materials.Select((material, i) => new SolidFace(moved, (McDirection3D) i, material).ToModel(solid)).ToArray();
      return solid;
    }

    public override Vmf.Side ToModel(IVmfRoot root)
    {
      UAxis uAxis;
      VAxis vAxis;
      Plane plane;

      var coords = Box.Min;
      var pX = Box.Max.X - Box.Min.X;
      var pY = Box.Max.Y - Box.Min.Y;
      var pZ = Box.Max.Z - Box.Min.Z;

      const int translation = 0;
      const double scaling = 0.3125 / 2;

      switch (FaceDirection.ToValve())
      {
        case ValveDirection3D.Bottom:
          uAxis = new UAxis(root, 1, 0, 0, translation, scaling);
          vAxis = new VAxis(root, 0, -1, 0, translation, scaling);

          plane = new Plane(
            root,
            coords.ToVertex(0, 0, pZ),
            coords.ToVertex(0, 0, 0),
            coords.ToVertex(pX, 0, 0)
          );
          break;
        case ValveDirection3D.Top:
          uAxis = new UAxis(root, -1, 0, 0, translation, scaling);
          vAxis = new VAxis(root, 0, -1, 0, translation, scaling);

          plane = new Plane(
            root,
            coords.ToVertex(pX, pY, pZ),
            coords.ToVertex(pX, pY, 0),
            coords.ToVertex(0, pY, 0)
          );
          break;

        case ValveDirection3D.South:
          uAxis = new UAxis(root, 1, 0, 0, translation, scaling);
          vAxis = new VAxis(root, 0, 0, -1, translation, scaling);

          plane = new Plane(
            root,
            coords.ToVertex(pX, 0, 0),
            coords.ToVertex(0, 0, 0),
            coords.ToVertex(0, pY, 0)
          );
          break;
        case ValveDirection3D.North:
          uAxis = new UAxis(root, -1, 0, 0, translation, scaling);
          vAxis = new VAxis(root, 0, 0, -1, translation, scaling);

          plane = new Plane(
            root,
            coords.ToVertex(pX, pY, pZ),
            coords.ToVertex(0, pY, pZ),
            coords.ToVertex(0, 0, pZ)
          );
          break;

        case ValveDirection3D.West:
          uAxis = new UAxis(root, 0, -1, 0, translation, scaling);
          vAxis = new VAxis(root, 0, 0, -1, translation, scaling);

          plane = new Plane(
            root,
            coords.ToVertex(0, 0, 0),
            coords.ToVertex(0, 0, pZ),
            coords.ToVertex(0, pY, pZ)
          );
          break;
        case ValveDirection3D.East:
          uAxis = new UAxis(root, 0, 1, 0, translation, scaling);
          vAxis = new VAxis(root, 0, 0, -1, translation, scaling);

          plane = new Plane(
            root,
            coords.ToVertex(pX, pY, 0),
            coords.ToVertex(pX, pY, pZ),
            coords.ToVertex(pX, 0, pZ)
          );
          break;

        default:
          throw new ArgumentOutOfRangeException();
      }

      return new Vmf.Side(root, plane, uAxis, vAxis)
      {
        Material = MaterialPath
      };
    }
  }
}