using System;
using System.Collections.Generic;
using System.Linq;

namespace McSource.Models.Config
{
  public class Textures
  {
    public IDictionary<string, Namespace> Namespaces { get; set; }

    public Textures(object root) : this((IDictionary<object, object>) root)
    {
    }

    public Textures(IDictionary<object, object> root)
      : this(root.ToDictionary(pair => pair.Key.ToString(), pair => new Namespace(pair.Value)))
    {
    }

    public Textures(IDictionary<string, Namespace> root)
    {
      Namespaces = root;
    }

    /// <summary>
    /// The entry of a block. A slab or stairs without its own entry gets type and texture from its name.
    /// </summary>
    public Block? GetBlock(string ns, string blockId)
    {
      Namespaces.TryGetValue(ns, out var entries);
      if (entries != null && entries.Blocks.TryGetValue(blockId, out var entry))
      {
        return entry;
      }

      var suffix = blockId.LastIndexOf('_');
      var type = suffix < 0 ? null : blockId.Substring(suffix + 1) switch
      {
        "slab" => "slab",
        "stairs" => "stairs",
        _ => null
      };
      if (type == null)
      {
        return null;
      }

      entries ??= new Namespace(new Dictionary<object, object>());
      var material = blockId.Substring(0, suffix);
      var block = new Block(entries, blockId, new Dictionary<object, object> {{"type", type}});

      if (type == "stairs")
      {
        block.Texture = TextureOf(entries, material + "_slab");
      }

      // "stone_brick_slab" is made of "stone_bricks"
      if (material.EndsWith("brick", StringComparison.Ordinal) || material.EndsWith("tile", StringComparison.Ordinal))
      {
        material += "s";
      }

      block.Texture ??= TextureOf(entries, material) ?? new Texture(entries, blockId, material);
      return block;
    }

    private static Texture? TextureOf(Namespace entries, string blockId) =>
      entries.Blocks.TryGetValue(blockId, out var block) ? block.Texture : null;
  }
}