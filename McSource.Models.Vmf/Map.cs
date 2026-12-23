using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using McSource.Models.Vmf.Abstract;
using VmfSharp;
using VmfSharp.Interfaces;

namespace McSource.Models.Vmf
{
  /// <summary>
  /// <para>DTO for a Map according to the Valve Map Format. </para>
  /// <para>Source: <a href="https://developer.valvesoftware.com/wiki/Valve_Map_Format">Valve Developer Community</a></para>
  /// </summary>
  public class Map : IVmfSerializableRoot
  {
    public VersionInfo VersionInfo { get; set; }
    public VisGroups VisGroups { get; set; }
    public ViewSettings ViewSettings { get; set; }
    private World? _world;

    // Created on first read, not in the constructor: a World takes an id, and ToModel assigns its own last
    public World World
    {
      get => _world ??= new World(this);
      set => _world = value;
    }

    public Cordon Cordon { get; set; }

    public ICollection<Entity> Entities { get; set; } = Array.Empty<Entity>();

    /// <summary>
    /// All brushes, including those of entities
    /// </summary>
    public IEnumerable<Solid> Solids => World.Solids.Concat(Entities.Where(e => e.Solid != null).Select(e => e.Solid!));

    public Map()
    {
      Cordon = new Cordon(this);
      VisGroups = new VisGroups(this);
      VersionInfo = new VersionInfo(this);
      ViewSettings = new ViewSettings(this);
    }
    
    public Map(World world) : this()
    {
      World = world;
    }
    
    #region IVmfRoot

    private int _idCounter;

    public int NewId => ++_idCounter;
    
    public void ToFile(string filePath)
    {
      var classes = new List<IVmfSerializable>();
      classes.Add(VersionInfo);
      classes.Add(VisGroups);
      classes.Add(ViewSettings);
      classes.Add(World);
      classes.AddRange(Entities);
      classes.Add(Cordon);

      // All text first: a value VMF cannot hold must not truncate an existing map
      var texts = classes.Select(v => v.ToVmf(0).ToString()).ToList();

      using StreamWriter outfile = new StreamWriter(filePath);
      foreach (var text in texts)
      {
        outfile.WriteLine(text);
      }
    }

    #endregion
  }
}