// Horde: survive rounds of zombies together, at night, in the fog. /horde opens the Games window: join a game, watch one, or create yours.
// You start with a pistol and 500 points. A hit and a kill pay, the head and the blade more. Everything is bought where you stand, with E: guns
// chalked on the walls (their ammo at the same place), first aid, armor, lamps that push the fog back and open the next part of the field, and the
// mystery box, which moves. Zombies come out of the ground, more of them each round, tougher, then faster, a little stronger: runners, runts, brutes, spitters,
// bombers, screamers, leapers, splitters, ravagers, and a boss every 5 rounds. From the fifth round the light ones hit without stopping, the heavy ones never do. Some leave a bonus where they fall: walk through it.
// Who falls is down: a teammate, a bot too, gets them up with E; otherwise they are back for the next round, with the pistol. Everyone down: it is
// over, and each player gets the rewards of the rounds they cleared (none in a private game).
// Bots can fight at your side: they have better guns as the rounds go, fall and come back like players. No rewards and no ranking with them.
// Several games run at once, even in the same place: each has its own room (PluginRoom), that the island and the other games never
// see, hear or touch.
// Your own inventory, health and position are put aside while you play and given back at the end, when you leave, when you
// disconnect and after a crash.
// Whoever creates a game picks its place: a rad town, an open field or one at random.
// Admins: /horde here adds a field where they stand, first choice of the next games (/horde random: any place), /horde
// stop ends the game they are in or watch, or all of them.
// Install: copy this file into the server's data folder, plugins/Horde.cs. Settings: plugins/config/Horde.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class HordeItem
{
	public string Item { get; set; } = "";
	public int Amount { get; set; } = 1;
	/// <summary>Rewards: the rounds to clear for it.</summary>
	public int Wave { get; set; }
}

/// <summary>What hangs on a wall.</summary>
public class HordeWall
{
	/// <summary>All of them for the price; the first one is shown.</summary>
	public List<string> Items { get; set; } = new List<string>();
	public int Amount { get; set; } = 1;
	public int Price { get; set; }
	/// <summary>A gun: the price of its ammo, for who has it already. 0: the gun again.</summary>
	public int AmmoPrice { get; set; }
	/// <summary>It heals too.</summary>
	public bool Heals { get; set; }
	/// <summary>0: there from the start. 1, 2: behind that many lamps.</summary>
	public int Area { get; set; }
}

// the names of an older version's settings are not used again: a server keeps its file, whose prices and times were made for another game
public class HordeConfig
{
	/// <summary>Meters from the middle of the field to its edge, once every lamp is lit.</summary>
	public float Radius { get; set; } = 45f;
	/// <summary>Games at the same time.</summary>
	public int MaxMatches { get; set; } = 8;
	/// <summary>Players in one game.</summary>
	public int MaxPlayers { get; set; } = 10;
	/// <summary>Players choose the place of a game they create; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	/// <summary>Bots fill a game up to this many fighters, and leave as players come in; who creates one can change it. 0: no bots. A game with
	/// bots gives no rewards.</summary>
	public int Bots { get; set; } = 0;
	/// <summary>Bots in all the games together.</summary>
	public int MaxBots { get; set; } = 24;
	/// <summary>0 (poor) to 1 (deadly).</summary>
	public float BotAccuracy { get; set; } = 0.7f;
	/// <summary>Seconds between the first player and the first round.</summary>
	public float FirstWaveSeconds { get; set; } = 25f;
	/// <summary>Seconds between two rounds.</summary>
	public float PauseSeconds { get; set; } = 8f;
	/// <summary>From this round runners and runts hit as they run, plain zombies two rounds later; the heavy ones always stop to hit. 0: never.</summary>
	public int HitRunningRound { get; set; } = 5;
	/// <summary>Seconds a teammate has to get up who fell.</summary>
	public float ReviveSeconds { get; set; } = 30f;
	/// <summary>Zombies alive at once in a game; the rest of the round waits.</summary>
	public int MaxAlive { get; set; } = 25;
	/// <summary>Zombies alive at once in all the games together, shared evenly.</summary>
	public int MaxAliveAll { get; set; } = 60;
	/// <summary>The same player gets rewards again after this many minutes.</summary>
	public int RewardMinutes { get; set; } = 60;
	public int StartPoints { get; set; } = 500;
	/// <summary>A gun comes with its ammo.</summary>
	public List<HordeItem> StartKit { get; set; } = new List<HordeItem>
	{
		new HordeItem { Item = "P250" }, new HordeItem { Item = "Hatchet" }, new HordeItem { Item = "Small Medkit", Amount = 2 },
	};
	public List<HordeWall> Walls { get; set; } = new List<HordeWall>
	{
		new HordeWall { Items = new List<string> { "9mm Ammo" }, Amount = 60, Price = 250 },
		new HordeWall { Items = new List<string> { "Bolt Action Rifle" }, Price = 600, AmmoPrice = 300 },
		new HordeWall { Items = new List<string> { "Large Medkit" }, Amount = 2, Price = 400, Heals = true },
		new HordeWall { Items = new List<string> { "MP5A4" }, Price = 1200, AmmoPrice = 600, Area = 1 },
		new HordeWall { Items = new List<string> { "Shotgun" }, Price = 1500, AmmoPrice = 750, Area = 1 },
		new HordeWall { Items = new List<string> { "F1 Grenade" }, Amount = 3, Price = 500, Area = 1 },
		new HordeWall { Items = new List<string> { "M4" }, Price = 2500, AmmoPrice = 1000, Area = 2 },
		new HordeWall { Items = new List<string> { "Kevlar Vest", "Kevlar Helmet", "Kevlar Pants", "Kevlar Boots" }, Price = 2000, Area = 2 },
	};
	/// <summary>The price of each lamp: the field opens that many times.</summary>
	public List<int> Lamps { get; set; } = new List<int> { 750, 1250 };
	public int BoxPrice { get; set; } = 950;
	/// <summary>What the mystery box may give, all as likely.</summary>
	public List<string> Box { get; set; } = new List<string> { "M4", "MP5A4", "Shotgun", "Bolt Action Rifle", "Revolver", "9mm Pistol", "HandCannon", "F1 Grenade", "The Reaper" };
	/// <summary>Given at the end, in their own inventory, to who cleared that many rounds. Item names as in the admin menu.</summary>
	public List<HordeItem> Rewards { get; set; } = new List<HordeItem>
	{
		new HordeItem { Wave = 3, Item = "9mm Ammo", Amount = 50 }, new HordeItem { Wave = 5, Item = "Large Medkit", Amount = 2 },
		new HordeItem { Wave = 8, Item = "556 Ammo", Amount = 100 }, new HordeItem { Wave = 10, Item = "MP5A4", Amount = 1 },
		new HordeItem { Wave = 15, Item = "M4", Amount = 1 },
	};
}

/// <summary>What a player had, kept here before the game did it (PluginRoom.Add, aside).</summary>
public class HordeKept
{
	public List<WorldSave.SlotData> Inventory { get; set; } = new List<WorldSave.SlotData>();
	public long Wipe { get; set; }
}

/// <summary>Rewards of someone who left the server from the game.</summary>
public class HordeOwed
{
	public int Cleared { get; set; }
	/// <summary>The world's last wipe then: nothing goes through a wipe.</summary>
	public long Wipe { get; set; }
}

public class HordeData
{
	/// <summary>The next games start on Field; false: on an empty field picked by itself.</summary>
	public bool Placed { get; set; }
	/// <summary>Where an admin typed /horde here.</summary>
	public Vector3 Field { get; set; }
	/// <summary>SteamID → what an older version of this plugin still owes them.</summary>
	public Dictionary<string, HordeKept> Kept { get; set; } = new Dictionary<string, HordeKept>();
	/// <summary>SteamID → rewards to give when they are back.</summary>
	public Dictionary<string, HordeOwed> Owed { get; set; } = new Dictionary<string, HordeOwed>();
	/// <summary>SteamID → most rounds cleared in one game.</summary>
	public Dictionary<string, int> Best { get; set; } = new Dictionary<string, int>();
	/// <summary>SteamID → unix seconds of the last rewards.</summary>
	public Dictionary<string, long> Rewarded { get; set; } = new Dictionary<string, long>();
	public Dictionary<string, string> Names { get; set; } = new Dictionary<string, string>();
}

public class HordePlayer
{
	public RustPlayer P { get; set; }
	public int Points { get; set; }
	/// <summary>Earned since their screen last said so.</summary>
	public int Gain { get; set; }
	public int Kills { get; set; }
	/// <summary>Rounds cleared in this game.</summary>
	public int Cleared { get; set; }
	/// <summary>Fell in this round, or came during it: watches.</summary>
	public bool Down { get; set; }
	public int Outside { get; set; }
	/// <summary>Where they fell, what a teammate uses to get them up, and until when (RealTime); no mark: too late.</summary>
	public Vector3 FellAt { get; set; }
	public GameObject Mark { get; set; }
	public float FallenUntil { get; set; }
	/// <summary>What they carried then.</summary>
	public List<WorldSave.SlotData> Had { get; set; }
	/// <summary>Who gets them up, and since when (RealTime).</summary>
	public GameObject Helper { get; set; }
	public float HelpedSince { get; set; }
	/// <summary>Where they respawn; null: anywhere.</summary>
	public Vector3? BackAt { get; set; }
}

public class HordeBot
{
	/// <summary>Null: fell in this round.</summary>
	public HostileBot Body { get; set; }
	public int Kills { get; set; }
	/// <summary>On its way to somebody who fell.</summary>
	public bool Helps { get; set; }
}

/// <summary>A sort of zombie, as it is in the first round.</summary>
public class HordeKind
{
	public string Name { get; set; } = "";
	/// <summary>The game's creature it is made from.</summary>
	public string From { get; set; } = "";
	public float Health { get; set; }
	public float Damage { get; set; }
	public float Speed { get; set; } = 1f;
	public float Scale { get; set; } = 1f;
	public string Tint { get; set; } = "";
	/// <summary>Of the flesh it throws at who it cannot reach, through walls.</summary>
	public float Throws { get; set; } = 5f;
	/// <summary>Throws at anybody in range.</summary>
	public bool Spits { get; set; }
	/// <summary>It blows up, that hard.</summary>
	public float Blast { get; set; }
	/// <summary>It leaps at who it sees, from that many meters.</summary>
	public float Leaps { get; set; }
	/// <summary>It hits running, that many rounds after HitRunningRound; -1: it always stops, time to step back.</summary>
	public int RunsIn { get; set; } = -1;
}

/// <summary>A place to hang something: at the foot of a wall, or in the open.</summary>
public class HordeSpot
{
	public Vector3 At { get; set; }
	/// <summary>The way it faces.</summary>
	public float Yaw { get; set; }
	public bool Wall { get; set; }
}

/// <summary>Something to buy, in its place.</summary>
public class HordeStation
{
	public HordeWall Wall { get; set; }
	public GameObject Prop { get; set; }
}

/// <summary>A bonus on the ground.</summary>
public class HordeDrop
{
	public string Kind { get; set; } = "";
	public GameObject Prop { get; set; }
	public Vector3 At { get; set; }
	public float Until { get; set; }
}

/// <summary>A shot or a blow at a zombie, paid if it lost health.</summary>
public class HordeShot
{
	public HordePlayer By { get; set; }
	public Animal Mob { get; set; }
	public float Health { get; set; }
	public float Until { get; set; }
}

