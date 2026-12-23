# Mc-Source

Mc-Source is a tool capable of converting Minecraft structures to Source-compatible maps.


## :joystick: Usage

> Mc-Source is currently in beta and does not produce stable results.

1. Download and unpack Mc-Source from the [Releases](https://github.com/h45h74x/mc-source/releases) section. If there is no release yet, [build it from source](#hammer_and_wrench-building-from-source).

2. Download the materials. Custom materials are supported (e.g. for mods), just make sure your configuration file is set up correctly.

3. Run `mc-source my-build.schem` in a terminal. This creates `my-build.vmf` next to the schematic.

4. Open the output `.vmf`-file in Hammer Editor, where the map can be compiled by pressing &lt;F9&gt;.

Mc-Source has support for custom textures and adding new blocks, even for mods. More information can be found [here](./McSource.Models.Config/README.md). 

## :hammer: Options

Mc-Source can be run with multiple command line arguments:

| Argument | Default | Description | Example |
|-|-|-|-|
| `<schematic>` | required | Schematic to convert | `my-build.schem` |
| `-o`, `--output` | next to the schematic | Map file to write | `-o maps/my-build.vmf` |
| `-c`, `--config` | `config.yml` next to the program | Block and texture configuration | `-c modded.yml` |
| `--check-missing-textures` | off | Report textures that do not exist in this game `materials` folder | `--check-missing-textures "C:\GarrysMod\garrysmod\materials"` |
| `-h`, `--help` | | Show the help | |

Persistent configuration, specifically regarding block textures, can be found in the [Configuration README](./McSource.Models.Config/README.md) file.


## :bookmark: Supported formats

Below you can find information about supported source files, including the programs capable of generating the files and extracting structures from the minecraft world. For older minecraft versions, changing block IDs in the `config.yml` configuration file might be required. 

| MC Version | Format | Extension | Compatible Programs |
|-|-|-|-|
| 1.15.+ (tested) | [Sponge Schematic Specification v2](https://github.com/SpongePowered/Schematic-Specification/blob/master/versions/schematic-2.md). Version 3, the default in WorldEdit 7.3 and later, is not supported yet. | `.schem` | WorldEdit (AsyncWorldEdit, FAWE, ...), McEdit, Schematica, BuilderTools |


## :hammer_and_wrench: Building from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then:

```bash
git clone --recurse-submodules https://github.com/h45h74x/mc-source
cd mc-source
dotnet test mc-source.sln
dotnet run --project McSource.Core.Cli -- my-build.schem
```

`./package.sh 0.1.0` builds the release packages into `dist/`. Pushing a tag such as `v0.1.0` publishes them as a GitHub release.


## :magic_wand: Contributing

Pull requests are greatly appreciated. Also, feel free to open an issue for discussing bugs or features.


## :page_facing_up: License

[MIT](./LICENSE). Bundled libraries are listed in [THIRD-PARTY-NOTICES.txt](./THIRD-PARTY-NOTICES.txt).
