# Plan

The project split stays. All shape code lives in `McSource.Models.Nbt`, the name rule in `McSource.Models.Config`, the game-specific step height in the `EngineLimits` profile.

## Design

1. **`Box`** (new, Models.Nbt): min and max corner in units, relative to the grid origin. `Box.Merge` joins boxes that touch and have the same cross-section. It tries the six axis orders and keeps the smallest result. Merged boxes never overlap.
2. **`Face`/`SolidFace`** take a `Box` instead of reading whole blocks from their parent. `SolidBlock`, `BlockGroup` and `SkyboxBlock` pass the box of their `Coordinates` and `Dimensions`. Their output does not change.
3. **`DetailBlock.GetBoxes()`** (virtual): the boxes inside one block, 0 to 40 units. Default: the full cube.
   - `SlabBlock` returns one box, `StairsBlock` two or three.
   - A later pane, fence or trapdoor is one more subclass and one line in `Block.Create`. Plants are not boxes and need their own brush; not prepared here.
4. **`Schematic.ToModel`** collects the boxes of all drawable `DetailBlock`s, groups them by their six textures, merges each group and writes one `func_detail` per box. Doors, fences and the like remain cubes, but equal ones now merge too.
5. **`Block.Create`**: `Slab` with a `type` other than `top` or `bottom` becomes a `SolidBlock`. Palettes before 1.13 name the half `half` and have own ids for double slabs; `BlockInfo.Modernize` translates them to `type` (see "Old names").

Textures need no offsets: they are aligned to the world, so a bottom slab shows the lower half of its texture, as in Minecraft.

## Old names

A named palette from before 1.13 names a block and a variant, e.g. `planks[variant=birch]`. Each such name belongs to a numeric id and data value, so `legacy-blocks.txt` lists it as a further column on that line. The modern name has one source only. `BlockInfo.Modernize` takes the name from the table, keeps the old properties and turns `half` into `type`.

The reader applies this only to a file with a data version below 1451 (17w47a, the flattening). Properties alone cannot decide safely: `snow` is a full block before and a layer since, and a modern state may omit its default properties. A file without a data version counts as old, as in Minecraft.

As a second guard for such files, the table asks for a property that only one world has: `grass` needs `snowy`, `pumpkin` and `skull` need `facing`, `snow` must lack `layers`, `stone_stairs` must lack `waterlogged`. One case stays ambiguous: a modern `snow` or `stone_stairs` that omits its default properties, in a file without a data version.

Numeric ids 63 and 68 now give `oak_sign` and `oak_wall_sign` (before: `sign`, `wall_sign`, which have no config entry). This also changes `.schematic` files and 1.12 worlds.

Three names stay as they are, because `config.yml` knows only the old one: `trapdoor`, `waterlily` and the wall form of `redstone_torch`.

## Facing

Do not use `McDirection3D` or `GetNeighbors()` for facing. In both, `East` means X-1 and `North` means Z-1: the wrong way round, but consistent with `SolidFace`, so leave them alone. `StairsBlock` maps the property to a grid offset:

`east` (+1,0), `west` (-1,0), `north` (0,+1), `south` (0,-1) as (X,Z). Left of `(x,z)` is `(-z,x)`.

Step: straight = facing half; outer = facing half and side; inner = facing half, plus the quarter behind it on the side.

## Stair shape without a stored value

Same rules as Minecraft. "Stair" means a stair with the same `half`.

1. The block in front (at `facing`) is a stair turned by 90 degrees: `outer`, unless rule 3 blocks it.
2. Otherwise the block behind is a stair turned by 90 degrees: `inner`, unless rule 3 blocks it.
3. Blocked: the neighbor opposite to the other stair's facing (rule 1), or at the other stair's facing (rule 2), is a stair with the same facing as this one.
4. `_left` if the other stair faces left of this one, else `_right`. Otherwise `straight`.

A prototype gave the stored value for all 4070 stairs in the seven samples of 1.13 and later that contain stairs.

Remove `shape=` from `legacy-blocks.txt`: it says `outer_right` for all oak stairs and `straight` for all others. At the edge of a region the neighbors are missing, so a corner there can become straight.

Structure files of 1.12 store a `shape`, but its value does not match the neighbors. In a file with a data version below 1451, or without one, a stair state with `half` and without `waterlogged` therefore loses its `shape` when it is read, and the converter calculates it.

## func_detail, not world brushes

- World brushes split the visibility leaves. Hundreds of half blocks would make VVIS slow and create many small leaves.
- The compiler moves `func_detail` brushes into the world, so they cost no entity in the game. During the compile they count against the entity limit, which equals the brush limit (8192 in the older SDK 2013, 65536 entities and 32768 brushes in the current one).
- `func_detail` does not seal a map. The skybox does that.

