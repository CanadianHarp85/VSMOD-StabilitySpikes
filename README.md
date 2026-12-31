# Stability Spikes Mod

A Vintage Story 1.23.0-rc.1 mod. Brew luminescent grease, fire glowing bricks, and build
Stable Beacons and Stability Spikes to hold back temporal instability.

![preview](preview.png)

![instability preview](preview-instability.png)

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

Beacons and spikes can be placed upright, hung upside down, or mounted on any wall face.

| Block | Effect |
|---|---|
| Stable Beacon | Players within 6 blocks regain 1% temporal stability per second. A placed beacon (or spike or lantern) within 6 blocks of a rift breaks it after 20 seconds. |
| Held Stable Beacon | In either hand: your stability loss is halved. One in each hand: your stability can't drop below 50%. (Stability Lanterns count too.) |
| Stability Lantern | Hold it (either hand) or stand within 16 blocks of a placed one: the ground within 12 blocks glows faintly green where it is stable and faintly red where it is not, with the edges of unstable areas marked brighter. When placed it also works as a Stable Beacon. |
| Stability Spike | Beacon effect, plus no rifts, no drifter spawns and no stability loss above Y 60 in its chunk. |
| Empowered Spike | Beacon effect, plus no rifts, no temporal creature spawns (drifters, bowtorns, shivers) and no stability loss above Y 0 in its chunk. |

**Tainted Soil** is a breakable, nutrientless version of Devastated Soil. Standing on it drains 0.2 percentage points of temporal stability per second.

A placed Empowered Stability Spike checks its loaded chunk every 30 seconds. It can restore one barren, rammed, packed, devastated, or tainted block within eight vertical blocks of the spike per check. Restored blocks become medium-fertility soil, with a 2% chance of high-fertility soil.

All numbers can be changed in `VintagestoryData/ModConfig/stabilityspikes.json`.

### Creatures hate them

Drifters, shivers and bowtorn that come within 16 blocks of a placed Stable Beacon, Stability Lantern or
Stability Spike walk over and hit it (when they aren't busy chasing a player). A beacon or lantern breaks after
6 hits, a spike after 12 and an Empowered Spike after 20. It drops as an item when it breaks. Locusts and bells
ignore them, and nothing attacks the instability set.

## The instability set

Everything above has a rust-coloured opposite with a reddish-brown glow, made the same way but starting from
**10 rot + a rusty gear** (gear returned) and using a rusty gear wherever the stable set uses a temporal gear:

Fermented Tallow → Rancid Grease → Rusted Bar → Rusted Brick → **Unstable Beacon** → **Instability Spike** →
**Empowered Instability Spike**, plus the **Instability Lantern** and decorative **Rusted Bricks**.

| Block | Effect |
|---|---|
| Unstable Beacon (placed) | Players within 6 blocks lose 1% stability per second. A rift that spawns within 64 blocks is moved next to it instead (no extra rifts). |
| Held Unstable Beacon | Either hand: stability loss is doubled. Both hands: your stability can't rise above 50%. |
| Instability Spike | Ground stability in its chunk is capped at 50% above Y 60. |
| Empowered Instability Spike | Ground stability in its chunk is capped at 20% above Y 0. |
| Instability Lantern | Same stability overlay as the Stability Lantern; drains like an Unstable Beacon when placed. |

If a chunk has both a stability spike and an instability spike, the stability spike wins.

## Creative tab

Everything in this mod shows up in the **AlmostMods** creative tab (tab code `almostmods`). Other mods can join the same tab by adding `"almostmods": ["*"]` to their `creativeinventory` and `"game:tabname-almostmods": "AlmostMods"` to their lang file.

## Downloads

Every version's mod zip is in [`releases/`](releases/), and each version has a matching `vX.Y.Z` tag.

## Building

Requires the .NET 10 SDK and a Vintage Story 1.23 install.

```powershell
./build.ps1
```

The game path defaults to `%APPDATA%\Vintagestory`. Set the `VINTAGE_STORY` environment variable
or pass `-p:VintageStoryPath=...` to `dotnet build` if yours is elsewhere. The packaged mod is
written to `dist/`.

`tools/generate_assets.py` regenerates the block shapes and textures (needs Pillow).

## License

See [LICENSE](LICENSE). In short: anyone may update this mod for newer Vintage Story versions without asking, as long as they credit SniperGecko for the idea and publicly say the mod was built in whole or in part by Claude and/or ChatGPT.

This mod was built with the help of Claude.

## Spike spears

Craft either spear by placing a steel spearhead above its matching empowered spike in the crafting grid. The held spear projects a moving aura using the configured beacon radius (six blocks by default). It deals 5.4 damage per thrust and 8 per throw, one point more than a steel spear. Thrusts and throws deal triple damage to rust creatures with the Stability Spear, or to Valkoyev, Archvalkoyev, and Tungster with the Instability Spear.

With Hephaestus Technique 0.6.0 or newer, a titanium spearhead in place of the steel one makes the Titanium Stability Spear or Titanium Instability Spear. They have the same aura, deal 10.8 damage per thrust and 16 per throw, and last 25% longer (875). Against the creatures each one opposes they deal double damage instead of triple.
