# Stability Spikes Mod

A Vintage Story 1.22.x mod. Brew luminescent grease, fire glowing bricks, and build
Stable Beacons and Stability Spikes to hold back temporal instability.

![preview](preview.png)

## Crafting chain

1. **Temporal Tallow** (grid, shapeless): 10 animal fat + 1 temporal gear. The gear is returned.
2. **Luminescent Grease** (barrel): seal 1 Temporal Tallow for 48 in-game hours.
3. **Glowing Bar** (grid, shapeless): Luminescent Grease + salt *or* borax powder.
4. **Glowing Brick** (firepit): cook a Glowing Bar for about 2 in-game hours.
5. **Stable Beacon** (grid, shapeless): Glowing Brick + any full stone block (raw rock, cobblestone, polished rock, stone bricks and their cracked, mossy and lichen variants, drystone) + a chisel (the chisel loses 1 durability).
6. **Stability Spike** (grid): Stable Beacon on top, meteoric iron ingot in the middle with a temporal gear on each side, another meteoric iron ingot below.
7. **Empowered Stability Spike** (grid): clear quartz above a Stability Spike, rough peridot (olivine) on each side, 2 gold ingots in the slot below.

8. **Stability Lantern** (grid, shapeless): Stable Beacon + small molybdochalkos lantern.
9. **Glowing Bricks** (grid): 8 Glowing Bricks around 1 mortar makes 4 blocks. Decorative, glows green and can be chiseled.

## Effects

| Block | Effect |
|---|---|
| Stable Beacon | Players within 6 blocks regain 1% temporal stability per second. A placed beacon (or spike or lantern) within 6 blocks of a rift breaks it after 20 seconds. |
| Held Stable Beacon | In either hand: your stability loss is halved. One in each hand: your stability can't drop below 50%. (Stability Lanterns count too.) |
| Stability Lantern | Hold it (either hand) or stand within 16 blocks of a placed one: the ground within 12 blocks glows faintly green where it is stable and faintly red where it is not, with the edges of unstable areas marked brighter. When placed it also works as a Stable Beacon. |
| Stability Spike | Beacon effect, plus no rifts, no drifter spawns and no stability loss above Y 60 in its chunk. |
| Empowered Spike | Beacon effect, plus no rifts, no temporal creature spawns (drifters, bowtorns, shivers) and no stability loss above Y 0 in its chunk. |

All numbers can be changed in `VintagestoryData/ModConfig/stabilityspikes.json`.

## Creative tab

Everything in this mod shows up in the **AlmostMods** creative tab (tab code `almostmods`). Other mods can join the same tab by adding `"almostmods": ["*"]` to their `creativeinventory` and `"game:tabname-almostmods": "AlmostMods"` to their lang file.

## Building

Requires the .NET 10 SDK and a Vintage Story 1.22 install.

```powershell
./build.ps1
```

The game path defaults to `%APPDATA%\Vintagestory`. Set the `VINTAGE_STORY` environment variable
or pass `-p:VintageStoryPath=...` to `dotnet build` if yours is elsewhere. The packaged mod is
written to `dist/`.

`tools/generate_assets.py` regenerates the block shapes and textures (needs Pillow).
