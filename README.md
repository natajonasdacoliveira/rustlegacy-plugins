<div align="center">

<img src=".github/assets/banner.jpg" alt="Rust Legacy server plugins" width="100%">

<br>

[![License: MIT](https://img.shields.io/badge/license-MIT-d0452c)](LICENSE)
[![Plugins](https://img.shields.io/badge/plugins-66-f2eade?labelColor=1b1b1b)](#-the-plugins)
![C#](https://img.shields.io/badge/C%23-one_file_each-512BD4?logo=dotnet&logoColor=white)
[![Discord](https://img.shields.io/badge/discord-join-5865F2?logo=discord&logoColor=white)](https://discord.gg/4ASt3cURrD)
[![Play on s&box](https://img.shields.io/badge/play-s%26box-f2eade?logo=steam&logoColor=white&labelColor=1b1b1b)](https://sbox.game/redfive/rustlegacy)

**[🌐 Website](https://rustlegacy.io)** · **[🎮 Play](https://sbox.game/redfive/rustlegacy)** · **[💬 Discord](https://discord.gg/4ASt3cURrD)** · **[📖 Plugin guide](GUIDE.md)** · **[🍳 Recipes](RECIPES.md)** · **[📊 Server dashboard](https://github.com/rustlegacyio/rustlegacy-dashboard)**

</div>

Plugins change how a **[Rust Legacy](https://rustlegacy.io)** server plays: a PvP arena, kits, homes, VIP slots,
airdrop markers, custom items, mobs and cars. Each one is **a single C# file**: drop it in the server's `plugins` folder and
it runs within 2 seconds. No build, no SDK, no restart, and players need nothing.

## ⚡ Install a plugin

**Lobby hosted from the main menu**: these plugins come with the game. In **host game**, turn them on in the
**Plugins** tab of the game settings, one list per save.

**Dedicated server**:

1. Download a `.cs` file from this repository.
2. Put it in `data/redfive/rustlegacy/plugins/` in the server folder.

3. Done. Settings appear in `plugins/config/<Name>.json` the first time it runs; `rl_plugins` in the server console
   lists what runs.

Nothing to type to use them: **P** opens the plugin menu, **Y** and **U** answer an invitation, **E** held on a player
shows what you can do with them, and the games in progress can be clicked on the map (**G**). Some plugins also have a
button at the top left of the inventory screen, with **Server plugin key 1 to 4** (H, J, K, N by default). More in the [guide](GUIDE.md#1-install-a-plugin): admins, admin-only plugins, groups and permissions.

---

## 🧩 The plugins

**[🎮 Mini-games](#-mini-games)** · **[💰 Money and rewards](#-money-and-rewards)** · **[⚔️ PvP and raids](#-pvp-and-raids)** · **[🏠 Bases and community](#-bases-and-community)** · **[🌍 World, events and items](#-world-events-and-items)** · **[🛠️ Running the server](#-running-the-server)**

### 🎮 Mini-games

Your own inventory, health and place are put aside and given back. King of the Hill and Parkour are played with your own things.

<table>
<tr>
<td width="50%" valign="top">
<a href="plugins/Arena.cs"><img src=".github/assets/screenshots/Arena.jpg" alt="Arena"></a>

### ⚔️ [Arena](plugins/Arena.cs)
PvP training area, after Legacy's *ArenaMiniGames*. Free for all, random kits, gun game, Team Deathmatch, 2v2 Gunfight or Plunder, in a rad town without its radiation, with bots if you want; nothing lost, your own
inventory back when you leave.<br>
<code>/arena join</code> <code>/arena leave</code> <code>/arena top</code>
</td>
<td width="50%" valign="top">
<a href="plugins/Duel.cs"><img src=".github/assets/screenshots/Duel.jpg" alt="Duel"></a>

### ⚔️ [Duel](plugins/Duel.cs)
Challenge a player one against one, with the same kit and a stake if you want. You lose nothing else: your inventory and your place come back after the fight.<br>
<code>/duel</code> <code>/duel &lt;player&gt;</code> <code>/duel top</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/CaptureTheFlag.cs"><img src=".github/assets/screenshots/CaptureTheFlag.jpg" alt="CaptureTheFlag"></a>

### 🚩 [CaptureTheFlag](plugins/CaptureTheFlag.cs)
Red against Blue over a hill, a valley, boulders or an open field, first to 3 flags. Your own things are put aside and given back.<br>
<code>/ctf</code> <code>/ctf join</code> <code>/ctf leave</code> <code>/ctf top</code>
</td>
<td valign="top">
<a href="plugins/BattleRoyale.cs"><img src=".github/assets/screenshots/BattleRoyale.jpg" alt="BattleRoyale"></a>

### 🔥 [BattleRoyale](plugins/BattleRoyale.cs)
Jump from the plane, find crates, get out of the green gas that closes in. One life, one winner.<br>
<code>/br</code> <code>/br join</code> <code>/br leave</code> <code>/br top</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Horde.cs"><img src=".github/assets/screenshots/Horde.jpg" alt="Horde"></a>

### 🧟 [Horde](plugins/Horde.cs)
Zombies climb out of the ground, round after round: runners, spitters, bombers, a boss every five. Buy guns off the walls, try the mystery box, light the lamps to push the fog back, get your friends up.<br>
<code>/horde</code> <code>/horde join</code> <code>/horde top</code>
</td>
<td valign="top">
<a href="plugins/PropHunt.cs"><img src=".github/assets/screenshots/PropHunt.jpg" alt="PropHunt"></a>

### 🛢️ [PropHunt](plugins/PropHunt.cs)
Hide as a barrel or a crate in a rad town full of them while the hunters search, then swap roles. Shooting a real object hurts the hunter, and the hidden make a noise now and then.<br>
<code>/prophunt</code> <code>/prophunt join</code> <code>/prophunt change</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Race.cs"><img src=".github/assets/screenshots/Race.jpg" alt="Race"></a>

### 🏁 [Race](plugins/Race.cs)
Car races on seven circuits: a city at night, a volcano over the lava, a harbour, the island's own road, with jumps and risky shortcuts, or on those the admins
make. Boost, slipstream, bolts to pick up, and a grid drawn by lot, so that nobody always starts in front. On the motorbike or in the minicopter too, with their
addon. Bots fill the grid, or race alone against the ghost of the best lap.<br>
<code>/race</code> <code>/race join</code> <code>/race reset</code> <code>/race leave</code>
</td>
<td valign="top">
<a href="plugins/KingOfTheHill.cs"><img src=".github/assets/screenshots/KingOfTheHill.jpg" alt="KingOfTheHill"></a>

### 👑 [KingOfTheHill](plugins/KingOfTheHill.cs)
A hill to hold, alone or with your team, behind a red wall you see up close. The first to 60 seconds wins the prize; with an
enemy on the hill, nobody scores.<br>
<code>/koth</code> · <code>/koth here</code> <code>/koth start</code> <code>/koth stop</code> (admins)
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/FloorIsLava.cs"><img src=".github/assets/screenshots/FloorIsLava.jpg" alt="FloorIsLava"></a>

### 🌋 [FloorIsLava](plugins/FloorIsLava.cs) 🆕
The Floor is Lava: it rises over the island, step by step, and touching it kills. Climb, find crates on the way, be the last one alive. Bots can
fill a match.<br>
<code>/lava</code> <code>/lava join</code> <code>/lava leave</code>
</td>
<td valign="top">
<a href="plugins/Infection.cs"><img src=".github/assets/screenshots/Infection.jpg" alt="Infection"></a>

### 🦠 [Infection](plugins/Infection.cs) 🆕
One of you turns into a fast zombie, and whoever it hits becomes one too. Hold out until the end: everyone sees the last survivor through the walls.<br>
<code>/infection</code> <code>/infection join</code> <code>/infection leave</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/AnimalHunt.cs"><img src=".github/assets/screenshots/AnimalHunt.jpg" alt="AnimalHunt"></a>

### 🐻 [AnimalHunt](plugins/AnimalHunt.cs) 🆕
Half of you are animals, from the chicken to the bear, among real ones; the others hunt them with a rifle, and the two sides swap every round. One life each.<br>
<code>/animalhunt</code> <code>/animalhunt join</code> <code>/animalhunt leave</code>
</td>
<td valign="top">
<a href="plugins/RaidTraining.cs"><img src=".github/assets/screenshots/RaidTraining.jpg" alt="RaidTraining"></a>

### 🧨 [RaidTraining](plugins/RaidTraining.cs) 🆕
Learn to raid in eight short raids, from a worn door to a defended clan base: take the loot, bring it back, and earn a star each
for the time, the sulfur and the loot. The walls, doors and charges are the game's own. Alone or as a team, with or without defenders.<br>
<code>/raidtraining</code> <code>/raidtraining raids</code> <code>/raidtraining next</code> <code>/raidtraining retry</code> <code>/raidtraining top</code> <code>/raidtraining leave</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/TTT.cs"><img src=".github/assets/screenshots/TTT.jpg" alt="TTT"></a>

### 🎭 [TTT](plugins/TTT.cs) 🆕
Trouble in Terrorist Town: one of you is not what they say. Find a weapon, examine the bodies, and find the traitor before they kill everyone. Bots
fill the match, so you can play alone.<br>
<code>/ttt</code> <code>/ttt join</code> <code>/ttt role</code> <code>/ttt leave</code>
</td>
<td valign="top">
<a href="plugins/Murder.cs"><img src=".github/assets/screenshots/Murder.jpg" alt="Murder"></a>

### 🔪 [Murder](plugins/Murder.cs) 🆕
One of you hides a hatchet, another has the only gun, and nobody knows who is who. Find 5 clues to get a gun, or stay alive.
Bots fill the match, so you can play alone.<br>
<code>/murder</code> <code>/murder join</code> <code>/murder role</code> <code>/murder leave</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/CatamountLeague.cs"><img src=".github/assets/screenshots/CatamountLeague.jpg" alt="CatamountLeague"></a>

### ⚽ [CatamountLeague](plugins/CatamountLeague.cs) 🆕
Football in cars, Red against Blue, 1v1 to 4v4, in a glass stadium: jump, boost on the pads, turn in the air and push the ball into the other goal, first to 5. Bots play with and against you; without them, a goal challenge alone in 90 seconds.<br>
<code>/ball</code> <code>/ball join</code> <code>/ball leave</code> <code>/ball top</code>
</td>
<td valign="top">
<a href="plugins/Party.cs"><img src=".github/assets/screenshots/Party.jpg" alt="Party"></a>

### 🎉 [Party](plugins/Party.cs) 🆕
An evening of mini-games: the party votes for each round, plays it together and scores a point for each player beaten. The
final ranking after the last round.<br>
<code>/party</code> <code>/party join</code> <code>/party start</code> <code>/party leave</code>
</td>
</tr>
<tr>
<td valign="top">

<a href="plugins/Parkour.cs"><img src=".github/assets/screenshots/Parkour.jpg" alt="Parkour"></a>

### 🧗 [Parkour](plugins/Parkour.cs) 🆕
Jump courses against the clock. An admin draws them by walking: a start, up to 40 checkpoints, a finish. Fall, and go back to your
last checkpoint; the five best times are on a board at the start.<br>
<code>/parkour</code> <code>/parkour back</code> · <code>/parkour new</code> <code>/parkour point</code> <code>/parkour finish</code> (admins)
</td>
<td valign="top">
<a href="plugins/Build.cs"><img src=".github/assets/screenshots/Build.jpg" alt="Build"></a>

### 🏠 [Build](plugins/Build.cs)
One world where everybody builds, with endless pieces, flying. Your base waits for you, your friends can build in it, the others visit and like it.
Erased every Monday.<br>
<code>/build</code> <code>/build leave</code> · Build button, key 4
</td>
</tr>
</table>

### 💰 Money and rewards

They all pay with Economy when it runs.

<table>
<tr>
<td width="50%" valign="top">
<a href="plugins/Economy.cs"><img src=".github/assets/screenshots/Economy.jpg" alt="Economy"></a>

### 💰 [Economy](plugins/Economy.cs)
Money earned by playing, gathering and kills. One window for the shop, selling back, payments between players and the
richest list. Take it out as Dollar bills to trade, stash or steal. The other plugins pay with it.<br>
<code>/eco</code> <code>/shop</code> <code>/sell</code> <code>/pay</code> <code>/withdraw</code> <code>/deposit</code> · Shop button
</td>
<td width="50%" valign="top">
<a href="plugins/Casino.cs"><img src=".github/assets/screenshots/Casino.jpg" alt="Casino"></a>

### 🎰 [Casino](plugins/Casino.cs)
Slots, a wheel, blackjack and coin flips between players, with the odds on screen. Game money only, or Dollar bills without Economy.<br>
<code>/casino</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Cases.cs"><img src=".github/assets/screenshots/Cases.jpg" alt="Cases"></a>

### 🎁 [Cases](plugins/Cases.cs)
Open cases and see the exact odds of everything inside. One is free every 12 hours, the others cost game money or items.<br>
<code>/case</code> <code>/case give</code>
</td>
<td valign="top">
<a href="plugins/Quests.cs"><img src=".github/assets/screenshots/Quests.jpg" alt="Quests"></a>

### 📜 [Quests](plugins/Quests.cs)
Hunts, resource orders and crates to finish for items and money. A daily reward grows over 7 days in a row.<br>
<code>/quests</code> <code>/quests daily</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Levels.cs"><img src=".github/assets/screenshots/Levels.jpg" alt="Levels"></a>

### 📈 [Levels](plugins/Levels.cs)
Gather, hunt and fight to level up. Spend your points on seven skills, from Lumberjack to Scavenger.<br>
<code>/skills</code>
</td>
<td valign="top">
<a href="plugins/Bounty.cs"><img src=".github/assets/screenshots/Bounty.jpg" alt="Bounty"></a>

### 💰 [Bounty](plugins/Bounty.cs)
Put a price on a player's head, in money or in items, under your name or anonymously. Whoever kills them collects it, and you get it back if nobody does.<br>
<code>/bounty</code> <code>/bounty new</code> <code>/bounty &lt;player&gt;</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/ChatGames.cs"><img src=".github/assets/screenshots/ChatGames.jpg" alt="ChatGames"></a>

### 🎲 [ChatGames](plugins/ChatGames.cs)
A quick question in the chat every 15 minutes. The first right answer wins money or an item.<br>
<code>/game</code>
</td>
<td valign="top">
<a href="plugins/Kits.cs"><img src=".github/assets/screenshots/Kits.jpg" alt="Kits"></a>

### 🎒 [Kits](plugins/Kits.cs)
Starter, VIP and admin kits, each with its own cooldown, permission and price. Admins make new ones in game, from what
they carry.<br>
<code>/kit</code> <code>/kit new</code> · button, key 4
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Recycler.cs"><img src=".github/assets/screenshots/Recycler.jpg" alt="Recycler"></a>

### ♻️ [Recycler](plugins/Recycler.cs)
A machine that takes your items apart and gives back half of what they cost to craft, or Paper for a weapon. Admins place it, players press E.<br>
<code>/recycle</code> <code>/recycler add</code> <code>/recycler remove</code>
</td>
<td valign="top">
<a href="plugins/Outpost.cs"><img src=".github/assets/screenshots/Outpost.jpg" alt="Outpost"></a>

### 🏕️ [Outpost](plugins/Outpost.cs)
A barter counter: a trader in a pilot's suit swaps resources for ammo and medicine, two soldiers guard him and a lantern
lights it at night. Shows human NPCs (a soldier and a pilot), the use action of an NPC and a lit prop from the s&box cloud.<br>
<code>/outpost set</code> <code>/outpost remove</code> (admins) · E on the trader
</td>
</tr>
</table>

### ⚔️ PvP and raids

<table>
<tr>
<td width="50%" valign="top">
<a href="plugins/KillFeed.cs"><img src=".github/assets/screenshots/KillFeed.jpg" alt="KillFeed"></a>

### 🎯 [KillFeed](plugins/KillFeed.cs)
Every PvP kill on screen, with the weapon, the distance and the headshots. First blood, kill streaks, revenge and a top of the longest shots.<br>
<code>/killfeed</code> <code>/killfeed on|off|sound</code>
</td>
<td width="50%" valign="top">
<a href="plugins/Karma.cs"><img src=".github/assets/screenshots/Karma.jpg" alt="Karma"></a>

### ⚖️ [Karma](plugins/Karma.cs)
Hunt bandits to become a hero, or kill unarmed players and end up a Warlord. Your rank shows before your name in the chat.<br>
<code>/karma</code> <code>/karma heroes</code> <code>/karma bandits</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/RaidBlock.cs"><img src=".github/assets/screenshots/RaidBlock.jpg" alt="RaidBlock"></a>

### 🚨 [RaidBlock](plugins/RaidBlock.cs)
Nobody teleports, shops or takes a kit near a raid for 5 minutes, and the owner gets an alert. Optional raid hours and raids per day.<br>
<code>/raid</code>
</td>
<td valign="top">
<a href="plugins/WipeBlock.cs"><img src=".github/assets/screenshots/WipeBlock.jpg" alt="WipeBlock"></a>

### 🔒 [WipeBlock](plugins/WipeBlock.cs)
The MP5, M4, grenades and C4 unlock hours after the wipe, with a countdown for each. The list is yours.<br>
<code>/wipeblock</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/SafeZones.cs"><img src=".github/assets/screenshots/SafeZones.jpg" alt="SafeZones"></a>

### 🕊️ [SafeZones](plugins/SafeZones.cs)
Places where nobody fights, builds or meets animals. Whoever attacks a player is hostile for a minute and safe nowhere.<br>
<code>/safezone</code> <code>/safezone add 30 Market</code>
</td>
<td valign="top">
<a href="plugins/OfflineRaid.cs"><img src=".github/assets/screenshots/OfflineRaid.jpg" alt="OfflineRaid"></a>

### 🛡️ [OfflineRaid](plugins/OfflineRaid.cs)
Bases take no damage once their owners have all been gone for 15 minutes. Leaving in the middle of a raid does not stop it.<br>
<code>/offline</code>
</td>
</tr>
</table>

### 🏠 Bases and community

<table>
<tr>
<td width="50%" valign="top">
<a href="plugins/Clans.cs"><img src=".github/assets/screenshots/Clans.jpg" alt="Clans"></a>

### 🛡️ [Clans](plugins/Clans.cs)
Create a clan with its own tag and color, shared doors and no friendly fire. Gather and fight to level it up, choose allies, declare war.<br>
<code>/clan</code> <code>/c</code>
</td>
<td width="50%" valign="top">
<a href="plugins/Home.cs"><img src=".github/assets/screenshots/Home.jpg" alt="Home"></a>

### 🏠 [Home](plugins/Home.cs)
A VIP perk: save up to 3 homes, go back to one after 10 seconds standing still, once every 15 minutes.<br>
<code>/sethome</code> <code>/home</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Backpack.cs"><img src=".github/assets/screenshots/Backpack.jpg" alt="Backpack"></a>

### 🎒 [Backpack](plugins/Backpack.cs)
12 more slots for everyone, 24 or 36 with a permission. It falls with your bag when you die.<br>
<code>/backpack</code>
</td>
<td valign="top">
<a href="plugins/AutoDoors.cs"><img src=".github/assets/screenshots/AutoDoors.jpg" alt="AutoDoors"></a>

### 🚪 [AutoDoors](plugins/AutoDoors.cs)
Your doors close by themselves behind you. Each player sets their own delay.<br>
<code>/autodoor</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/BaseLights.cs"><img src=".github/assets/screenshots/BaseLights.jpg" alt="BaseLights"></a>

### 💡 [BaseLights](plugins/BaseLights.cs)
Colored lights on the walls and objects of your base. Pick the color, the reach, and only at night if you like.<br>
<code>/light</code>
</td>
<td valign="top">
<a href="plugins/Teleporter.cs"><img src=".github/assets/screenshots/Teleporter.jpg" alt="Teleporter"></a>

### 🌀 [Teleporter](plugins/Teleporter.cs)
A new object: place two Teleport Pads, use one to reach the other. Shows how a plugin makes its own object, with a
model from the s&box cloud.<br>
<code>/teleporter</code> (admins give the pads)
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Remover.cs"><img src=".github/assets/screenshots/Remover.jpg" alt="Remover"></a>

### 🪚 [Remover](plugins/Remover.cs)
Take down a piece of your building or an object you placed and get it back, after Legacy's *RemoverTool*. Not while
your base is being raided.<br>
<code>/remove</code> · button, key 3 · <code>/owner</code> (admins)
</td>
<td valign="top">
<a href="plugins/Votes.cs"><img src=".github/assets/screenshots/Votes.jpg" alt="Votes"></a>

### 🗳️ [Votes](plugins/Votes.cs)
Vote to skip the night, stop the rain or kick a player, with live counts on screen. Admins ask their own questions.<br>
<code>/vote</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/AutoSplitter.cs"><img src=".github/assets/screenshots/AutoSplitter.jpg" alt="AutoSplitter"></a>

### 🔀 [AutoSplitter](plugins/AutoSplitter.cs) 🆕
Wood and ore put in a furnace spread over its slots, with room left for what comes out. Each player turns it on or off.<br>
<code>/autosplitter</code>
</td>
<td valign="top">
<a href="plugins/Spray.cs"><img src=".github/assets/screenshots/Spray.jpg" alt="Spray"></a>

### 🎨 [Spray](plugins/Spray.cs) 🆕
Tags on walls, floors and rocks, among the pictures the server owner lists. Admins see whose a tag is and remove it.<br>
<code>/spray</code> · button, key 1
</td>
</tr>
</table>

### 🌍 World, events and items

<table>
<tr>
<td width="50%" valign="top">
<a href="plugins/Airdrop.cs"><img src=".github/assets/screenshots/Airdrop.jpg" alt="Airdrop"></a>

### 📦 [Airdrop](plugins/Airdrop.cs)
Where the supply drops land: distance and map square in chat, a marker on screen and on the map, the nearest one on the
HUD. Each player picks what they see.<br>
<code>/airdrop</code> <code>/airdrop settings</code>
</td>
<td width="50%" valign="top">
<a href="plugins/Meteor.cs"><img src=".github/assets/screenshots/Meteor.jpg" alt="Meteor"></a>

### ☄️ [Meteor](plugins/Meteor.cs)
Every hour or so a meteor crosses the sky on fire and breaks up. Stay clear of the impact, then mine it and its pieces for sulfur, metal ore and low quality metal before the others.<br>
<code>/meteor</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/AlphaWolf.cs"><img src=".github/assets/screenshots/AlphaWolf.jpg" alt="AlphaWolf"></a>

### 🐺 [AlphaWolf](plugins/AlphaWolf.cs)
A custom mob: every 20 minutes a big dark wolf with 500 health appears, and everyone is told the map square. One death
out of four calls a supply drop.<br>
<code>/alpha</code> <code>/alpha clear</code> (admins)
</td>
<td valign="top">
<a href="plugins/Presents.cs"><img src=".github/assets/screenshots/Presents.jpg" alt="Presents"></a>

### 🎁 [Presents](plugins/Presents.cs)
Christmas presents scattered on the island: walk onto one to open it. Model and sound come from the s&box cloud.<br>
<code>/presents spawn</code> <code>/presents clear</code> (admins)
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Survival.cs"><img src=".github/assets/screenshots/Survival.jpg" alt="Survival"></a>

### 🥶 [Survival](plugins/Survival.cs)
A harder island: the cold hurts at night, hunger comes faster, gathering gives half, and you wake up with half your
health. Every hour alive is a level that adds 10 to your maximum health, up to 200. A Rad Tonic to craft, guns in crates
that turn into it, a pistol that costs twice its metal.<br>
<code>/level</code>
</td>
<td valign="top">
<a href="plugins/Legendary.cs"><img src=".github/assets/screenshots/Legendary.jpg" alt="Legendary"></a>

### ✨ [Legendary](plugins/Legendary.cs)
Custom items with their own colors: a Golden M4 (+25 % damage, solid gold), a Hunter's Bow, a Survivor's Medkit, a
Golden Vest, Binoculars, a Diamond Hatchet and a Molten Pick Axe that smelts what it mines.<br>
<code>/legendary</code> (admins)
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/AK47.cs"><img src=".github/assets/screenshots/AK47.jpg" alt="AK47"></a>

### 🔫 [AK47](plugins/AK47.cs)
Rust's AK-47 with its own model, animations and sounds from the s&box cloud: harder hits and kick than the M4, crafted
like it. The same plugin is also a Workshop addon, Rust AK-47 for Legacy.<br>
<code>/ak47</code> (admins)
</td>
<td valign="top">
<a href="plugins/Rally.cs"><img src=".github/assets/screenshots/Rally.jpg" alt="Rally"></a>

### 🏎️ [Rally](plugins/Rally.cs)
A custom car: an orange Catamount with a stronger engine. The cars stay in the world and the save, even if the plugin
is removed.<br>
<code>/rally</code> (admins)
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/NoMobs.cs"><img src=".github/assets/screenshots/NoMobs.jpg" alt="NoMobs"></a>

### 🚫 [NoMobs](plugins/NoMobs.cs)
No zombies and no mutants, and optionally no wildlife or only some species. Remove the file and they come back.<br>
<code>/mobs</code> <code>/mobs zombie off</code> (admins)
</td>
<td valign="top">
<a href="plugins/ClearSky.cs"><img src=".github/assets/screenshots/ClearSky.jpg" alt="ClearSky"></a>

### ☀️ [ClearSky](plugins/ClearSky.cs)
No rain and no storm: a clear sky all the time, for an arena or a build server. Remove the file and the showers come
back.
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/NoGrass.cs"><img src=".github/assets/screenshots/NoGrass.jpg" alt="NoGrass"></a>

### 🌱 [NoGrass](plugins/NoGrass.cs)
No grass for anyone while it runs: nobody hides in it, nobody gains by turning it off.
</td>
<td valign="top">
<a href="plugins/Skinner.cs"><img src=".github/assets/screenshots/Skinner.jpg" alt="Skinner"></a>

### 🎨 [Skinner](plugins/Skinner.cs) 🆕
Another look for the weapon in your hand: gold, diamond, camo, carbon, frost, molten... 14 materials or your own pictures.
See it in first person, on you or turning, then put it on; wear, rounds and accessories stay.<br>
<code>/skin</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Dungeon.cs"><img src=".github/assets/screenshots/Dungeon.jpg" alt="Dungeon"></a>

### 🚪 [Dungeon](plugins/Dungeon.cs) 🆕
Every hour or so a portal opens on the island. Go in with your own things and whoever comes along: three waves of mobs, then
the Warden, and a chest for the survivors. Dying inside costs you the reward, nothing else.<br>
<code>/dungeon</code> <code>/dungeon leave</code> · <code>/dungeon open</code> <code>/dungeon here</code> <code>/dungeon stop</code> (admins)
</td>
<td valign="top">
<a href="plugins/Archipelago.cs"><img src=".github/assets/screenshots/Archipelago.jpg" alt="Archipelago"></a>

### 🌐 [Archipelago](plugins/Archipelago.cs) 🆕
Play your world as one slot of an [Archipelago](https://archipelago.gg) multiworld, alone or with friends in a lobby. Your
recipes are hidden in other games. Four paths to buy with a common pot send those games their items, and a vault ends it all.<br>
<code>/ap</code> <code>/ap hint</code> · <code>/ap archipelago.gg:12345 YourSlot</code> (admins)
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Headlamp.cs"><img src=".github/assets/screenshots/Headlamp.jpg" alt="Headlamp"></a>

### 🔦 [Headlamp](plugins/Headlamp.cs)
A lamp on a leather helmet: it lights where you look and leaves both hands free. Everyone can craft it, the flashlight key
switches it, and it gives you away like a gun's.
</td>
</tr>
</table>

### 🛠️ Running the server

<table>
<tr>
<td width="50%" valign="top">
<a href="plugins/ServerInfo.cs"><img src=".github/assets/screenshots/ServerInfo.jpg" alt="ServerInfo"></a>

### 📋 [ServerInfo](plugins/ServerInfo.cs)
Your welcome window: your logo as a banner, your rules, buttons to the other plugins. New players see it once.<br>
<code>/info</code> · Info button
</td>
<td width="50%" valign="top">
<a href="plugins/Groups.cs"><img src=".github/assets/screenshots/Groups.jpg" alt="Groups"></a>

### 👥 [Groups](plugins/Groups.cs)
Manage groups and permissions in game: a menu with every player online under each group, one click to move them.<br>
<code>/group</code> <code>/group grant vip kits.vip</code> (admins)
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Chat.cs"><img src=".github/assets/screenshots/Chat.jpg" alt="Chat"></a>

### 💬 [Chat](plugins/Chat.cs)
Tags before the names of admins and VIPs, a word filter and a mute, after Legacy's *EasyChat* and *BlockedSystem*, and the server's own emojis.<br>
<code>/mute</code> <code>/unmute</code> (admins)
</td>
<td valign="top">
<a href="plugins/Jail.cs"><img src=".github/assets/screenshots/Jail.jpg" alt="Jail"></a>

### ⛓️ [Jail](plugins/Jail.cs)
Send a player to jail for some minutes, with a reason; they keep their things and go back where they were.<br>
<code>/jail here</code> <code>/jail</code> (admins)
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Give.cs"><img src=".github/assets/screenshots/Give.jpg" alt="Give"></a>

### 🧰 [Give](plugins/Give.cs)
An item menu: categories, search, one click for a full stack. Admins only by default, open it to all on a creative
server.<br>
<code>/give</code> <code>/give Wood 500</code> · key 2
</td>
<td valign="top">
<a href="plugins/Creative.cs"><img src=".github/assets/screenshots/Creative.jpg" alt="Creative"></a>

### 🕊️ [Creative](plugins/Creative.cs)
Everyone can fly, and stays in the air after a respawn. Can be kept to admins.<br>
<code>/fly</code> · Fly button, key 1
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/ReservedSlots.cs"><img src=".github/assets/screenshots/ReservedSlots.jpg" alt="ReservedSlots"></a>

### 🎟️ [ReservedSlots](plugins/ReservedSlots.cs)
The last slots of the server are kept for VIPs and admins: everyone else is refused with a message when only those are
left.<br>
<code>reservedslots.use</code> permission
</td>
<td valign="top">
<a href="plugins/WipeTimer.cs"><img src=".github/assets/screenshots/WipeTimer.jpg" alt="WipeTimer"></a>

### ⏳ [WipeTimer](plugins/WipeTimer.cs)
A countdown to the next wipe under the compass on the last day, and warnings up to the last minute.<br>
<code>/wipe</code>
</td>
</tr>
<tr>
<td valign="top">
<a href="plugins/Stations.cs"><img src=".github/assets/screenshots/Stations.jpg" alt="Stations"></a>

### 📍 [Stations](plugins/Stations.cs)
A merchant who opens the shop, a crate for the cases, a gate to walk through for a mini-game: admins place them, players press E or
walk in. A board shows who won the most matches.<br>
<code>/station</code>
</td>
<td valign="top">
<a href="plugins/MapMaker.cs"><img src=".github/assets/screenshots/MapMaker.jpg" alt="MapMaker"></a>

### 🏗️ [MapMaker](plugins/MapMaker.cs) 🆕
Build an arena, a flag map or a race track in the game, object by object, and save it: one file that you can share with another server.<br>
<code>/mapmaker</code>
</td>
</tr>
</table>

### ✍️ Your plugin here

Wrote a plugin? Open a pull request or share it on [Discord](https://discord.gg/4ASt3cURrD).
The [guide](GUIDE.md#4-write-a-plugin) shows everything a plugin can do.

Kits, ReservedSlots and Home give their permission to the `vip` group the first time they run. After that, the server
owner decides: `rl_perm add <player> vip`, `rl_perm revoke vip home.use`... (see
[Groups and permissions](GUIDE.md#groups-and-permissions)).

---

## 🎨 Weapon skins

A custom item can wear your own picture on the weapon in hand, still or animated. The **[skins](skins/)** folder has the
texture of every weapon and tool to paint over, and what to do next. With [Skinner](plugins/Skinner.cs), players choose one
themselves.

---

## ✍️ Write your own

A plugin is one file, `<Name>.cs`, with a class of the same name that extends `RustPlugin`:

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

Save it in the `plugins` folder while you play: it reloads within 2 seconds. Host a lobby from the main menu to test it
on your own computer. The [📖 plugin guide](GUIDE.md) covers it all:

- 🪝 [Hooks](GUIDE.md#hooks): connections, damage, deaths, respawns, mob spawns, airdrops
- 🧰 [Helpers](GUIDE.md#helpers): chat commands, timers, items and kits, inventories, groups and permissions, config and saved data
- 🖱️ [Buttons, keys and menus](GUIDE.md#buttons-keys-and-menus), [rich text](GUIDE.md#rich-text), [images](GUIDE.md#images)
- 🗡️ [Custom items](GUIDE.md#custom-items), 🐺 [custom mobs](GUIDE.md#custom-mobs) and 🏎️ [vehicles](GUIDE.md#vehicles)
- ☁️ [Models and sounds from the s&box cloud](GUIDE.md#models-and-sounds-from-the-sbox-cloud)
- 📦 [Models from installed games](GUIDE.md#models-from-installed-games-mount) (`mount://`): Counter-Strike: Source, Half-Life 2, Garry's Mod...
- ⚠️ [Script engine rules](GUIDE.md#script-engine-rules): what the sandbox allows

[Arena.cs](plugins/Arena.cs) is the complete example (commands, menu, button, config, saved data, inventories, damage rules,
respawns); [Creative.cs](plugins/Creative.cs) and [Give.cs](plugins/Give.cs) are short ones. [MountCamp](examples/MountCamp.cs) shows
models of another installed game, [SecondIsland](examples/SecondIsland.cs) a second island with another life for each player,
[RoadsideShop](examples/RoadsideShop.cs) a shop you walk up to with a car to buy, [BreakableCrate](examples/BreakableCrate.cs)
a crate that breaks in stages and [ChatPoll](examples/ChatPoll.cs) a question with buttons in the chat; the files of [examples](examples) do not come with the game.

> [!NOTE]
> Plugins run on the server only, inside s&box's script sandbox: they cannot read files outside the game's data folder,
> reach the Internet or touch players' computers. They can do anything an admin can, so only install plugins you trust.

## 🤝 Contributing

Bug reports, fixes and new plugins are welcome as issues and pull requests. These plugins ship with the game, so the
files here are synced from the game's repository: we port merged pull requests there, and say which Rust Legacy version
a change needs. Say which version you tested with in your PR.

## 📄 License

[MIT](LICENSE): copy, change and run them on your server, free or paid.

<div align="center">
<sub>Made for the Rust Legacy community · <a href="https://rustlegacy.io">rustlegacy.io</a> · <a href="https://discord.gg/4ASt3cURrD">Discord</a><br>Fan-made project, not affiliated with Facepunch Studios.</sub>
</div>
