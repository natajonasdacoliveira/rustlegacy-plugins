// RaidTraining: eight short raids, from a shack to a defended clan base, each with one thing to learn. /raidtraining opens the Games window: create
// a raid, or join one that waits. A furnished base stands in front of you: get in, take the loot, bring it back to the start. The clock and the
// sulfur you burnt stop there.
// Three stars, each on its own: the time, the sulfur (never more than the cheapest way in) and the loot (every box worth its charges). The end
// card compares you with the cheapest way and with the record; Y goes on to the next raid, U or N raids the same one again.
// Sulfur is the one currency: what a charge costs to craft, and what the loot is worth. Both are read from the recipes of the server.
// The damage is the game's own: nothing here makes a wall weaker or a charge stronger, so what works here works on the island.
// Armed bots can defend every base, and always defend the last two: some wait behind it, the others are in the rooms you blast your way into.
// A kill takes seconds off the clock, a death adds some and puts the loot back.
// Each raid has its own room (PluginRoom): nobody else sees, hears or touches it. A base always comes back at the same place, so that the times
// compare. Your own inventory, health and position are put aside while you play and given back at the end, when you leave, when you disconnect
// and after a crash.
// Install: copy this file into the server's data folder, plugins/RaidTraining.cs. Settings: plugins/config/RaidTraining.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class RaidItem
{
	public string Item { get; set; } = "";
	public int Amount { get; set; } = 1;
}

public class RaidTrainingConfig
{
	/// <summary>Raids at the same time.</summary>
	public int MaxMatches { get; set; } = 6;
	/// <summary>Players in one raid.</summary>
	public int MaxPlayers { get; set; } = 6;
	/// <summary>Players choose the base of a raid they create; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	/// <summary>Seconds for others to join before the first raid; the next ones start in a few.</summary>
	public float ReadySeconds { get; set; } = 20f;
	/// <summary>A raid that takes longer is lost.</summary>
	public float MaxMinutes { get; set; } = 15f;
	/// <summary>Armed bots may defend the first six bases, when who creates the raid asks for them; false: nobody is asked. The last two always have them. Each
	/// way has its own records.</summary>
	public bool Defenders { get; set; } = true;
	/// <summary>Defenders alive at once in one raid, 1 to 16; those of the loot room (3 at most) come on top of it.</summary>
	public int MaxDefenders { get; set; } = 10;
	/// <summary>Against defenders, each player also gets this, and what is missing of it after a death. One pack of ammo is enough: it never runs out.</summary>
	public List<RaidItem> Kit { get; set; } = new List<RaidItem>
	{
		new RaidItem { Item = "MP5A4" }, new RaidItem { Item = "Small Medkit", Amount = 3 }, new RaidItem { Item = "Leather Helmet" }, new RaidItem { Item = "Leather Vest" },
		new RaidItem { Item = "Leather Pants" }, new RaidItem { Item = "Leather Boots" }, new RaidItem { Item = "9mm Ammo", Amount = 60 },
	};
	/// <summary>Against defenders: seconds a death adds to the time.</summary>
	public float DeathSeconds { get; set; } = 15f;
	/// <summary>Seconds a defender killed takes off it.</summary>
	public float KillSeconds { get; set; } = 5f;
}

/// <summary>A defender: the further in, the further down the list.</summary>
public class RaidDefender
{
	/// <summary>Its name: the script engine would take "Name" for the plugin's own.</summary>
	public string Called { get; set; } = "";
	public string Gun { get; set; } = "";
	public string Ammo { get; set; } = "";
	/// <summary>"Cloth", "Leather" or "Kevlar": the four pieces.</summary>
	public string Armor { get; set; } = "";
	public float Health { get; set; }
	public float Accuracy { get; set; }
}

/// <summary>A raid: its base drawn as text, what each raider gets, and what the cheapest way costs.</summary>
public class RaidScenario
{
	/// <summary>Shown, and the key of its records. Not called Name: the script engine would take it for the plugin's.</summary>
	public string Label { get; set; } = "";
	/// <summary>The one thing to learn, shown before the clock starts.</summary>
	public string Lesson { get; set; } = "";
	/// <summary>"Wood" or "Metal": a building is all of one.</summary>
	public string Kind { get; set; } = "Metal";
	/// <summary>One plan per storey, its rows split by '/', the first one is the side the raiders come from. Every other sign is a cell of 5 m ('.', 'h' a
	/// honeycomb nobody lives in, '>' 'v' '<' '^' stairs and the side they open on, ' ' none), the ones between are its sides: '#' wall, 'B' barred window,
	/// 'M' metal door, 'D' wooden door, 'w' worn wooden door, 'O' open doorway.</summary>
	public List<string> Floors { get; set; } = new List<string>();
	/// <summary>"Item|x|y|floor|side|slide": against that side of the cell, -1 to 1 along it.</summary>
	public List<string> Furniture { get; set; } = new List<string>();
	/// <summary>"x|y|floor|side|slide|Item|amount|what": "main" ends the raid once outside, "worth" counts for the star, "poor" does not.</summary>
	public List<string> Boxes { get; set; } = new List<string>();
	/// <summary>The boxes change places each time: only the windows tell.</summary>
	public bool Shuffled { get; set; }
	/// <summary>For each raider.</summary>
	public List<RaidItem> Tools { get; set; } = new List<RaidItem>();
	/// <summary>They may put up a foundation and a ramp.</summary>
	public bool Builds { get; set; }
	/// <summary>Charges of the cheapest way to every box worth it (RaidTrainingTests looks for a cheaper one).</summary>
	public int Charges { get; set; }
	/// <summary>Seconds of the time star, without defenders or with them.</summary>
	public float Par { get; set; }
	public float ParDefended { get; set; }
	/// <summary>Defended, whatever was asked.</summary>
	public bool Manned { get; set; }
	/// <summary>Its defenders repair what still stands and come back from their beds.</summary>
	public bool Owners { get; set; }
	/// <summary>Its first defender in the list; the loot room has the one two further.</summary>
	public int Tier { get; set; }
}

/// <summary>Where a base comes up, always the same.</summary>
public class RaidSite
{
	/// <summary>The middle of its first cell, at the height of its floor.</summary>
	public Vector3 Position { get; set; }
	public float Yaw { get; set; }
	public Vector3 Start { get; set; }
}

/// <summary>The best of one team on one base.</summary>
public class RaidBest
{
	/// <summary>Their SteamIDs, sorted: the same players are the same team.</summary>
	public string Key { get; set; } = "";
	public string Names { get; set; } = "";
	public float Seconds { get; set; }
	/// <summary>Sulfur; a number of explosives in the times of before.</summary>
	public int Explosives { get; set; }
	/// <summary>Their raid with the least of it, maybe another one.</summary>
	public int Fewest { get; set; }
	public float FewestSeconds { get; set; }
}

public class RaidTrainingData
{
	/// <summary>Raid → its place.</summary>
	public Dictionary<string, RaidSite> Sites { get; set; } = new Dictionary<string, RaidSite>();
	/// <summary>Raid, with " defended" after it when the defenders were asked for → the best of each team. Also the three bases of before 3.1, no longer shown.</summary>
	public Dictionary<string, List<RaidBest>> Best { get; set; } = new Dictionary<string, List<RaidBest>>();
	/// <summary>SteamID → their most stars in each raid, one digit each.</summary>
	public Dictionary<string, string> Stars { get; set; } = new Dictionary<string, string>();
}

/// <summary>A box of the base.</summary>
public class RaidBox
{
	public GameObject Prop { get; set; }
	/// <summary>The room it is in (RoomAt).</summary>
	public string Cell { get; set; } = "";
	public string Item { get; set; } = "";
	public int Amount { get; set; }
	/// <summary>In sulfur.</summary>
	public int Value { get; set; }
	/// <summary>"main", "worth" or "poor".</summary>
	public string What { get; set; } = "";
	/// <summary>SteamID of who carries what was in it, "": it is still there.</summary>
	public string By { get; set; } = "";
}

public class RaidRaider
{
	public RustPlayer P { get; set; }
	/// <summary>Item → how many they got at the start.</summary>
	public Dictionary<string, int> Given { get; set; } = new Dictionary<string, int>();
	/// <summary>What they had when they died, until they are back.</summary>
	public List<WorldSave.SlotData> Kept { get; set; }
	/// <summary>RealTime until which no defender hurts them: they just came back.</summary>
	public float SafeUntil { get; set; }
}

public class RaidMatch
{
	public string Id { get; set; } = "";
	public PluginRoom Room { get; set; }
	public PluginTeam Side { get; set; }
	public RaidScenario Raid { get; set; }
	/// <summary>On invitation: no ranking.</summary>
	public bool Private { get; set; }
	/// <summary>Who created it asked for defenders.</summary>
	public bool Asked { get; set; }
	public bool Defended => Asked || Raid.Manned;
	/// <summary>How many started this raid.</summary>
	public int Raiders { get; set; } = 1;
	public PluginZone Field { get; set; }
	/// <summary>The defenders, the dead taken out.</summary>
	public List<HostileBot> Guards { get; set; } = new List<HostileBot>();
	/// <summary>Those of them who come when they are sent.</summary>
	public List<HostileBot> Outside { get; set; } = new List<HostileBot>();
	/// <summary>The rooms whose defenders have come.</summary>
	public List<string> Met { get; set; } = new List<string>();
	/// <summary>RealTime the last one outside was sent to fight.</summary>
	public float SentAt { get; set; }
	public int Downed { get; set; }
	/// <summary>Beds of the owners, while they stand.</summary>
	public List<GameObject> Beds { get; set; } = new List<GameObject>();
	public int Returned { get; set; }
	public float ReturnAt { get; set; }
	/// <summary>Wall or door of the owners → RealTime it was last hurt.</summary>
	public Dictionary<GameObject, float> Hurt { get; set; } = new Dictionary<GameObject, float>();
	public Dictionary<string, RaidRaider> In { get; set; } = new Dictionary<string, RaidRaider>();
	/// <summary>SteamID of who starts the raid, and may start it again before its end.</summary>
	public string Leader { get; set; } = "";
	/// <summary>"ready", "raid" or "over".</summary>
	public string State { get; set; } = "ready";
	/// <summary>End of the state (RealTime).</summary>
	public float Until { get; set; }
	/// <summary>RealTime of the start, moved by kills and deaths; a double: a time needs hundredths, also after a week of uptime.</summary>
	public double GoAt { get; set; }
	public Vector3 Start { get; set; }
	public GameObject Built { get; set; }
	public List<RaidBox> Boxes { get; set; } = new List<RaidBox>();
	/// <summary>Who raids, those who left since too: a helper who leaves does not make it a record for one.</summary>
	public string Key { get; set; } = "";
	public string Names { get; set; } = "";
	/// <summary>Item → used by those who left.</summary>
	public Dictionary<string, int> Used { get; set; } = new Dictionary<string, int>();
	/// <summary>RealTime of the last charge gone, 0: some are left. Told once.</summary>
	public float EmptyAt { get; set; }
	/// <summary>How the last raid went, for its card.</summary>
	public RaidScore Score { get; set; }
}

