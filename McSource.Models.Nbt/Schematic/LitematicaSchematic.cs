using System;
using System.Linq;
using fNbt;
using fNbt.Tags;
using McSource.Models.Nbt.Structs;

namespace McSource.Models.Nbt.Schematic
{
  /// <summary>
  /// Reads .litematic files of the <a href="https://github.com/maruohon/litematica">Litematica</a> mod. They contain one or more boxes of blocks.
  /// </summary>
  public class LitematicaSchematic : Schematic<NbtCompound>
  {
    public LitematicaSchematic(Config.Config config, NbtCompound rootTag, Region? region = null) : base(config, rootTag, region)
    {
    }

    protected override void LoadFromSource(NbtCompound rootTag)
    {
      var boxes = Require<NbtCompound>(rootTag, "Regions").Tags
        .Cast<NbtCompound>()
        .Select(tag => (Tag: tag, Box: GetBox(tag)))
        .ToArray();
      if (boxes.Length == 0)
      {
        throw new ArgumentException("The schematic is empty");
      }

      var min = new Coordinates(boxes.Min(b => b.Box.Min.X), boxes.Min(b => b.Box.Min.Y), boxes.Min(b => b.Box.Min.Z));
      Initialize(
        boxes.Max(b => b.Box.Max.X) - min.X + 1,
        boxes.Max(b => b.Box.Max.Y) - min.Y + 1,
        boxes.Max(b => b.Box.Max.Z) - min.Z + 1);

      var dataVersion = rootTag.Get<NbtInt>("MinecraftDataVersion")?.Value ?? 0;
      foreach (var (tag, box) in boxes)
      {
        LoadBox(tag, box, min, dataVersion);
      }
    }

    private void LoadBox(NbtCompound tag, Region box, Coordinates origin, int dataVersion)
    {
      var palette = Require<NbtList>(tag, "BlockStatePalette").Select(state => BlockInfo.FromTag(state, dataVersion)).ToArray();
      var data = Require<NbtLongArray>(tag, "BlockStates").Value;

      var bits = PackedArray.GetBits(palette.Length, 2);
      var index = 0;
      for (var y = box.Min.Y; y <= box.Max.Y; y++)
      for (var z = box.Min.Z; z <= box.Max.Z; z++)
      for (var x = box.Min.X; x <= box.Max.X; x++)
      {
        Place(x - origin.X, y - origin.Y, z - origin.Z, palette[PackedArray.Get(data, bits, index++, true)]);
      }
    }

    /// <summary>
    /// A size can be negative, the box then extends from its position in the negative direction
    /// </summary>
    private static Region GetBox(NbtCompound tag)
    {
      var position = ToCoordinates(Require<NbtCompound>(tag, "Position"));
      var size = ToCoordinates(Require<NbtCompound>(tag, "Size"));
      return new Region(position, position + new Coordinates(size.X - Math.Sign(size.X), size.Y - Math.Sign(size.Y), size.Z - Math.Sign(size.Z)));
    }

    private static Coordinates ToCoordinates(NbtCompound tag)
    {
      return new Coordinates(Require<NbtInt>(tag, "x").Value, Require<NbtInt>(tag, "y").Value, Require<NbtInt>(tag, "z").Value);
    }
  }
}