/// <summary>One game: its room, its players and its round.</summary>
public class HordeMatch
{
	/// <summary>Everyone, bots too: names, arrows and map between them.</summary>
	public PluginTeam Side { get; set; }
	/// <summary>The last zombies are outlined.</summary>
	public bool Marked { get; set; }
	/// <summary>All that was picked for it, its time of day too (SkyFields); null: the day.</summary>
	public Dictionary<string, string> Sky { get; set; }
	/// <summary>Id of the game it is the second try of.</summary>
	public string After { get; set; } = "";
	public string Id { get; set; } = "";
	public PluginRoom Room { get; set; }
	public PluginZone Field { get; set; }
	/// <summary>"Random" until it opens.</summary>
	public string Place { get; set; } = "Random";
	public Vector3 Center { get; set; }
	/// <summary>On invitation: no rewards, nothing counts for the best survivors.</summary>
	public bool Private { get; set; }
	/// <summary>A party brought everyone: nobody else to wait for.</summary>
	public bool Together { get; set; }
	/// <summary>SteamID → player.</summary>
	public Dictionary<string, HordePlayer> In { get; set; } = new Dictionary<string, HordePlayer>();
	/// <summary>Bots join until there are this many fighters.</summary>
	public int Fill { get; set; }
	/// <summary>The bots, by name.</summary>
	public Dictionary<string, HordeBot> Bots { get; set; } = new Dictionary<string, HordeBot>();
	/// <summary>Bots helped: no rewards, nothing for the best survivors.</summary>
	public bool Helped { get; set; }
	public List<Animal> Mobs { get; set; } = new List<Animal>();
	/// <summary>Mobs of the round still to appear, by name.</summary>
	public List<string> Coming { get; set; } = new List<string>();
	/// <summary>Where the next runts come out: of a splitter that just died.</summary>
	public List<Vector3> Torn { get; set; } = new List<Vector3>();
	/// <summary>RealTime of the next one, and since when only the last few are left (0: more).</summary>
	public float NextAt { get; set; }
	public float FewSince { get; set; }
	/// <summary>Screamer (its Id) → RealTime of its next scream, and the screams of this round.</summary>
	public Dictionary<string, float> ScreamAt { get; set; } = new Dictionary<string, float>();
	public int Screams { get; set; }
	/// <summary>"break", "wave" or "over".</summary>
	public string State { get; set; } = "break";
	public int Wave { get; set; }
	/// <summary>When the round began, and the end of the break (RealTime).</summary>
	public float Since { get; set; }
	public float Until { get; set; }
	public Animal Boss { get; set; }
	public float BossHealth { get; set; } = 1f;

	/// <summary>Lamps lit.</summary>
	public int Area { get; set; }
	public GameObject Lamp { get; set; }
	public List<HordeStation> Stations { get; set; } = new List<HordeStation>();
	/// <summary>Where something stands already.</summary>
	public List<Vector3> Taken { get; set; } = new List<Vector3>();

	/// <summary>The mystery box, its beam and what shows over it.</summary>
	public GameObject Box { get; set; }
	public Vector3 BoxAt { get; set; }
	public GameObject Beam { get; set; }
	public GameObject Shown { get; set; }
	/// <summary>SteamID of who paid, until when it draws, what came out ("": nothing yet) and until when it waits for them.</summary>
	public string BoxFor { get; set; } = "";
	public float BoxStops { get; set; }
	public string BoxItem { get; set; } = "";
	public float BoxUntil { get; set; }
	/// <summary>Draws left before it moves.</summary>
	public int BoxUses { get; set; }

	public List<HordeDrop> Drops { get; set; } = new List<HordeDrop>();
	/// <summary>Kills before the next bonus, and those still to come before one comes back.</summary>
	public int DropIn { get; set; } = 12;
	public List<string> Bag { get; set; } = new List<string>();
	/// <summary>RealTime of the end of these bonuses.</summary>
	public float DeadlyUntil { get; set; }
	public float DoubleUntil { get; set; }
	public List<HordeShot> Shots { get; set; } = new List<HordeShot>();
	/// <summary>Name or SteamID → their line on the others' screen, written every second.</summary>
	public Dictionary<string, string> Rows { get; set; } = new Dictionary<string, string>();
}

public class Horde : RustPlugin
{
	const string Accent = "#ccff00";
	const string Blood = "#b3140f";
	const string Bear = "Horde Bear";
	const string Titan = "Horde Titan";
	const string Runt = "Horde Runt";
	const string OpenField = "Open field";
	const string ServerField = "Server field";
	const string Reaper = "horde_reaper";
	/// <summary>Past the edge of the field, and over the bonuses.</summary>
	const string Fog = "#aab4c0";
	const string Bonus = "#7dff5a";
	/// <summary>Seconds beside somebody to get them up.</summary>
	const float ReviveTakes = 3f;
	/// <summary>Meters from the middle of a panel to its face.</summary>
	const string Panel = "models/legacy/barricade_fence_deployable/barricade_fence_deployable.vmdl";
	const string Beam = "models/plugins/archipelago_beam.vmdl";
	const string LampOff = "models/plugins/outpost/lamp.vmdl";
	const string LampLit = "models/plugins/outpost/lamp_lit.vmdl";

	public override string Description => "Survive rounds of zombies together: guns on the walls, a mystery box, bonuses, a boss every five. /horde";

	HordeConfig _config;
	HordeData _data;
	readonly List<HordeMatch> _matches = new List<HordeMatch>();
	int _lastId;
	/// <summary>"SteamID block" → what that player's screen shows there: sent again only when it changes.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>RealTime of the last call for players.</summary>
	float _saidAt = -1000f;
	/// <summary>SteamID → the last game they finished, to play again.</summary>
	readonly Dictionary<string, HordeMatch> _last = new Dictionary<string, HordeMatch>();
	readonly List<string> _names = new List<string> { "Bones", "Rusty", "Viper", "Gravel", "Moose", "Ghost", "Dagger", "Tank" };
	readonly List<string> _blocks = new List<string> { "round", "points", "gain", "team", "deadly", "double", "boss", "start", "revive" };
	List<HordeKind> _kinds;

	// ------------------------------------------------------------------ the numbers of a round

	/// <summary>Not a field's first value: the script engine takes Name for the plugin's own there.</summary>
	List<HordeKind> Kinds() => new List<HordeKind>
	{
		new HordeKind { Name = "Horde Zombie", From = "Zombie", Health = 65f, Damage = 12f, RunsIn = 2 },
		new HordeKind { Name = "Horde Runner", From = "Fast Zombie", Health = 45f, Damage = 9f, Speed = 0.8f, Scale = 0.95f, Tint = "#ff9a8a", RunsIn = 0 },
		new HordeKind { Name = Runt, From = "Fast Zombie", Health = 25f, Damage = 6f, Speed = 0.85f, Scale = 0.55f, Tint = "#d8c8a0", RunsIn = 0 },
		new HordeKind { Name = "Horde Spitter", From = "Slow Zombie", Health = 90f, Damage = 12f, Speed = 1.4f, Tint = "#6fd04a", Throws = 10f, Spits = true },
		new HordeKind { Name = "Horde Brute", From = "Slow Zombie", Health = 320f, Damage = 28f, Speed = 1.7f, Scale = 1.4f, Tint = "#6a7a5a", Throws = 12f },
		new HordeKind { Name = "Horde Screamer", From = "Fast Zombie", Health = 80f, Damage = 10f, Speed = 0.5f, Scale = 1.1f, Tint = "#b48cff" },
		new HordeKind { Name = "Horde Bomber", From = "Fast Zombie", Health = 70f, Damage = 10f, Speed = 0.65f, Scale = 1.05f, Tint = "#ff7a20", Blast = 45f },
			new HordeKind { Name = "Horde Leaper", From = "Fast Zombie", Health = 55f, Damage = 10f, Speed = 0.6f, Scale = 0.9f, Tint = "#5a8cff", Leaps = 9f, RunsIn = 2 },
			new HordeKind { Name = "Horde Splitter", From = "Slow Zombie", Health = 110f, Damage = 14f, Speed = 1.7f, Scale = 1.25f, Tint = "#e06aa8" },
			new HordeKind { Name = "Horde Ravager", From = "Fast Zombie", Health = 150f, Damage = 15f, Speed = 0.75f, Scale = 1.2f, Tint = "#8a1010", RunsIn = 2 },
		new HordeKind { Name = Bear, From = "Bear", Damage = 28f, Speed = 1.3f, Scale = 2.3f, Tint = "#7a4a3a", Throws = 0f },
		new HordeKind { Name = Titan, From = "Zombie", Damage = 35f, Speed = 0.75f, Scale = 2.2f, Tint = "#8a3028", Throws = 18f, Spits = true },
	};

	/// <summary>Zombies in a round, its boss apart: fewer of them with it.</summary>
	public int CountOf( int round, int fighters )
	{
		var n = round - 1;
		return Math.Min( 120, (int)MathF.Round( (5f + 1.6f * n + 0.12f * n * n) * Crowd( fighters ) * (BossOf( round ) == "" ? 1f : 0.6f) ) );
	}

	/// <summary>Against one alone: 1. Four meet 2.2 times as many: at 1.75 a team had half the trouble of a player alone.</summary>
	float Crowd( int fighters ) => 0.6f + 0.4f * Math.Max( 1, fighters );

	/// <summary>Their health, times that of the first round: a step each round, then 8 % until the 60th.</summary>
	public float Toughness( int round )
	{
		var n = Math.Min( 60, round ) - 1;
		return n <= 9 ? 1f + 0.15f * n : 2.35f * MathF.Pow( 1.08f, n - 9 );
	}

	/// <summary>Their speed, times their own: they drag their feet at first, and run from the ninth round. A plain zombie never catches who sprints.</summary>
	public float Pace( int round ) => Math.Min( 1f, 0.45f + 0.07f * (round - 1) );

	/// <summary>The damage of a blow, times that of the first round.</summary>
	public float Strength( int round ) => Math.Min( 1.6f, 1f + 0.04f * (round - 1) );

	/// <summary>Seconds between two zombies.</summary>
	public float Gap( int round, int fighters ) => Math.Max( 0.25f, 2.6f * MathF.Pow( 0.92f, round - 1 ) / Crowd( fighters ) );

	/// <summary>The boss of a round, "": none.</summary>
	public string BossOf( int round ) => round % 10 == 0 ? Titan : round % 5 == 0 ? Bear : "";

	/// <summary>The bear comes when everybody still has a small gun: less for it, and most of it from their number.</summary>
	public float BossHealth( int round, int fighters ) =>
		(BossOf( round ) == Bear ? 120f + 150f * Math.Max( 1, fighters ) : 350f + 170f * Math.Max( 1, fighters )) * Toughness( round );

	/// <summary>The sort of the i-th zombie of a round; screamers come apart (Screamers).</summary>
	public string KindOf( int round, int i )
	{
		if ( round >= 11 && i % 14 == 6 ) return "Horde Ravager";
		if ( round >= 9 && i % 12 == 4 ) return "Horde Splitter";
		if ( round >= 8 && i % 10 == 2 ) return "Horde Leaper";
		if ( round >= 7 && i % 9 == 8 ) return "Horde Bomber";
		if ( round >= 6 && i % 11 == 10 ) return "Horde Brute";
		if ( round >= 5 && i % 8 == 7 ) return "Horde Spitter";
		if ( round >= 4 && i % 6 == 5 ) return Runt;
		if ( round >= 3 && i % (round >= 8 ? 2 : 3) == 1 ) return "Horde Runner";
		return "Horde Zombie";
	}

	public int Screamers( int round ) => round >= 12 ? 2 : round >= 6 ? 1 : 0;

	/// <summary>Points for a kill; a boss pays everyone.</summary>
	public int Worth( string species, bool head, bool blade )
	{
		if ( species == Bear || species == Titan ) return 500;
		return (blade ? 130 : head ? 100 : 60) + (species == "Horde Brute" || species == "Horde Ravager" ? 60 : 0);
	}

	/// <summary>Meters from the middle to the edge, with that many lamps lit.</summary>
	public float Reach( int area ) => _config.Lamps.Count == 0 ? _config.Radius : _config.Radius * (0.55f + 0.45f * Math.Min( area, _config.Lamps.Count ) / _config.Lamps.Count);

	/// <summary>The ammo somebody carries at most for a gun of that magazine.</summary>
	public int Pockets( int clip ) => Math.Max( 48, clip * 8 );

	/// <summary>What who comes during the game starts with: the guns of the first round are no use later.</summary>
	public int Purse( int round ) => _config.StartPoints + 250 * round;

	/// <summary>A bot's gun: it buys nothing, and never steps back from a zombie. Hence a round or two before a player can pay for it.</summary>
	public string BotGun( int round ) => round >= 6 ? "M4" : round >= 3 ? "MP5A4" : "P250";

	// ------------------------------------------------------------------ small things

	public override string TileNote( RustPlayer player )
	{
		var playing = 0;
		foreach ( var m in _matches ) playing += m.In.Count;
		return playing > 0 ? $"{playing} playing" : "";
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<HordeConfig>();
		_config.Radius = Math.Clamp( _config.Radius, 20f, 150f );
		_data = LoadData<HordeData>();
		_kinds = Kinds();
		foreach ( var kind in _kinds ) Define( kind, 1, 1f );
		// only the box has it
		var m4 = ItemDatabase.Find( "M4" );
		if ( m4 != null )
		{
			var reaper = new PluginItem { Id = Reaper, Base = "M4", Title = "The Reaper", Description = "It came out of the box.", Tint = "#ff3020", PaintModel = true, Tracer = "#ff3020" };
			reaper.Stats["Damage"] = m4.Damage * 2.5f;
			reaper.Stats["DamageMin"] = m4.DamageMin * 2.5f;
			reaper.Stats["ClipSize"] = 40;
			DefineItem( reaper );
		}
		AddCommand( "horde", OnCommand, "Survive the zombies together", false, "join | leave | again | top" );
		AddTile( new PluginTile { Label = "Horde", Command = "/horde", Icon = "waves", Category = "Play", Description = "Zombies, round after round" } );
		List();
		foreach ( var p in Players.ToList() ) GiveOld( p );
		Every( 1f, Tick );
		Every( 0.25f, Beat );
	}

