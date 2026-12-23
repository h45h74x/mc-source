using System;
using System.Diagnostics;
using System.IO;
using McSource.Logging;

namespace McSource.Core.Cli
{
  public class Program
  {
    private const string Usage = @"Converts a Minecraft schematic (.schem) to a Source engine map (.vmf).

Usage: mc-source <schematic> [options]

  -o, --output <file>                Map to write (default: next to the schematic, with .vmf extension)
  -c, --config <file>                Block and texture configuration (default: config.yml next to mc-source)
  --check-missing-textures <folder>  Report textures that do not exist in this game ""materials"" folder
  -h, --help                         Show this help";

    /// <returns>0 on success, 1 if the conversion failed, 2 on wrong usage</returns>
    public static int Main(string[] args)
    {
      string? input = null, output = null, materials = null;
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

        if (arg is not ("-o" or "--output" or "-c" or "--config" or "--check-missing-textures"))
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
          default:
            materials = args[i];
            break;
        }
      }

      if (input == null)
      {
        return WrongUsage("No schematic given");
      }

      output ??= Path.ChangeExtension(input, ".vmf");
      Log.Info($"Converting '{input}'");

      var stopwatch = Stopwatch.StartNew();
      var success = new Converter().Convert(input, output, config, materials);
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
