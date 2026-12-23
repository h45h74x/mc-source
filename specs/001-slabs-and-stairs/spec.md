# Slab and stair shapes

Issues: #7 (stairs), #8 (slab). Status: approved, D1 is option A.

## Goal

Slabs and stairs get their real shape in the map. Today each one is a full cube.

## Requirements

- **R1 Slabs:** `type=bottom` fills the lower half, `type=top` the upper half. A missing `type` means `bottom`. `type=double` is a normal solid block.
- **R2 Stairs:** every combination of `facing`, `half` and `shape` matches Minecraft. A stair is a half-height base plus the step from the table below. `half=top` turns the same step upside down; the table does not change.
- **R3 Old formats:** before 1.13, Minecraft did not store `shape`. The converter calculates it from the neighbors when it is absent.
- **R4 Merging:** a row or floor of slabs with the same textures and height is one brush. A straight row of W equal stairs is two brushes. Slabs and stairs with equal textures may merge with each other.
- **R5 Visibility:** no visible face disappears. Blocks next to a slab or stair stay visible. A slab or stair behind opaque blocks on all six sides is left out, as today.
- **R6 Spawn:** a player can spawn on slabs and stairs, in two free blocks of height.
- **R7 Textures:** every vanilla slab and stair up to 26.4 has a shape and the texture of its material. Slabs and stairs of mods get a shape without configuration. A slab whose `type` is not `top`, `bottom` or absent, such as a vertical slab, stays a full cube.
- **R8 Walking:** a player walks up stairs and onto bottom slabs without a jump (D1).
- **R9 Robustness:** every map still passes `VmfFile.AssertCompilable`. No brushes overlap.
- **R10 Old names:** a named palette from before 1.13 (structure file, Litematica) resolves to the modern block, with its `facing`, `half` and `axis`. A palette from 1.13 or later does not change.

### Step corners

Filled quarters of the step, seen from above. North is up in the map. Derived from the block states and models of Minecraft 26.4.

| facing | straight | outer_left | outer_right | inner_left | inner_right |
|---|---|---|---|---|---|
| north | NW NE | NW | NE | NW NE SW | NW NE SE |
| east | NE SE | NE | SE | NW NE SE | NE SE SW |
| south | SE SW | SE | SW | NE SE SW | NW SE SW |
| west | NW SW | SW | NW | NW SE SW | NW NE SW |

## Not included

Fences, panes, trapdoors, plants, water in waterlogged blocks, `nodraw` on hidden faces, textures per side of a rotated block.

## D1: step height (decided: option A)

Half a block is 20 units. A Source player steps up 18 (`sv_stepsize`, [movevars_shared.cpp](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/shared/movevars_shared.cpp)). A slope of 45 degrees is walkable: its normal is 0.707, the limit is 0.7 ([gamemovement.cpp](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/shared/gamemovement.cpp)).

| Option | Brushes | Side effects |
|---|---|---|
| **A. Map sets the step height to 20 (recommended)** | 0 | One [`lua_run`](https://github.com/Facepunch/garrysmod/blob/master/garrysmod/gamemodes/base/entities/entities/lua_run.lua) entity calls [`SetStepSize(20)`](https://wiki.facepunch.com/gmod/Player:SetStepSize) at each player spawn. Covers stairs and all slab edges. Garry's Mod only. A gamemode or addon can overwrite the value. The map contains Lua, which some server owners do not like; they can delete the entity in Hammer. |
| B. Invisible clip ramps on stairs | +2 to +11 % | Works in every Source game. Slab edges stay blocked. Corner stairs need extra sloped brushes. |
| C. B plus ramps at slab edges | +3 to +13 % | As B. Ramps stick out into the next block. |
| D. Block size 36 | 0 | A half block is 18. A passage of 2 blocks is then 72 units, exactly the player height, so doors become impassable or unreliable. |
| E. Leave it | 0 | Players must jump. Breaks #7 and #8. |

B and C percentages are lower bounds, measured on the large samples: they count one ramp per merged row and no corner ramps.

A has not been tried in the game. The user must confirm it there.
