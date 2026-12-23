# Tasks

Each task is one commit and leaves `dotnet test mc-source.sln` green. Copy or link `samples/` first; without it `SampleTests` does nothing. [P] = can run in parallel with the other [P] tasks of the same phase.

## Phase 1

- [x] **T1 [P] Tests measure half blocks.** `McSource.Tests` only.
  - `VmfFile.Cells` takes a cell size (default 40) and floors negative values; the current cast to `int` is wrong for -0.5.
  - Move the `Convert` helper and its temporary folder to a base class, so that new test files can use it.
  - Accept: all tests pass. A new test finds the correct 20-unit cells of a brush on both sides of the origin.
- [x] **T2 [P] Textures for all slabs and stairs.** `McSource.Models.Config`, `GetConfigEntry` in `Block.cs`, `config.yml`, `McSource.Models.Config/README.md`.
  - The name rule, the 16 lines and the `sides` fix from the plan. Remove the five misnamed keys.
  - Accept (new `ConfigTests.cs`): type and texture are correct for `cobblestone_slab`, `stone_brick_stairs`, `deepslate_tile_slab`, `cherry_stairs`, `waxed_cut_copper_stairs`, `quartz_stairs`, the side of `sandstone_slab`, and `somemod:marble_slab`. An explicit entry wins.
- [x] **T3 [P] Boxes in units.** `Box.cs`, `Face/*`, `Block.cs`, `DetailBlock.cs`, `SkyboxBlock.cs`, `Schematic.cs`.
  - Plan steps 1 to 4, with full cubes only.
  - Accept: maps without detail blocks are byte-identical to before. A floor of equal fences is one brush, two kinds are two. An L of equal boxes becomes two brushes without overlap.

## Phase 2 (after T1 and T3)

- [x] **T4 [P] Slabs.** `SlabBlock.cs`, one case in `Block.Create`, `SlabTests.cs`.
  - Accept: bottom, top, double and missing `type` fill the correct 20-unit cells. A slab floor is one brush. A bottom and a top slab side by side are two. A double slab hides the block below it, a single slab does not. The spawn is above a slab floor. `EveryVisibleBlockEndsUpInItsPlace` still passes for all formats (its `oak_slab` is now half a block high).
- [x] **T5 [P] Stairs.** `StairsBlock.cs`, one case in `Block.Create`, `legacy-blocks.txt`, `StairsTests.cs`, `SampleTests.cs`.
  - Accept: all 40 combinations fill the cells of the table in `spec.md`; write that table into the test. Straight rows of 5 are two brushes for each facing. Without `shape`, a square ring of stairs gets four outer corners, and an inner ring four inner ones; test each half, also through the `legacy` format.
  - Accept: in the samples, the calculated shape equals the stored one for every stair away from the region edge.
  - Also map the old ids `43:0`, `44:0` and `44:8` to `smooth_stone_slab`, their real look.
- [x] **T6 [P] Step height.** D1 is option A. `EngineLimits.cs`, `Converter.cs`, `Entity.cs`, one test.
  - Accept: a map with a slab has exactly one `lua_run` with `spawnflags` 1 and no double quote in its code. A map without brush entities, or a profile without a script, has none.

T4 and T5 both add a case to `Block.Create`; merge T4 first.

## Phase 3 (after all)

- [x] **T7 Samples and documentation.** `README.md`, `CLAUDE.md`, `McSource.Models.Config/README.md`.
  - Run `SampleTests`, compare the brush counts with the table in `plan.md`, and explain each difference above 5 %.
  - Remove "stairs and slabs become full cubes", mark slab and stairs as implemented, update the known gaps, describe the name rule.
- [x] **T9 Old block names.** `legacy-blocks.txt`, `LegacyBlocks.cs`, `BlockInfo.cs`, the two readers, `OldNameTests.cs`.
  - Accept: R10. Each name that both worlds use has its old and its new meaning in a test. A table target without a config entry is on the list in the test. Modern samples convert byte-identically.
- [ ] **T8 `qa`, then `reviewer`.** Then the user tries one map in Garry's Mod: compile, stairs, slab edges, spawn. Close #7 and #8 after that.
