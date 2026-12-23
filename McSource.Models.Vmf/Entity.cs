using System;
using System.Collections.Generic;
using McSource.Models.Vmf.Abstract;
using VmfSharp;
using VmfSharp.Interfaces;
using VmfSharp.Models;
using VmfSharp.Models.Property;
using VmfSharp.Models.Structs;

namespace McSource.Models.Vmf
{
  public class Entity : VmfIdModel, IVmfRoot
  {
    /// <summary>
    /// Brush of this entity. Null for point entities, which have an <see cref="Origin"/> instead.
    /// </summary>
    public Solid? Solid { get; set; }
    public Vertex? Origin { get; set; }

    /// <summary>
    /// Additional class-specific properties
    /// </summary>
    public IDictionary<string, string> Properties { get; set; } = new Dictionary<string, string>();

    public Editor Editor { get; set; }
    public string ClassName { get; set; }
    
    public Entity(IVmfRoot root, string className) : base(root)
    {
      ClassName = className;
      Editor = Editor.Default(this);
    }

    public override IVmf ToVmf(int indentation)
    {
      var rootTag = new VmfClass("entity");
      rootTag.Value.Add(new VmfInt("id", Id));
      rootTag.Value.Add(new VmfString("classname", ClassName));
      if (!Properties.ContainsKey("spawnflags"))
      {
        rootTag.Value.Add(new VmfInt("spawnflags", 0));
      }

      foreach (var property in Properties)
      {
        rootTag.Value.Add(new VmfString(property.Key, property.Value));
      }

      if (Origin != null)
      {
        rootTag.Value.Add(new VmfString("origin", Origin.Value.ToString()));
      }

      if (Solid != null)
      {
        rootTag.Value.Add(Solid.ToVmf(indentation + 1));
      }

      rootTag.Value.Add(Editor.ToVmf(indentation + 1));
      return rootTag;
    }
    
    public int NewId => Root.NewId;
  }
}