/// <summary>How a raid went.</summary>
public class RaidScore
{
	public bool Won { get; set; }
	public float Seconds { get; set; }
	public int Sulfur { get; set; }
	public int Loot { get; set; }
	public bool TimeStar { get; set; }
	public bool SulfurStar { get; set; }
	public bool LootStar { get; set; }
	public int Stars => (TimeStar ? 1 : 0) + (SulfurStar ? 1 : 0) + (LootStar ? 1 : 0);
	/// <summary>"4 C4, 2 F1 Grenade".</summary>
	public string Spent { get; set; } = "";
	public string Note { get; set; } = "";
}

public class RaidTraining : RustPlugin
{
	const string Accent = "#ff8a2a";
	const string Gold = "#ffd200";
	const string Green = "#5be16b";
	const string Red = "#ff5040";
	const string C4 = "Explosive Charge";
	const string F1 = "F1 Grenade";
	/// <summary>Seconds a finished raid waits for another try.</summary>
	const float IdleSeconds = 30f;
	/// <summary>Seconds without a scratch after coming back.</summary>
	const float SafeSeconds = 4f;
	/// <summary>Defenders alive at once in all the raids together, those of the loot rooms on top of it.</summary>
	const int MostDefenders = 40;
	const string Medkit = "Small Medkit";
	/// <summary>Meters around the start where the loot is out.</summary>
	const float ExitMeters = 4f;
	/// <summary>Owners: seconds without a hit before they repair, seconds between two who come back, and how many do.</summary>
	const float RepairSeconds = 12f;
	const float ReturnSeconds = 25f;
	const int MostReturns = 5;
	/// <summary>Of the 500 of a wooden door: twenty-four blows of a hatchet, about 20 seconds.</summary>
	const float WornHealth = 60f;

	public override string Description => "Learn to raid: eight short raids from a shack to a clan base, three stars each for the time, the sulfur and the loot. /raidtraining";

	RaidTrainingConfig _config;
	RaidTrainingData _data;
	readonly List<RaidMatch> _matches = new List<RaidMatch>();
	int _lastId;
	/// <summary>RealTime of the last call for players.</summary>
	float _saidAt = -1000f;
	/// <summary>SteamID → RealTime of the last base they had built: a whole base and its room each time.</summary>
	readonly Dictionary<string, float> _builtAt = new Dictionary<string, float>();
	/// <summary>SteamIDs of who sees a card.</summary>
	readonly List<string> _shown = new List<string>();
	/// <summary>Item → the sulfur in one of it.</summary>
	readonly Dictionary<string, float> _sulfur = new Dictionary<string, float>();

	// What the game says, and what the bases are drawn from: a charge does 600. Wooden door 500, wooden wall 1000, metal door 1000, metal wall or window bars 2000,
	// foundations, pillars and ceilings never fall. A hatchet only bites wooden doors, 2.5 a blow.
	readonly List<RaidScenario> _raids = new List<RaidScenario>
	{
		new RaidScenario
		{
			Label = "Worn door", Lesson = "A hatchet opens a wooden door. Slow, but it costs nothing.",
			Kind = "Wood", Floors = new List<string> { "+w+/#.B/+O+/#.#/+#+" },
			Furniture = new List<string> { "Camp Fire|0|0|0|-y|0", "Sleeping Bag|1|0|0|-y|0", "Furnace|1|0|0|+y|0.6" },
			Boxes = new List<string> { "1|0|0|+x|0|Gunpowder|250|main", "0|0|0|+y|0.7|9mm Ammo|50|worth" },
			Tools = new List<RaidItem> { new RaidItem { Item = "Hatchet" }, new RaidItem { Item = "Explosive Charge", Amount = 2 } },
			Charges = 0, Par = 45f, ParDefended = 65f, Tier = 0,
		},
		new RaidScenario
		{
			Label = "Metal door", Lesson = "2 C4 open a metal door. The metal wall beside it takes 4.",
			Floors = new List<string> { "+M+B+/#.O.#/+#+#+" },
			Furniture = new List<string> { "Workbench|0|0|0|+x|0", "Furnace|0|0|0|-y|-0.5", "Bed|0|1|0|+y|0" },
			Boxes = new List<string> { "0|1|0|+x|0|Explosive Charge|4|main", "0|0|0|-y|0.8|556 Ammo|40|worth" },
			Tools = new List<RaidItem> { new RaidItem { Item = "Explosive Charge", Amount = 8 } },
			Charges = 2, Par = 30f, ParDefended = 50f, Tier = 0,
		},
		new RaidScenario
		{
			Label = "Wrong door", Lesson = "Metal doors, but wooden walls: 2 C4 each. Walk around it first.",
			Kind = "Wood", Floors = new List<string> { "+M+B+/#.O.#/+M+#+/#.M.#/+#+B+" },
			Furniture = new List<string> { "Workbench|0|1|0|+x|0", "Furnace|0|0|0|-y|0", "Camp Fire|0|1|0|+y|0", "Large Wood Storage|1|0|0|-y|0", "Sleeping Bag|1|0|0|+x|0" },
			Boxes = new List<string> { "1|1|0|-x|0|Explosive Charge|5|main", "1|1|0|-x|0.9|Gunpowder|150|worth" },
			Tools = new List<RaidItem> { new RaidItem { Item = "Explosive Charge", Amount = 8 } },
			Charges = 2, Par = 35f, ParDefended = 55f, Tier = 1,
		},
		new RaidScenario
		{
			Label = "Three rooms", Lesson = "Only one room is worth your C4. Look through the windows first.",
			Floors = new List<string> { "+#+M+#+/#.O.O.#/+M+M+M+/B.#.#.B/+B+B+B+" },
			Furniture = new List<string> { "Furnace|0|0|0|-y|0", "Workbench|0|0|0|-x|0", "Repair Bench|0|2|0|-x|0", "Bed|0|2|0|+y|0", "Sleeping Bag|1|0|0|-y|0.4", "Large Wood Storage|1|1|0|-y|0.4", "Sleeping Bag|1|2|0|+y|0.4" },
			Boxes = new List<string> { "1|0|0|+y|-0.9|Explosive Charge|8|main", "1|1|0|+y|-0.9|9mm Ammo|20|poor", "1|2|0|-y|-0.9|Gunpowder|40|poor" }, Shuffled = true,
			Tools = new List<RaidItem> { new RaidItem { Item = "Explosive Charge", Amount = 10 } },
			Charges = 4, Par = 45f, ParDefended = 70f, Tier = 1,
		},
		new RaidScenario
		{
			Label = "The roof", Lesson = "Four metal doors inside, one wooden door on the roof. Build a ramp up to it.",
			Kind = "Wood", Floors = new List<string> { "+M+B+/#.M.#/+#+M+/#> .#/+#+#+", "+ +B+/  D.#/+#+M+/#. .B/+#+#+" },
			Furniture = new List<string> { "Furnace|0|0|0|-y|0", "Workbench|0|1|0|-x|0", "Large Wood Storage|1|1|0|+y|0", "Bed|1|1|1|+x|0" },
			Boxes = new List<string> { "0|1|1|+y|0|Explosive Charge|4|main", "0|1|1|-x|0.8|556 Ammo|50|worth" },
			Tools = new List<RaidItem> { new RaidItem { Item = "Explosive Charge", Amount = 6 }, new RaidItem { Item = "Wood Foundation", Amount = 2 }, new RaidItem { Item = "Wood Ramp", Amount = 2 } }, Builds = true,
			Charges = 1, Par = 50f, ParDefended = 75f, Tier = 2,
		},
		new RaidScenario
		{
			Label = "Honeycomb", Lesson = "Empty rooms all around the loot. Each wall takes 4 C4, each door 2.",
			Floors = new List<string> { "+M+#+#+/#.OhO.B/+O+#+M+/#.#.M.#/+M+#+#+/BhOhOh#/+#+#+#+" },
			Furniture = new List<string> { "Furnace|0|0|0|-y|0", "Workbench|1|0|0|-y|0", "Repair Bench|0|2|0|-x|0", "Bed|1|2|0|+y|0", "Large Wood Storage|1|1|0|-y|0" },
			Boxes = new List<string> { "1|1|0|+x|0|Explosive Charge|12|main", "0|2|0|+y|0.6|556 Ammo|60|worth" },
			Tools = new List<RaidItem> { new RaidItem { Item = "Explosive Charge", Amount = 14 } },
			Charges = 6, Par = 65f, ParDefended = 100f, Tier = 2,
		},
		new RaidScenario
		{
			Label = "Clan base", Lesson = "Every blast wakes the next room. Clear it, then plant.", Manned = true,
			Floors = new List<string> { "+B+M+B+/#.O.O.#/+#+M+#+/#.O. <#/+#+#+#+", "+ + + +/       /+B+B+#+/#.M. .#/+B+#+B+" },
			Furniture = new List<string> { "Furnace|0|0|0|-y|0", "Furnace|0|0|0|-x|0.8", "Workbench|0|2|0|+y|0", "Repair Bench|0|2|0|+x|0", "Large Wood Storage|1|0|0|-y|0", "Bed|1|1|1|+x|0", "Bed|1|0|1|-y|-0.6" },
			Boxes = new List<string> { "1|0|1|+x|0|Explosive Charge|12|main", "1|0|0|+x|0|F1 Grenade|5|worth" },
			Tools = new List<RaidItem> { new RaidItem { Item = "Explosive Charge", Amount = 14 }, new RaidItem { Item = "F1 Grenade", Amount = 4 } },
			Charges = 6, ParDefended = 120f, Tier = 2,
		},
		new RaidScenario
		{
			Label = "Online raid", Lesson = "They repair, and come back from their beds. Plant all your C4 at once.", Manned = true, Owners = true,
			Floors = new List<string> { "+#+M+#+/BhO.OhB/+#+M+#+/#.M.M.#/+#+ +#+/Bh#^#hB/+#+#+#+", "+ + + +/       /+B+#+B+/#.M.M.#/+#+ +#+/  #.#  /+ +#+ +" },
			Furniture = new List<string> { "Furnace|1|0|0|-y|0.6", "Furnace|1|0|0|-y|-0.6", "Workbench|1|0|0|-x|0", "Bed|1|2|0|+y|-0.6", "Bed|1|2|0|+y|0.6", "Large Wood Storage|1|2|0|+x|0" },
			Boxes = new List<string> { "1|0|1|-y|0|Explosive Charge|16|main", "1|2|1|+y|0|F1 Grenade|20|worth" },
			Tools = new List<RaidItem> { new RaidItem { Item = "Explosive Charge", Amount = 18 }, new RaidItem { Item = "F1 Grenade", Amount = 6 } },
			Charges = 8, ParDefended = 180f, Tier = 3,
		},
	};
	/// <summary>Outside and first room: the raid's Tier, one further each room; the loot room two further. No shotgun: across a 5 m room it kills in one shot.</summary>
	readonly List<RaidDefender> _defenders = new List<RaidDefender>
	{
		new RaidDefender { Called = "Rookie", Gun = "9mm Pistol", Ammo = "9mm Ammo", Armor = "Cloth", Health = 60f, Accuracy = 0.1f },
		new RaidDefender { Called = "Watchman", Gun = "Revolver", Ammo = "9mm Ammo", Armor = "Cloth", Health = 80f, Accuracy = 0.2f },
		new RaidDefender { Called = "Gunman", Gun = "P250", Ammo = "9mm Ammo", Armor = "Leather", Health = 100f, Accuracy = 0.3f },
		new RaidDefender { Called = "Enforcer", Gun = "MP5A4", Ammo = "9mm Ammo", Armor = "Leather", Health = 100f, Accuracy = 0.35f },
		new RaidDefender { Called = "Veteran", Gun = "MP5A4", Ammo = "9mm Ammo", Armor = "Kevlar", Health = 110f, Accuracy = 0.4f },
		new RaidDefender { Called = "Soldier", Gun = "M4", Ammo = "556 Ammo", Armor = "Leather", Health = 120f, Accuracy = 0.4f },
		new RaidDefender { Called = "Warden", Gun = "M4", Ammo = "556 Ammo", Armor = "Kevlar", Health = 140f, Accuracy = 0.5f },
	};

