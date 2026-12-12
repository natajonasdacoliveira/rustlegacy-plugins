// BattleRoyale: jump, loot, and be the last one alive. /br opens the Games window: join a match, watch one, or create yours. A plane flies everyone over a
// round zone with a Rock: Space to jump, Space again for the parachute. Weapons, armor and medkits lie in crates, the loot, wolves and bears of
// that part of the island are there too, and two airdrops fall during the match. Camps of barricades, houses of the rad towns and open bases of one
// floor fill the zone, never twice the same, with loot inside and zombies around, who drop some too. A gun found may carry attachments.
// The wall closes step by step; toxic gas covers the rest of the island and kills.
// One life: the last one standing wins, the fallen watch.
// A match waits for enough players (2 for a private one), who go on with their survival meanwhile. Several run at once, even in the same
// place: each has its own room (PluginRoom), that the island and the other matches never see, hear or touch.
// Bots can fill a match: they jump from the plane with a Rock too, empty the crates, fight and follow the circle. With them one player is enough, but the
// prize and the ranking only count players.
// The game puts your own inventory and health aside while you play, and gives them back where you were however you leave.
// Whoever creates a match picks its place: a rad town, the open country, one at random or a vote of those who wait.
// Admins: /br here adds one where they stand, first choice of the next matches (/br random: no more), /br start starts now, even
// alone (practice), /br stop ends the match they are in or watch, else all of them.
// Install: copy this file into the server's data folder, plugins/BattleRoyale.cs. Settings: plugins/config/BattleRoyale.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class BrItem
{
	public string Item { get; set; } = "";
	public int Amount { get; set; } = 1;
}

/// <summary>A crate that can lie in the zone, with everything in it.</summary>
public class BrCrate
{
	public string Title { get; set; } = "";
	/// <summary>Folder of its model in models/legacy: weaponlootbox, medicallootbox, ammolootbox, boxloot.</summary>
	public string Model { get; set; } = "boxloot";
	/// <summary>2 is found twice as often as 1.</summary>
	public int Weight { get; set; } = 1;
	public List<BrItem> Items { get; set; } = new List<BrItem>();
}

public class BrConfig
{
	/// <summary>Matches at the same time, those that wait for players too. Each has its own crates, bases and animals.</summary>
	public int MaxMatches { get; set; } = 8;
	/// <summary>Players create matches; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	/// <summary>A public match starts by itself with this many players (2 at least), a private one with 2.</summary>
	public int MinPlayers { get; set; } = 4;
	public int MaxPlayers { get; set; } = 30;
	/// <summary>Bots fill a match up to this many fighters; who creates one can change it. 0: no bots.</summary>
	public int Bots { get; set; } = 12;
	/// <summary>Bots in all the matches together.</summary>
	public int MaxBots { get; set; } = 24;
	/// <summary>0 (poor) to 1 (deadly).</summary>
	public float BotAccuracy { get; set; } = 0.35f;
	public float LobbySeconds { get; set; } = 45f;
	/// <summary>Meters from the middle of the zone to its wall, at the start and at the end. Fewer than 20 fighters start in a smaller one, down to
	/// half of it, that closes faster.</summary>
	public float Radius { get; set; } = 350f;
	public float LastRadius { get; set; } = 10f;
	/// <summary>Minutes to get from one to the other, in that many steps.</summary>
	public float Minutes { get; set; } = 10f;
	public int Steps { get; set; } = 6;
	/// <summary>Health lost each second outside, at the first step; it grows with each one.</summary>
	public float GasDamage { get; set; } = 3f;
	/// <summary>Crates in the zone, and more for each player.</summary>
	public int Crates { get; set; } = 40;
	public int CratesPerPlayer { get; set; } = 3;
	/// <summary>Barricades, containers, barrels... in the widest zone, 400 at most; a smaller one has its share. They stand in camps. 0: none.</summary>
	public int Props { get; set; } = 240;
	/// <summary>Open bases of one floor, and houses of the rad towns, in the widest zone (20 and 12 at most). Hilly ground takes fewer.</summary>
	public int Bases { get; set; } = 10;
	public int Houses { get; set; } = 7;
	/// <summary>Props and base pieces in all the matches together: the next match gets at most 60 % of what is left.</summary>
	public int MaxObjects { get; set; } = 1500;
	/// <summary>Zombies around them in the widest zone (60 at most), and in all the matches together. They drop what a crate of Loot holds.</summary>
	public int Zombies { get; set; } = 24;
	public int MaxZombies { get; set; } = 72;
	/// <summary>0 to 1: how often a gun found has a silencer, a holo sight, a laser or a flashlight; one in five of these has two, one in twenty three.</summary>
	public float AttachmentChance { get; set; } = 0.35f;
	/// <summary>Players at the start of a public match for the prize and the best survivors: two friends cannot farm them.</summary>
	public int PrizePlayers { get; set; } = 4;
	/// <summary>Minutes before a player gets the prize again.</summary>
	public int PrizeMinutes { get; set; } = 60;
	public List<BrItem> Prize { get; set; } = new List<BrItem> { new BrItem { Item = "M4" }, new BrItem { Item = "556 Ammo", Amount = 100 }, new BrItem { Item = "Large Medkit", Amount = 3 } };
	public List<BrCrate> Loot { get; set; } = new List<BrCrate>
	{
		new BrCrate { Title = "M4 crate", Model = "weaponlootbox", Weight = 2, Items = new List<BrItem> { new BrItem { Item = "M4" }, new BrItem { Item = "556 Ammo", Amount = 60 } } },
		new BrCrate { Title = "Rifle crate", Model = "weaponlootbox", Weight = 2, Items = new List<BrItem> { new BrItem { Item = "Bolt Action Rifle" }, new BrItem { Item = "556 Ammo", Amount = 20 } } },
		new BrCrate { Title = "MP5A4 crate", Model = "weaponlootbox", Weight = 3, Items = new List<BrItem> { new BrItem { Item = "MP5A4" }, new BrItem { Item = "9mm Ammo", Amount = 60 } } },
		new BrCrate { Title = "Shotgun crate", Model = "weaponlootbox", Weight = 3, Items = new List<BrItem> { new BrItem { Item = "Shotgun" }, new BrItem { Item = "Shotgun Shells", Amount = 16 } } },
		new BrCrate { Title = "P250 crate", Model = "weaponlootbox", Weight = 4, Items = new List<BrItem> { new BrItem { Item = "P250" }, new BrItem { Item = "9mm Ammo", Amount = 40 } } },
		new BrCrate { Title = "Hunter's box", Model = "boxloot", Weight = 4, Items = new List<BrItem> { new BrItem { Item = "Hunting Bow" }, new BrItem { Item = "Arrow", Amount = 15 }, new BrItem { Item = "Bandage", Amount = 2 } } },
		new BrCrate { Title = "Ammo box", Model = "ammolootbox", Weight = 3, Items = new List<BrItem> { new BrItem { Item = "9mm Ammo", Amount = 40 }, new BrItem { Item = "556 Ammo", Amount = 40 }, new BrItem { Item = "F1 Grenade", Amount = 2 } } },
		new BrCrate { Title = "Medical box", Model = "medicallootbox", Weight = 5, Items = new List<BrItem> { new BrItem { Item = "Large Medkit", Amount = 2 }, new BrItem { Item = "Bandage", Amount = 3 } } },
		new BrCrate { Title = "Kevlar box", Model = "boxloot", Weight = 2, Items = new List<BrItem> { new BrItem { Item = "Kevlar Helmet" }, new BrItem { Item = "Kevlar Vest" } } },
		new BrCrate { Title = "Leather box", Model = "boxloot", Weight = 4, Items = new List<BrItem> { new BrItem { Item = "Leather Helmet" }, new BrItem { Item = "Leather Vest" }, new BrItem { Item = "Leather Pants" }, new BrItem { Item = "Leather Boots" } } },
	};
}

/// <summary>What a player had, kept here before the game did it (PluginRoom.Add, aside).</summary>
public class BrKept
{
	public List<WorldSave.SlotData> Inventory { get; set; } = new List<WorldSave.SlotData>();
	public long Wipe { get; set; }
	/// <summary>Already given back, when that version stopped, to this body (its object's id).</summary>
	public string Given { get; set; } = "";
}

public class BrData
{
	public bool Placed { get; set; }
	public Vector3 Center { get; set; }
	/// <summary>SteamID → what an older version of this plugin still owes them.</summary>
	public Dictionary<string, BrKept> Kept { get; set; } = new Dictionary<string, BrKept>();
	public Dictionary<string, int> Wins { get; set; } = new Dictionary<string, int>();
	/// <summary>SteamID → a prize to give when they are home, with the world's last wipe then: nothing goes through a wipe.</summary>
	public Dictionary<string, long> Owed { get; set; } = new Dictionary<string, long>();
	/// <summary>SteamID → Unix second of their last prize.</summary>
	public Dictionary<string, long> Paid { get; set; } = new Dictionary<string, long>();
	public Dictionary<string, string> Names { get; set; } = new Dictionary<string, string>();
}

public class BrPlayer
{
	public RustPlayer P { get; set; }
	public int Kills { get; set; }
	/// <summary>Fell: they watch.</summary>
	public bool Out { get; set; }
	public bool InGas { get; set; }
}

public class BrBot
{
	/// <summary>Null until it jumps.</summary>
	public HostileBot Body { get; set; }
	/// <summary>The crate it runs to, null: none.</summary>
	public ItemContainer Crate { get; set; }
	/// <summary>RealTime it gives up on where it goes: a cliff, a lake.</summary>
	public float Until { get; set; }
}

/// <summary>A camp, a house or a base of the zone.</summary>
public class BrSpot
{
	public Vector3 At { get; set; }
	/// <summary>From its middle to its furthest corner.</summary>
	public float Meters { get; set; }
}