## Visibility and spawn

`DetailBlock` stays `Translucent`, so neighbors stay visible and `CanDraw` works unchanged. `FindSpawn` works unchanged: only `IgnoredBlock` is free. On a bottom slab the player drops 19 units, without damage.

## Textures

Vanilla 26.4 has 106 slabs and 102 stairs. `config.yml` lacks 86 slabs and 98 stairs. Five of its slab keys use names that do not exist (`stone_bricks_slab` instead of `stone_brick_slab`).

Rule in `Models.Config`, for an id without its own entry:

- `*_slab` and `*_stairs` get that type, in any namespace.
- `X_stairs` uses the texture of `X_slab` if that is listed.
- Otherwise the texture of block `X`, or of `Xs` if X ends with `brick` or `tile`. If that block has no texture entry, its name is the texture.

This covers 154 of the 184 missing ids. Of the rest, 16 materials get one line each, on the slab: bamboo, cherry, crimson, mangrove, pale_oak, poplar, warped, petrified_oak, purpur, smooth_quartz, blackstone, cut_red_sandstone and four waxed copper kinds. The slab of polished_calcite has a special side texture in Minecraft; it uses the plain one here. Remove the five misnamed keys. An explicit entry always wins.

Bug to fix with it: the documentation and 20 entries use `sides:` for the four side faces, but `Part` reads only `side`. Sandstone slabs thus get a texture that does not exist. Accept both.

## Step height (D1, option A)

`EngineLimits` gets an optional map script, set for `GarrysMod`. `Converter` adds it as `lua_run` (`spawnflags` 1, key `Code`) if the map has brush entities. `Entity.ToVmf` writes a fixed `spawnflags` 0 today; let `Properties` override it, without a duplicate key.

```
local function f(p) timer.Simple(0, function() if IsValid(p) and p:GetStepSize() < 20 then p:SetStepSize(20) end end) end hook.Add([[PlayerSpawn]], [[McSourceStepSize]], f) for _, p in ipairs(player.GetAll()) do f(p) end
```

The script only raises the value, so a gamemode with a larger step height keeps it. The timer sets the value after the gamemode and player class code, which runs after the hook. The loop covers players who are already in the game. No double quotes: they break a VMF. The step height is networked, so client prediction agrees.

## Expected brush counts

Prototype on the samples with slabs or stairs. Today many of these are cubes that merge with full blocks or are hidden, so the real shape costs brushes in detailed builds and saves them on big roofs and floors.

| Sample | Slabs, stairs | Today | Planned | Change | Measured | Change to today |
|---|---|---|---|---|---|---|
| house-12727 | 518, 1607 | 11185 | 11965 | +7 % | 11868 | +6 % |
| island | 1054, 1418 | 8207 | 7975 | -3 % | 7820 | -5 % |
| interior-exterior | 475, 766 | 5149 | 5456 | +6 % | 5302 | +3 % |
| mansion | 587, 1054 | 2124 | 1812 | -15 % | 1682 | -21 % |
| smallhouse1 | 135, 793 | 1351 | 1634 | +21 % | 1569 | +16 % |
| viking-house1 | 175, 416 | 1251 | 1236 | -1 % | 1087 | -13 % |
| world-1.17.1 | 29, 0 | 73 | 49 | -33 % | 49 | -33 % |
| taiga_armorer_2 | 0, 7 | 50 | 52 | +2 | 52 | +2 |
| SimpleHouse | 3, 12 | 39 | 41 | +2 | 40 | +1 |
| world-new-layout | 0, 10 | 12 | 14 | +2 | 14 | +2 |

The other samples have no visible slabs or stairs. The numbers do not include the merging of double slabs and of other detail cubes, so the result should be slightly lower. Without merging, house-12727 would gain about 1800 more.

"Measured" is the output of the finished converter. A brush count is all world brushes, skybox included, plus all `func_detail` brushes. The build of commit 9214c32 gives the "Today" column exactly. No converted sample has two detail brushes, or a detail and a world brush, on one 20-unit cell.

Two samples differ from "Planned" by more than 5 %. A build of the finished code that merges only slabs and stairs, and keeps each double slab as an unmerged detail cube, gives the "Planned" column exactly. So the merging of the other detail cubes causes these differences; double slabs do not change these two totals.

- mansion, 1812 to 1682 (-7 %): 142 dark oak fences, 6 fence gates and 2 doors now merge.
- viking-house1, 1236 to 1087 (-12 %): 201 fences, 23 torches and 2 doors now merge.

## Risks

- No Source tool runs in the tests. Compile time and the step height need a try in Garry's Mod.
- house-12727 exceeds the 8192 limit before and after this feature.
