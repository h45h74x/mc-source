# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Mc-Source converts Minecraft structures (Sponge Schematic **v2** `.schem`; v3, the WorldEdit 7.3+ default, is not supported yet) into Source engine `.vmf` maps for Hammer. Beta quality.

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
- The vmfSharp repo has its `bin/` and `obj/` committed, so building dirties the submodule. `.gitmodules` sets `ignore = dirty` to hide that; do not commit it.
- `dotnet sln add` needs `--include-references false`, otherwise it adds `fNbt` twice and the solution no longer loads.
- Libraries target `netstandard2.1`; the CLI and tests are `net10.0`. Nullable reference types are used (`Block?`).

## Architecture

Pipeline: `Converter.Convert` → load `Config` from YAML → `NbtFile` (fNbt) → `SpongeSchematic` → `ISchematic.ToModel()` → `Vmf.Map` → `ToFile`.

Project dependency direction: `Common`/`Logging` ← `Models.Config` ← `Models.Nbt` → `Models.Vmf` ← `Core` ← `Core.Cli`.

- **McSource.Models.Config**: `config.yml` (repo root) maps `namespace → block id → {type, texture, translucent}`. Texture can be a single name or split by `sides`, `parts` (top/bottom) or `states`. `BlockType` decides how a block is built. See [McSource.Models.Config/README.md](McSource.Models.Config/README.md).
- **McSource.Models.Nbt**: Minecraft-side model. `Schematic<T>` holds a `Block[,,]` grid; `Block.Create` is the factory that picks `SolidBlock` (world brushes), `DetailBlock` (doors, fences, slabs, stairs, signs, and similar: exported as entities) or `IgnoredBlock` (e.g. air) from the config's `BlockType`. `SpongeSchematic.ToModel` first merges runs of identical solid blocks into `BlockGroup`s (trying Top, then East, then North) to cut brush count, then emits the remaining ungrouped blocks one by one.
- **McSource.Models.Vmf**: VMF output models (`Map`, `World`, `Solid`, `Side`, `Entity`, …) built on vmfSharp. Nbt types convert through `IVmfModelConvertible<TModel>.ToModel(IVmfRoot)`.
- **McSource.Logging**: static `Log` (Info/Warning/Error/Critical) with colored console output.

Known gaps, easy to mistake for working features:

- `[mcsource]` sign markers are documented but not implemented; `SignBlockEntity` is parsed and never used.
- `Block.Facing`, `State`, `Part` and `Stage` are never set, so directional and state-based textures always use the default. `GetTexturePath` also passes `(Stage, State, …)` to `Texture.Get(state, stage, …)`.
- `DetailBlock` types (stairs, slabs, doors, …) are exported as full cubes.
- No spawn point or light is generated.
- `Dimensions3D`'s copy constructor swaps DX and DY; `Block.Extend` and `SpongeSchematic.MakeSkyBox` compensate. Change them together.
- `LoadFromSource` mirrors block Z but not block entity positions, so they do not match up.