public class BrMatch
{
	/// <summary>The time of day picked for it (SkyFields), null: the day.</summary>
	public Dictionary<string, string> Sky { get; set; }
	public string Id { get; set; } = "";
	/// <summary>Null until the match starts.</summary>
	public PluginRoom Room { get; set; }
	/// <summary>"wait" (for players), "play" or "over".</summary>
	public string State { get; set; } = "wait";
	/// <summary>On invitation: no prize, nothing for the best survivors, nothing said to the others.</summary>
	public bool Private { get; set; }
	/// <summary>An evening of Party plays it: they are all there.</summary>
	public bool Together { get; set; }
	/// <summary>"Random" until it starts; Vote: those who wait choose.</summary>
	public string Place { get; set; } = "Random";
	public PlaceVote Vote { get; set; }
	/// <summary>SteamIDs of who waits for the start.</summary>
	public List<string> Queue { get; set; } = new List<string>();
	public Dictionary<string, BrPlayer> In { get; set; } = new Dictionary<string, BrPlayer>();
	/// <summary>For MatchOver: minus their place as they fall, gone home since or not; 0 for the winner.</summary>
	public Dictionary<string, int> Scores { get; set; } = new Dictionary<string, int>();
	/// <summary>Bots join until there are this many fighters.</summary>
	public int Fill { get; set; }
	/// <summary>The bots still standing, by name.</summary>
	public Dictionary<string, BrBot> Bots { get; set; } = new Dictionary<string, BrBot>();
	public List<ItemContainer> Crates { get; set; } = new List<ItemContainer>();
	/// <summary>Crate id → the color of what it holds.</summary>
	public Dictionary<string, string> Colors { get; set; } = new Dictionary<string, string>();
	/// <summary>What is still to build: "house", "base", "cover", "camp", "zombie", "crate"; and the places tried for the first one.</summary>
	public List<string> Jobs { get; set; } = new List<string>();
	public int Tries { get; set; }
	public List<BrSpot> Spots { get; set; } = new List<BrSpot>();
	/// <summary>Floors in the houses and bases where a crate can still go.</summary>
	public List<Vector3> Inside { get; set; } = new List<Vector3>();
	/// <summary>Props and base pieces built, and how many it may have.</summary>
	public int Objects { get; set; }
	public int MaxObjects { get; set; }
	public List<Animal> Zombies { get; set; } = new List<Animal>();
	/// <summary>Crates a bot did not get to in time, behind walls maybe: the bots leave them to the players.</summary>
	public List<ItemContainer> Unreached { get; set; } = new List<ItemContainer>();
	/// <summary>Fighters at the start, bots too; 1 is an admin's practice.</summary>
	public int Started { get; set; }
	/// <summary>Players at the start.</summary>
	public int Real { get; set; }
	public Vector3 Center { get; set; }
	/// <summary>Meters of the circle at the start, for this many fighters.</summary>
	public float Radius { get; set; }
	public PluginZone Zone { get; set; }
	/// <summary>The circle to come: it only shows on the minimaps.</summary>
	public PluginZone NextZone { get; set; }
	public SupplyPlane Plane { get; set; }
	/// <summary>Where the airdrops on their way fall, and the crates already out of a plane.</summary>
	public List<Vector3> Drops { get; set; } = new List<Vector3>();
	public List<SupplyCrate> Supplies { get; set; } = new List<SupplyCrate>();
	public int Step { get; set; }
	public bool Closing { get; set; }
	/// <summary>End of the wait or of the closing (RealTime), and of the lobby.</summary>
	public float Until { get; set; }
	public float StartsAt { get; set; }
}

public class BattleRoyale : RustPlugin
{
	const string Accent = "#ff4b3a";
	const string ServerPlace = "Server place";
	const string OpenCountry = "Open country";
	/// <summary>Meters per second of the plane they jump from.</summary>
	const float PlaneSpeed = 40f;
	/// <summary>They jump over this part of the zone: the last ones out still land inside.</summary>
	const float JumpPart = 0.8f;
	/// <summary>From the call of an airdrop to its crates on the ground.</summary>
	const float AirdropSeconds = 130f;
	/// <summary>The compass and the minimap show this many crates that still hold something, the nearest, within these meters.</summary>
	const int CratesShown = 5;
	const float CrateMeters = 100f;
	/// <summary>Meters from which a supply crate needs no marker.</summary>
	const float SupplyNear = 25f;
	/// <summary>The highest step from the ground to a doorway: a jump.</summary>
	const float DoorStep = 0.95f * 39.37f;

	public override string Description => "Battle royale: jump from the plane with a Rock, find crates, stay in the circle, one winner. /br";

	BrConfig _config;
	BrData _data;
	readonly List<BrMatch> _matches = new List<BrMatch>();
	int _lastId;
	readonly List<string> _names = new List<string> { "Bones", "Rusty", "Viper", "Gravel", "Moose", "Ghost", "Dagger", "Tank", "Pixel", "Scrap", "Wolf", "Nails", "Badger", "Comet", "Dusty", "Flint", "Hawk", "Jinx", "Mango", "Patch" };
	/// <summary>SteamID → the card that player sees: sent again only when it changes.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>SteamID → the icons on that player's minimap and compass.</summary>
	readonly Dictionary<string, List<string>> _icons = new Dictionary<string, List<string>>();
	/// <summary>Buildings of the rad towns, and the meters their ground may rise: they stand on its lowest point. The first ones have no floor of
	/// their own; the floor of the last two is 0.7 m up.</summary>
	readonly List<string> _houses = new List<string> { "shackbrick 0.8", "shackconcrete 0.8", "buid_c2_01 0.8", "bunker 0.7", "shedgaragebroken 1", "guardtower 0.55", "smallapartment 0.55" };
	/// <summary>Small scenes in the open. For each piece its model, meters from the middle along two axes, and its yaw (a barricade is 3 m long that way).</summary>
	readonly List<string> _cover = new List<string>
	{
		"barricade 4 0 90; barricade -2 3.5 30; barricade -2 -3.5 -30; barrelred 0.6 0.5; pallet -0.8 -0.6 20",
		"barricade 0 0; barricade 3.6 1 15; barricade -3.6 -1 10; tirestack1 1.6 -1.6; barrelgreen -1.5 1.7",
		"barricade 0 0; barricade 3 3 90; barricade -3 2.6 60; barricade 0.5 5.8 10; barricade -3.4 -2.8 120; barricade 3.6 -2.6 40",
		"barricade 0 2 8; barricade 0 -2 -8; barricade 5 3 70; barricade -5 -3 70; barrelwhiterust1 1.8 0",
		"woodspikewall 0 3; woodspikewall 0 -3 180; barricade 4.3 0 90; barricade -4.3 0 90; campfire 0 0",
	};
	readonly List<string> _camps = new List<string>
	{
		"containerredclosed 0 0; barrelgreen 5.6 0.6; barrelred 5.7 -0.6 40; barricade -6.6 2 70; tirestack1 1 2.7; pallet -2 -3.2 12; barricade 3 -5 5",
		"container_b3_01 0 0; barricade 5 4 60; barricade 5 -4 110; barrelwhiterust1 3.6 0; longpallet -4.4 1 90; barrelred -3.6 -2.5",
		"container_a3_02 0 0; containerredclosed 1 6.5 25; barricade -7 4 100; barrelgreen 6.2 -1; barrelgreen 6.3 -2 60; barricade 2 -5.5",
		"oiltankrusty2 0 0; barrelred 4.6 3; barrelred 4.7 1.9 50; barricade -5.5 -3 80; barricade 5.8 -4 100; tirestack1 -4.5 2",
		"concretewall2 0 0; concretewall2 5.5 5.4 90; barricade 4 -3.5 45; barrelgreen 1 3.6; barrelwhiterust1 1 2.5 70; barricade 8 1 90",
		"wood_shelter 0 0; campfire 0 -3.2; woodbox 3.4 0.5 90; barricade 4.5 -4 120; barricade -4.5 -4 60; woodpile -4.6 1 90",
		"spool_a1_01 0 0; pallet 2.9 0.5 15; barrelred 0.4 2.3; barrelgreen -0.7 2.4 60; barricade 0 -3.4; barricade -4 1 80; longpallet 3 3.6 30",
		"models/legacy/catamount/catamount_wreck.vmdl 0 0; tirestack1 0 2.4; tire_a1_03 -1.9 -2.7; barricade 4.9 1 100; barricade -5 -1 75; barrelred 1.5 -2.3",
		"largewoodspikewall 0 0; largewoodspikewall 7.6 2.8 35; barricade -5.8 0.5 160; barrelwhiterust1 1 1.9; barrelgreen 2 2 30; woodpile -2.5 3.2 10",
	};
	readonly List<string> _attachments = new List<string> { "Silencer", "Holo sight", "Laser Sight", "Flashlight Mod" };
	/// <summary>The highest ground under the last thing <see cref="Seat"/> found a place for.</summary>
	float _high;
	/// <summary>RealTime of the last call for players.</summary>
	float _saidAt = -1000f;

	public override string TileNote( RustPlayer player )
	{
		var standing = 0;
		var waiting = 0;
		foreach ( var m in _matches )
		{
			standing += Standing( m ).Count;
			waiting += m.Queue.Count;
		}
		return waiting > 0 ? $"{waiting} waiting" : standing > 0 ? $"{standing} standing" : "";
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<BrConfig>();
		_config.MinPlayers = Math.Max( 2, _config.MinPlayers );
		_config.Steps = Math.Clamp( _config.Steps, 1, 20 );
		_config.Radius = Math.Clamp( _config.Radius, 50f, 1000f );
		_config.LastRadius = Math.Clamp( _config.LastRadius, 3f, _config.Radius );
		_config.Props = Math.Clamp( _config.Props, 0, 400 );
		_config.Bases = Math.Clamp( _config.Bases, 0, 20 );
		_config.Houses = Math.Clamp( _config.Houses, 0, 12 );
		_config.MaxObjects = Math.Clamp( _config.MaxObjects, 0, 5000 );
		_config.Zombies = Math.Clamp( _config.Zombies, 0, 60 );
		_config.MaxZombies = Math.Clamp( _config.MaxZombies, 0, 200 );
		_config.AttachmentChance = Math.Clamp( _config.AttachmentChance, 0f, 1f );
		_data = LoadData<BrData>();
		AddCommand( "br", OnCommand, "Battle Royale: jump, loot, be the last one alive", false, "join | leave | top" );
		AddTile( new PluginTile { Label = "Battle Royale", Command = "/br", Icon = "local_fire_department", Category = "Play", Description = "Jump, loot, be the last one alive" } );
		List();
		foreach ( var p in Players.ToList() )
		{
			GiveOld( p );
			PayOwed( p );
		}
		Every( 1f, Tick );
	}

	int Wins( string id ) => _data.Wins.ContainsKey( id ) ? _data.Wins[id] : 0;
	string KillsOf( BrPlayer f ) => f.Kills == 1 ? "1 kill" : $"{f.Kills} kills";
	/// <summary>Friends start with two; the server's number is for strangers.</summary>
	int Needed( BrMatch m ) => m.Fill > 1 ? 1 : m.Private ? 2 : _config.MinPlayers;
	/// <summary>It counts for the prize and the best survivors.</summary>
	bool Ranked( BrMatch m ) => !m.Private && m.Real >= Math.Max( 2, _config.PrizePlayers );
	/// <summary>As much ground for each fighter, bots too, whatever their number: four in the circle of twenty would never meet.</summary>
	float RadiusFor( BrMatch m, int players ) => Math.Max( 50f, _config.Radius * Math.Clamp( MathF.Sqrt( Math.Max( players, Math.Min( m.Fill, _config.MaxBots ) ) / 20f ), 0.5f, 1f ) );
	/// <summary>A smaller circle takes as much less time to close.</summary>
	float StepSeconds( BrMatch m ) => Math.Max( 10f, _config.Minutes * 60f / _config.Steps * m.Radius / _config.Radius );
	/// <summary>Meters of the circle once that step has closed.</summary>
	float RadiusAt( BrMatch m, int step ) => m.Radius + (Math.Min( _config.LastRadius, m.Radius ) - m.Radius) * Math.Min( step, _config.Steps ) / _config.Steps;

