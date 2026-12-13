# 🎨 Skin templates

**No painting needed?** An item's `Material` gives it one of 16 ready-made looks that fit any weapon, tool or armor: `"gold"`, `"silver"`,
`"copper"`, `"diamond"`, `"rust"`, `"forest"`, `"desert"`, `"snow"`, `"carbon"`, `"damascus"`, `"oil"`, `"frost"`, `"blueprint"`, `"nightsky"`,
`"radioactive"`, `"molten"`. See [guide, Materials](../GUIDE.md#custom-items). To paint your own, read on.

The texture of every item you can hold, to paint your own skins for custom items (`PluginItem.Texture`,
`WorldTexture`). How to use them, animated skins and limits: [guide, Skins](../GUIDE.md#custom-items).

1. Pick your base item below and download its two textures: **first person** (what the player holding it sees) and
   **world** (the model the others see in their hand). They are separate pictures with their own layout.
2. Paint over them in any image editor. Keep the size and where each part is: the model wraps the picture by that
   layout. Paint only inside the shapes, the rest never shows.
3. Upload both as PNG to Imgur or GitHub (not Discord, its links expire) and put the addresses in your item:

```csharp
DefineItem( new PluginItem { Id = "myplugin_neon_m4", Base = "M4", Title = "Neon M4", Tint = "#ff40ff",
	Texture = "https://i.imgur.com/AbCd123.png", WorldTexture = "https://i.imgur.com/EfGh456.png" } );
```

For an **animated skin**, put the addresses of its frames, separated by spaces, and set `TextureFps`: 16 frames and 4
megapixels in all at most (16 frames of 512 × 512, or 4 of 1024 × 1024). A GIF has to be split into PNG frames first
(ezgif.com's *Split* tool), it does not animate on a weapon by itself. [examples/liquid_metal](examples/liquid_metal)
holds the frames of the guide's animated example, a pattern that fits any item.

The skin covers the weapon itself, an M4's magazine included (the two tall panels at the bottom right of `m4.png`: leave
them as they are to keep it plain). Arms, hands and small separate parts (a flare's cap, a pipe shotgun's shell) keep
their own texture. Items sharing a line share their models, so one skin fits them all.

> These textures are the original Rust Legacy art by Facepunch Studios, shared here so you can make skins for this game.
> They are not covered by this repository's MIT license.


| Item | `Texture` (first person) | `WorldTexture` (held, seen by others) |
| --- | --- | --- |
| 9mm Pistol | [vertec.png](vertec.png) (1024 × 1024) | [vertec.png](vertec.png) (1024 × 1024) |
| Bandage | [bandage.png](bandage.png) (256 × 256) | [bandage.png](bandage.png) (256 × 256) |
| Bolt Action Rifle | [boltactionrifle.png](boltactionrifle.png) (4096 × 2048) | [boltactionrifle.png](boltactionrifle.png) (4096 × 2048) |
| Dollar | [dollar.png](dollar.png) (1024 × 1024) | [dollar.png](dollar.png) (1024 × 1024) |
| F1 Grenade | [f1.png](f1.png) (512 × 512) | [f1.png](f1.png) (512 × 512) |
| Flare | [flare.png](flare.png) (256 × 512) | [flare.png](flare.png) (256 × 512) |
| HandCannon | [handcannon.png](handcannon.png) (1024 × 1024) | [handcannon.png](handcannon.png) (1024 × 1024) |
| Hatchet, Uber Hatchet, Uber Thunder Hatchet | [hatchet.png](hatchet.png) (512 × 512) | [hatchet.png](hatchet.png) (512 × 512) |
| Hunting Bow, Uber Hunting Bow | [huntingbow_first_person.png](huntingbow_first_person.png) (2048 × 1024) | [huntingbow_world.png](huntingbow_world.png) (256 × 128) |
| Large Medkit | [large_medkit.png](large_medkit.png) (256 × 256) | [large_medkit.png](large_medkit.png) (256 × 256) |
| M4 | [m4.png](m4.png) (1024 × 1024) | [m4.png](m4.png) (1024 × 1024) |
| MP5A4 | [mp5.png](mp5.png) (1024 × 1024) | [mp5.png](mp5.png) (1024 × 1024) |
| P250 | [p250.png](p250.png) (1024 × 1024) | [p250.png](p250.png) (1024 × 1024) |
| Pick Axe, Uber Pick Axe | [pickaxe.png](pickaxe.png) (1024 × 512) | [pickaxe.png](pickaxe.png) (1024 × 512) |
| Pipe Shotgun | [pipeshotgun.png](pipeshotgun.png) (2048 × 1024) | [pipeshotgun.png](pipeshotgun.png) (2048 × 1024) |
| Revolver | [revolver.png](revolver.png) (2048 × 2048) | [revolver.png](revolver.png) (2048 × 2048) |
| Rock | [rock_first_person.png](rock_first_person.png) (1024 × 1024) | [rock_world.png](rock_world.png) (256 × 256) |
| Shotgun | [fp6.png](fp6.png) (1024 × 1024) | [fp6.png](fp6.png) (1024 × 1024) |
| Small Medkit | [small_medkit.png](small_medkit.png) (256 × 256) | [small_medkit.png](small_medkit.png) (256 × 256) |
| Stone Hatchet, Uber Stone Hatchet | [stonehatchet.png](stonehatchet.png) (1024 × 1024) | [stonehatchet.png](stonehatchet.png) (1024 × 1024) |
| Supply Signal | [supplysignal.png](supplysignal.png) (512 × 512) | [supplysignal.png](supplysignal.png) (512 × 512) |
| Torch | [torch.png](torch.png) (1024 × 512) | [torch.png](torch.png) (1024 × 512) |

## Worn armor

A custom armor's `Texture` replaces the color texture of the piece it is worn as, on the body the others see (and on the
corpse). `Tint` with `PaintModel` paints it all in that color, `Tint` alone tints its texture. The skin and the other
pieces keep theirs, and so do the first-person sleeves.

| Armor | `Texture` (worn) |
| --- | --- |
| Cloth Helmet | [worn_dusty_cloth_shemaug.png](worn_dusty_cloth_shemaug.png) (1024 × 512) |
| Leather Helmet | [worn_black_woolyhat.png](worn_black_woolyhat.png) (1024 × 512) |
| Kevlar Helmet | [worn_dark_kevlarhat.png](worn_dark_kevlarhat.png) (1024 × 512) |
| Rad Suit Helmet | [worn_plastic_scrub_shemaug.png](worn_plastic_scrub_shemaug.png) (1024 × 512) |
| Cloth Vest | [worn_dusty_cloth_tshirt.png](worn_dusty_cloth_tshirt.png) (1024 × 512) |
| Leather Vest | [worn_red_hoody.png](worn_red_hoody.png) (1024 × 512) |
| Kevlar Vest | [worn_kevlar_vest.png](worn_kevlar_vest.png) (1024 × 512) |
| Rad Suit Vest | [worn_plastic_scrub_torso_suit.png](worn_plastic_scrub_torso_suit.png) (1024 × 512) |
| Cloth Pants | [worn_cloth_shorts.png](worn_cloth_shorts.png) (1024 × 512) |
| Leather Pants | [worn_jean_pants.png](worn_jean_pants.png) (1024 × 1024) |
| Kevlar Pants | [worn_black_kevlar_pants.png](worn_black_kevlar_pants.png) (1024 × 1024) |
| Rad Suit Pants | [worn_plastic_scrub_pants.png](worn_plastic_scrub_pants.png) (1024 × 1024) |
| Cloth Boots | [worn_dusty_cloth_feet_wrap.png](worn_dusty_cloth_feet_wrap.png) (1024 × 1024) |
| Leather Boots | [worn_brown_leather_boots.png](worn_brown_leather_boots.png) (1024 × 1024) |
| Kevlar Boots | [worn_black_leather_boots.png](worn_black_leather_boots.png) (1024 × 1024) |
| Rad Suit Boots | [worn_plastic_scrub_feet_wrap.png](worn_plastic_scrub_feet_wrap.png) (1024 × 1024) |

## Loot bags

For `LootSack.Skin`: paint over a template, upload it and give its address. The camos `forest`, `desert` and `woodland` are
already in the game, by name.

| Bag | `Skin` |
| --- | --- |
| Loot sack (players and mutants) | [loot_bag.png](loot_bag.png) (1024 × 512) |
| Pouch of a dropped item | [loot_pouch.png](loot_pouch.png) (512 × 512) |
