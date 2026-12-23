using System;
using System.Diagnostics;
using System.IO;
using McSource.Logging;
using McSource.Models.Nbt;

namespace McSource.Core.Cli
{
  public class Program
  {
    private const string Usage = @"Converts a Minecraft build (.schem, .schematic, .litematic, structure .nbt) or world (folder or .zip) to a Source engine map (.vmf).

Usage: mc-source <schematic or world> [options]

  -o, --output <file>                Map to write (default: next to the input, with .vmf extension)
  -c, --config <file>                Block and texture configuration (default: config.yml next to mc-source)
  -r, --region <x,y,z,x,y,z>         Convert only the box between these two corners, both included. Counted in blocks
                                     from the lowest corner of the schematic, which is 0,0,0.
                                     Required for worlds, in the coordinates that F3 shows in the game
  --check-missing-textures <folder>  Report textures that do not exist in this game ""materials"" folder
  -h, --help                         Show this help";

    /// <returns>0 on success, 1 if the conversion failed, 2 on wrong usage</returns>
    public static int Main(string[] args)
    {
      string? input = null, output = null, materials = null;
      Region? region = null;
      var config = Path.Combine(AppContext.BaseDirectory, "config.yml");

      for (var i = 0; i < args.Length; i++)
      {
        var arg = args[i];
        if (arg is "-h" or "--help")
        {
          Console.WriteLine(Usage);
          return 0;
        }

        if (!arg.StartsWith('-'))
        {
          if (input != null)
          {
            return WrongUsage($"Unexpected argument '{arg}'");
          }

          input = arg;
          continue;
        }

        if (arg is not ("-o" or "--output" or "-c" or "--config" or "-r" or "--region" or "--check-missing-textures"))
        {
          return WrongUsage($"Unknown option '{arg}'");
        }

        if (++i == args.Length)
        {
          return WrongUsage($"Option '{arg}' needs a value");
        }

        switch (arg)
        {
          case "-o" or "--output":
            output = args[i];
            break;
          case "-c" or "--config":
            config = args[i];
            break;
          case "-r" or "--region":
            if (!Region.TryParse(args[i], out region))
            {
              return WrongUsage($"'{args[i]}' is not a region. Example: 0,0,0,15,10,15");
            }

            break;
          default:
            materials = args[i];
            break;
        }
      }

      if (input == null)
      {
        return WrongUsage("No schematic or world given");
      }

      // Folder names may contain dots, which are not extensions
      output ??= Directory.Exists(input) ? Path.TrimEndingDirectorySeparator(input) + ".vmf" : Path.ChangeExtension(input, ".vmf");
      Log.Info($"Converting '{input}'");

      var stopwatch = Stopwatch.StartNew();
      var success = new Converter().Convert(input, output, config, materials, region);
      Log.Info($"The conversion process took {(int)stopwatch.Elapsed.TotalMinutes:D2}min {stopwatch.Elapsed.Seconds:D2}s.");
      return success ? 0 : 1;
    }

    private static int WrongUsage(string problem)
    {
      Console.Error.WriteLine($"{problem}\n\n{Usage}");
      return 2;
    }
  }
}