	/// <summary>As it is in a round. Said again just before each one comes: two games may be in different rounds. Whole steps of 5: every other
	/// health would be one more definition kept by the game. A boss is as fast and as strong every time, only tougher.</summary>
	void Define( HordeKind kind, int round, float health )
	{
		var boss = IsBoss( kind.Name );
		var mob = new PluginMob
		{
			Name = kind.Name, Base = kind.From, Health = MathF.Round( health / 5f ) * 5f, Damage = MathF.Round( kind.Damage * (boss ? 1f : Strength( round )) ), Speed = MathF.Round( kind.Speed * (boss ? 1f : Pace( round )) * 20f ) / 20f,
			Scale = kind.Scale, Tint = kind.Tint, Aggressive = "yes", Relentless = true, Rises = true, ThrowDamage = kind.Throws, Spits = kind.Spits, BlastDamage = kind.Blast,
			LeapRange = kind.Leaps, HitsRunning = _config.HitRunningRound > 0 && kind.RunsIn >= 0 && round >= _config.HitRunningRound + kind.RunsIn,
		};
		mob.Loot.Add( new PluginMobLoot { Item = "Cloth", Min = 0, Max = 0 } );   // nothing to butcher
		DefineMob( mob );
	}

	/// <summary>"50 x 9mm Ammo": "50 9mm Ammo" cannot be read.</summary>
	string Pack( HordeItem item ) => item.Amount > 1 ? $"{item.Amount} x {item.Item}" : item.Item;
	string Rounds( int n ) => n == 1 ? "1 round" : $"{n} rounds";
	string Short( string name ) => (name.Length > 16 ? name.Substring( 0, 16 ) : name).Replace( "|", " " );
	int Best( string id ) => _data.Best.ContainsKey( id ) ? _data.Best[id] : 0;
	long Now() => DateTime.UtcNow.Ticks / 10000000L;
	bool Alive( Animal mob ) => mob != null && mob.IsValid && !mob.IsDead;
	bool IsBoss( string species ) => species == Bear || species == Titan;
	float Away( Vector3 a, Vector3 b ) => a.Distance( b ) / 39.37f;
	Vector3 Up( float meters ) => Vector3.Up * meters * 39.37f;
	Vector3 Toward( float yaw, float meters ) => Rotation.FromYaw( yaw ).Forward * meters * 39.37f;
	float YawOf( Vector3 way ) => MathF.Atan2( way.y, way.x ) * 180f / MathF.PI;

	/// <summary>An item of the game, or one of a plugin.</summary>
	ItemDefinition ItemOf( string name )
	{
		var own = ItemVariants.Find( name );
		return own != null ? own : ItemDatabase.Find( name );
	}