	public override string TileNote( RustPlayer player )
	{
		var raiding = 0;
		foreach ( var m in _matches ) raiding += m.In.Count;
		return raiding > 0 ? $"{raiding} raiding" : "";
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<RaidTrainingConfig>();
		_config.MaxPlayers = Math.Clamp( _config.MaxPlayers, 1, 20 );
		_config.MaxMinutes = Math.Clamp( _config.MaxMinutes, 1f, 120f );
		_config.MaxDefenders = Math.Clamp( _config.MaxDefenders, 1, 16 );
		_config.DeathSeconds = Math.Clamp( _config.DeathSeconds, 0f, 120f );
		_config.KillSeconds = Math.Clamp( _config.KillSeconds, 0f, 60f );
		_data = LoadData<RaidTrainingData>();
		AddCommand( "raidtraining", OnCommand, "Learn to raid, eight bases against the clock", false, "join | leave | retry | next | raids | top" );
		AddTile( new PluginTile { Label = "Raid training", Command = "/raidtraining", Icon = "construction", Category = "Play", Description = "Eight bases to raid, three stars each" } );
		var which = new PluginMenuField { Id = "base", Label = "Raid", Type = "choice", Value = Numbered( _raids[0] ), Hint = "From the easiest to the hardest; one key goes on to the next" };
		foreach ( var r in _raids ) which.Options.Add( Numbered( r ) );
		var fields = new List<PluginMenuField> { which };
		if ( _config.Defenders ) fields.Add( new PluginMenuField { Id = "defenders", Label = "Defenders", Type = "toggle", Value = "0", Hint = "Armed bots in the base and around it. The last two raids always have them" } );
		ListGame( new PluginGameInfo
		{
			Title = "Raid training", Command = "raidtraining", Icon = "construction", Color = Accent,
			Description = "Learn to raid: eight short raids, from a worn door to a defended clan base. Take the loot, bring it back, and spend as little sulfur as you can. Alone or as a team. You lose nothing, and come back where you were.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, Fields = fields,
			Pages = new List<PluginTile>
			{
				new PluginTile { Label = "Your stars", Icon = "star", Command = "/raidtraining raids", Description = "The eight raids, and what each one teaches" },
				new PluginTile { Label = "Records", Icon = "emoji_events", Command = "/raidtraining top", Description = "Best time and least sulfur of each raid" },
				new PluginTile { Label = "Stop", Icon = "stop", Command = "/raidtraining stop", Description = "The raid you are in or watch, else all of them", AdminOnly = true },
			},
		} );
		Every( 1f, Tick );
		Every( 0.1f, WatchExit );
	}

