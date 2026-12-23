using System;

namespace McSource.Models.Nbt
{
  public class Dimensions3D : Dimensions2D, IEquatable<Dimensions3D>
  {
    public int DY { get; set; }

    public Dimensions3D()
    {
    }

    public Dimensions3D(int size)
      : this(size, size, size)
    {
    }
    
    public Dimensions3D(Dimensions3D d) : this(d.DX, d.DY, d.DZ)
    {
    }

    public static Dimensions3D operator +(Dimensions3D d1, Dimensions3D d2)
    {
      d1.DX += d2.DX;
      d1.DY += d2.DY;
      d1.DZ += d2.DZ;
      return d1;
    }

    public static Dimensions3D operator *(Dimensions3D d1, Dimensions3D d2)
    {
      d1.DX *= d2.DX;
      d1.DY *= d2.DY;
      d1.DZ *= d2.DZ;
      return d1;
    }

    public static Dimensions3D operator *(Dimensions3D d1, int amount)
    {
      d1.DX *= amount;
      d1.DY *= amount;
      d1.DZ *= amount;
      return d1;
    }

    public Dimensions3D(int dx, int dy, int dz)
    {
      DY = dy;
      DX = dx;
      DZ = dz;
    }

    public bool IsInBounds(Coordinates c)
    {
      return IsInBounds(c.X, c.Y, c.Z);
    }

    public bool IsInBounds(int x, int y, int z)
    {
      return x >= 0 && y >= 0 && z >= 0 && x < DX && y < DY && z < DZ;
    }

    public bool Equals(Dimensions3D? other)
    {
      if (ReferenceEquals(null, other))
      {
        return false;
      }

      if (ReferenceEquals(this, other))
      {
        return true;
      }

      return base.Equals(other) && DY == other.DY;
    }

    public override bool Equals(object? obj)
    {
      if (ReferenceEquals(null, obj))
      {
        return false;
      }

      if (ReferenceEquals(this, obj))
      {
        return true;
      }

      if (obj.GetType() != this.GetType())
      {
        return false;
      }

      return Equals((Dimensions3D) obj);
    }

    public override int GetHashCode()
    {
      return HashCode.Combine(base.GetHashCode(), DY);
    }

    public override string ToString()
    {
      return $"X: {DX} / Y: {DY} / Z: {DZ}";
    }
  }
}