	/// <summary>The match this player is in, fallen or not, null: none. Out of the room by something else, they already have their own things.</summary>
	BrMatch MatchOf( RustPlayer p )
	{
		if ( p == null ) return null;
		foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) && m.Room.Has( p ) ) return m;
		return null;
	}

	/// <summary>The match this player waits for.</summary>
	BrMatch QueueOf( string id )
	{
		foreach ( var m in _matches ) if ( m.Queue.Contains( id ) ) return m;
		return null;
	}

	/// <summary>The match whose room this player is in, to play or to watch.</summary>
	BrMatch SeenBy( RustPlayer p )
	{
		var room = RoomOf( p );
		if ( room == null ) return null;
		foreach ( var m in _matches ) if ( m.Room == room ) return m;
		return null;
	}

	/// <summary>Who sees this match: its players, and those who came to watch.</summary>
	List<RustPlayer> Audience( BrMatch m )
	{
		var all = m.Room.Players;
		foreach ( var p in m.Room.Watchers ) if ( !all.Contains( p ) ) all.Add( p );
		return all;
	}

	List<BrPlayer> Standing( BrMatch m )
	{
		var list = new List<BrPlayer>();
		foreach ( var f in m.In.Values ) if ( !f.Out ) list.Add( f );
		return list;
	}

	/// <summary>The middle of the first circle, and where the last one ends.</summary>
	List<string> Places()
	{
		var list = PlaceNames;
		list.Add( OpenCountry );
		if ( _data.Placed ) list.Insert( 0, ServerPlace );
		return list;
	}

	// ------------------------------------------------------------------ the Games window

	void List()
	{
		var fields = new List<PluginMenuField>();
		fields.Add( PlaceField( Places(), ServerPlace, true ) );
		fields.Add( new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They join until there are this many fighters", Type = "slider", Min = 0, Max = _names.Count, Value = _config.Bots.ToString() } );
		fields.AddRange( SkyFields() );
		ListGame( new PluginGameInfo
		{
			Title = "Battle Royale", Command = "br", Icon = "local_fire_department", Color = Accent, Description = "Jump from the plane, find weapons, stay inside the wall, be the last alive. You lose nothing.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, Fields = fields, MinPlayers = _config.Bots > 1 ? 1 : 2, MaxPlayers = _config.MaxPlayers,
			Pages = new List<PluginTile>
			{
				new PluginTile { Label = "Best survivors", Icon = "emoji_events", Command = "/br top", Description = "And the prize" },
				new PluginTile { Label = "Settings", Icon = "settings", Command = "/br settings", AdminOnly = true },
			},
		} );
	}

	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
		{
			var waits = m.Room == null;
			list.Add( new PluginMatch { Id = m.Id, Mode = $"{(int)(waits ? RadiusFor( m, m.Queue.Count ) : m.Radius)} m", Place = m.Vote != null ? "Vote" : waits ? m.Place : $"{m.Place}, {MapCell( m.Center )}",
				State = waits ? $"waiting {m.Queue.Count} / {Needed( m )}" : $"{Left( m )} / {m.Started} standing", Players = waits ? m.Queue.Count : m.In.Count, MaxPlayers = _config.MaxPlayers,
				Closed = !waits, Private = m.Private, MayStart = Held( m ) && m.Queue[0] == player.SteamId, Inside = MatchOf( player ) == m || m.Queue.Contains( player.SteamId ), Room = m.Room } );
		}
		return list;
	}

	public override void OnMatchJoin( RustPlayer player, PluginMatch match )
	{
		foreach ( var m in _matches ) if ( m.Id == match.Id ) { Join( player, m ); return; }
	}

	public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate )
	{
		var m = NewMatch();
		m.Private = isPrivate;
		m.Sky = options;
		string fill = options["bots"];   // a typed word: the script engine wants it for an out argument
		int bots;
		if ( int.TryParse( fill, out bots ) ) m.Fill = bots;
		m.Place = options["place"];
		if ( m.Place == "Vote" ) m.Vote = new PlaceVote( Places() );
		Join( player, m );
		if ( m.Queue.Count == 0 ) _matches.Remove( m );
	}

	public override void OnMatchLeave( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m != null )
		{
			if ( m.State == "over" ) { Reply( player, "You go home in a few seconds." ); return; }   // the winner is paid then
			Leave( m, player );
			Reply( player, "Back with your things." );
			CheckLeft( m );
		}
		else if ( LeaveQueue( player.SteamId ) )
		{
			Lobby();
			Reply( player, "You left the queue." );
		}
		else Reply( player, "You are not playing." );
	}

	BrMatch NewMatch()
	{
		_lastId++;
		var m = new BrMatch { Id = _lastId.ToString(), Place = _data.Placed ? ServerPlace : "Random", Fill = _config.Bots };
		_matches.Add( m );
		return m;
	}

	// ------------------------------------------------------------------ commands

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "join" ) PlayGame( p );
		else if ( what == "leave" ) OnMatchLeave( p );
		else if ( what == "top" ) Top( p );
		else if ( what == "vote" ) Vote( p, cmd.Arg( 1 ) );
		else if ( what == "" || !IsAdmin( p ) ) ShowGames( p );
		else if ( what == "settings" ) Settings( p );
		else if ( what == "here" || what == "random" )
		{
			_data.Placed = what == "here";
			_data.Center = p.WorldPosition;
			SaveData( _data );
			List();
			Reply( p, _data.Placed ? "The last circle of the next matches is here." : "Each match now picks its own place." );
		}
		else if ( what == "start" ) StartCommand( p );
		else if ( what == "stop" ) StopCommand( p );
		else ShowGames( p );
	}

	/// <summary>The match they wait for, else a public one that waits, else a new one with them alone.</summary>
	void StartCommand( RustPlayer p )
	{
		var m = QueueOf( p.SteamId );
		foreach ( var other in _matches ) if ( m == null && other.State == "wait" && !other.Private ) m = other;
		if ( m == null )
		{
			if ( MatchOf( p ) != null ) { Reply( p, "A match is on." ); return; }
			m = NewMatch();
			m.Queue.Add( p.SteamId );
		}
		StartMatch( m, true );
	}

	void StopCommand( RustPlayer p )
	{
		var own = SeenBy( p );
		var stopped = false;
		foreach ( var m in _matches.ToList() )
		{
			if ( (own != null && own != m) || m.State != "play" ) continue;
			End( m, null );
			stopped = true;
		}
		if ( !stopped ) Reply( p, "No match now." );
	}

	void Settings( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Battle Royale settings", Icon = "settings", Color = Accent, Text = "The place is for the next matches: those running do not change." };
		menu.Buttons.Add( new PluginMenuButton { Label = "Start now", Description = "The match that waits, or a new one", Icon = "play_arrow", Command = "/br start" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Stop", Description = "The match you are in or watch, else all of them", Icon = "stop", Command = "/br stop" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Last circle here", Icon = "my_location", Selected = _data.Placed, Command = "/br here" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Random place", Icon = "casino", Selected = !_data.Placed, Command = "/br random" } );
		ShowMenu( p, menu );
	}

	void Top( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Last ones standing", Icon = "emoji_events", Color = Accent, Text = _data.Wins.Count == 0 ? "No winner yet." : "Matches won, all time." };
		// plain loops: the script engine does not infer LINQ lambdas over KeyValuePair
		var left = new List<string>( _data.Wins.Keys );
		for ( var rank = 1; rank <= 10 && left.Count > 0; rank++ )
		{
			var best = left[0];
			foreach ( var id in left ) if ( _data.Wins[id] > _data.Wins[best] ) best = id;
			left.Remove( best );
			menu.Buttons.Add( new PluginMenuButton { Label = $"{rank}. {(_data.Names.ContainsKey( best ) ? _data.Names[best] : "Unknown")}", Note = $"{_data.Wins[best]} won",
				Icon = rank == 1 ? "emoji_events" : "military_tech", Color = rank == 1 ? "#ffd200" : "", Selected = best == p.SteamId } );
		}
		foreach ( var prize in _config.Prize )
			menu.Buttons.Add( new PluginMenuButton { Group = $"For the winner, from {_config.PrizePlayers} players, once every {_config.PrizeMinutes} minutes", Label = prize.Amount > 1 ? $"{prize.Amount} x {prize.Item}" : prize.Item, Item = prize.Item } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Back", Icon = "arrow_back", Command = "/br" } );
		ShowMenu( p, menu );
	}

	// ------------------------------------------------------------------ lobby

	void Join( RustPlayer p, BrMatch m )
	{
		var why = Refusal( p );
		if ( why != "" ) { Reply( p, why ); return; }
		m.Queue.Add( p.SteamId );
		Reply( p, "You are in the queue. Go on with what you were doing: the match takes you when it starts." );
		if ( m.Queue.Count == 1 && !m.Private ) Invite( p, m, $"<b>{p.DisplayName}</b> wants to play <color={Accent}>Battle Royale</color>." );
		Lobby();
		if ( m.Vote != null ) ShowVote( p, m.Vote, "/br vote", Accent );
	}

	/// <summary>With a number: their choice. Without: the choices again.</summary>
	void Vote( RustPlayer p, string number )
	{
		var m = QueueOf( p.SteamId );
		if ( m == null || m.Vote == null ) { Reply( p, "No vote now." ); return; }
		var place = m.Vote.Cast( p.SteamId, number );
		if ( place == "" ) { ShowVote( p, m.Vote, "/br vote", Accent ); return; }
		Reply( p, $"Your vote: <b>{place}</b>. <b>/br vote</b> to change it." );
		if ( OnlyBots( m ) ) m.StartsAt = 0f;   // nobody else to wait for
		Lobby();
	}

	/// <summary>Everyone here has joined and voted: only bots are missing.</summary>
	bool OnlyBots( BrMatch m ) => m.Fill > 1 && Players.Count() <= m.Queue.Count && (m.Vote == null || m.Vote.AllVoted( m.Queue ));

	/// <summary>"together": a party is all there in this match, nobody else to wait for. "start": who opened it does not wait any more.</summary>
	public override string OnPluginCall( string method, string[] args )
	{
		foreach ( var m in _matches )
		{
			if ( args.Length == 0 || m.Id != args[0] ) continue;
			if ( method == "start" ) m.StartsAt = RealTime.Now;
			if ( method != "together" ) continue;
			m.Together = true;
			m.StartsAt = 0f;
			Lobby();
		}
		return null;
	}

	/// <summary>A private match waits for its friends: who opened it starts it, or 3 minutes do.</summary>
	bool Held( BrMatch m ) => m.Private && !m.Together && m.StartsAt > RealTime.Now + 5f;

	/// <summary>The pill of those who wait, and the countdown once they are enough.</summary>
	void Lobby()
	{
		foreach ( var m in _matches )
		{
			if ( m.Queue.Count < Needed( m ) ) m.StartsAt = 0f;
			else if ( m.StartsAt == 0f ) m.StartsAt = RealTime.Now + (OnlyBots( m ) ? 5f : m.Together ? 10f : m.Private ? 180f : _config.LobbySeconds);
		}
		foreach ( var p in Players )
		{
			var m = QueueOf( p.SteamId );
			if ( m == null ) { RemoveHud( p, "lobby" ); StartCard( p, 0 ); continue; }
			var enough = m.StartsAt > 0f;
			StartCard( p, Held( m ) && m.Queue[0] == p.SteamId ? m.Queue.Count : 0, m.StartsAt - RealTime.Now );
			SetHud( p, "lobby", new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "local_fire_department", IconSize = 20, Row = true, Color = Accent,
				Text = Held( m ) ? $"Battle Royale, private game: {m.Queue.Count} here" : enough ? "Battle Royale in <b>{time}</b>, " + (m.Queue.Count == 1 ? "1 player" : $"{m.Queue.Count} players") : $"Battle Royale: {m.Queue.Count} / {Needed( m )} players",
				Countdown = enough ? Math.Max( 1f, m.StartsAt - RealTime.Now ) : 0f } );
		}
	}

	/// <summary>Out of the queue; the last one takes the match with them.</summary>
	bool LeaveQueue( string id )
	{
		var m = QueueOf( id );
		if ( m == null ) return false;
		m.Queue.Remove( id );
		if ( m.Queue.Count == 0 ) _matches.Remove( m );
		return true;
	}

	// ------------------------------------------------------------------ the match

	void StartMatch( BrMatch m, bool forced )
	{
		var ready = new List<RustPlayer>();
		foreach ( var p in Players )
		{
			if ( !m.Queue.Contains( p.SteamId ) ) continue;
			var why = Refusal( p );
			if ( why == "" ) ready.Add( p );
			else Reply( p, $"The match starts without you. {why}" );
		}
		var enough = ready.Count > 0 && (forced || ready.Count >= Needed( m ));
		if ( enough && m.Vote != null )
		{
			m.Place = m.Vote.Winner( m.Queue );
			m.Vote = null;
		}
		m.Queue.Clear();
		m.StartsAt = 0f;
		m.Radius = RadiusFor( m, ready.Count );
		if ( !enough || !Open( m ) )
		{
			foreach ( var p in ready )
			{
				Reply( p, enough ? "No place was found. An admin can pick one: /br here" : "Not enough players any more. You are still in the queue." );
				if ( !enough ) m.Queue.Add( p.SteamId );
			}
			if ( m.Queue.Count == 0 ) _matches.Remove( m );
			Lobby();
			return;
		}
		Lobby();
		m.State = "play";
		foreach ( var p in ready ) TakeIn( m, p );
		m.Real = m.In.Count;
		if ( m.Real == 0 ) { Close( m ); return; }
		m.Plane = m.Room.SpawnPlane( m.Center, m.Radius * JumpPart, Game.Random.Float( 0f, 360f ), PlaneSpeed );
		AddBots( m );
		m.Started = m.Real + m.Bots.Count;
		Furnish( m );
		foreach ( var f in m.In.Values )
		{
			if ( m.Plane == null || !Board( f.P, m.Plane ) ) DropIn( m, f.P );
			Notify( f.P, new PluginNotice { Id = "br", Style = "banner", Place = "top", Title = "Battle Royale", Text = $"{(m.Started == 1 ? "1 player" : $"{m.Started} players")}{(m.Bots.Count == 1 ? ", 1 is a bot" : m.Bots.Count > 1 ? $", {m.Bots.Count} are bots" : "")}. Jump, find a crate, stay in the circle", Icon = "local_fire_department", Color = Accent, Seconds = 7f, Sound = "plugin_horn" } );
			SetHud( f.P, "legend", new PluginHudBlock { X = 50, Y = 84, Look = "pill", Color = Accent, Text = "<color=#ff3b30>Guns</color>   <color=#ff9a2e>Bows, tools</color>   <color=#3fa9ff>Armor</color>   <color=#4dff6a>Medical</color>   <color=#ffe640>Ammo</color>" } );
		}
		After( 45f, () => { foreach ( var p in ready ) RemoveHud( p, "legend" ); } );
		// the first wait begins when the last ones jump: 300 m to reach the circle, then across it
		m.Until = RealTime.Now + (300f + m.Radius * JumpPart * 2f) / PlaneSpeed + StepSeconds( m ) * 0.6f;
		if ( m.Real > 1 && !m.Private ) Broadcast( $"<color={Accent}><b>Battle Royale</b></color> started in {MapCell( m.Center )} with {m.Real} players. <b>/br</b> to watch, <b>/br join</b> for the next one." );
	}

	/// <summary>No place in the plane: by parachute over a free spot, else on it.</summary>
	void DropIn( BrMatch m, RustPlayer p )
	{
		var spot = m.Room.FreeSpot( m.Center, m.Radius * 0.85f );
		var at = spot == null ? m.Center : spot.Value;
		p.Teleport( at + Vector3.Up * 300f * 39.37f );
		if ( !Parachute( p ) ) p.Teleport( at + Vector3.Up * 10f );
	}

	/// <summary>The room, its wall and the life of that part of the island. False: no place was found.</summary>
	bool Open( BrMatch m )
	{
		m.Room = CreateRoom( $"Battle Royale {m.Id}" );
		if ( m.Room == null ) return false;
		if ( !PickCenter( m ) )
		{
			m.Room.Close();
			m.Room = null;
			return false;
		}
		// not solid: who lands outside walks in. 200 m high: the gas stays under the plane
		m.Zone = m.Room.AddZone( "field", m.Center, m.Radius, 200f );
		m.Zone.Gas = "#b8d030";   // over the whole island, for this room only; acid: no grass has this green
		m.Zone.MapColor = "#9be04a";
		m.Zone.NoRadiation = true;
		m.Room.WatchFly = m.Zone;
		m.NextZone = m.Room.AddZone( "next", m.Center, RadiusAt( m, 1 ), 200f );
		m.NextZone.MapColor = "#ffffff";
		m.Room.SetSky( m.Sky );
		m.Room.SetGrass( false );
		m.Room.NoWear = true;
		m.Room.Populate( m.Center, m.Radius );
		return true;
	}

	/// <summary>The admins' point, a place of the map, or open ground with land all around.</summary>
	bool PickCenter( BrMatch m )
	{
		m.Place = PickPlace( m.Place, Places() );
		m.Center = _data.Center;
		if ( m.Place == ServerPlace ) return true;
		var town = FindPlace( m.Place );
		if ( town != null ) { m.Center = town.Value; return true; }
		for ( var i = 0; i < 20; i++ )
		{
			var spot = m.Room.FreeSpot( RustGameManager.FindSpawnPosition( Scene ), 250f );
			if ( spot == null ) continue;
			var land = 0;
			for ( var side = 0; side < 8; side++ )
				if ( m.Room.FreeSpot( spot.Value + Rotation.FromYaw( side * 45f ).Forward * m.Radius * 0.7f * 39.37f, 25f ) != null ) land++;
			if ( land < 6 ) continue;
			m.Center = spot.Value;
			return true;
		}
		return false;
	}

	/// <summary>By its first item, seen from afar: a gun red, a bow or a tool orange, armor blue, medicine green, the rest (ammo) yellow.</summary>
	string ColorOf( BrCrate kind )
	{
		var item = kind.Items.Count == 0 ? null : ItemDatabase.Find( kind.Items[0].Item );
		if ( item == null ) return "#ffe640";
		if ( item.IsFirearm && !item.IsBow ) return "#ff3b30";
		if ( item.Kind == ItemKind.Weapon || item.Kind == ItemKind.Tool ) return "#ff9a2e";
		if ( item.ArmorSlot != ArmorSlot.None ) return "#3fa9ff";
		return item.Kind == ItemKind.Medical ? "#4dff6a" : "#ffe640";
	}

	// ------------------------------------------------------------------ what stands in the zone

	/// <summary>Houses and bases first, which need the most room; the crates last, some of them inside. All of it is there before anyone lands.</summary>
	void Furnish( BrMatch m )
	{
		var others = 0;
		foreach ( var other in _matches ) others += other.Objects;
		m.MaxObjects = Math.Max( 0, (_config.MaxObjects - others) * 3 / 5 );
		var share = Math.Min( 1f, m.Radius / _config.Radius );
		AddJobs( m, "house", _config.Houses * share );
		AddJobs( m, "base", _config.Bases * share );
		// a scene is about 6 props, the last one of three is a camp
		for ( var i = 0; i < _config.Props * share / 6f; i++ ) m.Jobs.Add( i % 3 == 2 ? "camp" : "cover" );
		AddJobs( m, "zombie", _config.Zombies * share );
		AddJobs( m, "crate", Math.Clamp( _config.Crates + _config.CratesPerPlayer * m.Started, 0, 200 ) );
		BuildNext( m );
	}

	void AddJobs( BrMatch m, string job, float count )
	{
		for ( var i = 0; i < count; i++ ) m.Jobs.Add( job );
	}

	/// <summary>Ten times a second, a few places tried and a few things built: the whole zone in one frame would freeze the server.</summary>
	void BuildNext( BrMatch m )
	{
		if ( m.State != "play" || m.Jobs.Count == 0 || !_matches.Contains( m ) ) return;
		After( 0.1f, () => BuildNext( m ) );
		for ( var work = 0; work < 24 && m.Jobs.Count > 0; work++ )
		{
			var job = m.Jobs[0];
			m.Tries++;
			if ( m.Tries <= (job == "house" ? 150 : job == "base" ? 60 : 30) && !Build( m, job ) ) continue;
			work += job == "house" || job == "base" ? 12 : job == "crate" ? 2 : 5;
			m.Jobs.RemoveAt( 0 );
			m.Tries = 0;
		}
	}

	/// <summary>One try at a random place; false: not there.</summary>
	bool Build( BrMatch m, string job )
	{
		if ( job == "crate" ) { SpawnCrate( m ); return true; }
		if ( job == "zombie" ) { SpawnZombie( m ); return true; }
		if ( m.Objects >= m.MaxObjects ) { m.Tries = 1000; return false; }
		var yaw = Game.Random.Float( 0f, 360f );
		var at = m.Center + Rotation.FromYaw( Game.Random.Float( 0f, 360f ) ).Forward * MathF.Sqrt( Game.Random.Float( 0f, 1f ) ) * m.Radius * 0.92f * 39.37f;
		var ground = OpenGround.Under( Scene, at.x, at.y, m.Room.Id );
		if ( ground.Normal.z < (job == "house" ? 0.99f : 0.95f) || !OnLand( m, ground ) ) return false;
		at = ground.EndPosition;
		foreach ( var spot in m.Spots ) if ( Flat( spot.At, at ) < spot.Meters + 16f ) return false;
		var meters = job == "house" ? BuildHouse( m, at, yaw ) : job == "base" ? BuildBase( m, at, yaw ) : BuildScene( m, at, yaw, job == "camp" ? _camps : _cover );
		if ( meters > 0f ) m.Spots.Add( new BrSpot { At = at, Meters = meters } );
		return meters > 0f;
	}

	/// <summary>The island's ground, dry, and not the road, which has no collision.</summary>
	bool OnLand( BrMatch m, SceneTraceResult hit ) =>
		hit.Hit && hit.Component is Terrain && Waters.IsDry( Scene, hit.EndPosition, 20f, m.Room.Id ) && !(FlatGrass.OnLegacyIsland && RoadFootprint.Contains( hit.EndPosition.x, hit.EndPosition.y ));

	/// <summary>Where a box of this size, around this point, stands on the lowest ground under it: the open ground of the island everywhere, that rises by
	/// that many meters at most, and no tree, rock, wall or thing already built in it. Null: not here.</summary>
	Vector3? Seat( BrMatch m, Vector3 at, float yaw, BBox box, float rise )
	{
		var turn = Rotation.FromYaw( yaw );
		var nx = Math.Clamp( (int)(box.Size.x / (3f * 39.37f)) + 2, 2, 9 );
		var ny = Math.Clamp( (int)(box.Size.y / (3f * 39.37f)) + 2, 2, 9 );
		var low = float.MaxValue;
		_high = float.MinValue;
		for ( var i = 0; i < nx; i++ )
		{
			for ( var j = 0; j < ny; j++ )
			{
				var point = at + turn * new Vector3( box.Mins.x + box.Size.x * i / (nx - 1), box.Mins.y + box.Size.y * j / (ny - 1), 0f );
				var hit = OpenGround.Under( Scene, point.x, point.y, m.Room.Id );
				if ( !OnLand( m, hit ) ) return null;
				low = Math.Min( low, hit.EndPosition.z );
				_high = Math.Max( _high, hit.EndPosition.z );
				if ( _high - low > rise * 39.37f ) return null;
			}
		}
		var seat = at.WithZ( low );
		var body = new BBox( box.Mins.WithZ( _high - low + 10f ), box.Maxs.WithZ( _high - low + Math.Max( 20f, box.Maxs.z ) ) );
		return Blocked( m, body, seat, turn ) ? null : seat;
	}

	bool Blocked( BrMatch m, BBox body, Vector3 at, Rotation turn )
	{
		var hit = RoomTrace.RunIn( Scene.Trace.Box( body, at, at ).Rotated( turn ).WithoutTags( "player", "hostilebot", "animal", "trigger", "ragdoll" ), m.Room.Id );
		return hit.Hit || hit.StartedSolid;
	}

	/// <summary>A model of the game on the ground; null: it does not fit there.</summary>
	Vector3? Place( BrMatch m, string path, Vector3 at, float yaw, float rise, float around )
	{
		var bounds = Model.Load( path ).Bounds;
		var gap = new Vector3( around, around, 0f ) * 39.37f;
		var seat = Seat( m, at, yaw, new BBox( bounds.Mins - gap, bounds.Maxs + gap ), rise );
		if ( seat == null ) return null;
		// what a model has under its origin is made to be in the ground; a foot above it goes down to it
		m.Room.SpawnProp( path, seat.Value + Vector3.Down * (Math.Max( 0f, bounds.Mins.z ) + 2f), yaw, true );
		m.Objects++;
		return seat;
	}

	/// <summary>Meters from its middle to its corners, 0: it does not fit. The same for the other two.</summary>
	float BuildHouse( BrMatch m, Vector3 at, float yaw )
	{
		var words = _houses[Game.Random.Int( 0, _houses.Count - 1 )].Split( ' ' );
		var path = $"models/legacy/{words[0]}/{words[0]}.vmdl";
		var seat = Place( m, path, at, yaw, words[1].ToFloat(), 1f );
		if ( seat == null ) return 0f;
		var half = Model.Load( path ).Bounds.Size * 0.5f;
		var turn = Rotation.FromYaw( yaw );
		// a floor with room for a crate and who opens it, around the middle: away from the walls
		for ( var i = 0; i < 8; i++ )
		{
			var over = seat.Value + turn * new Vector3( half.x * Game.Random.Float( -0.5f, 0.5f ), half.y * Game.Random.Float( -0.5f, 0.5f ), 1.8f * 39.37f );
			var floor = RoomTrace.RunIn( Scene.Trace.Ray( over, over + Vector3.Down * 2f * 39.37f ).WithoutTags( "player", "hostilebot", "animal", "trigger" ), m.Room.Id );
			if ( !floor.Hit || floor.StartedSolid || floor.Normal.z < 0.9f ) continue;
			if ( Blocked( m, new BBox( new Vector3( -24f, -24f, 14f ), new Vector3( 24f, 24f, 70f ) ), floor.EndPosition, turn ) ) continue;
			m.Inside.Add( floor.EndPosition );
			break;
		}
		return half.WithZ( 0f ).Length / 39.37f;
	}

	/// <summary>A camp or a few barricades. The first piece decides of the place, the others go where they fit.</summary>
	float BuildScene( BrMatch m, Vector3 at, float yaw, List<string> scenes )
	{
		var turn = Rotation.FromYaw( yaw );
		var first = true;
		foreach ( var piece in scenes[Game.Random.Int( 0, scenes.Count - 1 )].Split( ';' ) )
		{
			var words = piece.Trim().Split( ' ' );
			var name = words[0] == "barricade" ? "barricade_fence_deployable" : words[0];
			var spot = at + turn * new Vector3( words[1].ToFloat(), words[2].ToFloat(), 0f ) * 39.37f;
			var put = Place( m, name.Contains( "/" ) ? name : $"models/legacy/{name}/{name}.vmdl", spot, yaw + (words.Length > 3 ? words[3].ToFloat() : 0f) + Game.Random.Float( -6f, 6f ), 1.1f, 0.05f );
			if ( put == null && first ) return 0f;
			first = false;
		}
		return 7f;
	}

	/// <summary>One floor of 2 to 6 cells in wood or metal, drawn anew each time: doorways without doors, windows, gaps, a roof with holes. Only an opening a
	/// jump above the ground outside is a way in, and there is one at least; no wall inside shuts a room.</summary>
	float BuildBase( BrMatch m, Vector3 at, float yaw )
	{
		var wide = Game.Random.Int( 2, 3 );
		var deep = Game.Random.Int( 1, 2 );
		var half = new Vector3( wide, deep, 0f ) * BuildGrid.Half;
		var seat = Seat( m, at, yaw, new BBox( half * -1f - new Vector3( 39.37f, 39.37f, 0f ), half + new Vector3( 39.37f, 39.37f, 5f * 39.37f ) ), 1.7f );
		if ( seat == null ) return 0f;
		var kind = Game.Random.Int( 0, 1 ) == 0 ? "Wood" : "Metal";
		var foundation = ItemDatabase.Find( $"{kind} Foundation" );
		var turn = Rotation.FromYaw( yaw );
		// the floor 0.3 m over the highest ground: none shows through it
		var floor = _high + 0.3f * 39.37f;
		var origin = at - turn * new Vector3( wide - 1, deep - 1, 0f ) * BuildGrid.Half;

		var cells = new List<string>();
		var cut = wide * deep > 3 && Game.Random.Int( 0, 1 ) == 0;   // an L
		for ( var x = 0; x < wide; x++ )
			for ( var y = 0; y < deep; y++ )
				if ( !cut || x > 0 || y > 0 ) cells.Add( $"{x} {y}" );

		// each edge once: "x y" of the grid → how far its sill is above the ground outside, -1 inside the base
		var edges = new Dictionary<string, float>();
		var corners = new List<string>();
		var door = "";
		var lowest = float.MaxValue;
		foreach ( var cell in cells )
		{
			var cx = cell.Split( ' ' )[0].ToInt();
			var cy = cell.Split( ' ' )[1].ToInt();
			for ( var side = 0; side < 4; side++ )
			{
				var dx = side == 0 ? 1 : side == 1 ? -1 : 0;
				var dy = side == 2 ? 1 : side == 3 ? -1 : 0;
				var corner = $"{2 * cx + (side < 2 ? 1 : -1)} {2 * cy + (side % 2 == 0 ? 1 : -1)}";
				if ( !corners.Contains( corner ) ) corners.Add( corner );
				var edge = $"{2 * cx + dx} {2 * cy + dy}";
				if ( edges.ContainsKey( edge ) ) continue;
				edges[edge] = -1f;
				if ( cells.Contains( $"{cx + dx} {cy + dy}" ) ) continue;
				var outside = origin + turn * new Vector3( 2f * cx + dx * 1.35f, 2f * cy + dy * 1.35f, 0f ) * BuildGrid.Half;
				var ground = OpenGround.Under( Scene, outside.x, outside.y, m.Room.Id );
				edges[edge] = OnLand( m, ground ) ? Math.Max( 0f, floor - ground.EndPosition.z ) : 1000f;
				if ( edges[edge] >= lowest ) continue;
				lowest = edges[edge];
				door = edge;
			}
		}
		if ( lowest > DoorStep ) return 0f;

		var pieces = new List<string>();
		foreach ( var cell in cells ) pieces.Add( $"Foundation {2 * cell.Split( ' ' )[0].ToInt()} 0 {2 * cell.Split( ' ' )[1].ToInt()}" );
		foreach ( var corner in corners ) pieces.Add( $"Pillar {corner.Split( ' ' )[0]} 1 {corner.Split( ' ' )[1]}" );
		foreach ( var edge in edges.Keys )
		{
			var draw = Game.Random.Float( 0f, 1f );
			var wall = edges[edge] < 0f ? (draw < 0.45f ? "Doorway" : "")
				: edge == door ? "Doorway"
				: edges[edge] > DoorStep ? (draw < 0.4f ? "Window" : "Wall")
				: draw < 0.35f ? "Doorway" : draw < 0.5f ? "" : draw < 0.7f ? "Window" : "Wall";
			if ( wall != "" ) pieces.Add( $"{wall} {edge.Split( ' ' )[0]} 1 {edge.Split( ' ' )[1]}" );
		}
		foreach ( var cell in cells ) if ( Game.Random.Float( 0f, 1f ) < 0.8f ) pieces.Add( $"Ceiling {2 * cell.Split( ' ' )[0].ToInt()} 1 {2 * cell.Split( ' ' )[1].ToInt()}" );

		// the same floor as the game's own ready-made bases (StructureMaster.FloorTop): the boards of wood are uneven
		var top = foundation.PlaceModel.Bounds.Maxs.z - (kind == "Wood" ? 4f : 0f);
		using ( Rooms.BornIn( m.Room.Id ) )
		{
			var built = StructureMaster.Create( Scene, origin.WithZ( floor - top ), yaw );
			built.OwnerSteamId = "";
			foreach ( var piece in pieces )
			{
				var words = piece.Split( ' ' );
				built.Spawn( ItemDatabase.Find( $"{kind} {words[0]}" ), words[1].ToInt(), words[2].ToInt(), words[3].ToInt(), 0 );
			}
		}
		m.Objects += pieces.Count;
		// two bases of three have something in them
		for ( var i = Game.Random.Int( 0, 2 ); i > 0; i-- )
		{
			var cell = cells[Game.Random.Int( 0, cells.Count - 1 )].Split( ' ' );
			m.Inside.Add( origin.WithZ( floor ) + turn * new Vector3( 2f * cell[0].ToInt() + Game.Random.Float( -0.5f, 0.5f ), 2f * cell[1].ToInt() + Game.Random.Float( -0.5f, 0.5f ), 0f ) * BuildGrid.Half );
		}
		return half.Length / 39.37f;
	}

	/// <summary>By packs of three around what was built: they guard its loot.</summary>
	void SpawnZombie( BrMatch m )
	{
		var all = 0;
		foreach ( var other in _matches ) all += other.Zombies.Count;
		if ( all >= _config.MaxZombies ) return;
		var pack = m.Zombies.Count % 3 > 0 ? m.Zombies[m.Zombies.Count - 1] : null;
		var by = m.Spots.Count == 0 ? null : m.Spots[Game.Random.Int( 0, m.Spots.Count - 1 )];
		var spot = pack != null && pack.IsValid ? m.Room.FreeSpot( pack.WorldPosition, 8f ) : by != null ? m.Room.FreeSpot( by.At, by.Meters + 6f ) : m.Room.FreeSpot( m.Center, m.Radius * 0.9f );
		if ( spot == null ) return;
		var born = m.Room.SpawnMob( Game.Random.Int( 0, 3 ) == 0 ? "Slow Zombie" : "Zombie", spot.Value + Vector3.Up * 10f );
		if ( born != null ) m.Zombies.Add( born );
	}

	/// <summary>The gas takes those it reaches: nobody goes back there, and they cost the server.</summary>
	void SweepZombies( BrMatch m )
	{
		for ( var i = m.Zombies.Count - 1; i >= 0; i-- )
		{
			var mob = m.Zombies[i];
			var alive = mob != null && mob.IsValid && !mob.IsDead;
			if ( alive && Flat( mob.WorldPosition, m.Center ) <= m.Zone.Radius + 15f ) continue;
			if ( alive ) mob.GameObject.Destroy();
			m.Zombies.RemoveAt( i );
		}
	}

	/// <summary>On the island this plugin has no say. In a match: wolves and bears only, and its own zombies, which do not ask.</summary>
	public override bool? CanSpawnAnimal( string kind, string species, Vector3 position )
	{
		foreach ( var m in _matches )
			if ( m.Room != null && m.Room.Id == Rooms.Scoped ) return species.Contains( "Wolf" ) || species.Contains( "Bear" ) ? null : false;
		return null;
	}

	/// <summary>The game's sack of a zombie killed in a match: weapons and medicine instead of blueprints.</summary>
	public override void OnLootBagSpawned( LootSack bag )
	{
		var contents = bag.GetComponent<ItemContainer>();
		if ( contents == null || contents.DisplayName == null || !contents.DisplayName.EndsWith( "Zombie Sack" ) ) return;
		var room = RoomOf( bag.GameObject );
		var kind = DrawLoot();
		if ( room == null || kind == null ) return;
		foreach ( var m in _matches )
		{
			if ( m.Room != room ) continue;
			contents.Clear();
			FillCrate( contents, kind );
		}
	}

	/// <summary>One of the crates of the settings, by weight; null: there are none.</summary>
	BrCrate DrawLoot()
	{
		var total = 0;
		foreach ( var kind in _config.Loot ) total += Math.Max( 0, kind.Weight );
		if ( total == 0 ) return null;
		var draw = Game.Random.Int( 1, total );
		foreach ( var kind in _config.Loot )
		{
			draw -= Math.Max( 0, kind.Weight );
			if ( draw <= 0 ) return kind;
		}
		return null;
	}

	/// <summary>Inside a house or a base while there is room, then one in two by what was built, the others anywhere.</summary>
	void SpawnCrate( BrMatch m )
	{
		Vector3? spot = null;
		if ( m.Inside.Count > 0 )
		{
			spot = m.Inside[0];
			m.Inside.RemoveAt( 0 );
		}
		else if ( m.Spots.Count > 0 && Game.Random.Int( 0, 1 ) == 0 )
		{
			var by = m.Spots[Game.Random.Int( 0, m.Spots.Count - 1 )];
			spot = m.Room.FreeSpot( by.At, by.Meters + 3f );
		}
		if ( spot == null ) spot = m.Room.FreeSpot( m.Center, m.Radius * 0.95f );
		var kind = DrawLoot();
		if ( spot == null || kind == null ) return;
		var crate = m.Room.SpawnLootBag( spot.Value + Vector3.Up * 10f, kind.Title, "", 3600f, 8, $"models/legacy/{kind.Model}/{kind.Model}.vmdl" );
		if ( crate == null ) return;
		m.Crates.Add( crate );
		m.Colors[crate.Id.ToString()] = ColorOf( kind );
		FillCrate( crate, kind );
	}

	void FillCrate( ItemContainer crate, BrCrate kind )
	{
		foreach ( var item in kind.Items ) Give( crate, item.Item, item.Amount );
		Attach( crate );
	}

	/// <summary>Some of the guns in it get attachments, rarely several.</summary>
	void Attach( ItemContainer crate )
	{
		for ( var i = 0; i < crate.Slots.Count; i++ )
		{
			var stack = crate.Get( i );
			if ( stack.IsEmpty || stack.Definition.MaxModSlots == 0 || Game.Random.Float( 0f, 1f ) >= _config.AttachmentChance ) continue;
			var draw = Game.Random.Float( 0f, 1f );
			var left = new List<string>( _attachments );
			var count = Math.Min( draw < 0.05f ? 3 : draw < 0.25f ? 2 : 1, stack.Definition.MaxModSlots );
			var gun = WorldSave.SlotData.Of( i, stack );
			for ( var n = 0; n < count; n++ )
			{
				var name = left[Game.Random.Int( 0, left.Count - 1 )];
				left.Remove( name );
				var mod = ItemDatabase.Find( name );
				if ( mod != null ) gun.Mods = gun.Mods | mod.ModFlag;
			}
			gun.ModSlotRoll = Math.Max( gun.ModSlotRoll, count + 1 );   // its slots, plus 1
			crate.SetSlot( i, gun.ToStack() );
		}
	}

	// ------------------------------------------------------------------ bots

	/// <summary>Players and bots.</summary>
	int Left( BrMatch m ) => Standing( m ).Count + m.Bots.Count;

	/// <summary>They are in the plane, and jump one after the other along the circle.</summary>
	void AddBots( BrMatch m )
	{
		var room = _config.MaxBots;
		foreach ( var other in _matches ) room -= other.Bots.Count;
		var count = Math.Min( Math.Min( room, _names.Count ), m.Fill - m.Real );
		for ( var i = 0; i < count; i++ )
		{
			var name = _names[i];
			m.Bots[name] = new BrBot();
			After( (300f + m.Radius * JumpPart * 2f * (i + Game.Random.Float( 0.2f, 0.8f )) / count) / PlaneSpeed, () => { if ( m.State == "play" ) Jump( m, name ); } );
		}
	}

	/// <summary>Out of the plane, toward open ground in the circle below; without a plane, it is there at once.</summary>
	void Jump( BrMatch m, string name )
	{
		var flying = m.Plane != null && m.Plane.IsValid();
		var from = flying ? m.Plane.Exit : m.Center;
		var spot = m.Room.FreeSpot( from, flying ? 120f : m.Radius * 0.8f );
		if ( spot == null || Flat( spot.Value, m.Center ) > m.Radius * 0.9f ) spot = m.Room.FreeSpot( m.Center, m.Radius * 0.5f );
		var at = spot == null ? m.Center : spot.Value;
		var rock = new Dictionary<string, int>();
		rock["Rock"] = 1;
		DefineBot( new PluginBot { Name = name, Behavior = "fighter", Kit = rock, Range = m.Radius, Accuracy = _config.BotAccuracy } );
		var bot = m.Room.SpawnBot( name, at, Game.Random.Float( 0f, 360f ) );
		if ( bot == null )
		{
			m.Bots.Remove( name );
			CheckLeft( m );
			return;
		}
		bot.Home = m.Center;
		m.Bots[name].Body = bot;
		if ( flying ) Parachute( bot, from, bot.WorldPosition );
	}

	BrMatch MatchOf( HostileBot bot )
	{
		foreach ( var m in _matches ) if ( bot != null && bot.PluginName != null && m.Bots.ContainsKey( bot.PluginName ) && m.Bots[bot.PluginName].Body == bot ) return m;
		return null;
	}

	float Flat( Vector3 a, Vector3 b ) => a.WithZ( 0f ).Distance( b.WithZ( 0f ) ) / 39.37f;

	/// <summary>Each second: out of the gas first, then to a crate until it is armed, then around the next circle. It shoots who it sees on
	/// the way. In the last circle it hunts.</summary>
	void Lead( BrMatch m, BrBot b )
	{
		var bot = b.Body;
		var next = Math.Min( m.Zone.Radius, m.Closing ? RadiusAt( m, m.Step ) : RadiusAt( m, m.Step + 1 ) );
		bot.FightRange = Math.Max( 5f, m.Zone.Radius );
		var gas = Flat( bot.WorldPosition, m.Center ) > m.Zone.Radius;
		bot.Rush = gas || bot.Weapon == null;
		if ( b.Crate != null && (!b.Crate.IsValid() || b.Crate.IsEmpty || Flat( b.Crate.WorldPosition, m.Center ) > m.Zone.Radius) ) b.Crate = null;
		if ( b.Crate != null && Flat( bot.WorldPosition, b.Crate.WorldPosition ) < 2f )
		{
			for ( var i = 0; i < b.Crate.Slots.Count; i++ )
			{
				var stack = b.Crate.Get( i );
				if ( stack.IsEmpty ) continue;
				bot.Inventory.Give( stack.Definition, stack.Amount, stack );
				b.Crate.SetSlot( i, ItemStack.Empty );
			}
			bot.RefreshEquipment();
			b.Crate = null;
			bot.GoTo = null;
		}
		if ( m.Step > _config.Steps && !gas ) { bot.GoTo = null; bot.Rush = false; return; }
		// still on its way to a place the next circle keeps
		if ( bot.GoTo != null && RealTime.Now < b.Until && Flat( bot.GoTo.Value, bot.WorldPosition ) > 2f && Flat( bot.GoTo.Value, m.Center ) <= Math.Max( next, gas ? 0f : m.Zone.Radius * 0.8f ) ) return;
		if ( b.Crate != null && RealTime.Now >= b.Until ) m.Unreached.Add( b.Crate );
		var wants = bot.Weapon == null || Game.Random.Int( 0, 2 ) == 0;
		b.Crate = gas || !wants ? null : CrateFor( m, bot );
		var spot = b.Crate != null ? b.Crate.WorldPosition : m.Room.FreeSpot( m.Center, next * 0.8f );
		bot.GoTo = spot == null ? m.Center : spot.Value;
		b.Until = RealTime.Now + 15f + Flat( bot.GoTo.Value, bot.WorldPosition ) / 3f;
	}

	/// <summary>The nearest crate with something in it, that no other bot runs to; one without a weapon looks for a weapon.</summary>
	ItemContainer CrateFor( BrMatch m, HostileBot bot )
	{
		ItemContainer best = null;
		foreach ( var crate in m.Crates )
		{
			if ( !crate.IsValid() || crate.IsEmpty || m.Unreached.Contains( crate ) || Flat( crate.WorldPosition, m.Center ) > m.Zone.Radius * 0.9f ) continue;
			if ( best != null && Flat( crate.WorldPosition, bot.WorldPosition ) >= Flat( best.WorldPosition, bot.WorldPosition ) ) continue;
			var gun = bot.Weapon != null;
			for ( var i = 0; i < crate.Slots.Count; i++ ) if ( !crate.Get( i ).IsEmpty && crate.Get( i ).Definition.IsFirearm ) gun = true;
			var taken = false;
			foreach ( var other in m.Bots.Values ) if ( other.Crate == crate ) taken = true;
			if ( gun && !taken ) best = crate;
		}
		return best;
	}

	public override bool? CanBotTarget( HostileBot bot, RustPlayer player )
	{
		var m = MatchOf( bot );
		return m == null ? null : m.State == "play" && MatchOf( player ) == m && !m.In[player.SteamId].Out && !player.Parachuting;
	}

	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		return m == null ? null : m.State == "play";
	}

	/// <summary>Its bag holds what it found.</summary>
	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return;
		m.Bots.Remove( bot.PluginName );
		Feed( m, bot.DisplayName, info, info.Attacker == null );
		After( 0f, () => { if ( _matches.Contains( m ) ) CheckLeft( m ); } );
	}

	/// <summary>The kill feed, and the kill of who did it.</summary>
	void Feed( BrMatch m, string victim, RustLegacy.DamageInfo info, bool gas )
	{
		var killer = PlayerOf( info.Attacker );
		var by = "";
		if ( killer != null && killer.DisplayName != victim && MatchOf( killer ) == m )
		{
			m.In[killer.SteamId].Kills++;
			by = killer.DisplayName;
		}
		else if ( info.Attacker != null && info.Attacker.IsValid() )
		{
			var bot = info.Attacker.Components.GetInAncestorsOrSelf<HostileBot>();
			if ( bot != null ) by = bot.DisplayName;
			var mob = info.Attacker.Components.GetInAncestorsOrSelf<Animal>();
			if ( mob != null ) by = mob.SpeciesName;
		}
		var icon = ItemImage( info.Weapon, true );
		m.Room.NotifyAll( new PluginNotice { Style = "kill", Title = by != "" ? by : gas ? "The gas" : "Died", Icon = icon == "" ? "close" : icon, Text = victim, Color = Accent, Seconds = 5f } );
	}

	// ------------------------------------------------------------------ the clock

	void Tick()
	{
		foreach ( var m in _matches.ToList() )
		{
			foreach ( var f in new List<BrPlayer>( m.In.Values ) )
			{
				if ( m.Room.Has( f.P ) ) continue;
				TakeOut( m, f.P );   // taken out of the room by something else
				CheckLeft( m );
			}
			if ( m.State == "wait" && m.StartsAt > 0f && RealTime.Now >= m.StartsAt ) StartMatch( m, false );
			else if ( m.State == "play" ) Second( m );
		}
		// who stopped watching
		foreach ( var p in Players )
		{
			if ( !_shown.ContainsKey( p.SteamId ) || SeenBy( p ) != null ) continue;
			ClearScreen( p );
		}
	}

	void Second( BrMatch m )
	{
		if ( RealTime.Now >= m.Until ) Next( m );
		foreach ( var f in Standing( m ) )
		{
			if ( m.State != "play" ) return;   // the gas just took the last but one
			// seen from above: a hill higher than the wall is still inside
			var gas = !f.P.Parachuting && f.P.WorldPosition.WithZ( 0f ).Distance( m.Center.WithZ( 0f ) ) > m.Zone.Radius * 39.37f;
			if ( gas != f.InGas )
			{
				f.InGas = gas;
				if ( gas )
				{
					SetStatus( f.P, "gas", "In the gas, run to the circle", Accent, "warning" );
					SetMarker( f.P, "circle", m.Center + Vector3.Up * 60f, "Circle", "my_location", Accent );   // nothing else is seen from in there
				}
				else ClearGas( f.P );
			}
			if ( gas ) f.P.TakeDamage( new RustLegacy.DamageInfo( _config.GasDamage * (1f + m.Step * 0.5f), RustLegacy.DamageType.Generic ) );
		}
		foreach ( var name in new List<string>( m.Bots.Keys ) )
		{
			if ( m.State != "play" ) return;
			var b = m.Bots[name];
			if ( b.Body == null || !b.Body.IsValid() || b.Body.Parachuting ) continue;
			Lead( m, b );
			if ( Flat( b.Body.WorldPosition, m.Center ) > m.Zone.Radius ) b.Body.TakeDamage( new RustLegacy.DamageInfo( _config.GasDamage * (1f + m.Step * 0.5f), RustLegacy.DamageType.Generic ) );
		}
		if ( m.State != "play" ) return;
		FindSupplies( m );
		SweepZombies( m );
		foreach ( var p in Audience( m ) )
		{
			ShowCard( m, p );
			Guide( m, p );
		}
	}

	// ------------------------------------------------------------------ minimap and compass

	/// <summary>A drop's crates are out of the plane: their own icons replace its point.</summary>
	void FindSupplies( BrMatch m )
	{
		foreach ( var crate in Scene.GetAllComponents<SupplyCrate>() )
		{
			if ( m.Supplies.Contains( crate ) || RoomOf( crate.GameObject ) != m.Room ) continue;
			m.Supplies.Add( crate );
			Attach( crate.GameObject.GetComponent<ItemContainer>() );
			foreach ( var drop in m.Drops.ToList() ) if ( Flat( drop, crate.WorldPosition ) < 200f ) m.Drops.Remove( drop );
		}
		foreach ( var crate in m.Supplies.ToList() ) if ( !crate.IsValid() ) m.Supplies.Remove( crate );
	}

	/// <summary>Both circles on the minimap, the airdrops and the nearest crates there and on the compass. A supply crate on the ground also has a marker,
	/// for who has it in sight, until they are next to it.</summary>
	void Guide( BrMatch m, RustPlayer p )
	{
		SetMinimap( p, new PluginMinimap { Meters = Math.Max( 160f, m.Step > 0 ? RadiusAt( m, m.Step - 1 ) * 2.4f : m.Radius * 2.4f ), Monuments = false, Beds = false } );
		SetCompass( p, true );
		var before = _icons.ContainsKey( p.SteamId ) ? _icons[p.SteamId] : new List<string>();
		var now = new List<string>();
		for ( var i = 0; i < m.Drops.Count; i++ )
		{
			now.Add( $"drop{i}" );
			SetMapIcon( p, $"drop{i}", m.Drops[i], new PluginMapIcon { Icon = "flight", Color = "#ffd200", Size = 22f, Label = "Airdrop", OnCompass = true } );
		}
		foreach ( var crate in m.Supplies )
		{
			var id = crate.Id.ToString();
			if ( crate.Landed && Flat( crate.WorldPosition, p.WorldPosition ) < SupplyNear ) continue;
			now.Add( id );
			if ( crate.Landed )
			{
				RemoveMapIcon( p, id );
				SetMarker( p, id, crate.WorldPosition + Vector3.Up * 90f, "Airdrop", "inventory_2", "#ffd200", true );   // the maps and the compass show it too
			}
			else SetMapIcon( p, id, crate.GameObject, new PluginMapIcon { Icon = "inventory_2", Color = "#ffd200", Size = 22f, OnCompass = true } );
		}
		var near = new List<ItemContainer>();
		foreach ( var crate in m.Crates ) if ( crate.IsValid() && !crate.IsEmpty && Flat( crate.WorldPosition, p.WorldPosition ) < CrateMeters ) near.Add( crate );
		for ( var n = 0; n < CratesShown && near.Count > 0; n++ )
		{
			var best = near[0];
			foreach ( var crate in near ) if ( Flat( crate.WorldPosition, p.WorldPosition ) < Flat( best.WorldPosition, p.WorldPosition ) ) best = crate;
			near.Remove( best );
			now.Add( best.Id.ToString() );
			var color = m.Colors[best.Id.ToString()];
			SetMapIcon( p, best.Id.ToString(), best.WorldPosition, new PluginMapIcon { Icon = "package_2", Color = color, Size = 17f, Edge = false, OnCompass = true } );
			SetGlow( p, best.Id.ToString(), best.GameObject, new PluginGlow { Color = color, Fill = 0.2f, Width = 0.3f } );
		}
		foreach ( var id in before ) if ( !now.Contains( id ) ) RemoveIcon( p, id );
		_icons[p.SteamId] = now;
	}

	void RemoveIcon( RustPlayer p, string id )
	{
		RemoveMapIcon( p, id );
		RemoveMarker( p, id );
		RemoveGlow( p, id );
	}

	/// <summary>The match is over for them, or they no longer watch: nothing of it stays on their screen.</summary>
	void ClearScreen( RustPlayer p )
	{
		ClearGas( p );
		RemoveHud( p, "card" );
		RemoveHud( p, "legend" );
		_shown.Remove( p.SteamId );
		RemoveMinimap( p );
		SetCompass( p, null );
		if ( !_icons.ContainsKey( p.SteamId ) ) return;
		foreach ( var id in _icons[p.SteamId] ) RemoveIcon( p, id );
		_icons.Remove( p.SteamId );
	}

	void ClearGas( RustPlayer p )
	{
		RemoveStatus( p, "gas" );
		RemoveMarker( p, "circle" );
	}

	/// <summary>Wait, closing, wait... Each step waits 60 % of its time. After the last one the circle closes for good: no match lasts for ever.</summary>
	void Next( BrMatch m )
	{
		var seconds = StepSeconds( m );
		m.Closing = !m.Closing;
		if ( !m.Closing )
		{
			m.NextZone.Radius = m.Step >= _config.Steps ? 0.1f : RadiusAt( m, m.Step + 1 );
			m.Until = RealTime.Now + seconds * 0.6f;
			return;
		}
		m.Step++;
		var last = m.Step > _config.Steps;
		var radius = last ? 0f : RadiusAt( m, m.Step );
		m.Until = RealTime.Now + (last ? 3600f : seconds * 0.4f);
		m.Zone.Shrink( radius, seconds * 0.4f );
		m.Room.NotifyAll( new PluginNotice { Id = "wall", Title = last ? "The circle closes for good" : "The wall is closing", Text = last ? "Finish it" : $"Down to {(int)radius} m", Icon = "warning", Color = Accent, Seconds = 5f, Sound = "plugin_alarm" } );
		// two in a match: at the first closing, and halfway
		if ( !last && (m.Step == 1 || m.Step == Math.Max( 2, _config.Steps / 2 )) ) Airdrop( m );
	}

	/// <summary>In the circle that comes after its landing, near the middle: its crates fall up to 120 m apart.</summary>
	void Airdrop( BrMatch m )
	{
		var circle = RadiusAt( m, m.Step + (int)Math.Ceiling( AirdropSeconds / StepSeconds( m ) ) );
		var spot = m.Room.FreeSpot( m.Center, circle * 0.5f );
		var at = spot == null ? m.Center : spot.Value;
		m.Room.CallAirdrop( at );
		m.Room.NotifyAll( new PluginNotice { Id = "br", Style = "banner", Place = "top", Title = "Airdrop on its way", Text = $"{MapCell( at )}, on the ground in 2 minutes", Icon = "flight", Color = "#ffd200", Seconds = 7f, Sound = "plugin_horn" } );
		m.Drops.Add( at );
	}

	void ShowCard( BrMatch m, RustPlayer p )
	{
		var last = m.Step > _config.Steps;
		var title = last ? "<b>Last circle</b>" : m.Closing ? "<b>Wall closing</b>  {time}" : "<b>Next shrink</b>  {time}";
		var rows = new List<string> { $"Players left|<color={Accent}>{Left( m )}</color>" };
		if ( m.In.ContainsKey( p.SteamId ) ) rows.Add( $"Kills|{m.In[p.SteamId].Kills}" );
		var card = m.Id + " " + m.Step + title + string.Join( "\n", rows );
		if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == card ) return;
		_shown[p.SteamId] = card;
		SetHud( p, "card", new PluginHudBlock { X = 100, Y = 70, Look = "card", Color = Accent, Text = title, Rows = rows, Countdown = last ? 0f : Math.Max( 1f, m.Until - RealTime.Now ) } );
	}

	/// <summary>Someone fell or left: one left has won (alone from the start, they practice until they fall). No player left: the bots won.</summary>
	void CheckLeft( BrMatch m )
	{
		if ( m.In.Count == 0 ) { Close( m ); return; }
		if ( m.State != "play" ) return;
		var left = Standing( m );
		if ( left.Count == 0 ) End( m, null );
		else if ( left.Count == 1 && m.Bots.Count == 0 && m.Started > 1 ) End( m, left[0] );
	}

	/// <summary><paramref name="winner"/>: null for nobody.</summary>
	void End( BrMatch m, BrPlayer winner )
	{
		m.State = "over";
		foreach ( var b in m.Bots.Values ) if ( b.Body != null && b.Body.IsValid() ) b.Body.HoldFire = true;
		foreach ( var p in Audience( m ) )
		{
			ClearScreen( p );
			ClearArrows( p );
			var won = winner != null && winner.P == p;
			var kills = m.In.ContainsKey( p.SteamId ) ? $"{KillsOf( m.In[p.SteamId] )}, back" : "Back";
			Notify( p, new PluginNotice { Id = "br", Style = "banner", Place = "top", Title = won ? "You are the last one standing" : winner != null ? $"{winner.P.DisplayName} is the last one standing" : m.Bots.Count > 0 && Standing( m ).Count == 0 ? "The bots win" : "The match is over", Text = kills + " home in {time}", Icon = "emoji_events", Color = won ? "#ffd200" : Accent, Seconds = 8f, Sound = won ? "plugin_win" : "plugin_lose" } );
		}
		if ( winner != null && Ranked( m ) )
		{
			_data.Wins[winner.P.SteamId] = Wins( winner.P.SteamId ) + 1;
			_data.Owed[winner.P.SteamId] = LastWipe();
			SaveData( _data );
		}
		if ( winner != null && m.Real > 1 && !m.Private ) Broadcast( $"<color=#ffd200><b>{winner.P.DisplayName}</b></color> is the last one standing, out of {m.Started} players." );
		if ( winner != null ) m.Scores[winner.P.SteamId] = 0;
		if ( winner != null || Standing( m ).Count == 0 ) MatchOver( m.Id, m.Scores );   // not when an admin stops it
		After( 8f, () => { if ( _matches.Contains( m ) ) Finish( m ); } );
	}

	/// <summary>The winner is paid here, not at the last kill: their own inventory has to be back first.</summary>
	void Finish( BrMatch m )
	{
		foreach ( var f in new List<BrPlayer>( m.In.Values ) )
		{
			Leave( m, f.P );
			PayOwed( f.P );
			if ( !m.Private && Refusal( f.P ) == "" ) Notify( f.P, new PluginNotice { Id = "invite", Title = "Battle Royale", Text = "Play again?", Icon = "local_fire_department", Color = Accent, Seconds = 12f, Accept = "/games play br", AcceptText = "Play again", RefuseText = "Not now" } );
		}
		Close( m );
	}

	/// <summary>The crates, the animals, what was built and the wall go with the room; who was watching goes back where they were.</summary>
	void Close( BrMatch m )
	{
		_matches.Remove( m );
		m.State = "over";
		m.Room.Close();
	}

	/// <summary>What they won, once home and alive: written at the end of the match, a disconnection or a restart loses nothing.</summary>
	void PayOwed( RustPlayer p )
	{
		if ( p.IsDead || Playing( p ) != "" || RoomOf( p ) != null || !_data.Owed.ContainsKey( p.SteamId ) ) return;
		var wipe = _data.Owed[p.SteamId];
		_data.Owed.Remove( p.SteamId );
		SaveData( _data );
		if ( wipe == LastWipe() ) Prize( p );
	}

	/// <summary>Once an hour: friends could fall on purpose, in a loop.</summary>
	void Prize( RustPlayer p )
	{
		if ( _config.Prize.Count == 0 ) return;
		var now = DateTime.UtcNow.Ticks / 10000000L;
		var wait = _data.Paid.ContainsKey( p.SteamId ) ? _data.Paid[p.SteamId] + _config.PrizeMinutes * 60L - now : 0L;
		if ( wait > 0 ) { Reply( p, $"Your next Battle Royale prize is {wait / 60 + 1} min away." ); return; }
		_data.Paid[p.SteamId] = now;
		SaveData( _data );
		foreach ( var prize in _config.Prize ) Pay( p, prize.Item, prize.Amount );
		Notify( p, new PluginNotice { Title = "You won the prize", Text = Wins( p.SteamId ) == 1 ? "Your first match won" : $"{Wins( p.SteamId )} matches won", Icon = "emoji_events", Color = "#ffd200", Seconds = 6f, Sound = "plugin_coin" } );
	}

	/// <summary>In their own inventory; what does not fit falls in a bag at their feet, a second later: they are on their way back.</summary>
	void Pay( RustPlayer p, string item, int amount )
	{
		var left = Give( p, item, amount );
		if ( left > 0 ) After( 1f, () => { if ( p.IsValid() ) Give( SpawnLootBag( p.WorldPosition, "Your prize", "", 600f ), item, left ); } );
	}

	// ------------------------------------------------------------------ in and out

	/// <summary>Calls for players, once a minute at most: joining and leaving in a loop must not fill the chat.</summary>
	void Invite( RustPlayer by, BrMatch m, string text )
	{
		if ( RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		Broadcast( $"{text} <b>/br join</b> to play." );
		foreach ( var p in Players )
			if ( p != by && !p.IsDead && Playing( p ) == "" && RoomOf( p ) == null ) Notify( p, new PluginNotice { Id = "invite", Title = "Battle Royale", Text = text, Icon = "local_fire_department", Color = Accent, Seconds = 12f, Accept = $"/games join br {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
	}

	/// <summary>Why this player cannot come in now; "" when they can.</summary>
	string Refusal( RustPlayer p )
	{
		var why = CannotPlay( p );
		if ( why != "" ) return why;
		var blocked = CallPlugin( "RaidBlock", "blocked", p.SteamId );
		return blocked == null || blocked == "" || blocked == "0" ? "" : "Not during a raid.";
	}

	/// <summary>Into the room with a Rock, or they stay out.</summary>
	void TakeIn( BrMatch m, RustPlayer p )
	{
		if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); return; }   // the game keeps their things and gives them back
		CloseMenu( p );
		_data.Names[p.SteamId] = p.DisplayName;
		SaveData( _data );
		m.In[p.SteamId] = new BrPlayer { P = p };
		Give( p, "Rock" );
	}

	/// <summary>Out of the room, which puts them back where they were, with their own things.</summary>
	void Leave( BrMatch m, RustPlayer p )
	{
		TakeOut( m, p );   // first: the room respawns the dead, who must not get the hooks of a player here
		m.Room.Remove( p );
	}

	/// <summary>No more part of the match: their HUD goes.</summary>
	void TakeOut( BrMatch m, RustPlayer p )
	{
		m.In.Remove( p.SteamId );
		ClearScreen( p );
	}

	long LastWipe()
	{
		foreach ( var save in Scene.GetAllComponents<WorldSave>() ) return save.LastWipe;
		return 0;
	}

	/// <summary>They left the server from a game of an older version, which kept their things.</summary>
	void GiveOld( RustPlayer p )
	{
		if ( !_data.Kept.ContainsKey( p.SteamId ) ) return;
		var old = _data.Kept[p.SteamId];
		_data.Kept.Remove( p.SteamId );
		SaveData( _data );
		if ( (old.Wipe != 0 && old.Wipe != LastWipe()) || old.Given == p.GameObject.Id.ToString() ) return;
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

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		if ( LeaveQueue( player.SteamId ) ) After( 0f, Lobby );
		foreach ( var m in _matches.ToList() )
		{
			if ( !m.In.ContainsKey( player.SteamId ) ) continue;
			Leave( m, player );
			CheckLeft( m );
		}
	}

	/// <summary>No /home or /tpa out of the game.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "br" && !IsAdmin( player ) ? "Leave the game first: /br leave" : null;

	RustPlayer PlayerOf( GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		return attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
	}

	/// <summary>The fighters hurt each other whatever rl_pvp says, teammates or not; nobody is hurt once it is over.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		if ( m.State != "play" || m.In[victim.SteamId].Out ) return false;
		return MatchOf( PlayerOf( info.Attacker ) ) == m ? true : null;   // the bots: the room has no one else's
	}

	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null || m.In[player.SteamId].Out ) return;
		var fallen = m.In[player.SteamId];
		var place = Left( m );
		fallen.Out = true;
		m.Scores[player.SteamId] = -place;
		m.Room.Watch( player );
		ClearGas( player );
		Feed( m, player.DisplayName, info, fallen.InGas );
		CheckLeft( m );
		if ( m.Started > 1 ) Notify( player, new PluginNotice { Id = "place", Title = $"Place {place} of {m.Started}", Text = $"{KillsOf( fallen )}.{(m.State == "play" ? " Watch the end, or /br leave: your things wait for you." : "")}", Icon = "military_tech", Color = Accent, Seconds = 9f, Sound = "plugin_lose" } );
	}

	/// <summary>They pressed Respawn before the game made them watch.</summary>
	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) PayOwed( player );   // they were dead when they came back to the server
		if ( m == null || !m.In[player.SteamId].Out ) return;
		player.Inventory.Clear();
		m.Room.Watch( player );
	}

	/// <summary>A blueprint read here would be known at home.</summary>
	public override bool? CanUseItem( RustPlayer player, ItemDefinition item ) => item.Kind == ItemKind.Blueprint && MatchOf( player ) != null ? false : null;
	/// <summary>Everyone starts equal, whatever blueprints they know.</summary>
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
