# Server plugins

A plugin changes how a Rust Legacy server plays: a PvP arena, kits, teleports, events, custom chat commands. It is a
single C# file that the server owner drops in a folder. The server runs it with s&box's built-in script engine: no
build, no tools to install, and no access to the game's source code needed.

Plugins run on the server only. Players need nothing: they join as usual and use the plugins from a menu (P), in the world or through chat commands.

**Plugin or addon?** The same code can ship two ways:

| | Plugin | Workshop addon |
| --- | --- | --- |
| What it is | One `.cs` file | An s&box Workshop item, made in the s&box editor (it comes with s&box) |
| What it holds | Code only | A plugin (a `.server.csx` file) and its own files: models, materials, textures, sounds, images |
| Content it can use | The game's own models and sounds, public models and sounds of [sbox.game](https://sbox.game), installed games (`mount://`) | The same, plus its own files |
| How a server gets it | The owner drops the file in the `plugins` folder | Subscribed on the Workshop (a lobby) or listed in `config/workshop.json` (a dedicated server) |
| What players download | Nothing but the sbox.game packages it uses | The whole addon, before joining |
| What you need | A text editor | The s&box editor. Neither needs the game's source code |

Start with a plugin: it is one file, it reloads in 2 seconds while you play, and most plugins never need more. Move it
into an addon when it needs a file that is not on sbox.game, such as your own model, a repainted texture or your own
sounds. Another option is to publish that model or sound on sbox.game yourself; then a plain plugin can use it.
See [Plugins in a Workshop addon](#plugins-in-a-workshop-addon).

## 1. Install a plugin

**Lobby hosted from the main menu**: the plugins of rustlegacy.io/plugins come with the game. In **host game**, open the
**Plugins** tab of the game settings and turn on the ones you want: each save has its own list, none by default. To run
your own plugin, or your edited copy of one, put its `.cs` file in `data/redfive/rustlegacy/plugins/` inside the s&box
install (Steam: `steamapps/common/sbox`): it shows in the same tab (a file named like a bundled plugin replaces it), turn
it on there too.

**Dedicated server**: put the `.cs` file in `data/redfive/rustlegacy/plugins/` inside the server folder (next to
`rustlegacy_world.json`). Every file of the folder runs, unless the folder has an `enabled.txt` file: then only the
plugins it names run, one name per line (`#` starts a comment, an empty file runs none). It can also name a plugin of
rustlegacy.io/plugins with no file in the folder, which runs the copy that comes with the game. A game started in the
s&box editor reads the same file.

Create the folder if it does not exist. The server reads it every 2 seconds: a new or changed file starts within
2 seconds, a deleted file stops, and so does a name added to or removed from `enabled.txt`. No restart needed.

In game, an admin can do the same from **Admin > SERVER > Plugins**: each plugin of the folder, of the game and of the
addons, with an On/Off switch. On a lobby it changes the save's list, on a dedicated server it writes `enabled.txt`
(created with the plugins that run if there was none: a new file in the folder then waits to be turned on). Every plugin
restarts at each switch, as for a file change.

- A plugin's settings are in `plugins/config/<Name>.json`, written the first time it runs. Edit the file, then save the plugin file again (or run `rl_plugins_reload`) to apply them.
- Its saved data (scores, positions...) is in `plugins/data/<Name>.json`.
- `rl_plugins` in the server console lists the plugins and whether they run. Errors in a plugin show in the server console with the file, line and column; the game keeps running.
- `rl_plugins_reload` restarts every plugin.

When any plugin file changes, **all** plugins restart (each one's `OnUnloaded`, then `OnLoaded`). Plugins should keep
what matters in their data file, as Arena does.

### Admins and admin-only plugins

Admins are the host of a lobby, the accounts with the `admin` claim in `config/users.json` (dedicated server, see the
hosting guide) and the players made admin from **Admin > Players**. Plugins check it with `IsAdmin( player )`, and
their admin commands answer "is for admins" to everyone else.

To keep a whole plugin for admins, whatever its own settings say, list it in `rl_plugins_admin_only` (server console or
command line, kept from one start to the next):

```
rl_plugins_admin_only Give,Creative
```

Players who are not admins then do not see its commands, buttons, menus, HUD texts or markers, and its commands refuse
them. The plugin still runs for everyone (NoMobs keeps blocking mobs). `rl_plugins` shows "admins only" next to it.

### Groups and permissions

Plugins share groups and permissions, like on Oxide: a plugin asks "may this player use `kits.vip`?", and the server
owner decides who may, by putting players in groups and granting permissions to groups. Everyone is in `default`;
admins (and members of the `admin` group) have every permission. A permission ending in `.*` grants all those under
it (`kits.*`), `*` grants everything. It is all kept in `plugins/permissions.json`.

From the server console (or an admin's console):

| Command | Does |
| --- | --- |
| `rl_perm list` | Groups, their permissions, and the permissions the plugins declared |
| `rl_perm show <player\|group>` | A player's groups, or a group's permissions |
| `rl_perm group <name> [parent]` | Create a group, optionally inheriting another (`rl_perm group supporter`, `rl_perm group vip supporter`) |
| `rl_perm delete <group>` | Delete a group |
| `rl_perm add <player> <group>`, `rl_perm remove <player> <group>` | Put a player in a group or take them out: a name of someone online, or a SteamID |
| `rl_perm grant <group\|player> <perm>`, `rl_perm revoke ...` | Give or take back a permission |

With [Groups.cs](https://rustlegacy.io/plugins/Groups.cs), admins do the same in game (`/group`, with a menu).

Only install plugins you trust. A plugin can do anything an admin can: give items, teleport, kill, kick. It cannot
read or write files outside the game's data folder, reach the internet or touch the players' computers (the script
engine blocks it). One exception: a plugin can play an [Archipelago](#archipelago-rooms) room, through the game, which
writes the address of every room in the console.

## 2. Ready-made plugins

Sixty-three plugins come with the game's documentation, also on GitHub with screenshots:
[rustlegacyio/rustlegacy-plugins](https://github.com/rustlegacyio/rustlegacy-plugins). Download one, put it in the `plugins` folder, done. Nobody has to
learn a command.

| Players | |
| --- | --- |
| **P** (or `/plugins`) | The plugin menu: a tile for each thing to do, with what is going on ("3 playing", "Kit ready"). Right-click a tile to pin it at the top |
| **Y** and **U** | Answer an invitation (a duel, a clan, a game that starts, a vote) without opening anything |
| **E** held on a player | What you can do with them: pay, duel, invite to your clan, put a bounty on them |
| **G**, the map | Click a game in progress, a home or a safe zone |
| **E** on a person or an object | What an admin placed with [Stations](#stations) |
| The inventory screen | Buttons at its top left for some plugins, with **Server plugin key 1 to 4** (H, J, K and N by default) |

Drag a plugin window by its title to move it: it opens there next time. A double click on the title puts it back in the middle.
The drop button beside **Close** makes the windows more see-through.

Each player can change these keys in the s&box key bindings. The chat commands below all still work.

| | Plugins |
| --- | --- |
| **Mini-games** | [Arena](#arena), [Duel](#duel), [CaptureTheFlag](#capturetheflag), [BattleRoyale](#battleroyale), [Horde](#horde), [PropHunt](#prophunt), [Race](#race), [KingOfTheHill](#kingofthehill), [FloorIsLava](#floorislava), [Infection](#infection), [AnimalHunt](#animalhunt), [RaidTraining](#raidtraining), [TTT](#ttt), [Murder](#murder), [CatamountLeague](#catamountleague), [Party](#party), [Parkour](#parkour), 🆕 [Build](#build) |
| **Money and rewards** | [Economy](#economy), [Casino](#casino), [Cases](#cases), [Quests](#quests), [Levels](#levels), [Bounty](#bounty), [ChatGames](#chatgames), [Kits](#kits), [Recycler](#recycler), [Outpost](#outpost) |
| **PvP and raids** | [KillFeed](#killfeed), [Karma](#karma), [RaidBlock](#raidblock), [WipeBlock](#wipeblock), [SafeZones](#safezones), 🆕 [OfflineRaid](#offlineraid) |
| **Bases and community** | [Clans](#clans), [Home](#home), [Backpack](#backpack), [AutoDoors](#autodoors), [BaseLights](#baselights), [Teleporter](#teleporter), [Remover](#remover), [Votes](#votes), [AutoSplitter](#autosplitter), [Spray](#spray) |
| **World, events and items** | [Airdrop](#airdrop), [Meteor](#meteor), [AlphaWolf](#alphawolf), [Presents](#presents), [Survival](#survival), [Legendary](#legendary), [AK47](#ak47), [Rally](#rally), [NoMobs](#nomobs), [ClearSky](#clearsky), [NoGrass](#nograss), [Skinner](#skinner), [Dungeon](#dungeon), [Archipelago](#archipelago), 🆕 [Headlamp](#headlamp) |
| **Running the server** | [ServerInfo](#serverinfo), [Groups](#groups), [Chat](#chat), [Jail](#jail), [Give](#give), [Creative](#creative), [ReservedSlots](#reservedslots), [WipeTimer](#wipetimer), [Stations](#stations), [MapMaker](#mapmaker) |

### Arena

[Arena.cs](https://rustlegacy.io/plugins/Arena.cs) is a PvP training area, after the Legacy *ArenaMiniGames* plugin.
Players type `/arena join` (or use the **Arena** button, key 3) to fight. They respawn in the arena when they die, lose
nothing, and get their own inventory and position back with `/arena leave`. Fighters only hurt each other: nobody
outside can hit them, the island's bots and animals leave them alone, and nobody can be hurt in the first 3 seconds at a
spawn point. It works on a PvE server too (`rl_pvp 0`). No way in within 30 seconds of a fight, frozen, or with an admin mode on
(fly, god, hidden).

`/arena` opens the [Games window](#the-games-window): join a game, watch one, or create yours, public or private, with its mode, place
and bots. Several games run at once, even in the same place, each in its own [room](#rooms): survival goes on around them and nobody
outside sees or hears a fight. A private game counts for no ranking.

The fights are in the **Factory Radtown**, without its radiation, behind a red grid wall nobody walks through. An admin can pick
another place for the next games. **Bots** fill the arena up to 6 fighters, or the number you choose (0: none), and leave as players come in.

| Mode | Rules |
| --- | --- |
| `ffa` (free for all) | Everyone gets the same kit. The first to 15 kills wins the round |
| `randomkit` | The kit changes at each death (M4, MP5A4, shotgun, bolt action rifle, revolver...). The first to 15 kills wins |
| `gungame` | Each kill gives the next weapon of the list and full health, in a flash of stars. Everyone also carries a Pick Axe: one blow kills, and takes a weapon from the victim. The first to get a kill with the last one (the Pick Axe) wins |
| `teams` (Team Deathmatch) | Red against Blue, no friendly fire, each in their color. The first team to 30 kills wins |
| `rounds` (Gunfight) | Red against Blue, 2 against 2 unless the creator picks another size (1 to 8), one life each round. The fallen watch their own team until the next round. The last team standing wins the round; after 2 minutes, the one with more fighters left, then more health (level: the round is played again). Everyone gets a new kit, full health and another side each round. The first team to 5 rounds wins the match |
| `points` (Plunder) | Nobody dies: each hit steals a point from its victim, whose score can go below 0. Everyone has 150 health; at 0 you start again somewhere else with all of it back. The best score wins when the time is up |

A round starts after a 3 second countdown, gun in hand. Ammo is endless, guns do not wear out, the grass is off. A kill gives a medkit, 5 in a
row a Holo sight and 7 a Laser Sight, lost with your life (not in `gungame`). Killed, you come back as a ghost, unarmed, until the countdown ends.

The scores stay on the right of the screen, each kill shows its weapon, and 3, 5 or 10 kills in a row are announced with a
sound. So are the last 30 seconds, and a fighter or a team one kill from winning. A round also ends after 10 minutes (2 in `rounds`), and the best score wins. Kills against bots count for the round, not for `/arena top`.

When a round ends, everyone sees the winner live for 3 seconds, with the weapon and the distance of their last kill; nobody can act or be hurt meanwhile.
In teams, it is the one of the winning team still standing who killed last. If a bot won, the scores come at once.

In `rounds`, who joins in the middle of a round watches and plays the next one, who leaves is out, and a match waits until both teams have someone.
For the best players, a match of `rounds` is one round won, and emptying someone's health in `points` is a kill.

Set it up:

1. Copy `Arena.cs` into the `plugins` folder.
2. As an admin (or the host of a lobby), pick the mode, the bots and the place in the Arena settings of the Games window, or with the commands below. Fighters appear anywhere free in the place, away from their enemies.
3. To choose the spawn points yourself, stand on each one and type `/arena addspawn`, then `/arena place off` (no wall). A server that already had spawn points keeps them until an admin picks a place.
4. Kits, kills per round, the team size, rounds to win and length of a round of `rounds` (`TeamSize`, `RoundsToWin`, `RoundSeconds`), the health of `points` (`Resistance`), round length, size of the arena (`Radius`), the bots' aim (`BotAccuracy`, 0 to 1) and names, respawn delay, spawn protection, rewards (`KillItem`, `Streaks`), countdown (`ReadySeconds`) and the gun game's Pick Axe (`GunGameKnife`, empty: none) are in `plugins/config/Arena.json`.

| Command | Who | Does |
| --- | --- | --- |
| `/arena` | everyone | The Games window (also the Arena button): play, watch, create, the best players, and the settings for admins |
| `/arena join` | everyone | Into the fullest public game, or a new one |
| `/arena leave` | fighters | Back where you were, with your own inventory |
| `/arena top` | everyone | The 10 best killers and their rounds won |
| `/arena mode <mode>` | admins | The mode of the next games |
| `/arena bots 6` | admins | Bots join until there are 6 fighters (12 at most). `0`: no bots |
| `/arena place factory` | admins | Where the fights are: `random` (another rad town for each game), `factory`, `big`, `small`, `tanks`, `hangar`, `here` (around you) or `off` (your spawn points) |
| `/arena addspawn`, `/arena clearspawns` | admins | Spawn points |

Fighters who disconnect, or are in the arena when the server stops or the plugin restarts, get their things back.
An arena server that wants a clear sky for its fights adds [ClearSky](#clearsky).

### Creative

[Creative.cs](https://rustlegacy.io/plugins/Creative.cs): everyone can fly. The **Fly** button (key 1) or `/fly` turns
it on and off; flying players are back in the air after a respawn. Nobody flies in a mini-game. `AdminOnly` in `plugins/config/Creative.json` keeps
it to admins.

### Give

[Give.cs](https://rustlegacy.io/plugins/Give.cs): an item menu like the admin menu's. The **Give** button (key 2) or
`/give` opens it: a tab per category, a search box, the amount on top (one, ten, a hundred or a full stack), one click
gives the item. `/give <item> [amount]` gives directly (`/give Wood 500`). Admins only by default: set `AdminOnly` to
`false` in `plugins/config/Give.json` on a creative server.

### Airdrop

[Airdrop.cs](https://rustlegacy.io/plugins/Airdrop.cs) shows where the supply drops are. When a plane drops a crate,
every player gets a chat line with its distance, direction and map square; a marker follows each crate on screen and
on the map (G), and the top right corner of the HUD shows the nearest one. `/airdrop` opens a window with the crates and
what each player wants to see, kept across visits; `/airdrop chat|hud|marker on|off`
changes one part, `/airdrop off` and `/airdrop on` all of them. A part switched off in `plugins/config/Airdrop.json` is
off for everyone. In Legacy players found drops by watching the plane and the smoke:
this plugin makes that race shorter, so it is up to each server.

### NoMobs

[NoMobs.cs](https://rustlegacy.io/plugins/NoMobs.cs): no zombies and no mutants (and, if you want, no wildlife or only
some species, in `BlockedSpecies`: `"Wolf"`, `"Bear"`...). Those already on the island are removed when it starts; their
spawn points stay idle while it runs. Remove the file and they come back by themselves within `rl_mob_respawn` (5
minutes by default). Admins: `/mobs` opens a window where a click turns a kind on or off, like `/mobs zombie|mutant|animal on|off`. The AI
survivors are not mobs: `rl_bots 0` turns them off.

### ClearSky

[ClearSky.cs](https://rustlegacy.io/plugins/ClearSky.cs): no rain and no storm, a clear sky all the time. The weather is
the same for the whole island, so it is for the whole server: a shower never starts, and the admin menu's RAIN / STORM
and `rl_rain` are refused too. Remove the file and the showers come back by themselves. It is the example of
`CanChangeWeather` and `SetWeather`.

### ServerInfo

[ServerInfo.cs](https://rustlegacy.io/plugins/ServerInfo.cs): your server's own menu (`/info`, or the **Info** button). The
home page shows your banner, the players online, the player's map square and balance, and a tile for each plugin that
runs: the default list already knows the plugins of this page, and a tile only shows while its plugin is there. Your own
pages (rules, wipes, Discord...) are tabs on the left. New players see it once; the logo can also stay in the top left
corner of the HUD. With `"HelpOpensInfo": true`, `/help` opens it too.

Everything is in `plugins/config/ServerInfo.json`: `Title`, `Color`, `Banner`, `Text`, then `Pages` and `Links`. See
**Images** below for where images can be hosted.

```json
"Pages": [ { "Tab": "Wipes", "Icon": "event", "Lines": [ "Every <b>Friday</b> at 8 pm.", "Blueprints stay." ] } ],
"Links": [ { "Label": "Arena", "Text": "Fight, lose nothing", "Command": "/arena menu", "Plugin": "Arena", "Icon": "my_location" } ]
```

### Presents

[Presents.cs](https://rustlegacy.io/plugins/Presents.cs): Christmas presents scattered on the island; walk onto one
to open it (a few random items and a coin sound). Opened presents come back elsewhere every 10 minutes. The present
and the sound are not in the game: they come from the s&box cloud (see **Models and sounds from the s&box cloud**), and
players download them when they join. Admins: `/presents spawn`, `/presents clear`.

### Legendary

[Legendary.cs](https://rustlegacy.io/plugins/Legendary.cs): custom items made from the game's own, each with its own
color on its icon, a frame of that color in the inventory and its name in that color: a Golden M4 (25 % more damage, a
tighter spread, a gun of solid gold in hand and gold tracers), a green Hunter's Bow, a blue
Survivor's Medkit that stacks to 10, a Golden Vest, Binoculars, a Molten Pick Axe whose ore comes out smelted, and a
Diamond Hatchet that never wears out. Admins give them with
`/legendary`. They stay in inventories, boxes and the world save; if the plugin is removed, they turn back into the
plain M4, bow and medkit, and become legendary again when it comes back.

### Skinner

[Skinner.cs](https://rustlegacy.io/plugins/Skinner.cs): another look for the weapon or tool in hand, seen before it is put on. `/skin`, or the
**Skins** tile of the plugin menu, lists the skins of what you hold. A click shows one in 3D: in first person as you will hold it, on you as the
others will see it, or the item alone, turning. **Put it on** changes it; **Plain** gives the item its own look back.

A skin changes nothing else: the damage, the wear, the rounds loaded and the accessories stay. It stays on the item when it is dropped, stored or
looted, and in the world save. A custom item of another plugin (a Golden M4) keeps its own look.

It comes with 14 materials for six items (gold, diamond, rust, three camos, carbon, damascus, blueprint, oil, frost, night sky, radioactive,
molten) and an animated Liquid Metal M4. `plugins/config/Skinner.json` holds the list. A server that already has this file keeps its own list:
add the new materials to it, or delete the file to get them all.

| Setting of a skin | |
| --- | --- |
| `Name` | `"Gold"`: players read M4 (Gold) |
| `Items` | The items it fits, by their names in the admin menu |
| `Material` | `"gold"`, `"rust"`, `"molten"`... fits any item. The list is in **Custom items**, Materials |
| `Texture`, `WorldTexture`, `Fps` | Or a picture painted on one item's texture, in first person and as the others see it, as in **Custom items**, Skins |
| `Color` | Of its icon and its name |
| `Permission` | Who may put it on: `""` everyone, else a permission such as `"skinner.vip"` (`rl_perm grant vip skinner.vip`). The others can still look at it |

Every item of every skin is sent to every player who joins: keep it under a hundred in all.

### Headlamp

🆕 [Headlamp.cs](https://rustlegacy.io/plugins/Headlamp.cs): a lamp on a leather helmet. It lights where you look and leaves both hands free, for
a night in the woods or a cave of a base. Everyone knows how to make it: 5 leather, 30 metal fragments, 5 low grade fuel.

Wear it, then press the flashlight key (**F**) to switch it on or off; a flashlight on the gun in hand follows the same key. Its beam is weaker than a gun's, and it gives its wearer away
as much: players and bots see it.

`plugins/config/Headlamp.json` changes the color of the light (`"#ffb45a"` looks like a candle), the `Ingredients`, the crafting time and whether it needs a `Workbench`.
It is also the shortest example of `Light` on a piece of head armor ([Custom items](#custom-items)).

### AlphaWolf

[AlphaWolf.cs](https://rustlegacy.io/plugins/AlphaWolf.cs): a custom mob. Every 20 minutes an Alpha Wolf (half again
as big, black, 500 health, more leather and fat when butchered) appears somewhere on the island and everyone is told
the map square. One death out of four (`AirdropChance`) calls a supply drop over its body, for whoever gets there first.
Admins: `/alpha` spawns one in front of them, `/alpha clear` removes it.

### Economy

[Economy.cs](https://rustlegacy.io/plugins/Economy.cs): money for every player. It is earned by playing (25 every 10
minutes online, a bar on the HUD fills up to the next payday), by gathering (4 for every 100 resources) and by killing
other players (30). One window holds it all: your balance, your rank and the next payday on top, then six tabs.

| Command | Who | Does |
| --- | --- | --- |
| `/shop` | everyone | Resources, weapons, ammo, medical items, tools and building items in tiles, greyed when too expensive (also the **Shop** button) |
| `/sell` | everyone | Sell resources back: one lot, or all of them |
| `/pay`, `/pay <player> <amount>` | everyone | Send money to another player. **E** held on a player, then Pay, does the same |
| `/withdraw <amount>`, `/deposit [amount]` | everyone | Take money out as **Dollar** bills, or put the bills you carry back (all of them without an amount). Bills can be handed over, stashed, lost and stolen |
| `/balance`, `/richest` | everyone | Your money, the ten richest |
| `/eco settings` | everyone | Hide your balance or the payday bar on the HUD, mute the payday sound, for yourself only |
| `/eco give`, `take`, `set <player> <amount>` | admins | Change someone's money |

Prices, rewards and the items for sale are in `plugins/config/Economy.json`. Other plugins use this money through
[calls between plugins](#plugins-that-work-together): `CallPlugin( "Economy", "balance", steamId )`, `"take"` (answers
`ok` or `poor`), `"give"` and `"format"`.

`Dollar` is a game item, for any plugin: `Give( player, "Dollar", 50 )`. Up to 1000 in a slot, never looted nor crafted. Its
icon and the pile in hand show the amount: the exact bills up to 9, a folded wad thicker with every ten, then
one $100 bundle per hundred. `CashItem` in `Economy.json` sets another item, or none (`""`) to keep the money on the balances.

### Kits

[Kits.cs](https://rustlegacy.io/plugins/Kits.cs): kits claimed with `/kit` or the **Kits** button (key 4), each with its
own waiting time and, if wanted, a permission and a price (paid with [Economy](#economy); a kit with a price is closed while
Economy is not on the server, never free): `starter` for everyone (every
30 minutes), `vip` for the `vip` group (`kits.vip`, every hour), `admin` for admins (`kits.admin`). Players see the kits
they cannot claim, locked, so they know what VIP brings, and a countdown on the ones they already took. What does not fit
in the inventory lies in a bag at their feet.

Admins make kits in game: carry what the kit should hold, type `/kit new`, fill the form (name, description, minutes,
price, permission). `/kit edit` changes or deletes one. They are saved in `plugins/config/Kits.json`; a kit with the
permission `kits.event` is claimed by whoever gets it (`rl_perm grant event kits.event`).

### ReservedSlots

[ReservedSlots.cs](https://rustlegacy.io/plugins/ReservedSlots.cs): priority access. The last slots of the server (2 by
default) are kept for the players with `reservedslots.use` (the `vip` group, and admins): when only those are left,
anyone else is refused with a message and tries again later. s&box has no waiting line while connecting, so this is
how a priority queue works here: VIPs always find a slot.

### Home

[Home.cs](https://rustlegacy.io/plugins/Home.cs): a perk kept for a group. Players with `home.use` (the `vip` group,
and admins) save up to 3 homes with `/sethome [name]` and go back with `/home [name]`: 10 seconds standing still with a
countdown on screen, once every 15 minutes (admins: at once). Moving or being hurt cancels it. With several homes,
`/home` opens a window to choose one or forget one (`/home forget <name>`); `/home list` always opens it, with a field to
save a home where you stand. A click on a home on the map (G) goes there. A wipe clears the homes. One can be saved
in anyone's base, once inside. With [RaidBlock](#raidblock), no `/home` during a raid. Everyone else
is told it is a VIP perk. The numbers are in `plugins/config/Home.json`.

### Groups

[Groups.cs](https://rustlegacy.io/plugins/Groups.cs): admins manage groups in game. `/group` opens a menu with every
player online under each group (a click puts them in or takes them out); `/group add <player> <group>`,
`/group remove`, `/group create <name> [parent]`, `/group grant <group> <perm>`, `/group revoke`, `/group info`. Only the
server's owner changes the `admin` group.

### Chat

[Chat.cs](https://rustlegacy.io/plugins/Chat.cs): a tag before the name of admins (`[Admin]`) and of the `vip` group
(`[VIP]`, with a star) in the public chat, a word filter (the words of `BannedWords` in `plugins/config/Chat.json` become stars)
and a mute: admins type `/mute <player> [minutes]` (60 by default) and `/unmute <player>` (the SteamID of one who left; `/unmute` alone lists them). Add a tag for any group in
the settings, with an icon: a Material icon name or an image address (`Icon`), and its tooltip (`Tooltip`).

Emojis of your own: put pictures (`.png`, `.jpg`, `.webp` or `.gif`, 64 KB and 256 pixels a side at most) in the `plugins/emojis/` folder of the
server, as many as you want. `pepe.png` is `:pepe:` in the chat a few seconds later, without a restart. See [Emojis](#emojis).

### Remover

[Remover.cs](https://rustlegacy.io/plugins/Remover.cs): players take down a piece of their own building or an object
they placed by looking at it and typing `/remove` (or the **Remove** button, key 3), and get it back. Refused for
5 minutes after an explosion hit one of their buildings, so nobody pulls a door out mid raid. Admins remove anything, and
`/owner` tells whose a piece or an object is.

### Teleporter

[Teleporter.cs](https://rustlegacy.io/plugins/Teleporter.cs): a new object made by a plugin, the Teleport Pad. Admins
give two with `/teleporter [player]`; a player places them, and using one (E, **Teleport**) takes them to the other,
once every 30 seconds. Two pads per player. The pad is a Small Stash with a metal plate from the s&box cloud as its
model: the short file is a starting point for your own objects.

### Rally

[Rally.cs](https://rustlegacy.io/plugins/Rally.cs): a custom car, the Rally: an orange Catamount with a stronger engine
(top speed 35 instead of 28). Admins put one in front of them with `/rally`. The cars stay in the world and the
save; if the plugin is removed, the Rallies already out keep their color and speed.

### Survival

[Survival.cs](https://rustlegacy.io/plugins/Survival.cs): a harder island, and a reward for staying alive. The cold hurts
at night (3 health a minute), hunger comes half again as fast, gathering gives half, and you wake up with half your
health. Every minute alive earns a point and every 60 points is a level, which adds 10 to your maximum health, up to 200:
the health bar grows with it, and a death keeps the level. `/survival` opens yours (`/level` too, without [Levels](#levels)). The numbers are in
`plugins/config/Survival.json`, the points in `plugins/data/Survival.json`. It also adds a drink, the Rad Tonic (made at
a workbench from a Can of Beans and Anti-Radiation Pills, everyone knows the recipe), which clears 300 rads; half the guns
found in crates and airdrops come as a Rad Tonic instead, and the 9mm Pistol costs twice its metal. Remove the file and
the server's gathering, hunger, health, recipes and loot go back to normal.

### Outpost

[Outpost.cs](https://rustlegacy.io/plugins/Outpost.cs): a barter counter. An admin places it with `/outpost set` where
they stand, facing where they look: a trader in a pilot's suit, a soldier 3 m on each side and a lantern 1.5 m in front
that lights the counter at night. A sign over the trader carries what the first offer gives. Press E on the trader (**Trade**) to swap resources for supplies: 100 Wood for a
Bandage, 50 Metal Fragments for 30 556 Ammo, 20 Leather for a Small Medkit, one click per trade, greyed when you cannot
pay (nothing is taken if your inventory is full). Its tile in the menu (P), or `/trade`, says where he is. The trader cannot be hurt; the guards (kevlar, M4) both shoot whoever
hits one of them, then walk back to their post; killed, they drop their bag and come back when the plugins restart.
`/outpost remove` takes it all away. The position and the offers are in `plugins/config/Outpost.json`. It shows human
NPCs (`DefineBot` with the Soldier and Pilot bodies, `OnBotUse`) and a prop from the s&box cloud (`facepunch.lantern`)
lit with `SetLight`.

### AK47

[AK47.cs](https://rustlegacy.io/plugins/AK47.cs): Rust's AK-47, with the view model, world model, animations and sounds
of Facepunch's Rust packages on the s&box cloud. It fires the M4's ammo, hits 20 % harder and kicks harder, and is
crafted with the M4's recipe, known by everyone. Admins give one with `/ak47` (everyone with `AdminOnly: false` in
`plugins/config/AK47.json`). The same file is also the Workshop addon
**Rust AK-47 for Legacy** (see [Plugins in a Workshop addon](#plugins-in-a-workshop-addon)): the two ways to ship a
plugin, side by side. It used to be part of Legendary and keeps its item id, so the AK-47s already saved come back with
it; without it they are M4s.

### NoGrass

[NoGrass.cs](https://rustlegacy.io/plugins/NoGrass.cs): no grass on the island, for anyone, whatever their own graphics
options, so nobody hides in it. Trees and bushes stay. Remove the file and the grass comes back. It is the server setting
`rl_grass`, changed with `SetSetting`.

### Parkour

[Parkour.cs](https://rustlegacy.io/plugins/Parkour.cs): jump courses against the clock. Players stand on the start and touch the checkpoints
in order; `/parkour back` returns them to the last one while the clock runs. The five best times are on a board at the start.

An admin draws a course by walking it:

| Command | Does |
| --- | --- |
| `/parkour new <name>` | Its start, where you stand, looking where the course goes |
| `/parkour point` | A checkpoint, 40 at most |
| `/parkour finish` | The last point: the course is open |
| `/parkour undo` | Takes the last point away |
| `/parkour reset <name>`, `/parkour delete <name>` | Clears its times, deletes it |

### Build

🆕 [Build.cs](https://rustlegacy.io/plugins/Build.cs): one world where everybody builds together, with endless pieces, flying. Nothing is raided and
nobody dies. `/build` opens it (or the [Games window](#the-games-window)), and what they carry waits on the island. It stays when the last player leaves,
when the plugins restart and when the server does. Every **Monday at 5:00 UTC** it is erased and starts again: the corner of the screen says how long is
left, and everyone inside is told 1 hour, 15, 5 and 1 minutes before.

A first foundation marks a base: the 25 m around it are its owner's. They come back to it next time, find it under **My base**, and choose who else builds
there: players one by one, their team, their [clan](#clans). Everyone can visit the others under **Bases** and like them: the most liked come first.

| | |
| --- | --- |
| **N** | The window: pieces (wood and metal), objects (doors, boxes, fires, beds...), posters, my base, the other bases |
| **J** | Walk, or fly again |
| The red **Remover** (6) | Hit a piece, an object or a poster of your base: it is gone. One that holds others up asks for a second hit |
| `/build leave` | Back where they were, with their things |

Admins may build and remove in every base, and erase one from the **Bases** tab while they are in it.

In `plugins/config/Build.json`: where the world is (`X` and `Y` on the map, `WorldMeters` around it: the wide valley of M9), `BaseMeters`, what a base may have (`PiecesPerBase` 400,
`ObjectsPerBase` 60, `PostersPerBase` 10), what they may all have together (`Total` 6000), `MaxPlayers`, the `Hour` it always is there, and the `Pictures` of the
posters, as in [Spray](#spray). `CallPlugin( "Build", "left" )` answers "Erased in 3 d 4 h", for a sign.

### KingOfTheHill

[KingOfTheHill.cs](https://rustlegacy.io/plugins/KingOfTheHill.cs): a hill to hold. Stand on it alone, or with your
teammates only (`rl_team_size`), and your seconds add up; the first to 60 wins the prize. After 15 minutes it goes to whoever held it the
longest. With an enemy on the hill, nobody scores. Everyone is told who takes the hill and who is 10 seconds from winning, and sees the score, a marker to the hill and, up close, its red wall. Weapons, deaths and bags stay
the server's. The prize, the size of the hill and matches that start by themselves (`EveryMinutes`) are in
`plugins/config/KingOfTheHill.json`. It shows the [zones](#zones) of the API.

| Command | Who | Does |
| --- | --- | --- |
| `/koth` | everyone | Where the hill is; for admins, buttons to start a match where they stand, move the hill or stop |
| `/koth here` | admins | The hill is where they stand (saved) |
| `/koth start`, `/koth stop` | admins | Start or end a match. Without a hill yet, it is where they stand |

### Duel

[Duel.cs](https://rustlegacy.io/plugins/Duel.cs): one against one, with the same kit, behind a red wall nobody walks
through. `/duel` opens the [Games window](#the-games-window): open a duel for whoever takes it, take one, or watch one. `/duel <player>` goes straight to the form: the kit (M4, MP5A4, P250, Shotgun, Bolt Action Rifle, Hunting Bow,
Hatchet or Rock) and, with [Economy](#economy), a stake each puts in. The other player has 30 seconds to answer:
**Y** or **U**, `/duel accept` or `/duel decline`, or the buttons in `/duel`. **E** held on a player challenges them too.

Both are taken to the duel spot with full health, frozen for 5 seconds, then have 90 seconds, the last 10 announced. Time up: the most health
wins; a draw gives the stakes back. The last hit ends the duel without a death: no bag, no kill for the other plugins.
Both go back where they were with their own inventory, health and hunger, also after a disconnect or a restart.
Leaving during the fight loses it. They start `Distance` (40) meters apart, face to face, each behind three wooden barricades; more of them (`Cover`, 18) stand across the field, none on an admin's spot. Back home, **Y** asks for a rematch.

Each duel has its own [room](#rooms): the island never sees or touches it, and several run at once on the same spot. The other plugins'
commands are refused during a duel. No duel within 30 seconds of a fight with a player, during a raid block, in another mini-game or in a vehicle. The same two players count for the
ranking once per 30 minutes.

The form also picks the place: a rad town, an open field, or one at random.

Nobody around? Duel a bot: pick it as the opponent in the form. No stake, no ranking.

Admins: stand on the first start point and type `/duel spot`, then again on the second one, 5 to 80 m away. They are
the first choice of the next duels. `/duel clearspots` forgets them. Times, kits and `MaxStake` (0: no stakes) are in `plugins/config/Duel.json`.

### CaptureTheFlag

[CaptureTheFlag.cs](https://rustlegacy.io/plugins/CaptureTheFlag.cs): two teams, two flags. Take the enemy flag and bring it
to yours, which must be home. Your own inventory, health and position are put aside while you play and given back at the end,
when you leave, when you disconnect and after a crash.

- `/ctf`: the [Games window](#the-games-window), to join a match, watch one or create yours. `/ctf join`, `/ctf leave`, `/ctf top`.
- Several matches run at once, each in its own [room](#rooms), and you go on with your survival until yours starts.
- A match starts by itself 30 seconds after the first player joins, 5 when nobody else is on the server; without bots, after the second player joins. Who joins later goes to the smaller team.
- The creator picks the field: a hill to climb from both sides, a valley, boulders, an open field, pine woods, anywhere on the island, one of
  them at random, or a vote. With a vote, those who wait choose between 3 of them (`/ctf vote`).
- First to 3 captures, or the best score after 10 minutes. After a draw the next capture wins; none in 2 minutes: it stays a draw.
- A banner tells each player what to do when a flag moves: bring it home, protect who has it, or get yours back.
- At the end, **Y** plays the same match again (`/ctf again`).
- Blue wears denim, Red wears red. Teammates see each other as on a server team, and do not hurt each other.
- Wooden barricades (`Barricades`, 40), large chests, furnaces, sheds and barrels (`Props`, 30) stand between the bases, and nobody has grass to hide in.
- Each player gets a wood barricade with each life (`OwnBarricades`, 1). It goes anywhere but within 12 m of a flag (`NoBuildMeters`), admins included, and a new one
  replaces their last one.
- Two smoke grenades in the kit: bots do not see through the smoke, unless you shoot at them.
- The dead come back at once as unarmed ghosts, with a countdown to their weapons (`RespawnSeconds`, 10).
- Bots fill the teams up to the number the creator picks (`Bots`, 8, `MaxBots`) and leave as players join. They do not count for the prize.
- The enemy flag has its marker only when you have it in plain sight; the compass always shows it.
- The compass shows who carries a flag and where a fallen one lies. A teammate picks it up and has to carry it back to their base; nobody touches it for
  a minute (`FlagSeconds`, 60): it goes home by itself. One flag at a time for each player.
- Nobody outside the match sees or hurts its players. No joining within 30 seconds of a fight with a
  player, nor while raid blocked (RaidBlock).
- The winners get a prize when 4 players or more took part, once an hour per player (`PrizeMinutes`).

Admins: `/ctf red` and `/ctf blue` put a base where they stand (40 to 300 m apart): the first choice of the next matches. `/ctf random` forgets both, `/ctf start`
(alone too: practice), `/ctf stop` (the match you are in or watch, else all of them).

Settings in `plugins/config/CaptureTheFlag.json`: captures to win, minutes, players, distance between bases, kit, prize.

### BattleRoyale

[BattleRoyale.cs](https://rustlegacy.io/plugins/BattleRoyale.cs): a battle royale on the island. A plane flies everyone over
a circle of 350 m (down to 175 m when fewer than 20 fight) with a Rock: **Space** to jump, **Space** again for the parachute. Your own inventory, health and position are put
aside while you play and given back however you leave.

- `/br`: the [Games window](#the-games-window), to join a match, watch one or create yours. `/br join`, `/br leave`, `/br top`.
- The match starts 45 seconds after the first player joins, 5 if nobody else is online. Without bots, it waits for a fourth player (a second one for a
  private match). You go on with your survival until then.
- The creator picks the place: a rad town, the open country, one at random, or a vote of those who wait (`/br vote`).
- Crates of weapons, ammo, armor and medkits lie in the circle, with the loot, the wolves and the bears of that part of the island. Two
  airdrops fall during the match, marked for everyone. No crafting.
- Camps of barricades, houses of the rad towns and open bases of one floor fill the circle, never twice the same (`Props`, `Houses`, `Bases`), with
  loot inside. Zombies walk around them (`Zombies`) and drop what a crate holds.
- One gun in three comes with attachments: a silencer, a holo sight, a laser or a flashlight (`AttachmentChance`).
- A thick green gas covers the rest of the island; from the circle you see through it, and a bright line on the ground marks its edge. The edge closes in 6 steps down to 10 m over 10 minutes (as much less as the circle is smaller), then for good, and it hurts
  more at each step.
- One life: the fallen drop a bag and watch. The last one standing wins, with a prize when 4 players or more started a public match.
- The compass and the minimap show the circles, the airdrops and the nearest crates, the G map the circles. Nobody has grass to hide in.
- Crates are outlined, and marked, in the color of their first item: red for guns, orange for bows and tools, blue for armor, green for medical, yellow for
  the rest.
- Bots jump too, up to 12 fighters or the number the creator picks (`Bots`, `MaxBots`; 0: none): they loot the crates, fight each other and run from the gas. They do not count for the prize.
- Several matches run at once, each in its own [room](#rooms): the rest of the island plays on.

Admins: `/br here` adds a place where they stand, first choice of the next matches, `/br random` picks one each time, `/br start` (alone too:
practice), `/br stop` (the match you are in or watch, else all of them).

Settings in `plugins/config/BattleRoyale.json`: matches at once, players (2 at least), radius, minutes, steps, gas, crates and their contents, prize,
what stands in the circle. `MaxObjects` (1500) and `MaxZombies` (72) count all the matches together.

### FloorIsLava

[FloorIsLava.cs](https://rustlegacy.io/plugins/FloorIsLava.cs): The Floor is Lava, on the island: lava rises, step by step, and touching it
kills. The last one alive wins. Your own inventory, health and position are put aside while you play and given back however you leave.

- `/lava`: the [Games window](#the-games-window), to join a match, watch one or create yours. `/lava join`, `/lava leave`.
- The match starts 45 seconds after the first player joins, 5 if nobody else is online. Without bots, it waits for a third player (a second one for a
  private match). You go on with your survival until then.
- The creator picks the place: a rad town, whose roofs are the last refuge, a hill, or one at random.
- Everyone starts low with a Rock, in a walled field of 120 m. Crates of weapons, ammo, armor and medkits lie on the way up, and more come
  above the lava after each rise. No crafting.
- Nobody can hurt anybody before the first rise, about 35 seconds in: time for everyone to open a crate and climb.
- 7 rises, 25 seconds apart. Each takes the same share of the ground, and an alarm says 10 seconds before how many meters it goes up. Then the lava
  never stops again.
- The card shows the next level and how far above or under it you are. A marker, on the compass too, shows the highest
  ground one can walk to.
- One life: the fallen drop a bag and watch. A win is for honor: no prize, no ranking.
- Bots run uphill too, up to 8 fighters or the number the creator picks (`Bots`, `MaxBots`; 0: none): they loot the crates and fight.
- Several matches run at once, each in its own [room](#rooms) with its own lava (`room.SetSea`): the rest of the island keeps its shore.

Admins: `/lava start` (alone too: practice), `/lava stop` (the match you are in or watch, else all of them).

Settings in `plugins/config/FloorIsLava.json`: matches at once, players, bots, radius, rises and their times, crates and their contents.

### Horde

[Horde.cs](https://rustlegacy.io/plugins/Horde.cs): survive rounds of zombies together, at night, in the fog. Your own
inventory, health and position are put aside while you play and given back at the end, when you leave, when you disconnect
and after a crash.

- `/horde`: the [Games window](#the-games-window), to join a game, watch one or create yours. Several run at once, each in its own [room](#rooms). `/horde join`, `/horde leave`, `/horde again`, `/horde top`.
- The creator picks the place: a rad town, an open field, or one at random. 10 players at most; who joins during a round watches it, then plays.
- The rounds never stop: 8 seconds between two, each one bigger, tougher, then faster, and their blows a little stronger. You start with a P250 and 500 points.
- A hit pays 10 points, a kill 60, to the head 100, with a blade 130.
- Everything is bought where you stand, with E. Guns, grenades, first aid and armor hang on the walls; the ammo of a gun you carry is sold at the same place.
- The mystery box gives a random weapon for 950 points, and moves after a few draws.
- The field starts small. Each lamp you pay for pushes the fog back and opens more of it, with better things on its walls.
- The zombies climb out of the ground: runners (round 3), runts (4), spitters (5), brutes and screamers (6), bombers (7), leapers (8),
  splitters that leave three runts (9), ravagers (11).
  They do not think much, but they throw flesh at who they cannot reach, through walls too. A giant bear or a titan every 5 rounds. 25 alive at once at most, and the last ones are outlined through walls.
- From round 5 the runners and the runts hit without stopping, the plain zombies from round 7 (`HitRunningRound`): sprint, stepping back is not enough. The heavy ones always stop to hit.
- A dead zombie may leave a bonus, to walk through: ammo, instant kills, double points, a nuke or first aid, for the whole team.
- Who falls is down for 30 seconds: 3 seconds beside them with E get them up, and a bot does it too. Otherwise they are back for the next round, with the pistol. Everyone down: it is over.
- Bots help you, up to the number the creator picks (`Bots`, `MaxBots`), with better guns as the rounds go.
- Rewards go into your own inventory at the end, by rounds cleared (3, 5, 8, 10, 15), once an hour per player. None with bots or in a private game.

Admins: `/horde here` adds a field where they stand, first choice of the next games, `/horde random` picks a place each time, `/horde stop`.

Settings in `plugins/config/Horde.json`: the size of the field, players, bots, the first kit, what hangs on the walls and its prices (`Walls`), the lamps, the box, the rewards.

### PropHunt

[PropHunt.cs](https://rustlegacy.io/plugins/PropHunt.cs): hide as an object among real ones, or find the players among them.
Your own inventory, health and position are put aside while you play and given back at the end, when you leave, when you
disconnect and after a crash.

- `/prophunt`: the [Games window](#the-games-window), to join a match, watch one or create yours. Several run at once, each in its own [room](#rooms). `/prophunt join`, `/prophunt leave`, `/prophunt change`, `/prophunt taunt`.
- The match starts 30 seconds after the first player joins, 5 when nobody else is on the server: 4 rounds of 3 minutes, one hunter for four
  players. Who has hunted least is next. With `Bots` at 0, it waits for `MinPlayers` (3).
- The creator picks the place: a rad town, an open field, one at random, or a vote of those who wait (`/prophunt vote`).
- Small scenes fill it, indoors too: oil drums on a pallet, a workshop, a delivery, a camp. They change every match, and you hide as
  one of the things they are made of.
- The hunters wait far from the field, blind and frozen, for 25 seconds while the others hide as a barrel, a stack of tires, a crate or a furnace.
- Hidden players can change prop 3 times a round, and make a noise about every 30 seconds, announced on their screen. They can taunt sooner, every
  4 seconds at most. Each has its key and its button in the inventory.
- Each side sees its own team: its names over their heads, and a card with who is out or found.
- A hidden player hears their heart when a hunter comes within 12 m, twice as fast within 6 m. Nobody else hears it.
- Shooting a real object costs a hunter 3 health; the ground, a wall or another hunter, nothing. A hit gives 12 back. A hunter at 0 is out of the round.
- Bots hide and hunt too, up to the number the creator picks (`Bots`, 8 by default, `MaxBots`). Everyone sees the grass, whatever their options.
- Between two rounds, whoever was not found is outlined for everyone, through the walls.
- 1 point for each player found, 2 for each round survived. The scoreboard opens at the end.

Admins: `/prophunt here` adds a 40 m field where they stand, first choice of the next matches (no radiation inside),
`/prophunt random` picks a place each time, `/prophunt start` (alone too: hidden in odd rounds, hunter in even ones),
`/prophunt stop`.

Settings in `plugins/config/PropHunt.json`: players, radius, rounds, times, decoys, changes, noise (`TauntSeconds`, `TauntCooldown`), heartbeat (`HeartMeters`, 0: none), gun, shot cost, props,
and the `Scenes` (written as for [`room.Dress`](#rooms)).

### RaidTraining

[RaidTraining.cs](https://rustlegacy.io/plugins/RaidTraining.cs): learn to raid, in eight short raids. A furnished base stands in front of
you: get in, take the loot, bring it back to the start. Your own inventory, health and position are put aside while you play and given back at
the end, when you leave, when you disconnect and after a crash.

- `/raidtraining`: the [Games window](#the-games-window), to create a raid or join one that waits. Several run at once, each in its own [room](#rooms).
  `/raidtraining join`, `/raidtraining leave`, `/raidtraining retry`, `/raidtraining next`, `/raidtraining raids`, `/raidtraining top`.
- Each raid has one thing to teach, and the explosives for it. The walls, doors and charges are the game's own: what works here works on the island.

| Raid | What it teaches | Cheapest way in |
|---|---|---|
| 1. Worn door | A hatchet opens a wooden door. Slow, but it costs nothing | none |
| 2. Metal door | 2 C4 for a metal door, 4 for the metal wall beside it | 2 C4 |
| 3. Wrong door | Metal doors, but wooden walls: walk around it first | 2 C4 |
| 4. Three rooms | Only one room is worth it, and it changes each time: look through the windows | 4 C4 |
| 5. The roof | Four metal doors inside, one wooden door on the roof: build a ramp | 1 C4 |
| 6. Honeycomb | Empty rooms all around: the doors cost less than the walls | 6 C4 |
| 7. Clan base | Two floors, always defended: every blast wakes the next room | 6 C4 |
| 8. Online raid | Its owners repair what still stands and come back from their beds | 8 C4 |

- Three stars, each on its own: the time, the sulfur (no more than the cheapest way) and the loot (every box worth its charges). The card at the
  end puts yours beside the goal and the record. `/raidtraining raids` shows the stars of each raid.
- Everything is counted in sulfur, by the recipes of your server: 691 for a C4, 160 for an F1 grenade with the game's own.
- **Y** goes on to the next raid, **U** or **N** (plugin key 4) starts the same one again: a new base is up in about 5 seconds.
- A base always comes back at the same place, so that the times compare. For each raid, two rankings kept by team: the best times and the least sulfur.
  A private raid gives stars, but no ranking.
- Alone or with others, up to 6. Raiders cannot hurt each other. A death costs time and puts the loot back.
- Armed bots defend the last two raids, and the others when who creates the raid asks for it, with a ranking of its own. Some wait behind the base and
  come one by one as walls and doors fall, the others are in the rooms you blast your way into. The loot cannot be taken while one lives in its room.
- Against them you also get an MP5A4, leather armor and medkits. A kill takes 5 seconds off the clock and gives a medkit, a death adds 15.

Admins: `/raidtraining stop` ends the raid they are in or watch, else all of them.

Settings in `plugins/config/RaidTraining.json`: raids and players at once, seconds before the first raid, longest raid, `Defenders` (`false`: never in
the first six raids), `MaxDefenders` alive at once in a raid (10), the `Kit` against them, `DeathSeconds` and `KillSeconds`.

### TTT

[TTT.cs](https://rustlegacy.io/plugins/TTT.cs): Trouble in Terrorist Town, after the Garry's Mod gamemode. One player in 4 is secretly a traitor, the others must find them.
Bots fill the match, one player is enough. Your own inventory, health and position are put aside while you play and given back at the end,
when you leave, when you disconnect and after a crash.

- `/ttt`: the [Games window](#the-games-window), to create a match or join one that waits, where you pick or vote for the place. Several run at once, each in its own [room](#rooms). `/ttt join`, `/ttt leave`.
- 25 seconds to find a weapon in the outlined bags, while nobody can be hurt. Then 5 minutes.
- Each player is told their role alone, and reads it again with plugin key 4 (**N**) or `/ttt role`. The traitors know each other.
- The traitors start armed: a silenced P250, 2 grenades and 2 large medkits.
- No death is announced. E on the bag of a body tells everyone who it was, their role, the weapon and how long ago.
- Bots are innocents or traitors like anyone. They look for a weapon, walk about and examine bodies. A traitor strikes who is alone with it; an innocent
  only shoots who hurt it or who it saw kill. The round ends when no player is left.
- The innocents win when no traitor is left or when the time runs out, the traitors when no innocent is left.
- Who falls watches, and is only heard by the others who watch. Nobody can come and watch from outside: they could tell.

Admins: `/ttt start` starts at once with fewer players (alone: a practice, as the traitor), `/ttt stop`.

Settings in `plugins/config/TTT.json`: players, `PlayersPerTraitor`, `Bots` (8; less than 4: none, and the match waits for `MinPlayers`), `MaxBots`, `BotAccuracy`, radius, seconds to search, minutes, bags, `Weapons`, `TraitorKit`.

### Murder

[Murder.cs](https://rustlegacy.io/plugins/Murder.cs): one of you is the murderer, one of the others has the only gun, and nobody knows who is who.
After the Garry's Mod gamemode. **One player is enough**: bots fill the match. Your own inventory, health and position are put aside while you
play and given back at the end, when you leave, when you disconnect and after a crash.

- `/murder`: the [Games window](#the-games-window), to create a match or join one that waits, where you pick or vote for the place, the rounds and the bots. Several run at once, each in its own [room](#rooms). `/murder join`, `/murder leave`.
- Everyone gets a made-up name and the clothes of its color for the round. The real names come back when it ends.
- Each player is told their role alone, and reads it again with plugin key 4 (**N**) or `/murder role`. Nobody can be hurt for the first 8 seconds, and the hatchet and the gun stay in the belt until then.
- The murderer has a hatchet that kills in one blow. Plugin key 3 (**K**) throws it: they pick it up, or it comes back after 15 seconds.
- One innocent has a revolver: one bullet kills anyone, the murderer too, then it reloads. A bot's bullet does the same. It falls when they die, and the murderer cannot take it.
- Clues float around the place and keep coming. E takes them, and 5 of them make a gun.
- Who shoots an innocent drops the gun, and is slow and nearly blind for 25 seconds.
- After 90 seconds without a kill, the murderer leaves black smoke behind them until the next one.
- The murderer wins when nobody else is left, the innocents when the murderer is dead or after 4 minutes. 4 rounds, then the ranking.
- Alone with bots, you are the murderer in odd rounds, and a bot is in even ones.
- Who falls watches, and is only heard by the others who watch. Nobody can come and watch from outside: they could tell.

Admins: `/murder start` starts at once with fewer players (3 at least, bots included), `/murder stop`.

Settings in `plugins/config/Murder.json`: players, bots and their aim, rounds, minutes, radius, `SmokeSeconds`, `PunishSeconds`, `CluesForGun`, `ClueSeconds`.

### Race

[Race.cs](https://rustlegacy.io/plugins/Race.cs): races in the Catamount, against others or against the clock. Your own
inventory, health and position are put aside while you race and given back at the end, when you leave, when you disconnect
and after a crash.

- `/race`: the [Games window](#the-games-window), to join a race, watch one or create yours: the circuit (or a random one), 1 to 5 laps and the vehicle. Several run at once, even on
  the same circuit, each in its own [room](#rooms).
- Seven circuits come with the plugin:
  - **Easy Loop**, and **Ramp Run**, with jumps, barriers and two forks where a short way is harder than the long one;
  - on the island's own road, **Barn Road**, half through the woods, with tires, containers and spools on the way, and **Midnight Run**, one lap of 4 km at nightfall;
  - over the sea, **Skyline** (a city at night), **Lava Run** (around a volcano) and **Docks** (a harbour), with jumps, and a shortcut without walls.
- The circuit that the window and `/race join` offer first is drawn by lot, another one after each public race.
- Places on the grid are drawn by lot too. The same race again starts the other way round than it finished, the last one in front.
- **Shift** with the throttle is the car's boost: 4 seconds on a gauge that fills up again in 15, and by 15 % (first) to 40 % (last) at each checkpoint. Emptied, it
  only comes back from a quarter. Close behind another car (its slipstream) it fills up in 4 seconds, even while you boost, and the bolts on the road give some of it: 20 % to the
  first, up to 50 % to the last. They stay there for everybody.
- The vehicle is the car. The motorbike and the minicopter are offered too while their Workshop addon (Rust Motorbike, Rust Minicopter) runs on
  the server.
- In a minicopter, each checkpoint is an upright ring in the air, 16 m wide. Fly through them in order: a ring you missed must be
  flown through before the next one counts.
- It starts after 30 seconds (5 when nobody else is on the server), or at once when who opened it presses **Y** (`/race start`). A private race waits for
  that **Y**, 3 minutes at most.
- You start at the wheel on the grid, each in a car of their own color, then 3, 2, 1, GO.
- Drive through the arches in order: the next one shines, for you alone, and boards with arrows show the bends. The screen shows your place, lap, best lap,
  clock, boost and the gaps, and the minimap the other cars.
- `/race reset`, or **Server plugin key 4** (N), puts your car back at the last checkpoint (every 5 seconds at most), `/race leave` ends your race.
- After 3 seconds on its roof or its side, or off the track, your vehicle goes back there by itself, and at once when it falls from a road in the air.
- The best lap of each player is kept for each circuit and each vehicle. Alone, the ghost of the circuit's best lap runs beside you.
- Bots drive the cars or the motorbikes left, up to the number the creator picks (`Bots`, 4, `MaxBots`). They wait a little for the best player or catch them up, keep no record, and do not fly.
- The last lap is announced, and the winner at the end. Then **Y** runs the same race again (`/race again`).
- Racers are not hurt and hurt nobody, race cars take no damage, and they are removed at the end.

Admins make the circuits: `/race new <name>`, then `/race point` at the start line and at each checkpoint (25 m apart at
least, 60 at most), then `/race save`. Leave 30 m of free, flat ground behind the start line for the grid, on a [MapMaker](#mapmaker) track too: cars go only where they fit and
can drive to the line, beside a rock or water rather than in it. When some do not fit, they start ahead of the line, bots stay away, and the admins in the race read it in the chat. Saving a name again replaces that
circuit and its records. `/race delete <number>`, `/race stop`. A checkpoint marked more than 10 m up (from a minicopter) has its
ring there; the other rings are `RingHeight` over the ground.

They can also assemble a track from pieces, on flat ground: it stands in the race's room only. Type `/race new <name>`, stand on
the start line facing the race, then type one `/race piece` after the other until the track is back at the start line, and
`/race save`. Each answer says where the track ends. `/race piece undo` takes the last piece away, and `;` puts several in one
message.

| Piece | What it is |
|---|---|
| `straight 50` | 50 m ahead (5 to 300) |
| `curve 90 22` | 90 degrees to the left around a 22 m radius (10 to 180 degrees, 15 to 100 m); `curve -90 22`: to the right |
| `ramp 10 2` | A slope of 10 degrees up to 2 m high (8 to 20 degrees, 0.5 to 4 m). A landing comes right after it |
| `landing 10 2 4` | 4 m of air (1 to 12), then a slope of 10 degrees from 2 m high down to the ground |
| `barrier left` | Tires across the left half of the road, or the right one |
| `fork` ... `or` ... `join` | Two ways to the same place: the pieces of the long one after `fork`, those of the short one after `or`, then `join`. Both count |

The road is 12 m wide between two low walls, 1,500 m long at most, and must not cross itself. The pieces set the checkpoints:
25 m apart at least, and none in the 40 m before a ramp, so that a car put back there can still make the jump. Leave 40 m
between the start line and the first ramp, and 60 m without a jump or a barrier before the start line, for the grid. From a
standstill 50 m before it, a car leaves a ramp at about 19 m/s and flies about 8 m.

Another plugin can add a track. The answer is `"ok"`, or why the track is refused; the same track again keeps its records:

```csharp
// name, start line, yaw, pieces
CallPlugin( "Race", "track", "My Track", "24803,61732,5167", "90", "straight 50; curve 180 30; straight 100; curve 180 30; straight 50" );
```

A portal or a sign can show the race that is played next: `CallPlugin( "Race", "next" )` answers five lines, the circuit, the vehicle, the laps, its
picture (`ui/games/shots/...`) and how many players wait in it (`0`: nobody opened it yet). It is the circuit drawn by lot, or the public race that waits with the
most players. `/games play race` opens or joins it.

Settings in `plugins/config/Race.json`: racers, lobby and grid seconds, checkpoint size, ring height, time left after the
first finish.

### Infection

[Infection.cs](https://rustlegacy.io/plugins/Infection.cs): everyone runs, then one of them turns into a Fast Zombie (two from 7 players and bots, three from 12, four from 17), and whoever it hits becomes one too, where they stand: one blow is enough, against bots as well.
Your own inventory, health and position are put aside while you play and given back at the end, when you leave, when you
disconnect and after a crash.

- `/infection`: the [Games window](#the-games-window), to join a match, watch one or create yours: the place, the minutes and the bots. Several run at once, each in its own [room](#rooms). `/infection join`, `/infection leave`.
- The match starts 30 seconds after the first player joins, 5 when nobody else is on the server: bots fill it up to 9. With `Bots` at 0, it waits for `MinPlayers` (3).
  Everyone has 15 seconds to run before the first zombies turn.
- The survivors have a P250 that never runs out of ammo, a hatchet and two medkits. Whoever is still alive after 5 minutes wins.
- A zombie sees itself in third person, runs at 10 m/s and attacks with **left click**. Killed, it is back 3 seconds later, far
  from the survivors. Zombies do not hurt each other, neither do survivors.
- The fewer zombies, the stronger they come back: 160 health against 3 survivors or more for each zombie, 100 against 1.5 or more,
  else the creature's own 60. `ZombieHealth` and `ZombieDamage` set one strength for all of them. Only a Zombie or a Fast Zombie grows.
- The last survivor is outlined for everyone, through the walls, in a match of three or more. The zombies win when nobody is left. If the last zombie leaves the game, another
  survivor turns.
- Bots fill a match up to the number the creator picks (`Bots`, 9 by default, `MaxBots`), and one player is then enough. They move around and shoot as
  survivors; one that is hit becomes a zombie of the game.
- The console says who turned, who hit them and how each match ended.

Admins: `/infection stop`.

Settings in `plugins/config/Infection.json`: players, radius, times, kit, bots, and what the zombies are (`Creature`, `ZombieHealth`, `ZombieDamage`).

### AnimalHunt

[AnimalHunt.cs](https://rustlegacy.io/plugins/AnimalHunt.cs): half of you are animals, among real ones, the others hunt them, and the two sides swap every round.
Your own inventory, health and position are put aside while you play and given back at the end, when you leave, when you
disconnect and after a crash.

- `/animalhunt`: the [Games window](#the-games-window), to join a match, watch one or create yours: the place, the rounds and their length. Several run at once, each in its own [room](#rooms). `/animalhunt join`, `/animalhunt leave`.
- The match starts 30 seconds after the first player joins, 5 when nobody else is on the server: 4 rounds of 3 minutes. The two sides start across the field from each other.
- The beasts see themselves in third person and bite with **left click**: wolf, bear, boar, stag, chicken or rabbit. The smaller, the weaker the bite and
  the fewer bullets they take: one for the rabbit. Their own animal is outlined for them alone. The field has no grass.
- Real animals of the same kinds walk the field with them (`Decoys`, 18), hurt nobody and never leave it. Each hit on one costs a hunter 15 health (`WrongHit`); a hit on a player, nothing.
- The hunters have a Bolt Action Rifle that never runs out of ammo, a hatchet and two medkits.
- One life a round: who falls watches the others until the next one. The hunters win a round when no beast is left, the beasts when no hunter is
  left or when the time runs out. The beasts that win are then outlined for everyone, through the walls, until the next round.
- Who is still alone at the start is the beast of every round, against 3 bots (`Bots`; 0: the match waits for a second player), which take them for a real
  animal until they run, bite or come near. From two players up there are no bots.
- The side with the most rounds wins. The scoreboard shows the kills.

Admins: `/animalhunt stop`.

Settings in `plugins/config/AnimalHunt.json`: players, bots, radius, rounds, minutes, kit, `Decoys`, `WrongHit`, and the `Disguises`, given out in turn (`Creature`, `Health`, `Damage`, `Speed`).

### CatamountLeague

[CatamountLeague.cs](https://rustlegacy.io/plugins/CatamountLeague.cs): football in cars, Red against Blue, from 1 against 1 to 4 against 4.
Your own inventory, health and position are put aside while you play and given back at the end, when you leave, when you
disconnect and after a crash.

- `/ball`: the [Games window](#the-games-window), to join a match, watch one or create yours: players on each side (1 to 4), goals to win (5), minutes (5),
  time of day. Several run at once, each in its own [room](#rooms).
- Bots fill both sides at the kick-off, up to the number the creator picks (`Bots`, 4 on each side; `BotSkill`: Easy, Normal or Hard), and leave their
  seat to who joins. Goals and wins against bots alone do not rank.
- You are at the wheel at once. Alone and without bots, it is a goal challenge: as many goals as you can in 90 seconds, from your first touch of the ball. The next ball waits in
  another place each time, always in the same order. Your best score is kept, in a private match too; hit the ball again for another try.
- The card shows the speed of your last hit and of the ball after it. `/ball corner` puts the ball in a corner, without the clock.
- The goal to shoot in is marked **Score here**.
- The match starts 20 seconds after there is a player on each side (5 when it is full). Others can still join the smaller side.
- At the kick-off everyone is on their side, then 3, 2, 1, GO: the engines start at GO.
- The whole ball in a goal scores. The last player who touched it is announced, an own goal too, then cars and ball go back to their places.
- First to 5 goals, or the best score when the time is up. After a draw the next goal wins; none in 3 minutes: it stays a draw.
- A car on its roof or stuck for 3 seconds is put back on its wheels, a car or a ball that leaves the pitch comes back to it.
- The foot of the walls is sloped, so the ball rolls back to the field, and glass closes the stadium: the ball bounces off it.
- **Shift** is a rocket, in the air too. Its gauge lasts 3 seconds and fills on the pads that glow: up to the top on the 6 big ones (corners and halfway
  line), a little on the 16 small ones. They glow again after 10 and 5 seconds.
- **Space** jumps, and once more in the air. Up there **W S A D** turn the car and **Ctrl** with A or D rolls it; on the ground Ctrl is the handbrake.
  Normal and Hard bots boost and jump too.
- Nobody is hurt, the cars take no damage and need no fuel, and nobody gets out: `/ball leave` ends your match. When a side is empty, the other wins.
- The card shows the score, the clock and the goals, the minimap the cars and the ball. Best scorers, in matches and in the challenge: `/ball top`; goals of private matches do not count there.
- At the end of a public match, **Y** plays the same one again (`/ball again`).

There is no field to set up: the stadium, a pitch of 84 m by 56 with its stands, floats in the sky above the map, for those in the match only. `/ball stop` (admins)
ends the match they are in or watch, else all of them.

Settings in `plugins/config/CatamountLeague.json`: matches at the same time, goals, minutes, players on each side, bots, seconds before the kick-off, minutes of golden goal.

### Party

[Party.cs](https://rustlegacy.io/plugins/Party.cs): an evening of mini-games. The players of a party vote for a game, play it together, score points, and
start again until the last round.

- `/party`: the [Games window](#the-games-window), to open a party (1 to 10 rounds, public or private) or join one, also while it runs. Once in one: the vote or the scores.
- The first vote comes 60 seconds after the second player; who opened the party starts sooner with **Start now**, also alone when a game of your server can be played alone.
- The vote: one card for each mini-game of your server that fits the players who are free now, for 20 seconds, or until all have voted. Level: one of them at random. The game just played is
  left out when there are two others or more, and there is no vote when only one fits.
- The game is played in a private match with the server's settings: nobody else comes in, and no prize or ranking of that game. It starts within 10 seconds once everyone is in. Not started after 3 minutes (too few are left for it): the round is over, without points.
- Who is dead, in a fight or in another game is told why they stay out, and can join as long as the match is open.
- Points: one for each player of the party you finished ahead of. A team that wins scores as many as the other side has players, a traitor who wins alone as many as they fooled. Who leaves before the end is behind everyone. A draw gives nothing. The last round counts double.
- The scores stay on the right of the screen between two games. After the last round the final ranking stays there for 25 seconds (no window to close), and **Y** starts another party with the same players.
- Who leaves the server leaves the party. It goes on with the others, and ends early when no game fits them any more.

The party takes nothing from its players: between two games they are on the island with their own things, where they were, and can be attacked there. Each game
puts their things aside and gives them back itself.

It plays Arena, CaptureTheFlag, BattleRoyale, Horde, PropHunt, Race, FloorIsLava, Infection, AnimalHunt, TTT, Murder and CatamountLeague, those that run on your server, and any plugin that
[says who won](#the-games-window). A game with bots in its settings needs fewer players.

Settings in `plugins/config/Party.json`: parties at the same time, players, `Rounds`, seconds of the lobby, of the vote and between two rounds, `RoundMinutes` (25: a longer round stops without points).

### Casino

[Casino.cs](https://rustlegacy.io/plugins/Casino.cs): four games in one window, for the money of [Economy](#economy). Without
Economy the window says so and bets are in Dollars, bills an admin or another plugin gives (a `Casino.json` from before keeps its `BetItem`, Paper).

| Command | Who | Does |
| --- | --- | --- |
| `/casino` | Everyone | The window, on Slots |
| `/casino wheel`, `/casino blackjack`, `/casino flip` | Everyone | Opens that game |

| Game | Rules | Comes back to players |
| --- | --- | --- |
| Slots | Three of a kind pays x3 to x400, exactly two Wood give the bet back | 93.9 % |
| Wheel | 40 segments: x0, x1.5, x2, x3, x5, x10 | 95 % |
| Blackjack | A fresh deck each hand, dealer stands on 17, blackjack pays 3:2, Hit / Stand / Double | Depends on play |
| Coin flip | Two players, same stake, 30 seconds to accept; the loser can ask for a rematch with **Y** | 100 %, the house takes nothing |

- The strips turn inside the window and hold exactly the symbols the server draws from. Spin waits until they stop.
- A stake is written before it is taken. Whoever leaves is still paid, and their blackjack hand stands; a hand cut by a restart of
  the plugins is refunded.
- The window shows what you won or lost this session and in all.
- `plugins/config/Casino.json`: `MinBet` (10) and `MaxBet` (500), `BetItem`, `MinItems` and `MaxItems` without Economy,
  `AnnounceTimes` (everyone hears of a win of 100 times the bet).

**Game money only.** Never link it to real money: no selling the money bet here, no buying back what is won.

### Cases

[Cases.cs](https://rustlegacy.io/plugins/Cases.cs): case opening. Each case shows everything inside with its exact odds; a strip
runs in the window, stops on the item, and it is yours.

| Command | Who | Does |
| --- | --- | --- |
| `/case` | Everyone | Your cases, the free one, what is inside each, the prizes waiting for you |
| `/case give <player\|all> <case> <count>` | Admins | Gives 1 to 100 cases to players online; `<case>` is the first word of its name (`supply`, `weapon`, `elite`) |

- One **Supply Case** is free every 12 hours. The Supply, Weapon and Elite cases cost $150, $600 and $2,000 with
  [Economy](#economy), or 12, 40 and 120 Low Quality Metal without it.
- The server draws first and writes the prize in `plugins/data/Cases.json` before it takes the price. Someone who leaves, dies or has
  a full inventory claims it later in `/case`. With 3 prizes waiting, they must be claimed before another opening.
- Everyone hears of a prize with odds of 1 % or less (`AnnouncePercent`).
- `plugins/config/Cases.json` holds the cases: price, color, icon, and 2 to 40 items with their `Weight` (odds = weight / sum of the
  case's weights) and `Rarity` (Common, Uncommon, Rare, Epic, Legendary). A price of 0 takes a case off sale.

**Game money only.** Never sell cases, or the money that buys them, for real money: paid random prizes are gambling, against
Steam's and s&box's rules, and against the law in many countries.

### Quests

[Quests.cs](https://rustlegacy.io/plugins/Quests.cs): ten quests, two at a time: wolves, bears, zombies, AI survivors, wood,
metal ore, sulfur ore, ammo to craft, crates and players. A notice counts each kill (each quarter of a long quest); at the end, **Y** takes the
reward without opening the window. The quest is back after 3 hours. Rewards are items, plus money with Economy.

The Daily tab, or **Y** on the notice when you join, gives one reward a day, from midnight UTC, better each day up to an Explosive Charge on day 7. A missed day
starts over at day 1.

What a full inventory cannot hold falls in a bag at the player's feet. Nothing counts, and no reward can be taken, in a
mini-game. Quests, rewards and delays are in `plugins/config/Quests.json`; the top of the file lists the kinds of quests
(`kill`, `gather`, `craft`, `loot`, `player`). A server that already has this file keeps its own list: to get the ammo quest, add a
quest with `"Kind": "craft"`, `"Target": "9mm Ammo,556 Ammo"` and `"Count": 250`.

| Command | Who | Does |
| --- | --- | --- |
| `/quests` | everyone | Take a quest, follow it, get its reward |
| `/quests daily` | everyone | The daily reward |

### Levels

[Levels.cs](https://rustlegacy.io/plugins/Levels.cs): experience for gathering, crafting, animals, zombies, AI survivors and player
kills. Leaving level N takes N x 100 XP. A death costs a quarter of the XP of the level under way, never a level. Each level
gives a skill point.

Seven skills with 5 ranks each: Lumberjack, Miner and Hunter (+10% wood, ore or carcass per rank), Runner (+3% speed), Tough
skin (-3% damage from animals and zombies), Medic (+2 health from a bandage or a medkit) and Scavenger (4% chance of an extra
find in a crate). Points can be taken back for free once a day.

A thin bar above the belt shows the XP for a few seconds (`XpBar`: `gain`, `always` or `off`), and the level is a tag in the
chat (`ChatTag`). Teammates, clan mates, fresh spawns and mini-games give nothing, and the same victim counts every 30 minutes.
Crafting gives 10 XP per minute of the recipe's own time (`CraftXpPerMinute`, 0: none): an M4 takes 60 seconds, so 10 XP, and 250
gunpowder about the same; a workbench or a faster server changes nothing.
XP values and Scavenger's finds are in `plugins/config/Levels.json`.

| Command | Who | Does |
| --- | --- | --- |
| `/skills`, `/level` | everyone | Your level and skills; one click spends a point |
| `/skills top`, `/skills earn` | everyone | The best players; what gives XP |
| `/skills xp <player> <n>` | admins | Give experience |

### Bounty

[Bounty.cs](https://rustlegacy.io/plugins/Bounty.cs): put a price on a player's head, and whoever kills them collects
it, while the target is online. `/bounty` lists the active bounties with their reward, the time left and who placed them. `/bounty new`, or
`/bounty <player>`, opens the form: the reward, the amount, and a switch to stay anonymous.

With [Economy](#economy) the stake is money (50 to 100,000). Without it, the stake is items you carry, from a list of
ammo, metal, explosives and medkits. It is taken when you place the bounty. Several bounties on one head add up.
Everyone gets a notice, and the target sees a BOUNTY plaque above their health.

Nobody collected after 2 hours: the stake goes back to who placed it. A reward or a refund in items waits for a player
who is offline, dead, in a mini-game or has no room left, also across a restart.

The target's teammates (now, or when the bounty was placed) and clan mates ([Clans](#clans)) cannot collect, nor can
who placed it or an admin who hides. Kills in mini-games do not count. A player can have 3 bounties running, with 60
seconds between two. All of it is in `plugins/config/Bounty.json`: `Hours`, `MinMoney`, `MaxMoney`, `MaxPerPlayer`,
`WaitSeconds` and the `Items` that can be staked.

### ChatGames

[ChatGames.cs](https://rustlegacy.io/plugins/ChatGames.cs): every 15 minutes, from 3 players online, a question shows on a card
at the right for 45 seconds, with what there is to win: money with Economy, or an item. The first to write the answer in the chat gets it. Halfway through, a word to find
shows its first letter.

Five games: mental arithmetic, an item's name with its letters mixed up, a number from 1 to 100 (the card narrows down as
players guess), a sentence to write first, and a quiz about recipes, read from the server's own.

An item won while dead or in a mini-game is handed over afterwards. Words, sentences, prizes, `EveryMinutes` and `MinPlayers`
are in `plugins/config/ChatGames.json`.

| Command | Who | Does |
| --- | --- | --- |
| `/game` | everyone | Your wins and the best players |
| `/game start [math, scramble, number, type or quiz]` | admins | Start a game now |

### Recycler

[Recycler.cs](https://rustlegacy.io/plugins/Recycler.cs): machines that take items apart. Admins place them, in a town for instance;
players press **E** on one.

| Command | Who | Does |
| --- | --- | --- |
| **E** on the machine, or `/recycle` beside it (4 m) | Everyone | What you carry and what each item gives back; click to recycle one, or the whole stack. It asks first for a single item (a gun, a tool). Away from a machine, `/recycle` says where the nearest one is |
| `/recycler add` | Admins | Places one on the ground or floor you look at (8 m) |
| `/recycler remove` | Admins | Takes away the nearest one (10 m) |

- It gives back half of the game's recipe, rounded down, and a quarter for an item that is worn (under half its condition) or partly
  used. An M4 gives 15 Low Quality Metal, an MP5A4 10, a P250 6.
- A weapon can be paid in **Paper** instead: M4 15, Bolt Action Rifle 17, MP5A4 10, P250 and Shotgun 6, 9mm Pistol and Revolver 5,
  Pipe Shotgun 3, Hunting Bow and HandCannon 1; half for a worn one. That is half the wood and metal of the recipe, 1 Paper for
  10 Wood, 1 Low Quality Metal or 15 Metal Fragments. The list is `Paper` in the config: change it, or empty it (`{}`) for no Paper.
  A config file written by an older version does not list it: it keeps these amounts.
- The returns follow the recipes: a plugin that changes a recipe changes what it returns. Items without a recipe, or too cheap to
  give anything back, are not listed. Custom items of plugins are refused.
- It does not take ammo. What is loaded in a weapon is given back. Its mods are lost, and the window says so first.
- What does not fit in the inventory lies in a bag at the player's feet for 10 minutes.
- `plugins/config/Recycler.json`: `Share` (0.5), `WornShare` (0.5), `Paper`, `Refused` (item names), `Reach`, `Model`, `Tint`. The places are
  in `plugins/data/Recycler.json`.

### KillFeed

[KillFeed.cs](https://rustlegacy.io/plugins/KillFeed.cs) shows every PvP kill at the top right of the screen: the
killer, the weapon as a white shape, the victim, the distance past 30 m and a red HS for a headshot. The line also
marks a long shot (past 100 m), a revenge, a domination (the same victim 3 times in a row) and the end of a streak.

An announcer calls first blood (once per plugin start, with at least 3 players online) and kill streaks: a line and a
sound at 3, 5 and 7 kills without dying, a banner at 10.

`/killfeed` opens your stats (kills, deaths, K/D, best streak, longest shot), the top killers and the longest shots.
`/killfeed on|off` shows or hides the feed for you only, `/killfeed sound` does the same for the announcer's sounds;
both are kept across visits.

Killing a teammate, or the same player again within 5 minutes, shows in the feed but counts for nothing. Kills in
mini-games (Arena, Duel) stay out of it, and an admin who hides their name or body never appears. In
`plugins/config/KillFeed.json`, `ShowBots` adds the AI survivors, `ShowOtherDeaths` the animals, falls and hunger (both
off by default), and `Announcer: false` keeps only the feed.

### Karma

[Karma.cs](https://rustlegacy.io/plugins/Karma.cs): heroes and bandits. Who you kill changes your karma, and your karma
gives you a rank, shown with its icon before your name in the chat: Saint (300), Hero (100), Good (30), Neutral,
Outlaw (-30), Bandit (-100), Warlord (-300).

| You kill | Karma |
| --- | --- |
| An Outlaw, a Bandit or a Warlord | +20 |
| Someone with no gun, bow or grenade in their belt | -15 |
| A Hero or a Saint | -25 |

Killing who hit you first costs nothing. The same victim counts once per 30 minutes; teammates, clan mates
([Clans](#clans)) and mini-games (Arena, Duel) never count.

`/karma` opens your rank with a bar to the next one and what changes it, the top heroes and the top bandits. Admins:
`/karma set <player> <karma>`. The points, the ranks, their colors and icons are in `plugins/config/Karma.json`. With
`DailyKits` on, a rank with a `Kit` gives it once a day through `/karma claim` (off by default); what does not fit is in a bag at their feet.

### RaidBlock

[RaidBlock.cs](https://rustlegacy.io/plugins/RaidBlock.cs): no teleporting out of a raid. When an explosive (C4, F1 grenade)
hits someone else's base, everyone within 150 m is raid blocked for 5 minutes, and each piece destroyed starts the 5 minutes
again. Who walks up to the raid later is blocked too, and leaving the server does not clear it. A **RAID BLOCK** plaque shows
the time left, and `/home`, `/kit`, `/shop`, `/trade`... are refused until it ends (`Commands` in the config; `"arena join"`
refuses only that use of a command). So are all the mini-games. The owner, if online, gets one alert per raid with the map square. Blowing up your own
base, your team's or your clan's blocks nobody.

Two more rules, off by default, in `plugins/config/RaidBlock.json`:

- `RaidHoursOn`: outside the raid hours (`RaidDays`, `RaidFromHour`, `RaidToHour`, UTC) explosives do nothing to other people's
  bases. A charge that would do nothing stays in the player's inventory. The AI survivors' raids follow the hours too: a door that
  holds keeps its base from being looted.
- `MaxRaidsPerDay`: bases a player may raid each day (UTC). A raid counts from the first piece destroyed, for their whole team.
  Going back to the same base the same day is the same raid, even after a pause or a restart of the server.

| Command | Who | Does |
| --- | --- | --- |
| `/raid` | everyone | Your block, your team's raids today, the raid hours and when they open |
| `/raid test` | admins | Blocks everyone around you, as if your base was hit here |

Other plugins ask `CallPlugin( "RaidBlock", "blocked", steamId )`: the seconds left, `"0"` when free.

### WipeBlock

[WipeBlock.cs](https://rustlegacy.io/plugins/WipeBlock.cs): the big weapons wait after a wipe. A locked item cannot be crafted,
held nor placed; found ones can be kept for later. `/wipeblock` shows each item with its countdown, the unlocked ones lit, and
everyone gets a notice when one unlocks.

| Item | Hours after the wipe |
| --- | --- |
| P250 | 2 |
| Shotgun | 4 |
| MP5A4 | 6 |
| F1 Grenade | 12 |
| M4, Bolt Action Rifle | 24 |
| Explosive Charge | 48 |

The list is in `plugins/config/WipeBlock.json`. A plugin's weapon made from a locked one (a golden M4) is locked with it. Admins
are exempt (`AdminsExempt`), and nothing is locked in a mini-game. The hours count from the world's last wipe; in a lobby, from the time its world has been running.
`WipeDate` sets another date (UTC). Without any known date nothing is locked.

| Command | Who | Does |
| --- | --- | --- |
| `/wipeblock` | everyone | What is locked, and for how long |
| `/wipeblock reset` | admins | The hours start again from now |

### SafeZones

[SafeZones.cs](https://rustlegacy.io/plugins/SafeZones.cs): places where nobody fights: a market, an outpost, the spawn
beach. No damage in or out, no building, no animals. A plaque tells who is safe, a green wall shows the zone up close, and
the map shows it to everyone.

Whoever attacks a player is hostile for 60 seconds (`HostileSeconds`) and safe nowhere: nobody runs into a zone to escape,
nobody shoots from one. The color of the wall and the map icon are in `plugins/config/SafeZones.json`. It shows the zone
rules of the API: `NoDamage`, `NoBuild`, `NoMobs`.

| Command | Who | Does |
| --- | --- | --- |
| `/safezone` | everyone | The safe zones and how far they are |
| `/safezone add <meters> [name]` | admins | A safe zone where they stand |
| `/safezone remove` | admins | Remove the one they stand in |

### OfflineRaid

🆕 [OfflineRaid.cs](https://rustlegacy.io/plugins/OfflineRaid.cs): no raid while nobody is home. Once the owners of a base have all been
gone for 15 minutes, its walls, its doors and everything placed on it take no damage. Storage boxes and Wood Shelters are safe anywhere;
a barricade, a gateway or a bag alone on the ground is not. The owners are who built the base and the guests of their doors, with their
team and their clan ([Clans](#clans)): one of them online, and the base can be raided.

Leaving does not stop a raid: a base hit by an explosive, or that lost a piece, stays open until 15 minutes after the last hit. The
raider gets a short message, and a charge that would do nothing stays in their inventory. The times are kept through a restart of the
server. The bases of the AI survivors are never protected.

Settings, in `plugins/config/OfflineRaid.json`:

- `OfflineMinutes`: minutes after the last owner left before the base is protected (15).
- `FightMinutes`: minutes a base stays open after the last hit of a raid (15).
- `DamagePercent`: the part of the damage a protected base still takes, from 0 (none, by default) to 100.
- `RaidHoursOn`, `RaidFromHour`, `RaidToHour` (UTC): no base is protected during these hours. Off by default.

| Command | Who | Does |
| --- | --- | --- |
| `/offline` | everyone | Is the base you look at protected? Its owners and the admins also see why not |

### Clans

[Clans.cs](https://rustlegacy.io/plugins/Clans.cs): a name, a colored tag in the chat and up to 10 members, online or not.
Members do not hurt each other and open each other's doors, and allied clans do not hurt each other. Officers can turn on
friendly fire, turn off shared doors and show members on the map (off by default).

The owner names officers, who invite, remove members and choose up to 2 allies. An alliance needs the agreement of both
clans. When the owner leaves, the next in rank takes over. Clans stay after a wipe, and mini-games ignore them.

Members earn the clan XP: 10 for 100 resources gathered, 50 for a player killed. There are 5 levels, at 500, 1,500, 3,000, 5,000
and 7,500 XP, and each gives every member 2 % more resources.

The owner can declare war on another clan, which cannot refuse. It lasts 14 days and the most kills win: both clans see the score
in their window, and the winner is announced to everyone. A clan is in one war at a time, never against an ally, and a clan that
disbands loses. Both clans then have 2 days of peace, as a new clan does. The same player counts once every 30 minutes.

An invitation is a notice answered with **Y** or **U** (**E** held on a player invites them); with `InvitePopup` it opens a window for a player who is not fighting, dead or in a mini-game. `MaxMembers`,
`MaxAllies`, `SharedDoors`, `MapMarkers`, `BannedTags`, `MaxLevel`, `XpPerLevel`, `GatherXpPer100`, `KillXp`, `GatherBonus`,
`WarDays` and `PeaceDays` are in `plugins/config/Clans.json`. `MaxLevel` 0 turns the levels off, `WarDays` 0 the wars. A file
written by an older version does not list the new settings: they keep their defaults until you add them.

Other plugins ask `CallPlugin( "Clans", "same", idA, idB )` (`"yes"` or `"no"`) and `CallPlugin( "Clans", "clan", steamId )`
(the tag, or `""`).

| Command | Who | Does |
| --- | --- | --- |
| `/clan` | everyone | Create a clan, answer an invitation, or manage yours |
| `/clan top` | everyone | The clans with the most kills |
| `/clan war` | members | The war and its score |
| `/clan war <tag>` | the owner | Declare war on this clan; it asks first |
| `/c <message>` | members | Talk to your clan |

### Backpack

[Backpack.cs](https://rustlegacy.io/plugins/Backpack.cs): 12 more slots for everyone, from the **Backpack** button of the
inventory screen or `/backpack`. The `backpack.large` permission gives 24 slots, `backpack.huge` 36. A lost permission never
eats what is already inside.

When its owner dies, awake or asleep, what it holds falls in a second bag with theirs, for 30 minutes (`DropOnDeath`,
`BagMinutes`). It does not open during a raid block (RaidBlock), which closes it, nor in a mini-game. `BannedItems` lists what cannot go in.
`ShowOnBack` puts a small bag on the back of players who carry something in theirs.

**A wipe of the world empties every backpack** (`ClearOnWipe`, on by default; lobbies keep them). Settings are in
`plugins/config/Backpack.json`, contents in `plugins/data/Backpack.json`, written at each change.

| Command | Who | Does |
| --- | --- | --- |
| `/backpack` | everyone | Open your backpack |

### AutoDoors

[AutoDoors.cs](https://rustlegacy.io/plugins/AutoDoors.cs): the doors and gates you open close by themselves, 8 seconds later by
default. Each player picks their own delay or turns it off with `/autodoor`, and it is saved. A door closed by hand is left
alone, one opened again starts over, and a door waits while someone stands in its doorway. Players are told about the command
once, the first time they open a door. It speaks the seven languages of the game: an example to translate yours, see **Translate your plugin**.

In `plugins/config/AutoDoors.json`: `DefaultSeconds` (`0`: off until a player turns it on) and `Hint`.

| Command | Who | Does |
| --- | --- | --- |
| `/autodoor` | everyone | A window with a slider |
| `/autodoor 15` | everyone | Your doors close after 15 seconds (2 to 60) |
| `/autodoor off`, `/autodoor on` | everyone | Turn it off, or back on |

### BaseLights

[BaseLights.cs](https://rustlegacy.io/plugins/BaseLights.cs): colored lights for bases, on any wall, ceiling, door, box or other
object that you or a teammate placed.

| Command | Who | Does |
| --- | --- | --- |
| `/light`, looking at your base (6 m) | Everyone | Light on or off, color, reach, only at night |
| `/light` elsewhere | Everyone | Your lights, how far they are, Remove |

- Six colors: Warm, Cold, Red, Blue, Green, Purple. Reach from 2 to 10 meters.
- 8 lights per player, one per wall or object.
- A light goes away with what carries it, and comes back after a restart. If its carrier is not found after a start (a host with
  several saves), it is kept for 14 days.
- Lights shine only when a player is around (150 to 300 m). Each player's game shows 64 plugin lights at most.
- `plugins/config/BaseLights.json`: `PerPlayer` (8), `MaxMeters` (10, up to 30), `NightFrom` (18.5) and `NightTo` (6), in hours of
  the game.

It shows `SetLight`, on placed objects and on an invisible prop for building pieces.

### Votes

[Votes.cs](https://rustlegacy.io/plugins/Votes.cs): `/vote` opens the votes. Players can ask to skip the night, stop the rain or
kick someone, with a reason from a list. Admins ask any question with 2 to 4 answers. A vote lasts 60 seconds, or until everyone online has voted: one vote each,
changeable, with the question, the counts and the time left on a card at the right of the screen.

- **Night and rain** pass with more Yes than No, and 5 Yes or half of the players.
- **A kick** needs 6 players online, more Yes than No, at least 5 Yes and half of the players. Admins cannot be kicked, nor can
  someone in a raid ([RaidBlock](#raidblock)). Who is kicked stays out 10 minutes, even if they left before the end.

There are 2 minutes between two votes; a player waits 10 minutes before starting another one (30 for a kick), and the same
question waits 10 minutes. Admins do not wait. Everything is in `plugins/config/Votes.json`, with `AskAtSunset` (off by default)
to start the night vote by itself every evening.

| Command | Who | Does |
| --- | --- | --- |
| `/vote` | everyone | The vote under way, or the window to start one |
| `/vote 1` to `/vote 4` | everyone | Vote |
| `/vote night`, `/vote rain`, `/vote kick` | everyone | Start one |
| `/vote ask`, `/vote cancel` | admins | Ask a question; stop the vote under way |

### AutoSplitter

[AutoSplitter.cs](https://rustlegacy.io/plugins/AutoSplitter.cs): the wood and the ore put in a furnace spread evenly over its
slots, 3 per item at most. Each player turns it on or off for themselves in a small window, and the furnace of a player who
turned it off is left alone. Campfires are too: each of their slots has its own use.

The furnace cooks at the same speed, as in Legacy: it burns one stack of wood and melts one stack of each ore at a time. A
furnace with no room loses what it makes, so the last 3 free slots are never used, and split stacks go back together when room
runs out.

In `plugins/config/AutoSplitter.json`: `OnByDefault`, `Items` (wood, metal ore and sulfur ore), `SlotsPerItem` and `KeepFree`.

| Command | Who | Does |
| --- | --- | --- |
| `/autosplitter` | everyone | A window with its switch |
| `/autosplitter on`, `/autosplitter off` | everyone | Turn it on or off |

It shows `OnItemStored`, `OnContainerChanged` and `MoveItem`.

### Spray

[Spray.cs](https://rustlegacy.io/plugins/Spray.cs): players put a tag on a wall, the ground, a rock or a car, among the pictures you
list. Look at the wall, open the **Spray** tile of the plugin menu (P) and pick one.

| Command | Who | Does |
| --- | --- | --- |
| `/spray` | Everyone | The pictures; a click puts one where you look |
| `/spray here`, its button, **Server plugin key 1** | Everyone | The last picture again, without a window |
| `/spray clean` | Everyone | Remove your tags |
| `/spray`, looking at a tag | Admins | Whose it is, **Remove this tag**, **Remove all their tags** |
| `/spray remove`, `/spray clear <name or SteamID>` | Admins | The same without the window, for a player who left too (SteamID) |

Settings, in `plugins/config/Spray.json`:

- `Images`: the pictures, each with a `Name`, an `Image` and a `Color`. `Image` is an https address on one of the
  [allowed sites](#images), 2048 pixels at most, better with a transparent background, or a `.png` of the game (`ui/side/m4_white.png`).
  `Color` paints a white picture; leave `#ffffff` for one in color.
- `Width` (1.2 meters), `PerPlayer` (3: one more takes the oldest away), `CooldownSeconds` (20), `Minutes` (60; 0: until the plugins
  restart), `Reach` (4 meters), `Key` (1; 0: no key).

Tags go away with the wall they are on, and with a wipe. A plugin reload or a server restart puts them back for the time they had left,
except those on a car or in a mini-game. It shows `SpawnPoster`, `AimedPoster` and `PlayEffect`.

### Meteor

[Meteor.cs](https://rustlegacy.io/plugins/Meteor.cs): every 45 to 75 minutes a meteor falls on open ground near a town. Everyone gets
a minute's warning, with the map cell and an icon on the map; within 150 m it also shows on the screen and the compass, and says when it can be mined. For its last
14 seconds it crosses the sky on fire, with a roar heard from far away.

| Command | Who | Does |
| --- | --- | --- |
| `/meteor` | Admins | Sends one now |
| `/meteor here` | Admins | Sends one 25 to 80 m from you |
| `/meteor stop` | Admins | Takes it away |

- The impact kills within 6 m and hurts up to 12 m. For a minute the meteor is too hot to mine, in a
  cloud of smoke: 10 health a second within 6 m, and radiation 12 m around.
- It never stops burning: after that, whoever mines it still loses 2 health a second within 5 m. Bring bandages, or friends.
- Nine pieces break off and land 8 to 30 m around. They hurt whoever is under them (70 health at most) and burn where they lie. After
  30 seconds they are cold: mine them too, 40 Sulfur Ore or Metal Ore in a big one, 10 in a small one.
- It has 1,500 health, written above it. Mine it, shoot it or blow it up: 500 Sulfur Ore, 500 Metal Ore and 60 Low Quality Metal are
  shared by the damage each player does, and paid as it breaks. What does not fit lies in a bag at the end.
- It never lands within 60 m of anything built, and nobody can build within 20 m of it. It is gone after 15 minutes, and its pieces too.
- `plugins/config/Meteor.json`: `MinMinutes` and `MaxMinutes` (`MinMinutes` 0: only with `/meteor`), `MinPlayers`, `WarnSeconds`,
  `FallSeconds`, `StayMinutes`, `Health`, `ImpactDamage`, `Pieces`, `BigPieces`, `PieceOre`, `PieceDamage`, `HotSeconds`, `BurnDamage`,
  `MiningBurn`, `MeteorHotSeconds`, `RadMeters`, `RadsPerSecond`, `FromBuildings`, `Rewards`.

It shows props that move, burn, smoke, glow, sound and take damage (`MoveProp`, `SetPropFire`, `SetPropSmoke`, `SetLight`, `SetPropSound`,
`SetPropHealth`, `OnPropDamaged`).

### Dungeon

[Dungeon.cs](https://rustlegacy.io/plugins/Dungeon.cs): every 60 to 90 minutes a portal opens on open ground near a town, for 15 minutes,
announced and on everyone's map. Inside, three waves of mobs and a boss, in a [room](#rooms) of your own.

| Command | Who | Does |
| --- | --- | --- |
| `/dungeon` | Everyone | Where the portal is, and the rules |
| `/dungeon leave` | Everyone | Out of the dungeon, back at the portal |
| `/dungeon open` | Admins | Opens a portal now |
| `/dungeon here` | Admins | Opens one close to you |
| `/dungeon stop` | Admins | Closes it and sends everyone out |

- The portal is a glowing door under a pillar of light. E on it takes you in. Whoever presses E in the next 20 seconds comes with you, 6 players at most; after that, they start their own. With nobody else on the server, the first wave comes after 5 seconds.
- You fight with your own things. Players cannot hurt each other inside, drop anything or craft.
- Three waves, with runners from the second and brutes in the third, then the Warden, with its health on screen; at half of it, it calls its guards. 12 minutes for all of it.
- **Dying inside drops nothing**: you wake up at the portal with everything you had, at half health and without reward. You can go in again.
- When the Warden is dead, a chest gives each survivor their own share and takes them back to the portal. What does not fit lies in a bag at their feet. One share per player and per portal.
- The way out is open at any time. A disconnection, a reload of the plugins or a crash bring you back to the portal with your things, and a share already won waits for you. The portal itself opens again after a reload.
- Nobody can go in within 30 seconds of a fight or during a raid, and nobody can build within 20 m of the portal.
- `plugins/config/Dungeon.json`: `MinMinutes` and `MaxMinutes` (`MinMinutes` 0: only with `/dungeon open`), `MinPlayers`, `StayMinutes`,
  `FromBuildings`, `GatherSeconds`, `MaxPlayers`, `MaxGroups`, `RunMinutes`, `Radius`, `Mobs`, `MobsPerPlayer`, `MobsPerWave`, `MaxAlive`,
  `BossHealth`, `BossHealthPerPlayer`, `Rewards`.

### Archipelago

[Archipelago.cs](https://rustlegacy.io/plugins/Archipelago.cs): your world plays one slot of an [Archipelago](https://archipelago.gg)
multiworld, a randomizer that mixes several games. Your recipes are hidden in the other games, and what you buy here sends them
their items. It works alone or with friends, and a lobby is the simplest way: only the host connects, the others join as usual.

1. Someone generates the multiworld with Archipelago and the Rust Legacy apworld. One YAML file is one world, however many play in it:
   [make yours here](https://rustlegacy.io/archipelago).
2. Host a **new world** with the Legacy+ preset and turn this plugin on.
3. A window asks for the room: its address, the slot's name, the password if there is one. In the chat: `/ap archipelago.gg:12345 YourSlot`.

The whole setup, for someone who never played Archipelago: [rustlegacy-archipelago](https://github.com/rustlegacyio/rustlegacy-archipelago).

| Command | Who | Does |
| --- | --- | --- |
| `/ap` | Everyone | The window: Shop, Deliveries, Log, Connection |
| `/ap hint <item>` | Everyone | Asks the room where an item is |
| `/ap <text>` | Everyone | Talks in the room, under your name. A line that starts with `!` is a command of the room, for admins |
| `/ap hud` | Everyone | Shows or hides the pot on your screen |
| `/ap <address:port> <slot>` | Admins | Joins a room. With a password, use the window |
| `/ap connect force` | Admins | Uses this world although someone already built or learned something in it |
| `/ap continue` | Admins | After a wipe, goes on with the seed in the new world |
| `/ap disconnect` | Admins | Back to the usual game. The seed is kept |

- Everyone starts with 25 recipes, from the bow to the wooden base. The others come from the multiworld, to every player at once. Research and blueprints teach nothing.
- The shop has four paths, bought in order: Gathering, Combat, Building and Exploration. A check asks for a price and something done, such as 900 wood or 12 crates. The pot and the progress belong to everyone.
- Gathering, hunting, zombies, mutants and AI survivors fill the pot, and so does a payday every 10 minutes. This money has nothing to do with Economy.
- Weapons, tools, armor and explosives you have not received leave the loot and are sold to the pot when someone opens it.
- The goal is the multiworld vault, under the Archipelago logo on the map. It stays sealed until the six recipes of the Explosive Charge are received: its sign says how many are left. Then the chat tells everyone, and a beam rises over it. It opens with Explosive Charges placed on it, 20 by default, and its six orbs go dark as they blow. Nothing else can be built within 15 m.
- What the room says about your slot shows in the chat, with the name of the player who bought the check: "RedFive sent Dice Fragment to Friend". `/ap log` keeps the last 60 lines.
- If the room is down, play on: purchases are saved and sent when it answers again. Each world remembers its room, and a seed can go on in another world.
- Zombies and airdrops stay on while a seed is played, because some checks ask for them.
- s&box only reaches a server on your own computer on the ports 80, 443, 8080 and 8443: `localhost:8080`.
- `plugins/config/Archipelago.json`: where the vault stands and where its door looks (`VaultX`, `VaultY`, `VaultZ`, `VaultYaw`), on flat open ground: it is 12 m wide.
- The [Archipelago logo](https://github.com/ArchipelagoMW/Archipelago) is by Krista Corkos and Christopher Wilson, [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/): credit them, and no commercial use.

### Jail

[Jail.cs](https://rustlegacy.io/plugins/Jail.cs), for admins: stand where the jail should be and type `/jail here` (5 m around
you, behind a wall nobody walks through), then `/jail` to pick a player, the minutes and a reason. A second tab lists the
prisoners with their time left and a Release button.

A prisoner keeps their inventory, takes and does no damage, and cannot hold, place, loot or drop anything, use doors or cars,
nor run plugin commands except the allowed ones. If they die anyway they come back in the jail with their things. A **JAIL**
plaque shows the time left. Only time online counts: the sentence goes on after a disconnect or a server restart. While they are
offline their body sleeps where they were taken from, not in the jail. At the end they go back there.

Nobody but an admin builds next to the jail. The radius, the wall's color, `MaxMinutes` and `AllowedCommands` are in
`plugins/config/Jail.json`.

| Command | Who | Does |
| --- | --- | --- |
| `/jail` | admins | The window. A prisoner sees their time left |
| `/jail here` | admins | Put the jail where you stand, or move it |
| `/jail Bob 30 toxic chat` | admins | Jail Bob for 30 minutes of play |
| `/jail release Bob` | admins | Free him now |

### WipeTimer

[WipeTimer.cs](https://rustlegacy.io/plugins/WipeTimer.cs): when the next wipe is. `/wipe` shows the last wipe, the next one, the
days between them and how far along this one is. In the last 24 hours a small countdown sits under the compass, and a banner
warns everyone 24 h, 6 h, 1 h, 10 min and 1 min before.

The date is the server's own (`rl_next_wipe`, `rl_wipe_cycle`), with "full wipe" or "map wipe" when the server knows it. In a
lobby, or to announce another date, an admin types `/wipe set`. The plugin only tells: it never wipes anything.

In `plugins/config/WipeTimer.json`: `ShowPill` (`always`, `lastday` or `never`), `WarnMinutes`, `NextWipe` (UTC).

| Command | Who | Does |
| --- | --- | --- |
| `/wipe` | everyone | Last wipe, next wipe |
| `/wipe set 2026-12-15 18:00` | admins | Announce this date (UTC) |
| `/wipe set off` | admins | Back to the server's own date |

### Stations

[Stations.cs](https://rustlegacy.io/plugins/Stations.cs): puts the other plugins in the world. A merchant opens the shop, a crate
opens the cases, a guard signs players up for the arena: they walk up and press **E**.

Admins look at the ground, type `/station` (or **Stations** in the plugin menu) and click the plugin it opens. **Other command**
takes any command of a plugin, without the `/`: `info rules`. The station appears and its window opens. The **Placed** tab lists
them all; a click opens one again.

It stands in 3D on the right of the window and follows every change; nothing changes in the world until **Save**. Drag it to turn it.

| Tab | What it changes |
| --- | --- |
| **Look** | What stands there, with a picture of each: a person, a box, furniture, decor, or no body at all: **Sign only** or **Floating item**. **Gate** is walked through, **Winners board** shows the five players who won the most matches |
| **Body** | A person has a pose (idle, crouch, walk, run; aim and reload for soldiers, work and sleep for survivors), something in hand or nothing, and a survivor's clothes. An object has a size. Also where it faces, and whether it is on the map. **Walk through** opens it to whoever walks in, without **E** |
| **Sign** | Its name, a small line under it, its color (**Auto**: amber for money, red for fights, lime for games, white for the rest), a dark **plate** or the **text** alone, **above** the station or on its **front** (people carry it at their legs), the height of the letters, its place in every direction, the opacity of the plate and a halo |
| **Item** | An item that floats over it: the real one, turning or still, or its icon. Its size, its place and its speed |
| **Light** | A halo round the person or the object, seen within 40 m, and a colored light |

**Same style for all** gives the sign, the halo and the light of this station to every other.

**E** runs the command as the player who pressed it, with their rights. When its plugin is off, the station says "Closed for
now". Stations stay after a restart.

The 25 looks are in `plugins/config/Stations.json`. Add your own there, with a model of the game or of a sbox.game package, and
the heading it goes under (`Group`); its picture draws itself. Without a model and with `"Body": "None"`, `Item` is what floats there.
`Colors` holds the colors to choose from.

| Command | Who | Does |
| --- | --- | --- |
| `/station` | admins | Place one where they look, change it, move it or remove it |

### MapMaker

[MapMaker.cs](https://rustlegacy.io/plugins/MapMaker.cs): build an arena, a flag map or a race track in the game, save it, and the
mini-games can use it.

An admin goes where the map should be, on foot, and opens **Map maker** in the plugin menu. They choose **Arena**, **Flag map** or **Race track**, and
build there alone, flying, out of sight of everyone, in their own [room](#rooms): the island's terrain and buildings are there, the players and their
bases are not. Their own things wait for them, and nothing hurts them.

| Tab | What it does |
| --- | --- |
| **Objects** | Barrels, walls, containers, whole buildings, furniture, with a picture of each. Click one: it follows the view, see-through. Click to place it, as many times as you want |
| **Building** | Foundations, walls, doorways, ceilings, pillars, stairs and ramps, in wood and metal. Start with a foundation: the other pieces line up with it. A ceiling aimed at the floor goes on top of the walls |
| **Places** | What the games look for: spawn points (anyone, Red, Blue), a flag base and a goal for each team, the start line and the checkpoints in their order, the middle and the edge of an arena or a flag map. The slider sets the radius of the next one |
| **Map** | Its name, the game it is made for, what it still needs |

The keys are written on the screen while placing:

| Key | Does |
| --- | --- |
| Left click | Places it |
| Right click | Removes the object or the place looked at |
| Wheel | Turns it. **R** makes the wheel tilt it, lean it, then raise it |
| **F** | Grid off or on: every 50 cm for objects, the cells of a base for building pieces |
| **X** | Takes back the last action, then the ones before |
| **Q** | Opens the window again |

Two of the same object never stack at the same spot. A checkpoint placed right after you removed one takes its number: that is how to move a start line.
With the Race plugin running, the map maker tells you when fewer than 6 cars fit behind the start line of a race: a rock, a wall, a steep slope, water.

**Save** writes the map; the first page lists the saved ones, to change, copy or delete. Who leaves without saving, disconnects or sees the
server restart finds their map again under **Not saved yet**.

**Share a map**: each one is a file, `plugins/data/MapMaker/<name>.json`. Copy it to the same folder of another server, open the map maker there: it is in the list (its name: letters, digits, spaces and `. , ' _ -` only). A map is at the same place
of the island on every server. A file from elsewhere is checked: objects that this server does not know and broken entries are left out, and the page of the map
says which. One that was replaced while the server runs is read again when the plugins restart.

In `plugins/config/MapMaker.json`, `MaxProps` is how many objects a map may have (200, 500 at most) and `MoreObjects` adds yours, with a model of the game or of an s&box package:
`{ "Name": "Present", "Group": "Winter", "Model": "facepunch.present_box" }`. A server that gets a map made with them needs the same line.
The permission `mapmaker.use` lets someone build who is not an admin (`rl_perm grant builders mapmaker.use`).

| Command | Who | Does |
| --- | --- | --- |
| `/mapmaker` | admins, `mapmaker.use` | Build a map where they stand, or open a saved one |

A plugin of yours can use the maps:

```csharp
var names = CallPlugin( "MapMaker", "maps", "arena" );          // "arena", "ctf" or "race": the maps ready to play, one per line; null without MapMaker
var lines = CallPlugin( "MapMaker", "load", name, $"{room.Id}" );  // puts its objects in your room and tells its places; null: no such map
foreach ( var place in PluginMap.Read( lines ) )
	if ( place.Type == "spawn" && place.Team == "Red" ) _red.Add( new Vector3( place.X, place.Y, place.Z ) );
```

`PluginMap.Read` gives the `Type` (`spawn`, `flag`, `goal`, `checkpoint`, `edge`), `Team` (`Red`, `Blue` or empty), `X`, `Y`, `Z`, `Yaw` and `Size` (radius in meters) of each place, the
checkpoints in their order. `CallPlugin( "MapMaker", "places", name )` tells them without a room. When a map is saved or deleted, Arena, CaptureTheFlag and
Race get the call `mapschanged`.

Kits, ReservedSlots and Home each give their permission to the `vip` group the first time they run; after that the
server owner decides (`rl_perm revoke vip home.use` sticks).

## 3. Test on your own computer

You do not need a dedicated server to try a plugin, or to write one:

1. Put the plugin in the s&box install's `data/redfive/rustlegacy/plugins/` folder.
2. Start Rust Legacy, pick **host game** in the main menu, turn the plugin on in the **Plugins** tab of the game settings and start. Your lobby runs the plugin; its messages and errors are in the s&box console.
3. Edit and save the file while you play: it restarts within 2 seconds.

To test a dedicated server before opening it to players, start `sbox-server` on your own computer as in the hosting
guide and join it with `connect <id>` (the id comes from `status` in the server console).

## 4. Write a plugin

A plugin is one file, `<Name>.cs`, that declares `public class <Name> : RustPlugin`. The class name must match the file
name. It overrides the hooks it needs and calls the helpers of `RustPlugin`.

```csharp
using RustLegacy;

public class Welcome : RustPlugin
{
	public override void OnLoaded()
	{
		AddCommand( "online", cmd => Reply( cmd.Player, $"{Players.Count()} players online" ), "How many players are online" );
	}

	public override void OnPlayerConnected( RustPlayer player )
	{
		Broadcast( $"{player.DisplayName} washed up on the beach." );
	}
}
```

Give it a `Description`, one sentence: players read it in the **plugins** panel of their pause menu (Escape), next to a
badge telling a plugin of rustlegacy.io/plugins from one made for your server. Plain text, 200 characters at most.
Without one, a plugin of the site keeps the site's line and yours shows only its name.

```csharp
	public override string Description => "Says how many players are online. /online";
```

### Hooks

They run on the server. Override only the ones you need. A hook that returns `bool?` answers "may this happen?":
`false` refuses, `true` allows, `null` lets the game's rules decide. For those, the first plugin (in file name order)
that returns something other than `null` decides.

#### Plugin and players

| Hook | When |
| --- | --- |
| `void OnLoaded()` | The plugin starts (server start, or a plugin file changed) |
| `void OnUnloaded()` | The plugin stops. Its commands and timers are removed for you |
| `string CanConnect( PluginConnection c )` | Someone asks to join, before they appear: return a text to refuse them with it (reserved slots, whitelist, bad names), `null` to let them in. `c.SteamId`, `c.Name`, `c.IsAdmin` |
| `void OnPlayerConnected( RustPlayer player )` | A player appears on the server; their own screen is still loading |
| `void OnPlayerReady( RustPlayer player )` | 🆕 Their loading screen just went and they see the world: the place for a welcome window or a notice, instead of a wait of a few seconds in `OnPlayerConnected`. Once per visit; `OnLoaded` sees to the players already there when the plugins restart |
| `void OnPlayerDisconnected( RustPlayer player )` | A player leaves, before their sleeper and inventory are saved. `player.Teleport( position )` here chooses where their sleeper lies (a plain `WorldPosition` does nothing: their machine is gone) |
| `string OnPlayerChat( RustPlayer player, string message )` | A player writes in the public chat (not commands or whispers). `null`: the line goes out as it is; `""`: it is blocked; another text goes out instead. Each plugin gets the text the previous one returned |
| `string OnWakeUpMessage( RustPlayer player, long secondsAway, string message )` | A player comes back to their sleeping body and is about to read "You've woken up from 5 minutes of unconsciousness.". `null`: it shows; `""`: nothing does; another text shows instead |
| `string CanRunCommand( RustPlayer player, string command, string[] args )` | A player runs a plugin's command, typed or from a button, a menu or a key. Return a text to refuse it with that reason (no `/home` during a raid), `null` to let it run. `command` is in lower case, without the `/` |
| `void OnMenuDrop( RustPlayer player, string card, string from, string to )` | A player dragged a card to another box in a window of your plugin: the `Id` of the card, of the box it left and of the one it goes to. See **Boxes and cards** |
| `string OnPluginCall( string method, string[] args )` | Another plugin asks yours something, see **Plugins that work together** |

#### Combat, death and respawn

| Hook | When |
| --- | --- |
| `bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )` | A player is about to take damage. `false`: no damage. `true`: damage even with `rl_pvp 0`. `info.Attacker` is the GameObject that hit (null for the environment), `info.Amount`, `info.Weapon`, `info.Bone` |
| `void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )` | A player died. Their inventory is still full. `info` says who killed them, with what and where (`info.Position`) |
| `bool? CanDropDeathBag( RustPlayer player )` | `false`: no bag on death, the inventory is lost |
| `Vector3? OnPlayerRespawn( RustPlayer player )` | A player respawns. Return a position to replace the sleeping bag or the beach |
| `void OnPlayerRespawned( RustPlayer player )` | A player respawned, with the starting Rock, Bandage and Torch |
| `void OnZoneEnter( RustPlayer player, PluginZone zone )`, `void OnZoneExit( RustPlayer player, PluginZone zone )` | A living player entered or left a zone of your plugin, on foot, in a vehicle or teleported; a death in the zone is an exit. Not called when they disconnect. See **Zones** |

#### Building, doors and placed objects

| Hook | When |
| --- | --- |
| `bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )` | A player is about to place an object or a building piece, before it leaves their inventory. `item.DisplayTitle` is its name (a custom item's too). `false`: refused (tell them why with `Reply`) |
| `void OnBuilt( RustPlayer player, GameObject placed )` | A player placed an object or a piece. `PlacedItem( placed )` tells what it is, `OwnerOf( placed )` whose |
| `bool? CanDamageBuilding( GameObject target, RustLegacy.DamageInfo info )` | A building piece or a placed object is about to take damage (bullets, melee, explosives). `false`: no damage |
| `void OnBuildingDestroyed( GameObject target, RustPlayer attacker, RustLegacy.DamageInfo info )` | A building piece or a placed object is about to fall to damage. It is still whole: `PlacedItem( target )`, `OwnerOf( target )` and its position answer. `attacker` is null when it was not a player. Not called for what falls with it, for decay, nor for `Demolish` |
| `bool? CanUseDoor( RustPlayer player, GameObject door )` | A player opens or closes a placed door. `true`: they may, even locked (clan or friends' doors); `false`: they may not; `null`: owner, code and lock decide |
| `void OnDoorUsed( RustPlayer player, GameObject door, bool open )` | A player just opened (`open`) or closed a placed door |
| `void OnAttack( RustPlayer player, ItemDefinition item )` | A shot left (bullet, arrow) or a swing was made, hit or not, before its damage. Called for every bullet: keep it short |
| `void OnDeployableUse( RustPlayer player, GameObject deployable )` | A player picked the action of a custom placed object (`UseLabel`, see **Custom items**) |
| `void OnBotUse( RustPlayer player, HostileBot bot )` | A player picked the action of a human NPC (`UseLabel`, see **Human NPCs**) |
| `void OnPropUse( RustPlayer player, GameObject prop )` | A player picked the action of a prop of your plugin (`SetPropUse`, see **Props, signs and texts in the world**) |
| `void OnPropDamaged( GameObject prop, RustPlayer attacker, RustLegacy.DamageInfo info )` | A prop of your plugin with health (`SetPropHealth`) was hit. `PropHealth( prop )` is what is left; at 0 it goes away right after |
| `void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )` | A player clicked with what `StartPlacing` gave them (see **Let a player place something**): where the model stood on their screen. Nothing is placed by itself: call `SpawnProp`, or refuse |
| `void OnPlacingKey( RustPlayer player, string key )` | Another key while placing: `"remove"` (right click, at what they look at), `"undo"` or `"menu"` |

#### Gathering and crafting

| Hook | When |
| --- | --- |
| `int? OnGather( RustPlayer player, ItemDefinition item, int amount )` | A player gathers from ore, a wood pile, a tree or a carcass; `amount` is what fits in their inventory, and a full one does not call it. Return a number to replace `amount`, what the player gets (0: nothing); the ore, tree or carcass loses the same as without it. Each plugin gets the number the previous one returned |
| `bool? CanCraft( RustPlayer player, ItemDefinition item, int amount )` | A player starts a craft, before the resources are taken. `false`: refused |
| `void OnCrafted( RustPlayer player, ItemDefinition item, int count )` | A craft just ended and its items were given, an instant one too. `count` is how many it made in all (5 crafts of 4 arrows: 20). Once per order of the queue; a cancelled craft calls nothing |

#### Items

| Hook | When |
| --- | --- |
| `void OnItemAdded( RustPlayer player, ItemDefinition item, int amount )` | Items entered a player's inventory: picked up, taken from a box or a body, crafted, given, or the respawn kit. Not gathering (`OnGather`), not a move within the inventory, not the inventory found again when connecting |
| `void OnItemStored( RustPlayer player, ItemContainer container, ItemDefinition item, int amount )` | A player just put items in a placed container: box, stash, furnace, campfire... Once per item, after the whole move (**Store all** too). Not a bag, a vehicle's trunk nor a box of `OpenBox` |
| `void OnContainerChanged( ItemContainer container )` | The contents of a placed container changed, whoever did it: a player, the fire burning in it, an AI survivor or a plugin. Once per container and frame, not when the world loads. Read it with `container.Get( slot )` and `container.Slots.Count`; `PlacedItem( container.GameObject )` is what it is, `OwnerOf( container.GameObject )` who placed it. What plugins change from inside this hook does not call it again, so no loop; a change made later (`After`) does |
| `bool? CanUseItem( RustPlayer player, ItemDefinition item )` | A player is about to eat, heal (themself or the player in front), study a blueprint or draw blood. `false`: nothing happens and nothing is used up |
| `bool? CanResearch( RustPlayer player, ItemDefinition item )` | A player studies an item with a research kit, at a workbench, and would learn its recipe. `false`: they do not, and the kit is not used |
| `void OnItemUsed( RustPlayer player, ItemDefinition item )` | After its effect: where a custom item gets an effect of its own. `IsItem( item, "id" )` tells which |
| `bool? CanHoldItem( RustPlayer player, ItemDefinition item )` | A player takes an item in hand. `false`: it is put away at once, and the server refuses its shots and blows (no weapons in a town, a bow-only event) |
| `void OnBoxChanged( RustPlayer player, string id, List<WorldSave.SlotData> contents )` | The contents of a box opened with `OpenBox` changed: save them here |

#### World

| Hook | When |
| --- | --- |
| `bool? CanSpawnAnimal( string kind, string species, Vector3 position )` | A zombie, mutant or animal is about to appear. `kind`: `zombie`, `mutant` or `animal`; `species`: "Wolf", "Fast Zombie"... `false`: it does not appear, its spawn point tries again later |
| `void OnAirdrop( SupplyCrate crate )` | A plane dropped a crate (it is still falling). `crate.WorldPosition` follows it; `crate.IsValid` turns false when it is gone. `crate.FallScale = 5f` makes it fall 5 times faster (10 at most), `crate.Gentle = true` makes it push aside whoever stands under it instead of killing them |
| `void OnLootSpawned( string table, Vector3 position, List<LootDrop> drops )` | A loot table was rolled, before its box is filled: world crates, airdrops, animals' and mobs' bags, bots' stashes. Change `drops` (each a `LootDrop` with `Item` and `Amount`): remove, add, change. See **Recipes, loot and weather** |
| `void OnAnimalDamaged( Animal animal, RustPlayer attacker, RustLegacy.DamageInfo info )` | An animal, mutant or zombie was hit, before it loses the health: every bullet, pellet and blow, the deadly one too. `animal.SpeciesName` is its name, `attacker` is null when it was not a player |
| `void OnAnimalKilled( string kind, string species, Vector3 position, RustPlayer killer, DamageInfo info )` | An animal, mutant or zombie was killed (stats, bounties). `kind` and `species` as in `CanSpawnAnimal`; a mob of `DefineMob` gives its own name. `killer` is null when it was not a player. In a script, write `RustLegacy.DamageInfo` |
| `void OnBotKilled( HostileBot bot, RustPlayer killer, DamageInfo info )` | An AI survivor or an NPC was killed. `killer` is null when it was not a player |
| `void OnLootBagSpawned( LootSack bag )` | A loot bag fell, already filled: a dead player's, a sleeper's, a mob's, a dropped item's pouch, yours. See **Loot bags** |
| `bool? CanLoot( RustPlayer player, GameObject container )` | A player is about to open a container (box, crate, furnace, bag, trunk, sleeper) or pick up a dropped item, or a placed object (Pick Up of a box, furnace, bench...). `false`: they cannot |
| `bool? CanDropItem( RustPlayer player, ItemDefinition item )` | A player is about to throw an item on the ground. `false`: they keep it |
| `bool? CanBotTarget( HostileBot bot, RustPlayer player )` | A bot (the game's or a plugin's) is about to go after this player: seen, heard, or who hit it. `false`: it ignores them |
| `bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )` | A bot is about to lose health. `false`: no damage, and it does not turn round |
| `bool? CanChangeWeather( string next )` | The weather is about to change to `"clear"`, `"rain"` or `"storm"`: a shower drawn by the game, the admin menu, `rl_rain`. `false`: it does not. A plugin's `SetWeather` always goes through |

#### Vehicles

See **Vehicles** below.

| Hook | When |
| --- | --- |
| `bool? CanEnterVehicle( RustPlayer player, Vehicle vehicle )` | A player is about to take a seat: the first free place of the car ("Enter": the wheel first, then the passenger places in order), or another place of the car they sit in (Ctrl and a number key). `player.Seat` already holds the place they take (0: the wheel), so a plugin can let people ride and keep the wheel. `false`: refused, they keep their place and get "You cannot drive this" (the wheel) or "You cannot sit here" |
| `void OnVehicleEnter( RustPlayer player, Vehicle vehicle )` | A player sat down, or moved to another place of the car: `player.Seat` is 0 at the wheel, 1 and up in a passenger place (`player.IsDriving` at the wheel) |
| `bool? CanExitVehicle( RustPlayer player, Vehicle vehicle )` | A seated player pressed the use key to get out. `false`: they stay, with "You cannot get out here" (a helicopter in the air). Death, a teleport, a disconnect, the vehicle removed or blown up always let them out |
| `void OnVehicleExit( RustPlayer player, Vehicle vehicle )` | A player left their seat, driver or passenger: the use key, death, a teleport, the vehicle removed or blown up |
| `bool? CanDamageVehicle( Vehicle vehicle, RustLegacy.DamageInfo info )` | A car is about to lose health: bullets, blows, explosions, and crashes (`info.Type` Generic, `info.Attacker` the driver who rammed). `false`: no damage. It comes before the server's PvP rule: shots at a driver hit the car (unless they come through a broken window: each of the Catamount's four windows has 60 health of its own, a hit on a window takes half from the car, and once a window is broken its riders take the shots that come through it; each of its four lamps breaks on one hit, which the car takes in full, and a broken headlamp no longer lights; an explosion breaks every window and lamp; a repair mends the windows and the lamps), even with `rl_pvp 0`, so on a PvP-off server this is where a plugin protects other people's cars |
| `void OnVehicleSpawned( Vehicle vehicle )` | A new car is in the world (road, admin, plugin), its tank filled. Not for the ones read back from the save: they keep their settings |
| `void OnVehicleDestroyed( Vehicle vehicle, RustLegacy.DamageInfo info )` | A car blew up: its driver is already out, the wreck takes its place. `info.Attacker` destroyed it |

A few of them at work:

```csharp
// VIPs gather twice as much
public override int? OnGather( RustPlayer player, ItemDefinition item, int amount ) =>
	HasPermission( player.SteamId, "gather.double" ) ? amount * 2 : null;

// a word filter
public override string OnPlayerChat( RustPlayer player, string message ) => message.Replace( "noob", "n***" );

// clan members open each other's doors (SameClan: your own method, over your plugin's data)
public override bool? CanUseDoor( RustPlayer player, GameObject door ) =>
	SameClan( player.SteamId, OwnerOf( door ) ) ? true : null;

// no building within 100 m of the map's centre
public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
{
	if ( Meters( position, Vector3.Zero ) > 100 ) return null;
	Reply( player, "No building here." );
	return false;
}
```

### Helpers

| Helper | Does |
| --- | --- |
| `AddCommand( "name", cmd => ..., "help", adminOnly, "args" )` | Chat command `/name`. `cmd.Player` typed it, `cmd.Args` holds the words after it, `cmd.Arg( 0 )` the first one in lower case ("" if missing). It shows in `/help` and in the chat's suggestions while typing, with `args` (for example `"join \| leave"`). A name of the game's own (`help`, `w`, `r`, `discord`) replaces that command and its other spellings (`/?`, `/commands`); `/report` always stays the game's |
| `After( seconds, () => ... )`, `Every( seconds, () => ... )` | Run code later, once or repeatedly |
| `Reply( player, text )`, `Broadcast( text )` | Chat line for one player, or everyone, starting with `[Name]`. Rich text: see below |
| `Reply( player, line )`, `Broadcast( line )` | The same with a `PluginChat`: links, buttons and icons, see **Chat lines to click** |
| `AddEmoji( "pepe", image )`, `AddEmojis( "emojis" )` | 🆕 Emojis of your own for the chat, `:pepe:`: one picture, or every picture of a folder. See **Emojis** |
| `T( player, "text", values )` | The text in the language this player reads, with `{0}`, `{1}`... replaced by the values. See **Translate your plugin** |
| `AddTranslations( "fr", texts )` | Your plugin's texts in another language: the English text, then its translation. In `OnLoaded` |
| `LanguageOf( player )` | `"en"`, `"fr"`, `"de"`, `"es"`, `"it"`, `"pt"` or `"ru"` |
| `Puts( text )` | Line in the server console |
| `Players`, `FindPlayer( nameOrSteamId )` | Connected players |
| `Give( player, "M4", 1 )`, `GiveKit( player, "kevlar" )` | Items by their name in the admin menu; kits of the admin menu (`starter`, `kevlar`, `builder`, `raider`, `mining`, `research`, `medical`, `resources`). `Give` returns how many did not fit in the inventory (0: all given), so a shop can pay the rest back |
| `MoveItem( from, slot, to, toSlot, amount )` | Moves items from a slot of a container to another container, or to another slot of the same one, and returns how many moved. Nothing is ever copied nor lost: what does not fit stays where it was. Without `toSlot` (-1): on the same items first, then the free slots. A chosen slot must be free or hold the same item. Without `amount` (0): the whole stack. `0` is returned when the target is full, refuses the item (an armor slot, a campfire slot) or is a crate of the world, which players only take from. `player.Inventory` is a container too |
| `SetPlaying( player, true )`, `Playing( player )` | A mini-game that puts inventories aside calls it when a player comes in, before `SaveInventory`, and with `false` when they leave. Until then `Give`, `CountItem`, `TakeItem` and `OpenBox` of the other plugins leave them alone (nothing fits, they carry nothing), so no prize is lost and no kit is sold. `Playing` is the name of that plugin, `""` for nobody's: do not count those kills |
| `CountItem( player, "Wood" )`, `TakeItem( player, "Wood", 500 )` | How many of an item a player carries; take some away (`false`, and nothing taken, if they have fewer) |
| `Notify( player, text, icon, seconds )` | A notice in the middle of the screen, like the game's own ("Door is now locked"). `icon`: a character or a [FontAwesome 4](https://fontawesome.com/v4/cheatsheet/) glyph (`"\uf155"` the dollar); `""` picks one from the text. Cards, banners, large texts, colours and sounds: see **Notices, HUD and minimap** |
| `SaveInventory( player )`, `RestoreInventory( player, saved )` | Copy an inventory and put it back. The copy can go in your data file |
| `ClearInventory( steamId )`, `ResetBlueprints( steamId )` | Empty a player's inventory (crafts under way are lost), or take them back to the blueprints everyone knows. Online or offline: when they are away, their save and their sleeper are changed. `false` if that SteamID never played on this world. With `PlacedBy` and `Demolish`, a fresh start for one player (see below) |
| `Respawn( player )` | Respawn a dead player now, without a sleeping bag. Called in `OnPlayerDeath`, they respawn as soon as their bag has dropped: no death screen, no corpse |
| `LookAt( player, target )`, `LookAt( player, point )` | Turn a player's view to a `GameObject` (the head of a player or an NPC, the middle of anything else) or a point of the world. After a `Teleport`, it counts from where they arrive |
| `SetLook( player, yaw, pitch )` | Turn a player's view to an angle in degrees; `pitch` is positive downwards, 0 by default |
| `IsAdmin( player )` | The host of a lobby, or an admin of the dedicated server (`admin` claim in `users.json`, or made admin from Admin > Players). Commands with `adminOnly` use it. The server owner can also reserve a whole plugin for admins (`rl_plugins_admin_only`, section 1) |
| `SetButton( player, "id", "label", "/command", key )`, `RemoveButton( player, "id" )` | A button in the player's inventory screen that runs a chat command. `key` 1 to 4 also binds it to **Server plugin key N** (0: no key; a key another plugin already took stays theirs). Same `id` again: the button is updated (its label can show a state, "Fly: ON") |
| `SetPauseButton( player, "id", "label", "/command" )`, `RemovePauseButton( player, "id" )` | A button at the top of the player's pause menu (Esc), over **resume**: a click closes the menu and runs the command. Three at most are shown. `SetPauseButton( player, "lobby", "Back to lobby", "/games leave" )` |
| `ShowMenu( player, menu )`, `CloseMenu( player )` | A window with buttons, see below |
| `Theme = "legacy"`, `AddTheme( theme )` | The look of all your plugin shows, and a look of your own: see **Themes** |
| `AddTile( tile )` | A tile in everyone's plugin menu (P), see **The plugin menu, the map and the players** |
| `SetTilePlace( position )` | Where your plugin happens: its tile's icon on everyone's map, a click runs its command. `null` removes it |
| `AddPlayerAction( "Duel", "/duel {id}", "sports_kabaddi", adminOnly )` | An entry in the menu of **E** held on a player; `{id}` becomes their SteamID |
| `RunCommand( player, "/shop" )` | Run a plugin's command as this player, with their rights. `false` when no running plugin has it |
| `Tiles( player )` | The tiles this player sees, from every plugin (Stations lists them) |
| `SetFly( player, on )` | Fly like an admin (it stops at death). `player.IsFlying` tells the state |
| `SetPractice( player, on )` | A shooting range: the player's bullets go through people, bots and animals without touching them and only hit things (`SetPropHealth`, `OnPropDamaged`), with a hit marker. Their guns never empty and show ∞, whoever stands between them and the targets is not drawn on their screen, and no prop offers them its E action. Two players at practice neither see nor hear each other: with `SetPropFor`, each has their own targets. Over when the plugins restart |
| `SetSanta( player, on )` | Father Christmas's suit over what the player wears, seen by everyone. `Holidays` tells whether it is the season on this server (`rl_snow` 2 from 15 December to 6 January, or 1). Over when the plugins restart |
| `SetOutfit( player, new List<string> { "Kevlar Vest", "my_blue_boots" } )` | Clothes to look at, over what the player really wears: armor pieces by name, your custom ones with their `Dye`, `Tint` or `Material`, seen by everyone. Protection and inventory do not change. An empty list: bare; `null`: their own again. Over when the plugins restart |
| `SetFrozen( player, on, look )` | Freeze a player: they cannot walk or jump, they can still look, shoot and talk (jail, AFK check, an admin's freeze). `look: true`: they cannot turn their head either, for a countdown face to face (`LookAt` still turns them, their menus still open). `player.IsFrozen` tells the state. Released when the plugins restart |
| `SetGhost( player, on )` | A pale, see-through body that nothing hurts and bots ignore: the wait before a fight. What they hold is up to you. Over when they change room and when the plugins restart |
| `SetItemCooldown( player, "M4", 8f )` | This item stays in their belt for 8 seconds (600 at most): put away if it is in hand, it cannot be taken out, and its icon shows the wait. 0: ready at once |
| `HoldSlot( player, 1 )` | They take slot 1 to 6 of their belt in hand: a kit given with the gun already out. 0: hands empty |
| `ChangeHeld( player, "legendary_golden_m4" )` | What they hold becomes this custom item, or plain again with its base's name (`"M4"`): its wear, rounds, uses and accessories stay. `false` if it is not made from what they hold: a skin, an upgrade |
| `SetSkins( player, new List<string> { "legendary_golden_m4" } )` | Only the look: every M4 they hold is drawn as this custom item, for them and for everyone, even in another plugin's mini-game. The item stays a plain M4 (name, numbers, `CountItem`, belt icon), and a custom item keeps its own look. One look per game item; the list replaces the last one, `null` takes them all off. Forgotten when they leave or the plugins restart: give it again in `OnLoaded` and `OnPlayerConnected` |
| `FitMod( player, "Holo sight" )` | Put an attachment (`Holo sight`, `Laser Sight`, `Silencer`, `Flashlight Mod`; `4x Scope` on a Bolt Action Rifle, M4 or MP5A4, `8x Scope` on a Bolt Action Rifle or M4) on every gun a player carries that takes it (one sight or scope per gun): a kill streak |
| `ClearArrows( player )` | Take out the arrows stuck in a player, lost: the end of a round. Going in and out of a game that puts their things aside already does it |
| `SetMovement( player, speed, jump, gravity )` | Multiply a player's speed, jump height and gravity (each 1 by default, 0.1 to 5): a low-gravity arena, a runner class. The server's movement check follows. Back to 1 when the plugins restart |
| `SetFreeJumps( player, on )` | They jump again as soon as they land and keep their speed, for a climb or a parkour: the game makes everybody wait 1 second between two jumps. Back to normal with `false` or when the plugins restart |
| `SetStatus( player, "id", "RAID BLOCK", "#ff5a4d", "gavel" )`, `RemoveStatus( player, "id" )` | A plaque above HEALTH and FOOD, with the game's own BLEEDING and COLD: text, color and icon. Same `id` again: replaced |
| `Kick( player, reason )` | Kick a player with that reason. `false` for the host and the admins, who stay |
| `OpenBox( player, "id", "Backpack", slots, contents )`, `CloseBox( player )` | Open a box of their own to a player, wherever they are, beside their inventory: 1 to 40 slots. See **Backpacks and plugin boxes** |
| `CallAirdrop( position )` | Send the airdrop plane, its crates falling near that point (20 m); without a position, somewhere at random like the game's own |
| `SetChatTag( player, "[VIP]", "#ffcc00", "star", "Supporter" )` | A tag before the player's name in the public chat, for everyone (a group, a clan), with an optional icon before it: the name of a [Material icon](https://fonts.google.com/icons) (`"star"`, `"verified"`, `"gavel"`), in the tag's color, or an image address (see **Images**). Admins already have a shield; an icon replaces it. The last value is the icon's tooltip, the tag by default; give one to a tag that is just an icon: `SetChatTag( player, "", "#ffcc00", "star", "VIP" )`. `""` for both removes it. Each plugin has its own tag; the first three show. Removed when the plugins restart: set it again in `OnLoaded` and `OnPlayerConnected` |
| `SetHudText( player, "id", text, corner, image )`, `RemoveHudText( player, "id" )` | Rich text on the player's HUD, in a corner: `topleft`, `top`, `topright` (default) or `right`, with an optional image above it (see **Images**). Same `id` again: replaced. Update it from a timer (`Every`) to show a score or a distance |
| `SetHudBar( player, "id", text, fraction, "#ccff00", corner )` | Like `SetHudText`, with a progress bar under the text: `fraction` from 0 to 1 (a capture, a countdown, a gauge). `RemoveHudText` removes it |
| `SetMarker( player, "id", position, label, icon, color, inSight )`, `RemoveMarker( player, "id" )` | A marker on a point of the world: its label and ground distance float over the point (at the screen's edge when it is out of view), with a flag on the map (G) and on the compass. The label shrinks with the distance, to 65 % at 200 m. `icon` and `color` (optional) replace the flag and its colour. `inSight` (optional, `false`): with `true`, the label only shows on screen while the player really sees the point, in their view with nothing in front of it; the map and the compass still show it. Same `id` again: moved |
| `CreateTeam( players )` | Put these players in a new team of the game, led by the first; each leaves their old team. `false`, and nothing changes: teams are off (`rl_team_size`) or there are more players than its limit |
| `AddToTeam( player, mate )` | Put a player in the team of `mate` without an invitation. `false`: teams are off or that team is full |
| `TeamOf( steamId )`, `LeaveTeam( steamId )`, `DisbandTeam( steamId )` | SteamIDs of a player's team, the leader first (empty: no team); take a player out; end their whole team. They also work for offline players |
| `SetGlow( player, "id", target, glow )`, `RemoveGlow( player, "id" )` | A glowing outline round a `GameObject` (a player, a bot, an animal, a car, a bag) that only `player` sees: `new PluginGlow { Color = "#ff3030", ThroughWalls = true }`. On someone disguised (`SetDisguise`), round their model. `Opacity` (1), `Fill` (color over the body, 0), `Width` (0.25, up to 2), `ThroughWalls` (off), `Meters` (from how far it shows, 0: any distance). It shows only where the target is loaded for that player |
| `Meters( a, b )`, `Compass( from, to )`, `MapCell( position )` | Ground distance in meters; direction on the game's map ("north-east"); map square ("F7") |
| `ItemImage( "M4", white )` | The picture of a weapon or tool seen from the side, its whole length, muzzle to the right, for the `Icon` of a notice, a HUD block or a map icon; `white` (optional, `false`): with `true`, a white shape. Another item: its inventory icon. `""` when there is no such item. An icon is square: widen it with `IconCss = "width: 120px"` |
| `FindPlace( "factory" )` | A place of the map by the start of its name (Big Rad Town, Factory Radtown, Small Rad Town, Tanks, Hangar), in the middle of its buildings, on the ground; `null` when there is none |
| `PlaceNames` | The names of those places |
| `FreeSpot( center, meters )` | A random point around `center` where a player can stand: the island's ground under the open sky, nearly flat, out of the water, nothing in the way. `null` when none was found |
| `RegisterPermission( "kits.vip" )` | Declare a permission of your plugin (listed by `rl_perm list`) |
| `HasPermission( steamId, "kits.vip" )` | May this player use it? Admins may use everything |
| `InGroup( steamId, "vip" )`, `GroupsOf( steamId )`, `AllGroups` | Groups of a player, all groups |
| `CreateGroup( "vip", parent )`, `AddToGroup( steamId, "vip" )`, `RemoveFromGroup( ... )` | Manage groups (saved at once) |
| `GrantPermission( groupOrSteamId, perm )`, `RevokePermission( ... )` | Manage permissions |
| `PlayerCount`, `MaxPlayers` | Players connected and slots of the server |
| `LoadConfig<T>()` | Settings from `plugins/config/<Name>.json`, written with `T`'s defaults the first time; a file that does not read (a typo) is left as it is and the defaults are used until it is fixed |
| `SaveConfig( config )` | Write the settings back (an admin changed them in game) |
| `LoadData<T>()`, `SaveData( data )` | Your data in `plugins/data/<Name>.json`, kept across restarts: scores, positions, each player's settings (Airdrop keeps what every player chose to see). `T` is a class of your file with properties `{ get; set; }`; lists and dictionaries work |
| `DataFiles()`, `LoadDataFile<T>( name )`, `SaveDataFile( name, data )`, `DeleteDataFile( name )` | Several files, one per thing, in `plugins/data/<Name>/`: a server owner can copy one or drop one in (the maps of [MapMaker](#mapmaker)). `DataFiles()` lists their names. `LoadDataFile` gives `null` for a missing or broken file: check what another server may have written before you use it. `SaveDataFile` answers `false` for a name that is not one (letters, digits, spaces and `. , ' _ -` only, 64 at most) |
| `SaveWorldSoon()` | Write the world save in 2 s instead of at the next autosave (up to 60 s; at most one such save every 10 s): call it after moving items between a player's inventory and your data file (a deposit, a backpack), or a crash in between would copy or lose them |
| `Scene`, `Name` | The server's scene, and the plugin's name |

Building pieces and placed objects (boxes, doors, fires, beds, custom objects) are `GameObject`s; these helpers read and
change them without knowing the game's classes:

| Helper | Does |
| --- | --- |
| `Aimed( player, meters )` | What the player looks at, within `meters` (4 by default): a placed object, a building piece, a player or an animal; null if nothing |
| `Aim( player, meters )` | The same within 100 m by default, with where: `aim.Target`, `aim.Kind` (`"player"`, `"bot"`, `"animal"`, `"vehicle"`, `"object"`, `"building"` or `"world"`: ground, rock, tree, prop), `aim.Point` (the point hit), `aim.Normal` (the way its surface faces), `aim.Meters`; null if nothing |
| `OwnerOf( placed )` | SteamID of who placed an object, or of who started a building for one of its pieces; `""` otherwise |
| `PlacedItem( placed )` | The item a placed object or piece is made of (`.DisplayTitle`, `.Title`), a custom item's too; null otherwise |
| `IsItem( placed, "id" )` | Is this placed object or piece your custom item `id`? |
| `PlacedBy( steamId )` | Every object a player placed and every piece of their buildings |
| `Demolish( placed )` | Destroy an object (its contents fall in a bag) or a piece (and what rested on it). Nothing is given back: `Give( player, PlacedItem( placed ).DisplayTitle )` first to refund it |
| `SetDoor( door, open )` | Open or close a placed door, whatever its lock. `false` if it is not a door |

```csharp
// /owner: an admin looks at a wall and learns whose it is
void OnOwner( ChatCommand cmd )
{
	var target = Aimed( cmd.Player, 10f );
	var owner = target != null ? OwnerOf( target ) : "";
	Reply( cmd.Player, owner == "" ? "Nobody's." : $"{PlacedItem( target )?.DisplayTitle} of {owner}" );
}
```

```csharp
// a fresh start for one player, online or offline: after so many hours played, or a whole clan at once
void WipePlayer( string steamId )
{
	foreach ( var placed in PlacedBy( steamId ).ToList() ) Demolish( placed );   // box contents fall in bags
	ClearInventory( steamId );
	ResetBlueprints( steamId );
}
```

### Zones

A zone is a part of the island your plugin watches: an arena, a hill, a safe zone, a checkpoint. Sizes are in meters.

```csharp
var arena = AddZone( "arena", center, 40f );   // round, 40 m around the centre
arena.Wall = "#ff2020";                        // a red wall, seen up close
arena.Solid = "both";                          // nobody walks in or out

public override void OnZoneEnter( RustPlayer player, PluginZone zone )
{
	if ( zone.ZoneId == "arena" ) Reply( player, "Fight!" );
}
```

| Helper | Does |
| --- | --- |
| `AddZone( "id", center, radius, height )` | A round zone. `height` counts above and below the centre, 50 by default. Same `id` again: moved |
| `AddBoxZone( "id", center, length, width, height, yaw )` | A box, `length` along its `yaw` |
| `FindZone( "id" )`, `RemoveZone( "id" )` | Your zone (null if there is none); take it away |

| `PluginZone` | |
| --- | --- |
| `ZoneId` | The id you gave it, for the hooks |
| `Players`, `Contains( position )` | The living players inside now; is a point inside? |
| `Radius`, or `Length` and `Width`; `Height` | Change them at any time: a circle that closes in |
| `Wall` | The color of its wall, `"#ff2020"`, or `"#ff202040"` for a fainter one (the last two digits: how much of it shows); empty (the default): no wall. Its stripes scroll and fade a few metres above the eyes, a clear line marks the ground, and it shows more as you walk up to it |
| `WallStyle` | `"stripes"` (default), or `"grid"`: thin glowing threads with dots where they cross, see-through. Only the part of the wall near the player shows |
| `WallDistance`, `WallSpeed` | Meters from which the wall starts to show (15), meters per second its stripes scroll, or how fast the threads of a grid sway (0.6) |
| `Gas` | The color of a toxic gas all around the zone, `"#7d9c32"`; empty (the default): none. The zone stays clear; in the gas you see about 4 meters. From the zone or from above, the island shows through it and a bright line of its color marks the edge on the ground. It rises `Height` meters above the centre. It only blinds: your plugin does the harm |
| `MapColor` | The color of its outline on the minimap and the G map, `"#rrggbb"`; empty: its wall's or its gas's, on the minimap only |
| `GasDepth` | Meters of gas past the edge; 0 (the default): the whole island. Give it a depth when other players live there; in a [room](#rooms) only its players see it |
| `Shrink( radius, seconds )` | A round zone closes to `radius` meters, evenly, in that time (or opens) |
| `Solid` | `"in"`: who is inside stays in. `"out"`: who is outside stays out. `"both"`. Empty (the default): everyone walks through. Only a `Teleport` or a respawn changes side. A driver who crosses is put back on foot. The wall has no top, and bullets go through it. Admins who fly cross it |
| `NoRadiation` | `true`: no radiation reaches the players inside (a fight in a rad town) |
| `NoCold` | `true`: nobody inside is cold, at night or in the snow |
| `NoDamage` | `true`: nobody in it is hurt by a player, a bot or an animal, nor hurts anybody, sleeping players included, and what is built or parked in it takes no damage. Falls, hunger and cold still hurt. A plugin's `CanTakeDamage` or `CanDamageBuilding` that answers goes first |
| `NoBuild`, `NoMobs` | `true`: only admins build in it; no animal, zombie or mutant appears in it |
| `Allow( player, true )` | Let one player walk through the solid wall, or not any more (`false`) |

A gas that closes in from 100 to 10 meters in 3 minutes, and hurts who stays in it:

```csharp
var safe = AddZone( "safe", center, 100f );
safe.Gas = "#7d9c32";
safe.Shrink( 10f, 180f );
Every( 1f, () =>
{
	foreach ( var p in Players )
		if ( !p.IsDead && !safe.Contains( p.WorldPosition ) )
			p.TakeDamage( new RustLegacy.DamageInfo( 5f, RustLegacy.DamageType.Generic ) );
} );
```

Zones go away when the plugins restart and are not saved: add them in `OnLoaded`. The hooks `OnZoneEnter` and `OnZoneExit`
only get your own zones. [KingOfTheHill.cs](https://rustlegacy.io/plugins/KingOfTheHill.cs) is an example.

### Rooms

A room is a part of the game that only its players see. A match in a room takes place on the real map, and survival goes on
in the same spot: neither side sees, hears, hits or bumps into the other. Open as many as you need (999 at most), even
all in the same place. A plugin without rooms changes nothing: everyone is on the island.

```csharp
// /fight: two players, one gun each, nothing lost
void Fight( RustPlayer a, RustPlayer b, Vector3 place )
{
	var room = CreateRoom( "Fight" );
	if ( room == null ) return;
	var wall = room.AddZone( "wall", place, 30f );
	wall.Wall = "#ff2020";
	wall.Solid = "in";
	foreach ( var p in new List<RustPlayer> { a, b } )
	{
		if ( !room.Add( p, aside: true ) ) continue;   // the game keeps what they had
		var spot = room.FreeSpot( place, 25f );
		p.Teleport( spot == null ? place : spot.Value );
		Give( p, "P250" );
		Give( p, "9mm Ammo", 40 );
	}
	After( 120f, () => room.Close() );   // both are back where they were, with their things
}
```

[Arena](#arena), [Duel](#duel), [CaptureTheFlag](#capturetheflag), [BattleRoyale](#battleroyale), [Horde](#horde),
[PropHunt](#prophunt), [Race](#race), [FloorIsLava](#floorislava), [Infection](#infection), [AnimalHunt](#animalhunt),
[RaidTraining](#raidtraining), [TTT](#ttt), [Murder](#murder) and [CatamountLeague](#catamountleague) all work this way: their code is the best example.

#### Open, enter, leave

| | |
| --- | --- |
| `CreateRoom( "Title" )` | A new room, closed when the plugins restart. `null` when 999 are open |
| `RoomOf( player )`, `RoomOf( thing )` | The room of a player or an object, another plugin's too; `null` on the island. |
| `FindRoom( id )` | The open room with this `Id`, another plugin's too, to work in the room a plugin gives you through `CallPlugin`; `null`: none. |
| `room.Add( player, aside: true )` | The player comes in, where they stand: `Teleport` them next. `false`, and nothing changes: dead, in a vehicle, in another plugin's room... |
| `room.Remove( player )` | Back on the island, where they were |
| `room.Close()` | Everyone goes back, and all that was born in the room is gone |
| `room.Players`, `room.Has( player )`, `room.IsOpen`, `room.Id`, `room.Title` | Who plays in it (the dead and the fallen too, not those who came to watch) |
| `room.Broadcast( text )`, `room.NotifyAll( notice )` | A chat line or a notice for everyone in it |

**`aside: true`** is for a game with its own gear. What the player carries, their health and their hunger are put aside, and they
come in with empty hands and full health. They get everything back however they leave: end of the game, death,
disconnection, plugin removed, server crash. Nothing they carried in the room comes out with them. No need for `SetPlaying`,
`SaveInventory` or `RestoreInventory`. Their maximum health and calories are Legacy's meanwhile (100 and 3000): what
`SetMaxHealth` gives them waits for the end. They research nothing and learn no blueprint there. Without `aside` they keep
their inventory on both sides.

#### What is in a room

The helpers that make things exist on the room too, with the same arguments: `SpawnProp`, `SpawnBall`, `SpawnText`, `SpawnSign`, `SpawnBoard`, `SpawnPoster`, `SpawnBot`, `SpawnMob`,
`SpawnVehicle`, `SpawnLootBag`, `AddZone`, `AddBoxZone`, `FindZone`, `RemoveZone`, `FreeSpot`, `PlaySound`, `PlayEffect`. What comes from someone or
something of a room stays in it: a bag, a corpse, an arrow, a grenade, a dropped item.

The terrain, the trees and the buildings of the map are there for everyone. The players' bases, their cars and the island's animals are not.

Your hooks about the world (damage, deaths, building, gathering, loot, vehicles) are called for the island and for your own rooms,
not for another plugin's. `public override bool HearsRooms => true;` hears them all (a log, an anticheat).

| | |
| --- | --- |
| `room.SetHour( 12f, true )`, `room.SetWeather( "storm" )`, `room.ResetSky()`, `room.Hour` | The room's own time and weather (`"clear"`, `"rain"`, `"storm"`); without them, the island's. `Hour`: what time it is there, 0 to 24 |
| `room.SetSky( options )`, `SkyFields()` | Let the creator pick: add `SkyFields()` to your game's `Fields` (time of day, frozen or not), then `SetSky` with the `options` you receive. `SetSky( null )`: the day, frozen |
| `PlaceField( places, value, vote )`, `PickPlace( options["place"], places )` | Let the creator pick the place: a field with `Random`, your `places` (a `List<string>`) and, if `vote`, `Vote`; `value`: the first choice. `PickPlace` gives the place picked, or one at random |
| `new PlaceVote( places )`, `ShowVote( player, vote, "/mygame vote" )` | 3 of the places to vote for while a match waits. A click runs `/mygame vote 2`: pass the number to `vote.Cast( player.SteamId, number )`. `vote.Winner( steamIds )`: the place with the most votes of those players, a random one if tied |
| `room.Dress( center, meters, scenes, props )` | Fills a place with small scenes of objects, their back to the walls, outdoors and in the buildings, up to that many objects (200). One scene: `"pallet 1.2 0; barrelred 0.8 0.4 30 0.19"`, for each object its model, meters from the wall, meters along it, degrees, and height on the one before it. Returns the props |
| `room.SetSea( 12f, 20f, lava: false )`, `room.ResetSea()`, `room.SeaLevel` | The room's own sea: it goes to 12 meters above the island's, evenly, in 20 seconds (0: at once) from where it is now, and its players see it move. Less than 0 dries the shore. Contact kills there too: players, animals and NPCs; cars stall, and nothing appears under it, `FreeSpot` included. `lava: true`: molten lava instead of water, that burns to death (death cause `Lava` instead of `Sea`). `SeaLevel`: its height now. The height of a place in meters: `position.z / 39.37f` |
| `room.SetGrass( false )` | No grass for anyone in the room, whatever their own options; `true`: everyone sees it; `null`: their option |
| `room.SetVoiceDistance( 20f )` | How far voices carry in the room, in meters (0 to 200), fading evenly; `0`: no voice chat there, `null`: the server's `rl_voice_distance`. For the whole server: `SetSetting( "rl_voice_distance", 20f )`. Watchers hear each other at any distance. Not saved: call it again after `OpenSavedRoom` |
| `room.NoWear = true` | Nothing its players carry wears out |
| `room.EndlessAmmo = true` | Reloading and shooting arrows take nothing from the inventory. A player still needs at least one round of the right kind |
| `room.Building = true` | Players build and place things in it, with the island's rules. Otherwise only explosives can be placed |
| `room.SpawnBase( "SOLO 2x1", position, yaw, metal, owner )` | A ready-made base of the admin menu (`SOLO 2x1`, `DUO 2x2`, `CLAN 3x3`) |

#### Watch a game

| | |
| --- | --- |
| `room.Watch( player )` | They watch: no body, no action. Click: next player, right click: through their eyes, wheel: distance. A fallen player does it 2 seconds after their death; someone from the island comes in to watch and leaves with **E** |
| `room.Unwatch( player )` | A fallen player plays again; someone from the island goes back |
| `room.Watchers` | Who watches |
| `room.WatchFly = zone` | They may also fly freely inside this zone |
| `room.Cameras.Add( new WatchCamera( position, pitch, yaw ) )` | Fixed views, after the players |
| `bool CanWatch( RustPlayer watcher, RustPlayer target )` | Hook. `false`: this watcher cannot look at this player (a fallen player who should only follow their own team) |

Watchers only talk to each other, by voice and in the chat.

#### Teams and chat tabs

```csharp
var red = room.AddTeam( "Red", "#e04a3f" );
red.Add( player );           // red name, teammates on the map, no friendly fire
red.Score++;                 // yours: the game does not touch it
red.Channel.Say( "Defend!" );
```

It replaces the player's own team while they are in the room. `red.Members`, `red.Has( player )`, `red.Remove( player )`, `room.TeamOf( player )`,
`room.Teams`; `AddTeam( name, color, true )` lets teammates hurt each other. `red.Add( bot )` takes an NPC of the room in too: its teammates
see it like a player of the team (`Members` only lists the players).

A room has its **Room** tab in the chat (`room.Channel`). `CreateChannel( "Staff", "#ffaa00" )` opens a tab of your own, outside rooms too, that only its
members read: `Add( player )`, `Remove( player )`, `Members`, `Say( text )`, `Close()`. Hook `string OnChannelChat( RustPlayer player, string channel, string message )`:
like `OnPlayerChat`, for a line of one of these tabs. Never copy it to the public chat.

A command that carries a player's words to others (`/c hello`) goes through `FilterChat( player, text )` first: `""` when they are muted (they are told) or a
plugin blocks the line, else the text to send.

#### Loot, airdrops, planes and parachutes

| | |
| --- | --- |
| `room.Populate( center, meters )` | The room lives like the island in this circle: the crates and barrels of its buildings, its animals, zombies, ores and wood piles appear and come back. Call it each time the room opens. Every animal costs the server: 350 m for a match, not the whole island |
| `room.CallAirdrop( near )` | A supply plane for this room, on the ground in about 2 minutes. A Supply Signal thrown in the room does the same |
| `SpawnPlane( over, meters, yaw, speed )` | A plane for passengers. It comes from 300 m away and crosses this circle 300 m up, at `speed` meters per second (40). `room.SpawnPlane` for a room |
| `Board( player, plane )` | The player flies in it. **Space** jumps once over the circle; at its end they jump by themselves |
| `Parachute( player )` | They fall from where they are: `Teleport` them up in the air first. Free fall, then **Space** opens the parachute, or it opens 90 m above the ground. They steer, can be shot, and land unhurt |
| `Parachute( bot, plane.Exit, landing )` | An NPC jumps from there and lands on that spot of the ground (150 m away at most, `room.FreeSpot`). It does nothing else until then (`bot.Parachuting`), but can be shot |
| `player.Parachuting`, `player.Aboard` | Still in the air; still in the plane |

#### Saved rooms, and a second island

`OpenSavedRoom( "name", "Title" )` opens a room that comes back as it was: bases, boxes and what is in them, cars, felled trees, time. Open it
in `OnLoaded`. Its bags, bots, props and `SetSea` are not saved. `room.Save()` saves now, otherwise it goes with the world save, and a wipe erases it.
`DeleteSavedRoom( "name" )` erases it yourself.

- **`keep: true`**: it stays after a wipe. Survival items left in its boxes stay too, so players can carry things over a
  wipe: keep it for rooms entered with `aside`.
- **`lives: true`**: a second island. Each player has another life there, with its own inventory, health, place and sleeping
  bags. `Add` takes them to it, `Remove` brings them back to the first one. Who disconnects there sleeps in both, and comes back
  there. Blueprints are shared, and so is what plugins keep per player (Economy's money): Home, Backpack, Recycler and Outpost
  refuse in a room, do the same with a command that gives or stores items. `Add` refuses to go straight between it and another room: `Remove` first.

[SecondIsland.cs](https://github.com/rustlegacyio/rustlegacy-plugins/blob/main/examples/SecondIsland.cs) is a complete example, reached by
parachute.

### The Games window

`/games` lists the mini-games of the server: play, join a match, watch one, create yours, public or on invitation. Yours takes four steps:

```csharp
public override void OnLoaded()
{
	AddCommand( "tag", cmd => ShowGames( cmd.Player ), "Tag" );
	ListGame( new PluginGameInfo { Title = "Tag", Command = "tag", Icon = "directions_run", Description = "Do not get caught." } );
}

public override List<PluginMatch> Matches( RustPlayer player )
{
	var list = new List<PluginMatch>();
	foreach ( var g in _games )   // your own list
		list.Add( new PluginMatch { Id = g.Id, State = "playing", Players = g.Room.Players.Count, MaxPlayers = 10, Inside = g.Room.Has( player ), Room = g.Room } );
	return list;
}

public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate ) { /* open a room, then bring them in */ }
public override void OnMatchJoin( RustPlayer player, PluginMatch match ) { /* bring them into match.Id */ }
public override void OnMatchLeave( RustPlayer player ) { /* take them out */ }
```

| | |
| --- | --- |
| `ListGame( game )` | Puts your game in the window. `Fields`: what the creator picks (like a menu's fields), received in `options`. `Pages`: more buttons (ranking, settings). `PlayersCreate = false`: only admins create. `MaxMatches`: 8. `QuickPlay = false`: no Play button |
| `ShowGames( player )` | Opens the window on your game |
| `PlayGame( player )` | Into the fullest public match, or a new one |
| `CannotPlay( player )` | Why they cannot come in now (dead, in a vehicle, in another game, in a fight less than 30 seconds ago, raid blocked), `""` when they can. Ask it before you bring someone in |
| `PluginMatch` | `Id` (one word, never used twice), `Mode`, `Place`, `State`, `Players`, `MaxPlayers`, `Closed`, `Private`, `Inside`, `Ask` (a question before joining: a stake), `Room` (for the Watch button), `MayStart` (this player opened this private match, which waits: a Start now button) |
| `StartCard( player, here, seconds )` | The card of who opened a private match that waits: how many are there, and **Y** starts it. Send it again when someone comes or goes; 0 here takes it away |
| `OnPluginCall( "start", [id] )` | Hook, in your game. Who may start (`MayStart`) pressed **Y** or the button: start this match |
| `void OnMatchWatch( RustPlayer player, PluginMatch match )` | Hook. Someone wants to watch; by default they do |
| `MatchOver( id, scores )` | To call as a match ends, its players still in it: SteamID → score, higher is better, the same for a whole team. A match that ends without a call has no winner: an admin stopped it, everyone left |
| `MinPlayers`, `MaxPlayers` of `ListGame` | What a private match needs and takes with the server's settings. With them and `MatchOver`, an evening of [Party](#party) can play your game; 0: it leaves it out |

A private match should give no prize and no ranking: friends could farm them.

In the games of this guide that gather players first, a private match does not start while friends are still coming: who opened it starts it with **Y** or
**Start now** in the window, and it starts by itself after 3 minutes, if there are enough players. Alone on the server, it takes 5 seconds; in a [Party](#party), 10.

**A team goes together.** When the leader of a game team creates a match or joins a public one from this window, by its command or by `PlayGame`, the game asks
each teammate who could come: **Y** takes them out of the match they are in, if any, and into the leader's. Nobody is moved without saying yes, and nobody is asked twice for the same
match. Your plugin has nothing to do, but to let `OnMatchLeave` take a player out at any moment.

**Play the games of others**, as [Party.cs](https://rustlegacy.io/plugins/Party.cs) does. `game` is the `Command` of a game: "arena".

| | |
| --- | --- |
| `OtherGames( player )` | The other mini-games this player may use, as their plugins gave them to `ListGame` |
| `OnPluginCall( "together", [id] )` | Hook, in the game. `PlayTogether` has brought everyone into this match: no need to wait for others in its lobby |
| `PlayTogether( game, players )` | Brings them together in a new private match with the server's settings, its `Id`; `""` when nobody could come in. The first creates it, the others join; each one the game refuses (dead, in a fight) is told why, and may join later while it is open |
| `MatchesOf( game, player )` | Every match of that game as this player would see it in the Games window, private ones too (`Private`): what a list of the matches under way shows |
| `MatchIn( game, player )` | The match they are in or wait for, `null`: none. Once it is over or they left it |
| `void OnMatchOver( string game, string id, Dictionary<string, int> scores )` | Hook. A match ended: what its plugin gave to `MatchOver`. Its players are still in it: note the scores, move nobody from here |

`RunCommand( player, "/games leave arena" )` takes someone out of a match, as the Leave button does; `"/games leave"` out of everything they play, wait for or watch. Players have `/cancel` for a game that has not started yet, unless a plugin has a command of that name.

### Translate your plugin

The game exists in English, German, Spanish, French, Italian, Portuguese (Brazil) and Russian, and each player reads it in their own. A
plugin can do the same: write its texts in English, and give the translations you have. A text without a translation is shown in English, so
you can start with one language, or a few sentences.

```csharp
public override void OnLoaded()
{
	AddTranslations( "fr", new Dictionary<string, string> {
		["{0} players online"] = "{0} joueurs en ligne",
		["How many players are online"] = "Combien de joueurs sont en ligne",
	} );
	AddTranslations( "de", new Dictionary<string, string> {
		["{0} players online"] = "{0} Spieler online",
		["How many players are online"] = "Wie viele Spieler online sind",
	} );
	AddCommand( "online", cmd => Reply( cmd.Player, T( cmd.Player, "{0} players online", Players.Count() ) ), "How many players are online" );
}
```

1. Put `T( player, "..." )` around every text a player reads: replies, notices, window titles, buttons, hints. The text inside stays in English
   and is the key: it must be the same, letter for letter, in the lists.
2. Values go in `{0}`, `{1}`..., not in a `$"..."` string: `T( p, "You need {0} more {1}", missing, "Wood" )`. The order of the words changes
   from one language to another. Round a number before (`left.ToString( "0.0" )`).
3. Labels and descriptions of your tiles, your plugin's `Description` and the help of your commands are written once for everyone: leave them in
   English in `AddTile` and `AddCommand`, and add them to the lists. The plugin menu (P) translates them for each player.
4. Commands stay the same in every language (`/online`).
5. A text sent to everyone is in one language. To translate it, send it player by player: `foreach ( var p in Players ) Reply( p, T( p, "..." ) );`
   instead of `Broadcast`.

[AutoDoors.cs](https://rustlegacy.io/plugins/AutoDoors.cs) is a complete example, in the seven languages: a chat line, a notice, a window with a
slider, a tile. To see your plugin in another language, pick a flag at the bottom of the Escape menu, then run the command again.

### Rich text

`Reply`, `Broadcast` and menu texts accept the rich text tags Oxide authors know from Unity: `<b>bold</b>`,
`<i>italic</i>`, `<u>underline</u>`, `<s>strike</s>`, `<color=#ff8800>colour</color>` (or a colour name:
`<color=orange>`), `<size=20>size</size>` (8 to 40). Any other tag is shown as typed, so a player's name cannot inject
anything. `[Name]` is added in front of every line in the plugin's colour.

### Chat lines to click

🆕 Give `Reply` or `Broadcast` a `PluginChat` instead of a text: a line made of pieces, some of which run a chat command.

```csharp
Broadcast( new PluginChat().Text( "Day or night? " ).Button( "Day", "/vote day", "wb_sunny" ).Button( "Night", "/vote night", "dark_mode" ) );

Reply( player, new PluginChat()
	.Icon( "M4" ).Text( " The shop is open. ", "#ffcc00", true )
	.Link( "See the prices", "/shop", "Opens the shop" ) );
```

| Piece | |
| --- | --- |
| `.Text( text, color, bold )` | Plain text: the tags of **Rich text** show as typed, `:emojis:` work. `color` and `bold` are optional |
| `.Link( text, "/command", tooltip, color )` | Underlined text to click |
| `.Button( label, "/command", icon, tooltip, color )` | A small button, with an icon before its label if you give one |
| `.Icon( icon, color, tooltip )` | A [Material icon](https://fonts.google.com/icons) (`"star"`), an item's picture by its name (`"M4"`), or an image (see **Images**) |

- The mouse is free while the chat is open: players press Enter, then click. With the chat closed, the end of the line says so ("[RETURN] to click").
- A click runs a command of a plugin with the player's own rights, as if they had typed it, and closes the chat. Anyone can type that command
  too, at any time: check in it that the vote is still open, that they have the money, that the invitation was theirs.
- What a player writes or is called is always plain text, in their own lines and in a `.Text`: nobody can make a button but your code.
- 40 pieces and 600 characters a line at most; a command has 256 characters at most.

[ChatPoll.cs](https://github.com/rustlegacyio/rustlegacy-plugins/blob/main/examples/ChatPoll.cs) is a complete example: a question with Yes and No buttons.

### Emojis

🆕 A server can have emojis of its own: `:pepe:` in the chat becomes your picture. They are in the list behind the smiley, and typing `:pe` suggests them.

**Without code**: turn on the [Chat](#chat) plugin and put pictures in `plugins/emojis/`. `pepe.png` is `:pepe:`. The folder is read every 10 seconds.

In a plugin, in `OnLoaded`:

```csharp
AddEmojis( "my_emojis" );                                // every picture of plugins/my_emojis/, each under the name of its file
AddEmoji( "pepe", "my_emojis/frog.png" );                // one file of the plugins folder
AddEmoji( "gg", "https://i.imgur.com/abcdefg.png" );     // or an image address, see Images
```

- **Formats**: `.png`, `.jpg`, `.webp` or `.gif` (its first image: they do not move), 64 KB and 256 pixels a side at most. They show 24 pixels
  high: 64 x 64 with a transparent background is enough.
- **Names**: letters, digits, `-` and `_`, 32 at most; a file's other characters become `_` (`Big Blue.png` is `:big_blue:`). Yours wins over the
  game's emoji of the same name; between two plugins, the first one keeps it.
- **As many as you want.** Players get the list of names when they join, and each picture only the first time it shows on their screen.
- `AddEmojis` returns how many it found and creates the folder if it is missing. Call it again to follow what changed in the folder. `AddEmoji` returns
  `false` when a file is over 64 KB or missing, and the server console says why. They go away with the plugin.
- A picture over 256 pixels, or a damaged one, shows as its name (`:pepe:`) in the chat.
- They work in what players write, in every tab, and in the `.Text` of a `PluginChat`; a plain `Reply( player, "gg :pepe:" )` shows the code as typed.
  A Vanilla server's chat has no emojis.

### Buttons, keys and menus

Players never run plugin code: a button, a key or a menu entry runs one of the plugin's chat commands, with the same
rights as typing it. So a plugin only has to write its commands, then point buttons at them.

```csharp
public override void OnPlayerConnected( RustPlayer player )
{
	SetButton( player, "shop", "Shop", "/shop", 4 );   // inventory screen + Server plugin key 4
}

void OnShop( ChatCommand cmd )
{
	var menu = new PluginMenu { Title = "Shop", Text = "Pick a <b>kit</b>." };
	menu.Buttons.Add( new PluginMenuButton { Label = "Starter", Command = "/shop starter", Item = "Stone Hatchet", Group = "Kits" } );
	menu.Buttons.Add( new PluginMenuButton { Label = "Kevlar", Command = "/shop kevlar", Item = "Kevlar Vest", Group = "Kits" } );
	ShowMenu( cmd.Player, menu );
}
```

| `PluginMenu` | |
| --- | --- |
| `Title`, `Text`, `Image` | Window title; text under it (rich text); a banner image above the text |
| `Cover` | A picture across the top of the page (`"ui/games/shots/lobby.jpg"`, or an address, see **Images**), with `Image` as a logo and `Text` over it |
| `Wide` | A large window with the tabs down its left side: a server's main menu, a shop |
| `Icon`, `Color` | An icon beside the title, and the color of the window: the line under its title, the lit tab, notes, bars |
| `Stats` | Figures in a row at the top: `new PluginMenuStat { Label = "Kills", Value = "128", Icon = "my_location", Color = "#9be15d" }` |
| `Fields` | A form, see **Forms** |
| `Boxes` | Boxes whose cards the player drags from one to another, see **Boxes and cards** |
| `Tabs` | `PluginMenuButton`s in a row of tabs under the title, the `Selected` one lit. A tab runs its command like a button: answer it with the window of that tab |
| `SubTabs` | A second row of tabs, above the page. In a `Wide` window `Tabs` are the left column and `SubTabs` the row along the top: sections on the left, the parts of the open one on top. Same buttons as `Tabs`: send both lists each time, with the `Selected` one lit in each |
| `Buttons` | `PluginMenuButton`s, small buttons side by side (see below) |
| `Grid` | The buttons become tiles, a big icon above the label and the note: a shop |
| `Search` | A search box that filters the buttons by label or group (long lists) |
| `Input` | A text field with this placeholder (`"Amount"`). What the player types replaces `{input}` in the command of the button they click: `"/pay 7656... {input}"`. Only letters, digits, spaces and `. , ' _ -` go through, and a button with `{input}` does nothing while the field is empty. Check it in your command like anything a player types |
| `PageSize` | Buttons per page, with arrows under them; 0 (default): the list scrolls |
| `Footer` | A line at the bottom of the window (rich text): a balance, a hint |
| `Preview` | A `PluginPreview`: a 3D view on the right of the window, which the player drags to turn (see **3D preview**) |
| `Changed` | A command run each time the player changes a field, with the same `{Id}` as the buttons: answer it with `UpdatePreview` |
| `Opacity` | How solid the window is, 0.4 to 1 (default). A player who chose their own with the drop button keeps it |
| `KeepOpen` | The window stays open after a click (Give uses it to give several items). Send the menu again to refresh it |
| `Refresh` | `true`: only updates this window if the player still has it open, so a timer never opens it over something else |
| `Reel` | A `PluginReel` at the top of the window. A `ShowReel` with the same `Title` then runs inside the window (see **Cases and slot machines**) |

| `PluginMenuButton` | |
| --- | --- |
| `Label`, `Command` | Text (rich text) and the chat command a click runs. Without a command it is a line to read, drawn flat: a rank, a reward, a rule |
| `Item`, `Image` or `Icon` | Its icon: an item's (`"M4"`), an image address (see **Images**), or a [Material icon](https://fonts.google.com/icons?icon.set=Material+Icons) (`"home"`) |
| `Cover` | A picture that fills the button, with its icon, label and description over it: a card, three to a row in a `Wide` window. The game has one for each mini-game, `"ui/games/shots/arena.jpg"` |
| `Group` | Heading: consecutive buttons with the same group sit under it |
| `Description` | A smaller second line under the label; the button then takes the whole row |
| `Note` | Text on the right (in tiles: under the label), in the plugin colour: a price, a delay |
| `Tooltip` | Shown when the mouse is over it |
| `Disabled` | Greyed out, a click does nothing: too expensive, locked. Its note stays readable to say why |
| `Color` | A coloured edge (`"#ffd700"`): a rarity, a team, a danger |
| `Selected` | Highlighted: the current choice |
| `Bottom` | Stays in a row at the bottom of the window while the rest scrolls: **Save** under a long form. Only its icon and label show |
| `Bar` | A progress bar at the bottom of the button, filled from 0 to 1: a quest, an experience level |
| `Wait` | Seconds before it can be clicked: the button counts them down by itself and lights up at 0 (a kit, a daily reward). Check the time in your command all the same |

[Economy.cs](https://rustlegacy.io/plugins/Economy.cs) uses all of them: tabs, a grid with prices and greyed tiles, a
search, a sell list with descriptions and coloured edges, figures, a form, notices with sounds and a HUD bar.

#### Forms

`Fields` puts a form in a window. Each field has an `Id`; `{Id}` in a button's command becomes what the player set, always as
**one** word of `cmd.Args`, spaces included and even when it was left empty (`""`).

```csharp
var menu = new PluginMenu { Title = "New kit", Icon = "edit" };
menu.Fields.Add( new PluginMenuField { Id = "name", Label = "Name", Placeholder = "VIP kit" } );
menu.Fields.Add( new PluginMenuField { Id = "item", Label = "Item", Type = "item", Value = "M4" } );
menu.Fields.Add( new PluginMenuField { Id = "wait", Label = "Minutes", Type = "slider", Min = 0, Max = 120, Step = 5, Value = "30" } );
menu.Buttons.Add( new PluginMenuButton { Label = "Save", Icon = "check", Command = "/kitsave {name} {item} {wait}" } );
ShowMenu( player, menu );   // /kitsave: cmd.Args[0] is the name, cmd.Args[1] the item, cmd.Args[2] "30"
```

| `PluginMenuField` | |
| --- | --- |
| `Id`, `Label`, `Hint` | Its name in the commands; the text beside it; a smaller line under that |
| `Type` | `text` (default), `number` (digits only; `Max` is the most that can be typed, unless it is the default 100; a minus sign if `Min` is below 0, a point if `Step` has decimals), `toggle` (`"1"` or `"0"`), `choice` (buttons, one of `Options`), `slider`, `item` (a grid of icons with a search: the items of `Options`, or every item of the game), `free` (a text with every sign but `< > { }`: an address), `secret` (the same, left out of the server's log: a password) |
| `Value` | What it starts with |
| `Options` | The choices of `choice` and `item` |
| `Pictures` | Of a `choice`, a `PluginPreview` (see 3D preview) for each option: a small picture of it left of the name, in columns |
| `Groups` | Of a `choice`, a heading for each option; options in a row with the same one share it |
| `Min`, `Max`, `Step` | The slider's ends (0 and 100) and its step (1) |
| `Placeholder` | Grey text of an empty `text` or `number` field. On an `item` field, what an empty one says (`"None"`): the player can then clear it |

Only letters, digits, spaces and `. , ' _ -` go through (`free` and `secret` aside), 64 characters at most. A player can send anything by typing the command
themself: check every value.

#### Boxes and cards

`Boxes` puts boxes side by side in a window, with cards the player drags from one to another: a loadout, perks, the teams of a match.
You describe what is where, and the game does the rest:

```csharp
var menu = new PluginMenu { Title = "Teams", Text = "Drag yourself to a team." };
menu.Boxes.Add( new PluginMenuBox { Id = "red", Title = "Red", Color = "#ff4b4b", Max = 5 } );
menu.Boxes.Add( new PluginMenuBox { Id = "blue", Title = "Blue", Color = "#4b8bff", Max = 5 } );
foreach ( var p in Players )
	menu.Boxes[TeamOf( p )].Cards.Add( new PluginMenuCard { Id = p.SteamId, Label = p.DisplayName, Icon = "person", Fixed = p != player } );   // TeamOf: yours, 0 or 1
ShowMenu( player, menu );
```

| `PluginMenuBox` | |
| --- | --- |
| `Id`, `Title`, `Color` | Its name in `OnMenuDrop`; its heading (rich text) and the color of it |
| `Cards` | The `PluginMenuCard`s in it |
| `Max` | Full at that many cards: it takes no more, and shows `2 / 5`; 0 (default): no limit |
| `Locked` | `true`: nothing can be dropped in it, its cards can still leave |

| `PluginMenuCard` | |
| --- | --- |
| `Id`, `Label` | Its name in `OnMenuDrop`; its text (rich text) |
| `Icon` | An icon (see **Notices, HUD and minimap**): an item's name (`"M4"`), a Material icon, an image |
| `Note`, `Color`, `Tooltip` | As a button's |
| `Fixed` | `true`: it cannot be moved |

A drop changes nothing by itself. The server checks it against the window it last showed this player (the card was in that box, it is not
`Fixed`, the other box is neither `Locked` nor full), then calls your `OnMenuDrop`: do what it means, and answer with `ShowMenu` and the
boxes as they now are. Without an answer, the card goes back to where it was: to refuse a drop, do nothing. Time has passed since the window
was shown: check again what may have changed (money, an item used meanwhile). To swap two cards, leave `Max` at 0 and move the other one
yourself. [Perks to drag](https://docs.rustlegacy.io/plugins/recipes/perks/) is a complete plugin.

#### 3D preview

`Preview` shows a model or a person on the right of the window, the same at night. With `Changed`, it follows the form:

```csharp
menu.Preview = new PluginPreview { Body = "Survivor", Wears = new List<string> { "Kevlar Vest" }, Sign = new PluginSign { Text = "Guide", Person = true } };
menu.Changed = "/guide try {name}";   // sent shortly after the last change
ShowMenu( player, menu );
// in /guide try: shows the new name, saves nothing
UpdatePreview( player, new PluginPreview { Body = "Survivor", Sign = new PluginSign { Text = cmd.Args[1], Person = true } } );
```

| `PluginPreview` | |
| --- | --- |
| `Model` | A model of the game, of a sbox.game package or `mount://`, as in `SpawnProp`. Empty: a person |
| `Scale` | Size of the model, 1 by default |
| `Body`, `Wears` | `Survivor`, `Soldier` or `Pilot`, and the armor a survivor wears. `None`: nobody, only the sign and the item |
| `Pose`, `Holds` | As for a `PluginBot`. A custom item shows its skin, its color or its own model, worn or held |
| `FirstPerson` | `true`: what is in `Holds` as its holder sees it on their screen, with their field of view, bare-armed. A drag then moves the view sideways. An item with nothing to show in first person (wood, ammo) is seen from outside, as without it |
| `Sign` | The `PluginSign` it carries, or `null` |
| `Item` | The `PluginFloat` over it, or `null` |
| `Light` | Color of a light on it (`"#ff3030"`); empty: none |

[Stations.cs](https://rustlegacy.io/plugins/Stations.cs) uses it, and [Cases.cs](https://rustlegacy.io/plugins/Cases.cs) turns the best prize of a case
and [Skinner.cs](https://rustlegacy.io/plugins/Skinner.cs) shows a weapon in first person.

#### Back and forward

When a click opens another menu (another `Title` or tab), arrows appear beside Close to go back and forward. They show the old
window as it was and run no command: check prices and rights in your commands, as always.

Buttons, menus, HUD texts, glows and markers are removed when the plugins restart: set them again in `OnLoaded` (for the players already there)
and `OnPlayerConnected`.

#### The plugin menu, the map and the players

Three ways to reach a plugin without typing, all set once in `OnLoaded`:

```csharp
public override void OnLoaded()
{
	AddCommand( "race", OnRace, "Join the race" );
	AddCommand( "gift", OnGift, "Give a flower to a player", false, "<player>" );
	AddTile( new PluginTile { Label = "Race", Command = "/race", Icon = "flag", Category = "Play", Description = "Join the next race" } );
	AddPlayerAction( "Give a flower", "/gift {id}", "local_florist" );
}

// asked every 5 seconds while the menu is open: keep it short
public override string TileNote( RustPlayer player ) => _racers.Count > 0 ? $"{_racers.Count} racing" : "";

void Start( Vector3 line ) => SetTilePlace( line );   // on everyone's map; SetTilePlace( null ) when it ends
```

| `PluginTile` | |
| --- | --- |
| `Label`, `Icon`, `Description` | Its name, its icon and its tooltip |
| `Command` | The chat command a click runs: it should open a window |
| `Category` | Its heading: `Play`, `Money`, `Fights and raids`, `Bases and friends`, `World`, `Server`, or your own |
| `AdminOnly` | Only admins see it, under Admin |
| `Permission` | With `AdminOnly`: who has this permission sees it too (`"mapmaker.use"`) |

A plugin without a tile still gets one, which lists its commands. A command that a tile, an icon or a player action runs is
checked like a typed one: verify everything in it (`FindPlayer` takes the SteamID of `{id}`).

### Notices, HUD and minimap

Everything here is set for one player at a time, and goes away when the plugins restart: set it again in `OnLoaded` (for the
players already there) and `OnPlayerConnected`.

An icon is always one of these: a [Material icon](https://fonts.google.com/icons?icon.set=Material+Icons) (`"flag"`), a
FontAwesome 4 glyph (`""`), an item's name (`"M4"`) or an image address (see **Images**).

| Helper | Does |
| --- | --- |
| `Notify( player, notice )`, `NotifyAll( notice )` | Show a `PluginNotice` to a player, or to everyone |
| `CloseNotice( player, "id" )` | Remove the notice of that `Id` before its end |
| `SetHud( player, "id", block )`, `RemoveHud( player, "id" )` | A `PluginHudBlock` anywhere on the screen. Same `id` again: replaced |
| `SetHudStyle( player, "part", css )` | Restyle a part of the game's own HUD; `""` gives it back its look |
| `SetHudWord( player, "word", text )` | Change a word of the HUD: `health`, `food` or `rads`; `""` gives it back |
| `SetMinimap( player, map )`, `RemoveMinimap( player )` | Give the player a `PluginMinimap`. One per player: call it again to change it |
| `SetMapIcon( player, "id", position, icon )`, `RemoveMapIcon( player, "id" )` | A `PluginMapIcon` on the player's minimap and map (G) |
| `SetCompass( player, true )` | Show (`true`) or hide (`false`) this player's compass; `null`: as the server (`rl_compass`). It shows the markers of `SetMarker` and the icons with `OnCompass` |
| `SetCrosshair( player, crosshair )`, `RemoveCrosshair( player )` | Give the player a `PluginCrosshair` (below), whatever their own options and `rl_crosshair`. One per player. A custom item's own `Crosshair` comes before it while it is in hand |
| `ShowReel( player, reel )` | A draw played on the player's screen: a case that opens, a slot machine. See **Cases and slot machines** |
| `SetMapIcon( player, "id", target, icon )` | The same on a `GameObject` (a player, a bot, a car): it follows it by itself, no timer needed |

```csharp
// a round starts: a band for everyone, a countdown at the top, a minimap with the enemies close by
void StartRound( RustPlayer flagCarrier )
{
	NotifyAll( new PluginNotice { Style = "banner", Place = "top", Title = "ROUND 2", Text = "Starts in {time}", Icon = "flag", Color = "#ff3b30", Seconds = 10 } );
	foreach ( var p in Players )
	{
		SetHud( p, "clock", new PluginHudBlock { X = 50, Y = 5, Text = "<b>{time}</b>", Icon = "timer", Row = true, Bar = 1, Countdown = 300, TextCss = "font-size: 28px" } );
		SetMinimap( p, new PluginMinimap { Meters = 200, Enemies = true, EnemyMeters = 50 } );
		SetMapIcon( p, "flag", flagCarrier.GameObject, new PluginMapIcon { Icon = "flag", Color = "#ffcc00", Label = "Flag" } );
	}
}
```

Where you put a block, a text of `SetHudText` or `SetHudBar` and the minimap is only their first place: with **Place my HUD**, in the
plugin menu (**P**) and in Options, players drag each one where they want it. Their choice is kept on their PC for your plugin's name and
the `id`, on every server: keep the same `id` from one version to the next, and no number that changes in it. Notices, reels and
markers do not move.

| `PluginNotice` | |
| --- | --- |
| `Title`, `Text` | Rich text; `{time}` is the time left |
| `Style` | `toast` (a card, the default), `banner` (a band across the screen), `big` (large text without a background), `kill` (title, icon and text in one line: a kill feed), or the game's own: `popup` ("Door is now locked") and `gain` ("3 x Wood") |
| `Place` | `topleft`, `top`, `topright` (default), `left`, `center`, `right`, `bottomleft`, `bottom`, `bottomright`. Notices of one place stack. Not for `popup` and `gain` |
| `Icon`, `Color` | Its icon, and the colour of its edge, icon, title and bar |
| `Seconds` | 1 to 180, 5 by default |
| `Animation` | `slide` (default), `fade`, `pop` or `none` |
| `Progress` | A bar that empties with the time left |
| `Accept`, `Refuse` | A question answered with a key, toasts only: the commands **Y** and **U** run (`"/duel accept"`). Without `Refuse`, U only closes it. Several questions: the oldest has the keys. Set `Seconds` to the time they have |
| `AcceptText`, `RefuseText` | The words beside the keys: `Accept` and `Refuse` by default, `Join`... |
| `Sound` | Played to this player: a game sound by its name (`"plugin_coin"`), a package or a path, as in `PlaySound` |
| `Id` | The same `Id` again replaces the notice on screen |
| `Css`, `TitleCss`, `TextCss`, `IconCss` | Your own style (see below) |

A kill feed, with the weapon as a white shape (`ItemImage`):

```csharp
public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
{
	var killer = info.Attacker.IsValid() ? info.Attacker.GetComponent<RustPlayer>() : null;
	if ( killer == null || killer == player ) return;
	var icon = ItemImage( info.Weapon, true );
	NotifyAll( new PluginNotice { Style = "kill", Title = killer.DisplayName, Icon = icon == "" ? "close" : icon, Text = player.DisplayName, Color = "#ff9a3c", Seconds = 6 } );
}
```

| `PluginHudBlock` | |
| --- | --- |
| `X`, `Y` | Where, in % of the screen: 0 is against the left or top edge, 50 the middle, 100 the right or bottom edge. Blocks at the same place, even of other plugins, stand under each other: `50, 9` is where the official plugins put a countdown, `100, 38` a scoreboard |
| `Text`, `Icon`, `IconSize`, `Color` | Rich text (`{time}` is the countdown), the icon and its size, the colour of the icon and the bar |
| `Row` | The icon beside the text instead of above it |
| `Look` | A ready-made look: `"card"` (a dark panel with a colored edge: a scoreboard, an objective) or `"pill"` (a small rounded label); `""` (default): the text alone |
| `Rows`, `Header` | A table under the text: one string per line, its cells split by `\|` (`"Charles\|12\|3"`). `Header = true`: the first line is the title line |
| `Bar` | A bar under the text, filled from 0 to 1; -1 (default): none |
| `Countdown` | Seconds. The player's game counts them by itself and empties the bar; the block goes away at the end |
| `Blind` | `true` for a block that covers the view (a hunter while the others hide): it stays behind the pause menu and when the player hides their HUD, where everything else goes away. It never covers the menu itself |
| `Animation` | `"fade"` or `"slide"` (from the nearest edge): how it comes on screen, not played again when you set the same `id` with another text. `"pulse"`: it beats as long as it is there. `"shake"`: it shakes once each time you set it. `""` (default): a card or a pill slides in, anything else fades in; `"none"`: it is just there. A `Css` cannot animate. Whatever you choose, a line or a score that changes jumps once, a `Bar` glides to its new length, and the last 5 seconds of a `Countdown` beat in red |
| `Css`, `TextCss`, `IconCss`, `BarCss` | Your own style |

A live scoreboard:

```csharp
SetHud( player, "board", new PluginHudBlock { X = 100, Y = 35, Look = "card", Text = "<b>ARENA</b>  {time}", Countdown = 300,
	Header = true, Rows = new List<string> { "Player|K|D", "<color=#ccff00>Alice</color>|12|3", "Bob|9|5" } } );
```

| `PluginMinimap` | |
| --- | --- |
| `Corner`, `Size`, `Meters` | `topleft`, `topright` (default), `bottomleft` or `bottomright`; its side in pixels, 80 to 600; the meters of ground it shows, 40 to 5600 (the zoom) |
| `Round`, `Turn` | Round or square; turns with the player, or north always up |
| `Opacity`, `BorderColor`, `BorderWidth`, `Css` | Its frame |
| `Ground`, `GroundTint`, `Background` | The picture of the island and its tint. `Ground = false`: the `Background` colour alone, a radar |
| `North`, `Cell` | The N on the edge, the map square under it |
| `MyColor`, `Teammates`, `TeammateColor` | The player's arrow; their teammates (no colour: each one's team colour) |
| `Enemies`, `EnemyColor`, `EnemyMeters` | The other players, off by default; only those within that many meters (0: all those on the minimap). A hidden admin never shows |
| `Names` | Names beside the players and bots |
| `Bots`, `Animals`, `Sleepers`, `Vehicles`, `Airdrops`, `LootBags` | Off by default |
| `Beds`, `Monuments`, `MyMarker`, `Markers`, `Zones` | On by default: the player's beds, the places of the island, the marker they put on their map, the markers of `SetMarker`, the zones with a wall or gas |

| `PluginMapIcon` | |
| --- | --- |
| `Icon`, `Color`, `Size`, `Label` | Its look; `Size` is 6 to 96 pixels |
| `Edge` | Out of the minimap, it waits on its edge (default) |
| `Turn` | Turns with what it follows |
| `OnMap` | Also on the map (G) (default) |
| `Command` | A chat command a click on it runs, on the map: `"/home base"` |
| `OnCompass` | Also on the compass, with its distance (off by default, see `SetCompass`) |

A crosshair, for a player or on a custom item (`Crosshair`, see **Custom items**):

| `PluginCrosshair` | |
| --- | --- |
| `Shape` | `"dot"` (default), `"cross"`, `"circle"`, or `"none"`: no crosshair at all |
| `Image` | An image instead (see **Images**), in its own colors |
| `Color` | `"#rrggbb"`, white by default |
| `Size` | In pixels of a 1080-pixel-high screen, 2 to 1080 (an image over the whole height makes a scope). Left out: 4 for a dot, 18 for a cross, 14 for a circle, 32 for an image |
| `Thickness`, `Gap` | The lines of a cross and a circle (2); the empty middle of a cross (6, or 0 for lines that meet) |
| `Aiming` | `true`: it stays while aiming. The game's hides then |

```csharp
SetCrosshair( player, new PluginCrosshair { Shape = "cross", Color = "#00ff88", Size = 24, Gap = 8, Aiming = true } );
```

The parts of the HUD for `SetHudStyle`:

| Part | |
| --- | --- |
| `status` | The gauges, bottom right: `status.body` (background), `status.title`, `status.value`, `status.bar`, `status.health`, `status.food` |
| `vehicle`, `plaques`, `plaques.item` | The vehicle's gauges; the status plaques (bleeding, comfort...) and each of them |
| `belt` | The belt: `belt.slot` (every slot), `belt.active` (the one in hand) |
| `crosshair`, `hitmarker` | `"display: none"` on `crosshair` hides a plugin's too; the rest of a style is for the game's own only, a plugin's is made with `SetCrosshair` |
| `notice` | The game's popups: `notice.background`, `notice.icon`, `notice.tag`, `notice.text` |
| `gain` | "3 x Wood": `gain.icon`, `gain.text` |
| `compass`, `chat`, `chat.line`, `marker` | `chat` does not apply while the player types; `marker` is the label of `SetMarker` |
| `ribbon`, `admin` | The green rustlegacy.io ribbon, top right; the icons of the admin modes that are on (god mode, night vision...) beside it |
| `use`, `build` | The dots and texts of the E key; the help shown with a building part in hand |
| `names`, `damage`, `voice`, `tutorial` | The players' and bots' names and the teammates' arrows; the marks pointing to who hurt you; who is talking; the tutorial box |

`"display: none"` hides a part, whatever the player's own options say; `""` brings it back. A screen without the game's HUD for an
event, or for filming:

```csharp
public override void OnPlayerConnected( RustPlayer player ) => HideHud( player );
public override void OnLoaded()
{
	foreach ( var p in Players ) HideHud( p );   // those already there
}

void HideHud( RustPlayer player )
{
	foreach ( var part in new[] { "ribbon", "admin", "status", "belt", "crosshair", "names" } ) SetHudStyle( player, part, "display: none" );
}
```

```csharp
// a purple server: gauges, belt, no compass
SetHudStyle( player, "status.body", "background-color: rgba( 60, 10, 90, 0.8 ); border-radius: 12px" );
SetHudStyle( player, "status.health", "background-color: #b14aff" );
SetHudStyle( player, "belt.active", "border: 3px solid #d9a7ff" );
SetHudStyle( player, "compass", "display: none" );
SetHudWord( player, "health", "LIFE" );
```

Styles are CSS declarations split by `;`, 1000 characters at most: place and size, margins and padding, flex, opacity,
`transform`, colours, gradients, borders, shadows, fonts and text. Anything else is left out, `url( ... )` included: use `Icon`
for a picture. The death screen and the menus cannot be restyled.

#### Cases and slot machines

`ShowReel` plays a draw on one player's screen: a strip of items that slows down and stops on the winner, or up to 5 columns that
stop one after the other. **Your plugin draws the result first**, the reel only shows it; give the prize when it stops.

```csharp
var reel = new PluginReel { Title = "Weapon case", Seconds = 5f, Result = "You won <color=#ffcc00>M4</color>" };
foreach ( var name in new string[] { "M4", "P250", "Wood", "Bandage" } )
	reel.Items.Add( new PluginReelItem { Icon = name, Label = name, Color = name == "M4" ? "#ffcc00" : "#4b9fff" } );
reel.Stops.Add( 0 );   // where it stops: the first item. Three stops: a slot machine
ShowReel( player, reel );
After( reel.Seconds, () => Give( player, "M4", 1 ) );
```

`Items` holds 2 to 40 of them, `Seconds` goes from 1 to 15, `Color` is the color of the window. If the player may leave during
the draw, write down what they won before showing it.

To run the draw inside your own window, put a reel with the same `Title` and `Items` in the menu's `Reel`, then call `ShowReel`. If the
player closes the window, the draw goes on in the middle of the screen.

### Themes

A theme is the look of everything plugins show: windows, notices, HUD blocks, markers, reels and signs. The game has three:

| Theme | Looks like |
| --- | --- |
| `modern` | What plugins have always looked like (default) |
| `legacy` | The inventory and the admin menu: grey plates, black edges, pixel titles |
| `rust` | New Rust's menus: see-through, blurred, no edges, blue for what is chosen |

![The shop in modern, legacy and rust](https://raw.githubusercontent.com/rustlegacyio/rustlegacy-plugins/main/.github/assets/themes.jpg)

Four people can choose, and the first one who did wins:

1. **The player**, in the list of the palette button of any plugin window: `modern`, `legacy`, `rust`, or the server's choice. Kept on their PC.
2. **One element**: the `Theme` of a `PluginMenu`, `PluginNotice`, `PluginHudBlock`, `PluginReel` or `PluginSign`.
3. **The plugin**: `Theme = "legacy";` in `OnLoaded`, for everything it shows, its HUD texts and markers included.
4. **The server owner**: `rl_plugin_theme`, or **Plugin theme** on top of the **Plugins** tab of the game settings.

Leave `Theme` empty unless your plugin needs a look of its own: the owner's choice then applies to it too.

The admin menu follows the player's choice, then the owner's. It keeps its `legacy` look when the player chose nothing and the server is on
`modern`, the default. From a theme of yours, it takes the colors, edges, fonts and `window` picture, not the `Css`.

#### Make a theme

`AddTheme` adds a theme that every plugin of the server, and `rl_plugin_theme`, can name. It starts from one of the three (`Base`) and changes
only what you set:

```csharp
public class IceTheme : RustPlugin
{
	public override void OnLoaded()
	{
		AddTheme( new PluginTheme { Name = "ice", Base = "legacy", Accent = "#66ccff", Window = "#1d2730" } );
		Theme = "ice";
	}
}
```

When its plugin stops, what used the theme goes back to `modern`. A server holds 16 of them, 12,000 characters each.

| Property | Is |
| --- | --- |
| `Name` | a-z, 0-9 and `-`, 24 characters at most; not `modern`, `legacy` or `rust` |
| `Base` | `modern` (default), `legacy` or `rust` |
| `Window`, `Header` | Behind a window, a notice, a card or a sign; behind the title and the tabs |
| `Cell`, `Tile`, `Input` | A line of a form or a figure; a tile of a grid; where one types, a slider's rail |
| `Button`, `Action`, `Hover` | A button, the main one at the bottom (Save), a button under the mouse |
| `Selected` | Behind what is chosen; empty on `modern` and `legacy`, which put an edge of the accent around it |
| `Border`, `Text`, `Muted` | Edges, text, small lines (hints, descriptions, footer) |
| `Accent` | Replaces the default lime (`#ccff00`). Another color your plugin gave (a rarity, a danger) stays |
| `Font`, `TitleFont` | `sans`, `pixel`, or a font's name. `TitleFont`: titles, tabs and buttons |
| `Blur`, `BorderWidth`, `Radius`, `Line` | Blur behind the window (0 to 20), width of the edges (0 to 6), round corners (0 to 24), accent line on top (0 to 8), in pixels |
| `Images`, `Css` | A picture or more CSS for a part, see below |

Colors are `#rrggbb`, or `#rrggbbaa` to see through. A value the game cannot read is ignored: the base's stays. Keep your text easy to read
on its background, at noon and at night if the window is see-through. Banners, kill lines and markers, see-through in `modern`, take your
`Window` color, even on that base: give it as `#rrggbbaa` to keep seeing through them.

#### Pictures, fonts and parts

```csharp
var theme = new PluginTheme { Name = "wood", Base = "legacy", Font = "My Font" };
theme.Images["window"] = new PluginThemeImage { Image = "ui/my_addon/frame.png", Mode = "frame", Size = 16 };
theme.Images["heading"] = new PluginThemeImage { Image = "https://i.imgur.com/abcdefg.png", Mode = "tile", Size = 128, Tint = "#88aacc" };
theme.Css["title"] = "letter-spacing: 3px; text-shadow: 2px 2px 0px black";
AddTheme( theme );
```

`Mode` is `cover` (fills the part), `tile` (repeated; `Size` is its side) or `frame` (cut in nine, so its corners and edges keep their size;
`Size` is the edge, in pixels of the picture). 12 pictures at most, from the game, a Workshop addon or an image host (see **Images**).

A font comes from a [Workshop addon](#plugins-in-a-workshop-addon): put the `.ttf` in its `Assets/fonts`, add `fonts/*.ttf` to its
**Resources**, and give the name of the font, not of the file. Check that its license lets you share it. Without the addon or the picture, the
window stays readable on its colors, in a default font.

The parts of `Images` and `Css`: `window`, `heading`, `title`, `tabs`, `tab`, `tab.on`, `text`, `stat`, `field`, `choice`, `choice.on`, `search`,
`button`, `button.off`, `tile`, `footer`, `notice`, `block`, `marker`, `reel`, `sign`, `sign.name` and `sign.note`. Their CSS is limited to colors,
edges, fonts, shadows and padding, with sizes in pixels under 100: a theme cannot hide or move a button. The `Css` you give a notice or a HUD block still wins over the theme.

### Backpacks and plugin boxes

`OpenBox` shows a player a box that exists nowhere on the island: a backpack, a bank, a mailbox. The game does not save it:
`OnBoxChanged` gives you its contents each time they change, and you give them back the next time.

```csharp
public class PackData { public Dictionary<string, List<WorldSave.SlotData>> Packs { get; set; } = new Dictionary<string, List<WorldSave.SlotData>>(); }

void OnPack( ChatCommand cmd )
{
	CloseBox( cmd.Player );   // a box already open: its last change is saved before you read your data
	var id = cmd.Player.SteamId;
	OpenBox( cmd.Player, "pack", "Backpack", 12, _data.Packs.ContainsKey( id ) ? _data.Packs[id] : null );
}

public override void OnBoxChanged( RustPlayer player, string id, List<WorldSave.SlotData> contents )
{
	_data.Packs[player.SteamId] = contents;
	SaveData( _data );
}
```

It closes when the player closes their inventory, dies or leaves. Only that player sees it, and nobody can loot it.

### Loot bags

`OnLootBagSpawned( bag )` gets every bag that falls, already filled: change its look there. `SpawnLootBag` drops one of yours.

| | |
| --- | --- |
| `SpawnLootBag( position, title, skin, seconds, slots, model )` | Put a bag on the ground and get its contents back, to fill with `Give`. It goes away after `seconds` (300 by default) or once emptied. `slots`: 12 by default |
| `Give( contents, "Wood", 500 )` | Put an item in a bag; returns what did not fit |
| `bag.Skin` | `"urban"` (a dead player's), `"green"` (a mutant's), `"forest"`, `"desert"`, `"woodland"`, a colour that dyes the urban camo (`"#d4af37"`), or the address of an image painted on [loot_bag.png](https://github.com/rustlegacyio/rustlegacy-plugins/blob/main/skins/loot_bag.png). Several addresses split by spaces: an animation. `""`: the game's |
| `bag.BagModel` | Another model: a package of the s&box cloud or a path |
| `bag.IsDropBag` | The small pouch of an item a player dropped: only a colour or an image, on [loot_pouch.png](https://github.com/rustlegacyio/rustlegacy-plugins/blob/main/skins/loot_pouch.png) |
| `bag.OwnerSteamId` | Whose death, or sleeper, left it; `""` for the others |

```csharp
// golden camo bags for the VIPs, desert camo for everyone else
public override void OnLootBagSpawned( LootSack bag )
{
	if ( bag.OwnerSteamId != "" ) bag.Skin = InGroup( bag.OwnerSteamId, "vip" ) ? "#d4af37" : "desert";
}

// a reward chest on a point
void DropReward( Vector3 position )
{
	var contents = SpawnLootBag( position, "Reward", "woodland", 600f );
	Give( contents, "M4" );
	Give( contents, "556 Ammo", 100 );
}
```

### Images

Menus (`Image` of a menu or a button), HUD texts (`image`), icons of notices, HUD blocks and maps (`Icon`) and chat tags (`SetChatTag`'s icon) can show a picture from the web: an `https://` address on
one of these image hosts, which every player's game accepts: `i.imgur.com`, `cdn.discordapp.com`,
`media.discordapp.net`, `raw.githubusercontent.com`, `avatars.githubusercontent.com`,
`user-images.githubusercontent.com` and `rustlegacy.io`. Any other address is ignored. The list is fixed in the game:
connections go through Steam's relay so a server never learns its players' IP addresses, and an image on the server
owner's own website would give them away. Upload a logo to Imgur or a Discord channel and copy the image's address.

### Custom items

A plugin can make new items out of the game's own with `DefineItem`, in `OnLoaded`:

```csharp
var m4 = ItemDatabase.Find( "M4" );
var golden = new PluginItem { Id = "legendary_golden_m4", Base = "M4", Title = "Golden M4", Description = "Hits harder." };
golden.Stats["Damage"] = m4.Damage * 1.25f;
DefineItem( golden );
Give( player, "Golden M4" );
```

| `PluginItem` | |
| --- | --- |
| `Id` | Unique and stable: it is what the world save keeps. Prefix it with your plugin's name |
| `Base` | The game item it is made from. It keeps that item's model, sounds and rules: ammo, crafting, durability, building |
| `Title`, `Description` | What players see: in the inventory, the admin menu and the messages ("Your AK-47 broke!", "1 x AK-47") |
| `Icon` | An image address (see **Images**; the thumbnail of a package on sbox.game works too) or another item's name to borrow its icon; empty: the base's |
| `Tint` | Its color, `"#rrggbb"`: on its icon, as a frame around it in the inventory, on its name, and on its model in hand. Give every custom item one, so players can tell it from its base at a glance |
| `PaintModel` | `true`: its model in hand is painted all in `Tint` (a golden gun) instead of only tinted, since a tint barely shows on a dark weapon |
| `Material` | What its model is made of, in hand and worn: `"gold"`, `"rust"`, `"molten"`... See **Materials** below. Wins over `PaintModel` and `Dye`; `Texture` wins over it. Give the item a `Tint` of that color too, for its icon and its name |
| `Dye` | Armor: the color its cloth is dyed in, `"#rrggbb"`, whatever the base's own color; its folds stay. On the body and the first-person sleeve, not its icon. `Dye = "#252e3a"` on a Leather Vest: a blue hoodie |
| `Texture` | A skin: an image address (see **Images**) that replaces its model's texture in first person. Several addresses separated by spaces make an animated skin. See **Skins** below. Wins over `PaintModel` |
| `WorldTexture` | The same for the model the other players see in its hand, which has its own texture. Empty: the others see the base's |
| `TextureFps` | Frames per second of an animated skin, 8 by default |
| `Tracer`, `TracerSize`, `TracerLength` | Weapons: the trail of its shots, which every player sees: a color, `"#4fc3ff"`, or `"none"` to hide it; then its thickness (0.1 to 10) and its length (0.1 to 4), times the game's. It is light: a dark color barely shows, black not at all. Also the streak behind a bow's arrow. A silencer still hides it |
| `Crosshair` | The crosshair while it is in hand, a `PluginCrosshair` (see **Notices, HUD and minimap**), whatever the player's options: `new PluginCrosshair { Shape = "circle", Color = "#ff4040", Aiming = true }` |
| `Stats` | Values changed, by name: `Damage`, `DamageMin`, `Spread`, `FireRate`, `ClipSize`, `MaxStack`, `ReloadTime`, `Range`, `MaxUses`, `MaxHealth`... any number of the item's definition (weapons: see **Weapon numbers** below). `SmokeRadius` (meters) turns a thrown item into a smoke grenade: a cloud for 20 seconds that bots do not see through |
| `Model` | Objects you place only: its model once placed, a model package of the s&box cloud (see **Models and sounds from the s&box cloud**) or a model path of the game; empty: the base's. Not for doors and window bars, whose frame fits the base's model. Its collision is the model's bounding box. While placing, the ghost and the room checks are the base's: pick a base about the model's size |
| `UseLabel` | Objects you place only: an action in the use menu (E), `"Open shop"`. Choosing it calls `OnDeployableUse` |
| `Light`, `LightRadius` | Objects you place: once placed it lights the place around it, `"#ffb347"` (a lantern), within `LightRadius` meters (6 by default, 1 to 30). Every player sees it, also after the world is loaded again. On head armor (`Base = "Leather Helmet"`): a lamp its wearer switches with the flashlight key, as [Headlamp](#headlamp) |
| `Zoom` | Right click zooms to that field of view in degrees, whatever the base (binoculars from a flare: `Zoom = 15`; the right click then zooms instead of throwing the flare). The item hides while zoomed in |
| `Teaches` | On a blueprint (`Base = "M4 Blueprint"`): the custom item, by its id, whose `DefineRecipe` recipe it teaches when studied. Without it the copy teaches its base's |
| `ViewModel`, `WorldModel`, `Sequences`, `Sight`, `Muzzle`, `ViewOffset`, `ViewAngles`, `Sounds` | A weapon or tool with its own model: see **Your own weapon model** below |

**Materials.** A `Material` fits any weapon, tool or armor, with nothing to paint: it is drawn on the model itself, at the same scale on
a pistol and on a rifle, and what the item's own texture draws (engravings, grooves, worn edges) stays readable under it. The others see it on
you as you see it in hand.

| `Material` | `Tint` to go with it | |
| --- | --- | --- |
| `"gold"`, `"silver"`, `"copper"` | `#ffc83c`, `#e6e8ee`, `#f09a6b` | Polished metal: mirrors a sky and a horizon as it turns |
| `"diamond"` | `#9fe8ff` | Cut in facets |
| `"rust"` | `#b5622e` | Eaten by rust: the item's own paint shows between the patches |
| `"forest"`, `"desert"`, `"snow"` | `#6f8a4a`, `#cfae74`, `#dfe6ea` | Camouflage |
| `"carbon"` | `#8a929c` | Woven fibre: its two threads swap light and dark as it turns |
| `"damascus"` | `#b9c0c8` | Folded steel, in etched layers |
| `"oil"` | `#a678e0` | Black metal under a film of oil: its colors change with the angle, and flow slowly |
| `"frost"` | `#a9dcff` | Ferns of ice creep over it, crystals glint as it turns |
| `"blueprint"` | `#4f9dff` | Its own lines drawn in white on blue paper; a light sweeps over them. Glows |
| `"nightsky"` | `#7a6cff` | Stars and clouds deep inside: they slide behind the surface as it turns. Glows |
| `"radioactive"` | `#8dff3a` | Slime in the grooves, breathing and bubbling. Glows |
| `"molten"` | `#ff6a1e` | Black rock over lava that flows in its cracks. Glows |

`"legacy"` is apart: it paints nothing. It is for a weapon with a model of its own from the s&box cloud, whose shiny modern materials stand out beside
the game's guns: its own textures, a little muted, are drawn by the shader the game's guns use.

The ones that glow are seen at night without a torch, by the others too. The rest only follow the light around them: nearly black at night. A
`"molten"` or `"radioactive"` gun flares up at each shot, in first person.

`Give( player, "Golden M4" )` gives it by its title or its id, and `IsItem( stack, "legendary_golden_m4" )` tells if a
stack is one. A custom item never stacks with its base, but it counts as its base wherever the game counts items: a
custom ammo is fired like the plain ammo, a custom wood burns and builds like wood. If its plugin is removed, the item
stays where it is as its base, and comes back when the plugin does.

**New objects and building pieces.** A custom item made from something you place stays itself once placed, and in the
world save: its tint shows on it, its `Stats` apply (a `MaxHealth` of 5000 makes a sturdier wall), `PlacedItem` and
`IsItem` recognise it. A placed object can also get its own `Model` and an action (`UseLabel`), which makes a new
object out of a box, a stash or a furnace: it keeps its base's rules (storage, fuel, health, protection against
raids), and your plugin adds the behaviour:

```csharp
DefineItem( new PluginItem { Id = "shop_terminal", Base = "Wood Storage Box", Title = "Shop", Tint = "#ffcc00",
	Model = "facepunch.present_box", UseLabel = "Open shop" } );

public override void OnDeployableUse( RustPlayer player, GameObject deployable )
{
	if ( IsItem( deployable, "shop_terminal" ) ) ShowMenu( player, ShopMenu() );
}
```

Building pieces (walls, foundations...) keep the base's shape, since the building grid fits it: a custom piece changes
its tint, its name and its values, not its model. Plugins cannot add a new weapon behaviour.

**Armor numbers and looks.** `Stats` also takes armor numbers, one per damage type: `Protection.Bullet`, `Protection.Melee`,
`Protection.Explosion`, `Protection.Radiation`, `Protection.Cold`, `Protection.Generic`. Worn, a custom armor wears its
`Tint`: tinted, or painted all over with `PaintModel`, or in a `Material`, or a skin with `Texture`, on the piece the others see on the body
and on the corpse; the skin of the body and the other pieces keep theirs. The textures to paint over are in
[skins](https://github.com/rustlegacyio/rustlegacy-plugins/tree/main/skins#worn-armor).

```csharp
var vest = new PluginItem { Id = "myplugin_golden_vest", Base = "Kevlar Vest", Title = "Golden Vest", Tint = "#ffc83c", Material = "gold" };
vest.Stats["Protection.Bullet"] = 45;
DefineItem( vest );
```

**Weapon numbers.** The `Stats` a gun reads, the base's value kept for any left out. Distances are in inches, the game's
unit: 39.37 per meter.

| `Stats` | |
| --- | --- |
| `Damage`, `DamageMin` | Damage of a hit, drawn between the two |
| `Range` | How far its bullets fly, in inches (the M4: 140 m, `140 * 39.37f`) |
| `ProjectileSpeed` | Bullet speed in inches per second (the M4: 300 m/s); `ProjectileDrop` makes them dip, in degrees per second (arrows) |
| `FireRate` | Seconds between two shots (the M4: 0.125); `Automatic` 1 or 0 |
| `ClipSize` | Rounds in the magazine |
| `ReloadTime` | Seconds to reload: the hotbar slot fills meanwhile |
| `DeployTime` | Seconds after taking it in hand before it can fire or aim (switching weapons): the hotbar slot fills meanwhile |
| `RecoilPitchMin`, `RecoilPitchMax`, `RecoilYawMin`, `RecoilYawMax` | Kick of a shot, in degrees, drawn between min and max; `AimRecoilSubtract`, `CrouchRecoilSubtract` take a share off while aiming or crouching |
| `Spread`, `Pellets` | Shotgun pellets and their spread in degrees |
| `LosesCondition` | 1: it wears with use, 0: never (any item: weapons, tools, armor) |
| `WearRate` | How fast it wears, times the game's wear: 0.5 lasts twice as long, 2 half as long |
| `Repairable` | 1: the repair bench fixes it, 0: it can't be repaired |

**Your own weapon model.** A weapon keeps its base's rules (ammo, damage, fire rate, recoil: change them with `Stats`), but
it can show any model in hand, with its own animations, arms and sounds:

| `PluginItem` | |
| --- | --- |
| `ViewModel` | The model in first person, arms included: a model package of the s&box cloud (pinned like any package), a model path of the game or of a Workshop addon, or a `mount://` path. Nothing shows in hand until it is loaded |
| `WorldModel` | The model the others see in its hand |
| `Sequences` | Its animations by role, `deploy`, `idle`, `fire`, `reload`, and `aim` / `aimfire` played while aiming (right click) → the model's own animation names (the console lists them when one is not found). `fire2` and `fire3` are played in turn with `fire`, `dryfire` when the trigger is pulled on an empty magazine. `deploy` and `reload` are played to last the weapon's `DeployTime` and `ReloadTime` (give them the animations' own lengths to keep their speed: 2.07 s and 5.8 s on the AK-47). A role left out moves the model the game's own way |
| `ViewOffset`, `ViewAngles` | Where the model sits in front of the eye when not aiming, `"x,y,z"` in inches (forward, left, up) and `"pitch,yaw,roll"`. Running turns it down and inward on its own |
| `WorldOffset`, `WorldAngles`, `WorldScale` | The held model on the hand the others see: offset, turn and scale. A model of another game is often bigger and lies along another axis than Legacy's (Rust's AK-47: `WorldOffset = "-0.9,3,0"`, `WorldAngles = "0,100,-90"`, `WorldScale = 0.42f`). On the hand, Legacy's guns point along +y with their top towards -x, the pistol grip at the hand: `"0,90,-90"` turns a model whose barrel is +x and top +z (most Source models) that way, then the offset (x: down, y: forward, in inches) puts its grip in the right hand and its handguard on the left, and the middle angle tilts the barrel up |
| `Sight` | `"bone x,y,z"`: where the eye goes when aiming, a point in the model's own coordinates (as it is modeled, the weapon along +x), behind the rear sight on the line to the front sight; the point then follows that bone's animation. Aiming brings it on the eye, centered and straight |
| `Muzzle` | `"bone x,y,z"` the same way: where the shots leave (flash, tracers); without it they leave a little below the eye |
| `Sounds` | By role, `fire`, `reload`, `deploy`, `dryfire` → a sound package (a `.sound` or a bare sound file), a `.sound` path or a sound of the game |

```csharp
// Rust's AK-47 from Facepunch's models on sbox.game, the M4's ammo, harder damage and recoil (plugins/AK47.cs has it all)
var m4 = ItemDatabase.Find( "M4" );
var ak = new PluginItem { Id = "myplugin_ak47", Base = "M4", Title = "AK-47",
	Icon = "https://cdn.sbox.game/org/rust/w_ak47/thumb/5778661eda70940b277d1b98e50415b9dce6f8a78d3aa911abf51c802e160717-rgba.png",
	ViewModel = "rust.v_ak47", ViewOffset = "-6,-7,-149", ViewAngles = "0,3,0", Sight = "AK47_ROOT_Bone 8,-3.07,145.5",
	Muzzle = "AK47_ROOT_Bone 72,-3.07,139.9", WorldModel = "rust.w_ak47", WorldOffset = "-0.9,3,0", WorldAngles = "0,100,-90", WorldScale = 0.42f };
ak.Sequences["deploy"] = "v_ak47u@deploy";
ak.Sequences["idle"] = "v_ak47u@idle";
ak.Sequences["fire"] = "v_ak47u@fire_1";
ak.Sequences["reload"] = "v_ak47u@reload";
ak.Sequences["aim"] = "v_ak47u@idle_ADS";
ak.Sequences["aimfire"] = "v_ak47u@fire_ADS";
ak.Sounds["fire"] = "rust.extragunshota";
ak.Sounds["reload"] = "drakefruit.rifle_reload";
ak.Stats["Damage"] = m4.Damage * 1.2f;
ak.Stats["RecoilPitchMax"] = m4.RecoilPitchMax * 1.6f;
ak.Stats["Range"] = 160 * 39.37f;
ak.Stats["ProjectileSpeed"] = 375 * 39.37f;
ak.Stats["FireRate"] = 60f / 450;
ak.Stats["ClipSize"] = 30;
ak.Stats["ReloadTime"] = 4.4f;
ak.Stats["WearRate"] = 0.5f;
ak.Stats["DeployTime"] = 1f;
DefineItem( ak );
```

To place a model from another game, set `ViewOffset` to minus the point of the model where the eye should be, then move
it until the weapon rests at the right of the screen: Rust's view models are made for an eye about 140 inches above
their origin, Legacy's for an eye at their origin. For `Sight`, take the bone that carries the weapon
(`Model.Load( path ).Bones` in the s&box console) and read the sights' height in the model: `Model.Load( path ).GetVertices()`
gives its points (on the AK-47, the front sight's tip is at x 69, y -3.07, z 145.5: the eye goes on that height, 61 inches
behind it, at 8,-3.07,145.5). Its
animation names are in `Model.Load( path ).AnimationNames`. What stays the base's: the body's pose in third person, the bullets and their
damage, unless `Stats` changes them (**Weapon numbers** above).
What a model of another game can't do here: wear the game's arms (it shows its own), take the base's mods (silencer,
sights), shrink with the view model's field of view, or stay out of walls. Custom items show in the admin menu's items,
under their own name and color.

**Skins.** A weapon or a tool in hand can wear your own picture. Each model wraps its texture by a fixed layout, so a
skin is a repaint of the base's texture, not any picture: the
[skins folder](https://github.com/rustlegacyio/rustlegacy-plugins/tree/main/skins) has the texture of every item you can
hold, two per item, first person (`Texture`) and the model the others see (`WorldTexture`).

1. Download the two textures of your base item and paint over them, keeping their size and where things are.
2. Upload both to Imgur or GitHub (see **Images**). Avoid Discord for skins: its image links expire.
3. Put the addresses in your item, or in the settings of [Skinner](#skinner), where players choose their skin:

```csharp
DefineItem( new PluginItem { Id = "myplugin_neon_m4", Base = "M4", Title = "Neon M4", Tint = "#ff40ff",
	Texture = "https://i.imgur.com/AbCd123.png", WorldTexture = "https://i.imgur.com/EfGh456.png" } );
```

An **animated skin** lists its frames, in order, separated by spaces, and `TextureFps` sets its speed. It plays in a
loop, the same on every model. A frame can come back in the list: it is downloaded once.

A GIF does not work as a skin by itself (it stays on its first frame on a weapon): split it into frames first
(ezgif.com's *Split* tool does it), keep 16 at most, and upload them as PNG or JPG. A long GIF does not fit in 16
frames: keep a short stretch of it and play it back and forth, there is no jump at the loop. A pattern that has no
shape of its own (liquid, fire, lightning, a galaxy) looks good without following the model's layout, and the same
frames then fit both models. This liquid metal M4 is 9 frames out of the first 1.3 seconds of a GIF, 512 × 512, played
1 → 9 → 2:

```csharp
var dir = "https://raw.githubusercontent.com/rustlegacyio/rustlegacy-plugins/main/skins/examples/liquid_metal/";
var frames = "";
foreach ( var n in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 8, 7, 6, 5, 4, 3, 2 } ) frames += dir + "0" + n + ".jpg ";
DefineItem( new PluginItem { Id = "myplugin_liquid_m4", Base = "M4", Title = "Liquid Metal M4", Tint = "#c8ccd4",
	Texture = frames, WorldTexture = frames, TextureFps = 6 } );
```

Limits, checked by every player's game: one image is 4096 pixels on a side and 8 megapixels at most (the biggest
template, the Bolt Action Rifle's, is 4096 × 2048). An animation has 16 frames at most and 4
megapixels in all (16 frames of 512 × 512, or 4 of 1024 × 1024), since every player keeps all of them in memory: a frame
smaller than the template works, it is only less sharp. Players download the images the first time they see the item
and see the plain item until then. If an image fails to load or breaks a limit, the item keeps its base's look and the
game's console says why (on your own game: test with **3. Test on your own computer**). The skin covers the weapon
itself, an M4's magazine included (the two tall panels at the bottom right of `m4.png`: leave them as they are to keep it
plain, or animate them their own way in each frame). The arms, the hands, and small separate parts (a flare's cap, a pipe
shotgun's shell) keep their texture.

### Custom mobs

`DefineMob` makes a mob out of a game species, and `SpawnMob` places it (or a game species: `SpawnMob( "Wolf", at )`):

```csharp
var alpha = new PluginMob { Name = "Alpha Wolf", Base = "Wolf", Health = 500, Damage = 35, Scale = 1.5f, Aggressive = "yes", Tint = "#141416" };
alpha.Loot.Add( new PluginMobLoot { Item = "Leather", Min = 15, Max = 20 } );
DefineMob( alpha );
var animal = SpawnMob( "Alpha Wolf", position );
```

| `PluginMob` | |
| --- | --- |
| `Name`, `Base` | Its name, and the game species it is made from: Chicken, Rabbit, Boar, Stag, Wolf, Bear, Mutant Wolf, Mutant Bear, Zombie, Fast Zombie, Slow Zombie |
| `Health`, `Damage` | 0: the base's |
| `Speed`, `Scale` | Multipliers, 1 = the base's |
| `Aggressive` | `"yes"` hunts players, `"no"` flees, empty: as its base |
| `Relentless` | `true`: it is always after the nearest player of its room, however far, and never gives up or flees (Horde's zombies). Held back for 6 s, it digs itself in and comes out nearer, where there is a way to them, never within 8 m. `false` by default |
| `Rises` | 🆕 It comes out of the ground where it appears, in a spray of earth: about 2 s, and it can be shot meanwhile |
| `ThrowDamage`, `ThrowRange` | 🆕 Over 0: the damage of the lump of flesh it throws at a player it cannot get to (up on a rock, locked in a room), from `ThrowRange` meters at most (25). That one goes through walls, and is slow enough to be dodged |
| `Spits` | 🆕 With `ThrowDamage`: it throws at any player in range, with a pause of a few seconds between two throws |
| `BlastDamage`, `BlastRadius` | 🆕 Over 0: it blows up when it reaches someone and when it dies. The damage in the middle, less further out, up to `BlastRadius` meters (4). Players, bots, mobs and vehicles only, never what players built |
| `HitsRunning` | 🆕 A zombie only: it hits without stopping, its legs still running. Without it, it stops 2 m away for each blow |
| `LeapRange` | 🆕 Over 0: it leaps at a target in sight, 4 m away to that many meters (12 at most), and lands where they stood |
| `Tint` | A colour on its skin, `"#rrggbb"` |
| `Loot` | What butchering it gives (`PluginMobLoot`: `Item`, `Min`, `Max`); empty: the base's |

It keeps its base's model and animations: the models of the s&box cloud have none of the Legacy animations, so a mob
cannot use one. Custom mobs are removed when the plugins restart (spawn them again in `OnLoaded` if you want them to
stay); game species spawned with `SpawnMob` stay like any animal.

### Human NPCs

`DefineBot` describes a human NPC, in `OnLoaded`; `SpawnBot` places one, `RemoveBot` takes it away:

```csharp
DefineBot( new PluginBot
{
	Name = "Gate Guard", Behavior = "guard", Health = 300,
	Kit = new() { ["Kevlar Helmet"] = 1, ["Kevlar Vest"] = 1, ["M4"] = 1, ["556 Ammo"] = 120 },
} );
var guard = SpawnBot( "Gate Guard", position, yaw: 90f );
```

| `PluginBot` | |
| --- | --- |
| `Name` | Shown above its head, on its bag ("Gate Guard's bag") and in death messages |
| `Base` | Its body: `"Survivor"` (empty too), `"Soldier"` or `"Pilot"` (below). Any other value: the NPC is not defined |
| `Kit` | Item (admin menu name or custom item id) → amount. It wears the best armor of each slot and holds the best gun it has ammo for; nothing else is added |
| `Health` | 0: 100; otherwise 1 to 10000. It heals back to it out of combat |
| `Behavior` | `"roam"` (empty too), `"guard"`, `"passive"` or `"fighter"` (below). Any other value: the NPC is not defined |
| `UseLabel` | The action in the use menu (E) when a player looks at it (`"Trade"`); choosing it calls `OnBotUse( player, bot )` (within reach, while it lives). Empty: none |
| `HideName` | No name above its head: a sign says who it is |
| `NoTorch` | Lights neither its torch nor the flashlight of its gun at night: a mannequin |
| `Pose`, `Holds` | For an NPC that stands there, `"passive"`: `crouch`, `walk`, `run` (on the spot), `aim` or `reload` (soldiers and pilots), `work` or `sleep` (survivors), and the item in its hand. Nobody can search a sleeping one |
| `Invulnerable` | Loses no health. A guard or a roamer still fights back when hit; a passive one does not react |
| `HoldFire` | Fights without ever firing: it aims, strafes and takes cover like the others. It still needs a gun in its kit (no ammo needed: its clip stays full, so it never flees for lack of ammo) |
| `Accuracy` | How well it aims, 0 to 1. Negative (the default): the server's bot accuracy and its weapon decide |
| `Range` | `"fighter"`: meters around its `Home` where it hunts (50) |
| `Team` | `"fighter"`: it leaves the fighters of the same team alone. Empty: it fights them all |

| Helper | |
| --- | --- |
| `SpawnBot( name, position, yaw )` | Places the NPC on the ground below `position`, facing `yaw`, with its kit only (a gun's clip is full). Its home is that spot. Null, and a warning, for an unknown name |
| `RemoveBot( bot )` | Removes it without a bag or a body |
| `SeatPlayer( player, car )` | Puts a player at the wheel of a stopped, empty car, wherever they are on the same map (`CanEnterVehicle` still decides). Works at once on a car you just spawned. `false`: not possible now (it moves, or lies on its side): try again later |
| `DriveBot( bot, car )` | Puts an NPC at the wheel of an empty car; a `null` car takes it out. `car.DriveTo( point, next, pace )` sends it there, slowing for the turn to `next` (`pace`: share of the top speed, 1), `car.StopDriving()` stops it. No fuel burnt. Remove the NPC with its car |
| `EquipBot( bot, kit )` | Replaces all it carries with a new kit (`Dictionary<string, int>`) |
| `DefineBotKit( name, weapon, armor, weight )` | Not an NPC: a kit for the island's own bots (`rl_bots`), so that a custom gun is met and taken. `weapon`: its shown name; `armor`: `"Cloth"`, `"Leather"`, `"Kevlar"` or empty; `weight`: its chance beside the game's kits (the M4's has 1, the MP5A4's 2, the Pipe Shotgun's 28), lower with few players. The bot carries the gun but fires its base |

![A Soldier and a Pilot](https://raw.githubusercontent.com/rustlegacyio/rustlegacy-plugins/main/.github/assets/npc_bodies.jpg)

`"Soldier"` and `"Pilot"` are the soldier of the December 2013 alpha, in its desert camo or in the pilot's black. They
have their own animations (aim, fire and reload with the gun they hold) and fall as a ragdoll. Armor in their kit
protects them but is not drawn on them. A Survivor wears its armor like a player.

| `Behavior` | What it does |
| --- | --- |
| `"roam"` | Wanders and fights any player it sees, and goes to check gunshots, like a survivor |
| `"guard"` | Stands on its home spot, facing its `yaw`. Fights a player who comes within 30 m of that spot, or who hits it; follows a fight 30 m from home at most, then walks back to its post |
| `"passive"` | Stands on its home spot like a guard and only fights back against whoever hits it; follows a fight 30 m from home at most, then walks back. Without a gun, it runs away |
| `"fighter"` | For arenas: hunts the players and the other fighters within `Range` of its home and never leaves it, never runs away, spares nobody. Set `bot.Home` to the centre of your arena after `SpawnBot`; `CanBotTarget` tells it which players to leave alone |

Your game can lead a `"fighter"`: `bot.GoTo = position` sends it somewhere (it still shoots who it sees on the way; `null`: it hunts again),
`bot.Rush = true` makes it go there without stopping to fight (a flag carrier), `bot.ShootAt( point )` fires one shot at a point
(`false` while it cannot: call it again), `bot.Field = zone` keeps it inside a zone (a solid wall only stops players; a mob has the same `Field`), and `HuntsMobs = true` in its `PluginBot` makes it fight zombies and animals.

NPCs of the same plugin back each other up: when a player hurts one, every guard or passive NPC of that plugin within
30 m of it fights that player as if hit too (an invulnerable passive one, like a trader, stays out of it). A guard or
a roamer without a gun runs from the players it would fight.

Survivors, wolves and bears leave NPCs alone, and NPCs never start a fight with them; either side fights back when hit.
NPCs do not talk: no taunts or whispers.

Killed, it drops its bag and body like a player. NPCs are not saved and are removed when the plugins restart: spawn
them again in `OnLoaded`. `rl_bot_clear` and the admin's removal of all hostile bots remove them too; they come back
when the plugins restart (the Outpost's also with `/outpost set`). They fight like the game's survivors. A custom weapon in an NPC's hands looks and shoots like
its base item (the NPC reads the base item's id).

### Turn a player into a zombie or an animal

```csharp
SetBody( player, "Fast Zombie" );                      // as the game's: 60 health, 10 m/s, 30 to 40 a blow
SetBody( player, "Bear", health: 400f, damage: 35f );  // a tougher one, 35 a blow
SetBody( player, "Boar", damage: 20f );                // a peaceful animal only attacks with a damage
SetBody( player, "" );                                 // themselves again
```

The creatures: `Zombie`, `Fast Zombie`, `Slow Zombie`, `Wolf`, `Bear`, `Boar`, `Stag`, `Chicken`, `Rabbit`, `Mutant Wolf`, `Mutant Bear`.

- They have its model and animations, its steps and cries, its health and its hitboxes (a zombie has a head, an animal has none).
  Armor does not protect them and they do not bleed. They see themselves in third person and have no name over them.
- Sprinting, they run at its speed, or at `speed` times a person's (`speed: 1.4f`). `SetMovement` waits until they are themselves again.
- **Left click** attacks the nearest player, bot or animal in front of them, at its pace and within 2 m. The host decides who is hit. It
  spares teammates of a room without friendly fire, and the game's mobs of their own kind, who leave them alone too.
- They hold, loot, craft, build and drive nothing, and they keep what they carry. With `hands: true` they can, and they attack with the body
  only when nothing is in their hands.
- Killed, the creature falls, not the person: call `SetBody` again in `OnPlayerRespawned` if they stay one.
- Their own health, maximum and speed come back with `""`, and when they change room, leave the server or the plugins restart. A crash of
  the server loses none of it.
- They still get hungry and cold. Whatever the animal, they need the room of a person to pass.

[Infection.cs](https://rustlegacy.io/plugins/Infection.cs) and [AnimalHunt.cs](https://rustlegacy.io/plugins/AnimalHunt.cs) are two games made with it.

### Vehicles

`DefineVehicle` makes a vehicle out of the game's Catamount (or another plugin's vehicle), in `OnLoaded`; `SpawnVehicle`
places one. Every vehicle a plugin defines is also parked along the road like the game's road cars: 3 by default (none in
Vanilla), the host sets how many in game settings > Vehicles (`rl_plugin_vehicles`). `WorldVehicles` changes how:

```csharp
DefineVehicle( new PluginVehicle { Name = "Rally", Base = "Catamount", TopSpeed = 35f, Tint = "#8a1408" } );
var car = SpawnVehicle( "Rally", position, yaw );
```

| Helper | Does |
| --- | --- |
| `DefineVehicle( vehicle )` | Add a car to the game: the console command `vehicle.spawn Rally` places it too |
| `SpawnVehicle( name, position, yaw, fuel )` | Place a car, yours or `"Catamount"`, facing `yaw` (degrees, 0 = +X), with `fuel` items in its tank (full without it). Returns its `Vehicle`, null for an unknown name (with a warning in the console) |
| `Vehicles` | Every car in the world, the game's and the plugins' |
| `RemoveVehicle( vehicle )` | Remove a car, any car, without a wreck. Everyone in it gets out first |
| `WorldVehicles( spawn )` | How your vehicle is kept in the world (`PluginWorldVehicle`, below) instead of the default (3 along the road, damaged, a little fuel, back after `rl_vehicle_respawn`): placed at the start, a lost one back after its delay. `Count` is only a default: the host's count in game settings > Vehicles wins, 0 included. A new call for the same `Vehicle` replaces its entry, `Count = 0` keeps none unless the host sets a count. When the plugin stops, the ones already out stay and no more come. Without an entry, none in Vanilla; with one, Vanilla does not stop them: decide with `IsVanilla`. A vehicle whose `Category` is "Boat" is only placed by its entry |
| `IsVanilla` | `true` when the server started from Vanilla 2015, `false` from Legacy+ or Modded |

| `PluginVehicle` | |
| --- | --- |
| `Name`, `Base` | Its name (64 characters at most), and the car it is made from: `"Catamount"` (also when empty), or a car of a plugin that loaded before this one (plugins load in file name order). Any other base: a warning in the console and the car is not defined |
| `Model` | Its body: a model package of the s&box cloud (see **Models and sounds from the s&box cloud**) or a model path of the game; empty: the base's. Until the package is downloaded, the car shows the Catamount's body. Its collision is the model's bounding box, and the Catamount's wheels, seat and lights are moved in proportion to it. Pick a model facing +X, about the size of a car: each side of that box is kept between a quarter and four times the Catamount's. A model that does not load leaves the Catamount's body, with a warning in the console |
| `Tint` | A colour on its body, `"#rrggbb"`. The Catamount's black body is repainted all in it (its stripes go); it shows brighter than its code (the Rally's `#8a1408` is orange). Over a `Skin` it is multiplied onto the skin instead. Its lights, plate, door handles and exhausts keep their own look |
| `Paint` | A plain colour or a material per material of its body, for a cloud model shipped without textures (it shows all grey): `"part3=#5b6338;part4=materials/my_addon/body.vmat"`, each material by its file name without `.vmat`, any case. A colour keeps the material's other textures and its shine; a `.vmat` path (a material of the plugin's addon, listed in its `Resources`) replaces it, its textures laid on the model's own UVs (the Rust Minicopter addon). A name its model does not have is ignored |
| `Skin` | A skin of the game for the Catamount's body: `"rust"` or `"flames"`, any case. Empty: the base's. A name the game does not know: no skin, the black paint (not the base's skin). A cloud `Model` keeps its own look. The car still goes grey as it is damaged, and its wreck looks like every other |
| `Icon` | Its picture on its tiles in the admin menu (World tab, VEHICLES): an image address (see **Images**) or a picture among the files of the plugin's addon (`ui/my_addon/icon.png`, 64×64, listed in its `Resources`). Empty: the base's; a car made from the Catamount without one shows a `?` |
| `MapIcon` | Its icon on the admin map and the minimap: a Material icon (`local_shipping`) or an image like `Icon`. Empty: the base's, else its kind's (car, motorbike, helicopter, boat) |
| `Health` | 0: the base's (Catamount 800) |
| `TopSpeed` | The engine's top speed setting, m/s (Catamount 28: about 88 km/h reached on the flat), 1 to 150. On its wheels a vehicle never goes past 95 % of it, downhill included (Catamount 96 km/h) |
| `Mass` | kg (Catamount 1500), 100 to 20000 |
| `Acceleration` | The engine's pull at every speed, its top speed unchanged (Catamount 3.5), 0.1 to 10. The pull grows with the square of `TopSpeed`: a vehicle much slower than the Catamount barely climbs (give it fewer `Gears`, or more pull) |
| `Gears` | 1 to 8, 0: the base's (Catamount 5). Fewer gears launch harder for the same top speed: one gear pulls three times a five-speed's first gear (the Motorbike: 1 gear, `Acceleration` 3) |
| `Boost`, `BoostFuel` | While the driver holds Shift with the throttle forward: the engine's pull times `Boost`, 1 (none) to 3 (Catamount 1.5), fading out between 85 % of `TopSpeed` and `TopSpeed`: it launches harder and tops out about 8 % faster, whatever the vehicle (Catamount 88 to 95 km/h). Over 1.5 it raises the top speed too, by 20 % at 2 (115 km/h). And the fuel burnt at full throttle times `BoostFuel`, 1 to 10 (Catamount 2). Flames and smoke come out of its `Exhausts`. 0: the base's |
| `Jump` | Metres per second upwards, 1 to 15 (a car at `AirGravityScale` 1 rises 1.8 m with 6): **Space** makes it jump, once more within 1.5 s in the air, and the handbrake moves to **Ctrl**. In the air, W and S tip the nose, A and D turn it, with Ctrl they roll the car. Its boost is then a rocket: it needs no throttle and pushes along the nose in the air too, so a car flies with its nose up. `Vehicle.Jump()` makes a bot's car jump. 0: the base's (none) |
| `AirGravityScale` | Gravity in the air, 1 to 5 (Catamount 1.75). 0: the base's |
| `MaxTurn`, `MinTurn` | Steering angle in degrees at low and at top speed (Catamount 15 and 10), 1 to 60 |
| `EngineSound` | A sound name of the game (Catamount `"car_engine"`) or an addon's `.sound`, its pitch following the speed; several separated by `;` (idle first, top revs last) are layers crossfaded by the speed (the Rust motorbike's); an unknown name or `"none"` is silent |
| `StartSound`, `SkidSound`, `ImpactSound` | Sounds of the game played when the driver gets in (Catamount `"car_start"`; a rotor: when its engine starts), while it slides sideways on its drive wheels (`"car_skid"`) and on a crash (`"car_impact"`, also quieter on a knock that does no damage); `"none"`: silent. Empty: the base's |
| `StopSound` | Played once as the engine stops (the driver gets out; a rotor: its engine off). Empty: none |
| `EngineLoops` | More loops while the engine runs, `"key=volume;key=volume"` (the minicopter's engine and rattle under its rotor): a rotor's grow as it spins up. Empty: none |
| `RepairItem`, `RepairAmount` | The item that repairs it (players hold E next to it), by its title (Catamount `"Metal Fragments"`), and how many of it repair it from 0 to full (Catamount 50), 1 to 10000. A game item only: a plugin's custom item (`DefineItem`) is not found. A title that is no item: it cannot be repaired |
| `Category` | Its family in the admin menu, where tiles are grouped by family (`"Bike"`, `"Helicopter"`, `"Boat"`...); empty: `"Car"` |
| `Driver`, `Exit`, `Eyes`, `CenterOfMass` | Points of the model, `new VehiclePoint( forward, left, up )` in inches: where the driver's pelvis sits, where they get out (on one side: the same point on the other side when it is blocked, then the roof, behind, in front; players walk through each other, so places may share one; never through a wall or a base's window, and nowhere checked fits: "No room to get out"), their eyes, the centre of mass. Empty: the base's, moved with a cloud body |
| `Seats` | Passenger places, up to 8: `new VehicleSeat { Position = ..., Exit = ... }`. "Enter" seats a player in the first free place (the wheel first), Ctrl and a number key switch places (Ctrl+1 is the wheel), once a second at most. Getting in needs the car under 5 km/h (and a `"Rotor"` vehicle on the ground) and a sound leg; getting out above 15 km/h hurts like a fall (bleeding above 25, injured leg above 35, death at 80 km/h). The Catamount has 3, so a car made from it has them unless it gives its own, or `NoSeats = true` for none. A place can be `Armed = true`: its rider holds and fires their own items (the number keys draw them). Their shots, and their view in first person, start from `Eyes` (default 25.7 in above `Position`), looking up to 110° left and right of the vehicle's front, 80° up and 60° down. `Exposed = true`: bullets, blows, arrows and blasts hit the rider, as on an open seat, instead of the vehicle (any other place hands them to the vehicle) |
| `Colliders` | Its collision, for a model that has none (most `rust.*` cloud vehicles): up to 16 `new VehicleCollider { Shape = "box", Center = ..., Size = ... }` or `{ Shape = "capsule", A = ..., B = ..., Radius = ... }`. A vehicle with colliders is not fitted to its model's box: give its points too. It has none of the Catamount's windows, and blows up into its own body, collided by these shapes, without loose wheels |
| `Storages` | Boxes opened from outside, up to 4: `new VehicleStorage { Name = "Trunk", Slots = 6, Open = ..., Accepts = ... }` (1 to 36 slots, `Accepts`: item titles it takes, empty for anything). A circle sits at `Open` (put it on the body's surface, slightly out): aimed at, E gives "Open Trunk", with a sound heard around; hidden while the vehicle moves (over 5 km/h) or flies, like "Enter". Saved with the world, dropped in a bag when it blows up. The Catamount has a 12-slot "Trunk" (`NoStorages = true`: no box at all) |
| `FuelSlots`, `FuelItem`, `FuelIdle`, `FuelFull` | Fuel: its tank's slots (0: the base's, -1: no tank; a slot takes 50 at most), the item it burns (empty: `"Low Grade Fuel"`), items per second with the engine on at idle and at full throttle. Its tank opens with "Open Fuel" at its circle, `FuelOpen` (the cap; empty: `Exit`); empty, the engine does not pull. The HUD shows a FUEL gauge. The Catamount has a 1-slot Low Grade Fuel tank (1/300 per second idling, 1/30 at full throttle), so a car made from it burns fuel too. The server's `rl_vehicle_fuel 0` turns fuel off for every vehicle. `FuelSlots = -1`: no tank, even on the Catamount |
| `FuelOpen` | Where its fuel cap is, like `Open` of a box (empty: the base's, else `Exit`) |
| `Enter` | Where its "Enter" circle sits, a point of the model like `Driver` (empty: the base's, else the middle of the vehicle) |
| `Movement` | How it moves: empty, on its wheels like the Catamount; `"Bike"`, two wheels in line, kept upright and leaned into turns (the more it steers and the faster, up to 72° in theory); `"Rotor"`, flies on a rotor with the minicopter of Rust's forces (scaled to its `Mass`): forward and back raise and lower the throttle (crouch: down), left and right turn it, the mouse tips its nose and rolls it (free look, Alt, turns the camera instead); it starts 5 s after the pilot's first throttle up, rises to 175 m above the ground, and keeps running 1 s after the pilot gets out, then falls. On the ground, engine running, crouch held: forward and back roll it on its wheels and left and right steer the front one (Rust's taxi mode, up to 8 m/s). Without a `Category` its family is `"Helicopter"` |
| `Wheels`, `WheelRadius`, `SuspensionRange`, `SpringFront`, `SpringRear`, `SuspensionDamper` | Its wheels, up to 8: `new VehicleWheel { Position = ..., Steer = true, Drive = true, Front = true }` (the point is the wheel's centre), their radius and suspension travel in metres, the springs (N/m, per wheel) and damper. Empty: the base's, springs and damper scaled to the `Mass` |
| `Parts` | Bones of its model that move, up to 16: `new VehiclePart { Bone = "Wheel_Front", Kind = "wheel" }` rolls with the speed, `Kind = "steer"` turns with the steering, `Kind = "rotor"` spins with the engine (10 turns a second at full speed), `Kind = "stick"` tilts up to 15° as the vehicle pitches and rolls (a flight stick); `Axis` the axis it turns about through the bone, in the model's frame like the points (default (0, 1, 0) for a wheel, (0, 0, 1) for a steer or a rotor; tilt it along the fork for a raked handlebar). A steer takes the bones under it along (fork, front wheel). With any, the model's wheels are shown and the Catamount's are not |
| `DriverPose` | `"sit"` (a car seat, default) or `"ride"` (astride, hands forward, for a bike) |
| `Limbs` | Where the driver puts their hands and feet: `new VehicleLimbs { LeftHand = ..., RightHand = ..., LeftHandBone = "SteeringColumn", RightHandBone = "SteeringColumn", Grip = new VehiclePoint( 0f, -1f, 0f ), LeftFoot = ..., RightFoot = ..., LeftFootBone = ..., RightFootBone = ..., Lean = 25f, WheelTurn = 45f }`, points of the model like `Driver`: for a hand, the middle of what it holds (the fist closes round it), for a foot the ankle. A point with a bone follows that bone as it moves (a handlebar that steers, a `"stick"`, a pedal made a `"steer"` part). `Grip`: the way the left hand's grip runs toward its thumb, the right hand's mirrored: `(0, -1, 0)` across like handlebar grips, empty upright (a stick, a steering wheel's rim at 9 and 3). `Lean`: the torso forward in degrees (-30 to 60, 0: the pose's). `WheelTurn`: the hands turn by that many degrees around their midpoint at full lock, like on a steering wheel (a car seat's driver: 45 by default). An empty point keeps the pose's hand or foot; a seated passenger with no hands of their own rests their fists on their thighs. A passenger place takes its own: `new VehicleSeat { ..., Limbs = ... }` (an armed place: its feet only) |
| `Headlights` | Its headlights, up to 8 points, lit while someone drives (F switches them); not given: the base's (the Catamount's two); an empty list (`new List<VehiclePoint>()`): none |
| `Exhausts` | Its exhaust pipes, up to 4 points, where the boost's flames come out; empty: the base's (the Catamount's four, the tips of its twin pipes under the rear bumper), moved with a cloud body. The Motorbike has one, at its muffler |
| `Engine` | Where it smokes once below half health and sparks when nearly destroyed, like the Catamount's bonnet; empty: the base's, else 28 in behind and 14 in above its headlights, none without headlights (give it to a vehicle without lamps). A cloud body also wears to the Catamount's dusty, burnt grey as it loses health, and so does its wreck: its opaque materials are drawn with the game's Legacy shader |
| `CameraBack`, `CameraUp` | The chase camera, metres behind and above its centre (Catamount 6 and 2.5), 1 to 20 and 0.01 to 10 (0 keeps the base's) |
| `DriverExposed` | The driver takes their own bullets, blows, arrows and blasts, like an `Exposed` place (a car's driver hands them to the car) |
| `Protection` | The hull's protection, 6 values in this order: generic, bullet, melee, explosion, radiation, cold, each 0 to 200: the damage is multiplied by 1 − value / 200 (190: a twentieth, 200: none). Arrows count as melee. Crashes ignore it. Empty: the base's (Catamount 40, 50, 25, 0, 200, 200) |

| `PluginWorldVehicle` | |
| --- | --- |
| `Vehicle` | The vehicle's name (yours, another plugin's, or `"Catamount"`) |
| `Count` | How many to keep, 0 to 50, when the host has not set a count |
| `Place` | `"road"` (beside the road, like the road cars) or `"open"` (anywhere on flat open terrain, away from players, buildings and other vehicles) |
| `RespawnMinutes` | A lost one (blown up, drowned, removed) comes back after this many minutes, 1 to 240 (default 30) |
| `MinHealth`, `MaxHealth` | Share of its health it starts with, drawn between the two (default 0.2 to 0.6) |
| `MinFuel`, `MaxFuel` | Fuel items put in its tank, drawn between the two |

0 or empty keeps the base's value, and a value out of range is brought back in range: a car stays drivable whatever the
numbers. On a `Vehicle`: `Name`, `Health`, `MaxHealth`, `Driver` (a `RustPlayer`, null when empty), `Occupants` (the
driver then the passengers), `WorldPosition`, `Fuel` (items in its tank, -1 without fuel), `Storages` and `FuelTank` (its
boxes, item containers), `Eject( player )` (one gets out), `EjectAll()` (everyone does).

The trunk and the fuel of one car, any car, the game's Catamounts included:

| On a `Vehicle` | Does |
| --- | --- |
| `FreeFuel = true` | It never burns fuel: no gauge, the tank is closed, what it holds stays |
| `Held = true` | The engine does not pull, and the driver is told nothing: cars on a grid before GO. `false` lets them go |
| `NoBoost = true` | Shift does nothing: no boost, or an empty gauge. `Boosting` tells when the driver uses it |
| `SetFuel( amount )`, `AddFuel( amount )` | Exactly that much in its tank, or that much more, up to a full one (`FuelCapacity`) |
| `Storages[0].Locked = true`, `FuelTank.Locked = true` | Nobody can open that box, its items stay inside (`FuelTank` is null on a vehicle without a tank) |
| `Storages[0].Resize( slots )`, `FuelTank.Resize( slots )` | Another number of slots, 1 to 36 for a box, 1 to 6 for a tank. `false`, and nothing changes, when its items do not fit |

They are saved with the car and stay when the plugin goes. Every new car with endless fuel and no trunk:

```csharp
public override void OnVehicleSpawned( Vehicle vehicle )
{
	vehicle.FreeFuel = true;
	foreach ( var box in vehicle.Storages ) box.Locked = true;
}
```

For the cars already out, run the same lines on `Vehicles` from a command.

A two-seat buggy with a trunk and fuel, kept at three in the open:

```csharp
DefineVehicle( new PluginVehicle
{
	Name = "Buggy", Category = "Buggy", TopSpeed = 50f,
	Seats = new() { new VehicleSeat { Position = new( -3f, -18.5f, 23.5f ), Exit = new( 0f, -46.5f, 4f ) } },
	Storages = new() { new VehicleStorage { Name = "Trunk", Slots = 6, Open = new( -110f, 0f, 30f ) } },
	FuelSlots = 1, FuelIdle = 0.01f, FuelFull = 0.05f,
} );
WorldVehicles( new PluginWorldVehicle { Vehicle = "Buggy", Count = 3, Place = "open", MinFuel = 5, MaxFuel = 20 } );
```

Cars stay when the plugins restart and are saved with the world. Each car carries its whole definition: if the plugin is
removed, the cars already out keep their model, color and speed, and only new ones can no longer be spawned.

### Recipes, loot and weather

**Stack sizes.** `SetStackSize( "Wood", 1000 )` in `OnLoaded` changes how many of a game item one slot holds, for everyone, from 1 to
1,000,000. The game's size is back when the plugin is turned off. A stack that is bigger than the new size stays as it is in its slot
and in the save: nothing can be added to it, and a quick move (Shift + click, Take All) splits it. Weapons, tools, armor and items with uses
cannot stack: each has its own rounds, wear or accessories. A custom item keeps its own size, `Stats["MaxStack"]`.

```csharp
// every resource in stacks ten times the game's
foreach ( var item in ItemDatabase.Items )
	if ( item.Kind == ItemKind.Resource ) SetStackSize( item.Title, item.MaxStack * 10 );
```

**Recipes.** `DefineRecipe( new PluginRecipe { ... } )` in `OnLoaded` adds a recipe or replaces one:

| `PluginRecipe` | |
| --- | --- |
| `Result` | What it makes: a game item ("M4") or one of your custom items by its id. A game item that already has a recipe gets yours instead, and the players who knew it still do |
| `Amount` | How many one craft makes (1) |
| `Ingredients` | Item name → amount (`recipe.Ingredients["Wood"] = 50;`). A custom item as an ingredient takes only that custom item; a game item takes any of its stacks |
| `Duration` | Seconds (0: the replaced recipe's, or 1) |
| `Workbench` | Only near a workbench |
| `KnownByDefault` | Every player knows it, without a blueprint |

`RecipeOf( "9mm Pistol" )` gives the recipe as it is now, to change and define again (Survival doubles every ingredient),
`RemoveRecipe( "Pipe Shotgun" )` stops an item from being crafted, `Teach( player, "M4" )` teaches a recipe as a blueprint
would. When the plugins restart their recipes are forgotten and the game's come back: define yours in `OnLoaded`. Players
see them in their crafting window at once.

**Loot.** `OnLootSpawned` gets the table's name, the box's position and what was drawn, which you change. The tables you
meet are the game's own: `junkspawnlist`, `ammospawnlist`, `medicalspawnlist`, `weaponspawnlist`... (crates and barrels
of the world), `airdrop` (supply drops), `ailootlist` (zombies and mutants), `blueprintspawnlist` (bots' stashes);
`Puts( table )` in the hook shows them as they come. An item name the game does not know is skipped with a warning.

```csharp
public override void OnLootSpawned( string table, Vector3 position, List<LootDrop> drops )
{
	if ( table == "airdrop" ) drops.Add( new LootDrop { Item = "golden_m4", Amount = 1 } );   // a custom item
}
```

**Weather and time.** `Weather` is `"clear"`, `"rain"` or `"storm"` for the whole island, `SetWeather( "storm", true )`
changes it (`true`: at once, without the 2 minute fade). `Hour` is Legacy's time of day (0 to 24), `SetHour( 21.5f )`
changes it. `CanChangeWeather` keeps a weather: ClearSky refuses everything but `"clear"`.

### Archipelago rooms

[Archipelago](https://archipelago.gg) mixes the items of several games, played by several people, into one shared game. The
game speaks its protocol and hands your plugin the result: a world plays one slot of a room, and the host alone is connected.
You also need an Archipelago world (an `.apworld`, in Python) that says what your items and checks are.

| Helper | Does |
| --- | --- |
| `ApConnect( address, slot, password )` | Join a room: `"archipelago.gg:12345"`, the slot's name, `""` without a password. One plugin at a time, until it stops. On your own computer, s&box only reaches ports 80, 443, 8080 and 8443 |
| `ApDisconnect()`, `ApOnline` | Leave it; whether the room is there now |
| `ApSlotData<T>()` | What your Archipelago world put in `slot_data`, read into a class of your file. `null` before `OnApConnected` |
| `ApCheck( locations, by )` | Send checks, by id (`List<long>`). Nothing goes out while offline: save yours, and send them again in `OnApConnected` until `OnApChecked` names them |
| `ApGoal()` | This slot won. Offline, the same: say it again at the next connection |
| `ApSay( text )` | Talk in the room. A line that starts with `!` is a command of the server: `!hint Furnace`, `!missing` |

| Hook | When |
| --- | --- |
| `void OnApConnected( ApRoom room )` | The room let you in, after each lost connection too. `room.Seed`, `room.Slot` and `room.Checked`, the checks it already has |
| `void OnApRefused( string reason )` | Wrong slot, password, version or address: the game does not try again |
| `void OnApItems( int index, List<ApItem> items )` | Items for you: `Id`, `Name`, `From` (who found it). **The server sends the whole list again at each connection**, with `index` 0: save how many you gave, and skip those |
| `void OnApChecked( List<long> locations )` | The room has these checks now |
| `void OnApMessage( string text )` | A line about your slot, or something someone said, in color and ready for `Broadcast`. A check sent with `by` names that player instead of the slot |
| `void OnApDisconnected()` | The room is gone, or did not answer the first time. The game keeps trying, every minute at most: let people play on |

### Player rules and server settings

A player's vitals can be read and changed: `player.Health`, `player.Calories`, `player.Radiation`, `player.Bleeding`
(health lost every 8 s), `player.Poison`, `player.Temperature` (1 warm by a fire, -1 in the cold of the night, 0 by
day). Survival wakes players up with half their health:

```csharp
public override void OnPlayerRespawned( RustPlayer player ) => player.Health = player.MaxHealth * 0.5f;
```

**Maximum health and calories, per player.** `SetMaxHealth( player, 200 )` and `SetMaxCalories( player, 5000 )` change
one player's maximums (Legacy: 100 and 3000), read back with `player.MaxHealth` and `player.MaxCalories`. Their health
bar follows, and the health above a lowered maximum comes down to it. Only the server sets them, so levels, classes or
VIP perks are safe from cheaters. They are not saved and go back to 100 and 3000 when the plugins restart: keep your
players' levels in your data and set the maximums again in `OnLoaded` (for the players online) and
`OnPlayerConnected`. Survival does exactly that.

**Metabolism, for the whole server.** `Metabolism` holds multipliers of the game's metabolism, 1 by default (Legacy):

| Value | Multiplies |
| --- | --- |
| `Metabolism.HungerRate` | Calories burned standing, walking and running |
| `Metabolism.ColdRate` | Calories burned in the cold |
| `Metabolism.RadiationRate` | Damage of radiation above 500 rads (not how fast it goes down) |
| `Metabolism.RegenRate` | Health regeneration, and the calories it costs |
| `Metabolism.StarvingDamage`, `Metabolism.BleedDamage`, `Metabolism.PoisonDamage` | Damage of hunger, bleeding and poison |
| `Metabolism.ColdDamagePerMinute` | Not a multiplier, 0 by default: health lost a minute in the cold of the night. In Legacy the cold only burns calories |

They go back to their defaults when the plugins restart: set them in `OnLoaded`. If two plugins set the same value, the
last one wins.

**Server settings.** `SetSetting( "rl_gather_rate", 0.5f )` changes a server setting as the host would in the console,
and `GetSetting( "rl_pvp" )` reads one (1 or 0 for on and off). Every setting of the game settings can be changed
(gathering, crafting, day and night, loot, mobs, bots, cars, decay, PvP...) except the admin menu ones, which are
refused with a warning. When the plugins stop (plugin removed, file changed, server stopped, even a crash), the
setting goes back to the value it had before, unless the host typed another value in the meantime: the host's value
stays.

### Models and sounds from the s&box cloud

Every public model and sound on [sbox.game](https://sbox.game) can be used by a plugin through its package name
(`facepunch.present_box`, `igrotronika.coin1`...). The server mounts it and the players download it when they join,
as s&box does for maps. Packages only bring content: models, materials, sounds, never code. A package of any other type
(a library, an addon, a game) is refused with a warning in the server console: its code would run on every player's PC.

| Helper | Does |
| --- | --- |
| `UsePackage( "org.package" )` | Mount a package on the server now (call it in `OnLoaded`), so players get it while they join |
| `SetLight( placed, "#66ccff", meters, strength )` | Lights a placed object or a prop of your plugin for everyone (1 to 30 m), as bright as a fire; a prop can be brighter with `strength` (up to 20, 1 by default; from 10 it is a floodlight, that lights as far as its meters); `""` puts it out (a custom item gets back its own `Light`). Not saved |
| `SpawnProp( asset, position, yaw, solid, pitch, roll )` | Place an object: `asset` is a model package, a [model of the game](#models-of-the-game) or a `mount://` path (below). It appears on every player's screen as soon as the model is loaded, with a collision if `solid`: the model's own, or a box around it when it has none. `pitch` and `roll` (optional) tilt it, in degrees: `pitch: -15f` raises by 15° the side `yaw` points to. It is removed when the plugins restart and is not saved with the world: keep its positions in your data. Returns its `GameObject` |
| `RemoveProp( prop )` | Remove an object this plugin placed |
| `PlaySound( asset, position, meters )` | Play a sound for every player: a sound of the game by its name (below), a sound package, a `.sound` path of the game or a `mount://` `.wav.vsnd` (below). `meters` (optional, 40): how far a sound of the game is heard, up to 4,000 |
| `PlaySound( player, asset )` | Play it to one player only: cards in their window, a refusal |
| `Sparkle( player.GameObject )` | The Uber tools' stars around a player or a bot for half a second, for everyone in the same room: a level gained |

#### Props, signs and texts in the world

These work on the props of `SpawnProp` that your own plugin placed:

| Helper | Does |
| --- | --- |
| `SpawnText( position, text, "#ffffff", size, meters )` | A text in the world that always faces the reader: a leaderboard, a price, a warning. `size` is the height of a line in centimeters (20), `meters` from how far it shows (30). `\n` starts a new line. Returns its `GameObject`: `SetPropText` changes it, `RemoveProp` removes it |
| `SetPropText( prop, text, color, size, height, meters )` | A text over a prop, `height` meters above its foot (1.5); `""` removes it |
| `SetPropSign( prop, sign )`, `SpawnSign( position, sign, yaw )` | A `PluginSign` on a prop, or alone at a point: an icon and a name on a dark plate. `null` removes it. See below |
| `SpawnBoard( position, yaw, board )`, `SetBoard( prop, board )` | A `PluginBoard`: a ranking or a list of matches in up to four columns, the middle of its bottom edge at `position`. It faces `yaw` and is the same for everybody. `null` removes it. See below |
| `SetPropItem( prop, item )` | A `PluginFloat`: an item that floats over a prop, or alone over a `SpawnSign`. `null` removes it. See below |
| `SetPropUse( prop, "Open" )` | An action on the E key, for a solid prop or an item that floats alone: your plugin gets `OnPropUse`. `""`: none |
| `SetPropLook( prop, "#ff8800", scale )` | Its tint and its size (0.05 to 20) |
| `SetPropHealth( prop, 200 )`, `PropHealth( prop )` | Let bullets, blows and explosions damage a solid prop (`OnPropDamaged`); at 0 it goes away. 0 makes it unbreakable again |
| `SetPropFor( prop, player )` | There for one player only: the others do not see its model, walk and shoot through it. `null`: for everyone again |
| `MoveProp( prop, position, yaw, seconds, spin, pitch, roll )` | Move it smoothly for everyone: a gate, a lift, a falling meteor. `spin` (optional): it tumbles by that many degrees a second on the way. `pitch` and `roll` (optional): how it is tilted once there, as for `SpawnProp`; give them again to a tilted prop, or it lies flat |
| `SetPropFire( prop, meters, clings, volume )` | Set it on fire for everyone: flames that wide (0.3 to 20), smoke, sparks and their sound, and a trail behind it while it moves. 0 puts it out. It burns nobody: that is up to your plugin. Add `SetLight` for its glow. `clings` (optional, `true`), for a solid prop on the ground: small fires all over it and on the ground around, embers and burnt ground. `volume` (optional, 0 to 1): how loud it is |
| `SetPropSmoke( prop, meters )` | Real volumetric smoke that hangs around it, that wide (2 to 60): the sun and its `SetLight` shine through. 0: it clears in ten seconds |
| `SetPropSound( prop, "plugin_machine_loop", meters )` | A sound that follows it and repeats, heard up to `meters` away (5 to 4,000); `""` stops it |
| `AttachProp( prop, player, "back", offset )` | Hang it on a player for everyone to see: `"back"`, `"head"` or `"hand"`, with an `offset` in centimeters (forward, left, up). `null` in place of the player drops it where it is: do it in `OnPlayerDeath` |
| `SetDisguise( player, "models/legacy/barrelred/barrelred.vmdl", scale, color )` | A model in place of the player's body, for everyone: a barrel, a crate, anything `SpawnProp` takes. They see themselves in third person, have no name over them, and the model only turns while they walk. Shots still hit the body hidden inside, so pick a model about their size. `""` gives the body back; so do a death and a plugin restart |
| `SetThirdPerson( player, true )` | Keep a player in third person (the view key does nothing), `false` gives them back to the server's rule |
| `SetBody( player, "Fast Zombie", health, damage, hands, speed )` | Turn a player into a zombie or an animal, see [its own section](#turn-a-player-into-a-zombie-or-an-animal). `""` gives them their body back |
| `BodyOf( player )` | The creature they are (`"Wolf"`), `""` in their own body. Still the creature in `OnPlayerDeath` |

```csharp
// a crate that costs a Supply Signal to open
var crate = SpawnProp( "models/legacy/lootsack/lootsack.vmdl", position );
SetPropUse( crate, "Open" );
SetPropSign( crate, new PluginSign { Text = "Mystery bag", Note = "1 Supply Signal", Icon = "redeem", Color = "#ffcc00" } );
```

A board of 6 by 3 meters, its lines 16 centimeters tall. The cells of a row are cut at `|`: the first one on the left, the others on the right.
What does not fit is cut. `SetBoard` with the same content sends nothing, so a timer may call it every few seconds:

```csharp
var board = SpawnBoard( position, yaw, new PluginBoard
{
	Title = "Arena", Icon = "emoji_events", Color = "#ff5a4d", Width = 6f, Height = 3f, Size = 16f, Meters = 60f,
	Columns = new List<PluginBoardColumn>
	{
		new PluginBoardColumn { Title = "Top 3", Rows = new List<string> { "1. Alice | 24 wins", "2. Bob | 19 wins", "3. Carol | 12 wins" } },
		new PluginBoardColumn { Title = "Now playing", Rows = new List<string> { "Free for all | 4/8" } },
	},
} );
```

A ramp to drive up, then a ball to push around:

```csharp
// a pallet raised by 15° on its +X side, its other end in the ground: cars climb it toward +X
var ramp = SpawnProp( "models/legacy/longpallet/longpallet.vmdl", position, 0f, true, -15f );

var ball = SpawnBall( "models/plugins/ball.vmdl", center, 20f, 0.6f );
SetBall( ball, center, new Vector3( 0f, 0f, 8f ) );   // back to the center, thrown up at 8 m/s
if ( BallVelocity( ball ).Length < 0.5f ) Broadcast( "The ball stopped" );
```

| Helper | Does |
| --- | --- |
| `SpawnBall( asset, position, kg, bounce )` | A ball that players, cars, bullets, blows and explosions push. `asset` is any model of `SpawnProp` whose origin is in its middle: it rolls as a sphere of the model's size (`SetPropLook` makes it bigger). `kg` (20): 1 to 200, the lighter the further it flies; `bounce` (0.6): 0 to 1. The server moves it and the players see it roll smoothly. The other prop helpers work on it, except `MoveProp`. `RemoveProp` removes it |
| `ball.WorldPosition`, `BallVelocity( ball )` | Where it is, and its speed in meters per second on each axis (`.Length`: the speed alone). Read them in a timer: `Every( 0.1f, ... )` to see it cross a line |
| `SetBall( ball, position, velocity )` | Put it there, stopped, or thrown at `velocity` (optional, meters per second). It comes back by itself to the last place you gave it if it falls off the map |

| `PluginSign` | |
| --- | --- |
| `Text`, `Note` | The name, and a smaller line under it |
| `Icon`, `Color` | Its icon, and the color of the icon and of the line under the plate |
| `IconSize` | Height of the icon next to the letters: `1` (default) as tall as they are, up to `4` |
| `Style` | `plate` (default), or `text`: outlined letters in that color, without a plate |
| `Place` | `above` (default): just over the model, turned to each player. `front`: fixed on its front; `Yaw` turns it to another side |
| `Raise`, `Right`, `Forward` | Meters higher, to its right and out from its front; negative for the other way |
| `Opacity`, `Glow` | Of the dark plate (1), and of a halo in its color (0), from 0 to 1 |
| `Person` | `SpawnSign` at the feet of an NPC: `true` puts it over their head, or in front of their legs |
| `Size`, `Meters` | Height of the letters in centimeters (15), and from how far it shows (25) |

```csharp
SetPropItem( crate, new PluginFloat { Item = "Supply Signal", Size = 40f } );
```

| `PluginFloat` | |
| --- | --- |
| `Item` | Admin menu name or custom item id |
| `Style` | `turn` (default): the real item, turning. `still`: the real item, facing the front. `icon`: its icon, facing each player. Wood, ammo, clothes and other items without a 3D model always show their icon |
| `Size` | Its longest side in centimeters (50) |
| `Raise`, `Right`, `Forward` | Meters, as for a sign |
| `Speed` | Degrees a second (60) |

Game sounds made for plugins, which need no download:

| Sounds | For |
| --- | --- |
| `plugin_win`, `plugin_lose`, `plugin_level`, `plugin_streak_1` to `plugin_streak_3`, `plugin_cheer` | A win, a loss, a new level, a kill streak, a crowd that claps |
| `plugin_start`, `plugin_alarm`, `plugin_siren`, `plugin_horn`, `plugin_whistle`, `plugin_bell`, `plugin_gong` | A game that starts, a warning: a civil defense siren, a foghorn, a referee's whistle, a ring bell, a gong |
| `plugin_coin`, `plugin_coins`, `plugin_cash`, `plugin_chips`, `plugin_cards`, `plugin_dice` | Money and games: a cash register, casino chips, cards, shaken dice |
| `plugin_confirm`, `plugin_error`, `plugin_paper`, `plugin_bag`, `plugin_box` | Windows and items: accepted, refused, paper, a bag, a wooden box |
| `plugin_lock`, `plugin_unlock`, `plugin_slam`, `plugin_hammer`, `plugin_glass` | A key, a lock, a metal door that slams, a hammer, glass |
| `plugin_teleport`, `plugin_heart` | A rush of air, one heartbeat (repeat it faster and faster) |
| `plugin_click`, `plugin_switch`, `plugin_tick`, `plugin_open`, `plugin_close`, `plugin_question`, `plugin_drop`, `plugin_pluck`, `plugin_glitch`, `plugin_page`, `plugin_book` | More for windows |
| `plugin_smoke`, `plugin_steam`, `plugin_police`, `plugin_handbell`, `plugin_firework`, `plugin_cannon`, `plugin_bang` | A smoke grenade, a steam whistle, a police siren, a small bell, fireworks, cannons, bangs |
| `plugin_jingle_steel`, `plugin_jingle_sax`, `plugin_jingle_retro`, `plugin_jingle_hit`, `plugin_jingle_pizza` | Music, a second or two |
| `plugin_shuffle`, `plugin_chip_stack`, `plugin_keys`, `plugin_latch`, `plugin_knife`, `plugin_slice`, `plugin_chop`, `plugin_leather`, `plugin_pot`, `plugin_dishes` | Cards, keys, blades, leather, dishes |
| `plugin_metal_hit`, `plugin_metal_fall`, `plugin_metal_sheet`, `plugin_wood_hit`, `plugin_wood_break`, `plugin_wood_crack`, `plugin_wood_fall`, `plugin_creak`, `plugin_door_open`, `plugin_door_close` | Metal, wood and wooden doors |
| `plugin_splash`, `plugin_plop`, `plugin_spring`, `plugin_toilet`, `plugin_laser`, `plugin_zap`, `plugin_power_up`, `plugin_power_down`, `plugin_warp` | Water, comic and science fiction |
| `meteor_entry`, `meteor_impact`, `meteor_thud` | A shock wave and its thunder, a huge impact, a rock that lands. Give them hundreds of `meters` |
| `plugin_machine_loop`, `blaze_loop`, `meteor_fall_loop`, `meteor_whistle_loop` | A machine, a big fire, the roar of a Moon rocket, a rock that flies by. They never end: only for `SetPropSound` |

Most are public domain recordings, free to use anywhere. Others: `explosion`, `chat_ping`, `hitmarker`, `timer`, `door_open`, `door_close`,
`rock_break`, `tree_crack`, `wood_death`, `craft`, `loot_open`, `wolf_chase`, `bear_chase`, `zombie_alert`.

#### Pictures on walls

```csharp
var aim = Aim( player, 5f );
if ( aim != null )
	SpawnPoster( new PluginPoster { Image = "https://i.imgur.com/abc.png", Width = 1.5f, Seconds = 600f }, aim.Point, aim.Normal, aim.Target, player, 3 );
```

A poster is painted on what is there: a wall, the ground, a rock, a door, a car. A tag, an arrow on the ground, the server's logo 8 meters wide on a
hangar: the same helper.

| Helper | Does |
| --- | --- |
| `SpawnPoster( poster, position, normal, on, by, max )` | Puts it there. `normal` is the way the surface faces, as `Aim` gives it (`Vector3.Up` for the ground). `on` (optional): the object it is on, `aim.Target`: the poster follows it and goes away with it. `by` (optional): the player who puts it; on the ground, its top is in front of them. `max` (optional, 0: no limit): how many that player can have from your plugin, the oldest goes. Returns its `GameObject`: `RemoveProp` removes it. Gone when the plugins restart, never saved |
| `AimedPoster( player, meters )` | The poster of your plugin this player looks at, within `meters` (10); `null` if none |
| `PosterAuthor( poster )` | The SteamID of who put it there, `""` for nobody. Only your server knows it: show it to admins only |
| `RemovePosters( steamId )` | Removes all those a player put with your plugin, online or not; returns how many. For your moderators |

| `PluginPoster` | |
| --- | --- |
| `Image` | An https picture from one of the [allowed sites](#images), up to 2048 pixels a side, or a `.png`, `.jpg` or `.svg` of the game or of an addon (`"ui/side/m4_white.png"`). Each player's game checks the address |
| `Width`, `Height` | Meters (1, up to 30). Without a `Height` it keeps the picture's proportions |
| `Turn` | Degrees, clockwise |
| `Color`, `Opacity` | Multiplied to the picture (`"#ffffff"`): a white one takes that color; 0 to 1 (1) |
| `Meters` | From how far it shows (60, up to 400). A player only downloads it when they come that close |
| `Seconds` | How long it stays; 0 (default): until the plugins restart |

#### Particles

```csharp
PlayEffect( new PluginEffect { Name = "Explosion" }, position );                                    // one of the game's: no damage, no sound
PlayEffect( new PluginEffect { Name = "WoodPile_Death", Color = "#ff40ff", Scale = 1.5f }, position );
PlayEffect( new PluginEffect { Image = "star", Color = "#ffcc00", Count = 60, Speed = 6f, Gravity = 0.5f }, position );   // a new one
PlayEffect( new PluginEffect { Image = "smoke", Color = "#202020", Seconds = 10f, Size = 1f, Life = 3f, Gravity = -0.1f, Trail = true }, car.GameObject );
```

| Helper | Does |
| --- | --- |
| `PlayEffect( effect, position, direction, meters )` | Particles at a point, for the players of the same room within `meters` (optional, 100; 5 to 1000). `direction` (optional): where they go, up without it |
| `PlayEffect( effect, player.GameObject, offset, direction, meters )` | The same on a player, a bot, a prop or a vehicle, which they follow. `offset` in centimeters and `direction` are in its own axes: forward, left, up |

| `PluginEffect` | |
| --- | --- |
| `Name` | An effect of the game: `Explosion`, `Blood`, `DirtImpact`, `WoodImpact`, `MetalImpact`, `WoodPile_Death` and `Ore_Death` (a burst of dust and debris), `wood_wall_debris`, `metal_wall_debris`, `wooden_door_death_effect`, `flash_tp` (a muzzle flash), `FlareLight3p` (a burning flare), `SupplyImpactSmoke`, `UberWorldArrow` (sparkles). Empty: a new one |
| `Color` | `"#rrggbb"`: its color in place of the game's. Debris and `Explosion` keep theirs |
| `Scale` | Times bigger, 0.1 to 3 (1). Not for `Explosion` |
| `Seconds` | How long it goes on, up to 60. 0 (default): all at once. One of the game's only listens to it if it burns or smokes until it is stopped, like `FlareLight3p` (5 seconds if you give none) |

A new effect has no `Name` and adds:

| `PluginEffect` | |
| --- | --- |
| `Image` | `dot` (default), `puff`, `smoke`, `ring`, `leaf`, `chip`, `star`, `fire` or `flame`, or a picture as for a `PluginPoster` |
| `Count` | How many at once, or per second with `Seconds` (20, 200 at most) |
| `Size`, `Life` | Meters (0.2, up to 5), and the seconds each one lives (1, up to 10) |
| `Speed`, `Spread` | Meters per second (2), and degrees around the direction: 0 a straight jet, 180 (default) every way |
| `Gravity` | 1: falls like everything else. 0 (default): floats. Below 0: rises |
| `Radius` | Meters around the point where they appear (0) |
| `Opacity`, `Glow` | 0 to 1 (1); `true`: they are light, bright at night. `star`, `fire` and `flame` always are |
| `Trail` | On something that moves: `true` leaves them behind it, `false` (default) takes them along |

Each player's PC keeps its frame rate: one effect never has more than 200 particles alive, fewer when they are big (16 of 5 meters), and past
32 effects or 1,500 particles at once the oldest go. An aura that lasts: play it again in an `Every`.

Find packages on sbox.game (models and sounds), or with the `Package.FindAsync` search of s&box. Mind their size:
every player downloads them.

**A package never changes behind your back.** The first time a plugin uses a package, the server writes the revision it
got in `plugins/packages.json` (`{ "facepunch.present_box": 441990 }`) and keeps using that one, even when the author
publishes a new version. Players always get the server's revision. To pin a revision yourself, write it after a `#`:
`UsePackage( "facepunch.present_box#285737" )`. To move to the latest version, run
`rl_plugins_update_packages facepunch.present_box` (or without a name, for all of them) in the server console, then
restart the server.

**A package can still disappear** if its author deletes it: the server console then says which one is gone, and the
object is not shown. To keep a package for good, ask its author if you may publish a copy in your own sbox.game
organisation, and use your copy's name.

On a player (`RustPlayer`): `DisplayName`, `SteamId`, `Health`, `IsDead`, `WorldPosition`,
`Teleport( position )` (a driver gets out of his car first), `Notify( text )` (popup), `Inventory` (`Clear()`, `Give(...)`, `Count(...)`), `Heal( amount )`.

`StreamerMode` is true when the player turned on the streamer mode: their `DisplayName` is then an anonymous name, the same
on your server every session. Never show their `SteamId` to other players, and don't tell another player whether
`FindPlayer( steamId )` found them: someone who knows a streamer's SteamID would learn they are on your server.

These names, the hooks and the helpers are the plugin API. The rest of the game is reachable too (every public
class), but it can change from one update to the next without notice: plugins that stay on the API keep working.

#### Let a player place something

`StartPlacing( player, tool )` puts a see-through model in front of a player: it follows their view on their own screen, without delay, and the keys are
written on their HUD. Left click calls `OnPlaced`, right click, the undo key (X) and the menu key (Q) call `OnPlacingKey`; the wheel turns it, R makes the wheel
tilt it, lean it or raise it, F turns the grid off. It stays until the next `StartPlacing` or `StopPlacing( player )`, so a row of barrels is a click each. Give it
to a player whose hands are empty (a game [room](#rooms) empties them): a weapon would fire at the same click.

```csharp
StartPlacing( player, new PluginPlacing { Model = "models/legacy/barrelred/barrelred.vmdl", Label = "Red barrel" } );

public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
{
	if ( _count >= 50 ) { Reply( player, "That is enough barrels." ); return; }
	SpawnProp( "models/legacy/barrelred/barrelred.vmdl", position, yaw, true, pitch, roll );
	_count++;
}
```

| Property of `PluginPlacing` | |
| --- | --- |
| `Model`, `Label`, `Color` | What is shown, its name over the keys, the color of the see-through model (`"#33ff33"`) |
| `Reach`, `Grid` | How far it can be placed (40 m, 100 at most), and meters between two places of the grid (0.5) |
| `Upright` | `true`: a place for someone. It looks where the player looks, turns, but neither tilts nor rises |
| `Piece`, `Sunk`, `Over`, `Floor` | For the game's building pieces: `"center"` (foundation, ceiling, stairs, ramp), `"edge"` (wall, doorway, window) or `"corner"` (pillar) of cells of 5 m. `Sunk = 4` for a foundation and a ceiling, whose top is aimed at; `Over = true` for a ceiling: aimed at a floor or at the side of a wall, it goes on top of the walls; `Floor`, the height of the first piece, lines the others up with it, whole floors of 4 m away |

The host only checks that the place is within reach of the player: your plugin decides who may place, what and how many.

### Models of the game

Every player already has these: nothing to download. Give the path to `SpawnProp`, `SpawnBall`, `SetDisguise` or any helper that takes a model.

```csharp
SpawnProp( "models/legacy/spool_a1_01/spool_a1_01.vmdl", position, yaw );
```

Sizes are in meters: X is where `yaw` points to, Y its left and right, Z its height. `SetPropLook( prop, "#ffffff", 0.5f )` makes one half as big.
For an item of the game that floats or turns, see `SetPropItem`; for people and animals, [Human NPCs](#human-npcs) and [Custom mobs](#custom-mobs).

<!-- models: generated by tools/plugin_models.py, do not edit -->

#### Objects of the map

| Model | Size, X × Y × Z |
| --- | --- |
| `models/legacy/barrel_a1_01/barrel_a1_01.vmdl` | 0.8 × 0.8 × 1.3 m |
| `models/legacy/barrel_a2_01/barrel_a2_01.vmdl` | 0.8 × 0.8 × 1.3 m |
| `models/legacy/barrelgreen/barrelgreen.vmdl` | 0.8 × 0.8 × 1.3 m |
| `models/legacy/barrelred/barrelred.vmdl` | 0.8 × 0.8 × 1.3 m |
| `models/legacy/barrelwhiterust1/barrelwhiterust1.vmdl` | 0.8 × 0.8 × 1.3 m |
| `models/legacy/bluedoor_94/bluedoor_94.vmdl` | 0.1 × 1.4 × 2.4 m |
| `models/legacy/garagedoor_angleopen107/garagedoor_angleopen107.vmdl` | 0.3 × 3.6 × 4.0 m |
| `models/legacy/garagedoor_verticalopen/garagedoor_verticalopen.vmdl` | 0.2 × 3.6 × 3.2 m |
| `models/legacy/gate_a1_01/gate_a1_01.vmdl` | 1.1 × 3.2 × 1.9 m |
| `models/legacy/longpallet/longpallet.vmdl` | 3.8 × 1.7 × 0.2 m |
| `models/legacy/pallet/pallet.vmdl` | 2.0 × 2.0 × 0.2 m |
| `models/legacy/pallet_a1_01/pallet_a1_01.vmdl` | 2.4 × 2.4 × 0.2 m |
| `models/legacy/pallet_a2_01/pallet_a2_01.vmdl` | 2.4 × 2.4 × 0.2 m |
| `models/legacy/pallet_b1_01/pallet_b1_01.vmdl` | 3.8 × 4.0 × 0.2 m |
| `models/legacy/pipe_a4_01/pipe_a4_01.vmdl` | 5.9 × 3.3 × 2.1 m |
| `models/legacy/spool_a1_01/spool_a1_01.vmdl` | 2.3 × 2.4 × 1.6 m |
| `models/legacy/tire_a1_02/tire_a1_02.vmdl` | 1.2 × 1.3 × 1.1 m |
| `models/legacy/tire_a1_03/tire_a1_03.vmdl` | 1.8 × 2.1 × 1.2 m |
| `models/legacy/tirestack1/tirestack1.vmdl` | 1.2 × 1.4 × 1.1 m |

#### Houses and other big ones of the map

| Model | Size, X × Y × Z |
| --- | --- |
| `models/legacy/b_pipe_b1_02/b_pipe_b1_02.vmdl` | 8.0 × 17.0 × 3.7 m |
| `models/legacy/barn01/barn01.vmdl` | 15.6 × 14.3 × 10.5 m |
| `models/legacy/barrel_a2_02/barrel_a2_02.vmdl` | 5.8 × 8.7 × 5.0 m |
| `models/legacy/big_pipe_d1_01/big_pipe_d1_01.vmdl` | 13.5 × 11.0 × 21.3 m |
| `models/legacy/buid_c2_01/buid_c2_01.vmdl` | 12.2 × 10.9 × 4.8 m |
| `models/legacy/building_guardtower1/building_guardtower1.vmdl` | 14.1 × 12.2 × 9.6 m |
| `models/legacy/building_h1/building_h1.vmdl` | 15.0 × 20.0 × 9.5 m |
| `models/legacy/bunker/bunker.vmdl` | 8.3 × 13.3 × 3.6 m |
| `models/legacy/concretewall1/concretewall1.vmdl` | 1.8 × 34.4 × 5.8 m |
| `models/legacy/concretewall2/concretewall2.vmdl` | 0.4 × 9.7 × 3.7 m |
| `models/legacy/container_a2_01/container_a2_01.vmdl` | 5.9 × 10.4 × 3.6 m |
| `models/legacy/container_a3_02/container_a3_02.vmdl` | 10.4 × 6.3 × 3.6 m |
| `models/legacy/container_b3_01/container_b3_01.vmdl` | 5.5 × 10.3 × 3.6 m |
| `models/legacy/containerredclosed/containerredclosed.vmdl` | 9.8 × 3.6 × 3.6 m |
| `models/legacy/crane_a1_01/crane_a1_01.vmdl` | 39.8 × 50.1 × 13.2 m |
| `models/legacy/fence_g1_01/fence_g1_01.vmdl` | 9.6 × 2.7 × 3.7 m |
| `models/legacy/garage1/garage1.vmdl` | 24.5 × 42.8 × 10.7 m |
| `models/legacy/garage2/garage2.vmdl` | 36.9 × 22.9 × 14.4 m |
| `models/legacy/garage_a3/garage_a3.vmdl` | 30.3 × 44.2 × 10.7 m |
| `models/legacy/garage_b1_01/garage_b1_01.vmdl` | 23.8 × 29.8 × 6.5 m |
| `models/legacy/guardtower/guardtower.vmdl` | 12.4 × 9.8 × 9.6 m |
| `models/legacy/hangar1/hangar1.vmdl` | 39.7 × 26.3 × 13.0 m |
| `models/legacy/hangar_e2_01/hangar_e2_01.vmdl` | 16.4 × 21.6 × 5.2 m |
| `models/legacy/oiltank1/oiltank1.vmdl` | 6.1 × 11.5 × 6.4 m |
| `models/legacy/oiltankrusty/oiltankrusty.vmdl` | 5.4 × 11.5 × 6.6 m |
| `models/legacy/oiltankrusty2/oiltankrusty2.vmdl` | 7.0 × 11.5 × 6.4 m |
| `models/legacy/rocks/1a/1a.vmdl` | 48.6 × 55.9 × 42.4 m |
| `models/legacy/rocks/2/2.vmdl` | 45.9 × 42.4 × 62.8 m |
| `models/legacy/rocks/3/3.vmdl` | 26.4 × 30.9 × 20.7 m |
| `models/legacy/rocks/4a/4a.vmdl` | 17.3 × 18.5 × 13.9 m |
| `models/legacy/rocks/5a/5a.vmdl` | 43.3 × 31.5 × 53.4 m |
| `models/legacy/rocks/5b/5b.vmdl` | 16.7 × 15.2 × 8.7 m |
| `models/legacy/rocks/6/6.vmdl` | 38.2 × 37.7 × 17.0 m |
| `models/legacy/shackbrick/shackbrick.vmdl` | 10.9 × 11.4 × 4.8 m |
| `models/legacy/shackconcrete/shackconcrete.vmdl` | 14.3 × 13.0 × 5.3 m |
| `models/legacy/shedgarage/shedgarage.vmdl` | 12.0 × 19.2 × 5.2 m |
| `models/legacy/shedgaragebroken/shedgaragebroken.vmdl` | 12.0 × 18.6 × 5.7 m |
| `models/legacy/skeletonshed/skeletonshed.vmdl` | 13.1 × 26.8 × 6.5 m |
| `models/legacy/smallapartment/smallapartment.vmdl` | 12.5 × 17.9 × 9.5 m |
| `models/legacy/smokestackbase/smokestackbase.vmdl` | 11.9 × 8.4 × 21.3 m |
| `models/legacy/trees/bush_1c/bush_1c.vmdl` | 10.5 × 9.2 × 4.6 m |
| `models/legacy/trees/elm_tree_1/elm_tree_1.vmdl` | 24.4 × 18.1 × 22.1 m |
| `models/legacy/trees/spruce_1/spruce_1.vmdl` | 16.8 × 15.0 × 42.9 m |
| `models/legacy/trees/spruce_2/spruce_2.vmdl` | 14.5 × 14.2 × 28.2 m |
| `models/legacy/wall_a1_01/wall_a1_01.vmdl` | 11.7 × 33.5 × 5.8 m |
| `models/legacy/warehouse1/warehouse1.vmdl` | 18.5 × 40.6 × 9.1 m |
| `models/legacy/warehouse_b1/warehouse_b1.vmdl` | 26.5 × 41.2 × 9.1 m |
| `models/legacy/watertank2/watertank2.vmdl` | 9.3 × 10.3 × 10.4 m |

#### Loot, resources and vehicles

| Model | Size, X × Y × Z |
| --- | --- |
| `models/legacy/ailootsack/ailootsack.vmdl` | 0.5 × 0.7 × 0.3 m |
| `models/legacy/ammolootbox/ammolootbox.vmdl` | 1.2 × 0.7 × 0.5 m |
| `models/legacy/bounce_arrow/bounce_arrow.vmdl` | 0.4 × 0.6 × 0.4 m |
| `models/legacy/boxloot/boxloot.vmdl` | 0.9 × 0.7 × 0.6 m |
| `models/legacy/c130/c130.vmdl` | 100.0 × 85.7 × 27.4 m |
| `models/legacy/c130/c130_beacons.vmdl` | 1.2 × 3.2 × 11.2 m |
| `models/legacy/c130/c130_door.vmdl` | 8.2 × 9.1 × 3.8 m |
| `models/legacy/c130/c130_prop.vmdl` | 13.7 × 1.1 × 13.7 m |
| `models/legacy/c130/c130_ramp.vmdl` | 8.5 × 9.5 × 4.8 m |
| `models/legacy/catamount/catamount_body.vmdl` | 5.4 × 2.3 × 1.4 m |
| `models/legacy/catamount/catamount_body_open.vmdl` | 5.4 × 2.3 × 1.4 m |
| `models/legacy/catamount/catamount_glass.vmdl` | 5.1 × 2.1 × 0.9 m |
| `models/legacy/catamount/catamount_wheel.vmdl` | 0.8 × 0.3 × 0.8 m |
| `models/legacy/catamount/catamount_wreck.vmdl` | 5.4 × 2.3 × 1.4 m |
| `models/legacy/catamount/catamount_wreck_open.vmdl` | 5.4 × 2.3 × 1.4 m |
| `models/legacy/catamount/catamount_wreck_wheel.vmdl` | 0.8 × 0.3 × 0.8 m |
| `models/legacy/christmas/sleigh.vmdl` | 10.3 × 59.2 × 15.5 m |
| `models/legacy/christmas/trimmings.vmdl` | 2.4 × 2.3 × 3.2 m |
| `models/legacy/debris/metal_debris.vmdl` | 0.7 × 1.3 × 0.2 m |
| `models/legacy/debris/wood_debris.vmdl` | 0.7 × 1.3 × 0.2 m |
| `models/legacy/genericitempickup/genericitempickup.vmdl` | 0.4 × 0.4 × 0.4 m |
| `models/legacy/lootsack/lootsack.vmdl` | 0.5 × 0.7 × 0.3 m |
| `models/legacy/medicallootbox/medicallootbox.vmdl` | 1.2 × 0.7 × 0.5 m |
| `models/legacy/metaldoor_corpse/metaldoor_corpse.vmdl` | 1.6 × 0.3 × 0.4 m |
| `models/legacy/meteor/meteor.vmdl` | 2.0 × 1.9 × 2.0 m |
| `models/legacy/nodes_2013/ore1_2013.vmdl` | 3.0 × 2.8 × 3.0 m |
| `models/legacy/nodes_2013/ore2_2013.vmdl` | 4.0 × 4.8 × 5.6 m |
| `models/legacy/nodes_2013/ore3_2013.vmdl` | 3.0 × 2.8 × 3.0 m |
| `models/legacy/nodes_2013/woodpile_2013.vmdl` | 2.9 × 3.2 × 1.7 m |
| `models/legacy/ore1/ore1.vmdl` | 3.3 × 3.1 × 2.3 m |
| `models/legacy/ore2/ore2.vmdl` | 3.3 × 3.1 × 2.3 m |
| `models/legacy/ore3/ore3.vmdl` | 3.3 × 3.1 × 2.3 m |
| `models/legacy/supplycrate/supplycrate_box.vmdl` | 11.3 × 5.9 × 10.7 m |
| `models/legacy/w_arrow/w_arrow.vmdl` | 1.1 × 0.1 × 0.1 m |
| `models/legacy/weaponlootbox/weaponlootbox.vmdl` | 1.4 × 0.7 × 0.5 m |
| `models/legacy/wooddoor_corpse/wooddoor_corpse.vmdl` | 1.6 × 0.2 × 0.2 m |
| `models/legacy/woodpile/woodpile.vmdl` | 2.9 × 2.3 × 1.7 m |
| `models/plugins/archipelago_beam.vmdl` | 1.7 × 1.7 × 149.9 m |
| `models/plugins/archipelago_orb.vmdl` | 1.1 × 1.1 × 1.1 m |
| `models/plugins/archipelago_vault.vmdl` | 12.7 × 12.7 × 8.6 m |
| `models/plugins/ball.vmdl` | 2.0 × 2.0 × 2.0 m |
| `models/plugins/flag.vmdl` | 1.1 × 0.4 × 2.2 m |
| `models/plugins/outpost/arch.vmdl` | 2.2 × 13.6 × 12.2 m |
| `models/plugins/outpost/balcony.vmdl` | 19.1 × 10.2 × 9.4 m |
| `models/plugins/outpost/billboard.vmdl` | 0.6 × 10.7 × 11.3 m |
| `models/plugins/outpost/counter.vmdl` | 0.7 × 4.2 × 1.0 m |
| `models/plugins/outpost/deck.vmdl` | 59.8 × 59.8 × 10.2 m |
| `models/plugins/outpost/desk.vmdl` | 0.7 × 3.4 × 1.0 m |
| `models/plugins/outpost/lamp.vmdl` | 1.1 × 0.4 × 3.5 m |
| `models/plugins/outpost/lamp_lit.vmdl` | 0.2 × 0.2 × 0.4 m |
| `models/plugins/outpost/lane.vmdl` | 4.6 × 7.4 × 4.7 m |
| `models/plugins/outpost/plinth.vmdl` | 0.9 × 0.9 × 0.3 m |
| `models/plugins/outpost/podium.vmdl` | 3.0 × 7.4 × 5.0 m |
| `models/plugins/outpost/portal.vmdl` | 2.1 × 5.8 × 6.1 m |
| `models/plugins/outpost/portal_glow.vmdl` | 0.0 × 4.0 × 4.2 m |
| `models/plugins/outpost/post.vmdl` | 0.1 × 0.9 × 1.6 m |
| `models/plugins/outpost/shelf.vmdl` | 0.8 × 1.2 × 1.7 m |
| `models/plugins/outpost/stall.vmdl` | 3.7 × 4.8 × 4.3 m |
| `models/plugins/outpost/target.vmdl` | 0.1 × 1.6 × 7.3 m |
| `models/plugins/outpost/wardrobe.vmdl` | 1.1 × 2.0 × 2.2 m |
| `models/plugins/race/board.vmdl` | 0.2 × 4.4 × 7.6 m |
| `models/plugins/race/bolt.vmdl` | 0.2 × 2.8 × 2.8 m |
| `models/plugins/race/docks.vmdl` | 340.0 × 244.4 × 51.1 m |
| `models/plugins/race/gate.vmdl` | 0.6 × 15.9 × 10.3 m |
| `models/plugins/race/gate_next.vmdl` | 0.6 × 15.9 × 10.3 m |
| `models/plugins/race/ghost.vmdl` | 5.4 × 2.3 × 1.6 m |
| `models/plugins/race/lamp.vmdl` | 0.4 × 2.5 × 10.2 m |
| `models/plugins/race/lava_run.vmdl` | 500.2 × 395.4 × 79.6 m |
| `models/plugins/race/skyline.vmdl` | 577.6 × 581.6 × 176.9 m |
| `models/plugins/race/start.vmdl` | 0.6 × 16.0 × 11.4 m |
| `models/plugins/stadium/boost_big.vmdl` | 3.5 × 3.5 × 2.0 m |
| `models/plugins/stadium/boost_small.vmdl` | 1.4 × 1.4 × 0.1 m |
| `models/plugins/stadium/stadium.vmdl` | 107.2 × 80.3 × 26.0 m |
| `models/plugins/stadium/stadium_glass.vmdl` | 84.0 × 56.0 × 10.8 m |

#### Deployables

| Model | Size, X × Y × Z | Item |
| --- | --- | --- |
| `models/legacy/barricade_fence_deployable/barricade_fence_deployable.vmdl` | 2.9 × 0.9 × 3.6 m | Wood Barricade |
| `models/legacy/campfire/campfire.vmdl` | 1.3 × 1.2 × 0.7 m | Camp Fire |
| `models/legacy/christmas_lights/christmas_lights.vmdl` | 0.1 × 3.1 × 0.2 m | Christmas Lights |
| `models/legacy/explosivecharge/explosivecharge.vmdl` | 0.5 × 0.5 × 0.2 m | Explosive Charge |
| `models/legacy/furnace/furnace.vmdl` | 1.2 × 1.2 × 1.6 m | Furnace |
| `models/legacy/largewoodspikewall/largewoodspikewall.vmdl` | 6.9 × 2.0 × 3.9 m | Large Spike Wall |
| `models/legacy/metalbarswindow/metalbarswindow.vmdl` | 1.3 × 0.1 × 2.6 m | Metal Window Bars |
| `models/legacy/metaldoor/metaldoor.vmdl` | 1.8 × 0.1 × 2.9 m | Metal Door |
| `models/legacy/repairbench/repairbench.vmdl` | 1.2 × 0.8 × 1.5 m | Repair Bench |
| `models/legacy/singlebed/singlebed.vmdl` | 2.4 × 1.3 × 0.8 m | Bed |
| `models/legacy/sleepingbaga/sleepingbaga.vmdl` | 2.7 × 1.1 × 0.2 m | Sleeping Bag |
| `models/legacy/smallstash/smallstash.vmdl` | 0.2 × 0.2 × 0.2 m | Small Stash |
| `models/legacy/wood_shelter/wood_shelter.vmdl` | 4.7 × 3.1 × 3.7 m | Wood Shelter |
| `models/legacy/woodbox/woodbox.vmdl` | 1.1 × 1.3 × 0.6 m | Wood Storage Box |
| `models/legacy/woodboxlarge/woodboxlarge.vmdl` | 2.1 × 1.1 × 1.5 m | Large Wood Storage |
| `models/legacy/woodendoor/woodendoor.vmdl` | 1.8 × 0.1 × 2.9 m | Wooden Door |
| `models/legacy/woodgate/woodgate.vmdl` | 4.6 × 0.4 × 4.8 m | Wood Gate |
| `models/legacy/woodgateway/woodgateway.vmdl` | 6.2 × 1.3 × 9.0 m | Wood Gateway |
| `models/legacy/woodspikewall/woodspikewall.vmdl` | 5.1 × 1.5 × 1.9 m | Spike Wall |
| `models/legacy/workbench/workbench.vmdl` | 1.2 × 0.8 × 0.8 m | Workbench |

#### Parts of a base

| Model | Size, X × Y × Z | Item |
| --- | --- | --- |
| `models/legacy/metal_ceiling/metal_ceiling.vmdl` | 5.2 × 5.2 × 0.4 m | Metal Ceiling |
| `models/legacy/metal_doorway/metal_doorway.vmdl` | 5.0 × 0.5 × 4.1 m | Metal Doorway |
| `models/legacy/metal_foundation/metal_foundation.vmdl` | 5.6 × 5.6 × 4.2 m | Metal Foundation |
| `models/legacy/metal_pillar/metal_pillar.vmdl` | 0.5 × 0.6 × 4.0 m | Metal Pillar |
| `models/legacy/metal_ramp/metal_ramp.vmdl` | 5.1 × 5.9 × 4.2 m | Metal Ramp |
| `models/legacy/metal_stairs/metal_stairs.vmdl` | 5.3 × 5.1 × 4.4 m | Metal Stairs |
| `models/legacy/metal_wall/metal_wall.vmdl` | 4.7 × 0.5 × 4.0 m | Metal Wall |
| `models/legacy/metal_window/metal_window.vmdl` | 4.8 × 0.6 × 4.1 m | Metal Window |
| `models/legacy/wood_ceiling/wood_ceiling.vmdl` | 5.0 × 5.0 × 0.8 m | Wood Ceiling |
| `models/legacy/wood_doorway/wood_doorway.vmdl` | 4.7 × 0.4 × 4.3 m | Wood Doorway |
| `models/legacy/wood_foundation/wood_foundation.vmdl` | 5.0 × 5.0 × 4.1 m | Wood Foundation |
| `models/legacy/wood_pillar/wood_pillar.vmdl` | 0.5 × 0.6 × 4.0 m | Wood Pillar |
| `models/legacy/wood_ramp/wood_ramp.vmdl` | 4.8 × 5.8 × 4.1 m | Wood Ramp |
| `models/legacy/wood_stairs/wood_stairs.vmdl` | 5.3 × 5.0 × 4.2 m | Wood Stairs |
| `models/legacy/wood_wall/wood_wall.vmdl` | 4.5 × 0.3 × 4.3 m | Wood Wall |
| `models/legacy/wood_window/wood_window.vmdl` | 4.5 × 0.3 × 4.2 m | Wood Window |

<!-- /models -->

### Models from installed games (mount://)

s&box can read the files of other games installed on a PC: Half-Life 2, Counter-Strike: Source, Garry's Mod, Left 4 Dead,
Quake, Doom... It calls them **mounts**. A plugin can show their models in Rust Legacy with a `mount://` path, with nothing
to publish and nothing to download.

![A crate, a barrel and a pallet of Counter-Strike: Source in Rust Legacy](https://raw.githubusercontent.com/rustlegacyio/rustlegacy-plugins/main/.github/assets/mounts.jpg)

```csharp
SpawnProp( "mount://css/models/props_c17/woodbarrel001.mdl.vmdl", position, solid: false );
```

[MountCamp.cs](https://github.com/rustlegacyio/rustlegacy-plugins/blob/main/examples/MountCamp.cs) is a complete example: a
small camp and a storage crate made of Counter-Strike: Source models.

#### How it works

The server only sends the path. Each player's s&box then looks for the file in the games installed on that PC.

| Who | Needs |
| --- | --- |
| A player who should see the model | The game **installed** on their PC. Owning it on Steam is not enough. s&box mounts it by itself when it starts, unless the player turned it off in the s&box mount settings |
| A player without the game | Nothing: they can still join and play, they see the fallback below |
| The server | Nothing: no game to install, no setting to change. Its console says `mount 'css' missing`, which is normal |
| You, to find the paths | The game installed, and the s&box editor |

The files themselves can't be copied into a plugin, an addon or the game: they belong to their game, and s&box does not
allow publishing mounted files. Keep mounts for decoration, and never hide something players need behind one.

#### What players without the game see

| Used for | Without the game |
| --- | --- |
| `SpawnProp` | No prop |
| `Model` of a custom item, once placed | The base item's model |
| `Model` of a vehicle | The Catamount's body |
| `ViewModel`, `WorldModel` of a weapon | Nothing in hand: avoid it on a public server |

Their console says it once: `[Plugins] mount 'css' missing: mount://css/... not shown`.

#### Find a path

1. Install the game on Steam, then start the s&box editor.
2. In the **Asset Browser**, turn the game on in the list of mounts and look for the model.
3. Copy its path. It is made of the mount's name, the file's path in its game, then s&box's own extension:
   `mount://css/models/props_c17/woodbarrel001.mdl.vmdl`. Never stop at `.mdl`.

A wrong path shows nothing, with one line in the console: `... is not in mount 'css': not shown`.

#### What works

Tried in game with Counter-Strike: Source and s&box 26.12.01:

| | |
| --- | --- |
| Props, placed custom items | Work, with their textures and shadows |
| Collision | A `mount://` prop never has one, even with `solid = true`: players without the game would bump into nothing. A placed custom item keeps its base item's collision |
| Vehicle bodies | Only a look: the car keeps the Catamount's size, wheels and seat. Source cars lie along another axis, so the wheels stick out of their sides |
| Weapons in hand | Show, without animations: leave `Sequences` out. The `v_` models of Counter-Strike: Source are left-handed, as that game mirrors them on screen |
| Sounds (`PlaySound`, an item's `Sounds`, `EngineSound`) | **Silent for now**: s&box fails to load them (`Exception when loading 'mount://css/sound/...'`), a bug of its Source mount. Use a sound of the game or a package. Once fixed, the path is `mount://css/sound/x.wav.vsnd`; a `.sound` event from a mount does not play |

#### Mount names

The name is the part after `mount://`. With s&box 26.12:

- **Source**: `hl2`, `ep1`, `ep2`, `lostcoast`, `hls`, `hl2dm`, `hldms`, `css`, `dods`, `tf2`, `gmod`, `portal`, `portal2`,
  `l4d`, `l4d2`, `csgo`, `dota`, `alienswarm`, `bms`, `r2`, `jbep3`, `bgt`
- **GoldSrc**: `hl1`, `opfor`, `bshift`, `cstrike`, `czero`, `ricochet`, `tfc`, `dmc`, `dod`, `svencoop`, `cof`, `csnz`
- **Others**: `quake`, `quake3`, `rtcw`, `wolfet`, `doom`, `ns2`, `overgrowth`, `ss_hd_tfe`, `ss_hd_tse`

Rust is not one of them. Facepunch keeps the list, and how complete each game is, in
[sbox-mounts](https://github.com/Facepunch/sbox-mounts).

### Plugins in a Workshop addon

A plugin that needs its own models and sounds can come in an s&box Workshop addon: one item holds the plugin and its
files, and every player downloads it before joining, as for a map.

You only need the s&box editor (it comes with s&box). Rust Legacy's source code is not needed: the addon's plugin
is compiled by the server when the addon loads, like a plugin of the folder. Write and test the code as a plain plugin
first (a `.cs` file in the `plugins` folder reloads while you play), then move it into the addon.

1. **Create an addon project** in the s&box editor. Its `.sbproj` must say it is made for Rust Legacy:
   `"ParentPackage": "redfive.rustlegacy"` in its `Metadata`. s&box only loads addons made for the game being hosted.
   Put your files in its `Assets` folder: the editor turns models (`.fbx`, `.obj`) into `.vmdl` files, images into
   textures for your `.vmat` materials, and sounds (`.wav`, `.mp3`) into `.sound` files. Check them in its asset browser.
   The editor publishes only the files that a scene or another asset uses. Files that only your plugin loads by their
   path (a model, a sound, a material, an icon) must be listed in **Project Settings > Resources**, by folder or
   extension (`sounds/my_addon/*.sound`). Otherwise they work in your editor but are missing for everyone else.
   [Rust Minicopter for Legacy](https://steamcommunity.com/sharedfiles/filedetails/?id=3851464106) is an example:
   it ships its own textures, materials, sounds and admin menu icon.
2. **Write the plugin in a `.server.csx` file** in the addon's `Assets` folder, anywhere but a `plugins/` folder
   (`Assets/scripts/Racing.server.csx`).
   The plugin is named after its class: `public class Racing : RustPlugin`. Like a plugin of the folder, a `.server.csx`
   runs on the server only. Its source is not secret, though: it is a file of a public Workshop item that every player
   downloads, so anyone can read it. Keep secrets (webhook URLs, API keys) out of it: put them in a data file of the
   server (`plugins/config/Racing.json`, from `LoadConfig`). The addon's files are mounted on every PC, so its models go
   wherever a model path of the game does (`models/akm/v_akm.vmdl`), and its sounds as a `.sound` file
   (`sounds/akm/fire.sound`): a bare `.vsnd` path of an addon does not play.
3. **Publish it** to the Workshop from the editor. To try it before anyone sees it, publish it as **Unlisted**, subscribe
   to it, host a lobby, then make it **Public** (on its Workshop page, or the next time you publish).
4. **Turn it on.** Lobby: subscribe to the addon on the Workshop. When you host, s&box loads the subscribed addons made
   for Rust Legacy (except the ones you turned off in s&box), and their plugins show at the end of the **Plugins** tab of
   the game settings: tick them like the others. A subscribed addon loads into every lobby you host even with its plugin
   unticked, so the players who join download it anyway (and its shared `.csx` run on their PCs): turn it off in s&box
   to keep it out of a lobby. Dedicated server: list the addon's Workshop ID in `config/workshop.json`
   in the server folder, a JSON array of items or collections (`[ 3312345678 ]`), or start the server with
   `+host_workshop_collection <collection ID>`. The server installs them at each start. Then the plugin runs like a file
   of the folder: with no `enabled.txt` it runs, with one it runs if its name is there.

- **A file of the folder or a plugin that comes with the game wins over an addon plugin of the same name**, and the server
  console says so: `[Plugins] Racing: the plugins folder's copy runs, not the addon's`. The addon's script stays off
  until the server restarts.
- `rl_plugins` shows where each addon plugin comes from: `Racing: running (Workshop addon, scripts/racing.server.csx)`.
- Addon plugins stop and start again with the others (`rl_plugins_reload`, a changed file).
- Example addon: [**Woodland M4**](https://steamcommunity.com/sharedfiles/filedetails/?id=3850168555) (Workshop item
  3850168555), Legacy's M4 repainted in woodland camouflage; its plugin gives it with `/woodland` (admins).
- Example of a plugin shipped both ways: [**Rust AK-47 for Legacy**](https://steamcommunity.com/sharedfiles/filedetails/?id=3851217847)
  (Workshop item 3851217847, `addons/rust-ak47/`) is the same file as
  [AK47](#ak47), which comes with the game. It needs no file of its own: its models and sounds are cloud packages.
- **Tried so far:** that addon published, downloaded and mounted by the engine's Workshop path on a host, its plugin
  loading and its weapon firing, `enabled.txt`, a restart without duplicates, and a test client showing the addon's model
  and playing its sound. **Not tried yet:** another player's s&box (another Steam account) downloading the addon, the host
  lobby's Plugins tab listing an addon plugin, and `config/workshop.json` on a dedicated server.

**What an addon can touch.** Its `.server.csx` files are plugins: they run on the server, with the same API and the
same script engine rules. Its other `.csx` files (shared scripts) also run on every player's PC, but only through
s&box's script engine, which allows the APIs of its whitelist: no files of the PC, no programs, no free network access.
Its models, materials, sounds and textures go to every player. What remains possible is what any server can already
do: heavy downloads, loud sounds, garish images, and everything an admin can do in game on his own server.

**Its risks**, for the server owner:

- **An update by its author blocks new players until the server restarts.** The Workshop only serves the latest version,
  and s&box refuses a player whose version of the addon differs from the server's.
- **A shared `.csx` that does not compile on a player's PC disconnects him.** For an addon made for Rust Legacy, any
  change to the game's public classes can break it: only the `RustPlugin` API is promised. Keep the code in `.server.csx`
  files.
- **There is no pinned revision** (unlike `plugins/packages.json` for cloud packages), **and the author can delete his item.**
- None of this touches a server that turns on no addon. The official servers load none.

### Plugins that work together

A plugin asks another one by its name, with texts. It stays independent of it: without that plugin, the answer is `null`.

| Helper | Does |
| --- | --- |
| `HasPlugin( "Economy" )` | Is that plugin running? |
| `CallPlugin( "Economy", "take", player.SteamId, "50" )` | Call its `OnPluginCall( method, args )`: its answer, or `null` when it does not run or does not know the method |

```csharp
// in your plugin: a paid teleport, free on a server without Economy
if ( HasPlugin( "Economy" ) && CallPlugin( "Economy", "take", player.SteamId, "50" ) != "ok" ) { Reply( player, "You need $50." ); return; }

// in the plugin that answers
public override string OnPluginCall( string method, string[] args ) => method == "points" ? PointsOf( args[0] ).ToString() : null;
```

[Economy](#economy) answers `balance`, `take`, `give` and `format`; [MapMaker](#mapmaker) `maps`, `load` and `places`.

### Coming from Oxide

Most Rust Legacy plugins were written for Oxide. Porting one is mostly renaming: a `NetUser` becomes a `RustPlayer`, a
hook or a library call becomes the line below.

| Oxide (Rust Legacy) | Here |
| --- | --- |
| `Init()`, `Loaded()`, `OnServerInitialized()` | `OnLoaded()` (the server is already running) |
| `Unload()` | `OnUnloaded()` (commands and timers go away by themselves) |
| `LoadDefaultConfig()`, `Config["key"]` | `LoadConfig<T>()`: a class with default values, written to `plugins/config/<Name>.json` |
| `Interface.GetMod().DataFileSystem` | `LoadData<T>()`, `SaveData( data )` |
| `[ChatCommand( "name" )]`, `cmd.AddChatCommand` | `AddCommand( "name", cmd => ..., "help" )` |
| `CanClientLogin`, `OnUserApprove` | `CanConnect( c )`: return the refusal text |
| `OnPlayerConnected( NetUser )`, `OnPlayerDisconnected` | `OnPlayerConnected( player )`, `OnPlayerDisconnected( player )` |
| `OnPlayerSpawn` | `OnPlayerRespawn` (choose where), `OnPlayerRespawned` (after) |
| `OnPlayerChat( NetUser, string )` | `OnPlayerChat( player, message )`: return `""` to block, a text to replace |
| `OnHurt`, `OnKilled` | `CanTakeDamage` and `OnPlayerDeath` for players, `CanDamageBuilding` for buildings and objects |
| `OnStructureBuilt`, `OnItemDeployed` | `OnBuilt( player, placed )`, and `CanBuild` before it |
| `OnDoorToggle` | `CanUseDoor( player, door )` |
| `OnItemCraft` | `CanCraft( player, item, amount )`, then `OnCrafted( player, item, count )` at the end |
| `OnItemAdded`, `OnItemRemoved` | `OnItemAdded( player, item, amount )` for a player's inventory, `OnContainerChanged( container )` for a box or a furnace |
| `OnAirdrop( Vector3 )` | `OnAirdrop( crate )`: `crate.WorldPosition` |
| `OnResearchItem` | `CanResearch` |
| (no Oxide hook) | `OnGather`, `CanSpawnAnimal`, `CanDropDeathBag`, `OnDeployableUse`, the vehicle hooks (Legacy had no cars) |
| `rust.SendChatMessage`, `SendReply` | `Reply( player, text )` |
| `rust.BroadcastChat` | `Broadcast( text )` |
| `rust.Notice`, `rust.InventoryNotice` | `player.Notify( text )` |
| `rust.FindPlayer`, `rust.UserIDFromPlayer` | `FindPlayer( nameOrSteamId )`, `player.SteamId` |
| `timer.Once`, `timer.Repeat`, `NextFrame` | `After( seconds, ... )`, `Every( seconds, ... )`, `After( 0, ... )` |
| `permission.RegisterPermission`, `UserHasPermission`, groups | `RegisterPermission`, `HasPermission`, `CreateGroup`, `AddToGroup`... (section 1) |
| `webrequest.EnqueueGet` | Not available: plugins cannot reach the internet, [Archipelago rooms](#archipelago-rooms) aside |
| `OnStructureDecay`, `OnRunCommand`, loot tables | Not yet. Decay has its server settings (`rl_decay`, `rl_decay_rate`), loot its scale (`rl_loot_scale_min`) |

### Script engine rules

The script engine runs most of C#, with a few differences. The error messages tell you what to change; these are the
ones you will meet first:

- Write `RustLegacy.DamageInfo`, not `DamageInfo`: s&box has a type with the same name, and the hook would not match ("No approved virtual base method matches").
- Test objects with `x != null`. `x.IsValid()` fails when `x` is null.
- No `static` fields or properties that change, and no `static` computed properties (`static long Now => ...`): keep state in fields of your plugin class and write a method (`long Now() => ...`).
- Callbacks take one parameter at most (`Action`, `Action<T>`, `Func<T>`, `Func<T, TResult>`): that is why commands receive one `cmd`.
- LINQ lambdas sometimes need a plain loop instead ("Cannot infer an unambiguous compatible delegate signature"), for instance over a `Dictionary`.
- No `switch` expressions, `lock` or `goto`. Use `if` / `else`.
- `List.RemoveAll( x => ... )` takes a `Predicate`, which the script engine does not pass: remove in a backwards `for` loop.
- Helper classes in your file are shared by every plugin: give them your plugin's name as a prefix (`ArenaConfig`, not `Config`).
- Async: only named `async Task` methods, resumed each tick; `Task.Delay` is not available. Use `After` instead.
- `TimeSpan` is not available: for seconds, divide `DateTime.UtcNow.Ticks` by `10_000_000` (or use `RealTime.Now` within a run).
- In the default value of a config property (`= new List<Page> { new Page { Title = "..." } }`), the inner class must not set a property that the config class also has (here `Title`): "A field initializer cannot reference this". Give it another name.
- `out var` sometimes fails ("needs value arguments whose types are known"): declare the variable first (`int n = 0; int.TryParse( s, out n )`).

Facepunch's documentation of the script engine: <https://sbox.game/dev/doc/code/scripting/>.

[Arena.cs](https://rustlegacy.io/plugins/Arena.cs) is a complete example: chat commands, a menu and a button, config,
saved data, inventories, damage rules, deaths and respawns. [Creative.cs](https://rustlegacy.io/plugins/Creative.cs) and
[Give.cs](https://rustlegacy.io/plugins/Give.cs) are short ones, [Airdrop.cs](https://rustlegacy.io/plugins/Airdrop.cs) shows HUD texts, markers and per-player settings, [NoMobs.cs](https://rustlegacy.io/plugins/NoMobs.cs) blocks spawns and [ServerInfo.cs](https://rustlegacy.io/plugins/ServerInfo.cs) shows images [Presents.cs](https://rustlegacy.io/plugins/Presents.cs) uses models and sounds from the cloud, [Legendary.cs](https://rustlegacy.io/plugins/Legendary.cs) defines custom items and [AlphaWolf.cs](https://rustlegacy.io/plugins/AlphaWolf.cs) a custom mob. [Chat.cs](https://rustlegacy.io/plugins/Chat.cs) uses `OnPlayerChat` and chat tags, [Remover.cs](https://rustlegacy.io/plugins/Remover.cs) the building helpers and `CanDamageBuilding`, [Teleporter.cs](https://rustlegacy.io/plugins/Teleporter.cs) makes a new object (`Model`, `UseLabel`, `OnDeployableUse`, `CanBuild`), [Rally.cs](https://rustlegacy.io/plugins/Rally.cs) a custom car (`DefineVehicle`, `SpawnVehicle`), [Survival.cs](https://rustlegacy.io/plugins/Survival.cs) the player rules, recipes, loot and item hooks, [ClearSky.cs](https://rustlegacy.io/plugins/ClearSky.cs) the weather.

## 5. Share a plugin

The server browser shows the plugins of a server: on its line, and in a window opened from the selected server's panel,
which describes those of [rustlegacy-plugins](https://github.com/rustlegacyio/rustlegacy-plugins). Its search box finds
servers by plugin name. A dedicated server sends their names to the rustlegacy.io server directory (`rl_directory_enabled`,
in the hosting guide), which also lists them on <https://rustlegacy.io/servers>; with the directory off, the browser only
shows how many plugins it runs. For now, share the `.cs` file directly (GitHub, Discord). Tell server owners which version of Rust Legacy you tested it
with.

The ready-made plugins and this guide are on GitHub, under the MIT license:
[rustlegacyio/rustlegacy-plugins](https://github.com/rustlegacyio/rustlegacy-plugins). Bug reports and pull requests
are welcome there.

A plugin list is planned, so players and server owners can find them in one place. What it will need from authors:

- One public file per plugin, or a GitHub repository with the `.cs` file at its root.
- A header comment: what it does, its commands, its settings.
- A version and the Rust Legacy version it was tested with.

Two places are considered: a page on this site fed by a list of GitHub repositories (a plugin is added by pull request),
and s&box addon packages on sbox.game (a plugin can already come in one: see **Plugins in a Workshop addon** above, with
what has been tried). The choice will be announced here.
