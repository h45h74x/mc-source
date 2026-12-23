# Map markers

> Not implemented yet: signs are read from the schematic, but no entities are created from them.

Map markers can be made by placing signs in the minecraft world. The first line must always contain `[mcsource]`, whilst
the second line contains the name of the entity to place.

## Examples

### Random weapon (TTT)

```
> [mcsource]
> ttt_random_weapon
> 
> 
```

### Random ammunition pack (TTT)

```
> [mcsource]
> ttt_random_ammo
> 
> 
```

### Spawnpoint (TTT)

```
> [mcsource]
> info_player_start
> 
> 
```

# The config file

The McSource `config.yml` contains different sections for configuring McSource.

## MaterialsPath

The **MaterialsPath** value determines the root path of all material folders.
> **Note:** Please make sure to escape backslashes ('\\')!

```yml
materialsPath: "C:\\Program Files (x86)\\Steam\\steamapps\\common\\GarrysMod\\garrysmod\\materials"
```

## Textures

The **Textures** section maps allows for mapping materials and specific attributes to blocks. The **Textures** section
contains all namespaces. McSource will search through all **Namespaces** section in descending order.

```yml
# ...
textures:
```

### Namespaces:

A **Namespace** can contain **Blocks**

```yml
# ...
textures:
  minecraft:
  # ...
  my_mod:
  # ...
```

### Blocks:

Blocks can be assigned a texture, a type and a `translucent` flag, determining whether the texture is see-through. A
block must always be named after the minecraft block id

```yml
textures:
  stone: "minecraft\\stone"
  glass:
    type: "block"
    translucent: true
    texture: "minecraft\\stone"
```

###### Slabs and stairs

A `*_slab` or `*_stairs` block without its own entry gets that type, in any namespace. A slab with an unknown `type` state, such as a vertical slab of a mod, stays a full cube. Its texture is:

1. For `X_stairs`: the texture of `X_slab`, if that is listed.
2. Otherwise the texture of block `X`. If `X` ends with `brick` or `tile`, the block is `Xs` (`stone_brick_slab` uses
   `stone_bricks`).
3. If that block has no texture entry, its name is the texture.

An explicit entry always wins, and needs its own `type`.

###### Possible block types:

| Type       | Description                                                                         | Implemented |
|------------|-------------------------------------------------------------------------------------|-------------|
| block      | (Default) A solid block                                                             | yes         |
| door       | A door-shaped block which can be opened or closed                                   | no          |
| fence      | A fence-shaped block that can extend to solid blocks nearby                         | no          |
| fencegate  | A fence-gate-shaped block which can be opened or closed                             | no          |
| fire       | Burning fire                                                                        | no          |
| flat       | A flat block like snow or carpet, can be stackable                                  | no          |
| ladder     | A ladder-shaped block to climb on                                                   | no          |
| pane       | A pane-shaped block that can extend to solid blocks nearby                          | no          |
| plant      | A plant-shaped block                                                                | no          |
| rod        | A rod-shaped block                                                                  | no          |
| sign       | A sign-shaped block, maybe containing text                                          | no          |
| slab       | A slab-shaped block that can be placed on the upper or lower half of an empty space | yes         |
| stairs     | A stair-shaped block that can connect to nearby stairs                              | yes         |
| torch      | A torch-shaped block                                                                | no          |
| trapdoor   | A trapdoor-shaped block which can be opened or closed                               | no          |
| ignored    | Do not process                                                                      | no          |

### Texture

A **Texture** defines material paths for different block materials for each side, optionally depending on different
block states and stages:

#### Possible values:

###### String

The material path to use for all sides at once
> **Note:** Please make sure to escape backslashes ('\\')!

```yml
texture: "minecraft\\stone"
```

###### Sides

The paths to use for each block side. The sides _'front'_, _'back'_, _'left'_ and _'right'_ take precedence over _'
side'_ (or _'sides'_), which takes precedence over _'all'_ and _'default'_:

```yml
texture:
  sides:
    default: "minecraft\\melon" # All sides that are not specified
    # sides:                    # Optional
    top: "minecraft\\melon_top" # Optional
    # bottom:                   # Optional
    # front:                    # Optional
    # back:                     # Optional
    # left:                     # Optional
    # right:                    # Optional
```

###### Parts

Defines materials for a multi-part block (for example doors or beds) by either using a **String** or a **Sides** value.

```yml
texture:
  parts:
    lower: door_acacia_lower
    upper:
      sides:
        default: door_acacia_upper
```

###### Stages

Defines the material to use for each block stage by either using a **String**, a **Parts** or a **Sides** value.

```yml
texture:
  stages:
    - "minecraft\\wheat_stage_0"
    - "minecraft\\wheat_stage_1"
    - "minecraft\\wheat_stage_2"
    - sides:
        default: "minecraft\\wheat_stage_3"
#   - parts:
#       lower: "minecraft\\lower"
#       upper: "minecraft\\upper"
```

###### States

Defines the texture to use for each block state by either using a **String**, a **Sides**, a **Parts** or a **Stages**
value.

```yml
texture:
  states:
    on: "minecraft\\torch_on"
    off:
      sides:
        default: "minecraft\\torch_off"
#     stages:
#       - "minecraft\\a"
#       - "minecraft\\b"
#       - "minecraft\\c"
#     parts:
#       lower: "minecraft\\lower"
#       upper: "minecraft\\upper"
```