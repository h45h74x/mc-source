using McSource.Models.Nbt.Blocks.Abstract;

namespace McSource.Models.Nbt.Schematic
{
  public static class ISchematicExtensions
  {
    public static bool TryGet(this ISchematic self, Coordinates c, out Block? block)
    {
      if (self.Dimensions.IsInBounds(c))
      {
        block = self.Get(c);
        return true;
      }

      block = null;
      return false;
    }

    public static Block? GetOrDefault(this ISchematic self, Coordinates c)
    {
      return self.TryGet(c, out var block) ? block : default;
    }

    public static Block Get(this ISchematic self, Coordinates c)
    {
      return self.Get(c.X, c.Y, c.Z);
    }

    public static void Add(this ISchematic self, Block block, Coordinates c)
    {
      self.Add(block, c.X, c.Y, c.Z);
    }
  }
}