	/// <summary>The raid this player is in, null: none.</summary>
	RaidMatch MatchOf( RustPlayer p )
	{
		if ( p == null ) return null;
		foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) && m.Room.Has( p ) ) return m;
		return null;
	}

	/// <summary>Who sees this raid: its players, and those who came to watch.</summary>
	List<RustPlayer> Audience( RaidMatch m )
	{
		var all = m.Room.Players;
		foreach ( var p in m.Room.Watchers ) if ( !all.Contains( p ) ) all.Add( p );
		return all;
	}

	string Span( float seconds )
	{
		var hundredths = (int)(seconds * 100f);
		return $"{hundredths / 6000}:{hundredths / 100 % 60:00}.{hundredths % 100:00}";
	}

	/// <summary>"1,382".</summary>
	string Money( int sulfur ) => sulfur < 1000 ? sulfur.ToString() : $"{sulfur / 1000},{sulfur % 1000:000}";
	float Clock( RaidMatch m ) => (float)(RealTime.NowDouble - m.GoAt);
	string Short( string name ) => (name.Length > 16 ? name.Substring( 0, 16 ) : name).Replace( "|", " " );
	/// <summary>"2. Metal door".</summary>
	string Numbered( RaidScenario raid ) => $"{_raids.IndexOf( raid ) + 1}. {raid.Label}";
	string Plain( string item ) => item == C4 ? "C4" : item;
	float ParOf( RaidMatch m ) => m.Defended ? m.Raid.ParDefended : m.Raid.Par;

	// ------------------------------------------------------------------ sulfur

	/// <summary>The sulfur that goes into one of this item, all its ingredients counted, by the recipes this server has.</summary>
	float SulfurIn( string item, int depth )
	{
		if ( item == "Sulfur" ) return 1f;
		if ( _sulfur.ContainsKey( item ) ) return _sulfur[item];
		var recipe = depth > 8 ? null : RecipeOf( item );   // 8: a plugin's recipe that goes round in a circle
		var total = 0f;
		if ( recipe != null && recipe.Amount > 0 )
		{
			foreach ( var part in new List<string>( recipe.Ingredients.Keys ) ) total += recipe.Ingredients[part] * SulfurIn( part, depth + 1 );
			total /= recipe.Amount;
		}
		if ( depth == 0 ) _sulfur[item] = total;
		return total;
	}

	int Sulfur( string item, int amount ) => (int)MathF.Round( SulfurIn( item, 0 ) * amount );

	int Sulfur( Dictionary<string, int> items )
	{
		var total = 0;
		foreach ( var item in new List<string>( items.Keys ) ) total += Sulfur( item, items[item] );
		return total;
	}

	// ------------------------------------------------------------------ the score

	/// <summary>Three stars, each on its own: as fast as the par, no more sulfur than the cheapest way, every box worth it.</summary>
	RaidScore Rate( float seconds, float par, int sulfur, int cheapest, int loot, int worth ) => new RaidScore
	{
		Won = true, Seconds = seconds, Sulfur = sulfur, Loot = loot, TimeStar = seconds <= par, SulfurStar = sulfur <= cheapest, LootStar = loot >= worth,
	};

	int Loot( RaidMatch m )
	{
		var total = 0;
		foreach ( var box in m.Boxes ) if ( box.By != "" ) total += box.Value;
		return total;
	}

	/// <summary>All the boxes worth their charges.</summary>
	int Worth( RaidMatch m )
	{
		var total = 0;
		foreach ( var box in m.Boxes ) if ( box.What != "poor" ) total += box.Value;
		return total;
	}

	RaidBox MainBox( RaidMatch m )
	{
		foreach ( var box in m.Boxes ) if ( box.What == "main" ) return box;
		return null;
	}

	string StarsOf( int stars ) => $"<color={Gold}>{"★★★".Substring( 0, stars )}</color><color=#5a5a5a>{"★★★".Substring( stars )}</color>";

	int BestStars( string steamId, RaidScenario raid )
	{
		var i = _raids.IndexOf( raid );
		var digits = _data.Stars.ContainsKey( steamId ) ? _data.Stars[steamId] : "";
		return i < digits.Length ? "0123".IndexOf( digits.Substring( i, 1 ) ) : 0;
	}

	/// <summary>True: more than ever.</summary>
	bool KeepStars( string steamId, RaidScenario raid, int stars )
	{
		if ( stars <= BestStars( steamId, raid ) ) return false;
		var digits = "";
		foreach ( var r in _raids ) digits += r == raid ? stars : BestStars( steamId, r );
		_data.Stars[steamId] = digits;
		return true;
	}

	// ------------------------------------------------------------------ the Games window

	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
			list.Add( new PluginMatch { Id = m.Id, Mode = m.Defended ? $"{m.Raid.Label}, defended" : m.Raid.Label, Place = MapCell( m.Start ), State = m.State == "raid" ? "raiding" : m.State == "ready" ? "about to start" : "between two raids", Players = m.In.Count, MaxPlayers = _config.MaxPlayers,
				Closed = m.State == "raid", Private = m.Private, Inside = MatchOf( player ) == m, Room = m.Room } );
		return list;
	}

	public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate )
	{
		var why = Refusal( player );
		if ( why != "" ) { Reply( player, why ); return; }
		if ( TooSoon( player ) ) return;
		_lastId++;
		var m = new RaidMatch { Id = _lastId.ToString(), Private = isPrivate, Raid = _raids[0], Leader = player.SteamId };
		foreach ( var r in _raids ) if ( Numbered( r ) == options["base"] ) m.Raid = r;
		m.Asked = _config.Defenders && options["defenders"] == "1";
		if ( !Build( m ) ) { Reply( player, "No flat ground was found for the base. Try again." ); return; }
		_matches.Add( m );
		Join( player, m );
		if ( m.In.Count == 0 ) { Close( m ); return; }
		Ready( m, Players.Count() == m.In.Count ? 5f : _config.ReadySeconds );   // 5: nobody else to wait for
		Invite( player, m );
	}

	public override void OnMatchJoin( RustPlayer player, PluginMatch match )
	{
		foreach ( var m in _matches ) if ( m.Id == match.Id && m.State != "raid" ) { Join( player, m ); return; }
	}

	public override void OnMatchLeave( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) { Reply( player, "You are not raiding." ); return; }
		Leave( m, player );
		Reply( player, "Back with your things." );
	}

	/// <summary>Everyone, once a minute at most; the game asks a leader's team each time.</summary>
	void Invite( RustPlayer by, RaidMatch m )
	{
		if ( m.Private || RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		var text = $"<b>{by.DisplayName}</b> starts a training raid: {m.Raid.Label}.";
		foreach ( var p in Players )
			if ( p != by && !p.IsDead && Playing( p ) == "" && RoomOf( p ) == null )
				Notify( p, new PluginNotice { Id = "invite", Title = "Raid training", Text = text, Icon = "construction", Color = Accent, Seconds = Math.Clamp( _config.ReadySeconds - 2f, 5f, 20f ), Accept = $"/games join raidtraining {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
	}

	// ------------------------------------------------------------------ commands

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "join" ) PlayGame( p );
		else if ( what == "leave" ) OnMatchLeave( p );
		else if ( what == "retry" ) Retry( p, cmd.Arg( 1 ) );
		else if ( what == "next" ) Retry( p, "next" );
		else if ( what == "raids" ) ShowRaids( p );
		else if ( what == "top" ) Top( p, cmd.Arg( 1 ), cmd.Arg( 2 ) );
		else if ( what == "stop" && IsAdmin( p ) )
		{
			var stopped = 0;
			foreach ( var m in _matches.ToList() )
			{
				if ( RoomOf( p ) != null && RoomOf( p ) != m.Room ) continue;
				m.Room.NotifyAll( new PluginNotice { Id = "raid", Style = "banner", Place = "top", Title = "An admin stopped the raid", Icon = "construction", Color = Red, Seconds = 5f } );
				Finish( m );
				stopped++;
			}
			Reply( p, stopped == 0 ? "No raid now." : stopped == 1 ? "1 raid stopped." : $"{stopped} raids stopped." );
		}
		else ShowGames( p );
	}

	/// <summary>The raid of a number clicked (from 1), null: none.</summary>
	RaidScenario RaidOf( string number )
	{
		int n = 0;
		if ( !int.TryParse( number, out n ) || n < 1 || n > _raids.Count ) return null;
		return _raids[n - 1];
	}

	RaidScenario NextOf( RaidScenario raid ) => _raids[(_raids.IndexOf( raid ) + 1) % _raids.Count];

	/// <summary>The button of the moment: start now, or a new base, the same or another one. Once the clock runs, only the leader's works.</summary>
	/// <param name="number">"": the same raid, "next", or a number.</param>
	void Retry( RustPlayer p, string number )
	{
		var m = MatchOf( p );
		if ( m == null ) { ShowGames( p ); return; }
		if ( m.State != "over" && m.Leader != p.SteamId ) { Reply( p, $"{m.In[m.Leader].P.DisplayName} opened this raid, and starts it." ); return; }
		var old = m.Raid;
		var raid = number == "next" ? NextOf( old ) : RaidOf( number );
		if ( raid == null ) raid = old;
		if ( m.State == "ready" && raid == old )
		{
			m.Until = Math.Min( m.Until, RealTime.Now + 3f );
			ShowWait( m );
			return;
		}
		if ( TooSoon( p ) ) return;
		m.Raid = raid;
		if ( Build( m ) ) { Ready( m, 4f ); return; }
		m.Raid = old;
		Reply( p, "No flat ground was found for the base. Try again." );
	}

	bool TooSoon( RustPlayer p )
	{
		var left = _builtAt.ContainsKey( p.SteamId ) ? _builtAt[p.SteamId] + 4f - RealTime.Now : 0f;
		if ( left > 0f ) { Reply( p, $"The next base can be built in {Math.Ceiling( left )} s." ); return true; }
		_builtAt[p.SteamId] = RealTime.Now;
		return false;
	}

	/// <summary>The eight raids with the player's stars and what each one teaches; in a raid, the leader goes to the one they click.</summary>
	void ShowRaids( RustPlayer p )
	{
		var m = MatchOf( p );
		var total = 0;
		foreach ( var r in _raids ) total += BestStars( p.SteamId, r );
		var menu = new PluginMenu { Title = "Raid training", Icon = "construction", Color = Accent, Text = "A star each for the time, the sulfur and the loot." };
		menu.Stats.Add( new PluginMenuStat { Label = "Your stars", Value = $"{total} / {3 * _raids.Count}", Icon = "star", Color = Gold } );
		foreach ( var r in _raids )
			menu.Buttons.Add( new PluginMenuButton { Label = Numbered( r ), Description = r.Lesson, Note = StarsOf( BestStars( p.SteamId, r ) ), Icon = r.Manned ? "shield" : "home", Selected = m != null && m.Raid == r, Command = m != null ? $"/raidtraining retry {_raids.IndexOf( r ) + 1}" : "/raidtraining" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Records", Icon = "emoji_events", Bottom = true, Command = "/raidtraining top" } );
		if ( m != null ) menu.Buttons.Add( new PluginMenuButton { Label = "Leave", Icon = "logout", Bottom = true, Command = "/raidtraining leave" } );
		ShowMenu( p, menu );
	}

	/// <summary>The records of a raid: with and without defenders are two races; a raid that always has them has one.</summary>
	List<RaidBest> BestOf( RaidScenario raid, bool defended )
	{
		var key = defended && !raid.Manned ? $"{raid.Label} defended" : raid.Label;
		if ( !_data.Best.ContainsKey( key ) ) _data.Best[key] = new List<RaidBest>();
		return _data.Best[key];
	}

	/// <param name="kind">"open": without defenders, "defended"; else as the raid they are in.</param>
	void Top( RustPlayer p, string number, string kind )
	{
		var m = MatchOf( p );
		var shown = RaidOf( number );
		if ( shown == null ) shown = m != null ? m.Raid : _raids[0];
		var defended = shown.Manned || kind == "defended" || (kind != "open" && m != null && m.Defended);
		var all = BestOf( shown, defended );
		var menu = new PluginMenu { Title = shown.Manned || !defended ? "Raid training records" : "Raid training records, defended", Icon = "emoji_events", Color = Accent, Text = all.Count == 0 ? "Nobody has brought the loot of this base back yet." : "The best of each team. Private raids do not count." };
		for ( var i = 0; i < _raids.Count; i++ ) menu.Tabs.Add( new PluginMenuButton { Label = Numbered( _raids[i] ), Icon = _raids[i].Manned ? "shield" : "home", Command = $"/raidtraining top {i + 1} {(defended && !shown.Manned ? "defended" : "open")}", Selected = _raids[i] == shown } );
		AddRanks( menu, p, all, false );
		AddRanks( menu, p, all, true );
		if ( !shown.Manned && _config.Defenders ) menu.Buttons.Add( new PluginMenuButton { Label = defended ? "Without defenders" : "With defenders", Icon = "shield", Bottom = true, Command = $"/raidtraining top {_raids.IndexOf( shown ) + 1} {(defended ? "open" : "defended")}" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Back", Icon = "arrow_back", Bottom = true, Command = "/raidtraining" } );
		ShowMenu( p, menu );
	}

	void AddRanks( PluginMenu menu, RustPlayer p, List<RaidBest> all, bool fewest )
	{
		var rank = 0;
		foreach ( var r in Ranked( all, fewest, 10 ) )
		{
			rank++;
			menu.Buttons.Add( new PluginMenuButton { Group = fewest ? "Least sulfur" : "Best times", Label = $"{rank}. {r.Names}", Description = fewest ? Span( r.FewestSeconds ) : $"{Money( r.Explosives )} sulfur", Note = fewest ? Money( r.Fewest ) : Span( r.Seconds ),
				Icon = rank == 1 ? "emoji_events" : fewest ? "local_fire_department" : "timer", Color = rank == 1 ? Gold : "", Selected = r.Key.Contains( p.SteamId ) } );
		}
	}

	/// <summary>By time, or by sulfur; the other one decides between equals.</summary>
	bool Ahead( RaidBest a, RaidBest b, bool fewest )
	{
		if ( fewest ) return a.Fewest < b.Fewest || (a.Fewest == b.Fewest && a.FewestSeconds < b.FewestSeconds);
		return a.Seconds < b.Seconds || (a.Seconds == b.Seconds && a.Explosives < b.Explosives);
	}

	List<RaidBest> Ranked( List<RaidBest> all, bool fewest, int most )
	{
		var ranked = new List<RaidBest>();
		var left = new List<RaidBest>( all );
		while ( ranked.Count < most && left.Count > 0 )
		{
			var best = left[0];
			foreach ( var r in left ) if ( Ahead( r, best, fewest ) ) best = r;
			left.Remove( best );
			ranked.Add( best );
		}
		return ranked;
	}

	// ------------------------------------------------------------------ the base

	/// <summary>The sign of the plan at a point of the building grid (cells even, sides odd), ' ' outside of it.</summary>
	string Plan( RaidScenario raid, int floor, int x, int y )
	{
		if ( floor < 0 || floor >= raid.Floors.Count || x < -1 || y < -1 ) return " ";
		var rows = raid.Floors[floor].Split( '/' );
		return x + 1 < rows.Length && y + 1 < rows[x + 1].Length ? rows[x + 1].Substring( y + 1, 1 ) : " ";
	}

	bool IsRoom( RaidScenario raid, int floor, int x, int y ) => x % 2 == 0 && y % 2 == 0 && Plan( raid, floor, x, y ) != " ";

	/// <summary>Grid points of the base along x (its depth) and y (its width).</summary>
	int Deep( RaidScenario raid ) => raid.Floors[0].Split( '/' ).Length;
	int Wide( RaidScenario raid ) => raid.Floors[0].Split( '/' )[0].Length;

	/// <summary>The floor you see on a foundation or a ceiling, above its origin: the boards of wood are uneven (StructureMaster.FloorTop).</summary>
	float TopOf( string kind, string piece ) => ItemDatabase.Find( $"{kind} {piece}" ).PlaceModel.Bounds.Maxs.z - (kind == "Wood" ? 4f : 0f);

	/// <summary>Height of a storey's floor in the building.</summary>
	float FloorZ( RaidScenario raid, int floor ) => floor == 0 ? TopOf( raid.Kind, "Foundation" ) : floor * BuildGrid.Level + TopOf( raid.Kind, "Ceiling" );

	/// <summary>A point of the building grid on the ground of this place, its height not counted.</summary>
	Vector3 At( RaidSite site, float x, float y ) => site.Position + Rotation.FromYaw( site.Yaw ) * new Vector3( x * BuildGrid.Half, y * BuildGrid.Half, 0f );

	/// <summary>The floor of the base there, just over its highest ground; null: not here. Open and dry ground is needed under it and 5 m around, where the raiders
	/// walk and build, never above the floor, and a doorstep they climb in one jump.</summary>
	float? Fits( PluginRoom room, RaidScenario raid, RaidSite site )
	{
		var high = -100000f;
		var around = -100000f;
		var low = 100000f;
		var deep = Deep( raid );
		var wide = Wide( raid );
		for ( var x = -3; x < deep + 1; x++ )
			for ( var y = -3; y < wide + 1; y++ )
			{
				var at = At( site, x, y );
				var ground = OpenGround.Under( Scene, at.x, at.y, room.Id );
				if ( !ground.Hit || !(ground.Component is Terrain) || !Waters.IsDry( Scene, ground.EndPosition, 20f, room.Id ) ) return null;
				var z = ground.EndPosition.z;
				if ( x >= -1 && x < deep - 1 && y >= -1 && y < wide - 1 ) high = Math.Max( high, z );
				around = Math.Max( around, z );
				low = Math.Min( low, z );
				if ( around - low > 1.5f * 39.37f ) return null;
			}
		// the game wants a foundation 0.25 m out of the ground: the base, and what the raiders build beside it
		var floor = (raid.Builds ? around : high) + 0.27f * 39.37f;
		if ( around > floor ) return null;
		for ( var y = 0; y < wide; y += 2 )
		{
			if ( !"MDw".Contains( Plan( raid, 0, -1, y ) ) ) continue;
			var at = At( site, -1.6f, y );
			if ( floor - OpenGround.Under( Scene, at.x, at.y, room.Id ).EndPosition.z > 0.55f * 39.37f ) return null;
		}
		for ( var x = -2; x <= deep - 1; x += 2 )
			for ( var y = -2; y <= wide - 1; y += 2 )
			{
				// trees, rocks, what the map has there
				var from = At( site, x, y ).WithZ( floor + 20f );
				var hit = RoomTrace.RunIn( Scene.Trace.Sphere( BuildGrid.Half * 0.8f, from + Vector3.Up * BuildGrid.Half, from + Vector3.Up * 2f * BuildGrid.Level ).WithoutTags( "player", "trigger", "animal", "ragdoll" ), room.Id );
				if ( hit.Hit || hit.StartedSolid ) return null;
			}
		// no trace sees a bush, and it would grow through the base; last, as it goes through the whole map
		foreach ( var bush in Scene.FindAllWithTag( "bush" ) )
		{
			var at = Rotation.FromYaw( -site.Yaw ) * (bush.WorldPosition - site.Position) / BuildGrid.Half;
			if ( at.x > -4f && at.x < deep && at.y > -2f && at.y < wide ) return null;
		}
		return floor;
	}

	/// <summary>A new room with an untouched base; whoever plays or watches moves there, and the old room goes with all that was blown up in
	/// it. False: nothing changed.</summary>
	bool Build( RaidMatch m )
	{
		var raid = m.Raid;
		var room = CreateRoom( $"Raid training {m.Id}" );
		if ( room == null ) return false;
		RaidSite site = null;
		if ( _data.Sites.ContainsKey( raid.Label ) ) site = _data.Sites[raid.Label];
		if ( site != null )
		{
			var still = Fits( room, raid, site );
			if ( still == null || Math.Abs( still.Value - site.Position.z ) > 1f ) site = null;   // the map changed there, or the base did
		}
		for ( var i = 0; i < 600 && site == null; i++ )
		{
			var ground = room.FreeSpot( RustGameManager.FindSpawnPosition( Scene ), 250f );
			if ( ground == null ) continue;
			var tried = new RaidSite { Position = ground.Value, Yaw = Game.Random.Int( 0, 3 ) * 90f };
			var floor = Fits( room, raid, tried );
			if ( floor == null ) continue;
			tried.Position = tried.Position.WithZ( floor.Value );
			var front = At( tried, -1f, Wide( raid ) / 2 - 1 ) + Rotation.FromYaw( tried.Yaw ).Backward * 14f * 39.37f;
			var start = room.FreeSpot( front, 3f );
			if ( start == null || Math.Abs( start.Value.z - floor.Value ) > 2.5f * 39.37f ) continue;
			tried.Start = start.Value;
			site = tried;
			_data.Sites[raid.Label] = site;
			SaveData( _data );
		}
		if ( site == null ) { room.Close(); return false; }

		room.SetHour( 11f, true );
		room.SetGrass( false );
		var middle = At( site, Deep( raid ) / 2 - 1, Wide( raid ) / 2 - 1 );
		var field = room.AddZone( "field", middle, 45f, 150f );
		field.Wall = Accent;
		field.WallStyle = "grid";
		field.WallDistance = 20f;
		field.Solid = "both";
		field.NoRadiation = true;
		room.WatchFly = field;
		room.NoWear = true;
		room.EndlessAmmo = true;   // a raider out of ammo could only die
		room.Building = raid.Builds;
		m.Field = field;
		m.Side = room.AddTeam( "Raiders", Accent );
		m.Start = site.Start;
		Raise( m, room, site );

		var old = m.Room;
		m.Room = room;
		if ( old == null ) return true;
		var watchers = old.Watchers;
		foreach ( var f in new List<RaidRaider>( m.In.Values ) )
		{
			watchers.Remove( f.P );
			if ( room.Add( f.P, aside: true ) ) m.Side.Add( f.P );
			else TakeOut( m, f.P );   // the old room sends them back as it closes
		}
		foreach ( var p in watchers ) room.Watch( p );
		old.Close();
		return true;
	}

	/// <summary>The base of the plan, its doors, its bars, its furniture and its loot.</summary>
	void Raise( RaidMatch m, PluginRoom room, RaidSite site )
	{
		var raid = m.Raid;
		m.Beds.Clear();
		m.Hurt.Clear();
		m.Boxes.Clear();
		using ( Rooms.BornIn( room.Id ) )
		{
			var built = StructureMaster.Create( Scene, site.Position - Vector3.Up * TopOf( raid.Kind, "Foundation" ), site.Yaw );
			built.OwnerSteamId = "";
			m.Built = built.GameObject;
			// what carries first: the floors and the pillars, then what stands between two of them, then the ceilings
			for ( var floor = 0; floor < raid.Floors.Count; floor++ )
				for ( var pass = 0; pass < 3; pass++ )
					for ( var x = -1; x < Deep( raid ); x++ )
						for ( var y = -1; y < Wide( raid ); y++ ) RaisePiece( raid, built, floor, pass, x, y );
			foreach ( var line in raid.Furniture )
			{
				var words = line.Split( '|' );
				var def = ItemDatabase.Find( words[0] );
				var spot = Against( m, def.PlaceModel, words, 1 );
				var put = DeployableObject.Spawn( Scene, def, spot.Position, spot.Rotation, "" );
				if ( words[0] == "Bed" ) m.Beds.Add( put.GameObject );
			}
		}

		var places = new List<string>( raid.Boxes );
		for ( var i = 0; i < raid.Boxes.Count; i++ )
		{
			var words = raid.Boxes[i].Split( '|' );
			var place = raid.Shuffled ? places[Game.Random.Int( 0, places.Count - 1 )] : places[0];
			places.Remove( place );
			var main = words[7] == "main";
			var asset = main ? "models/legacy/weaponlootbox/weaponlootbox.vmdl" : "models/legacy/woodbox/woodbox.vmdl";
			var spot = Against( m, Model.Load( asset ), place.Split( '|' ), 0 );
			var box = new RaidBox { Item = words[5], Amount = words[6].ToInt(), What = words[7] };
			box.Value = Sulfur( box.Item, box.Amount );
			box.Prop = room.SpawnProp( asset, spot.Position, spot.Rotation.Yaw() );
			box.Cell = RoomAt( m, spot.Position );
			SetPropUse( box.Prop, TakeLabel( box ) );
			SetPropItem( box.Prop, IconOf( m, box ) );
			if ( main ) SetLight( box.Prop, Gold, 5f );
			m.Boxes.Add( box );
		}
	}

	/// <summary>What is in a box, over it; above the sill when the windows must tell.</summary>
	PluginFloat IconOf( RaidMatch m, RaidBox box ) => new PluginFloat { Item = box.Item, Style = "icon", Size = 40f, Raise = m.Raid.Shuffled ? 0.9f : 0f };

	string TakeLabel( RaidBox box ) => $"Take {box.Amount} {Plain( box.Item )} ({Money( box.Value )} sulfur)";

	void RaisePiece( RaidScenario raid, StructureMaster built, int floor, int pass, int x, int y )
	{
		var level = floor + 1;
		var cell = x % 2 == 0 && y % 2 == 0;
		if ( cell )
		{
			var sign = Plan( raid, floor, x, y );
			if ( sign == " " ) return;
			if ( pass == 0 && floor == 0 ) built.Spawn( ItemDatabase.Find( $"{raid.Kind} Foundation" ), x, 0, y, 0 );
			if ( pass != 2 ) return;
			var turn = "^<v>".IndexOf( sign );   // the quarter-turn of the stairs, by the side they open on
			built.Spawn( ItemDatabase.Find( $"{raid.Kind} {(turn >= 0 ? "Stairs" : "Ceiling")}" ), x, level, y, Math.Max( 0, turn ) );
			return;
		}
		if ( x % 2 != 0 && y % 2 != 0 )
		{
			if ( pass == 0 && (IsRoom( raid, floor, x - 1, y - 1 ) || IsRoom( raid, floor, x - 1, y + 1 ) || IsRoom( raid, floor, x + 1, y - 1 ) || IsRoom( raid, floor, x + 1, y + 1 )) )
				built.Spawn( ItemDatabase.Find( $"{raid.Kind} Pillar" ), x, level, y, 0 );
			return;
		}
		if ( pass != 1 ) return;
		var side = Plan( raid, floor, x, y );
		if ( side == " " ) return;
		var frame = built.Spawn( ItemDatabase.Find( $"{raid.Kind} {(side == "#" ? "Wall" : side == "B" ? "Window" : "Doorway")}" ), x, level, y, 0 );
		if ( side == "B" ) Hang( frame, "Metal Window Bars" );
		else if ( side == "M" ) Hang( frame, "Metal Door" );
		else if ( side == "D" || side == "w" )
		{
			var door = Hang( frame, "Wooden Door" );
			if ( side == "w" ) door.Health = WornHealth;
		}
	}

	/// <summary>A door or bars in their frame, where a player's go (BuildingPlacer.SocketTransform).</summary>
	DeployableObject Hang( StructurePiece frame, string item )
	{
		var def = ItemDatabase.Find( item );
		var turn = frame.WorldRotation;
		var at = item == "Metal Window Bars" ? frame.WorldPosition + Vector3.Up * (BuildGrid.Level * 0.55f) - turn * def.PlaceModel.Bounds.Center
			: frame.WorldPosition + turn * new Vector3( def.PlaceModel.Bounds.Size.x * -0.5f, 0f, 0f );
		return DeployableObject.Spawn( Scene, def, at, turn, "", frame.GameObject );
	}

	/// <summary>Where something stands against a wall, its long side along it: "x|y|floor|side|slide" from this word on.</summary>
	Transform Against( RaidMatch m, Model model, string[] words, int first )
	{
		var side = words[first + 3];
		var box = model.Bounds;
		var acrossX = side.Contains( "x" );
		var sign = side.StartsWith( "-" ) ? -1f : 1f;
		var longX = box.Size.x >= box.Size.y;
		var halfLong = Math.Max( box.Size.x, box.Size.y ) / 2f;
		var halfShort = Math.Min( box.Size.x, box.Size.y ) / 2f;
		var off = (BuildGrid.Half - 12f - halfShort) * sign;
		var along = Math.Max( 0f, BuildGrid.Half - 14f - halfLong ) * words[first + 4].ToFloat();
		var local = BuildGrid.ToLocal( 2 * words[first].ToInt(), 0, 2 * words[first + 1].ToInt() ).WithZ( FloorZ( m.Raid, words[first + 2].ToInt() ) ) + new Vector3( acrossX ? off : along, acrossX ? along : off, 0f );
		// its front to the room: models look along their short side
		var turn = m.Built.WorldRotation * Rotation.FromYaw( (acrossX == longX ? 90f : 0f) + (sign > 0f ? 180f : 0f) );
		return new Transform( m.Built.WorldTransform.PointToWorld( local ) - turn * box.Center.WithZ( 0f ), turn );
	}

	/// <summary>"x,y,floor" of the room around this point, "" outside of the base.</summary>
	string RoomAt( RaidMatch m, Vector3 feet )
	{
		var local = m.Built.WorldTransform.PointToLocal( feet );
		var x = (int)MathF.Round( local.x / (2f * BuildGrid.Half) );
		var y = (int)MathF.Round( local.y / (2f * BuildGrid.Half) );
		for ( var floor = m.Raid.Floors.Count - 1; floor >= 0; floor-- )
			if ( local.z > FloorZ( m.Raid, floor ) - 30f ) return IsRoom( m.Raid, floor, 2 * x, 2 * y ) && local.z < FloorZ( m.Raid, floor ) + BuildGrid.Level * 0.8f ? $"{x},{y},{floor}" : "";
		return "";
	}

	/// <summary>The middle of a room's floor.</summary>
	Vector3 MiddleOf( RaidMatch m, int x, int y, int floor ) => m.Built.WorldTransform.PointToWorld( BuildGrid.ToLocal( 2 * x, 0, 2 * y ).WithZ( FloorZ( m.Raid, floor ) ) );

	// ------------------------------------------------------------------ the defenders

	bool Alive( HostileBot bot ) => bot != null && bot.IsValid();

	int AliveIn( RaidMatch m )
	{
		var alive = 0;
		foreach ( var bot in m.Guards ) if ( Alive( bot ) ) alive++;
		return alive;
	}

	/// <summary>Those outside, behind the base: out of sight from the start. Half of the limit at most, the rooms need the rest.</summary>
	void Surround( RaidMatch m )
	{
		var deep = Deep( m.Raid );
		var wide = Wide( m.Raid );
		var middle = m.Built.WorldTransform.PointToWorld( BuildGrid.ToLocal( deep / 2 - 1, 1, wide / 2 - 1 ) );
		var behind = Rotation.LookAt( (middle - m.Start).WithZ( 0f ) ).Yaw();
		var away = (Math.Max( deep, wide ) / 2) * BuildGrid.Half * 1.2f + 4f * 39.37f;
		var many = Math.Min( 1 + m.Raid.Tier / 2 + m.Raiders / 2, (_config.MaxDefenders + 1) / 2 );
		for ( var i = 0; i < many; i++ )
		{
			var turn = (i + 1) / 2 * (i % 2 == 0 ? 25f : -25f);
			var spot = m.Room.FreeSpot( middle + Rotation.FromYaw( behind + turn ).Forward * away, 3f );
			if ( spot == null ) continue;
			var bot = Guard( m, spot.Value, behind + turn, m.Raid.Tier, false );
			if ( bot != null ) m.Outside.Add( bot );
		}
	}

	/// <summary>Something happens to a wall or a door there: the rooms on both sides of it, still closed, get their defenders. Never before: nobody stands in
	/// a room no one goes for. Nobody sees them appear either: what closes the room still stands.</summary>
	void Defend( RaidMatch m, Vector3 at )
	{
		if ( !m.Defended || m.State != "raid" ) return;
		var local = m.Built.WorldTransform.PointToLocal( at );
		var main = MainBox( m ).Cell;
		for ( var floor = 0; floor < m.Raid.Floors.Count; floor++ )
		{
			var up = local.z - FloorZ( m.Raid, floor );
			if ( up < -20f || up > BuildGrid.Level - 20f ) continue;
			for ( var x = 0; 2 * x < Deep( m.Raid ); x++ )
				for ( var y = 0; 2 * y < Wide( m.Raid ); y++ )
				{
					var sign = Plan( m.Raid, floor, 2 * x, 2 * y );
					// a honeycomb has nobody, and a body does not stand in the stairs
					if ( sign != "." || (floor > 0 && "^<v>".Contains( Plan( m.Raid, floor - 1, 2 * x, 2 * y ) )) ) continue;
					var off = local - BuildGrid.ToLocal( 2 * x, 0, 2 * y );
					// in the cell or on one of its sides, a charge on the outer face too; not at a corner, which a pillar shares between four
					var along = BuildGrid.Half * 0.85f;
					var across = BuildGrid.Half + 14f;
					if ( !(Math.Abs( off.x ) <= across && Math.Abs( off.y ) <= along) && !(Math.Abs( off.y ) <= across && Math.Abs( off.x ) <= along) ) continue;
					var cell = $"{x},{y},{floor}";
					if ( m.Met.Contains( cell ) ) continue;
					var vault = cell == main;
					var last = Math.Min( m.Raid.Tier + 2, _defenders.Count - 1 );
					var tier = vault ? last : Math.Min( m.Raid.Tier + m.Met.Count, last - 1 );
					m.Met.Add( cell );
					var many = 1 + (vault && m.Raid.Tier > 1 ? 1 : 0) + (m.Raiders >= 3 ? 1 : 0);
					foreach ( var post in Posts( m, x, y, floor, at, many ) ) Guard( m, post, Rotation.LookAt( (at - post).WithZ( 0f ) ).Yaw(), tier, vault );
				}
		}
	}

	/// <summary>Where they stand in a room: clear of its furniture and of each other, as far from the blast as it gets. Fewer when the room is full.</summary>
	List<Vector3> Posts( RaidMatch m, int x, int y, int floor, Vector3 blast, int many )
	{
		var free = new List<Vector3>();
		for ( var i = -2; i <= 2; i++ )
			for ( var j = -2; j <= 2; j++ )
			{
				var at = MiddleOf( m, x, y, floor ) + m.Built.WorldRotation * new Vector3( i * 32f, j * 32f, 0f );
				// from over the furniture down to 10 units above the floor: a sleeping bag can be stood on
				var hit = RoomTrace.RunIn( Scene.Trace.Sphere( 18f, at + Vector3.Up * 120f, at + Vector3.Up * 28f ).WithoutTags( "player", "trigger", "animal", "ragdoll" ), m.Room.Id );
				if ( !hit.Hit && !hit.StartedSolid ) free.Add( at );
			}
		var posts = new List<Vector3>();
		while ( posts.Count < many && free.Count > 0 )
		{
			var best = free[0];
			foreach ( var at in free ) if ( at.Distance( blast ) > best.Distance( blast ) ) best = at;
			posts.Add( best );
			for ( var i = free.Count - 1; i >= 0; i-- ) if ( free[i].Distance( best ) < 40f ) free.RemoveAt( i );
		}
		return posts;
	}

	/// <summary>One defender at its post: it fights who it sees, follows them a few seconds, then goes back. Null: too many already.</summary>
	HostileBot Guard( RaidMatch m, Vector3 post, float yaw, int tier, bool vault )
	{
		var all = 0;
		foreach ( var other in _matches ) all += AliveIn( other );
		if ( !vault && (AliveIn( m ) >= _config.MaxDefenders || all >= MostDefenders) ) return null;   // the loot room is never left alone
		var who = _defenders[tier];
		var kit = new Dictionary<string, int>();
		kit[who.Gun] = 1;
		kit[who.Ammo] = 250;
		foreach ( var piece in new List<string> { "Helmet", "Vest", "Pants", "Boots" } ) kit[$"{who.Armor} {piece}"] = 1;
		// a fighter, not a guard: a guard runs when badly hurt, and spares who just came back. One team, or they would shoot each other
		DefineBot( new PluginBot { Name = who.Called, Behavior = "fighter", Kit = kit, Range = 100f, Accuracy = who.Accuracy, Team = "defenders", Health = who.Health * Math.Min( 1.5f, 1f + 0.1f * (m.Raiders - 1) ) } );
		var bot = m.Room.SpawnBot( who.Called, post, yaw );
		if ( bot == null ) return null;
		bot.Field = m.Field;
		bot.GoTo = bot.Home;
		m.Guards.Add( bot );
		return bot;
	}

	/// <summary>A wall or a door fell: the next one outside comes for the raiders, the others wait for the next blast.</summary>
	void SendOne( RaidMatch m )
	{
		if ( m.State != "raid" || RealTime.Now - m.SentAt < 6f ) return;
		foreach ( var bot in m.Outside )
		{
			if ( !Alive( bot ) || bot.GoTo == null ) continue;
			bot.GoTo = null;
			m.SentAt = RealTime.Now;
			return;
		}
	}

	/// <summary>No defender, and nobody met.</summary>
	void Dismiss( RaidMatch m )
	{
		foreach ( var bot in m.Guards ) RemoveBot( bot );
		m.Guards.Clear();
		m.Outside.Clear();
		m.Met.Clear();
		m.Returned = 0;
	}

	/// <summary>The owners of the last raid, every second: what still stands a while after a hit is whole again, and the dead come back by a bed. As on a server
	/// where they are online.</summary>
	void Own( RaidMatch m )
	{
		if ( AliveIn( m ) > 0 )
			foreach ( var part in new List<GameObject>( m.Hurt.Keys ) )
			{
				if ( part != null && part.IsValid() && RealTime.Now - m.Hurt[part] < RepairSeconds ) continue;
				if ( part != null && part.IsValid() && Repaired( part ) ) m.Room.NotifyAll( new PluginNotice { Id = "owners", Title = "They repaired it", Text = "Plant all your C4 at once", Icon = "build", Color = Red, Seconds = 5f } );
				m.Hurt.Remove( part );
			}
		for ( var i = m.Beds.Count - 1; i >= 0; i-- ) if ( m.Beds[i] == null || !m.Beds[i].IsValid() ) m.Beds.RemoveAt( i );
		if ( m.Downed == 0 || m.Beds.Count == 0 || m.Returned >= MostReturns || RealTime.Now < m.ReturnAt || AliveIn( m ) >= 3 ) return;
		var words = RoomAt( m, m.Beds[0].WorldPosition ).Split( ',' );
		if ( words.Length < 3 ) return;
		foreach ( var post in Posts( m, words[0].ToInt(), words[1].ToInt(), words[2].ToInt(), m.Beds[0].WorldPosition, 1 ) )
		{
			var bot = Guard( m, post, m.Built.WorldRotation.Yaw(), m.Raid.Tier, false );
			if ( bot == null ) return;
			m.Outside.Add( bot );   // the next blast sends it
			m.Returned++;
			m.ReturnAt = RealTime.Now + ReturnSeconds;
			m.Room.NotifyAll( new PluginNotice { Id = "owners", Title = "One is back from their bed", Text = "A C4 on their beds ends it", Icon = "hotel", Color = Red, Seconds = 5f } );
		}
	}

	/// <summary>False: nothing was missing.</summary>
	bool Repaired( GameObject part )
	{
		var piece = part.Components.Get<StructurePiece>();
		if ( piece != null )
		{
			if ( piece.Health >= piece.Definition.MaxHealth ) return false;
			piece.Health = piece.Definition.MaxHealth;
			return true;
		}
		var placed = part.Components.Get<DeployableObject>();
		if ( placed == null || placed.Health >= placed.Definition.MaxHealth ) return false;
		placed.Health = placed.Definition.MaxHealth;
		return true;
	}

	// ------------------------------------------------------------------ the raid

	Vector3 Spot( RaidMatch m )
	{
		var spot = m.Room.FreeSpot( m.Start, 3f );
		return (spot == null ? m.Start : spot.Value) + Vector3.Up * 10f;
	}

	/// <summary>Empty hands, in front of the base.</summary>
	void Place( RaidMatch m, RaidRaider f )
	{
		f.Given.Clear();
		f.Kept = null;
		f.P.Inventory.Clear();
		f.P.Health = f.P.MaxHealth;
		f.P.Teleport( Spot( m ) );
		LookAt( f.P, m.Field.WorldPosition + Vector3.Up * 110f );
		Mark( m, f.P );
	}

	/// <summary>The way to go: the loot, the base when its windows must tell, the start once the loot is taken.</summary>
	void Mark( RaidMatch m, RustPlayer p )
	{
		var main = MainBox( m );
		if ( main.By != "" ) SetMarker( p, "loot", m.Start + Vector3.Up * 60f, "Get out", "directions_run", Green );
		else if ( m.Raid.Shuffled ) SetMarker( p, "loot", m.Field.WorldPosition + Vector3.Up * 180f, "One of three rooms", "search", Gold );
		else SetMarker( p, "loot", main.Prop.WorldPosition + Vector3.Up * 50f, "Loot", "inventory_2", Gold );
	}

	/// <summary>What is missing of the gun, the armor and the medkits: all of it at the start, what was used up after a death.</summary>
	void Arm( RaidRaider f, bool ammo )
	{
		foreach ( var item in _config.Kit )
		{
			var def = ItemDatabase.Find( item.Item );
			var missing = item.Amount - CountItem( f.P, item.Item );
			if ( def == null || missing <= 0 || f.Given.ContainsKey( item.Item ) || (def.Kind == ItemKind.Ammo) != ammo ) continue;
			if ( def.IsFirearm && def.ClipSize > 0 ) f.P.Inventory.Give( def, 1, def.ClipSize );   // loaded
			else Give( f.P, item.Item, missing );
		}
	}

	/// <summary>The tools of the raid; against defenders the gun in hand first.</summary>
	void Equip( RaidMatch m, RaidRaider f )
	{
		if ( m.Defended ) Arm( f, false );
		foreach ( var item in m.Raid.Tools ) Give( f.P, item.Item, item.Amount );
		foreach ( var item in m.Raid.Tools ) f.Given[item.Item] = CountItem( f.P, item.Item );
		if ( m.Defended ) Arm( f, true );
		HoldSlot( f.P, m.Raid.Shuffled && !m.Defended ? 6 : 1 );   // nothing in hand: the outline of a charge hides what the windows show
	}

	void Ready( RaidMatch m, float seconds )
	{
		m.State = "ready";
		m.Until = RealTime.Now + seconds;
		Dismiss( m );
		foreach ( var f in m.In.Values )
		{
			CloseMenu( f.P );
			Place( m, f );
		}
		m.Room.NotifyAll( new PluginNotice { Id = "lesson", Style = "banner", Place = "top", Title = Numbered( m.Raid ), Text = m.Raid.Lesson, Icon = "construction", Color = Accent, Seconds = Math.Clamp( seconds + 4f, 8f, 20f ) } );
		ShowWait( m );
	}

	/// <summary>The countdown, to the raid or to the way home, and the button of the moment.</summary>
	void ShowWait( RaidMatch m )
	{
		var ready = m.State == "ready";
		foreach ( var p in Audience( m ) )
		{
			if ( ready ) Show( p, new PluginHudBlock { X = 50, Y = 33, Look = "pill", Icon = "timer", IconSize = 20, Row = true, Color = Accent, Text = "Raid in <b>{time}</b>", Countdown = Math.Max( 1f, m.Until - RealTime.Now ) } );
			if ( !m.In.ContainsKey( p.SteamId ) ) continue;
			if ( ready && m.Leader != p.SteamId ) RemoveButton( p, "again" );
			else SetButton( p, "again", ready ? "Start now" : "Raid again", "/raidtraining retry", 4 );
		}
	}

	void Show( RustPlayer p, PluginHudBlock block )
	{
		if ( !_shown.Contains( p.SteamId ) ) _shown.Add( p.SteamId );
		SetHud( p, "raid", block );
	}

	void Go( RaidMatch m )
	{
		m.State = "raid";
		m.Used.Clear();
		m.EmptyAt = 0f;
		m.Raiders = m.In.Count;
		m.Downed = 0;
		m.SentAt = 0f;
		m.ReturnAt = 0f;
		Dismiss( m );
		if ( m.Defended ) Surround( m );
		m.Until = RealTime.Now + _config.MaxMinutes * 60f;
		var ids = new List<string>( m.In.Keys );
		ids.Sort();
		m.Key = string.Join( ",", ids );
		var names = new List<string>();
		foreach ( var f in m.In.Values )
		{
			names.Add( Short( f.P.DisplayName ) );
			Place( m, f );   // whoever walked up to the door starts with the others
			Equip( m, f );
			f.SafeUntil = RealTime.Now + SafeSeconds;
			if ( m.Leader == f.P.SteamId ) SetButton( f.P, "again", "Start again", "/raidtraining retry", 4 );
			else RemoveButton( f.P, "again" );
		}
		m.Names = string.Join( ", ", names );
		m.GoAt = RealTime.NowDouble;
		m.Room.NotifyAll( new PluginNotice { Id = "go", Style = "big", Place = "center", Title = "GO", Color = Green, Seconds = 1.5f, Sound = "plugin_whistle" } );
		ShowCards( m );
	}

	/// <summary>Item → how many were used so far: what each one got less what they still carry.</summary>
	Dictionary<string, int> Used( RaidMatch m )
	{
		var used = new Dictionary<string, int>();
		foreach ( var item in new List<string>( m.Used.Keys ) ) used[item] = m.Used[item];
		foreach ( var f in m.In.Values ) AddUsed( used, f );
		return used;
	}

	/// <summary>Only what blows up: a ramp or a hatchet costs no sulfur.</summary>
	void AddUsed( Dictionary<string, int> used, RaidRaider f )
	{
		foreach ( var item in new List<string>( f.Given.Keys ) )
			if ( item == C4 || item == F1 ) used[item] = (used.ContainsKey( item ) ? used[item] : 0) + Math.Max( 0, f.Given[item] - CountItem( f.P, item ) );
	}

	/// <summary>"4 C4, 2 F1 Grenade".</summary>
	string Listed( Dictionary<string, int> used )
	{
		var text = "";
		foreach ( var item in new List<string>( used.Keys ) )
			if ( used[item] > 0 ) text += (text == "" ? "" : ", ") + $"{used[item]} {Plain( item )}";
		return text == "" ? "none" : text;
	}

	/// <summary>Sent each second: the HUD only counts down by itself.</summary>
	void ShowCards( RaidMatch m )
	{
		var first = Ranked( BestOf( m.Raid, m.Defended ), false, 1 );
		var seconds = (int)Clock( m );
		var rows = new List<string> { $"Sulfur|{Money( Sulfur( Used( m ) ) )}", $"Loot|{Money( Loot( m ) )}", $"Record|{(first.Count == 0 ? "-" : Span( first[0].Seconds ))}" };
		if ( m.Defended ) rows.Add( $"Kills|{m.Downed}" );
		foreach ( var p in Audience( m ) )
			Show( p, new PluginHudBlock { X = 100, Y = 50, Look = "card", Color = Accent, Text = $"<b>{Numbered( m.Raid )}</b>  {seconds / 60}:{seconds % 60:00}", Rows = rows } );
	}

	/// <summary>Ten times a second: whoever carries the main loot reaches the start, and the raid is over.</summary>
	void WatchExit()
	{
		foreach ( var m in _matches.ToList() )
		{
			if ( m.State != "raid" ) continue;
			var by = MainBox( m ).By;
			if ( by == "" || !m.In.ContainsKey( by ) ) continue;
			var p = m.In[by].P;
			if ( !p.IsDead && (p.WorldPosition - m.Start).WithZ( 0f ).Length < ExitMeters * 39.37f ) End( m, p );
		}
	}

	/// <summary>The loot is out, or the time is up (nobody).</summary>
	void End( RaidMatch m, RustPlayer winner )
	{
		var used = Used( m );
		m.Score = Rate( Clock( m ), ParOf( m ), Sulfur( used ), Sulfur( C4, m.Raid.Charges ), Loot( m ), Worth( m ) );
		m.Score.Won = winner != null;
		m.Score.Spent = Listed( used );
		m.State = "over";
		Dismiss( m );
		m.Until = RealTime.Now + IdleSeconds;
		m.Score.Note = m.Score.Won ? "" : "The loot never came out.";
		if ( m.Score.Won )
		{
			var more = false;
			foreach ( var id in m.In.Keys ) if ( KeepStars( id, m.Raid, m.Score.Stars ) ) more = true;
			if ( more ) SaveData( _data );
			if ( !m.Private ) Rank( m );
		}
		ShowWait( m );
		m.Room.NotifyAll( new PluginNotice { Id = "lesson", Style = "banner", Place = "top", Title = m.Score.Won ? "The loot is out" : "Time is up", Text = m.Score.Note, Icon = m.Score.Won ? "emoji_events" : "timer", Color = m.Score.Won ? Gold : Red, Seconds = 6f, Sound = m.Score.Won ? "plugin_win" : "plugin_lose" } );
		foreach ( var f in m.In.Values )
		{
			RemoveMarker( f.P, "loot" );
			var next = NextOf( m.Raid );
			Notify( f.P, new PluginNotice { Id = "next", Place = "bottom", Title = $"Next: {next.Label}", Icon = "skip_next", Color = Accent, Seconds = IdleSeconds - 1f, Progress = true, Accept = "/raidtraining next", AcceptText = "Next raid", Refuse = "/raidtraining retry", RefuseText = "Again" } );
		}
		foreach ( var p in Audience( m ) ) ShowResult( m, p );
	}

	void Rank( RaidMatch m )
	{
		var all = BestOf( m.Raid, m.Defended );
		var first = Ranked( all, false, 1 );
		RaidBest own = null;
		foreach ( var r in all ) if ( r.Key == m.Key ) own = r;
		var run = new RaidBest { Key = m.Key, Names = m.Names, Seconds = m.Score.Seconds, Explosives = m.Score.Sulfur, Fewest = m.Score.Sulfur, FewestSeconds = m.Score.Seconds };
		var record = first.Count == 0 || Ahead( run, first[0], false );
		var faster = own == null || Ahead( run, own, false );
		var fewer = own == null || Ahead( run, own, true );
		m.Score.Note = record ? "The best time of this raid." : faster ? "Your best time here." : fewer ? "Your cheapest raid here." : "";
		if ( own == null ) all.Add( run );
		else
		{
			own.Names = m.Names;
			if ( faster ) { own.Seconds = run.Seconds; own.Explosives = run.Explosives; }
			if ( fewer ) { own.Fewest = run.Fewest; own.FewestSeconds = run.FewestSeconds; }
		}
		if ( faster || fewer ) SaveData( _data );
		if ( record && first.Count > 0 ) Broadcast( $"<color={Gold}><b>{m.Names}</b></color> did the training raid {m.Raid.Label}{(m.Asked && !m.Raid.Manned ? ", defended," : "")} in {Span( run.Seconds )}: the new best time." );
	}

	/// <summary>Theirs beside the cheapest way and the record: no window, they can walk around the ruin.</summary>
	void ShowResult( RaidMatch m, RustPlayer p )
	{
		var s = m.Score;
		var all = BestOf( m.Raid, m.Defended );
		var fast = Ranked( all, false, 1 );
		var cheap = Ranked( all, true, 1 );
		var rows = new List<string>
		{
			"|You|Goal|Record",
			$"Time|{Tint( s.TimeStar && s.Won, Span( s.Seconds ) )}|{Span( ParOf( m ) ).Split( '.' )[0]}|{(fast.Count == 0 ? "-" : Span( fast[0].Seconds ))}",
			$"Sulfur|{Tint( s.SulfurStar && s.Won, Money( s.Sulfur ) )}|{Money( Sulfur( C4, m.Raid.Charges ) )}|{(cheap.Count == 0 ? "-" : Money( cheap[0].Fewest ))}",
			$"Loot|{Tint( s.LootStar && s.Won, Money( s.Loot ) )}|{Money( Worth( m ) )}|",
			$"Explosives|{s.Spent}|{(m.Raid.Charges == 0 ? "none" : $"{m.Raid.Charges} C4")}|",
		};
		Show( p, new PluginHudBlock { X = 50, Y = 42, Look = "card", Color = s.Won ? Gold : Red, Text = $"<b>{Numbered( m.Raid )}</b>  <size=30>{StarsOf( s.Won ? s.Stars : 0 )}</size>", Header = true, Rows = rows, Countdown = IdleSeconds } );
	}

	string Tint( bool star, string text ) => star ? $"<color={Gold}><b>{text}</b></color>" : $"<color={Red}>{text}</color>";

	/// <summary>Every second.</summary>
	void Tick()
	{
		foreach ( var m in _matches.ToList() )
		{
			foreach ( var f in new List<RaidRaider>( m.In.Values ) )
				if ( !m.Room.Has( f.P ) ) TakeOut( m, f.P );   // taken out of the room by something else
			if ( m.In.Count == 0 ) { Close( m ); continue; }
			var left = m.Until - RealTime.Now;
			if ( m.State == "raid" )
			{
				if ( left <= 0f ) { End( m, null ); continue; }
				if ( m.Raid.Owners ) Own( m );
				WatchCharges( m );
				ShowCards( m );
			}
			else if ( m.State == "over" ) { if ( left <= 0f ) Finish( m ); }
			else if ( left <= 0f ) Go( m );
			else if ( left <= 3f ) m.Room.NotifyAll( new PluginNotice { Id = "go", Style = "big", Place = "center", Title = $"{Math.Ceiling( left ):0}", Color = Gold, Seconds = 1.2f, Sound = "plugin_coin" } );
		}
		// who stopped watching
		foreach ( var p in Players )
		{
			if ( !_shown.Contains( p.SteamId ) || RoomOf( p ) != null ) continue;
			_shown.Remove( p.SteamId );
			RemoveHud( p, "raid" );
		}
	}

	/// <summary>No charge left for a while and the loot still inside: a word about the key, once.</summary>
	void WatchCharges( RaidMatch m )
	{
		if ( m.EmptyAt < 0f || MainBox( m ).By != "" || m.Raid.Charges == 0 ) return;
		foreach ( var f in m.In.Values ) if ( CountItem( f.P, C4 ) > 0 ) { m.EmptyAt = 0f; return; }
		if ( m.EmptyAt == 0f ) { m.EmptyAt = RealTime.Now; return; }
		if ( RealTime.Now - m.EmptyAt < 12f ) return;
		m.EmptyAt = -1f;
		if ( m.In.ContainsKey( m.Leader ) ) Notify( m.In[m.Leader].P, new PluginNotice { Id = "empty", Title = "No C4 left", Text = "Take the loot if the way is open, or start again", Icon = "restart_alt", Color = Accent, Seconds = 12f, Accept = "/raidtraining retry", AcceptText = "Again", RefuseText = "Go on" } );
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

	void Join( RustPlayer p, RaidMatch m )
	{
		var why = Refusal( p );
		if ( why != "" ) { Reply( p, why ); return; }
		if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); return; }   // the game keeps their things and gives them back
		CloseMenu( p );
		m.In[p.SteamId] = new RaidRaider { P = p };
		m.Side.Add( p );
		Place( m, m.In[p.SteamId] );
		ShowWait( m );
	}

	/// <summary>No more part of the raid: their HUD goes, and the next one leads.</summary>
	void TakeOut( RaidMatch m, RustPlayer p )
	{
		m.In.Remove( p.SteamId );
		_shown.Remove( p.SteamId );
		RemoveHud( p, "raid" );
		RemoveMarker( p, "loot" );
		RemoveButton( p, "again" );
		foreach ( var id in new List<string> { "next", "empty", "lesson" } ) CloseNotice( p, id );
		CloseMenu( p );
		PutBack( m, p.SteamId );
		if ( m.Leader != p.SteamId || m.In.Count == 0 ) return;
		foreach ( var id in m.In.Keys ) { m.Leader = id; break; }
		if ( m.State != "raid" ) ShowWait( m );
		else SetButton( m.In[m.Leader].P, "again", "Start again", "/raidtraining retry", 4 );
	}

	/// <summary>Out of the room, which puts them back where they were, with their own things.</summary>
	void Leave( RaidMatch m, RustPlayer p )
	{
		if ( m.State == "raid" ) AddUsed( m.Used, m.In[p.SteamId] );
		TakeOut( m, p );
		m.Room.Remove( p );
		if ( m.In.Count == 0 ) Close( m );
	}

	void Finish( RaidMatch m )
	{
		foreach ( var f in new List<RaidRaider>( m.In.Values ) )
		{
			TakeOut( m, f.P );
			m.Room.Remove( f.P );
		}
		Close( m );
	}

	/// <summary>The base goes with the room; who was watching goes back where they were.</summary>
	void Close( RaidMatch m )
	{
		_matches.Remove( m );
		m.Room.Close();
	}

	// ------------------------------------------------------------------ the loot

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		var m = MatchOf( player );
		if ( m == null || m.State != "raid" ) return;
		RaidBox box = null;
		foreach ( var b in m.Boxes ) if ( b.Prop == prop ) box = b;
		if ( box == null || box.By != "" ) return;
		// judged by the host: the E key alone reaches through a wall
		if ( RoomAt( m, player.WorldPosition ) != box.Cell ) { Reply( player, "Get into its room first." ); return; }
		foreach ( var bot in m.Guards )
			if ( Alive( bot ) && RoomAt( m, bot.WorldPosition ) == box.Cell ) { Notify( player, "Clear the room first" ); return; }
		box.By = player.SteamId;
		SetPropUse( box.Prop, "" );
		SetPropItem( box.Prop, null );
		Notify( player, new PluginNotice { Style = "gain", Title = $"{box.Amount} x {Plain( box.Item )}" } );
		if ( box.What == "main" )
		{
			SetLight( box.Prop, "" );
			foreach ( var f in m.In.Values ) Mark( m, f.P );
			m.Room.NotifyAll( new PluginNotice { Id = "lesson", Style = "banner", Place = "top", Title = "Get out", Text = "Back to the start with the loot", Icon = "directions_run", Color = Green, Seconds = 5f } );
		}
		ShowCards( m );
	}

	/// <summary>What they carried is in its boxes again: dead, or gone.</summary>
	void PutBack( RaidMatch m, string steamId )
	{
		if ( m.State != "raid" ) return;
		foreach ( var box in m.Boxes )
		{
			if ( box.By != steamId ) continue;
			box.By = "";
			SetPropUse( box.Prop, TakeLabel( box ) );
			SetPropItem( box.Prop, IconOf( m, box ) );
			if ( box.What != "main" ) continue;
			SetLight( box.Prop, Gold, 5f );
			foreach ( var f in m.In.Values ) Mark( m, f.P );
		}
	}

	// ------------------------------------------------------------------ hooks

	/// <summary>A charge ticks for 5 seconds, and the room behind hears it.</summary>
	public override void OnBuilt( RustPlayer player, GameObject placed )
	{
		var m = MatchOf( player );
		if ( m != null ) Defend( m, placed.WorldPosition );
	}

	/// <summary>The raid this piece, door or box belongs to, null: none.</summary>
	RaidMatch MatchAt( GameObject target )
	{
		var room = RoomOf( target );
		if ( room == null ) return null;
		foreach ( var m in _matches ) if ( m.Room == room ) return m;
		return null;
	}

	/// <summary>A grenade, or a charge in the corner of a wall, which OnBuilt leaves out. 60: hit itself, not through another wall.</summary>
	public override bool? CanDamageBuilding( GameObject target, RustLegacy.DamageInfo info )
	{
		var m = MatchAt( target );
		if ( m == null ) return null;
		if ( m.State != "raid" ) return false;   // the last charge of a raid that is over, a blow before the clock
		if ( m.Raid.Owners ) m.Hurt[target] = RealTime.Now;
		if ( info.Amount >= 60f ) Defend( m, target.WorldPosition );
		return null;
	}

	public override void OnBuildingDestroyed( GameObject target, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		var m = MatchAt( target );
		if ( m == null ) return;
		Defend( m, target.WorldPosition );   // worn down by small hits alone
		SendOne( m );
	}

	public override bool? CanBotTarget( HostileBot bot, RustPlayer player )
	{
		var m = MatchAt( bot.GameObject );
		if ( m == null ) return null;
		return m.State == "raid" && MatchOf( player ) == m && RealTime.Now >= m.In[player.SteamId].SafeUntil;   // not who watches
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		RaidMatch m = null;
		foreach ( var other in _matches ) if ( other.Guards.Contains( bot ) ) m = other;
		if ( m == null ) return;
		bot.Inventory.Clear();   // no bag
		m.Guards.Remove( bot );
		m.Outside.Remove( bot );
		m.ReturnAt = Math.Max( m.ReturnAt, RealTime.Now + ReturnSeconds );
		if ( m.State != "raid" || killer == null || MatchOf( killer ) != m ) return;
		m.Downed++;
		m.GoAt = Math.Min( RealTime.NowDouble, m.GoAt + _config.KillSeconds );
		var healed = !killer.IsDead && CountItem( killer, Medkit ) < 5 && Give( killer, Medkit, 1 ) == 0;
		Notify( killer, new PluginNotice { Id = "kill", Title = $"{bot.DisplayName} killed", Text = healed ? $"-{_config.KillSeconds:0} s, and a medkit" : $"-{_config.KillSeconds:0} s", Icon = "my_location", Color = Green, Seconds = 3f } );
	}

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m != null ) Leave( m, player );
	}

	/// <summary>No /home or /tpa out of the game.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "raidtraining" && !IsAdmin( player ) ? "Leave the game first: /raidtraining leave" : null;

	/// <summary>Raiders are hurt by themselves and by the defenders, and only while the clock runs.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		if ( m.State != "raid" ) return false;
		if ( info.Attacker == null || !info.Attacker.IsValid() ) return null;
		var attacker = info.Attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
		if ( attacker == victim ) return null;
		if ( attacker != null ) return false;
		return RealTime.Now < m.In[victim.SteamId].SafeUntil ? false : null;   // a defender
	}

	/// <summary>Back to the start at once, the clock runs on and the loot stays inside.</summary>
	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		m.In[player.SteamId].Kept = SaveInventory( player );
		PutBack( m, player.SteamId );
		if ( m.Defended && m.State == "raid" )
		{
			m.GoAt -= _config.DeathSeconds;
			foreach ( var bot in m.Outside ) if ( Alive( bot ) ) bot.GoTo = bot.Home;   // not at the start, waiting for them
		}
		Respawn( player );
		Notify( player, new PluginNotice { Title = "You died", Text = m.Defended ? $"Back to the start, +{_config.DeathSeconds:0} s" : "Back to the start: the clock runs on", Icon = "favorite", Color = Red, Seconds = 4f } );
	}

	public override Vector3? OnPlayerRespawn( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return null;
		return Spot( m );
	}

	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		var f = m.In[player.SteamId];
		if ( f.Kept != null ) RestoreInventory( player, f.Kept );
		else player.Inventory.Clear();
		f.Kept = null;
		f.SafeUntil = RealTime.Now + SafeSeconds;
		if ( !m.Defended || m.State != "raid" ) return;
		Arm( f, false );
		Arm( f, true );
		HoldSlot( player, 1 );
		LookAt( player, m.Field.WorldPosition + Vector3.Up * 110f );
	}

	/// <summary>No key and no code: only explosives open them, or a hatchet when they are of wood.</summary>
	public override bool? CanUseDoor( RustPlayer player, GameObject door )
	{
		if ( MatchOf( player ) == null ) return null;
		Notify( player, "Locked: break it" );
		return false;
	}

	// what was given stays in the game, and a box of the base would hide what was not used
	public override bool? CanLoot( RustPlayer player, GameObject container ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
