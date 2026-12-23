using System;
using System.Collections.Generic;
using System.Linq;
using fNbt;
using fNbt.Tags;
using McSource.Models.Nbt.BlockEntities;
using McSource.Models.Nbt.Structs;

namespace McSource.Models.Nbt.Schematic
{
  /// <summary>
  /// Deserializes Schematics from .schem NBT files, according to the <a href="https://github.com/SpongePowered/Schematic-Specification/tree/master/versions">Sponge SpongeSchematic Specification</a>
  /// </summary>
  public class SpongeSchematic : Schematic<NbtCompound>
  {
    public SpongeSchematic(Config.Config config) : base(config)
    {
    }

    public SpongeSchematic(Config.Config config, NbtCompound rootTag, Region? region = null) : base(config, rootTag, region)
    {
    }

    /// <summary>
    /// <para>Loads versions 1 to 3 of the format. Version 3 moved everything into nested compounds and renamed some tags.</para>
    /// </summary>
    protected override void LoadFromSource(NbtCompound rootTag)
    {
      var schematic = rootTag.Get<NbtCompound>("Schematic") ?? rootTag;
      var blocks = schematic.Get<NbtCompound>("Blocks") ?? schematic;

      // Sizes are unsigned
      var width = (ushort) Require<NbtShort>(schematic, "Width").Value;
      var height = (ushort) Require<NbtShort>(schematic, "Height").Value;
      var length = (ushort) Require<NbtShort>(schematic, "Length").Value;
      Initialize(width, height, length);

      var palette = Require<NbtCompound>(blocks, "Palette").Tags
        .Cast<NbtInt>()
        .ToDictionary(tag => tag.Value, tag => BlockInfo.FromString(tag.Name!));
      var blockEntities = LoadBlockEntities(blocks);
      var blockData = (blocks.Get<NbtByteArray>("Data") ?? Require<NbtByteArray>(blocks, "BlockData")).Value;

      var i = 0;
      var index = 0;
      while (i < blockData.Length)
      {
        int value = 0, varintLength = 0;

        while (true)
        {
          value |= (blockData[i] & 127) << (varintLength++ * 7);

          if (varintLength > 5)
          {
            throw new ArgumentException("VarInt too big (probably corrupted data)");
          }

          if ((blockData[i++] & 128) != 128)
          {
            break;
          }
        }

        // index = (y * length + z) * width + x
        var x = index % width;
        var z = index / width % length;
        var y = index / width / length;
        blockEntities.TryGetValue(new Coordinates(x, y, z), out var blockEntity);
        Place(x, y, z, palette[value], blockEntity);

        index++;
      }
    }

    private static TTag Require<TTag>(NbtCompound parent, string name) where TTag : NbtTag
    {
      return parent.Get<TTag>(name) ?? throw new ArgumentException($"Not a supported Sponge schematic: '{name}' is missing");
    }

    private static IDictionary<Coordinates, BlockEntity> LoadBlockEntities(NbtCompound blocks)
    {
      var result = new Dictionary<Coordinates, BlockEntity>();
      foreach (var tag in blocks.Get<NbtList>("BlockEntities") ?? blocks.Get<NbtList>("TileEntities") ?? new NbtList())
      {
        var blockEntity = BlockEntity.FromTag((NbtCompound) tag);
        result[blockEntity.Coordinates] = blockEntity;
      }

      return result;
    }
  }
}
