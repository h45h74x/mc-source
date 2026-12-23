using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using fNbt;
using fNbt.Tags;
using McSource.Models.Nbt.Properties;

namespace McSource.Models.Nbt.Structs
{
  public class BlockInfo : IEquatable<BlockInfo>
  {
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
    public static BlockInfo FromTag(NbtTag tag)
    {
      // Since 26.3, a block without properties can be just its name. In a list with other kinds of tags, that is wrapped in a nameless tag.
      if (tag is NbtCompound {Count: 1} wrapper && wrapper.Contains(""))
      {
        tag = wrapper[""]!;
      }

      if (tag is NbtString name)
      {
        return FromString(name.Value);
      }

      // 26.3 also renamed these
      var state = (NbtCompound) tag;
      var info = FromString((state.Get<NbtString>("id") ?? state.Get<NbtString>("Name"))!.Value);
      var properties = state.Get<NbtCompound>("properties") ?? state.Get<NbtCompound>("Properties");
      if (properties != null)
      {
        info.Properties = properties.Tags.Select(p => new Property(p.Name!, p.StringValue)).ToArray();
      }

      return info;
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