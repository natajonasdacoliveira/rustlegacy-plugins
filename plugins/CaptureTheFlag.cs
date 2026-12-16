// CaptureTheFlag: Red against Blue. /ctf opens the Games window: join a match, watch one, or create yours. Walk into the enemy flag to
// take it, bring it to your own flag to score. Killed, the carrier drops it: a teammate picks it up and carries it home, or it goes back
// by itself after a minute on the ground. First team to 3 captures, or the best score after 10 minutes; after a draw the next capture
// wins, for 2 minutes at most. No friendly fire, the
// same kit for all, endless ammo, smoke grenades, barricades, chests and sheds to cross the field, and one barricade each to place, not
// near the flags. A kill gives a medkit, 5 and 7 in a row a sight
// and a laser, lost with your life. Killed, you come back as a ghost, unarmed, until the countdown ends.
// A match waits for enough players, who go on with their survival meanwhile. Several run at once, even in the same place: each has its
// own room (PluginRoom), that the island and the other matches never see, hear or touch.
// Bots fill both teams: they attack, defend and carry the flags. With them one player is enough, but the prize and the ranking only
// count players.
// Your own inventory and health are put aside when the match starts and given back at the end, when you leave, when you disconnect and
// after a crash; you come back where you were.
// Whoever creates a match picks its field: a hill to climb from both sides, a valley, boulders, an open field, pine woods, one at random or
// a vote of those who wait.
// Admins: /ctf red and /ctf blue place bases where they stand, first choice of the next matches (/ctf random forgets them), /ctf start starts now, even alone, /ctf stop ends the match they are in or watch, else all of them.
// Install: copy this file into the server's data folder, plugins/CaptureTheFlag.cs. Settings: plugins/config/CaptureTheFlag.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class CtfItem
{
	public string Item { get; set; } = "";
	public int Amount { get; set; } = 1;
}

/// <summary>An attachment on their guns for that many kills without dying.</summary>
public class CtfStreak
{
	public int Kills { get; set; }
	public string Mod { get; set; } = "";
}

public class CtfConfig
{
	/// <summary>Matches at the same time, those that wait for players too.</summary>
	public int MaxMatches { get; set; } = 8;
	/// <summary>Players choose the field, the captures and the minutes of a match they create; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	public int CapturesToWin { get; set; } = 3;
	public float MatchMinutes { get; set; } = 10f;
	/// <summary>Players waiting for a match to start by itself.</summary>
	public int MinPlayers { get; set; } = 2;
	public int MaxPlayers { get; set; } = 20;
	/// <summary>Bots fill a match up to this many fighters, and leave as players come in; who creates one can change it. 0: no bots.</summary>
	public int Bots { get; set; } = 8;
	/// <summary>Bots in all the matches together.</summary>
	public int MaxBots { get; set; } = 24;
	/// <summary>0 (poor) to 1 (deadly).</summary>
	public float BotAccuracy { get; set; } = 0.35f;
	/// <summary>Seconds between enough players and the start.</summary>
	public float LobbySeconds { get; set; } = 30f;
	/// <summary>Before a killed fighter is armed again; a player spends most of it as a ghost at their base.</summary>
	public float RespawnSeconds { get; set; } = 10f;
	/// <summary>Wooden barricades across the field; 0: none.</summary>
	public int Barricades { get; set; } = 40;
	/// <summary>Chests, furnaces, sheds, barrels between them; 0: none.</summary>
	public int Props { get; set; } = 30;
	/// <summary>Wood barricades each fighter gets with their kit; one they place replaces their last one. 0: none. Not in the kit: bots would carry
	/// it, and a server keeps its old kit.</summary>
	public int OwnBarricades { get; set; } = 1;
	/// <summary>Meters around each flag where nobody places anything: their spawns are within 8.</summary>
	public float NoBuildMeters { get; set; } = 12f;
	/// <summary>A dropped flag goes home by itself after this many seconds on the ground.</summary>
	public float FlagSeconds { get; set; } = 60f;
	/// <summary>Meters between two bases picked by the plugin.</summary>
	public float BaseDistance { get; set; } = 120f;
	/// <summary>Meters across the field, from side wall to side wall.</summary>
	public float FieldWidth { get; set; } = 50f;
	/// <summary>Given for each kill; empty: nothing.</summary>
	public string KillItem { get; set; } = "Large Medkit";
	/// <summary>Mods: Holo sight, Laser Sight, Silencer, Flashlight Mod.</summary>
	public List<CtfStreak> Streaks { get; set; } = new List<CtfStreak> { new CtfStreak { Kills = 5, Mod = "Holo sight" }, new CtfStreak { Kills = 7, Mod = "Laser Sight" } };
	/// <summary>Players in the match for the winners to get the prize (no prize for two friends in a loop).</summary>
	public int PrizePlayers { get; set; } = 4;
	/// <summary>Minutes before a player gets the prize again.</summary>
	public int PrizeMinutes { get; set; } = 60;
	/// <summary>Given to each winner, in their own inventory. Item names as in the admin menu.</summary>
	public List<CtfItem> Prize { get; set; } = new List<CtfItem>
	{
		new CtfItem { Item = "556 Ammo", Amount = 60 }, new CtfItem { Item = "Large Medkit", Amount = 2 },
	};
	/// <summary>Everyone's kit. A gun comes loaded; the first items take the belt.</summary>
	public List<CtfItem> Kit { get; set; } = new List<CtfItem>
	{
		new CtfItem { Item = "MP5A4" }, new CtfItem { Item = "P250" }, new CtfItem { Item = "Large Medkit", Amount = 3 }, new CtfItem { Item = "F1 Grenade" },
		new CtfItem { Item = "ctf_smoke", Amount = 2 }, new CtfItem { Item = "9mm Ammo", Amount = 250 }, new CtfItem { Item = "Leather Helmet" }, new CtfItem { Item = "Leather Vest" },
		new CtfItem { Item = "Leather Pants" }, new CtfItem { Item = "Leather Boots" },
	};
}

/// <summary>What a player had, kept here before the game did it (PluginRoom.Add, aside).</summary>
public class CtfKept
{
	public List<WorldSave.SlotData> Inventory { get; set; } = new List<WorldSave.SlotData>();
	public long Wipe { get; set; }
	/// <summary>Already given back, when that version stopped, to this body (its object's id).</summary>
	public string Given { get; set; } = "";
}

public class CtfData
{
	public bool RedPlaced { get; set; }
	public Vector3 Red { get; set; }
	public bool BluePlaced { get; set; }
	public Vector3 Blue { get; set; }
	/// <summary>SteamID → what an older version of this plugin still owes them.</summary>
	public Dictionary<string, CtfKept> Kept { get; set; } = new Dictionary<string, CtfKept>();
	public Dictionary<string, int> Captures { get; set; } = new Dictionary<string, int>();
	/// <summary>SteamID → a prize to give when they are home, with the world's last wipe then: nothing goes through a wipe.</summary>
	public Dictionary<string, long> Owed { get; set; } = new Dictionary<string, long>();
	/// <summary>SteamID → Unix second of their last prize.</summary>
	public Dictionary<string, long> Paid { get; set; } = new Dictionary<string, long>();
	public Dictionary<string, int> Wins { get; set; } = new Dictionary<string, int>();
	public Dictionary<string, string> Names { get; set; } = new Dictionary<string, string>();
}

/// <summary>A player or a bot of the match.</summary>
public class CtfPlayer
{
	/// <summary>Null for a bot.</summary>
	public RustPlayer P { get; set; }
	/// <summary>A bot's name, "" for a player.</summary>
	public string Bot { get; set; } = "";
	/// <summary>Null while the bot is dead.</summary>
	public HostileBot Body { get; set; }
	/// <summary>RealTime the bot comes back.</summary>
	public float BackAt { get; set; }
	public string Team { get; set; } = "";
	public int Kills { get; set; }
	/// <summary>Kills since their last death.</summary>
	public int Streak { get; set; }
	public int Captures { get; set; }
	public float SafeUntil { get; set; }
	/// <summary>RealTime a killed player is armed again.</summary>
	public float ArmedAt { get; set; }
	/// <summary>Seconds in a row seen outside the field.</summary>
	public int Outside { get; set; }
	/// <summary>The barricade they placed, null: none.</summary>
	public GameObject Built { get; set; }
}

public class CtfFlag
{
	public string Team { get; set; } = "";
	/// <summary>The team of the room, with its score.</summary>
	public PluginTeam Side { get; set; }
	public Vector3 Home { get; set; }
	public Vector3 At { get; set; }
	public GameObject Prop { get; set; }
	/// <summary>SteamID of who carries it, or the name of the bot.</summary>
	public string Carrier { get; set; } = "";
	/// <summary>On the ground away from home: when it goes back (RealTime); 0 otherwise.</summary>
	public float BackAt { get; set; }
}

public class CtfField
{
	public string Kind { get; set; } = "";
	public Vector3 Red { get; set; }
	public Vector3 Blue { get; set; }
}

