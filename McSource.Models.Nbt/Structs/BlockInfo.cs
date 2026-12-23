using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using fNbt;
using fNbt.Tags;
using McSource.Models.Nbt.Properties;
using McSource.Models.Nbt.Schematic;

namespace McSource.Models.Nbt.Structs
{
  public class BlockInfo : IEquatable<BlockInfo>
  {
    /// <summary>Data version of 17w47a. Block names and states before it are different.</summary>
    private const int Flattening = 1451;

    public string Id { get; set; } = string.Empty;
    public string Namespace { get; set; } = "minecraft";
    public ICollection<Property> Properties { get; set; } = Array.Empty<Property>();

    public BlockInfo()
    {
      
    }
    
    public BlockInfo(string ns, string id, ICollection<Property> properties) : this(ns, id)
    {
      Properties = properties;
    }

    public BlockInfo(string ns, string id) : this(id)
    {
      Namespace = ns;
    }

    public BlockInfo(string id, ICollection<Property> properties) : this(id)
    {
      Properties = properties;
    }

    public BlockInfo(string id)
    {
      Id = id;
    }

    public static BlockInfo FromString(string str)
    {
      ICollection<Property> properties = Array.Empty<Property>();
      var propSplit = str.Split('[');
      if (propSplit.Length > 1)
      {
        properties = Property.FromStringList(propSplit[1][..^1]).ToArray();
      }

      var idSplit = propSplit[0].Split(":");
      return idSplit.Length > 1
        ? new BlockInfo(idSplit[0], idSplit[1], properties)
        : new BlockInfo(idSplit[0], properties);
    }

    /// <summary>
    /// Reads the block state notation Minecraft uses in its own files
    /// </summary>
    /// <param name="dataVersion">Of the file. Minecraft takes a file without one for an old one.</param>
    public static BlockInfo FromTag(NbtTag tag, int dataVersion)
    {
      // Since 26.3, a block without properties can be just its name. In a list with other kinds of tags, that is wrapped in a nameless tag.
      if (tag is NbtCompound {Count: 1} wrapper && wrapper.Contains(""))
      {
        tag = wrapper[""]!;
      }

      BlockInfo info;
      if (tag is NbtString name)
      {
        info = FromString(name.Value);
      }
      else
      {
        // 26.3 also renamed these
        var state = (NbtCompound) tag;
        info = FromString((state.Get<NbtString>("id") ?? state.Get<NbtString>("Name"))!.Value);
        var properties = state.Get<NbtCompound>("properties") ?? state.Get<NbtCompound>("Properties");
        if (properties != null)
        {
          info.Properties = properties.Tags.Select(p => new Property(p.Name!, p.StringValue)).ToArray();
        }
      }

      if (dataVersion < Flattening && info.Namespace == "minecraft")
      {
        info.Modernize();
      }

      return info;
    }

    /// <summary>
    /// Translates a state from before Minecraft 1.13, which structure and Litematica files still hold
    /// </summary>
    private void Modernize()
    {
      var properties = Properties.ToDictionary(p => p.Name, p => p.Value);
      var block = LegacyBlocks.Find(Id, properties);
      if (block != null)
      {
        Id = block.Id;
        // The old state wins. The table's "type" is that of one data value, except for double slabs.
        foreach (var property in block.Properties.Where(p => p.Name != "type" || p.Value == "double"))
        {
          if (property.Name == "type" || !properties.ContainsKey(property.Name))
          {
            properties[property.Name] = property.Value;
          }
        }
      }

      if (Id.EndsWith("_slab", StringComparison.Ordinal) && !properties.ContainsKey("type") && properties.TryGetValue("half", out var half))
      {
        properties["type"] = half;
      }

      // Stairs since 1.13 have "waterlogged". Without it, the shape says nothing about the neighbors, drop it to calculate it.
      if (properties.ContainsKey("half") && !properties.ContainsKey("waterlogged"))
      {
        properties.Remove("shape");
      }

      Properties = properties.Select(p => new Property(p.Key, p.Value)).ToArray();
    }

    public string ToPath() => $"{Namespace}/{Id}";
    public override string ToString() => $"{Namespace}:{Id} [{Properties?.Count ?? 0} Props]";

    public bool Equals(BlockInfo? other)
    {
      if (ReferenceEquals(null, other))
      {
        return false;
      }

      if (ReferenceEquals(this, other))
      {
        return true;
      }

      return Id == other.Id && Namespace == other.Namespace && Properties.SequenceEqual(other.Properties);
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

      return Equals((BlockInfo) obj);
    }

    public override int GetHashCode()
    {
      return HashCode.Combine(Id, Namespace, Properties);
    }
  }
}