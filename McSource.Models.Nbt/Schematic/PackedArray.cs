namespace McSource.Models.Nbt.Schematic
{
  /// <summary>
  /// Palette indices as Minecraft stores them: packed into longs, lowest bits first
  /// </summary>
  internal static class PackedArray
  {
    /// <summary>
    /// Bits needed per entry for a palette of the given size
    /// </summary>
    public static int GetBits(int paletteSize, int minimum)
    {
      var bits = minimum;
      while (1 << bits < paletteSize)
      {
        bits++;
      }

      return bits;
    }

    /// <param name="spans">Whether an entry may continue in the next long, instead of leaving unused bits</param>
    public static int Get(long[] data, int bits, int index, bool spans)
    {
      var perLong = 64 / bits;
      var position = spans ? (long) index * bits : index / perLong * 64L + index % perLong * bits;
      var word = (int) (position / 64);
      var shift = (int) (position % 64);
      var value = (ulong) data[word] >> shift;
      if (shift + bits > 64)
      {
        value |= (ulong) data[word + 1] << (64 - shift);
      }

      return (int) (value & ((1UL << bits) - 1));
    }
  }
}
