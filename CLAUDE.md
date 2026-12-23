# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Mc-Source converts Minecraft structures (Sponge `.schem` v1-v3, Litematica `.litematic`, vanilla structure `.nbt`, pre-1.13 `.schematic`, and regions of Java worlds) into Source engine `.vmf` maps for Hammer, primarily for Garry's Mod. Beta quality.

## Build / run

```bash
git submodule update --init      # libs/fNbt and libs/vmfSharp, both forks/repos of the owner
dotnet build mc-source.sln
dotnet test mc-source.sln
dotnet test mc-source.sln --filter ConvertsSchematicNextToInputByDefault   # one test
dotnet run --project McSource.Core.Cli -- build.schem -o map.vmf
./package.sh 0.1.0               # release packages into dist/
```

- `.github/workflows/build.yml` tests and packages every push to master and every pull request; pushing a `v*` tag also publishes a prerelease.
- `dotnet sln add` needs `--include-references false`, otherwise it adds `fNbt` twice and the solution no longer loads.
- Libraries target `netstandard2.1`; the CLI and tests are `net10.0`. Nullable reference types are used (`Block?`).

## Architecture

Pipeline: `Converter.Convert` → load `Config` from YAML → `NbtFile` (fNbt) → a `Schematic<T>` subclass → `ISchematic.ToModel()` → `Vmf.Map` → `ToFile`.

Project dependency direction: `Common`/`Logging` ← `Models.Config` ← `Models.Nbt` → `Models.Vmf` ← `Core` ← `Core.Cli`.

- **McSource.Models.Config**: `config.yml` (repo root) maps `namespace → block id → {type, texture, translucent}`. Texture can be a single name or split by `sides`, `parts` (top/bottom) or `states`. `BlockType` decides how a block is built. See [McSource.Models.Config/README.md](McSource.Models.Config/README.md).
- **McSource.Models.Nbt**: Minecraft-side model. `Schematic<T>` holds a `Block[,,]` grid and everything formats share: region cropping, mirroring Z, merging, skybox, spawn and light. **A new input format is a subclass** whose `LoadFromSource` calls `Initialize(width, height, length)` and then `Place(x, y, z, …)` with Minecraft coordinates; `StructureSchematic` is the shortest example. `Converter.ReadSchematic` picks the format by content; add new ones there. `Block.Create` is the factory that picks `SolidBlock` (world brushes, also a double slab), `DetailBlock` (doors, fences, signs, and similar: exported as `func_detail`) with its subclasses `SlabBlock` and `StairsBlock`, or `IgnoredBlock` (e.g. air) from the config's `BlockType`. `ToModel` merges solid blocks into `BlockGroup` boxes to cut the brush count, the main limit on map size. A box may swallow hidden solid blocks (`CanDraw` false) of any texture, since their look does not matter.
  - **Shapes:** `DetailBlock.GetBoxes` returns the `Box`es (units) that a block fills, at most one block large; override it to give a block a shape. `Schematic.MakeDetails` groups the boxes of drawable detail blocks by their textures and joins them with `Box.Merge`, one `func_detail` per result.
  - **Textures** are aligned to the world, so partial blocks need no offsets.
  - **Stairs:** `StairsBlock` calculates the corner shape from its neighbors if the source stores none (before 1.13; `BlockInfo.Modernize` drops the meaningless one of 1.12 structure files); do not use `McDirection3D` for facing there, its East and North are mirrored.
- **McSource.Models.Vmf**: VMF output models (`Map`, `World`, `Solid`, `Side`, `Entity`, …) built on vmfSharp. `EngineLimits` holds what a target game can compile and an optional `MapScript`; `Converter.Limits` selects it. `Converter` adds the script as a `lua_run` entity if the map has brush entities (Garry's Mod: step height 20). Nbt types convert through `IVmfModelConvertible<TModel>.ToModel(IVmfRoot)`.
- **McSource.Logging**: static `Log` (Info/Warning/Error/Critical) with colored console output.

Known gaps, easy to mistake for working features:

- `[mcsource]` sign markers are documented but not implemented; `SignBlockEntity` is parsed and never used.
- `Block.Facing`, `State`, `Part` and `Stage` are never set, so directional and state-based textures always use the default. Only `SlabBlock` (`type`) and `StairsBlock` (`facing`, `half`, `shape`) read block states, for their shape. `GetTexturePath` also passes `(Stage, State, …)` to `Texture.Get(state, stage, …)`.
- Plain `DetailBlock` types (doors, fences, panes, trapdoors, …) are exported as full cubes.
- The step height script has not been tried in Garry's Mod.
- A corner stair at the edge of a region can become straight if its shape is calculated: before 1.13, and in files without a data version whose stairs lack `waterlogged`.
- Blocks on the sides and bottom of a build count as covered there, so their outer faces are not visible. Only the top gets extra air (`Schematic.Headroom`).
- Only `SpongeSchematic` reads block entities.
- Plants and other thin blocks are `ignored` in `config.yml` until they have a shape.
- Worlds: LZ4 chunks and chunks over 1 MB (`.mcc`) are rejected with a message. A conversion is limited to `Schematic.MaxVolume` blocks.
- The `EngineLimits.GarrysMod` counts are the conservative Source 2013 ones; Garry's Mod's own numbers are unconfirmed.

## Tests

`ConversionTests` converts generated schematics (`SchematicFile`) and checks the map with `VmfFile`, a separate parser that verifies brush geometry, unique ids and that the map does not leak. Pass new conversion features through its `Convert` helper to get those checks. No real Source tool is run.

Such tests derive from `ConversionTestBase`, which has `Convert` and a temporary folder. `VmfFile.Cells(solid, 20)` checks half blocks.

`SampleTests` converts real files from `samples/`, which `samples/fetch.sh` downloads; it does nothing without them, as in CI. **Run it when touching a reader**: the generated files only contain what we expect, the real ones revealed that 26.3 renamed the palette tags. Do not commit the downloaded files, their licenses vary.

Version differences are handled inside the readers by looking at which tags exist, not at version numbers. Block states of all versions are parsed in `BlockInfo.FromTag`; numeric ids from before 1.13 in `LegacyBlocks`. The one exception: named palettes from before 1.13 (data version below 1451) are translated to modern names, which `legacy-blocks.txt` lists next to the ids.

Blocks renamed between Minecraft versions are handled in `config.yml` with a YAML alias, e.g. `dirt_path: *grass_path`.
