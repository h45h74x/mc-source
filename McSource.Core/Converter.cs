using System;
using System.IO;
using System.Linq;
using fNbt;
using fNbt.Tags;
using McSource.Logging;
using McSource.Models.Nbt;
using McSource.Models.Nbt.Schematic;
using McSource.Models.Vmf;
using Config = McSource.Models.Config.Config;

namespace McSource.Core
{
  public class Converter
  {
    /// <summary>
    /// Limits of the target game. Exceeding them is reported.
    /// </summary>
    public EngineLimits Limits { get; set; } = EngineLimits.GarrysMod;

    /// <summary>
    /// Converts a schematic file (Sponge, Litematica, Minecraft structure, old Schematica) or a Minecraft world to a .vmf file. Problems are logged.
    /// </summary>
    /// <param name="materialsPath">Game "materials" folder. If set, textures missing from it are reported.</param>
    /// <param name="region">Part of the schematic to convert, relative to its lowest corner. Default: everything. Required for worlds, in world coordinates.</param>
    /// <returns>Whether the map was written</returns>
    public bool Convert(string schematicPath, string outputPath, string configPath, string? materialsPath = null, Region? region = null)
    {
      ISchematic? schematic = null;
      
      var config = Config.FromFile(configPath);
      if (config == null)
      {
        Log.Error("Could not load config");
        return false;
      }
      
      try
      {
        schematic = ReadSchematic(config, schematicPath, region);
      }
      catch (Exception e)
      {
        Log.Error("Could not read schematic file", e);
        return false;
      }

      if (schematic == null)
      {
        Log.Error("Could not read schematic file");
        return false;
      }

      try
      {
        var map = schematic.ToModel();
        AddMapScript(map);
        foreach (var problem in Limits.Check(map))
        {
          Log.Warning(problem);
        }

        if (materialsPath != null)
        {
          LogMissingTextures(map, materialsPath);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
        map.ToFile(outputPath);
      }
      catch (Exception e)
      {
        Log.Error("Could not serialize map to file", e);
        return false;
      }
      
      Log.Info($"Successfully created vmf file '{outputPath}'");
      return true;
    }

    private void AddMapScript(Map map)
    {
      if (Limits.MapScript == null || map.Entities.All(e => e.Solid == null))
      {
        return;
      }

      // At the spawn point, so that the point entity is inside the map
      map.Entities.Add(new Entity(map, "lua_run")
      {
        Origin = map.Entities.First(e => e.ClassName == "info_player_start").Origin,
        Properties = {["spawnflags"] = "1", ["Code"] = Limits.MapScript} // 1: run on map load
      });
    }

    /// <summary>
    /// Picks the format by content, since file extensions are not reliable
    /// </summary>
    private static ISchematic ReadSchematic(Config config, string path, Region? region)
    {
      if (AnvilWorld.IsWorld(path))
      {
        return new AnvilWorld(config, path, region);
      }

      var nbtFile = new NbtFile();
      nbtFile.LoadFromFile(path);
      var root = nbtFile.RootTag;

      if (root.Contains("Regions"))
      {
        return new LitematicaSchematic(config, root, region);
      }

      if (root.Contains("blocks"))
      {
        return new StructureSchematic(config, root, region);
      }

      if (root.Contains("Materials"))
      {
        return new LegacySchematic(config, root, region);
      }

      return new SpongeSchematic(config, root, region);
    }

    private static void LogMissingTextures(Map map, string materialsPath)
    {
      var missing = map.Solids
        .SelectMany(solid => solid.Sides)
        .Select(side => side.Material)
        .Distinct()
        .Where(m => !m.StartsWith("tools/") && !File.Exists(Path.Combine(materialsPath, m + ".vmt")));

      foreach (var material in missing)
      {
        Log.Warning($"Texture file does not exist: '{material}'");
      }
    }
  }
}