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
| `<schematic or world>` | required | Schematic, or world folder or `.zip` | `my-build.schem` |
| `-o`, `--output` | next to the schematic | Map file to write | `-o maps/my-build.vmf` |
| `-c`, `--config` | `config.yml` next to the program | Block and texture configuration | `-c modded.yml` |
| `-r`, `--region` | everything | Convert only the box between two corners, both included. Counted in blocks from the lowest corner of the schematic, which is `0,0,0`. Required for worlds, in the coordinates that F3 shows in the game | `-r 0,0,0,63,40,63` |
| `--check-missing-textures` | off | Report textures that do not exist in this game `materials` folder | `--check-missing-textures "C:\GarrysMod\garrysmod\materials"` |
| `-h`, `--help` | | Show the help | |

Mc-Source warns if a map is probably too big for Garry's Mod to compile. Use `--region` to convert a smaller part.

Every map gets a player spawn on the highest free block near its center, and sunlight.

Half a block is 20 units, but a Source player only steps up 18. A Garry's Mod map with brush entities (slabs, stairs, doors, ...) therefore contains one `lua_run` entity that sets the step height to 20, so that players walk up stairs and slabs:

- The setting applies to the whole map.
- A gamemode or addon can override it.
- You can delete the entity in Hammer.

**This has not been tested in the game yet.**

Persistent configuration, specifically regarding block textures, can be found in the [Configuration README](./McSource.Models.Config/README.md) file.


## :bookmark: Supported formats

Below you can find information about supported source files, including the programs capable of generating the files and extracting structures from the minecraft world. For older minecraft versions, changing block IDs in the `config.yml` configuration file might be required. 

| MC Version | Format | Extension | Compatible Programs |
|-|-|-|-|
| 1.15.+ (tested) | [Sponge Schematic Specification](https://github.com/SpongePowered/Schematic-Specification) v1, v2 and v3 | `.schem` | WorldEdit (AsyncWorldEdit, FAWE, ...), McEdit, Schematica, BuilderTools |
| 1.13+ | [Litematica](https://github.com/maruohon/litematica) | `.litematic` | Litematica |
| 1.12+ (tested) | [Structure file](https://minecraft.wiki/w/Structure_file) | `.nbt` | Minecraft structure blocks |
| up to 1.12 | [Schematic](https://minecraft.wiki/w/Schematic_file_format) | `.schematic` | Schematica, MCEdit, old WorldEdit |
| 1.2+ (tested with 1.8 to 26.3) | Java Edition world | folder, `.zip` | Minecraft |

Slabs and stairs have their real shape, including corner stairs. Doors, fences, panes and other shaped blocks are still full cubes. Plants, redstone dust and other thin blocks are left out for now.

To convert part of a world, note the coordinates of two opposite corners in the game (F3) and pass them as region:

```
mc-source ~/.minecraft/saves/MyWorld --region -50,60,-50,50,120,50
```

This reads the Overworld. For another dimension, pass its folder inside the world.


## :hammer_and_wrench: Building from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then:

```bash
git clone --recurse-submodules https://github.com/h45h74x/mc-source
cd mc-source
dotnet test mc-source.sln
dotnet run --project McSource.Core.Cli -- my-build.schem
```

Run `samples/fetch.sh` once to also test with real Minecraft files. Their sources are listed in [samples/sources.tsv](./samples/sources.tsv).

`./package.sh 0.1.0` builds the release packages into `dist/`. Pushing a tag such as `v0.1.0` publishes them as a GitHub release.


## :magic_wand: Contributing

Pull requests are greatly appreciated. Also, feel free to open an issue for discussing bugs or features.


## :page_facing_up: License

[MIT](./LICENSE). Bundled libraries are listed in [THIRD-PARTY-NOTICES.txt](./THIRD-PARTY-NOTICES.txt).