public class CtfMatch
{
	/// <summary>What its creator chose: the time of day (SkyFields), and all of it again for the next one; null: started by an admin's command.</summary>
	public Dictionary<string, string> Options { get; set; }
	/// <summary>The match this one follows, "": none. Its players find each other here.</summary>
	public string Follows { get; set; } = "";
	public string Id { get; set; } = "";
	/// <summary>Null until the match starts.</summary>
	public PluginRoom Room { get; set; }
	/// <summary>"wait" (for players), "ready" (frozen at the bases), "play" or "over".</summary>
	public string State { get; set; } = "wait";
	/// <summary>On invitation: no prize, nothing for the best players, nothing said to the others.</summary>
	public bool Private { get; set; }
	/// <summary>An evening of Party plays it: they are all there.</summary>
	public bool Together { get; set; }
	/// <summary>"Random" until it starts; Vote: those who wait choose.</summary>
	public string Place { get; set; } = "Random";
	public PlaceVote Vote { get; set; }
	public int CapturesToWin { get; set; }
	public float Minutes { get; set; }
	/// <summary>SteamIDs of who waits for the start.</summary>
	public List<string> Queue { get; set; } = new List<string>();
	public Dictionary<string, CtfPlayer> In { get; set; } = new Dictionary<string, CtfPlayer>();
	/// <summary>Bots join until there are this many fighters.</summary>
	public int Fill { get; set; }
	/// <summary>The bots, by name.</summary>
	public Dictionary<string, CtfPlayer> Bots { get; set; } = new Dictionary<string, CtfPlayer>();
	/// <summary>SteamID → their team, also once they left: who comes back does not change side.</summary>
	public Dictionary<string, string> Sides { get; set; } = new Dictionary<string, string>();
	public CtfFlag Red { get; set; } = new CtfFlag { Team = "Red" };
	public CtfFlag Blue { get; set; } = new CtfFlag { Team = "Blue" };
	public PluginZone Field { get; set; }
	/// <summary>The places of a MapMaker map, empty: not one of them.</summary>
	public List<PluginMapThing> Map { get; set; } = new List<PluginMapThing>();
	/// <summary>Started by an admin alone: not won by lack of enemies.</summary>
	public bool Practice { get; set; }
	/// <summary>Most players seen in this match, without the bots.</summary>
	public int Most { get; set; }
	public float StartsAt { get; set; }
	public float EndsAt { get; set; }
	/// <summary>Told that one minute is left.</summary>
	public bool Warned { get; set; }
	/// <summary>A draw at the end of the time: the next capture wins.</summary>
	public bool Sudden { get; set; }
}

public class CaptureTheFlag : RustPlugin
{
	const string Accent = "#ccff00";
	const string Barricade = "Wood Barricade";
	const string FlagModel = "models/plugins/flag.vmdl";
	const string BarricadeModel = "models/legacy/barricade_fence_deployable/barricade_fence_deployable.vmdl";
	const string Chest = "models/legacy/woodboxlarge/woodboxlarge.vmdl";
	/// <summary>Meters from a flag to the wall behind it: they come back up to 8 m around it.</summary>
	const float BehindFlag = 12f;
	const float SuddenSeconds = 120f;
	const string ServerBases = "Server bases";
	/// <summary>Ground picked by the match itself, different each time.</summary>
	const string Anywhere = "Anywhere";

	public override string Description => "Red against Blue: steal the enemy flag and bring it home, your own things wait for you. /ctf";

	/// <summary>Good ground of the island: what it is, then the two bases.</summary>
	readonly List<CtfField> _fields = new List<CtfField>
	{
		new CtfField { Kind = "Hill", Red = new Vector3( 1443f, -17778f, 6029f ), Blue = new Vector3( -1672f, -20786f, 6147f ) },
		new CtfField { Kind = "Hill", Red = new Vector3( 48010f, 1202f, 5057f ), Blue = new Vector3( 44462f, 3686f, 5049f ) },
		new CtfField { Kind = "Valley", Red = new Vector3( -26336f, -18792f, 8416f ), Blue = new Vector3( -22663f, -21087f, 8527f ) },
		new CtfField { Kind = "Valley", Red = new Vector3( -8786f, 46433f, 7449f ), Blue = new Vector3( -4962f, 48466f, 7431f ) },
		new CtfField { Kind = "Boulders", Red = new Vector3( -16894f, -40351f, 6717f ), Blue = new Vector3( -21201f, -40804f, 6632f ) },
		new CtfField { Kind = "Boulders", Red = new Vector3( -60886f, -72962f, 6937f ), Blue = new Vector3( -58656f, -69250f, 7034f ) },
		new CtfField { Kind = "Boulders", Red = new Vector3( 46845f, -28410f, 4893f ), Blue = new Vector3( 48255f, -24315f, 4944f ) },
		new CtfField { Kind = "Open field", Red = new Vector3( 24569f, 57445f, 5301f ), Blue = new Vector3( 27577f, 54330f, 5286f ) },
		new CtfField { Kind = "Open field", Red = new Vector3( -44066f, 55275f, 9611f ), Blue = new Vector3( -42305f, 51319f, 9621f ) },
		new CtfField { Kind = "Pine woods", Red = new Vector3( -4337f, -72361f, 2971f ), Blue = new Vector3( -8602f, -71609f, 2998f ) },
	};

	/// <summary>What stands between the barricades. Large chests come twice as often.</summary>
	readonly List<string> _cover = new List<string>
	{
		Chest, "models/legacy/woodbox/woodbox.vmdl", "models/legacy/wood_shelter/wood_shelter.vmdl", Chest, "models/legacy/furnace/furnace.vmdl",
		"models/legacy/workbench/workbench.vmdl", "models/legacy/barrelred/barrelred.vmdl", "models/legacy/spool_a1_01/spool_a1_01.vmdl", "models/legacy/repairbench/repairbench.vmdl",
		"models/legacy/tirestack1/tirestack1.vmdl",
	};

	CtfConfig _config;
	CtfData _data;
	readonly List<CtfMatch> _matches = new List<CtfMatch>();
	int _lastId;
	/// <summary>SteamID → the card that player sees: sent again only when it changes.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>RealTime of the last call for players.</summary>
	float _saidAt = -1000f;
	int _ticks;
	/// <summary>SteamID → the last public match they played to its end.</summary>
	readonly Dictionary<string, CtfMatch> _played = new Dictionary<string, CtfMatch>();
	readonly List<string> _names = new List<string> { "Bones", "Rusty", "Viper", "Gravel", "Moose", "Ghost", "Dagger", "Tank", "Pixel", "Scrap", "Wolf", "Nails" };

	public override string TileNote( RustPlayer player )
	{
		var playing = 0;
		var waiting = 0;
		foreach ( var m in _matches )
		{
			playing += m.In.Count;
			waiting += m.Queue.Count;
		}
		return playing > 0 ? $"{playing} playing" : waiting > 0 ? $"{waiting} waiting" : "";
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<CtfConfig>();
		DefineItem( new PluginItem { Id = "ctf_vest", Base = "Leather Vest", Title = "Blue Vest", Dye = "#252e3a" } );   // the average color of the other piece
		DefineItem( new PluginItem { Id = "ctf_pants", Base = "Leather Pants", Title = "Red Pants", Dye = "#4f2925" } );
		DefineItem( new PluginItem { Id = "ctf_smoke", Base = "Supply Signal", Title = "Smoke Grenade", Description = "A thick smoke for 20 seconds. Bots do not see through it, unless you shoot at them.",
			Tint = "#c8ccd0", Stats = new Dictionary<string, float> { { "SmokeRadius", 5f }, { "FuseTime", 1.5f }, { "MaxStack", 5f } } } );
		_data = LoadData<CtfData>();
		AddCommand( "ctf", OnCommand, "Capture the flag", false, "join | leave | top" );
		AddTile( new PluginTile { Label = "Capture the Flag", Command = "/ctf", Icon = "flag", Category = "Play", Description = "Two teams, two flags" } );
		List();
		foreach ( var p in Players.ToList() )
		{
			GiveOld( p );
			PayOwed( p );
		}
		Every( 0.25f, Tick );   // walking into a flag: a second would miss a runner
	}

	string ColorOf( string team ) => team == "Red" ? "#ff5040" : team == "Blue" ? "#40a0ff" : Accent;
	string Short( string name ) => (name.Length > 16 ? name.Substring( 0, 16 ) : name).Replace( "|", " " );
	int Count( Dictionary<string, int> table, string id ) => table.ContainsKey( id ) ? table[id] : 0;
	CtfFlag FlagOf( CtfMatch m, string team ) => team == "Red" ? m.Red : m.Blue;
	bool HasBases() => _data.RedPlaced && _data.BluePlaced;

	/// <summary>The maps built with MapMaker for this game.</summary>
	List<string> Built()
	{
		var names = CallPlugin( "MapMaker", "maps", "ctf" );
		return new List<string>( (names ?? "").Split( '\n', StringSplitOptions.RemoveEmptyEntries ) );
	}