	/// <summary>The match this player plays in, null: none.</summary>
	HordeMatch MatchOf( RustPlayer p )
	{
		if ( p == null ) return null;
		foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) && m.Room.Has( p ) ) return m;
		return null;
	}

	/// <summary>Who sees this match: its players, and those who came to watch.</summary>
	List<RustPlayer> Audience( HordeMatch m )
	{
		var all = m.Room.Players;
		foreach ( var p in m.Room.Watchers ) if ( !all.Contains( p ) ) all.Add( p );
		return all;
	}

	/// <summary>Those who can fight now.</summary>
	List<HordePlayer> Standing( HordeMatch m )
	{
		var list = new List<HordePlayer>();
		foreach ( var f in m.In.Values ) if ( !f.Down && !f.P.IsDead ) list.Add( f );
		return list;
	}

	bool Alive( HordeBot b ) => b.Body != null && b.Body.IsValid();

	/// <summary>The bodies of those who can fight now, bots too.</summary>
	List<GameObject> Bodies( HordeMatch m )
	{
		var list = new List<GameObject>();
		foreach ( var f in Standing( m ) ) list.Add( f.P.GameObject );
		foreach ( var b in m.Bots.Values ) if ( Alive( b ) ) list.Add( b.Body.GameObject );
		return list;
	}

	int AliveIn( HordeMatch m )
	{
		var n = 0;
		foreach ( var mob in m.Mobs ) if ( Alive( mob ) ) n++;
		return n;
	}

	void Sound( HordeMatch m, string sound )
	{
		foreach ( var p in Audience( m ) ) PlaySound( p, sound );
	}

	// ------------------------------------------------------------------ the Games window

	/// <summary>The horde in the Games window, with the server's field as first choice.</summary>
	void List()
	{
		var place = PlaceField( Places(), _data.Placed ? ServerField : "" );
		ListGame( new PluginGameInfo
		{
			Title = "Horde", Command = "horde", Icon = "waves", Color = Accent, Description = "Hold out together, round after round. You lose nothing, and come back where you were.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, MinPlayers = 1, MaxPlayers = _config.MaxPlayers,
			Fields = new List<PluginMenuField> { place, new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They join until there are this many fighters. No rewards with them", Type = "slider", Min = 0, Max = _names.Count, Value = _config.Bots.ToString() } }.Concat( SkyFields( "Night" ) ).ToList(),
			Pages = new List<PluginTile>
			{
				new PluginTile { Label = "Best survivors", Icon = "emoji_events", Description = "And the rewards", Command = "/horde top" },
				new PluginTile { Label = "Settings", Icon = "settings", Command = "/horde settings", AdminOnly = true },
			},
		} );
	}

	/// <summary>Who comes during a round watches it, then plays: another game would leave two friends alone.</summary>
	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
			list.Add( new PluginMatch { Id = m.Id, Place = $"{m.Place}, {MapCell( m.Center )}", State = m.State == "over" ? "over" : m.Wave == 0 ? "about to start" : $"round {m.Wave}",
				Players = m.In.Count, MaxPlayers = _config.MaxPlayers, Closed = m.State == "over", Private = m.Private, MayStart = Held( m ) && Opener( m ) == player, Inside = MatchOf( player ) == m, Room = m.Room } );
		return list;
	}

	public override void OnMatchJoin( RustPlayer player, PluginMatch match )
	{
		foreach ( var m in _matches ) if ( m.Id == match.Id ) { Join( player, m ); return; }
	}

	public override void OnMatchLeave( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) { Reply( player, "You are not playing." ); return; }
		var f = m.In[player.SteamId];
		m.Room.Remove( player );
		TakeOut( player, m );
		Reward( m, f, false );
		Reply( player, "Back with your things." );
		CheckStanding( m );
	}

	public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate )
	{
		var why = Refusal( player );
		if ( why != "" ) { Reply( player, why ); return; }
		var m = new HordeMatch { Private = isPrivate, Fill = _config.Bots, Sky = options };
		string fill = options["bots"];   // a typed word: the script engine wants it for an out argument
		int bots;
		if ( int.TryParse( fill, out bots ) ) m.Fill = bots;
		m.Place = options["place"];
		Start( player, m );
	}

	void Start( RustPlayer player, HordeMatch m )
	{
		if ( !Open( m ) ) { Reply( player, "No empty field was found. An admin can place one: /horde here" ); return; }
		Join( player, m );
		if ( m.In.Count == 0 ) Close( m );
	}

	/// <summary>The same game once more; who was in it with them and clicks too joins it.</summary>
	void Again( RustPlayer p )
	{
		var last = _last.ContainsKey( p.SteamId ) ? _last[p.SteamId] : null;
		if ( last == null || MatchOf( p ) != null ) { ShowGames( p ); return; }
		foreach ( var m in _matches ) if ( m.After == last.Id && m.State != "over" && m.In.Count < _config.MaxPlayers ) { Join( p, m ); return; }
		if ( !_config.PlayersCreate && !IsAdmin( p ) ) { PlayGame( p ); return; }
		var why = Refusal( p );
		if ( why != "" ) { Reply( p, why ); return; }
		if ( _matches.Count >= _config.MaxMatches ) { Reply( p, "Too many games are running: join one, or try again later." ); return; }
		_last.Remove( p.SteamId );   // once: no opening one field after the other
		Start( p, new HordeMatch { Private = last.Private, Fill = last.Fill, Sky = last.Sky, Place = last.Place, After = last.Id } );
	}

	// ------------------------------------------------------------------ before the first round

	/// <summary>A private game waits for its friends: who opened it starts it, or 3 minutes do.</summary>
	bool Held( HordeMatch m ) => m.Wave == 0 && m.Private && !m.Together && m.State == "break" && m.Until > RealTime.Now + 10f;

	RustPlayer Opener( HordeMatch m )
	{
		foreach ( var f in m.In.Values ) return f.P;   // in the order they came
		return null;
	}

	/// <summary>Who waits changed: the first of them may start a private game.</summary>
	void Lobby( HordeMatch m )
	{
		if ( m.Wave > 0 ) return;
		foreach ( var f in m.In.Values ) StartCard( f.P, Held( m ) && Opener( m ) == f.P ? m.In.Count : 0, m.Until - RealTime.Now );
	}

	/// <summary>"together": a party is all there in this match, nobody else to wait for. "start": who opened it does not wait any more.</summary>
	public override string OnPluginCall( string method, string[] args )
	{
		foreach ( var m in _matches )
		{
			if ( args.Length == 0 || m.Id != args[0] || m.Wave > 0 || m.State != "break" ) continue;
			if ( method == "start" ) m.Until = RealTime.Now + 3f;
			if ( method == "together" )
			{
				m.Together = true;
				m.Until = RealTime.Now + 10f;
			}
			Lobby( m );
		}
		return null;
	}

	// ------------------------------------------------------------------ commands

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "join" ) PlayGame( p );
		else if ( what == "leave" ) OnMatchLeave( p );
		else if ( what == "again" ) Again( p );
		else if ( what == "top" ) Top( p );
		else if ( what == "settings" && IsAdmin( p ) ) Settings( p, false );
		else if ( what == "here" && IsAdmin( p ) )
		{
			if ( RoomOf( p ) != null ) { Reply( p, "Leave the game first, then type it where the field should be." ); return; }
			_data.Field = p.WorldPosition;
			SetPlace( p, true, "The horde of the next games comes here. /horde join" );
		}
		else if ( what == "random" && IsAdmin( p ) ) SetPlace( p, false, "Each of the next games picks a place at random." );
		else if ( what == "stop" && IsAdmin( p ) )
		{
			var stopped = 0;
			foreach ( var m in _matches )
			{
				if ( m.State == "over" || (RoomOf( p ) != null && RoomOf( p ) != m.Room) ) continue;
				End( m, true );
				stopped++;
			}
			Reply( p, stopped == 0 ? "No game now." : stopped == 1 ? "1 game stopped." : $"{stopped} games stopped." );
		}
		else ShowGames( p );
	}

	void SetPlace( RustPlayer p, bool placed, string text )
	{
		_data.Placed = placed;
		SaveData( _data );
		List();
		Reply( p, text );
		Settings( p, true );
	}

	void Settings( RustPlayer p, bool refresh )
	{
		var menu = new PluginMenu { Title = "Horde settings", Icon = "settings", Color = Accent, Refresh = refresh, KeepOpen = true, Text = "The field is for the next games: those running do not move." };
		menu.Buttons.Add( new PluginMenuButton { Label = "Field here", Icon = "my_location", Selected = _data.Placed, Command = "/horde here" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Random place", Icon = "casino", Selected = !_data.Placed, Command = "/horde random" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Stop the games", Description = "Only the one you are in or watch, if any", Icon = "stop", Command = "/horde stop" } );
		ShowMenu( p, menu );
	}

	void Top( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Best survivors", Icon = "emoji_events", Color = Accent, Text = _data.Best.Count == 0 ? "No round cleared yet." : "Most rounds cleared in one game." };
		menu.Stats.Add( new PluginMenuStat { Label = "My best", Value = Best( p.SteamId ).ToString(), Icon = "military_tech", Color = "#ffd200" } );
		// plain loops: the script engine does not infer LINQ lambdas over KeyValuePair
		var left = new List<string>( _data.Best.Keys );
		for ( var rank = 1; rank <= 10 && left.Count > 0; rank++ )
		{
			var best = left[0];
			foreach ( var id in left ) if ( _data.Best[id] > _data.Best[best] ) best = id;
			left.Remove( best );
			menu.Buttons.Add( new PluginMenuButton { Label = $"{rank}. {(_data.Names.ContainsKey( best ) ? _data.Names[best] : "Unknown")}", Description = Rounds( _data.Best[best] ),
				Icon = rank == 1 ? "emoji_events" : "military_tech", Color = rank == 1 ? "#ffd200" : "", Selected = best == p.SteamId } );
		}
		var m = MatchOf( p );
		foreach ( var reward in _config.Rewards )
			menu.Buttons.Add( new PluginMenuButton { Group = $"Rewards, once every {_config.RewardMinutes} minutes", Label = Pack( reward ), Item = reward.Item, Note = Rounds( reward.Wave ), Selected = m != null && !m.Private && !m.Helped && m.In[p.SteamId].Cleared >= reward.Wave } );
		ShowMenu( p, menu );
	}

	// ------------------------------------------------------------------ the field

	List<string> Places()
	{
		var list = PlaceNames;
		list.Add( OpenField );
		if ( _data.Field != Vector3.Zero ) list.Insert( 0, ServerField );
		return list;
	}

	/// <summary>The room, its field and all there is to buy, until the last player leaves.</summary>
	bool Open( HordeMatch m )
	{
		_lastId++;
		m.Id = _lastId.ToString();
		m.Room = CreateRoom( $"Horde {m.Id}" );
		if ( m.Room == null ) return false;
		m.Room.SetSky( m.Sky );
		m.Room.SetGrass( false );
		m.Room.NoWear = true;
		m.Side = m.Room.AddTeam( "Horde", Accent );
		m.Place = PickPlace( m.Place, Places() );
		var center = FindPlace( m.Place );
		if ( m.Place == ServerField ) center = _data.Field;
		for ( var i = 0; i < 10 && center == null; i++ ) center = m.Room.FreeSpot( RustGameManager.FindSpawnPosition( Scene ), 250f );
		if ( center == null ) { m.Room.Close(); return false; }
		m.Center = center.Value;
		m.Field = m.Room.AddZone( "field", m.Center, Reach( 0 ), 150f );
		m.Field.Gas = Fog;
		m.Field.Solid = "both";
		m.Field.NoRadiation = true;
		m.Field.NoCold = true;
		m.Room.WatchFly = m.Field;
		_matches.Add( m );
		Furnish( m );
		return true;
	}

	/// <summary>The fog, the mobs, the bots, their bodies and all that was placed go with the room; who was watching goes back where they were.</summary>
	void Close( HordeMatch m )
	{
		_matches.Remove( m );
		m.Room.Close();
	}

	Vector3 Spot( HordeMatch m )
	{
		var spot = m.Room.FreeSpot( m.Center, Reach( 0 ) * 0.5f );
		return (spot == null ? m.Center : spot.Value) + Vector3.Up * 10f;
	}

	/// <summary>The world and what is built in it, without who walks there nor what plugins placed.</summary>
	SceneTraceResult Look( HordeMatch m, Vector3 from, Vector3 to ) =>
		RoomTrace.RunIn( Scene.Trace.Ray( from, to ).WithoutTags( "player", "hostilebot", "animal", "zombie", "trigger", "ragdoll", "pluginprop" ), m.Room.Id );

	/// <summary>The wall somebody standing there sees in that direction, if something can hang on it: upright, flat, wide, with a floor before it.</summary>
	HordeSpot WallAt( HordeMatch m, Vector3 from, float yaw )
	{
		var eye = from + Up( 1.3f );
		var hit = Look( m, eye, eye + Toward( yaw, 9f ) );
		if ( !hit.Hit || hit.StartedSolid || hit.Component is Terrain || MathF.Abs( hit.Normal.z ) > 0.1f ) return null;
		var away = hit.Normal.WithZ( 0f ).Normal;
		var across = away.Cross( Vector3.Up );
		for ( var i = 0; i < 4; i++ )
		{
			var at = hit.EndPosition + across * (i % 2 == 0 ? 35f : -35f) + Up( i < 2 ? -0.7f : 0.8f );
			var probe = Look( m, at + away * 20f, at - away * 5f );
			if ( !probe.Hit || probe.StartedSolid || probe.Normal.Dot( away ) < 0.97f || MathF.Abs( probe.Distance - 20f ) > 3f ) return null;
		}
		var floor = Look( m, hit.EndPosition + away * 20f, hit.EndPosition + away * 20f - Up( 2.2f ) );
		if ( !floor.Hit || floor.Normal.z < 0.85f ) return null;
		return new HordeSpot { At = hit.EndPosition.WithZ( floor.EndPosition.z ), Yaw = YawOf( away ), Wall = true };
	}

	/// <summary>The walls of the field a gun can hang on, 5 m apart.</summary>
	List<HordeSpot> WallsOf( HordeMatch m )
	{
		var found = new List<HordeSpot>();
		for ( var i = 0; i < 60 && found.Count < 24; i++ )
		{
			var from = m.Room.FreeSpot( m.Center, _config.Radius - 3f );
			if ( from == null ) continue;
			var turn = Game.Random.Float( 0f, 360f );
			for ( var side = 0; side < 8; side++ )
			{
				var spot = WallAt( m, from.Value, turn + side * 45f );
				if ( spot == null ) continue;
				var near = false;
				foreach ( var other in found ) if ( Away( other.At, spot.At ) < 5f ) near = true;
				if ( !near ) found.Add( spot );
			}
		}
		return found;
	}

	/// <summary>Whether a place is reached with that many lamps lit and not one less, a step from the fog and away from all the rest.</summary>
	bool Fits( HordeMatch m, Vector3 at, int area, float apart )
	{
		var far = Away( at.WithZ( 0f ), m.Center.WithZ( 0f ) );
		if ( far > Reach( area ) - 2.5f || far < (area == 0 ? 5f : Reach( area - 1 ) + 1f) ) return false;
		foreach ( var other in m.Taken ) if ( Away( at, other ) < apart ) return false;
		return true;
	}

	/// <summary>A wall of that part of the field, else a spot in the open, turned to the middle.</summary>
	HordeSpot PlaceFor( HordeMatch m, List<HordeSpot> walls, int area )
	{
		HordeSpot best = null;
		foreach ( var wall in walls )
		{
			if ( !Fits( m, wall.At, area, 4f ) ) continue;
			best = wall;
			break;
		}
		for ( var i = 0; i < 60 && best == null; i++ )
		{
			var free = m.Room.FreeSpot( m.Center, Reach( area ) );
			if ( free != null && Fits( m, free.Value, area, i < 30 ? 7f : 4f ) ) best = new HordeSpot { At = free.Value, Yaw = YawOf( m.Center - free.Value ) };
		}
		if ( best != null ) m.Taken.Add( best.At );
		return best;
	}

	/// <summary>The guns on the walls, the box, the first lamp and a few fires to see them by.</summary>
	void Furnish( HordeMatch m )
	{
		var walls = WallsOf( m );
		foreach ( var wall in _config.Walls )
		{
			var spot = wall.Items.Count == 0 ? null : PlaceFor( m, walls, Math.Min( wall.Area, _config.Lamps.Count ) );
			if ( spot != null ) Hang( m, wall, spot );
		}
		MoveBox( m );
		PlaceLamp( m );
		var middle = m.Room.FreeSpot( m.Center, 5f );
		if ( middle != null ) LightUp( m, middle.Value, 0f );
		// a cold moon over the field: the night alone hides a zombie five steps away
		for ( var i = 0; i < 5; i++ )
			SetLight( m.Room.SpawnProp( "", m.Center + Toward( i * 90f, i == 4 ? 0f : _config.Radius * 0.6f ) + Up( 14f ), 0f, false ), "#4d6a90", 30f, 12f );
		for ( var i = 0; i < 4; i++ )
		{
			var free = m.Room.FreeSpot( m.Center + Toward( i * 90f + 45f, Reach( 0 ) * 0.6f ), 5f );
			if ( free == null || !Fits( m, free.Value, 0, 3f ) ) continue;
			m.Taken.Add( free.Value );
			m.Room.SpawnProp( "models/legacy/barrelred/barrelred.vmdl", free.Value, i * 70f, true );
			// out of its top: a fire starts at the foot of what burns
			var fire = m.Room.SpawnProp( "", free.Value + Up( 1.25f ), 0f, false );
			SetPropFire( fire, 0.4f, false, 0.15f );
			SetLight( fire, "#ff8a30", 10f, 2f );
		}
	}

	/// <summary>What a wall sells, in chalk behind it and with its price; in the open, on a panel of its own.</summary>
	void Hang( HordeMatch m, HordeWall wall, HordeSpot spot )
	{
		var item = wall.Items[0];
		if ( !spot.Wall ) m.Room.SpawnProp( Panel, spot.At, spot.Yaw - 90f, true );   // its planks are on its left side
		var chalk = ItemImage( item, true );
		var gun = wall.AmmoPrice > 0;
		if ( chalk.EndsWith( "_white.png" ) ) m.Room.SpawnPoster( new PluginPoster { Image = chalk, Width = gun ? 1.7f : 0.45f, Opacity = 0.85f }, spot.At + Up( gun ? 1.5f : 1.6f ), Toward( spot.Yaw, 1f ) );
		// the prop itself at the height of the gun: that is where its light comes from
		var prop = m.Room.SpawnProp( "", spot.At + Toward( spot.Yaw, 0.3f ) + Up( 1.45f ), spot.Yaw, false );
		SetPropItem( prop, new PluginFloat { Item = item, Style = "still", Size = gun ? 115f : 40f, Raise = -1.09f + (gun ? 0.05f : 0f) } );
		SetPropSign( prop, new PluginSign { Text = NameOf( wall ), Note = wall.AmmoPrice > 0 ? $"{wall.Price:#,0}, ammo {wall.AmmoPrice:#,0}" : $"{wall.Price:#,0}", Color = "#ffe9c0", Place = "front", Style = "text", Size = 13f, Raise = -0.5f, Meters = 18f } );
		SetPropUse( prop, $"Buy {NameOf( wall )}" );
		SetLight( prop, "#ffd9a0", 5f );
		m.Stations.Add( new HordeStation { Wall = wall, Prop = prop } );
	}

	string NameOf( HordeWall wall ) => wall.Items.Count > 1 ? "Armor" : wall.Amount > 1 ? $"{wall.Amount} x {wall.Items[0]}" : wall.Items[0];

	/// <summary>At the edge of what is open, dark: it opens the next part.</summary>
	void PlaceLamp( HordeMatch m )
	{
		m.Lamp = null;
		if ( m.Area >= _config.Lamps.Count ) return;
		var turn = Game.Random.Float( 0f, 360f );
		for ( var i = 0; i < 24 && m.Lamp == null; i++ )
		{
			var free = m.Room.FreeSpot( m.Center + Toward( turn + i * 45f, Reach( m.Area ) - 6f ), 3f );
			if ( free == null || (i < 16 && !Fits( m, free.Value, m.Area, 4f )) ) continue;
			m.Taken.Add( free.Value );
			m.Lamp = m.Room.SpawnProp( LampOff, free.Value, YawOf( m.Center - free.Value ), true );
			SetPropSign( m.Lamp, new PluginSign { Text = "Push the fog back", Note = $"{_config.Lamps[m.Area]:#,0}", Icon = "lightbulb", Color = "#ffd070", Size = 16f, Meters = 40f } );
			SetPropUse( m.Lamp, $"Light it, {_config.Lamps[m.Area]:#,0} points" );
		}
	}

	/// <summary>The street lamp, and its flame hung at the end of the arm.</summary>
	void LightUp( HordeMatch m, Vector3 at, float yaw )
	{
		m.Room.SpawnProp( LampOff, at, yaw, true );
		SetLight( m.Room.SpawnProp( LampLit, at + Toward( yaw, 0.75f ) + Up( 2.14f ), yaw, false ), "#ffd9a0", 25f, 8f );
	}

	void Light( HordeMatch m, HordePlayer f )
	{
		if ( !Spend( f, _config.Lamps[m.Area] ) ) return;
		var at = m.Lamp.WorldPosition;
		var yaw = m.Lamp.WorldRotation.Yaw();
		RemoveProp( m.Lamp );
		LightUp( m, at, yaw );
		m.Area++;
		m.Field.Shrink( Reach( m.Area ), 5f );
		PlaceLamp( m );
		foreach ( var p in Audience( m ) ) Notify( p, new PluginNotice { Id = "area", Title = "The fog draws back", Icon = "lightbulb", Color = "#ffd070", Seconds = 4f, Sound = "plugin_power_up" } );
	}

	// ------------------------------------------------------------------ points and what they buy

	/// <summary>Earned by a hit or a kill: twice with the bonus.</summary>
	void Earn( HordeMatch m, HordePlayer f, int points )
	{
		if ( RealTime.Now < m.DoubleUntil ) points *= 2;
		f.Points += points;
		f.Gain += points;
	}

	bool Spend( HordePlayer f, int price )
	{
		if ( f.Points < price )
		{
			Notify( f.P, new PluginNotice { Id = "buy", Title = $"{price:#,0} points", Icon = "lock", Color = "#ff5040", Seconds = 2f, Sound = "plugin_error" } );
			return false;
		}
		f.Points -= price;
		PlaySound( f.P, "plugin_cash" );
		return true;
	}

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		var m = MatchOf( player );
		if ( m == null || m.State == "over" || player.IsDead || m.In[player.SteamId].Down ) return;
		var f = m.In[player.SteamId];
		if ( prop == m.Box || prop == m.Shown ) { UseBox( m, f ); return; }
		if ( prop == m.Lamp ) { Light( m, f ); return; }
		foreach ( var s in m.Stations ) if ( s.Prop == prop ) { Buy( f, s.Wall ); return; }
		foreach ( var other in m.In.Values )
		{
			if ( other.Mark != prop || other.Helper != null ) continue;
			Help( other, player.GameObject );
			SetHud( player, "revive", new PluginHudBlock { X = 50, Y = 62, Look = "pill", Icon = "favorite", IconSize = 20, Row = true, Color = "#ff5040", Text = $"Reviving {Short( other.P.DisplayName )}", Bar = 1f, Countdown = ReviveTakes } );
			return;
		}
	}

	/// <summary>The gun, or its ammo alone for who has it.</summary>
	void Buy( HordePlayer f, HordeWall wall )
	{
		var p = f.P;
		var has = true;
		foreach ( var item in wall.Items ) if ( CountItem( p, item ) == 0 ) has = false;
		var first = ItemOf( wall.Items[0] );
		if ( first == null ) return;
		var gun = first.IsFirearm && first.ClipSize > 0;
		if ( has && (first.ArmorSlot != ArmorSlot.None || (gun && wall.AmmoPrice <= 0)) ) { Notify( p, new PluginNotice { Id = "buy", Title = "You have it", Icon = wall.Items[0], Seconds = 2f, Sound = "plugin_error" } ); return; }
		if ( has && gun )
		{
			if ( CountItem( p, first.AmmoItem.Title ) >= Pockets( first.ClipSize ) ) { Notify( p, new PluginNotice { Id = "buy", Title = "Full of ammo", Icon = wall.Items[0], Seconds = 2f, Sound = "plugin_error" } ); return; }
			if ( Spend( f, wall.AmmoPrice ) ) FillAmmo( p );
			return;
		}
		if ( !Spend( f, wall.Price ) ) return;
		foreach ( var item in wall.Items ) Take( p, item, wall.Amount );
		if ( !wall.Heals ) return;
		p.Health = p.MaxHealth;
		p.Bleeding = 0f;
	}

	/// <summary>In their hands: a gun comes loaded, with all the ammo they can carry for it.</summary>
	void Take( RustPlayer p, string name, int amount )
	{
		var item = ItemOf( name );
		if ( item == null ) return;
		if ( !item.IsFirearm || item.ClipSize <= 0 ) { Give( p, name, amount ); return; }
		p.Inventory.Give( item, 1, item.ClipSize );
		FillAmmo( p );
		for ( var slot = 1; slot <= PlayerInventory.BeltSlots; slot++ )
			if ( p.Inventory.Get( PlayerInventory.BeltStart + slot - 1 ).Definition == item ) HoldSlot( p, slot );
	}

	/// <summary>All the ammo they can carry for each of their guns.</summary>
	void FillAmmo( RustPlayer p )
	{
		for ( var slot = 0; slot < PlayerInventory.ArmorStart; slot++ )
		{
			var gun = p.Inventory.Get( slot ).Definition;
			if ( gun == null || !gun.IsFirearm || gun.AmmoItem == null ) continue;
			var missing = Pockets( gun.ClipSize ) - CountItem( p, gun.AmmoItem.Title );
			if ( missing > 0 ) Give( p, gun.AmmoItem.Title, missing );
		}
	}

	// ------------------------------------------------------------------ the mystery box

	/// <summary>Somewhere in what is open, with a light up to the sky. It leaves after a few draws.</summary>
	void MoveBox( HordeMatch m )
	{
		ClearBox( m );
		if ( _config.Box.Count == 0 ) return;
		if ( m.Box != null ) m.Taken.Remove( m.BoxAt );
		RemoveProp( m.Box );
		RemoveProp( m.Beam );
		m.Box = null;
		HordeSpot spot = null;
		for ( var i = 0; i < 4 && spot == null; i++ ) spot = PlaceFor( m, new List<HordeSpot>(), Game.Random.Int( 0, m.Area ) );
		if ( spot == null ) return;
		m.BoxAt = spot.At;
		m.BoxUses = Game.Random.Int( 4, 7 );
		m.Box = m.Room.SpawnProp( "models/legacy/weaponlootbox/weaponlootbox.vmdl", spot.At, spot.Yaw, true );
		SetPropSign( m.Box, new PluginSign { Text = "?", Note = $"{_config.BoxPrice:#,0}", Color = "#ffc870", Style = "text", Size = 45f, Meters = 60f, Glow = 0.6f } );
		SetPropUse( m.Box, $"Mystery box, {_config.BoxPrice:#,0} points" );
		SetLight( m.Box, "#ffb050", 10f, 3f );
		m.Beam = m.Room.SpawnProp( Beam, spot.At, 0f, false );
		SetPropLook( m.Beam, "#ffffff", 0.6f );
	}

	void ClearBox( HordeMatch m )
	{
		RemoveProp( m.Shown );
		m.Shown = null;
		m.BoxFor = "";
		m.BoxItem = "";
	}

	void UseBox( HordeMatch m, HordePlayer f )
	{
		if ( m.BoxFor == "" )
		{
			if ( !Spend( f, _config.BoxPrice ) ) return;
			m.BoxFor = f.P.SteamId;
			m.BoxStops = RealTime.Now + 3.5f;
			m.Shown = m.Room.SpawnProp( "", m.BoxAt + Up( 0.6f ), m.Box.WorldRotation.Yaw(), false );
			m.Room.PlaySound( "plugin_shuffle", m.BoxAt, 40f );
			return;
		}
		if ( m.BoxFor != f.P.SteamId || m.BoxItem == "" ) return;
		Take( f.P, m.BoxItem, m.BoxItem == "F1 Grenade" ? 5 : 1 );
		PlaySound( f.P, "plugin_coin" );
		ClearBox( m );
	}

	/// <summary>Four times a second: what it shows, then what comes out of it, for who paid.</summary>
	void RunBox( HordeMatch m )
	{
		if ( m.BoxFor == "" ) return;
		if ( m.BoxItem != "" )
		{
			if ( RealTime.Now >= m.BoxUntil ) ClearBox( m );
			return;
		}
		if ( RealTime.Now < m.BoxStops )
		{
			SetPropItem( m.Shown, new PluginFloat { Item = _config.Box[Game.Random.Int( 0, _config.Box.Count - 1 )], Style = "still", Size = 80f } );
			return;
		}
		HordePlayer f = m.In.ContainsKey( m.BoxFor ) ? m.In[m.BoxFor] : null;
		m.BoxUses--;
		if ( m.BoxUses < 0 )
		{
			if ( f != null ) f.Points += _config.BoxPrice;
			foreach ( var p in Audience( m ) ) Notify( p, new PluginNotice { Id = "area", Title = "The box has moved", Icon = "help", Color = "#ffc870", Seconds = 4f, Sound = "plugin_warp" } );
			MoveBox( m );
			return;
		}
		var choice = new List<string>();
		foreach ( var item in _config.Box ) if ( f == null || CountItem( f.P, item ) == 0 ) choice.Add( item );
		if ( choice.Count == 0 ) choice.AddRange( _config.Box );
		m.BoxItem = choice[Game.Random.Int( 0, choice.Count - 1 )];
		m.BoxUntil = RealTime.Now + 10f;
		SetPropItem( m.Shown, new PluginFloat { Item = m.BoxItem, Style = "still", Size = 100f } );
		SetPropUse( m.Shown, $"Take {m.BoxItem}" );
		m.Room.PlaySound( "plugin_level", m.BoxAt, 30f );
	}

	// ------------------------------------------------------------------ what the dead leave

	/// <summary>One bonus every fifteen kills or so, never the same twice before all came.</summary>
	void Leave( HordeMatch m, Vector3 at, string kind )
	{
		if ( kind == "" )
		{
			m.DropIn--;
			if ( m.DropIn > 0 ) return;
			m.DropIn = Game.Random.Int( 14, 24 );
			if ( m.Bag.Count == 0 ) m.Bag.AddRange( new List<string> { "ammo", "deadly", "double", "nuke", "health" } );
			kind = m.Bag[Game.Random.Int( 0, m.Bag.Count - 1 )];
			m.Bag.Remove( kind );
		}
		var floor = Look( m, at + Up( 0.5f ), at - Up( 4f ) );
		var foot = floor.Hit ? floor.EndPosition : at;
		var prop = m.Room.SpawnProp( "", foot + Up( 0.4f ), 0f, false );
		SetPropItem( prop, new PluginFloat { Item = kind == "ammo" ? "556 Ammo" : kind == "nuke" ? "Explosive Charge" : kind == "health" ? "Large Medkit" : kind == "deadly" ? "Uber Hatchet" : "M4", Size = 55f, Speed = 120f } );
		SetPropSign( prop, new PluginSign { Text = TitleOf( kind ), Icon = IconOf( kind ), Color = Bonus, Style = "text", Size = 16f, Meters = 45f, Glow = 0.8f } );
		SetLight( prop, Bonus, 6f, 2f );
		m.Drops.Add( new HordeDrop { Kind = kind, Prop = prop, At = foot, Until = RealTime.Now + 25f } );
	}

	string TitleOf( string kind ) => kind == "ammo" ? "Max ammo" : kind == "deadly" ? "Insta-kill" : kind == "double" ? "Double points" : kind == "nuke" ? "Nuke" : "Patch up";
	string IconOf( string kind ) => kind == "ammo" ? "inventory_2" : kind == "deadly" ? "skull" : kind == "double" ? "bolt" : kind == "nuke" ? "warning" : "favorite";

	void PickUp( HordeMatch m )
	{
		for ( var i = m.Drops.Count - 1; i >= 0; i-- )
		{
			var drop = m.Drops[i];
			var taken = false;
			foreach ( var body in Bodies( m ) ) if ( Away( body.WorldPosition, drop.At ) < 1.8f ) taken = true;
			if ( !taken && RealTime.Now < drop.Until ) continue;
			RemoveProp( drop.Prop );
			m.Drops.RemoveAt( i );
			if ( taken ) Use( m, drop );
		}
	}

	void Use( HordeMatch m, HordeDrop drop )
	{
		foreach ( var p in Audience( m ) ) Notify( p, new PluginNotice { Id = "bonus", Title = TitleOf( drop.Kind ), Icon = IconOf( drop.Kind ), Color = Bonus, Seconds = 3f, Sound = drop.Kind == "nuke" ? "explosion" : "plugin_power_up" } );
		if ( drop.Kind == "deadly" ) m.DeadlyUntil = RealTime.Now + 30f;
		if ( drop.Kind == "double" ) m.DoubleUntil = RealTime.Now + 30f;
		if ( drop.Kind == "nuke" )
		{
			m.Room.PlayEffect( new PluginEffect { Name = "Explosion", Scale = 3f }, drop.At );
			foreach ( var mob in m.Mobs ) if ( Alive( mob ) && !IsBoss( mob.SpeciesName ) ) Kill( mob, null );
			if ( Alive( m.Boss ) ) m.Boss.TakeDamage( new RustLegacy.DamageInfo( m.BossHealth * 0.2f, RustLegacy.DamageType.Explosion, null, m.Boss.WorldPosition ) );
			foreach ( var f in m.In.Values ) Earn( m, f, 400 );
		}
		foreach ( var f in new List<HordePlayer>( m.In.Values ) )
		{
			if ( drop.Kind == "health" && f.Mark != null ) Raise( m, f );
			if ( f.Down || f.P.IsDead ) continue;
			if ( drop.Kind == "ammo" ) FillAmmo( f.P );
			if ( drop.Kind != "health" ) continue;
			f.P.Health = f.P.MaxHealth;
			f.P.Bleeding = 0f;
		}
	}

	void Kill( Animal mob, GameObject by ) => mob.TakeDamage( new RustLegacy.DamageInfo( 1000000f, RustLegacy.DamageType.Bullet, by, mob.WorldPosition ) );

	// ------------------------------------------------------------------ in and out of the fight

	/// <summary>In the field again: <paramref name="at"/> and with what they had when they were got up, else anywhere near the middle with the first gun.</summary>
	void Enter( HordeMatch m, HordePlayer f, Vector3? at )
	{
		f.Down = false;
		f.Outside = 0;
		f.BackAt = at;
		if ( at == null ) f.Had = null;
		Unmark( f );
		m.Room.Unwatch( f.P );
		if ( f.P.IsDead ) { Respawn( f.P ); return; }   // fell less than 2 s ago, not watching yet; OnPlayerRespawned equips them
		Equip( f );
		f.P.Teleport( at != null ? at.Value + Vector3.Up * 10f : Spot( m ) );
	}

	void Equip( HordePlayer f )
	{
		var p = f.P;
		p.Inventory.Clear();
		p.Bleeding = 0f;
		p.Health = f.Had != null ? p.MaxHealth * 0.5f : p.MaxHealth;
		if ( f.Had != null ) RestoreInventory( p, f.Had );
		else foreach ( var item in _config.StartKit ) Take( p, item.Item, item.Amount );
		f.Had = null;
		HoldSlot( p, 1 );
	}

	/// <summary>Who fell: what a teammate uses to get them up.</summary>
	void Mark( HordeMatch m, HordePlayer f )
	{
		f.FellAt = f.P.WorldPosition;
		f.FallenUntil = RealTime.Now + _config.ReviveSeconds;
		f.Mark = m.Room.SpawnProp( "", f.FellAt + Up( 0.5f ), 0f, false );
		SetPropItem( f.Mark, new PluginFloat { Item = "Large Medkit", Size = 45f } );
		SetPropSign( f.Mark, new PluginSign { Text = Short( f.P.DisplayName ), Icon = "favorite", Color = "#ff5040", Style = "text", Size = 16f, Meters = 80f, Glow = 0.8f } );
		SetPropUse( f.Mark, $"Revive {Short( f.P.DisplayName )}" );
		SetLight( f.Mark, "#ff4030", 6f, 2f );
	}

	void Unmark( HordePlayer f )
	{
		RemoveProp( f.Mark );
		f.Mark = null;
		f.Helper = null;
	}

	void Help( HordePlayer f, GameObject by )
	{
		f.Helper = by;
		f.HelpedSince = RealTime.Now;
	}

	void Raise( HordeMatch m, HordePlayer f )
	{
		Enter( m, f, f.FellAt );
		foreach ( var p in Audience( m ) ) Notify( p, new PluginNotice { Id = "down", Title = $"{Short( f.P.DisplayName )} is up", Icon = "favorite", Color = Bonus, Seconds = 3f, Sound = "plugin_level" } );
	}

	/// <summary>Four times a second: who gets somebody up stays beside them for three seconds. A bot has nothing to press: it is enough that it comes.</summary>
	void RunFallen( HordeMatch m )
	{
		foreach ( var f in new List<HordePlayer>( m.In.Values ) )
		{
			if ( f.Mark == null ) continue;
			var bodies = Bodies( m );
			if ( f.Helper != null )
			{
				if ( !bodies.Contains( f.Helper ) || Away( f.Helper.WorldPosition, f.FellAt ) > 3f ) f.Helper = null;
				else if ( RealTime.Now - f.HelpedSince >= ReviveTakes ) Raise( m, f );
				continue;
			}
			if ( RealTime.Now >= f.FallenUntil ) { Unmark( f ); continue; }
			foreach ( var b in m.Bots.Values )
				if ( Alive( b ) && b.Helps && Away( b.Body.WorldPosition, f.FellAt ) < 2.5f ) { Help( f, b.Body.GameObject ); break; }
		}
	}

	// ------------------------------------------------------------------ the rounds

	int FightersIn( HordeMatch m ) => m.In.Count + m.Bots.Count;

	void StartWave( HordeMatch m )
	{
		m.Wave++;
		m.State = "wave";
		m.Since = RealTime.Now;
		m.NextAt = RealTime.Now + 2f;
		m.FewSince = 0f;
		m.Screams = 0;
		m.Torn.Clear();
		if ( m.Bots.Count > 0 ) m.Helped = true;
		var count = CountOf( m.Wave, FightersIn( m ) );
		for ( var i = 0; i < count; i++ ) m.Coming.Add( KindOf( m.Wave, i ) );
		for ( var i = 1; i <= Screamers( m.Wave ); i++ ) m.Coming.Insert( m.Coming.Count * i / 3, "Horde Screamer" );
		var boss = BossOf( m.Wave );
		if ( boss != "" )
		{
			m.BossHealth = BossHealth( m.Wave, FightersIn( m ) );
			m.Coming.Insert( 0, boss );
			m.Room.SetWeather( "storm" );
			m.Room.NotifyAll( new PluginNotice { Id = "wave", Style = "banner", Place = "top", Title = boss == Bear ? "The giant bear" : "The titan", Icon = boss == Bear ? "pets" : "skull", Color = "#ff5040", Seconds = 5f, Sound = "plugin_siren" } );
		}
		else Sound( m, "plugin_horn" );
		if ( m.Wave == 1 ) foreach ( var f in m.In.Values ) StartCard( f.P, 0 );
	}

	/// <summary>The last of them is dead: the fallen come back, a few seconds to breathe and to buy.</summary>
	void EndWave( HordeMatch m )
	{
		m.State = "break";
		m.Until = RealTime.Now + _config.PauseSeconds;
		if ( BossOf( m.Wave ) != "" ) m.Room.SetWeather( "clear" );
		Sweep( m );
		Sound( m, "plugin_gong" );
		foreach ( var f in new List<HordePlayer>( m.In.Values ) )
		{
			if ( !f.Down )
			{
				f.Cleared++;
				if ( !m.Private && !m.Helped && f.Cleared > Best( f.P.SteamId ) ) _data.Best[f.P.SteamId] = f.Cleared;
			}
			if ( f.Down || f.P.IsDead ) Enter( m, f, null );
		}
		SaveData( _data );
		foreach ( var b in m.Bots.Values ) if ( Alive( b ) ) Arm( m, b.Body );
	}

	// ------------------------------------------------------------------ bots

	/// <summary>Between two rounds: bots join or leave until there are enough fighters, and those who fell come back.</summary>
	void FillBots( HordeMatch m )
	{
		if ( m.Wave > 0 && !m.Helped ) return;   // played without them so far: one would take the players' rewards
		var left = _config.MaxBots;
		foreach ( var other in _matches ) if ( other != m ) left -= other.Bots.Count;
		var wanted = Math.Max( 0, Math.Min( left, Math.Min( m.Fill - m.In.Count, _names.Count ) ) );
		foreach ( var name in _names )
		{
			if ( m.Bots.Count > wanted && m.Bots.ContainsKey( name ) )
			{
				RemoveBot( m.Bots[name].Body );
				m.Bots.Remove( name );
			}
			else if ( m.Bots.Count < wanted && !m.Bots.ContainsKey( name ) ) m.Bots[name] = new HordeBot();
			if ( !m.Bots.ContainsKey( name ) || Alive( m.Bots[name] ) ) continue;
			DefineBot( new PluginBot { Name = name, Behavior = "fighter", Range = Reach( m.Area ) * 0.95f, Accuracy = _config.BotAccuracy, Team = "Horde", HuntsMobs = true, Health = 250f } );
			var bot = m.Room.SpawnBot( name, Spot( m ), Game.Random.Float( 0f, 360f ) );
			m.Bots[name].Body = bot;
			if ( bot == null ) continue;
			bot.Home = m.Center;
			bot.Field = m.Field;
			m.Side.Add( bot );
			Arm( m, bot );
		}
	}

	/// <summary>In good health, with the gun a player has by that round.</summary>
	void Arm( HordeMatch m, HostileBot bot )
	{
		var gun = BotGun( m.Wave + 1 );
		var kit = new Dictionary<string, int>();
		kit[gun] = 1;
		kit[gun == "M4" ? "556 Ammo" : "9mm Ammo"] = 250;
		kit["Hatchet"] = 1;
		if ( m.Wave >= 7 ) kit["Kevlar Vest"] = 1;
		EquipBot( bot, kit );
		bot.Health = bot.MaxHealth;
	}

	/// <summary>The nearest bot runs to each of the fallen.</summary>
	void SendBots( HordeMatch m )
	{
		foreach ( var b in m.Bots.Values )
		{
			if ( !b.Helps ) continue;
			b.Helps = false;
			if ( !Alive( b ) ) continue;
			b.Body.GoTo = null;
			b.Body.Rush = false;
		}
		foreach ( var f in m.In.Values )
		{
			if ( f.Mark == null ) continue;
			HordeBot best = null;
			foreach ( var b in m.Bots.Values )
				if ( Alive( b ) && !b.Helps && (best == null || Away( b.Body.WorldPosition, f.FellAt ) < Away( best.Body.WorldPosition, f.FellAt )) ) best = b;
			if ( best == null ) continue;
			best.Helps = true;
			best.Body.GoTo = f.FellAt;
			best.Body.Rush = true;
		}
	}

	HordeMatch MatchOf( HostileBot bot )
	{
		foreach ( var m in _matches ) if ( bot != null && bot.PluginName != null && m.Bots.ContainsKey( bot.PluginName ) && m.Bots[bot.PluginName].Body == bot ) return m;
		return null;
	}

	HostileBot BotOf( GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		return attacker.Components.GetInAncestorsOrSelf<HostileBot>();
	}

	/// <summary>Only the horde hurts them.</summary>
	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		return m.State != "over" && (info.Attacker == null || !info.Attacker.IsValid() || info.Attacker.Components.GetInAncestorsOrSelf<RustPlayer>() == null);
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return;
		bot.Inventory.Clear();   // no bag
		m.Bots[bot.PluginName].Body = null;
		m.Room.NotifyAll( new PluginNotice { Id = "down", Title = $"{bot.DisplayName} is down", Icon = "favorite", Color = "#ff5040", Seconds = 3f } );
		After( 0f, () => { if ( _matches.Contains( m ) ) CheckStanding( m ); } );
	}

	// ------------------------------------------------------------------ the clock

	/// <summary>Every second.</summary>
	void Tick()
	{
		foreach ( var m in _matches.ToList() )
		{
			var gone = false;
			foreach ( var f in new List<HordePlayer>( m.In.Values ) )
			{
				if ( m.Room.Has( f.P ) ) continue;   // else taken out of the room by something else
				TakeOut( f.P, m );
				gone = true;
			}
			if ( gone ) CheckStanding( m );
			if ( m.State != "over" && _matches.Contains( m ) ) Run( m );
		}
		foreach ( var p in Players.ToList() )
			if ( _shown.ContainsKey( $"{p.SteamId} round" ) && RoomOf( p ) == null ) HideHud( p );   // who stopped watching
	}

	/// <summary>Four times a second: what a player waits for.</summary>
	void Beat()
	{
		foreach ( var m in _matches.ToList() )
		{
			if ( m.State != "over" )
			{
				PayShots( m );
				RunBox( m );
				RunFallen( m );
				PickUp( m );
				if ( m.State == "wave" ) SendNext( m );
			}
			foreach ( var p in Audience( m ) ) ShowHud( m, p );
		}
	}

	void Run( HordeMatch m )
	{
		if ( m.State == "break" )
		{
			FillBots( m );
			if ( RealTime.Now >= m.Until ) StartWave( m );
		}
		else
		{
			var left = AliveIn( m );
			if ( m.Coming.Count == 0 && left <= 3 )
			{
				if ( m.FewSince == 0f ) m.FewSince = RealTime.Now;
				// long enough to buy something; not to wait for ever on one that fell in a hole
				if ( left > 0 && RealTime.Now - m.FewSince > 150f ) foreach ( var mob in m.Mobs ) if ( Alive( mob ) ) Kill( mob, null );
				if ( left == 0 ) EndWave( m );
			}
			Scream( m );
			SendBots( m );
		}
		HoldMobs( m );
		ShowLast( m );
		KeepFewCorpses( m, 12 );
		m.Rows.Clear();
		foreach ( var f in m.In.Values )
		{
			m.Rows[f.P.SteamId] = $"{Short( f.P.DisplayName )}|{(f.Down ? "<color=#ff5040>down</color>" : $"{f.Points:#,0}")}";
			if ( !f.Down && !f.P.IsDead && f.P.Health < 30f ) PlaySound( f.P, "plugin_heart" );
			// another plugin moved them: back to the game (3 s: a teleport takes a moment to show here)
			f.Outside = f.Down || f.P.IsDead || m.Field.Contains( f.P.WorldPosition ) ? 0 : f.Outside + 1;
			if ( f.Outside < 3 ) continue;
			f.Outside = 0;
			f.P.Teleport( Spot( m ) );
		}
		foreach ( var name in m.Bots.Keys ) m.Rows[name] = $"{name}|{(Alive( m.Bots[name] ) ? $"{m.Bots[name].Kills}" : "<color=#ff5040>down</color>")}";
	}

	/// <summary>The next of the round, when it is time and there is room: an even share of MaxAliveAll for each match, or the first ones would leave
	/// nothing to the others.</summary>
	void SendNext( HordeMatch m )
	{
		if ( m.Coming.Count == 0 || RealTime.Now < m.NextAt ) return;
		if ( AliveIn( m ) >= Math.Min( _config.MaxAlive, Math.Max( 1, _config.MaxAliveAll / _matches.Count ) ) ) return;
		var all = 0;
		foreach ( var other in _matches ) all += AliveIn( other );
		if ( all >= _config.MaxAliveAll ) return;
		var name = m.Coming[0];
		var torn = name == Runt && m.Torn.Count > 0;
		var spot = torn ? m.Torn[0] : GraveNear( m );
		if ( spot == null ) return;
		m.Coming.RemoveAt( 0 );
		if ( torn ) m.Torn.RemoveAt( 0 );
		m.NextAt = RealTime.Now + (torn ? 0f : Gap( m.Wave, FightersIn( m ) ));
		foreach ( var kind in _kinds ) if ( kind.Name == name ) Define( kind, m.Wave, IsBoss( name ) ? m.BossHealth : kind.Health * Toughness( m.Wave ) );
		var born = m.Room.SpawnMob( name, spot.Value + Vector3.Up * 10f );
		if ( born == null ) return;
		m.Mobs.Add( born );
		if ( IsBoss( name ) ) m.Boss = born;
	}

	/// <summary>Where one comes out: near enough to be seen doing it, not under somebody's feet.</summary>
	Vector3? GraveNear( HordeMatch m )
	{
		Vector3? best = null;
		var bestGap = 100000f;
		var bodies = Bodies( m );
		for ( var i = 0; i < 5; i++ )
		{
			var spot = m.Room.FreeSpot( m.Center, Reach( m.Area ) + 4f );   // some come out of the fog
			if ( spot == null ) continue;
			var near = 1000f;
			foreach ( var body in bodies ) near = Math.Min( near, Away( body.WorldPosition, spot.Value ) );
			var gap = near < 9f ? 1000f - near : near;
			if ( gap >= bestGap ) continue;
			bestGap = gap;
			best = spot;
		}
		return best;
	}

	/// <summary>A screamer that sees somebody calls four more, until it is dead.</summary>
	void Scream( HordeMatch m )
	{
		foreach ( var mob in m.Mobs )
		{
			if ( !Alive( mob ) || mob.SpeciesName != "Horde Screamer" || m.Screams >= 6 ) continue;
			var id = mob.Id.ToString();
			var near = false;
			foreach ( var body in Bodies( m ) ) if ( Away( body.WorldPosition, mob.WorldPosition ) < 18f ) near = true;
			if ( !near || (m.ScreamAt.ContainsKey( id ) && RealTime.Now < m.ScreamAt[id]) ) continue;
			m.ScreamAt[id] = RealTime.Now + 12f;
			m.Screams++;
			for ( var i = 0; i < 4; i++ ) m.Coming.Insert( 0, "Horde Runner" );
			m.NextAt = 0f;
			m.Room.PlaySound( "zombie_alert", mob.WorldPosition, 80f );
			m.Room.PlayEffect( new PluginEffect { Image = "ring", Color = "#b48cff", Count = 3, Size = 4f, Life = 1f, Speed = 0.2f }, mob.WorldPosition + Up( 1.7f ) );
		}
	}

	/// <summary>None far out in the fog, nor down a hole. One held back by a wall digs its way to them by itself (Relentless).</summary>
	void HoldMobs( HordeMatch m )
	{
		foreach ( var mob in m.Mobs )
		{
			if ( !Alive( mob ) || Away( mob.WorldPosition, m.Center ) < Reach( m.Area ) + 15f ) continue;
			var spot = GraveNear( m );
			if ( spot != null ) mob.WorldPosition = spot.Value + Vector3.Up * 10f;
		}
	}

	/// <summary>The last three of a round are outlined through everything: nobody looks for them for a minute.</summary>
	void ShowLast( HordeMatch m )
	{
		var few = m.State == "wave" && m.Coming.Count == 0 && AliveIn( m ) <= 3;
		if ( !few && !m.Marked ) return;
		m.Marked = few;
		foreach ( var mob in m.Mobs )
		{
			if ( mob == null || !mob.IsValid ) continue;
			foreach ( var p in Audience( m ) )
			{
				if ( few && Alive( mob ) ) SetGlow( p, mob.Id.ToString(), mob.GameObject, new PluginGlow { Color = "#ff5040", Fill = 0.15f, ThroughWalls = true } );
				else RemoveGlow( p, mob.Id.ToString() );
			}
		}
	}

	/// <summary>A zombie's body stays 5 minutes: a long game would pile up hundreds.</summary>
	void KeepFewCorpses( HordeMatch m, int most )
	{
		var corpses = new List<PlayerCorpse>();
		foreach ( var corpse in Scene.GetAllComponents<PlayerCorpse>() ) if ( RoomOf( corpse.GameObject ) == m.Room ) corpses.Add( corpse );
		for ( var i = 0; i < corpses.Count - most; i++ ) corpses[i].GameObject.Destroy();
	}

	/// <summary>Takes the dead away.</summary>
	void Sweep( HordeMatch m )
	{
		for ( var i = m.Mobs.Count - 1; i >= 0; i-- )
		{
			if ( Alive( m.Mobs[i] ) ) continue;
			if ( m.Mobs[i] != null && m.Mobs[i].IsValid ) m.Mobs[i].GameObject.Destroy();
			m.Mobs.RemoveAt( i );
		}
		m.ScreamAt.Clear();
	}

	// ------------------------------------------------------------------ hits

	/// <summary>A shot or a blow leaves at a zombie: worth points if it has lost health a moment later. No hook tells a plugin of a hit on a mob.</summary>
	public override void OnAttack( RustPlayer player, ItemDefinition item )
	{
		var m = MatchOf( player );
		if ( m == null || m.State != "wave" || item == null ) return;
		var aim = Aim( player, item.IsFirearm ? 100f : 4f );
		if ( aim == null || aim.Target == null ) return;
		var mob = aim.Target.Components.GetInAncestorsOrSelf<Animal>();
		if ( Alive( mob ) && m.Mobs.Contains( mob ) ) m.Shots.Add( new HordeShot { By = m.In[player.SteamId], Mob = mob, Health = mob.Health, Until = RealTime.Now + 0.8f } );
	}

	void PayShots( HordeMatch m )
	{
		for ( var i = m.Shots.Count - 1; i >= 0; i-- )
		{
			var shot = m.Shots[i];
			if ( Alive( shot.Mob ) && shot.Mob.Health > shot.Health - 0.5f && RealTime.Now < shot.Until ) continue;   // the bullet is still on its way
			m.Shots.RemoveAt( i );
			var dead = !Alive( shot.Mob );
			if ( dead )
			{
				// the kill pays by itself, the shots just before it do not: all but one
				var other = false;
				foreach ( var before in m.Shots ) if ( before.Mob == shot.Mob ) other = true;
				if ( !other ) continue;
			}
			else if ( shot.Mob.Health > shot.Health - 0.5f ) continue;
			Earn( m, shot.By, 10 );
			if ( !dead && RealTime.Now < m.DeadlyUntil && shot.Mob != m.Boss && !shot.By.P.IsDead ) Kill( shot.Mob, shot.By.P.GameObject );
		}
	}

	public override void OnAnimalKilled( string kind, string species, Vector3 position, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		if ( !species.StartsWith( "Horde " ) ) return;
		var bot = BotOf( info.Attacker );
		var m = bot != null ? MatchOf( bot ) : MatchOf( killer );
		if ( m == null ) return;
		var worth = Worth( species, info.Bone == "Head", info.Type == RustLegacy.DamageType.Melee );
		if ( bot != null ) m.Bots[bot.PluginName].Kills++;
		else
		{
			m.In[killer.SteamId].Kills++;
			if ( !IsBoss( species ) ) Earn( m, m.In[killer.SteamId], worth );
		}
		if ( species == "Horde Splitter" && m.State == "wave" )
		{
			for ( var i = 0; i < 3; i++ )
			{
				m.Coming.Insert( 0, Runt );
				m.Torn.Add( position + Toward( i * 120f, 0.7f ) );
			}
			m.NextAt = 0f;
		}
		if ( !IsBoss( species ) ) { Leave( m, position, "" ); return; }
		foreach ( var f in m.In.Values ) Earn( m, f, worth );
		Leave( m, position, "ammo" );
		Sound( m, "plugin_win" );
	}

	// ------------------------------------------------------------------ the screen

	/// <summary>Sends a block only when it is not what the player sees already.</summary>
	void Put( RustPlayer p, string id, string what, PluginHudBlock block )
	{
		var key = $"{p.SteamId} {id}";
		if ( _shown.ContainsKey( key ) && _shown[key] == what ) return;
		_shown[key] = what;
		SetHud( p, id, block );
	}

	void Drop( RustPlayer p, string id )
	{
		if ( _shown.Remove( $"{p.SteamId} {id}" ) ) RemoveHud( p, id );
	}

	/// <summary>Four times a second, for a player or who came to watch: the round in blood at the bottom left, under the chat, the points beside it, the
	/// bonuses, the boss. No sentence.</summary>
	void ShowHud( HordeMatch m, RustPlayer p )
	{
		var me = m.In.ContainsKey( p.SteamId ) ? m.In[p.SteamId] : null;
		// it beats between two rounds and as one begins
		var beats = m.Wave > 0 && (m.State == "break" || RealTime.Now - m.Since < 4f);
		// its color in the text itself: the HUD turns a line that changes lime for a moment
		Put( p, "round", $"{m.Wave} {beats}", new PluginHudBlock { X = 2, Y = 100, Text = m.Wave == 0 ? "" : $"<color={Blood}>{m.Wave}</color>", Animation = beats ? "pulse" : "none", TextCss = "font-size: 96px; font-weight: 900; line-height: 84px; text-shadow: 0 0 14px #000000" } );
		if ( me != null )
		{
			Put( p, "points", $"{me.Points}", new PluginHudBlock { X = 9, Y = 98, Text = $"{me.Points:#,0}", Animation = "none", TextCss = "font-size: 34px; font-weight: 800; color: #f2ead8; text-shadow: 0 0 6px #000000" } );
			if ( me.Gain > 0 ) SetHud( p, "gain", new PluginHudBlock { X = 15, Y = 98, Text = $"+{me.Gain}", Countdown = 1.2f, Animation = "slide", TextCss = "font-size: 24px; font-weight: 800; color: #ffd23a; text-shadow: 0 0 6px #000000" } );
			me.Gain = 0;
		}
		var rows = new List<string>();
		foreach ( var id in m.Rows.Keys ) if ( id != p.SteamId && rows.Count < 9 ) rows.Add( m.Rows[id] );
		if ( rows.Count == 0 ) Drop( p, "team" );
		else Put( p, "team", string.Join( ";", rows ), new PluginHudBlock { X = 99, Y = 62, Rows = rows, Animation = "none" } );
		Bonuses( p, "deadly", m.DeadlyUntil, 44 );
		Bonuses( p, "double", m.DoubleUntil, 56 );
		if ( m.Wave > 0 || m.State == "over" ) Drop( p, "start" );
		else Put( p, "start", $"{m.Until} {Held( m )}", new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "waves", IconSize = 20, Row = true, Color = Accent, Text = Held( m ) ? "Waiting for your friends" : "{time}", Countdown = Math.Max( 1f, m.Until - RealTime.Now ) } );
		if ( !Alive( m.Boss ) ) { Drop( p, "boss" ); return; }
		var percent = Math.Max( 1, (int)MathF.Ceiling( m.Boss.Health / m.BossHealth * 100f) );
		var bear = m.Boss.SpeciesName == Bear;
		Put( p, "boss", $"{percent}", new PluginHudBlock { X = 50, Y = 9, Look = "card", Icon = bear ? "pets" : "skull", IconSize = 24, Row = true, Color = "#ff5040", Text = bear ? "<b>Giant bear</b>" : "<b>Titan</b>", Bar = percent / 100f, BarCss = "width: 320px" } );
	}

	void Bonuses( RustPlayer p, string kind, float until, float x )
	{
		if ( RealTime.Now >= until ) { Drop( p, kind ); return; }
		Put( p, kind, $"{until}", new PluginHudBlock { X = x, Y = 88, Icon = IconOf( kind ), IconSize = 40, Color = Bonus, Text = "{time}", Countdown = until - RealTime.Now, TextCss = "font-size: 22px; font-weight: 800; text-shadow: 0 0 6px #000000" } );
	}

	void HideHud( RustPlayer p )
	{
		foreach ( var id in _blocks )
		{
			_shown.Remove( $"{p.SteamId} {id}" );
			RemoveHud( p, id );
		}
	}

	// ------------------------------------------------------------------ the end

	/// <summary>A player or a bot fell, or is gone. The bots alone can still clear the round: the fallen then come back.</summary>
	void CheckStanding( HordeMatch m )
	{
		if ( m.In.Count == 0 ) Close( m );
		else if ( m.State == "wave" && Bodies( m ).Count == 0 ) End( m, false );
	}

	void End( HordeMatch m, bool stopped )
	{
		m.State = "over";
		foreach ( var f in m.In.Values ) Unmark( f );
		foreach ( var p in Audience( m ) )
		{
			var text = "";
			if ( m.In.ContainsKey( p.SteamId ) )
			{
				var f = m.In[p.SteamId];
				text = $"{Rounds( f.Cleared )} cleared, {f.Kills} {(f.Kills == 1 ? "kill" : "kills")}. ";
				if ( !stopped && MatchIn( "party", p ) == null ) _last[p.SteamId] = m;   // an evening goes on with its own window
			}
			Notify( p, new PluginNotice { Id = "wave", Style = "banner", Place = "top", Title = stopped ? "An admin stopped the game" : $"The horde won at round {m.Wave}", Text = text + "Back home in {time}", Icon = "emoji_events", Color = "#ff5040", Seconds = 7f, Sound = "plugin_lose" } );
		}
		if ( m.Wave >= 5 && !stopped && !m.Private && !m.Helped ) Broadcast( $"The <color={Accent}>horde</color> won at round {m.Wave}." );
		var scores = new Dictionary<string, int>();
		foreach ( var f in m.In.Values ) scores[f.P.SteamId] = f.Cleared * 10000 + Math.Min( f.Kills, 9999 );   // the rounds first, then the kills
		if ( !stopped ) MatchOver( m.Id, scores );
		After( 7f, () => { if ( _matches.Contains( m ) ) Finish( m ); } );
	}

	void Finish( HordeMatch m )
	{
		foreach ( var f in new List<HordePlayer>( m.In.Values ) )
		{
			m.Room.Remove( f.P );
			TakeOut( f.P, m );
			Reward( m, f, false );
			if ( _last.ContainsKey( f.P.SteamId ) && _last[f.P.SteamId] == m ) Result( m, f );
		}
		Close( m );
	}

	/// <summary>At home, with the button to go again.</summary>
	void Result( HordeMatch m, HordePlayer f )
	{
		var counts = !m.Private && !m.Helped;
		var menu = new PluginMenu { Title = $"The horde won at round {m.Wave}", Icon = "waves", Color = Accent, Text = counts ? "" : m.Helped ? "With bots, nothing counts for the best survivors." : "A private game does not count for the best survivors." };
		menu.Stats.Add( new PluginMenuStat { Label = "Rounds cleared", Value = f.Cleared.ToString(), Icon = "waves", Color = Accent } );
		menu.Stats.Add( new PluginMenuStat { Label = "Kills", Value = f.Kills.ToString(), Icon = "my_location", Color = "#ff5040" } );
		menu.Stats.Add( new PluginMenuStat { Label = "My best", Value = Best( f.P.SteamId ).ToString(), Icon = "military_tech", Color = "#ffd200" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Play again", Icon = "restart_alt", Color = Accent, Bottom = true, Command = "/horde again" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Best survivors", Icon = "emoji_events", Bottom = true, Command = "/horde top" } );
		ShowMenu( f.P, menu );
	}

	/// <summary>Once they are out of the room, with their own things. <paramref name="gone"/>: they leave the server, the game keeps those
	/// for its save and a prize given now would be lost: it waits for their return.</summary>
	void Reward( HordeMatch m, HordePlayer f, bool gone )
	{
		var earned = false;
		foreach ( var reward in _config.Rewards ) if ( f.Cleared >= reward.Wave ) earned = true;
		if ( m.Private || m.Helped || !earned ) return;
		var id = f.P.SteamId;
		var wait = _data.Rewarded.ContainsKey( id ) ? _data.Rewarded[id] + _config.RewardMinutes * 60L - Now() : 0L;
		if ( wait > 0 ) { Reply( f.P, $"Your next horde rewards are {wait / 60 + 1} min away." ); return; }
		_data.Rewarded[id] = Now();
		_data.Owed[id] = new HordeOwed { Cleared = f.Cleared, Wipe = LastWipe() };
		SaveData( _data );
		if ( !gone ) PayOwed( f.P );
	}

	void PayOwed( RustPlayer p )
	{
		if ( p.IsDead || Playing( p ) != "" || !_data.Owed.ContainsKey( p.SteamId ) ) return;
		var owed = _data.Owed[p.SteamId];
		_data.Owed.Remove( p.SteamId );
		SaveData( _data );
		if ( owed.Wipe != LastWipe() ) return;
		var given = "";
		foreach ( var reward in _config.Rewards )
		{
			if ( owed.Cleared < reward.Wave ) continue;
			Pay( p, reward.Item, reward.Amount );
			given += (given == "" ? "" : ", ") + Pack( reward );
		}
		Notify( p, new PluginNotice { Title = $"{Rounds( owed.Cleared )} cleared", Text = given, Icon = "emoji_events", Color = "#ffd200", Seconds = 8f, Sound = "plugin_win" } );
	}

	/// <summary>In their own inventory; what does not fit falls in a bag at their feet (SavedPosition: where they were just sent back
	/// to, their body gets there a moment later).</summary>
	void Pay( RustPlayer p, string item, int amount )
	{
		var left = Give( p, item, amount );
		if ( left > 0 ) Give( SpawnLootBag( WorldSave.SavedPosition( p ), "Your prize", "", 600f ), item, left );
	}

	// ------------------------------------------------------------------ in and out

	/// <summary>Why this player cannot come in now; "" when they can.</summary>
	string Refusal( RustPlayer p )
	{
		var why = CannotPlay( p );
		if ( why != "" ) return why;
		var blocked = CallPlugin( "RaidBlock", "blocked", p.SteamId );
		return blocked == null || blocked == "" || blocked == "0" ? "" : "Not during a raid.";
	}

	void Join( RustPlayer p, HordeMatch m )
	{
		var why = Refusal( p );
		if ( why != "" ) { Reply( p, why ); return; }
		if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); return; }   // the game keeps their things and gives them back
		CloseMenu( p );
		_data.Names[p.SteamId] = p.DisplayName;
		SaveData( _data );
		m.In[p.SteamId] = new HordePlayer { P = p, Points = Purse( m.Wave ) };
		m.Side.Add( p );
		if ( m.State == "wave" )
		{
			m.In[p.SteamId].Down = true;
			p.Teleport( Spot( m ) );
			m.Room.Watch( p );
			Notify( p, new PluginNotice { Title = $"Round {m.Wave} is on", Text = "You fight from the next one", Icon = "waves", Color = Accent, Seconds = 6f } );
			return;
		}
		Enter( m, m.In[p.SteamId], null );
		if ( m.Wave == 0 )
		{
			// the first one sets the clock; a server where everybody is here already has nobody to wait for
			if ( m.In.Count == 1 ) m.Until = RealTime.Now + (m.Private ? 180f : _config.FirstWaveSeconds);
			if ( Players.Count() <= m.In.Count ) m.Until = Math.Min( m.Until, RealTime.Now + _config.PauseSeconds );
			Lobby( m );
		}
		// once a minute at most: joining and leaving in a loop must not fill the chat
		if ( m.Private || m.In.Count > 1 || RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		var text = $"<b>{p.DisplayName}</b> faces the <color={Accent}>horde</color> in {MapCell( m.Center )}.";
		Broadcast( $"{text} <b>/horde join</b> to play." );
		foreach ( var other in Players )
			if ( !other.IsDead && Playing( other ) == "" && RoomOf( other ) == null ) Notify( other, new PluginNotice { Id = "invite", Title = "Horde", Text = text, Icon = "waves", Color = Accent, Seconds = 12f, Accept = $"/games join horde {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
	}

	/// <summary>No more part of the game: their HUD goes.</summary>
	void TakeOut( RustPlayer p, HordeMatch m )
	{
		if ( m.In.ContainsKey( p.SteamId ) ) Unmark( m.In[p.SteamId] );
		m.In.Remove( p.SteamId );
		HideHud( p );
		CloseMenu( p );
		StartCard( p, 0 );
		Lobby( m );
	}

	long LastWipe()
	{
		foreach ( var save in Scene.GetAllComponents<WorldSave>() ) return save.LastWipe;
		return 0;
	}

	/// <summary>They left the server from the game of an older version, which kept their things.</summary>
	void GiveOld( RustPlayer p )
	{
		if ( !_data.Kept.ContainsKey( p.SteamId ) ) return;
		var old = _data.Kept[p.SteamId];
		_data.Kept.Remove( p.SteamId );
		SaveData( _data );
		if ( old.Wipe != 0 && old.Wipe != LastWipe() ) return;
		if ( p.IsDead ) Respawn( p );
		RestoreInventory( p, old.Inventory );
		Reply( p, "Your things from before the game are back." );
	}

	// ------------------------------------------------------------------ hooks

	public override void OnPlayerConnected( RustPlayer player )
	{
		GiveOld( player );
		PayOwed( player );
	}

	/// <summary>No /home or /tpa out of the game.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "horde" && !IsAdmin( player ) ? "Leave the game first: /horde leave" : null;

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		var f = m.In[player.SteamId];
		TakeOut( player, m );
		m.Room.Remove( player );
		Reward( m, f, true );
		CheckStanding( m );
	}

	/// <summary>Players do not hurt each other, only themselves with their grenades; nobody is hurt once it is over.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		if ( m.State == "over" || m.In[victim.SteamId].Down ) return false;
		if ( info.Attacker == null || !info.Attacker.IsValid() ) return null;
		if ( BotOf( info.Attacker ) != null ) return false;
		var attacker = info.Attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
		return attacker == null || attacker == victim ? null : false;
	}

	/// <summary>The game's sack of a dead zombie: free weapons.</summary>
	public override void OnLootBagSpawned( LootSack bag )
	{
		var contents = bag.GetComponent<ItemContainer>();
		if ( contents != null && contents.DisplayName != null && contents.DisplayName.StartsWith( "Horde " ) && contents.DisplayName.EndsWith( " Sack" ) ) bag.GameObject.Destroy();
	}

	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		var f = m.In[player.SteamId];
		f.Had = SaveInventory( player );
		// between two rounds nobody is out: back at once
		if ( m.State != "wave" ) { After( 3f, () => { if ( MatchOf( player ) == m && player.IsDead && !f.Down && m.State != "over" ) Respawn( player ); } ); return; }
		f.Down = true;
		m.Room.Watch( player );
		if ( Bodies( m ).Count > 0 ) Mark( m, f );
		foreach ( var p in Audience( m ) )
			Notify( p, new PluginNotice { Id = "down", Title = p == player ? "You are down" : $"{Short( player.DisplayName )} is down", Text = p == player ? "A teammate can get you up" : "", Icon = "favorite", Color = "#ff5040", Seconds = 4f, Sound = p == player ? "plugin_heart" : "" } );
		CheckStanding( m );
	}

	public override Vector3? OnPlayerRespawn( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return null;
		var at = m.In[player.SteamId].BackAt;
		return at != null ? at.Value + Vector3.Up * 10f : Spot( m );
	}

	/// <summary>Who fell in a round watches and does not respawn, but a wipe makes everyone do it: they are back in the game.</summary>
	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) { PayOwed( player ); return; }   // they were dead when they came back to the server
		var f = m.In[player.SteamId];
		f.Down = false;
		f.BackAt = null;
		Unmark( f );
		Equip( f );
	}

	// the kit stays in the game
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