	/// <summary>"together": a party is all there in this match, nobody else to wait for. "start": who opened it does not wait any more.</summary>
	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "mapschanged" ) List();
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
	bool Held( CtfMatch m ) => m.Private && !m.Together && m.StartsAt > RealTime.Now + 5f;

	List<string> Places()
	{
		var list = new List<string>();
		if ( HasBases() ) list.Add( ServerBases );
		foreach ( var field in _fields ) if ( !list.Contains( field.Kind ) ) list.Add( field.Kind );
		foreach ( var map in Built() ) if ( !list.Contains( map ) && map != Anywhere ) list.Add( map );
		list.Add( Anywhere );
		return list;
	}

	/// <summary>The match this player plays in, null: none. Out of the room by something else, they already have their own things: no kit for them.</summary>
	CtfMatch MatchOf( RustPlayer p )
	{
		if ( p == null ) return null;
		foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) && m.Room.Has( p ) ) return m;
		return null;
	}

	/// <summary>The match this player waits for.</summary>
	CtfMatch QueueOf( string id )
	{
		foreach ( var m in _matches ) if ( m.Queue.Contains( id ) ) return m;
		return null;
	}

	/// <summary>The match whose room this player is in, to play or to watch.</summary>
	CtfMatch SeenBy( RustPlayer p )
	{
		var room = RoomOf( p );
		if ( room == null ) return null;
		foreach ( var m in _matches ) if ( m.Room == room ) return m;
		return null;
	}

	/// <summary>Who sees this match: its players, and those who came to watch.</summary>
	List<RustPlayer> Audience( CtfMatch m )
	{
		var all = m.Room.Players;
		foreach ( var p in m.Room.Watchers ) if ( !all.Contains( p ) ) all.Add( p );
		return all;
	}

	/// <summary>The players of a team; Members: with its bots.</summary>
	int Real( CtfMatch m, string team )
	{
		var n = 0;
		foreach ( var f in m.In.Values ) if ( f.Team == team ) n++;
		return n;
	}

	int Members( CtfMatch m, string team )
	{
		var n = Real( m, team );
		foreach ( var f in m.Bots.Values ) if ( f.Team == team ) n++;
		return n;
	}

	/// <summary>Players and bots.</summary>
	List<CtfPlayer> All( CtfMatch m )
	{
		var list = new List<CtfPlayer>( m.In.Values );
		foreach ( var f in m.Bots.Values ) list.Add( f );
		return list;
	}

	/// <summary>By SteamID or bot name, null: not in this match.</summary>
	CtfPlayer Find( CtfMatch m, string id ) => m.In.ContainsKey( id ) ? m.In[id] : m.Bots.ContainsKey( id ) ? m.Bots[id] : null;
	string IdOf( CtfPlayer f ) => f.P != null ? f.P.SteamId : f.Bot;
	string NameOf( CtfPlayer f ) => f.P != null ? f.P.DisplayName : f.Bot;
	bool Alive( CtfPlayer f ) => f.P != null ? !f.P.IsDead : f.Body != null && f.Body.IsValid();
	/// <summary>Only for one who is alive, or a player.</summary>
	GameObject BodyOf( CtfPlayer f ) => f.P != null ? f.P.GameObject : f.Body.GameObject;
	int Needed( CtfMatch m ) => m.Fill > 1 ? 1 : Math.Max( 1, _config.MinPlayers );
	string Other( string team ) => team == "Red" ? "Blue" : "Red";

	// ------------------------------------------------------------------ the Games window

	/// <summary>The server's minutes as the slider shows them.</summary>
	string WholeMinutes() => ((int)Math.Ceiling( _config.MatchMinutes )).ToString();

	/// <summary>Capture the Flag in the Games window, with the server's settings as first choices.</summary>
	void List()
	{
		var fields = new List<PluginMenuField>();
		fields.Add( PlaceField( Places(), ServerBases, true ) );
		fields.Add( new PluginMenuField { Id = "captures", Label = "Captures to win", Type = "slider", Min = 1f, Max = Math.Max( 10f, _config.CapturesToWin ), Value = _config.CapturesToWin.ToString() } );
		fields.Add( new PluginMenuField { Id = "minutes", Label = "Minutes", Type = "slider", Min = 1f, Max = Math.Max( 30f, _config.MatchMinutes ), Value = WholeMinutes() } );
		fields.Add( new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They join until there are this many fighters", Type = "slider", Min = 0, Max = _names.Count, Value = _config.Bots.ToString() } );
		fields.AddRange( SkyFields() );
		ListGame( new PluginGameInfo
		{
			Title = "Capture the Flag", Command = "ctf", Icon = "flag", Color = Accent, Description = "Take the enemy flag, bring it to yours. You lose nothing, and come back where you were.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, Fields = fields, MinPlayers = _config.Bots > 1 ? 1 : Math.Max( 2, _config.MinPlayers ), MaxPlayers = _config.MaxPlayers,
			Pages = new List<PluginTile>
			{
				new PluginTile { Label = "Best players", Icon = "emoji_events", Command = "/ctf top", Description = "And the prize" },
				new PluginTile { Label = "Settings", Icon = "settings", Command = "/ctf settings", AdminOnly = true },
			},
		} );
	}

	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
		{
			var waits = m.Room == null;
			list.Add( new PluginMatch { Id = m.Id, Mode = $"First to {m.CapturesToWin}", Place = m.Vote != null ? "Vote" : waits ? m.Place : $"{m.Place}, {MapCell( m.Red.Home )}",
				State = waits ? $"waiting {m.Queue.Count} / {Needed( m )}" : $"{m.Red.Side.Score} : {m.Blue.Side.Score}" + (m.Bots.Count == 0 ? "" : m.Bots.Count == 1 ? ", 1 bot" : $", {m.Bots.Count} bots"), Players = waits ? m.Queue.Count : m.In.Count, MaxPlayers = _config.MaxPlayers,
				Closed = m.State == "over", Private = m.Private, MayStart = Held( m ) && m.Queue[0] == player.SteamId, Inside = MatchOf( player ) == m || m.Queue.Contains( player.SteamId ), Room = m.Room } );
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
		m.Options = options;
		m.Place = options["place"];
		if ( m.Place == "Vote" ) m.Vote = new PlaceVote( Places() );
		string captures = options["captures"];   // typed words: the script engine wants them for an out argument
		string minutes = options["minutes"];
		string fill = options["bots"];
		int n;
		if ( int.TryParse( captures, out n ) ) m.CapturesToWin = n;
		if ( int.TryParse( fill, out n ) ) m.Fill = n;
		if ( minutes != WholeMinutes() && int.TryParse( minutes, out n ) ) m.Minutes = n;
		_matches.Add( m );
		Join( player, m );
		if ( m.Queue.Count == 0 ) _matches.Remove( m );
	}

	public override void OnMatchLeave( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m != null )
		{
			Leave( m, player );
			Reply( player, "Back with your things." );
			PayOwed( player );
			CheckTeams( m );
		}
		else if ( LeaveQueue( player.SteamId ) )
		{
			Lobby();
			Reply( player, "You left the queue." );
		}
		else Reply( player, "You are not playing." );
	}

	CtfMatch NewMatch()
	{
		_lastId++;
		return new CtfMatch { Id = _lastId.ToString(), Place = HasBases() ? ServerBases : "Random", CapturesToWin = _config.CapturesToWin, Minutes = _config.MatchMinutes, Fill = _config.Bots };
	}

	// ------------------------------------------------------------------ commands

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "join" ) PlayGame( p );
		else if ( what == "leave" ) OnMatchLeave( p );
		else if ( what == "top" ) Top( p );
		else if ( what == "again" ) Again( p );
		else if ( what == "vote" ) Vote( p, cmd.Arg( 1 ) );
		else if ( what == "" || !IsAdmin( p ) ) ShowGames( p );
		else if ( what == "settings" ) Settings( p );
		else if ( what == "red" || what == "blue" ) PlaceBase( p, what );
		else if ( what == "random" )
		{
			_data.RedPlaced = false;
			_data.BluePlaced = false;
			SaveData( _data );
			List();
			Reply( p, "Each match now picks a field." );
		}
		else if ( what == "start" ) StartCommand( p );
		else if ( what == "stop" ) StopCommand( p );
		else ShowGames( p );
	}

	/// <summary>The same match once more: who says yes first opens it, the others join them.</summary>
	void Again( RustPlayer p )
	{
		if ( !_played.ContainsKey( p.SteamId ) || MatchOf( p ) != null || QueueOf( p.SteamId ) != null ) { ShowGames( p ); return; }
		var last = _played[p.SteamId];
		foreach ( var m in _matches ) if ( m.Follows == last.Id && m.State != "over" && m.Queue.Count + m.In.Count < _config.MaxPlayers ) { Join( p, m ); return; }
		if ( _matches.Count >= _config.MaxMatches ) { Reply( p, "Too many matches are running, try again later." ); return; }
		OnMatchCreate( p, last.Options, false );
		var next = QueueOf( p.SteamId );
		if ( next != null ) next.Follows = last.Id;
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
			_matches.Add( m );
		}
		StartMatch( m, true );
	}

	void StopCommand( RustPlayer p )
	{
		var own = SeenBy( p );
		var stopped = false;
		foreach ( var m in _matches.ToList() )
		{
			if ( (own != null && own != m) || (m.State != "play" && m.State != "ready") ) continue;
			End( m, "stop" );
			stopped = true;
		}
		if ( !stopped ) Reply( p, "No match now." );
	}

	void PlaceBase( RustPlayer p, string team )
	{
		var red = team == "red";
		var hasOther = red ? _data.BluePlaced : _data.RedPlaced;
		var meters = Meters( p.WorldPosition, red ? _data.Blue : _data.Red );
		if ( hasOther && (meters < 40 || meters > 300) ) { Reply( p, $"The other base is {meters} m away: it must be 40 to 300 m. /ctf random forgets both." ); return; }
		if ( red ) { _data.Red = p.WorldPosition; _data.RedPlaced = true; }
		else { _data.Blue = p.WorldPosition; _data.BluePlaced = true; }
		SaveData( _data );
		List();
		var name = red ? "Red" : "Blue";
		Reply( p, $"The <color={ColorOf( name )}>{name}</color> base is here." + (hasOther ? " Start with /ctf start." : " Now place the other one.") );
	}

	void Settings( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Capture the Flag settings", Icon = "settings", Color = Accent, Text = "The bases are for the next matches: those running do not change." };
		menu.Buttons.Add( new PluginMenuButton { Label = "Start now", Description = "The match that waits, or a new one", Icon = "play_arrow", Command = "/ctf start" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Stop", Description = "The match you are in or watch, else all of them", Icon = "stop", Command = "/ctf stop" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Red base here", Icon = "flag", Color = ColorOf( "Red" ), Selected = _data.RedPlaced, Command = "/ctf red" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Blue base here", Icon = "flag", Color = ColorOf( "Blue" ), Selected = _data.BluePlaced, Command = "/ctf blue" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Random field", Icon = "casino", Selected = !HasBases(), Command = "/ctf random" } );
		ShowMenu( p, menu );
	}

	void Top( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Best flag runners", Icon = "emoji_events", Color = Accent, Text = _data.Captures.Count == 0 ? "No capture yet." : "Captures, all time." };
		// plain loops: the script engine does not infer LINQ lambdas over KeyValuePair
		var left = new List<string>( _data.Captures.Keys );
		for ( var rank = 1; rank <= 10 && left.Count > 0; rank++ )
		{
			var best = left[0];
			foreach ( var id in left ) if ( _data.Captures[id] > _data.Captures[best] ) best = id;
			left.Remove( best );
			menu.Buttons.Add( new PluginMenuButton { Label = $"{rank}. {(_data.Names.ContainsKey( best ) ? _data.Names[best] : "Unknown")}", Description = $"Matches won: {Count( _data.Wins, best )}",
				Note = _data.Captures[best].ToString(), Icon = rank == 1 ? "emoji_events" : "flag", Color = rank == 1 ? "#ffd200" : "", Selected = best == p.SteamId } );
		}
		foreach ( var prize in _config.Prize ) menu.Buttons.Add( new PluginMenuButton { Group = $"For each winner, from {_config.PrizePlayers} players, once every {_config.PrizeMinutes} minutes", Label = prize.Amount > 1 ? $"{prize.Amount} x {prize.Item}" : prize.Item, Item = prize.Item } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Back", Icon = "arrow_back", Command = "/ctf" } );
		ShowMenu( p, menu );
	}

	// ------------------------------------------------------------------ lobby

	void Join( RustPlayer p, CtfMatch m )
	{
		var why = Refusal( p );
		if ( why != "" ) { Reply( p, why ); return; }
		if ( m.State != "wait" )
		{
			if ( !TakeIn( m, p, m.Sides.ContainsKey( p.SteamId ) ? m.Sides[p.SteamId] : Real( m, "Red" ) <= Real( m, "Blue" ) ? "Red" : "Blue" ) ) return;
			var f = m.In[p.SteamId];
			SendToBase( m, f );
			if ( m.State == "ready" ) SetFrozen( p, true );
			Welcome( p, f.Team, "Take the enemy flag, bring it to yours" );
			FillBots( m );
			if ( Members( m, "Red" ) > 0 && Members( m, "Blue" ) > 0 ) m.Practice = false;
			return;
		}
		m.Queue.Add( p.SteamId );
		Reply( p, "You are in the queue. Go on with what you were doing: the match takes you when it starts." );
		if ( m.Queue.Count == 1 && !m.Private ) Invite( p, m, $"<b>{p.DisplayName}</b> wants to play <color={Accent}>Capture the Flag</color>." );
		Lobby();
		if ( m.Vote != null ) ShowVote( p, m.Vote, "/ctf vote", Accent );
	}

	/// <summary>With a number: their choice. Without: the choices again.</summary>
	void Vote( RustPlayer p, string number )
	{
		var m = QueueOf( p.SteamId );
		if ( m == null || m.Vote == null ) { Reply( p, "No vote now." ); return; }
		var place = m.Vote.Cast( p.SteamId, number );
		if ( place == "" ) { ShowVote( p, m.Vote, "/ctf vote", Accent ); return; }
		Reply( p, $"Your vote: <b>{place}</b>. <b>/ctf vote</b> to change it." );
		if ( OnlyBots( m ) ) m.StartsAt = 0f;   // nobody else to wait for
		Lobby();
	}

	/// <summary>Everyone here has joined and voted: only bots are missing.</summary>
	bool OnlyBots( CtfMatch m ) => m.Fill > 1 && Players.Count() <= m.Queue.Count && (m.Vote == null || m.Vote.AllVoted( m.Queue ));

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
			SetHud( p, "lobby", new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "flag", IconSize = 20, Row = true, Color = Accent,
				Text = Held( m ) ? $"Capture the Flag, private game: {m.Queue.Count} here" : enough ? "Capture the Flag in <b>{time}</b>, " + (m.Queue.Count == 1 ? "1 player" : $"{m.Queue.Count} players") : $"Capture the Flag: {m.Queue.Count} / {Needed( m )} players",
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

	void StartMatch( CtfMatch m, bool forced )
	{
		var ready = new List<RustPlayer>();
		foreach ( var p in Players )
		{
			if ( !m.Queue.Contains( p.SteamId ) ) continue;
			var why = Refusal( p );
			if ( why == "" ) ready.Add( p );
			else Reply( p, $"You left the Capture the Flag queue. {why}" );
		}
		var enough = ready.Count > 0 && (forced || ready.Count >= Needed( m ));
		if ( enough && m.Vote != null )
		{
			m.Place = m.Vote.Winner( m.Queue );
			m.Vote = null;
		}
		m.Queue.Clear();
		m.StartsAt = 0f;
		if ( !enough || !Open( m ) )
		{
			foreach ( var p in ready )
			{
				Reply( p, enough ? "No field was found. An admin can place the bases: /ctf red, /ctf blue." : "Not enough players any more." );
				if ( !enough ) m.Queue.Add( p.SteamId );   // they still wait
			}
			if ( m.Queue.Count == 0 ) _matches.Remove( m );
			Lobby();
			return;
		}
		Lobby();
		m.State = "ready";
		var red = Game.Random.Int( 0, 1 ) == 0;
		foreach ( var p in ready )
		{
			var team = red ? "Red" : "Blue";
			if ( !TakeIn( m, p, team ) ) continue;
			red = !red;
			SendToBase( m, m.In[p.SteamId] );
			SetFrozen( p, true );
			Welcome( p, team, "Take the enemy flag, bring it to yours. Starts in {time}" );
		}
		if ( m.In.Count == 0 ) { Close( m ); return; }
		FillBots( m );
		m.Practice = Members( m, "Red" ) == 0 || Members( m, "Blue" ) == 0;
		m.EndsAt = RealTime.Now + 6f + m.Minutes * 60f;
		After( 6f, () => { if ( m.State == "ready" ) Go( m ); } );
		if ( !m.Private ) Broadcast( $"<color={Accent}><b>Capture the Flag</b></color> started. <b>/ctf join</b> to play." );
	}

	void Welcome( RustPlayer p, string team, string text ) =>
		Notify( p, new PluginNotice { Id = "flag", Style = "banner", Place = "top", Title = $"{team} team", Text = text, Icon = "flag", Color = ColorOf( team ), Seconds = 6f, Sound = "plugin_whistle" } );

	void Go( CtfMatch m )
	{
		m.State = "play";
		foreach ( var f in m.In.Values ) SetFrozen( f.P, false );
		foreach ( var f in m.Bots.Values ) if ( Alive( f ) ) f.Body.HoldFire = false;
	}

	/// <summary>The room, its teams, its wall and the flags. False: no field was found.</summary>
	bool Open( CtfMatch m )
	{
		m.Room = CreateRoom( $"Capture the Flag {m.Id}" );
		if ( m.Room == null ) return false;
		m.Room.SetSky( m.Options );
		m.Room.SetGrass( false );
		m.Room.NoWear = true;
		m.Room.EndlessAmmo = true;
		m.Room.Building = true;   // their own barricade, where CanBuild allows it
		if ( !PickBases( m ) )
		{
			m.Room.Close();
			m.Room = null;
			return false;
		}
		// a rectangle from base to base, with room to come back around each flag
		m.Field = m.Room.AddBoxZone( "field", (m.Red.Home + m.Blue.Home) * 0.5f, Meters( m.Red.Home, m.Blue.Home ) + 2f * BehindFlag, WideOf( m ), 200f, Rotation.LookAt( (m.Blue.Home - m.Red.Home).WithZ( 0f ) ).Yaw() );
		m.Field.Wall = Accent;
		m.Field.WallStyle = "grid";
		m.Field.WallDistance = 30f;
		m.Field.Solid = "both";
		m.Field.NoRadiation = true;
		m.Room.WatchFly = m.Field;
		foreach ( var flag in new CtfFlag[] { m.Red, m.Blue } )
		{
			flag.Side = m.Room.AddTeam( flag.Team, ColorOf( flag.Team ) );
			SetFlag( m, flag, flag.Home, "" );
			// from above and behind the flag, towards the other one
			var way = (FlagOf( m, flag.Team == "Red" ? "Blue" : "Red" ).Home - flag.Home).WithZ( 0f ).Normal;
			m.Room.Cameras.Add( new WatchCamera( flag.Home - way * 300f + Vector3.Up * 350f, 30f, Rotation.LookAt( way ).Yaw() ) );
		}
		if ( m.Map.Count == 0 ) Cover( m );   // a map has its own cover
		return true;
	}

	/// <summary>The width of the field: a base needs 20 m.</summary>
	float Wide() => Math.Max( 20f, _config.FieldWidth );

	/// <summary>A MapMaker map may be wider: as far as its edge.</summary>
	float WideOf( CtfMatch m )
	{
		foreach ( var t in m.Map ) if ( t.Type == "edge" ) return Math.Max( 20f, t.Size * 2f );
		return Wide();
	}

	/// <summary>Cover across the field, each turned its own way: the barricades, 5 m from each other, then what stands between them.</summary>
	void Cover( CtfMatch m )
	{
		var put = new List<Vector3>();
		Scatter( m, put, _config.Barricades, 5, new List<string> { BarricadeModel } );
		Scatter( m, put, _config.Props, 4, _cover );
	}

	/// <summary>That many models, one after the other, far enough from a flag and from what is there.</summary>
	void Scatter( CtfMatch m, List<Vector3> put, int count, int apart, List<string> models )
	{
		var way = (m.Blue.Home - m.Red.Home).WithZ( 0f );
		var side = way.Normal.Cross( Vector3.Up );
		var done = 0;
		for ( var i = 0; i < count * 12 && done < count; i++ )
		{
			var spot = m.Room.FreeSpot( m.Red.Home + way * Game.Random.Float( 0f, 1f ) + side * Game.Random.Float( -0.5f, 0.5f ) * (Wide() - 8f) * 39.37f, 2f );
			if ( spot == null || NearFlag( m, spot.Value ) ) continue;
			var free = true;
			foreach ( var other in put ) if ( Meters( spot.Value, other ) < apart ) free = false;
			if ( !free ) continue;
			put.Add( spot.Value );
			m.Room.SpawnProp( models[done % models.Count], Ground( m, spot.Value ), Game.Random.Float( 0f, 360f ), true );
			done++;
		}
	}

	/// <summary>Where nothing stands and nobody places anything.</summary>
	bool NearFlag( CtfMatch m, Vector3 at )
	{
		var near = _config.NoBuildMeters * 39.37f;
		return (at - m.Red.Home).WithZ( 0f ).Length < near || (at - m.Blue.Home).WithZ( 0f ).Length < near;
	}

	/// <summary>The admins' bases, else two points of a field.</summary>
	bool PickBases( CtfMatch m )
	{
		m.Place = PickPlace( m.Place, Places() );
		if ( m.Place == ServerBases )
		{
			m.Red.Home = Ground( m, _data.Red );
			m.Blue.Home = Ground( m, _data.Blue );
			return true;
		}
		var fields = new List<CtfField>();
		foreach ( var field in _fields ) if ( field.Kind == m.Place ) fields.Add( field );
		if ( fields.Count == 0 && Built().Contains( m.Place ) )
		{
			m.Map = PluginMap.Read( CallPlugin( "MapMaker", "load", m.Place, m.Room.Id.ToString() ) );
			foreach ( var t in m.Map ) if ( t.Type == "flag" ) FlagOf( m, t.Team ).Home = new Vector3( t.X, t.Y, t.Z );
			return true;
		}
		if ( fields.Count > 0 )
		{
			var field = fields[Game.Random.Int( 0, fields.Count - 1 )];
			var swap = Game.Random.Int( 0, 1 ) == 1;
			m.Red.Home = Ground( m, swap ? field.Blue : field.Red );
			m.Blue.Home = Ground( m, swap ? field.Red : field.Blue );
			return true;
		}
		var meters = Math.Clamp( _config.BaseDistance, 40f, 300f );
		for ( var i = 0; i < 60; i++ )
		{
			var a = m.Room.FreeSpot( RustGameManager.FindSpawnPosition( Scene ), 200f );
			if ( a == null ) continue;
			var b = m.Room.FreeSpot( a.Value + Rotation.FromYaw( Game.Random.Float( 0f, 360f ) ).Forward * meters * 39.37f, 10f );
			if ( b == null || Math.Abs( a.Value.z - b.Value.z ) > 25f * 39.37f || !Walkable( m, a.Value, b.Value ) ) continue;
			m.Red.Home = a.Value;
			m.Blue.Home = b.Value;
			return true;
		}
		return false;
	}

	/// <summary>Open ground all the way between two bases, with no cliff: the side walls leave no way round.</summary>
	bool Walkable( CtfMatch m, Vector3 from, Vector3 to )
	{
		var steps = (int)(Meters( from, to ) / 10f);
		var last = from;
		for ( var i = 1; i <= steps; i++ )
		{
			var spot = m.Room.FreeSpot( from + (to - from) * i / steps, 4f );
			if ( spot == null || Math.Abs( spot.Value.z - last.z ) > 6f * 39.37f ) return false;
			last = spot.Value;
		}
		return true;
	}

	/// <summary>The ground under a point, for this room: what was built on the island is not there.</summary>
	Vector3 Ground( CtfMatch m, Vector3 at )
	{
		var hit = RoomTrace.RunIn( Scene.Trace.Ray( at + Vector3.Up * 30f, at + Vector3.Down * 4000f ).WithoutTags( "player", "trigger", "animal", "ragdoll" ), m.Room.Id );
		return hit.Hit ? hit.EndPosition : at;
	}

	/// <summary>Four times a second: the flags. Every second: the queues, the clock, the card.</summary>
	void Tick()
	{
		_ticks++;
		foreach ( var m in _matches.ToList() )
		{
			foreach ( var f in new List<CtfPlayer>( m.In.Values ) )
			{
				if ( m.Room.Has( f.P ) ) continue;
				TakeOut( m, f.P );   // taken out of the room by something else
				CheckTeams( m );
			}
			if ( m.State == "play" ) CheckFlag( m, m.Red );
			if ( m.State == "play" ) CheckFlag( m, m.Blue );
			if ( _ticks % 4 == 0 ) Second( m );
		}
		if ( _ticks % 4 != 0 ) return;
		// who stopped watching
		foreach ( var p in Players )
		{
			if ( !_shown.ContainsKey( p.SteamId ) || SeenBy( p ) != null ) continue;
			RemoveHud( p, "card" );
			_shown.Remove( p.SteamId );
		}
	}

	void Second( CtfMatch m )
	{
		if ( m.State == "wait" && m.StartsAt > 0f && RealTime.Now >= m.StartsAt ) { StartMatch( m, false ); return; }
		if ( m.State == "wait" || m.State == "over" ) return;
		m.Most = Math.Max( m.Most, m.In.Count );
		FillBots( m );
		if ( m.State == "play" ) foreach ( var f in m.Bots.Values ) if ( Alive( f ) ) Lead( m, f );
		var left = m.EndsAt - RealTime.Now;
		if ( left <= 60f && !m.Warned && m.Minutes > 1f )
		{
			m.Warned = true;
			Tell( m, "One minute left", $"{m.Red.Side.Score} : {m.Blue.Side.Score}" + (m.Red.Side.Score == m.Blue.Side.Score ? ", a draw so far" : ""), "", "plugin_alarm" );
		}
		if ( left <= 0f && !m.Sudden && m.State == "play" && m.Red.Side.Score == m.Blue.Side.Score )
		{
			m.Sudden = true;
			m.EndsAt = RealTime.Now + SuddenSeconds;
			Tell( m, "Sudden death", "The next capture wins", "", "plugin_gong" );
		}
		if ( RealTime.Now >= m.EndsAt ) { End( m, m.Red.Side.Score == m.Blue.Side.Score ? "" : m.Red.Side.Score > m.Blue.Side.Score ? "Red" : "Blue" ); return; }
		foreach ( var f in new List<CtfPlayer>( m.In.Values ) )
		{
			// an admin's teleport: back to the match (3 s: a teleport takes a moment to show here)
			f.Outside = f.P.IsDead || m.Field.Contains( f.P.WorldPosition ) ? 0 : f.Outside + 1;
			if ( f.Outside >= 3 ) SendToBase( m, f );
		}
		foreach ( var p in Audience( m ) ) ShowCard( m, p );
	}

	void ShowCard( CtfMatch m, RustPlayer p )
	{
		CtfPlayer f = null;   // null: they watch
		if ( m.In.ContainsKey( p.SteamId ) ) f = m.In[p.SteamId];
		var rows = new List<string> { "Player|K|Flags" };
		foreach ( var team in new string[] { "Red", "Blue" } )
		{
			var left = new List<CtfPlayer>();
			foreach ( var x in All( m ) ) if ( x.Team == team ) left.Add( x );
			for ( var n = 0; n < 5 && left.Count > 0; n++ )
			{
				var best = left[0];
				foreach ( var x in left ) if ( x.Captures * 100 + x.Kills > best.Captures * 100 + best.Kills ) best = x;
				left.Remove( best );
				var name = Short( NameOf( best ) );
				if ( best == f ) name = $"<b>{name}</b>";
				rows.Add( $"<color={ColorOf( team )}>{name}</color>|{best.Kills}|{best.Captures}" );
			}
		}
		var text = $"<size=22><b><color={ColorOf( "Red" )}>{m.Red.Side.Score}</color> : <color={ColorOf( "Blue" )}>{m.Blue.Side.Score}</color></b></size>" + "   {time}" + (m.Sudden ? "  Next capture wins" : "");
		var card = m.Id + text + string.Join( "\n", rows );
		if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == card ) return;
		_shown[p.SteamId] = card;
		SetHud( p, "card", new PluginHudBlock { X = 100, Y = 50, Look = "card", Color = f == null ? Accent : ColorOf( f.Team ), Text = text, Header = true, Rows = rows, Countdown = Math.Max( 1f, m.EndsAt - RealTime.Now ) } );
	}

	/// <summary><paramref name="winner"/>: Red, Blue, "" for a draw or "stop" (an admin).</summary>
	void End( CtfMatch m, string winner )
	{
		m.State = "over";
		var won = winner == "Red" || winner == "Blue";
		var title = won ? $"{winner} wins" : winner == "" ? "Draw" : "An admin stopped the match";
		var score = $"{m.Red.Side.Score} : {m.Blue.Side.Score}";
		foreach ( var f in m.In.Values ) SetFrozen( f.P, false );
		foreach ( var f in m.Bots.Values ) if ( Alive( f ) )
		{
			f.Body.GoTo = f.Body.WorldPosition;
			f.Body.HoldFire = true;
		}
		foreach ( var p in Audience( m ) )
		{
			ShowCard( m, p );   // the last capture
			ClearArrows( p );
			Notify( p, new PluginNotice { Id = "flag", Style = "banner", Place = "top", Title = title, Text = $"{score}, back home in " + "{time}", Icon = "emoji_events",
				Color = won ? ColorOf( winner ) : Accent, Seconds = 8f, Sound = m.In.ContainsKey( p.SteamId ) && m.In[p.SteamId].Team == winner ? "plugin_win" : "plugin_lose" } );
		}
		if ( won && m.Most > 1 && !m.Private ) Broadcast( $"Capture the Flag: <color={ColorOf( winner )}><b>{winner}</b></color> wins {score}." );
		foreach ( var f in m.In.Values )
		{
			if ( f.Team != winner || m.Most < 2 || m.Private || (m.Bots.Count > 0 && Real( m, Other( winner ) ) == 0) ) continue;
			_data.Wins[f.P.SteamId] = Count( _data.Wins, f.P.SteamId ) + 1;
			if ( m.Most >= _config.PrizePlayers ) _data.Owed[f.P.SteamId] = LastWipe();
		}
		SaveData( _data );
		var scores = new Dictionary<string, int>();
		foreach ( var f in m.In.Values ) scores[f.P.SteamId] = f.Team == winner ? 1 : 0;
		MatchOver( m.Id, scores );
		After( 8f, () => { if ( _matches.Contains( m ) ) Finish( m, winner != "stop" ); } );
	}

	/// <param name="again">They are asked for another one; not in a private match: an evening of Party has its own order.</param>
	void Finish( CtfMatch m, bool again )
	{
		foreach ( var f in new List<CtfPlayer>( m.In.Values ) )
		{
			Leave( m, f.P );
			PayOwed( f.P );
			if ( !again || m.Private || m.Options == null ) continue;
			_played[f.P.SteamId] = m;
			Notify( f.P, new PluginNotice { Id = "again", Title = "Capture the Flag", Text = "Play again?", Icon = "flag", Color = Accent, Seconds = 15f, Accept = "/ctf again", AcceptText = "Again", RefuseText = "No" } );
		}
		Close( m );
	}

	/// <summary>The flags, the bots and the wall go with the room; who was watching goes back where they were.</summary>
	void Close( CtfMatch m )
	{
		_matches.Remove( m );
		m.State = "over";
		m.Room.Close();
	}

	/// <summary>Someone left: with nobody in front, the others win.</summary>
	void CheckTeams( CtfMatch m )
	{
		if ( m.In.Count == 0 ) { Close( m ); return; }
		if ( m.State == "over" || m.Practice ) return;
		FillBots( m );
		if ( Members( m, "Red" ) == 0 ) End( m, "Blue" );
		else if ( Members( m, "Blue" ) == 0 ) End( m, "Red" );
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

	/// <summary>Once an hour: friends could leave on purpose, in a loop.</summary>
	void Prize( RustPlayer p )
	{
		if ( _config.Prize.Count == 0 ) return;
		var now = DateTime.UtcNow.Ticks / 10000000L;
		var wait = _data.Paid.ContainsKey( p.SteamId ) ? _data.Paid[p.SteamId] + _config.PrizeMinutes * 60L - now : 0L;
		if ( wait > 0 ) { Reply( p, $"Your next Capture the Flag prize is {wait / 60 + 1} min away." ); return; }
		_data.Paid[p.SteamId] = now;
		SaveData( _data );
		foreach ( var prize in _config.Prize ) Pay( p, prize.Item, prize.Amount );
		Reply( p, "Your prize is in your inventory. What did not fit is in a bag at your feet." );
	}

	/// <summary>In their own inventory; what does not fit falls in a bag at their feet, a second later: they are on their way back.</summary>
	void Pay( RustPlayer p, string item, int amount )
	{
		var left = Give( p, item, amount );
		if ( left > 0 ) After( 1f, () => { if ( p.IsValid() ) Give( SpawnLootBag( p.WorldPosition, "Your prize", "", 600f ), item, left ); } );
	}

	// ------------------------------------------------------------------ flags

	/// <summary>The flag's prop at a point, or on a player's back. Made anew each time: no machine keeps an old holder.</summary>
	void SetFlag( CtfMatch m, CtfFlag flag, Vector3 at, string carrier )
	{
		if ( flag.Prop != null ) RemoveProp( flag.Prop );
		flag.At = at;
		flag.Carrier = carrier;
		flag.BackAt = 0f;
		flag.Prop = m.Room.SpawnProp( FlagModel, at, 0f, false );
		var scale = carrier != "" ? 0.75f : at.Distance( flag.Home ) < 1f ? 1.4f : 1f;   // 2.2 m tall at 1: the base seen from afar
		SetPropLook( flag.Prop, ColorOf( flag.Team ), scale );
		SetPropText( flag.Prop, $"{flag.Team} flag", ColorOf( flag.Team ), 30f, 2.2f * scale + 0.3f, 120f );
		SetLight( flag.Prop, ColorOf( flag.Team ), 10f );
		if ( carrier != "" ) Carry( flag.Prop, Find( m, carrier ) );
	}

	void Carry( GameObject prop, CtfPlayer by )
	{
		var offset = new Vector3( -5f, 0f, -40f );   // the foot of the pole behind the thighs, the cloth over the head
		if ( by.P != null ) AttachProp( prop, by.P, "back", offset );
		else AttachProp( prop, by.Body, "back", offset );
	}

	void CheckFlag( CtfMatch m, CtfFlag flag )
	{
		if ( flag.Carrier != "" )
		{
			// at their own base
			var carrier = Find( m, flag.Carrier );
			var own = FlagOf( m, carrier.Team );
			if ( !Alive( carrier ) || BodyOf( carrier ).WorldPosition.Distance( own.Home ) >= 120f ) return;
			if ( own == flag ) GoHome( m, flag, NameOf( carrier ) );
			else if ( own.Carrier == "" && own.BackAt == 0f ) Captured( m, flag, carrier );
			else if ( _ticks % 8 == 0 && carrier.P != null )
				Notify( carrier.P, new PluginNotice { Id = "wait", Text = "Your own flag must be home to score", Icon = "flag", Color = ColorOf( carrier.Team ), Seconds = 2.5f, Animation = "none" } );
			return;
		}
		if ( flag.BackAt > 0f && RealTime.Now >= flag.BackAt ) { GoHome( m, flag, "" ); return; }
		CtfPlayer near = null;
		foreach ( var f in All( m ) )
			if ( Alive( f ) && (f.P == null || !f.P.Ghost) && BodyOf( f ).WorldPosition.Distance( flag.At ) < 80f && (f.Team != flag.Team || flag.BackAt > 0f) && FlagOf( m, Other( flag.Team ) ).Carrier != IdOf( f ) ) near = f;   // one flag each
		if ( near == null ) return;
		var back = near.Team == flag.Team;
		if ( back && flag.At.Distance( flag.Home ) < 120f ) { GoHome( m, flag, NameOf( near ) ); return; }   // it fell at its own base
		SetFlag( m, flag, BodyOf( near ).WorldPosition, IdOf( near ) );
		if ( back )
		{
			Tell( m, $"{flag.Team} flag picked up", $"{NameOf( near )} brings it home", flag.Team, "plugin_level", flag.Team, $"{NameOf( near )} brings it home: protect them", $"Kill {NameOf( near )} before it is home", near );
			ShowFlags( m );
			return;
		}
		Tell( m, $"{flag.Team} flag taken", $"by {NameOf( near )}", near.Team, "plugin_alarm", flag.Team, $"Kill {NameOf( near )} to get your flag back", NameOf( near ) + " has it: protect them", near );
		ShowFlags( m );
	}

	void GoHome( CtfMatch m, CtfFlag flag, string by )
	{
		SetFlag( m, flag, flag.Home, "" );
		Tell( m, $"{flag.Team} flag is back", by == "" ? "" : $"{by} returned it", flag.Team, "plugin_level" );
		ShowFlags( m );
	}

	void Captured( CtfMatch m, CtfFlag flag, CtfPlayer f )
	{
		f.Captures++;
		var side = FlagOf( m, f.Team ).Side;
		side.Score++;
		// alone against nobody or bots is practice, a private match is between friends
		if ( f.P != null && Real( m, flag.Team ) > 0 && !m.Private )
		{
			_data.Captures[f.P.SteamId] = Count( _data.Captures, f.P.SteamId ) + 1;
			SaveData( _data );
		}
		SetFlag( m, flag, flag.Home, "" );
		Tell( m, $"{f.Team} scores", $"{NameOf( f )} captured the flag, {m.Red.Side.Score} : {m.Blue.Side.Score}", f.Team, "plugin_streak_2" );
		ShowFlags( m );
		if ( m.Sudden || side.Score >= m.CapturesToWin ) End( m, f.Team );
	}

	/// <summary>The carrier died, left or was moved: the flag lies there.</summary>
	void DropFlagOf( CtfMatch m, string id, Vector3 at )
	{
		foreach ( var flag in new CtfFlag[] { m.Red, m.Blue } )
		{
			if ( flag.Carrier != id ) continue;
			SetFlag( m, flag, Ground( m, at ), "" );
			flag.BackAt = RealTime.Now + _config.FlagSeconds;
			var seconds = (int)_config.FlagSeconds;
			Tell( m, $"{flag.Team} flag dropped", $"Back home in {seconds} seconds", flag.Team, "plugin_lose", flag.Team, "Pick it up and carry it home", $"Pick it up, {seconds} seconds left" );
			ShowFlags( m );
		}
	}

	/// <param name="owner">The team whose flag it is: they read what to do about it (<paramref name="defend"/>), the others <paramref name="attack"/>, who
	/// watches <paramref name="text"/>.</param>
	/// <param name="carrier">Who just took it: told where to bring it.</param>
	void Tell( CtfMatch m, string title, string text, string team, string sound, string owner = "", string defend = "", string attack = "", CtfPlayer carrier = null )
	{
		if ( m.State != "play" ) return;
		foreach ( var p in Audience( m ) )
		{
			var f = owner != "" && m.In.ContainsKey( p.SteamId ) ? m.In[p.SteamId] : null;   // null: the same words for all
			var mine = f != null && f == carrier;
			Notify( p, new PluginNotice { Id = "flag", Style = "banner", Place = "top", Title = mine ? "You have the flag" : title, Text = mine ? (f.Team == owner ? "Carry it back to your base" : "Bring it to your own flag") : f == null ? text : f.Team == owner ? defend : attack, Icon = "flag", Color = ColorOf( team ), Seconds = 4f, Sound = sound } );
		}
	}

	/// <summary>Where the flags are, for everyone: a marker on one that lies, a compass icon on its carrier. No outline on them (Charles, 16/12).</summary>
	void ShowFlags( CtfMatch m )
	{
		foreach ( var f in m.In.Values ) SetCompass( f.P, true );
		foreach ( var f in m.In.Values )
			foreach ( var flag in new CtfFlag[] { m.Red, m.Blue } )
			{
				if ( flag.Carrier == "" )
				{
					RemoveMapIcon( f.P, flag.Team );
					SetMarker( f.P, flag.Team, flag.At + Vector3.Up * (flag.BackAt > 0f ? 115f : 150f), flag.Team != f.Team ? "Flag" : flag.BackAt == 0f && FlagOf( m, Other( f.Team ) ).Carrier == f.P.SteamId ? "Score here" : "Your flag", "flag", ColorOf( flag.Team ), flag.Team != f.Team );   // theirs only in plain sight, it hid the enemies (07/12); the compass has it
					continue;
				}
				if ( flag.Carrier == f.P.SteamId && flag.Team == f.Team ) SetMarker( f.P, flag.Team, flag.Home + Vector3.Up * 150f, "Bring it here", "flag", ColorOf( flag.Team ), false );
				else RemoveMarker( f.P, flag.Team );
				if ( flag.Carrier == f.P.SteamId ) continue;
				var carrier = BodyOf( Find( m, flag.Carrier ) );
				SetMapIcon( f.P, flag.Team, carrier, new PluginMapIcon { Icon = "flag", Color = ColorOf( flag.Team ), Label = $"{flag.Team} flag", OnCompass = true } );
			}
	}

	// ------------------------------------------------------------------ bots

	/// <summary>Bots join the smaller team or leave the larger one until there are enough fighters; dead ones come back.</summary>
	void FillBots( CtfMatch m )
	{
		if ( m.State != "ready" && m.State != "play" ) return;
		var left = _config.MaxBots;
		foreach ( var other in _matches ) if ( other != m ) left -= other.Bots.Count;
		var wanted = Math.Max( 0, Math.Min( left, Math.Min( m.Fill - m.In.Count, _names.Count ) ) );
		while ( m.Bots.Count > wanted )
		{
			CtfPlayer leaver = null;
			foreach ( var f in m.Bots.Values ) if ( leaver == null || Members( m, f.Team ) > Members( m, leaver.Team ) ) leaver = f;
			if ( Alive( leaver ) )
			{
				DropFlagOf( m, leaver.Bot, leaver.Body.WorldPosition );
				RemoveBot( leaver.Body );
			}
			m.Bots.Remove( leaver.Bot );
		}
		foreach ( var name in _names )
		{
			if ( m.Bots.Count >= wanted ) break;
			if ( !m.Bots.ContainsKey( name ) ) m.Bots[name] = new CtfPlayer { Bot = name, Team = Members( m, "Red" ) <= Members( m, "Blue" ) ? "Red" : "Blue" };
		}
		foreach ( var f in new List<CtfPlayer>( m.Bots.Values ) )
		{
			if ( Alive( f ) || RealTime.Now < f.BackAt ) continue;
			DropFlagOf( m, f.Bot, m.Red.Home );   // only if something took its body away without a kill
			SpawnBody( m, f );
		}
	}

	void SpawnBody( CtfMatch m, CtfPlayer f )
	{
		var kit = new Dictionary<string, int>();
		var armed = false;
		foreach ( var item in _config.Kit )
		{
			var def = ItemDatabase.Find( item.Item );
			var gun = def != null && def.IsFirearm;
			if ( gun && armed ) continue;   // with two it would always hold the pistol
			armed = armed || gun;
			kit[Worn( item.Item, f.Team )] = item.Amount;
		}
		DefineBot( new PluginBot { Name = f.Bot, Behavior = "fighter", Kit = kit, Range = m.Field.Length, Accuracy = _config.BotAccuracy, Team = f.Team } );
		f.Body = m.Room.SpawnBot( f.Bot, BaseSpot( m, f.Team ), Rotation.LookAt( FlagOf( m, Other( f.Team ) ).Home - FlagOf( m, f.Team ).Home ).Yaw() );
		if ( f.Body == null ) return;
		f.Body.Home = (m.Red.Home + m.Blue.Home) * 0.5f;
		f.Body.Field = m.Field;
		f.Body.HoldFire = m.State == "ready";
		f.Body.GoTo = f.Body.WorldPosition;
		f.SafeUntil = RealTime.Now + 3f;
		FlagOf( m, f.Team ).Side.Add( f.Body );
	}

	/// <summary>Where a bot goes, each second: home with a flag, after its own one when it is not home, else one in three defends and the
	/// others attack. It fights who it sees on the way, but not with the flag on its back or a few steps from it.</summary>
	void Lead( CtfMatch m, CtfPlayer f )
	{
		var own = FlagOf( m, f.Team );
		var enemy = FlagOf( m, Other( f.Team ) );
		var at = f.Body.WorldPosition;
		var defends = _names.IndexOf( f.Bot ) % 6 > 3;
		f.Body.Rush = false;
		if ( own.Carrier == f.Bot )
		{
			f.Body.GoTo = own.Home;
			f.Body.Rush = true;
		}
		else if ( enemy.Carrier == f.Bot )
		{
			f.Body.GoTo = own.Home;
			f.Body.Rush = at.Distance( own.Home ) > 400f;   // it waits there for its own flag
		}
		else if ( Has( m, own, Other( f.Team ) ) ) Follow( m, f, own );
		else if ( own.BackAt > 0f ) Grab( f, own );
		else if ( Has( m, enemy, f.Team ) || defends )
		{
			// around the flag, not on it
			if ( f.Body.GoTo == null || f.Body.GoTo.Value.Distance( own.Home ) > 500f || Game.Random.Int( 0, 8 ) == 0 ) f.Body.GoTo = BaseSpot( m, f.Team );
		}
		else if ( enemy.Carrier != "" ) Follow( m, f, enemy );
		else Grab( f, enemy );
	}

	/// <summary>Somebody of that team carries it.</summary>
	bool Has( CtfMatch m, CtfFlag flag, string team ) => flag.Carrier != "" && Find( m, flag.Carrier ).Team == team;

	/// <summary>After an enemy with a flag; never a teammate: three bots around one hold it still.</summary>
	void Follow( CtfMatch m, CtfPlayer f, CtfFlag flag )
	{
		var carrier = Find( m, flag.Carrier );
		if ( Alive( carrier ) ) f.Body.GoTo = BodyOf( carrier ).WorldPosition;
	}

	void Grab( CtfPlayer f, CtfFlag flag )
	{
		f.Body.GoTo = flag.At;
		f.Body.Rush = f.Body.WorldPosition.Distance( flag.At ) < 1000f;
	}

	/// <summary>The fighter behind an attack, null: nobody of this match.</summary>
	CtfPlayer FighterOf( CtfMatch m, GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		var bot = attacker.Components.GetInAncestorsOrSelf<HostileBot>();
		if ( bot != null ) return MatchOf( bot ) == m ? m.Bots[bot.PluginName] : null;
		var player = PlayerOf( attacker );
		return MatchOf( player ) == m ? m.In[player.SteamId] : null;
	}

	CtfMatch MatchOf( HostileBot bot )
	{
		foreach ( var m in _matches ) if ( bot.PluginName != null && m.Bots.ContainsKey( bot.PluginName ) && m.Bots[bot.PluginName].Body == bot ) return m;
		return null;
	}

	public override bool? CanBotTarget( HostileBot bot, RustPlayer player )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		return m.State == "play" && MatchOf( player ) == m && m.In[player.SteamId].Team != bot.Team && RealTime.Now >= m.In[player.SteamId].SafeUntil;
	}

	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		var by = FighterOf( m, info.Attacker );
		return m.State == "play" && by != null && by.Team != bot.Team && RealTime.Now >= m.Bots[bot.PluginName].SafeUntil;
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return;
		bot.Inventory.Clear();   // no bag
		var f = m.Bots[bot.PluginName];
		f.Body = null;
		f.BackAt = RealTime.Now + _config.RespawnSeconds;
		DropFlagOf( m, f.Bot, bot.WorldPosition );
		Feed( m, f, info );
	}

	/// <summary>The kill feed, and the kill of who did it.</summary>
	void Feed( CtfMatch m, CtfPlayer victim, RustLegacy.DamageInfo info )
	{
		var k = FighterOf( m, info.Attacker );
		if ( k == null || k == victim ) return;
		k.Kills++;
		if ( k.P != null && !k.P.IsDead && !k.P.Ghost ) Reward( k );
		var icon = ItemImage( info.Weapon, true );
		foreach ( var p in Audience( m ) )
			Notify( p, new PluginNotice { Style = "kill", Title = NameOf( k ), Icon = icon == "" ? "close" : icon, Text = NameOf( victim ), Color = ColorOf( k.Team ), TextCss = $"color: {ColorOf( victim.Team )};", Seconds = 5f } );
	}

	/// <summary>A kill: a medkit, and the attachment of their streak.</summary>
	void Reward( CtfPlayer f )
	{
		f.Streak++;
		if ( _config.KillItem != "" ) Give( f.P, _config.KillItem, 1 );
		foreach ( var streak in _config.Streaks )
			if ( streak.Kills == f.Streak && FitMod( f.P, streak.Mod ) )
				Notify( f.P, new PluginNotice { Id = "streak", Title = $"{f.Streak} kills in a row", Text = $"{streak.Mod}, until you die", Icon = "center_focus_strong", Color = ColorOf( f.Team ), Seconds = 5f, Sound = "plugin_streak_1" } );
	}

	// ------------------------------------------------------------------ in and out

	/// <summary>Calls for players, once a minute at most: joining and leaving in a loop must not fill the chat.</summary>
	void Invite( RustPlayer by, CtfMatch m, string text )
	{
		if ( RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		Broadcast( $"{text} <b>/ctf join</b> to play." );
		foreach ( var p in Players )
			if ( p != by && !p.IsDead && Playing( p ) == "" && RoomOf( p ) == null ) Notify( p, new PluginNotice { Id = "invite", Title = "Capture the Flag", Text = text, Icon = "flag", Color = Accent, Seconds = 12f, Accept = $"/games join ctf {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
	}

	/// <summary>Why this player cannot come in now; "" when they can.</summary>
	string Refusal( RustPlayer p )
	{
		var why = CannotPlay( p );
		if ( why != "" ) return why;
		var blocked = CallPlugin( "RaidBlock", "blocked", p.SteamId );
		return blocked == null || blocked == "" || blocked == "0" ? "" : "Not during a raid.";
	}

	/// <summary>Into the room. False: they stay out.</summary>
	bool TakeIn( CtfMatch m, RustPlayer p, string team )
	{
		if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); return false; }   // the game keeps their things and gives them back
		CloseMenu( p );
		_data.Names[p.SteamId] = p.DisplayName;
		SaveData( _data );
		m.In[p.SteamId] = new CtfPlayer { P = p, Team = team };
		m.Sides[p.SteamId] = team;
		FlagOf( m, team ).Side.Add( p );
		Equip( m, p );
		ShowFlags( m );
		return true;
	}

	void Equip( CtfMatch m, RustPlayer p )
	{
		p.Inventory.Clear();
		foreach ( var item in _config.Kit )
		{
			var gun = ItemDatabase.Find( item.Item );
			if ( gun != null && gun.IsFirearm && !gun.IsBow && gun.ClipSize > 0 ) p.Inventory.Give( gun, 1, gun.ClipSize );
			else Give( p, Worn( item.Item, m.In[p.SteamId].Team ), item.Amount );
		}
		if ( _config.OwnBarricades > 0 ) Give( p, Barricade, _config.OwnBarricades );
		HoldSlot( p, 1 );
	}

	/// <summary>Blue in denim from head to foot, red all in red: the leather of the kit is dyed.</summary>
	static string Worn( string item, string team ) => team == "Blue" && item == "Leather Vest" ? "ctf_vest" : team == "Red" && item == "Leather Pants" ? "ctf_pants" : item;

	Vector3 BaseSpot( CtfMatch m, string team )
	{
		var placed = new List<Vector3>();
		foreach ( var t in m.Map ) if ( t.Type == "spawn" && t.Team == team ) placed.Add( new Vector3( t.X, t.Y, t.Z ) );
		if ( placed.Count > 0 ) return placed[Game.Random.Int( 0, placed.Count - 1 )] + Vector3.Up * 10f;
		var home = FlagOf( m, team ).Home;
		var spot = m.Room.FreeSpot( home, 8f );
		return (spot == null ? home : spot.Value) + Vector3.Up * 10f;
	}

	void SendToBase( CtfMatch m, CtfPlayer f )
	{
		f.Outside = 0;
		f.SafeUntil = RealTime.Now + 3f;
		DropFlagOf( m, f.P.SteamId, f.P.WorldPosition );
		f.P.Teleport( BaseSpot( m, f.Team ) );
		LookAt( f.P, FlagOf( m, f.Team == "Red" ? "Blue" : "Red" ).Home + Vector3.Up * 60f );
	}

	/// <summary>Out of the room, which puts them back where they were, with their own things.</summary>
	void Leave( CtfMatch m, RustPlayer p )
	{
		TakeOut( m, p );   // first: the room respawns the dead, who must not get the hooks of a player here
		m.Room.Remove( p );
	}

	long LastWipe()
	{
		foreach ( var save in Scene.GetAllComponents<WorldSave>() ) return save.LastWipe;
		return 0;
	}

	/// <summary>They left the server from a match of an older version, which kept their things.</summary>
	void GiveOld( RustPlayer p )
	{
		if ( !_data.Kept.ContainsKey( p.SteamId ) ) return;
		var old = _data.Kept[p.SteamId];
		_data.Kept.Remove( p.SteamId );
		SaveData( _data );
		if ( (old.Wipe != 0 && old.Wipe != LastWipe()) || old.Given == p.GameObject.Id.ToString() ) return;
		if ( p.IsDead ) Respawn( p );
		RestoreInventory( p, old.Inventory );
		Reply( p, "Your things from before the match are back." );
	}

	/// <summary>No more part of the match: the flag they carry falls, their HUD goes.</summary>
	void TakeOut( CtfMatch m, RustPlayer p )
	{
		DropFlagOf( m, p.SteamId, p.WorldPosition );
		m.In.Remove( p.SteamId );
		SetFrozen( p, false );
		SetGhost( p, false );
		RemoveHud( p, "ghost" );
		RemoveHud( p, "card" );
		SetCompass( p, null );
		_shown.Remove( p.SteamId );
		foreach ( var team in new string[] { "Red", "Blue" } )
		{
			RemoveMarker( p, team );
			RemoveMapIcon( p, team );
		}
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
			CheckTeams( m );
		}
	}

	/// <summary>No /home or /tpa out of the match.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "ctf" && !IsAdmin( player ) ? "Leave the match first: /ctf leave" : null;

	RustPlayer PlayerOf( GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		return attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
	}

	/// <summary>Only the other team hurts a player, whatever rl_pvp says; nobody does before the start, after the end or just after a respawn.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		var v = m.In[victim.SteamId];
		if ( m.State != "play" || RealTime.Now < v.SafeUntil ) return false;
		if ( info.Attacker == null || PlayerOf( info.Attacker ) == victim ) return null;
		var by = FighterOf( m, info.Attacker );
		return by != null && by.Team != v.Team;
	}

	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		DropFlagOf( m, player.SteamId, player.WorldPosition );
		m.In[player.SteamId].Streak = 0;
		Feed( m, m.In[player.SteamId], info );
		m.In[player.SteamId].ArmedAt = RealTime.Now + _config.RespawnSeconds;
		After( Math.Min( 1.5f, _config.RespawnSeconds ), () => { if ( MatchOf( player ) == m && player.IsDead ) Respawn( player ); } );
	}

	public override Vector3? OnPlayerRespawn( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return null;
		return BaseSpot( m, m.In[player.SteamId].Team );
	}

	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) { PayOwed( player ); return; }   // they were dead when they came back to the server
		player.Inventory.Clear();
		var wait = m.In[player.SteamId].ArmedAt - RealTime.Now;
		if ( wait < 0.2f ) { Arm( m, player ); return; }
		SetGhost( player, true );
		SetHud( player, "ghost", new PluginHudBlock { X = 50, Y = 30, Look = "pill", Row = true, Icon = "hourglass_top", IconSize = 20, Color = ColorOf( m.In[player.SteamId].Team ), Text = "Back in the fight in <b>{time}</b>", Countdown = wait } );
		After( wait, () => Arm( m, player ) );
	}

	/// <summary>The end of their time as a ghost; not of an earlier one, when they died again.</summary>
	void Arm( CtfMatch m, RustPlayer p )
	{
		if ( MatchOf( p ) != m || p.IsDead || RealTime.Now < m.In[p.SteamId].ArmedAt - 0.3f ) return;
		SetGhost( p, false );
		RemoveHud( p, "ghost" );
		m.In[p.SteamId].SafeUntil = RealTime.Now + 2f;
		Equip( m, p );
	}

	/// <summary>Not around the flags, admins neither: a flag walled in would end the match.</summary>
	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		var m = MatchOf( player );
		if ( m == null ) return null;
		if ( m.State == "play" && m.Field.Contains( position ) && !NearFlag( m, position ) ) return true;
		Notify( player, new PluginNotice { Id = "build", Text = NearFlag( m, position ) ? "Too close to a flag" : "Not here", Icon = "block", Color = "#ff5040", Seconds = 2.5f } );
		return false;
	}

	/// <summary>One standing for each: they get another one with each life, and twenty players would close the field.</summary>
	public override void OnBuilt( RustPlayer player, GameObject placed )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		var f = m.In[player.SteamId];
		if ( f.Built != null && f.Built.IsValid() ) f.Built.Destroy();
		f.Built = placed;
	}

	// the kit stays in the match
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
