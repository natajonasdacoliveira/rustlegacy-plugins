// Arena: PvP training, after the Legacy ArenaMiniGames plugin. /arena opens the Games window: join a game, watch one, or create
// yours. Players respawn in the arena when they die, lose nothing, and get their own inventory and position back when they leave.
// Several games run at once, even in the same place: each has its own room (PluginRoom), that the island and the other games never
// see, hear or touch. Six modes:
//   ffa       everyone gets the same kit; the first to KillsToWin kills wins the round
//   randomkit the kit changes at each death (next kit of RandomKits); the first to KillsToWin kills wins
//   gungame   each kill moves you to the next weapon of GunGameLevels, a kill with the Pick Axe also takes one from the victim; the first
//             past the last one wins
//   teams     Red against Blue, each in their color, no friendly fire; the first team to TeamKillsToWin kills wins
//   rounds    Red against Blue, 2 against 2 unless the creator picks another size, one life each round: the fallen watch their own team until the
//             next one. The team still standing wins the round, or the one with more fighters, then more health, when the time is up (level:
//             the round is played again). The first team to RoundsToWin rounds wins the match
//   points    nobody dies: each hit steals a point, and a fighter whose Resistance is gone moves to another spawn point with all of it back.
//             The best score wins when the time is up
// Endless ammo, guns that do not wear out. A kill gives a medkit, 5 and 7 in a row a sight and a laser, lost with your life (not in gungame).
// Killed, you come back as a ghost, unarmed, until the countdown ends.
// /arena mode, /arena place and /arena bots (admins) set what the next games start with: the Factory rad town without its radiation,
// behind a wall, by default.
// Install: copy this file into the server's data folder, plugins/Arena.cs. Settings: plugins/config/Arena.json.
// Script engine rules met here: write RustLegacy.DamageInfo (s&box has its own DamageInfo), test objects with != null
// (x.IsValid() on a null x fails), no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class ArenaItem
{
	public string Item { get; set; } = "";
	public int Amount { get; set; } = 1;
}

public class ArenaKit
{
	public string Name { get; set; } = "";
	public List<ArenaItem> Items { get; set; } = new List<ArenaItem>();
}

/// <summary>An attachment on their guns for that many kills without dying.</summary>
public class ArenaStreak
{
	public int Kills { get; set; }
	public string Mod { get; set; } = "";
}

public class ArenaConfig
{
	/// <summary>Games at the same time.</summary>
	public int MaxMatches { get; set; } = 8;
	/// <summary>Players in one game.</summary>
	public int MaxPlayers { get; set; } = 16;
	/// <summary>Bots in all the games together.</summary>
	public int MaxBots { get; set; } = 24;
	/// <summary>Players choose the mode, the place and the bots of a game they create; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	/// <summary>What a game starts with: ffa, randomkit, gungame, teams, rounds or points.</summary>
	public string Mode { get; set; } = "ffa";
	/// <summary>Where the fights are: factory, big, small, tanks or hangar (places of the map), here (where an admin typed
	/// /arena place here), or off: no wall, the points placed with /arena addspawn. Empty: those points if there are any,
	/// otherwise the Factory.</summary>
	public string Place { get; set; } = "";
	/// <summary>Meters from the centre of the place to its wall.</summary>
	public float Radius { get; set; } = 55f;
	public string WallColor { get; set; } = "#ff4030";
	/// <summary>Bots join until there are this many fighters, and leave as players come in. 0: no bots.</summary>
	public int Bots { get; set; } = 6;
	/// <summary>How well they aim, 0 to 1.</summary>
	public float BotAccuracy { get; set; } = 0.5f;
	public List<string> BotNames { get; set; } = new List<string> { "Bones", "Rusty", "Viper", "Gravel", "Moose", "Ghost", "Dagger", "Tank", "Pixel", "Scrap", "Wolf", "Nails" };
	/// <summary>teams: kills of a team that win the round; 0 = no limit.</summary>
	public int TeamKillsToWin { get; set; } = 30;
	/// <summary>rounds: players in a team, the first choice of who creates a game.</summary>
	public int TeamSize { get; set; } = 2;
	/// <summary>rounds: rounds that win the match.</summary>
	public int RoundsToWin { get; set; } = 5;
	/// <summary>rounds: the longest a round lasts; 0 = no limit.</summary>
	public float RoundSeconds { get; set; } = 120f;
	/// <summary>points: the health of a fighter.</summary>
	public float Resistance { get; set; } = 150f;
	/// <summary>A round ends after this long and the best score wins; 0 = no limit (10 in points, that only ends this way). Not in rounds.</summary>
	public float RoundMinutes { get; set; } = 10f;
	/// <summary>Seconds between two rounds, once everyone has seen the winner (4 at most in the middle of a match of rounds); nobody can be hurt.</summary>
	public float BreakSeconds { get; set; } = 8f;
	/// <summary>Kills that win a round in ffa and randomkit; 0 = no rounds.</summary>
	public int KillsToWin { get; set; } = 15;
	/// <summary>Seconds everyone waits for the start of a round, frozen.</summary>
	public float ReadySeconds { get; set; } = 3f;
	/// <summary>Seconds between a death in the arena and being armed again; a player spends most of it as a ghost there.</summary>
	public float RespawnDelay { get; set; } = 3f;
	/// <summary>Seconds a fighter cannot be hurt once armed again; a player's first shot ends it.</summary>
	public float SpawnProtection { get; set; } = 3f;
	/// <summary>Given for each kill; empty: nothing. gungame gives full health and the next kit instead.</summary>
	public string KillItem { get; set; } = "Large Medkit";
	/// <summary>Mods: Holo sight, Laser Sight, Silencer, Flashlight Mod. Not in gungame.</summary>
	public List<ArenaStreak> Streaks { get; set; } = new List<ArenaStreak> { new ArenaStreak { Kills = 5, Mod = "Holo sight" }, new ArenaStreak { Kills = 7, Mod = "Laser Sight" } };
	/// <summary>gungame: everyone also has this; a kill with it takes a level from the victim. Empty: none.</summary>
	public string GunGameKnife { get; set; } = "Pick Axe";
	/// <summary>Given with every kit (all modes). Item names as in the admin menu.</summary>
	public List<ArenaItem> Armor { get; set; } = new List<ArenaItem>
	{
		new ArenaItem { Item = "Kevlar Helmet" }, new ArenaItem { Item = "Kevlar Vest" },
		new ArenaItem { Item = "Kevlar Pants" }, new ArenaItem { Item = "Kevlar Boots" },
		new ArenaItem { Item = "Large Medkit", Amount = 3 },
	};
	/// <summary>The kit of ffa, teams, rounds and points.</summary>
	public ArenaKit Kit { get; set; } = Kit2( "M4 + P250", "M4", "556 Ammo", 250, "P250", "9mm Ammo", 100 );
	/// <summary>randomkit: one after the other, the next at each death.</summary>
	public List<ArenaKit> RandomKits { get; set; } = new List<ArenaKit>
	{
		Kit2( "M4", "M4", "556 Ammo", 250, "", "", 0 ),
		Kit2( "MP5A4", "MP5A4", "9mm Ammo", 250, "", "", 0 ),
		Kit2( "Shotgun", "Shotgun", "Shotgun Shells", 64, "", "", 0 ),
		Kit2( "Bolt Action Rifle", "Bolt Action Rifle", "556 Ammo", 100, "", "", 0 ),
		Kit2( "Revolver", "Revolver", "9mm Ammo", 100, "", "", 0 ),
	};
	/// <summary>gungame: a level per kill, in this order.</summary>
	public List<ArenaKit> GunGameLevels { get; set; } = new List<ArenaKit>
	{
		Kit2( "M4", "M4", "556 Ammo", 250, "", "", 0 ),
		Kit2( "MP5A4", "MP5A4", "9mm Ammo", 250, "", "", 0 ),
		Kit2( "Bolt Action Rifle", "Bolt Action Rifle", "556 Ammo", 100, "", "", 0 ),
		Kit2( "Shotgun", "Shotgun", "Shotgun Shells", 64, "", "", 0 ),
		Kit2( "P250", "P250", "9mm Ammo", 100, "", "", 0 ),
		Kit2( "Revolver", "Revolver", "9mm Ammo", 100, "", "", 0 ),
		Kit2( "9mm Pistol", "9mm Pistol", "9mm Ammo", 100, "", "", 0 ),
		Kit2( "Pipe Shotgun", "Pipe Shotgun", "Handmade Shell", 64, "", "", 0 ),
		Kit2( "Hunting Bow", "Hunting Bow", "Arrow", 64, "", "", 0 ),
		Kit2( "Pick Axe", "Pick Axe", "", 0, "", "", 0 ),
	};

	static ArenaKit Kit2( string name, string gun, string ammo, int rounds, string gun2, string ammo2, int rounds2 )
	{
		var kit = new ArenaKit { Name = name };
		if ( gun != "" ) kit.Items.Add( new ArenaItem { Item = gun } );
		if ( ammo != "" ) kit.Items.Add( new ArenaItem { Item = ammo, Amount = rounds } );
		if ( gun2 != "" ) kit.Items.Add( new ArenaItem { Item = gun2 } );
		if ( ammo2 != "" ) kit.Items.Add( new ArenaItem { Item = ammo2, Amount = rounds2 } );
		return kit;
	}
}

/// <summary>A player or a bot in the arena: where they are in the round.</summary>
public class ArenaFighter
{
	/// <summary>points: their points, below 0 for who is hit more than they hit.</summary>
	public int Kills { get; set; }
	public int Deaths { get; set; }
	/// <summary>randomkit: kit index; gungame: level.</summary>
	public int Step { get; set; }
	/// <summary>Kills since the last death.</summary>
	public int Streak { get; set; }
	/// <summary>teams, rounds: Red or Blue.</summary>
	public string Team { get; set; } = "";
	/// <summary>rounds: fell in this round, or came in during it. They watch until the next one.</summary>
	public bool Out { get; set; }
	/// <summary>points: who hit them last, and when (RealTime).</summary>
	public string HitBy { get; set; } = "";
	public float HitAt { get; set; }
	/// <summary>RealTime a killed player is armed again.</summary>
	public float ArmedAt { get; set; }
	/// <summary>Weapon and distance of their last kill of the round, and when (RealTime).</summary>
	public string LastKill { get; set; } = "";
	public float KilledAt { get; set; }
}

/// <summary>What a fighter had, kept here before the game did it (PluginRoom.Add, aside).</summary>
public class ArenaOld
{
	public List<WorldSave.SlotData> Inventory { get; set; } = new List<WorldSave.SlotData>();
	public long Wipe { get; set; }
}

public class ArenaData
{
	public List<Vector3> Spawns { get; set; } = new List<Vector3>();
	/// <summary>Centre of /arena place here.</summary>
	public Vector3 Here { get; set; }
	/// <summary>SteamID → what an older version of this plugin still owes them.</summary>
	public Dictionary<string, ArenaOld> Fighters { get; set; } = new Dictionary<string, ArenaOld>();
	/// <summary>SteamID → kills, all time.</summary>
	public Dictionary<string, int> Kills { get; set; } = new Dictionary<string, int>();
	/// <summary>SteamID → rounds won, all time.</summary>
	public Dictionary<string, int> Wins { get; set; } = new Dictionary<string, int>();
	public Dictionary<string, string> Names { get; set; } = new Dictionary<string, string>();
}

/// <summary>One game of arena: its room, its settings and its round. Its players are the room's; their scores are in Arena._fighters.</summary>
public class ArenaMatch
{
	/// <summary>The time of day picked for it (SkyFields), null: the day.</summary>
	public Dictionary<string, string> Sky { get; set; }
	public string Id { get; set; } = "";
	public PluginRoom Room { get; set; }
	public string Mode { get; set; } = "ffa";
	public string Place { get; set; } = "factory";
	/// <summary>Bots join until there are this many fighters.</summary>
	public int Fill { get; set; }
	/// <summary>rounds: players in a team.</summary>
	public int TeamSize { get; set; } = 2;
	/// <summary>On invitation: nothing counts for the best players.</summary>
	public bool Private { get; set; }
	public Vector3 Center { get; set; }
	public float Radius { get; set; }
	/// <summary>The places of a MapMaker map, empty: not one of them.</summary>
	public List<PluginMapThing> Map { get; set; } = new List<PluginMapThing>();
	/// <summary>Its walls, null: none (spawn points).</summary>
	public PluginZone Zone { get; set; }
	public PluginTeam Red { get; set; }
	public PluginTeam Blue { get; set; }
	/// <summary>The bots' scores and bodies, by name. Everything else treats a bot's name like a player's SteamID.</summary>
	public Dictionary<string, ArenaFighter> Bots { get; set; } = new Dictionary<string, ArenaFighter>();
	public Dictionary<string, HostileBot> Bodies { get; set; } = new Dictionary<string, HostileBot>();
	/// <summary>Bot name → RealTime it comes back.</summary>
	public Dictionary<string, float> BackAt { get; set; } = new Dictionary<string, float>();
	/// <summary>Id → RealTime of the last arrival at a spawn point (spawn protection).</summary>
	public Dictionary<string, float> SpawnedAt { get; set; } = new Dictionary<string, float>();
	public float RoundEnds { get; set; }
	/// <summary>Between two rounds.</summary>
	public bool Break { get; set; }
	/// <summary>The countdown of a round: nobody moves nor is hurt.</summary>
	public bool Ready { get; set; }
	/// <summary>The last 30 seconds of this round were announced.</summary>
	public bool Warned { get; set; }
	/// <summary>Round counter: a break that ends after the match closed starts nothing.</summary>
	public int Round { get; set; }
	/// <summary>Who won the round that ended: a SteamID, a bot's name, a team, or "" for a draw; and how the screen says it.</summary>
	public string Winner { get; set; } = "";
	public string Verdict { get; set; } = "";
	/// <summary>SteamID of the winner everyone watches at the end of a round, "": nobody.</summary>
	public string Star { get; set; } = "";
	/// <summary>rounds: one side is empty, nothing starts before someone comes.</summary>
	public bool Waiting { get; set; }
	/// <summary>rounds: where Red starts from, seen from the centre; Blue is across.</summary>
	public float Yaw { get; set; }
	public bool Teams => Mode == "teams" || Mode == "rounds";
}

public class Arena : RustPlugin
{
	/// <summary>Seconds everyone watches the winner.</summary>
	const float CamSeconds = 3f;
	ArenaConfig _config;
	ArenaData _data;
	readonly List<ArenaMatch> _matches = new List<ArenaMatch>();
	/// <summary>SteamID → fighter.</summary>
	readonly Dictionary<string, ArenaFighter> _fighters = new Dictionary<string, ArenaFighter>();
	int _lastId;
	/// <summary>SteamID → the scoreboard that player sees.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>RealTime of the last call for players.</summary>
	float _saidAt = -1000f;

	static readonly string[] Modes = new string[] { "ffa", "randomkit", "gungame", "teams", "rounds", "points" };
	static readonly string[] Places = new string[] { "random", "factory", "big", "small", "tanks", "hangar", "here", "off" };

	public override string TileNote( RustPlayer player )
	{
		var fighting = 0;
		foreach ( var m in _matches ) fighting += m.Room.Players.Count;
		return fighting > 0 ? $"{fighting} fighting" : "";
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<ArenaConfig>();
		_config.RoundsToWin = Math.Max( 1, _config.RoundsToWin );
		_config.TeamSize = Math.Max( 1, Math.Min( _config.TeamSize, _config.MaxPlayers / 2 ) );
		_data = LoadData<ArenaData>();
		foreach ( var item in _config.Armor )
			foreach ( var team in new string[] { "Red", "Blue" } )
				if ( Worn( item.Item, team ) != item.Item ) DefineItem( new PluginItem { Id = Worn( item.Item, team ), Base = item.Item, Title = $"{team} {item.Item}", Dye = team == "Red" ? "#6e1812" : "#163a70" } );
		AddCommand( "arena", OnArena, "The PvP training arena", false, "join | leave | top" );
		AddTile( new PluginTile { Label = "Arena", Command = "/arena", Icon = "my_location", Category = "Play", Description = "PvP training, you lose nothing" } );
		List();
		foreach ( var p in Players )
		{
			SetButton( p, "menu", "Arena", "/arena", 3 );
			GiveOld( p );
		}
		Every( 1f, Tick );
	}

	/// <summary>The match this player fights in, null: none.</summary>
	ArenaMatch MatchOf( RustPlayer p )
	{
		if ( p == null || !_fighters.ContainsKey( p.SteamId ) ) return null;
		foreach ( var m in _matches ) if ( m.Room.Has( p ) ) return m;
		return null;
	}

	ArenaMatch MatchOf( HostileBot bot )
	{
		foreach ( var m in _matches ) if ( bot.PluginName != null && m.Bodies.ContainsKey( bot.PluginName ) && m.Bodies[bot.PluginName] == bot ) return m;
		return null;
	}

	/// <summary>Who sees this match: its fighters, and those who came to watch.</summary>
	List<RustPlayer> Audience( ArenaMatch m )
	{
		var all = m.Room.Players;
		foreach ( var p in m.Room.Watchers ) if ( !all.Contains( p ) ) all.Add( p );
		return all;
	}

	string ModeTitle( string mode ) => mode == "gungame" ? "Gun game" : mode == "randomkit" ? "Random kit" : mode == "teams" ? "Team Deathmatch" : mode == "rounds" ? "Gunfight" : mode == "points" ? "Plunder" : "Free for all";
	int Count( Dictionary<string, int> table, string id ) => table.ContainsKey( id ) ? table[id] : 0;
	string TeamColor( string team ) => team == "Red" ? "#ff5040" : "#40a0ff";

	/// <summary>The fighter behind an attack: a player's SteamID, a bot's name, or "" for anything else.</summary>
	string IdOf( ArenaMatch m, GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return "";
		var player = attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
		if ( player != null ) return MatchOf( player ) == m ? player.SteamId : "";
		var bot = attacker.Components.GetInAncestorsOrSelf<HostileBot>();
		return bot != null && MatchOf( bot ) == m ? bot.PluginName : "";
	}
	bool HasBody( ArenaMatch m, string name ) => m.Bodies.ContainsKey( name ) && m.Bodies[name].IsValid();
	ArenaFighter FighterOf( ArenaMatch m, string id ) => _fighters.ContainsKey( id ) ? _fighters[id] : m.Bots[id];
	string NameOf( string id ) => _fighters.ContainsKey( id ) && _data.Names.ContainsKey( id ) ? _data.Names[id] : id;
	bool SameTeam( ArenaMatch m, string a, string b ) => m.Teams && FighterOf( m, a ).Team == FighterOf( m, b ).Team;
	bool Protected( ArenaMatch m, string id ) => m.Break || m.Ready || (m.SpawnedAt.ContainsKey( id ) && RealTime.Now - m.SpawnedAt[id] < _config.SpawnProtection);

	/// <summary>Everyone fighting in a match, players and bots.</summary>
	List<string> AllIds( ArenaMatch m )
	{
		var ids = new List<string>( m.Bots.Keys );
		foreach ( var p in m.Room.Players ) ids.Add( p.SteamId );
		return ids;
	}

	// ------------------------------------------------------------------ the Games window

	/// <summary>The maps built with MapMaker for this game.</summary>
	List<string> Built()
	{
		var names = CallPlugin( "MapMaker", "maps", "arena" );
		return new List<string>( (names ?? "").Split( '\n', StringSplitOptions.RemoveEmptyEntries ) );
	}

	/// <summary>MapMaker: a map was saved or deleted.</summary>
	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "mapschanged" ) List();
		return null;
	}

	/// <summary>The arena in the Games window, with the server's settings as first choices.</summary>
	void List()
	{
		var mode = new PluginMenuField { Id = "mode", Label = "Mode", Type = "choice", Value = ModeTitle( _config.Mode ) };
		foreach ( var m in Modes ) mode.Options.Add( ModeTitle( m ) );
		var place = new PluginMenuField { Id = "place", Label = "Place", Type = "choice", Value = PlaceTitle( DefaultPlace() ) };
		foreach ( var x in Places ) if ( CenterOf( x ) != null ) place.Options.Add( PlaceTitle( x ) );
		foreach ( var x in Built() ) if ( !place.Options.Contains( x ) ) place.Options.Add( x );
		ListGame( new PluginGameInfo
		{
			Title = "Arena", Command = "arena", Icon = "my_location", Color = "#ff5040", Description = "PvP training. You lose nothing, and come back where you were.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, MinPlayers = _config.Bots > 1 ? 1 : 2, MaxPlayers = _config.Mode == "rounds" ? Math.Min( _config.MaxPlayers, _config.TeamSize * 2 ) : _config.MaxPlayers,
			Fields = new List<PluginMenuField> { mode, place, new PluginMenuField { Id = "size", Label = "Team size", Hint = "Gunfight: players in each team", Type = "slider", Min = 1, Max = Math.Max( 1, _config.MaxPlayers / 2 ), Value = _config.TeamSize.ToString() }, new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They join until there are this many fighters", Type = "slider", Min = 0, Max = 12, Value = _config.Bots.ToString() } }.Concat( SkyFields() ).ToList(),
			Pages = new List<PluginTile>
			{
				new PluginTile { Label = "Best players", Icon = "emoji_events", Command = "/arena top" },
				new PluginTile { Label = "Settings", Icon = "settings", Command = "/arena settings", AdminOnly = true },
			},
		} );
	}

	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
			list.Add( new PluginMatch { Id = m.Id, Mode = ModeTitle( m.Mode ), Place = PlaceTitle( m.Place ), State = m.Bots.Count > 0 ? (m.Bots.Count == 1 ? "1 bot" : $"{m.Bots.Count} bots") : "",
				Players = m.Room.Players.Count, MaxPlayers = m.Mode == "rounds" ? Math.Min( _config.MaxPlayers, m.TeamSize * 2 ) : _config.MaxPlayers, Private = m.Private, Inside = MatchOf( player ) == m, Room = m.Room } );
		return list;
	}

	public override void OnMatchJoin( RustPlayer player, PluginMatch match )
	{
		foreach ( var m in _matches ) if ( m.Id == match.Id ) { Join( player, m ); return; }
	}

	public override void OnMatchLeave( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m != null ) Leave( player, m, true );
		else Reply( player, "You are not in the arena." );
	}

	public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate )
	{
		var why = CannotPlay( player );
		if ( why != "" ) { Reply( player, why ); return; }
		var match = new ArenaMatch { Mode = _config.Mode, Place = DefaultPlace(), Private = isPrivate, Sky = options };
		foreach ( var mode in Modes ) if ( ModeTitle( mode ) == options["mode"] ) match.Mode = mode;
		foreach ( var x in Built() ) if ( x == options["place"] ) match.Place = $"map:{x}";
		foreach ( var place in Places ) if ( PlaceTitle( place ) == options["place"] && CenterOf( place ) != null ) match.Place = place;
		string fill = options["bots"];   // a typed word: the script engine wants it for an out argument
		int bots;
		if ( int.TryParse( fill, out bots ) ) match.Fill = bots;
		string picked = options["size"];
		int size;
		if ( int.TryParse( picked, out size ) ) match.TeamSize = size;
		if ( match.Mode == "rounds" ) match.Fill = Math.Min( match.Fill + match.Fill % 2, match.TeamSize * 2 );   // as many on both sides
		if ( !Open( match ) ) { Reply( player, "The arena has no place: an admin must pick one with /arena place." ); return; }
		Join( player, match );
		if ( match.Room.Players.Count == 0 ) Close( match );
	}

	// ------------------------------------------------------------------ commands

	void OnArena( ChatCommand cmd )
	{
		var p = cmd.Player;
		var action = cmd.Arg( 0 );
		if ( action == "join" ) PlayGame( p );
		else if ( action == "leave" ) OnMatchLeave( p );
		else if ( action == "top" ) Top( p );
		else if ( action == "" || action == "menu" ) ShowGames( p );
		else if ( !IsAdmin( p ) ) Reply( p, "/arena join, /arena leave, /arena top" );
		else if ( action == "settings" ) Settings( p, false );
		else if ( action == "mode" || action == "place" || action == "bots" || action == "addspawn" || action == "clearspawns" )
		{
			if ( action == "mode" ) SetMode( p, cmd.Arg( 1 ) );
			else if ( action == "place" ) SetPlace( p, cmd.Arg( 1 ) );
			else if ( action == "bots" ) SetBots( p, cmd.Arg( 1 ) );
			else if ( action == "addspawn" )
			{
				var other = _config.Place != "" && _config.Place != "off";
				_data.Spawns.Add( p.WorldPosition );
				Reply( p, $"Spawn point {_data.Spawns.Count} added here.{(_data.Spawns.Count < 2 ? " Add at least one more." : other ? " Type /arena place off to use your spawn points." : "")}" );
			}
			else
			{
				_data.Spawns.Clear();
				Reply( p, "Spawn points removed." );
			}
			SaveData( _data );
			List();
			Settings( p, true );
		}
		else Reply( p, "Admins: /arena mode ffa|randomkit|gungame|teams|rounds|points, /arena place random|factory|big|small|tanks|hangar|here|off, /arena bots 0-12, /arena addspawn, /arena clearspawns. They count for the next games." );
	}

	/// <summary>What the next games start with.</summary>
	void Settings( RustPlayer p, bool refresh )
	{
		var menu = new PluginMenu { Title = "Arena settings", Icon = "settings", Color = "#ff5040", Wide = true, Refresh = refresh, KeepOpen = true, Text = "For the next games: those running do not change." };
		foreach ( var mode in Modes ) AddChoice( menu, "Mode", ModeTitle( mode ), $"/arena mode {mode}", _config.Mode == mode );
		foreach ( var n in new int[] { 0, 4, 6, 8, 12 } )
			AddChoice( menu, "Bots", n == 0 ? "No bots" : $"Up to {n} fighters", $"/arena bots {n}", _config.Bots == n );
		foreach ( var place in Places )
			AddChoice( menu, "Place", place == "here" ? "Where I stand now" : PlaceTitle( place ), $"/arena place {place}", DefaultPlace() == place );
		AddChoice( menu, "Spawn points", $"Add one here ({_data.Spawns.Count})", "/arena addspawn", false );
		AddChoice( menu, "Spawn points", "Remove all", "/arena clearspawns", false );
		ShowMenu( p, menu );
	}

	void AddChoice( PluginMenu menu, string group, string label, string command, bool selected )
	{
		menu.Buttons.Add( new PluginMenuButton { Group = group, Label = label, Command = command, Selected = selected } );
	}

	void SetMode( RustPlayer p, string mode )
	{
		if ( !Modes.Contains( mode ) ) { Reply( p, "/arena mode ffa | randomkit | gungame | teams | rounds | points" ); return; }
		_config.Mode = mode;
		SaveConfig( _config );
		Reply( p, $"The next games: {ModeTitle( mode )}." );
	}

	void SetBots( RustPlayer p, string number )
	{
		int count;
		if ( !int.TryParse( number, out count ) || count < 0 || count > 12 ) { Reply( p, "/arena bots 0 to 12: bots join until there are that many fighters. 0: none." ); return; }
		_config.Bots = count;
		SaveConfig( _config );
		Reply( p, count == 0 ? "No bots in the next games." : $"Bots fill the next games up to {count} fighters." );
	}

	// ------------------------------------------------------------------ the place

	string DefaultPlace() => _config.Place != "" ? _config.Place : _data.Spawns.Count > 1 ? "off" : "factory";

	string PlaceTitle( string place )
	{
		if ( place.StartsWith( "map:" ) ) return place.Substring( 4 );
		if ( place == "random" ) return "Random";
		if ( place == "factory" ) return "Factory Radtown";
		if ( place == "big" ) return "Big Rad Town";
		if ( place == "small" ) return "Small Rad Town";
		if ( place == "tanks" ) return "Tanks";
		if ( place == "hangar" ) return "Hangar";
		return place == "here" ? "Server arena" : "Spawn points";
	}

	void SetPlace( RustPlayer p, string place )
	{
		if ( place == "here" )
		{
			if ( RoomOf( p ) != null ) { Reply( p, "Leave the game first, then type it where the arena should be." ); return; }
			_data.Here = p.WorldPosition;
		}
		else if ( place == "off" ) { if ( _data.Spawns.Count < 2 ) { Reply( p, "Place at least 2 spawn points first, where you stand: /arena addspawn" ); return; } }
		else if ( !Places.Contains( place ) || CenterOf( place ) == null ) { Reply( p, "/arena place random | factory | big | small | tanks | hangar | here (where you stand) | off (your own spawn points)" ); return; }
		_config.Place = place;
		SaveConfig( _config );
		Reply( p, $"The next games: {(place == "here" ? "here" : PlaceTitle( place ))}." );
	}

	/// <summary>The middle of a place, null when there is none.</summary>
	Vector3? CenterOf( string place )
	{
		if ( place == "off" )
		{
			if ( _data.Spawns.Count < 2 ) return null;   // everyone would start on the same spot
			var middle = Vector3.Zero;
			foreach ( var spawn in _data.Spawns ) middle += spawn / _data.Spawns.Count;
			return middle;
		}
		if ( place == "here" ) return _data.Here == Vector3.Zero ? null : _data.Here;
		return FindPlace( place == "random" ? "factory" : place );   // Open draws the real one
	}

	/// <summary>The room, its wall and no radiation behind it, until the last fighter leaves.</summary>
	bool Open( ArenaMatch m )
	{
		if ( m.Place == "random" ) m.Place = Places[Game.Random.Int( 1, 5 )];
		m.Radius = _config.Radius;
		if ( m.Place.StartsWith( "map:" ) ) m.Map = PluginMap.Read( CallPlugin( "MapMaker", "places", PlaceTitle( m.Place ) ) );
		var center = m.Map.Count > 0 ? MiddleOf( m ) : CenterOf( m.Place );
		if ( center == null ) return false;
		_lastId++;
		m.Id = _lastId.ToString();
		m.Center = center.Value;
		m.Room = CreateRoom( $"Arena {m.Id}: {ModeTitle( m.Mode )}" );
		if ( m.Room == null ) return false;
		if ( m.Map.Count > 0 ) CallPlugin( "MapMaker", "load", PlaceTitle( m.Place ), m.Room.Id.ToString() );
		m.Room.SetSky( m.Sky );
		m.Room.SetGrass( false );
		m.Room.NoWear = true;
		m.Room.EndlessAmmo = true;
		if ( m.Teams )
		{
			m.Red = m.Room.AddTeam( "Red", TeamColor( "Red" ) );
			m.Blue = m.Room.AddTeam( "Blue", TeamColor( "Blue" ) );
		}
		if ( m.Place != "off" )
		{
			var zone = m.Room.AddZone( "arena", m.Center, m.Radius, 60f );
			zone.Wall = _config.WallColor;
			zone.WallStyle = "grid";
			zone.WallDistance = 30f;
			zone.Solid = "both";
			zone.NoRadiation = true;
			if ( m.Mode != "rounds" ) m.Room.WatchFly = zone;   // see CheckRound
			m.Zone = zone;
		}
		_matches.Add( m );
		return true;
	}

	/// <summary>Of a MapMaker map: where its edge was placed, else between its spawn points, with the radius of the settings.</summary>
	Vector3 MiddleOf( ArenaMatch m )
	{
		var middle = Vector3.Zero;
		var spawns = 0;
		foreach ( var t in m.Map )
		{
			var at = new Vector3( t.X, t.Y, t.Z );
			if ( t.Type == "edge" ) { m.Radius = t.Size; return at; }
			if ( t.Type != "spawn" ) continue;
			middle += at;
			spawns++;
		}
		return middle / Math.Max( 1, spawns );
	}

	/// <summary>The spawn points an admin placed, for this fighter; empty: anywhere free.</summary>
	List<Vector3> Placed( ArenaMatch m, string id )
	{
		var spots = new List<Vector3>();
		if ( m.Place == "off" ) spots.AddRange( _data.Spawns );
		foreach ( var t in m.Map )
			if ( t.Type == "spawn" && (t.Team == "" || !m.Teams || t.Team == FighterOf( m, id ).Team) ) spots.Add( new Vector3( t.X, t.Y, t.Z ) );
		return spots;
	}

	/// <summary>The wall and the bots go with the room; who was watching goes back where they were.</summary>
	void Close( ArenaMatch m )
	{
		m.Round++;
		_matches.Remove( m );
		m.Room.Close();
	}

	/// <summary>rounds: a free spot at their team's end of the arena, the furthest from the other end. Null: none.</summary>
	Vector3? SideSpot( ArenaMatch m, string id )
	{
		var way = Rotation.FromYaw( FighterOf( m, id ).Team == "Red" ? m.Yaw : m.Yaw + 180f ).Forward;
		var spots = Placed( m, id );
		if ( spots.Count == 0 ) for ( var i = 0; i < 6; i++ )
		{
			var free = m.Room.FreeSpot( m.Center + way * m.Radius * 0.6f * 39.37f, m.Radius * 0.25f );
			if ( free != null ) spots.Add( free.Value );
		}
		Vector3? best = null;
		foreach ( var spot in spots )
		{
			if ( best != null && (spot - best.Value).Dot( way ) <= 0f ) continue;
			var taken = false;
			foreach ( var p in m.Room.Players ) if ( p.SteamId != id && p.WorldPosition.Distance( spot ) < 60f ) taken = true;
			foreach ( var name in m.Bodies.Keys ) if ( name != id && HasBody( m, name ) && m.Bodies[name].WorldPosition.Distance( spot ) < 60f ) taken = true;
			if ( !taken ) best = spot;
		}
		return best;
	}

	/// <summary>Of a few free spots, the one furthest from the enemies.</summary>
	Vector3 SpawnFor( ArenaMatch m, string id )
	{
		Vector3? side = null;
		if ( m.Mode == "rounds" ) side = SideSpot( m, id );
		if ( side != null ) return side.Value + Vector3.Up * 10f;
		var best = m.Center + Vector3.Up * 10f;
		var bestRoom = -1f;
		var placed = Placed( m, id );
		for ( var i = 0; i < 6; i++ )
		{
			Vector3? spot = null;
			if ( placed.Count > 0 ) spot = placed[Game.Random.Int( 0, placed.Count - 1 )];
			else spot = m.Room.FreeSpot( m.Center, m.Radius * 0.85f );
			if ( spot == null ) continue;
			var room = 100000f;
			foreach ( var p in m.Room.Players )
				if ( !p.IsDead && p.SteamId != id && !SameTeam( m, id, p.SteamId ) ) room = Math.Min( room, p.WorldPosition.Distance( spot.Value ) );
			foreach ( var name in m.Bodies.Keys )
				if ( name != id && HasBody( m, name ) && !SameTeam( m, id, name ) ) room = Math.Min( room, m.Bodies[name].WorldPosition.Distance( spot.Value ) );
			if ( room <= bestRoom ) continue;
			bestRoom = room;
			best = spot.Value + Vector3.Up * 10f;
		}
		return best;
	}

	// ------------------------------------------------------------------ players

	void Join( RustPlayer p, ArenaMatch m )
	{
		var why = CannotPlay( p );
		if ( why != "" ) { Reply( p, why ); return; }
		if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); return; }   // the game keeps their things and gives them back
		CloseMenu( p );
		_fighters[p.SteamId] = new ArenaFighter { Team = SmallerTeam( m, p ) };
		_data.Names[p.SteamId] = p.DisplayName;
		SaveData( _data );
		if ( m.Room.Players.Count == 1 || m.Waiting ) NewRound( m );
		else if ( m.Mode == "rounds" && !m.Ready )
		{
			_fighters[p.SteamId].Out = true;
			TakeSide( m, p );
			SendToSpawn( m, p );
			m.Room.Watch( p );
			Notify( p, new PluginNotice { Id = "out", Title = "You play the next round", Text = "Watch your team until then", Icon = "visibility", Color = TeamColor( _fighters[p.SteamId].Team ), Seconds = 6f } );
		}
		else
		{
			TakeSide( m, p );
			Equip( m, p );
			SendToSpawn( m, p );
			SetFrozen( p, m.Ready );
			if ( m.Star != "" ) m.Room.Watch( p );
			FillBots( m );
		}
		// once a minute at most: joining and leaving in a loop must not fill the chat
		if ( m.Private || RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		var text = $"<b>{p.DisplayName}</b> entered the arena ({ModeTitle( m.Mode )}, {m.Room.Players.Count} fighting).";
		Broadcast( $"{text} <b>/arena join</b> to fight." );
		foreach ( var other in Players )
			if ( !other.IsDead && Playing( other ) == "" && RoomOf( other ) == null ) Notify( other, new PluginNotice { Id = "invite", Title = "Arena", Text = text, Icon = "my_location", Color = "#ff5040", Seconds = 12f, Accept = $"/games join arena {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
	}

	long LastWipe()
	{
		foreach ( var save in Scene.GetAllComponents<WorldSave>() ) return save.LastWipe;
		return 0;
	}

	void Heal( RustPlayer p )
	{
		p.Health = p.MaxHealth;
		p.Bleeding = 0f;
		p.LegInjury = 0f;
		p.Radiation = 0f;
	}

	static string Score( ArenaMatch m, ArenaFighter f ) => m.Mode == "points" ? (f.Kills == 1 ? "1 point" : $"{f.Kills} points") : $"{(f.Kills == 1 ? "1 kill" : $"{f.Kills} kills")}, {(f.Deaths == 1 ? "1 death" : $"{f.Deaths} deaths")}";

	/// <summary>Out of the room, which puts them back where they were, with their things.</summary>
	void Leave( RustPlayer p, ArenaMatch m, bool tell )
	{
		var fighter = _fighters[p.SteamId];
		m.Room.Remove( p );
		Forget( p );
		if ( tell )
		{
			Reply( p, $"Back with your things. This {(m.Mode == "rounds" ? "match" : "round")}: {Score( m, fighter )}." );
			Left( m );
		}
	}

	void Forget( RustPlayer p )
	{
		_fighters.Remove( p.SteamId );
		RemoveHud( p, "score" );
		RemoveHud( p, "ghost" );
		foreach ( var id in new string[] { "round", "late", "streak", "last", "out" } ) CloseNotice( p, id );   // big ones, left on the island
		SetFrozen( p, false );
		SetGhost( p, false );
		_shown.Remove( p.SteamId );
	}

	/// <summary>A fighter is gone: the last one closes the match.</summary>
	void Left( ArenaMatch m )
	{
		if ( m.Room.Players.Count == 0 ) { Close( m ); return; }
		if ( m.Star != "" && !_fighters.ContainsKey( m.Star ) ) EndCam( m );
		FillBots( m );
	}

	/// <summary>They left the server from the arena of an older version, which kept their things.</summary>
	void GiveOld( RustPlayer p )
	{
		if ( !_data.Fighters.ContainsKey( p.SteamId ) ) return;
		var old = _data.Fighters[p.SteamId];
		_data.Fighters.Remove( p.SteamId );
		SaveData( _data );
		if ( old.Wipe != 0 && old.Wipe != LastWipe() ) return;
		if ( p.IsDead ) Respawn( p );
		RestoreInventory( p, old.Inventory );
		Reply( p, "The arena gave your things back." );
	}

	/// <summary>The fighter's kit for the mode (the ffa kit, their random kit or their gun game level), then the armor:
	/// the weapon takes the first belt slot, in their hands. No longer a ghost: nothing hurts one.</summary>
	void Equip( ArenaMatch m, RustPlayer p )
	{
		SetGhost( p, false );
		RemoveHud( p, "ghost" );
		p.Inventory.Clear();
		var f = _fighters[p.SteamId];
		var kit = CurrentKit( m, f );
		var knife = m.Mode == "gungame" ? _config.GunGameKnife : "";
		if ( kit != null ) foreach ( var item in kit.Items )
		{
			// a gun comes loaded
			var gun = ItemDatabase.Find( item.Item );
			if ( gun != null && gun.IsFirearm && !gun.IsBow && gun.ClipSize > 0 ) p.Inventory.Give( gun, 1, gun.ClipSize );
			else Give( p, item.Item, item.Amount );
			if ( item.Item == knife ) knife = "";
		}
		if ( knife != "" ) Give( p, knife );
		foreach ( var item in _config.Armor ) Give( p, m.Teams ? Worn( item.Item, f.Team ) : item.Item, item.Amount );
		HoldSlot( p, 1 );
		if ( m.Mode == "points" )
		{
			SetMaxHealth( p, _config.Resistance );   // the game gives them theirs back when they leave
			Heal( p );
		}
		// a new kit between two rounds is not a death
		if ( m.Mode == "rounds" ) foreach ( var streak in _config.Streaks ) if ( f.Streak >= streak.Kills ) FitMod( p, streak.Mod );
	}

	/// <summary>The same armor dyed in the team's color; not armor: itself.</summary>
	static string Worn( string item, string team )
	{
		var def = ItemDatabase.Find( item );
		return def == null || def.ArmorSlot == ArmorSlot.None ? item : $"arena_{team}_{item}".ToLower().Replace( " ", "_" );
	}

	ArenaKit CurrentKit( ArenaMatch m, ArenaFighter f )
	{
		if ( m.Mode == "gungame" ) return _config.GunGameLevels.Count == 0 ? null : _config.GunGameLevels[Math.Min( f.Step, _config.GunGameLevels.Count - 1 )];
		if ( m.Mode == "randomkit" ) return _config.RandomKits.Count == 0 ? null : _config.RandomKits[f.Step % _config.RandomKits.Count];
		return _config.Kit;
	}

	void SendToSpawn( ArenaMatch m, RustPlayer p )
	{
		p.Teleport( SpawnFor( m, p.SteamId ) );
		LookAt( p, m.Center + Vector3.Up * 60f );
		m.SpawnedAt[p.SteamId] = RealTime.Now;
	}

	// ------------------------------------------------------------------ teams

	/// <summary>The team with the fewest players, without <paramref name="comer"/>: the bots then even out the numbers.</summary>
	string SmallerTeam( ArenaMatch m, RustPlayer comer )
	{
		var red = 0;
		var blue = 0;
		foreach ( var p in m.Room.Players )
		{
			if ( p == comer || !_fighters.ContainsKey( p.SteamId ) ) continue;
			if ( _fighters[p.SteamId].Team == "Red" ) red++;
			else blue++;
		}
		return red <= blue ? "Red" : "Blue";
	}

	/// <summary>teams, rounds: the game's own team, for the names, the arrows and the map. The bots join it in SpawnBody.</summary>
	void TakeSide( ArenaMatch m, RustPlayer p )
	{
		if ( !m.Teams ) return;
		if ( _fighters[p.SteamId].Team == "Red" ) m.Red.Add( p );
		else m.Blue.Add( p );
	}

	int Members( ArenaMatch m, string team )
	{
		var count = 0;
		foreach ( var id in AllIds( m ) ) if ( FighterOf( m, id ).Team == team ) count++;
		return count;
	}

	// ------------------------------------------------------------------ bots

	/// <summary>Bots join or leave until there are enough fighters (MaxBots in all the matches); dead ones come back.</summary>
	void FillBots( ArenaMatch m )
	{
		var left = _config.MaxBots;
		foreach ( var other in _matches ) if ( other != m ) left -= other.Bots.Count;
		var wanted = Math.Max( 0, Math.Min( left, Math.Min( m.Fill - m.Room.Players.Count, _config.BotNames.Count ) ) );
		if ( m.Mode == "rounds" && !m.Ready && !m.Waiting ) wanted = m.Bots.Count;   // one life: nobody new in the middle of a round
		while ( m.Bots.Count > wanted )
		{
			var leaver = "";
			foreach ( var name in m.Bots.Keys ) if ( leaver == "" || Members( m, m.Bots[name].Team ) > Members( m, m.Bots[leaver].Team ) ) leaver = name;
			RemoveBody( m, leaver );
			m.Bots.Remove( leaver );
		}
		foreach ( var name in _config.BotNames )
		{
			if ( m.Bots.Count >= wanted ) break;
			if ( !m.Bots.ContainsKey( name ) ) m.Bots[name] = new ArenaFighter { Team = Members( m, "Red" ) <= Members( m, "Blue" ) ? "Red" : "Blue" };
		}
		if ( m.Break ) return;
		foreach ( var name in new List<string>( m.Bots.Keys ) )
			if ( !HasBody( m, name ) && (!m.BackAt.ContainsKey( name ) || RealTime.Now >= m.BackAt[name]) ) SpawnBody( m, name );
	}

	void SpawnBody( ArenaMatch m, string name )
	{
		var spot = SpawnFor( m, name );
		// someone stands there (few spawn points): two bodies in one spot could not move, Tick tries again
		foreach ( var other in m.Bodies.Keys ) if ( HasBody( m, other ) && m.Bodies[other].WorldPosition.Distance( spot ) < 60f ) return;
		foreach ( var p in m.Room.Players ) if ( p.WorldPosition.Distance( spot ) < 60f ) return;
		DefineBot( new PluginBot { Name = name, Behavior = "fighter", Kit = BotKit( m, m.Bots[name] ), Range = m.Radius * 0.95f, Accuracy = _config.BotAccuracy, Team = m.Teams ? m.Bots[name].Team : "", Health = m.Mode == "points" ? _config.Resistance : 0f } );
		var bot = m.Room.SpawnBot( name, spot, Game.Random.Float( 0f, 360f ) );
		if ( bot == null ) return;
		bot.Home = m.Center;
		bot.Field = m.Zone;
		bot.HoldFire = m.Ready;
		if ( m.Teams ) (m.Bots[name].Team == "Red" ? m.Red : m.Blue).Add( bot );
		m.Bodies[name] = bot;
		m.SpawnedAt[name] = RealTime.Now;
	}

	void RemoveBody( ArenaMatch m, string name )
	{
		if ( !m.Bodies.ContainsKey( name ) ) return;
		RemoveBot( m.Bodies[name] );
		m.Bodies.Remove( name );
	}

	/// <summary>The armor and the first weapon of the kit (with two it would always hold the pistol).</summary>
	Dictionary<string, int> BotKit( ArenaMatch m, ArenaFighter f )
	{
		var kit = CurrentKit( m, f );
		var items = new Dictionary<string, int>();
		foreach ( var item in _config.Armor ) items[m.Teams ? Worn( item.Item, f.Team ) : item.Item] = item.Amount;
		if ( kit == null ) return items;
		var armed = false;
		foreach ( var item in kit.Items )
		{
			if ( armed && IsGun( item ) ) continue;
			armed = armed || IsGun( item );
			items[item.Item] = item.Amount;
		}
		return items;
	}

	bool IsGun( ArenaItem item )
	{
		var def = ItemDatabase.Find( item.Item );
		return def != null && def.IsFirearm;
	}

	// ------------------------------------------------------------------ rounds

	/// <summary>Every second: the clock, the score and the bots of each match.</summary>
	void Tick()
	{
		foreach ( var m in _matches.ToList() )
		{
			if ( m.Room.Players.Count == 0 ) { Close( m ); continue; }
			if ( !m.Break )
			{
				FillBots( m );
				if ( m.Waiting ) { if ( Members( m, "Red" ) > 0 && Members( m, "Blue" ) > 0 ) NewRound( m ); }
				else if ( RoundTime( m ) > 0f && RealTime.Now >= m.RoundEnds ) EndRound( m, Leader( m ) );
				else
				{
					if ( !m.Warned && !m.Ready && RoundTime( m ) > 60f && m.RoundEnds - RealTime.Now <= 30f ) WarnEnd( m );
					CheckRound( m );   // who left or was taken out of the room
				}
			}
			foreach ( var p in Audience( m ) ) ShowScore( m, p );
		}
		foreach ( var p in Players.ToList() )
		{
			if ( _fighters.ContainsKey( p.SteamId ) && MatchOf( p ) == null ) Forget( p );   // taken out of the room by something else
			// who stopped watching
			if ( !_shown.ContainsKey( p.SteamId ) || RoomOf( p ) != null ) continue;
			RemoveHud( p, "score" );
			_shown.Remove( p.SteamId );
		}
	}

	/// <summary>Seconds of a round, 0: no limit. Nothing else ends a game of points.</summary>
	float RoundTime( ArenaMatch m ) => m.Mode == "rounds" ? _config.RoundSeconds : m.Mode == "points" && _config.RoundMinutes <= 0f ? 600f : _config.RoundMinutes * 60f;

	/// <summary>rounds: what is left of a team, 1000 for each fighter standing and their health. 0: it is out.</summary>
	float Standing( ArenaMatch m, string team )
	{
		var left = 0f;
		foreach ( var p in m.Room.Players ) if ( !p.IsDead && !_fighters[p.SteamId].Out && _fighters[p.SteamId].Team == team ) left += 1000f + p.Health;
		// a bot that found no free spot yet still comes; one that fell has its BackAt
		foreach ( var name in m.Bots.Keys ) if ( m.Bots[name].Team == team && !m.BackAt.ContainsKey( name ) ) left += 1000f + (HasBody( m, name ) ? m.Bodies[name].Health : 100f);
		return left;
	}

	/// <summary>rounds: a team with nobody standing loses the round. The fallen may fly over the fight once it has no player left, only bots:
	/// before that, they would see the other team.</summary>
	void CheckRound( ArenaMatch m )
	{
		if ( m.Mode != "rounds" || m.Break || m.Ready || m.Waiting ) return;
		var playing = false;
		foreach ( var p in m.Room.Players ) if ( !p.IsDead && !_fighters[p.SteamId].Out ) playing = true;
		// shortcut: a watcher sees players, not bots: "Nobody to watch" while only bots stand on their side, until PluginRoom.ViewOf lists the bots
		m.Room.WatchFly = playing ? null : m.Zone;
		if ( Standing( m, "Red" ) == 0f || Standing( m, "Blue" ) == 0f ) EndRound( m, Leader( m ) );
	}

	/// <summary>The best score of the round (a SteamID, a bot's name or a team); "" when nobody scored or two are level.</summary>
	string Leader( ArenaMatch m )
	{
		if ( m.Mode == "rounds" )
		{
			var red = Standing( m, "Red" );
			var blue = Standing( m, "Blue" );
			return red == blue ? "" : red > blue ? "Red" : "Blue";
		}
		if ( m.Teams ) return m.Red.Score == m.Blue.Score ? "" : m.Red.Score > m.Blue.Score ? "Red" : "Blue";
		var best = "";
		var kills = 0;
		foreach ( var id in AllIds( m ) )
		{
			var k = FighterOf( m, id ).Kills;
			if ( k == kills ) best = "";
			if ( k <= kills ) continue;
			best = id;
			kills = k;
		}
		return best;
	}

	/// <summary>30 seconds before the time is up: who wins if nothing changes. rounds: not who, the teams do not see each other's numbers.</summary>
	void WarnEnd( ArenaMatch m )
	{
		m.Warned = true;
		var leader = Leader( m );
		var text = m.Mode == "rounds" ? "Then the team with more fighters standing wins" : leader == "" ? "Nobody leads" : m.Teams ? $"{leader} team leads" : $"{NameOf( leader )} leads, {Score( m, FighterOf( m, leader ) )}";
		foreach ( var p in Audience( m ) )
			Notify( p, new PluginNotice { Id = "late", Style = "banner", Place = "top", Title = "30 seconds left", Text = text, Icon = "timer", Color = "#ff9030", Seconds = 4f, Sound = "plugin_alarm" } );
	}

	/// <summary>One more kill and the round is theirs: everyone knows who to stop.</summary>
	void OneKillLeft( ArenaMatch m, string who, string color )
	{
		foreach ( var p in Audience( m ) )
			Notify( p, new PluginNotice { Id = "late", Style = "banner", Place = "top", Title = $"{who} needs 1 more kill", Text = "To win the round", Icon = "warning", Color = color, Seconds = 4f, Sound = "plugin_alarm" } );
	}

	/// <summary>The scoreboard on the right, sent only when it changed: the player's own game counts the time down.</summary>
	void ShowScore( ArenaMatch m, RustPlayer p )
	{
		ArenaFighter f = null;   // null: they watch
		if ( MatchOf( p ) == m ) f = _fighters[p.SteamId];
		var text = $"<b>{ModeTitle( m.Mode )}</b>";
		if ( m.Teams )
		{
			var limit = m.Mode == "rounds" ? _config.RoundsToWin : _config.TeamKillsToWin;
			var goal = limit > 0 ? $"  / {limit}" : "";
			text += $"\n<color={TeamColor( "Red" )}>Red {m.Red.Score}</color>   <color={TeamColor( "Blue" )}>Blue {m.Blue.Score}</color>{goal}";
		}
		else if ( m.Mode == "gungame" ) text += f == null || _config.GunGameLevels.Count == 0 ? "" : $"\n{CurrentKit( m, f ).Name}  {Math.Min( f.Step + 1, _config.GunGameLevels.Count )} / {_config.GunGameLevels.Count}";
		else if ( m.Mode == "points" ) text += "\nBest score at the end";
		else if ( _config.KillsToWin > 0 ) text += $"\nFirst to {_config.KillsToWin}";
		if ( m.Waiting ) text += "\nWaiting for an opponent";
		var rows = new List<string> { m.Mode == "gungame" ? "Fighter|Gun|D" : m.Mode == "points" ? "Fighter|Points|D" : "Fighter|K|D" };
		var left = AllIds( m );
		for ( var rank = 0; rank < 8 && left.Count > 0; rank++ )
		{
			var best = left[0];
			foreach ( var id in left )
				if ( m.Mode == "gungame" ? FighterOf( m, id ).Step > FighterOf( m, best ).Step : FighterOf( m, id ).Kills > FighterOf( m, best ).Kills ) best = id;
			left.Remove( best );
			var b = FighterOf( m, best );
			var name = NameOf( best ).Replace( "|", "" );
			if ( name.Length > 18 ) name = name.Substring( 0, 18 );
			if ( best == p.SteamId ) name = $"<b>{name}</b>";
			var fallen = m.Mode == "rounds" && (b.Out || m.BackAt.ContainsKey( best ));
			rows.Add( $"<color={(fallen ? "#808080" : m.Teams ? TeamColor( b.Team ) : best == p.SteamId ? "#ccff00" : "#ffffff")}>{name}</color>|{(m.Mode == "gungame" ? Math.Min( b.Step + 1, _config.GunGameLevels.Count ) : b.Kills)}|{b.Deaths}" );
		}
		var key = $"{m.Id} {m.Round} {m.Break} {text} {string.Join( ";", rows )}";
		if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == key ) return;
		_shown[p.SteamId] = key;
		var timed = RoundTime( m ) > 0f && !m.Break && !m.Waiting;
		SetHud( p, "score", new PluginHudBlock
		{
			X = 100, Y = 50, Look = "card", Color = m.Teams && f != null ? TeamColor( f.Team ) : "#ccff00", Header = true, Rows = rows,
			Text = timed ? text.Replace( "</b>", "</b>  {time}" ) : text, Countdown = timed ? Math.Max( 1f, m.RoundEnds - RealTime.Now ) : 0f,
		} );
	}

	/// <summary>Players move over when one team has two more than the other: the teams of those who left would stay empty.</summary>
	void EvenTeams( ArenaMatch m )
	{
		var red = 0;
		var blue = 0;
		foreach ( var p in m.Room.Players ) if ( _fighters[p.SteamId].Team == "Red" ) red++; else blue++;
		foreach ( var p in m.Room.Players )
		{
			var f = _fighters[p.SteamId];
			if ( f.Team == "Red" && red > blue + 1 ) { f.Team = "Blue"; red--; blue++; }
			else if ( f.Team != "Red" && blue > red + 1 ) { f.Team = "Red"; blue--; red++; }
			TakeSide( m, p );
		}
	}

	/// <summary>Scores back to zero (rounds: when a match starts); everyone fighting gets a fresh kit at a spawn point, and waits for the countdown.</summary>
	void NewRound( ArenaMatch m )
	{
		var rounds = m.Mode == "rounds";
		// the same match goes on, unless a team won it or is gone
		var goesOn = rounds && !MatchWon( m ) && Members( m, "Red" ) > 0 && Members( m, "Blue" ) > 0;
		m.Round++;
		m.Break = false;
		m.Waiting = false;
		m.Ready = true;
		m.Warned = false;
		m.RoundEnds = RealTime.Now + _config.ReadySeconds + RoundTime( m );
		if ( rounds )
		{
			m.Yaw = (m.Yaw + Game.Random.Float( 60f, 300f )) % 360f;   // another way in each time, nobody waits for the others there
			m.Room.WatchFly = null;
		}
		if ( !goesOn ) foreach ( var team in m.Room.Teams ) team.Score = 0;
		EvenTeams( m );
		foreach ( var name in new List<string>( m.Bodies.Keys ) ) RemoveBody( m, name );
		m.BackAt.Clear();
		if ( !goesOn ) m.Bots.Clear();   // FillBots evens out the teams again
		foreach ( var bot in m.Bots.Values ) bot.Team = "";
		foreach ( var bot in m.Bots.Values ) bot.Team = Members( m, "Red" ) <= Members( m, "Blue" ) ? "Red" : "Blue";
		if ( !goesOn ) foreach ( var id in AllIds( m ) )
		{
			var f = FighterOf( m, id );
			f.Kills = 0;
			f.Deaths = 0;
			f.Step = 0;
			f.Streak = 0;
		}
		foreach ( var id in AllIds( m ) )
		{
			FighterOf( m, id ).LastKill = "";
			FighterOf( m, id ).KilledAt = 0f;
		}
		SaveData( _data );
		foreach ( var p in m.Room.Players )
		{
			if ( rounds )
			{
				_fighters[p.SteamId].Out = false;
				if ( p.IsDead ) Respawn( p );   // fell a moment ago, not watching yet
				else m.Room.Unwatch( p );
			}
			Notify( p, new PluginNotice { Id = "round", Style = "big", Place = "top", Title = m.Teams ? $"{_fighters[p.SteamId].Team} team" : ModeTitle( m.Mode ), Text = Goal( m ) + "{time}", Color = m.Teams ? TeamColor( _fighters[p.SteamId].Team ) : "#ffd200",
				Seconds = Math.Max( 0.5f, _config.ReadySeconds ), Animation = "pop", TextCss = "font-size: 22px" } );
			if ( p.IsDead ) continue;   // on their way back
			Equip( m, p );
			Heal( p );
			SendToSpawn( m, p );
			SetFrozen( p, true );
		}
		FillBots( m );
		if ( rounds && (Members( m, "Red" ) == 0 || Members( m, "Blue" ) == 0) )
		{
			m.Ready = false;
			m.Waiting = true;
			foreach ( var p in m.Room.Players )
			{
				SetFrozen( p, false );
				Notify( p, new PluginNotice { Id = "round", Style = "big", Place = "top", Title = "Waiting for an opponent", Text = "The match starts when someone joins", Color = "#ffd200", Seconds = 5f, TextCss = "font-size: 22px" } );
			}
			return;
		}
		var round = m.Round;
		After( _config.ReadySeconds, () => { if ( round == m.Round && _matches.Contains( m ) ) Go( m ); } );
	}

	/// <summary>rounds: rounds won by each team.</summary>
	static string Tally( ArenaMatch m ) => $"Red {m.Red.Score} - {m.Blue.Score} Blue";
	bool MatchWon( ArenaMatch m ) => Math.Max( m.Red.Score, m.Blue.Score ) >= _config.RoundsToWin;

	string Goal( ArenaMatch m )
	{
		if ( m.Mode == "gungame" ) return $"A kill, a new weapon: {_config.GunGameLevels.Count} to go through.  ";
		if ( m.Mode == "rounds" ) return $"{Tally( m )}. First team to {_config.RoundsToWin} rounds.  ";
		if ( m.Mode == "points" ) return "Each hit steals a point.  ";
		var kills = m.Teams ? _config.TeamKillsToWin : _config.KillsToWin;
		return kills > 0 ? $"First {(m.Teams ? "team " : "")}to {kills} kills.  " : "";
	}

	void Go( ArenaMatch m )
	{
		m.Ready = false;
		foreach ( var p in m.Room.Players )
		{
			SetFrozen( p, false );
			Notify( p, new PluginNotice { Id = "round", Style = "big", Place = "top", Title = "Fight", Color = "#ff5040", Seconds = 1.5f, Animation = "pop", Sound = "plugin_bell" } );
		}
		// a bot aims at once: people get the first second and a half
		After( 1.5f, () => { foreach ( var name in m.Bodies.Keys ) if ( HasBody( m, name ) ) m.Bodies[name].HoldFire = m.Ready; } );
	}

	/// <summary><paramref name="winner"/>: a SteamID, a bot's name, a team, or "" for a draw.</summary>
	void EndRound( ArenaMatch m, string winner )
	{
		m.Break = true;
		m.Winner = winner;
		var rounds = m.Mode == "rounds";
		if ( rounds && winner != "" )
		{
			var side = winner == "Red" ? m.Red : m.Blue;
			side.Score++;
		}
		var over = !rounds || MatchWon( m );   // what the best players count: a match, not each of its rounds
		m.Verdict = winner == "" ? "Draw" : m.Teams ? $"{winner} team wins{(over ? "" : " the round")}" : $"{NameOf( winner )} wins";
		var fighting = m.Room.Players;
		// a round won alone against bots is practice, a private one is between friends
		if ( over && fighting.Count > 1 && !m.Private )
		{
			foreach ( var p in fighting )
			{
				var f = _fighters[p.SteamId];
				if ( f.Out && f.Deaths == 0 ) continue;   // rounds: came in during the last one
				if ( p.SteamId == winner || (m.Teams && f.Team == winner) ) _data.Wins[p.SteamId] = Count( _data.Wins, p.SteamId ) + 1;
			}
			SaveData( _data );
			Broadcast( $"Arena ({ModeTitle( m.Mode )}): <color=#ffd200><b>{m.Verdict}</b></color>." );
		}
		if ( over )
		{
			var scores = new Dictionary<string, int>();
			foreach ( var p in fighting )
			{
				var f = _fighters[p.SteamId];
				scores[p.SteamId] = m.Teams ? (f.Team == winner ? 1 : 0) : p.SteamId == winner ? int.MaxValue : m.Mode == "gungame" ? f.Step : f.Kills;
			}
			MatchOver( m.Id, scores );
		}
		foreach ( var name in new List<string>( m.Bodies.Keys ) ) RemoveBody( m, name );
		foreach ( var p in Audience( m ) ) ClearArrows( p );
		m.Star = StarOf( m );
		if ( m.Star == "" ) { Scores( m, true ); return; }
		var round = m.Round;
		// not at once: the one whose death ends the round is still falling, and leaves a corpse
		After( 0.5f, () => { if ( round == m.Round && _matches.Contains( m ) ) StartCam( m ); } );
		After( 0.5f + CamSeconds, () => { if ( round == m.Round && _matches.Contains( m ) ) EndCam( m ); } );
	}

	/// <summary>Who everyone watches: the winner, or the fighter of the winning team still in the round who killed last. "": a bot won, or nobody else is there to see it.</summary>
	string StarOf( ArenaMatch m )
	{
		var star = "";
		if ( Audience( m ).Count < 2 ) return star;
		var last = -1f;
		foreach ( var p in m.Room.Players )
		{
			var f = _fighters[p.SteamId];
			if ( f.Out || (m.Teams ? f.Team : p.SteamId) != m.Winner || f.KilledAt <= last ) continue;
			star = p.SteamId;
			last = f.KilledAt;
		}
		return star;
	}

	/// <summary>Everyone sees the winner live, and nobody can act: the winner stands there empty-handed (CanHoldItem), the others watch (CanWatch).</summary>
	void StartCam( ArenaMatch m )
	{
		if ( !_fighters.ContainsKey( m.Star ) ) return;   // they left
		m.Room.WatchFly = null;
		foreach ( var p in m.Room.Players )
		{
			if ( p.IsDead ) Respawn( p );   // a dead player would only watch 2 seconds after their death
			else if ( p.Ghost ) Equip( m, p );
			if ( p.SteamId != m.Star ) { m.Room.Watch( p ); continue; }
			SetFrozen( p, true );
			HoldSlot( p, 0 );
		}
		var kill = _fighters[m.Star].LastKill;
		if ( kill != "" ) kill = $"Last kill: {kill}";
		if ( m.Teams ) kill = kill == "" ? NameOf( m.Star ) : $"{NameOf( m.Star )}. {kill}";
		foreach ( var p in Audience( m ) )
			Notify( p, new PluginNotice { Id = "round", Style = "big", Place = "top", Title = m.Verdict, Text = kill, Color = m.Teams ? TeamColor( m.Winner ) : "#ffd200", Seconds = CamSeconds, Animation = "pop", Sound = Jingle( m, p ), TextCss = "font-size: 22px" } );
	}

	/// <summary>After CamSeconds, or as soon as the winner leaves: everyone is back where they were, then the scores.</summary>
	void EndCam( ArenaMatch m )
	{
		if ( m.Star == "" ) return;
		var star = m.Star;
		m.Star = "";
		m.Room.WatchFly = m.Zone;
		foreach ( var p in m.Room.Players )
		{
			if ( p.SteamId == star )
			{
				SetFrozen( p, false );
				HoldSlot( p, 1 );
			}
			else if ( !_fighters[p.SteamId].Out ) m.Room.Unwatch( p );   // rounds: the fallen until the next one
		}
		Scores( m, false );
	}

	string Jingle( ArenaMatch m, RustPlayer p ) => p.SteamId == m.Winner || (m.Teams && MatchOf( p ) == m && _fighters[p.SteamId].Team == m.Winner) ? "plugin_win" : "plugin_lose";

	/// <summary>The scores of the round that ended, until the next one starts.</summary>
	void Scores( ArenaMatch m, bool sound )
	{
		var rounds = m.Mode == "rounds";
		var over = !rounds || MatchWon( m );
		var pause = over ? _config.BreakSeconds : Math.Min( 4f, _config.BreakSeconds );
		foreach ( var p in Audience( m ) )
		{
			var score = rounds ? $"{Tally( m )}. " : MatchOf( p ) == m ? $"{Score( m, _fighters[p.SteamId] )}. " : "";
			Notify( p, new PluginNotice { Id = "round", Style = "big", Place = "center", Title = m.Verdict, Text = score + (rounds && over ? "Next match in {time}" : "Next round in {time}"),
				Color = m.Teams && m.Winner != "" ? TeamColor( m.Winner ) : "#ffd200", Seconds = pause, Animation = "pop", Sound = sound ? Jingle( m, p ) : "" } );
		}
		var round = m.Round;
		After( pause, () => { if ( round == m.Round && _matches.Contains( m ) ) NewRound( m ); } );
	}

	/// <summary>A fighter fell there; <paramref name="killer"/> is "" when no other fighter did it.</summary>
	void Fell( ArenaMatch m, string victim, string killer, RustLegacy.DamageInfo info, Vector3 at )
	{
		var v = FighterOf( m, victim );
		v.Deaths++;
		v.Streak = 0;
		if ( m.Mode == "randomkit" ) v.Step++;
		if ( killer == "" || killer == victim || m.Break ) return;
		var f = FighterOf( m, killer );
		f.LastKill = string.IsNullOrEmpty( info.Weapon ) ? "" : $"{info.Weapon}, {Meters( info.Attacker.WorldPosition, at )} m";
		f.KilledAt = RealTime.Now;
		if ( m.Mode != "points" ) f.Kills++;   // there only the hits count (Hit)
		f.Streak++;
		var won = _config.KillsToWin > 0 && f.Kills >= _config.KillsToWin;
		if ( m.Mode == "rounds" || m.Mode == "points" ) won = false;   // CheckRound, the clock
		else if ( m.Teams )
		{
			var side = f.Team == "Red" ? m.Red : m.Blue;
			side.Score++;
			won = _config.TeamKillsToWin > 0 && side.Score >= _config.TeamKillsToWin;
			if ( _config.TeamKillsToWin > 1 && side.Score == _config.TeamKillsToWin - 1 ) OneKillLeft( m, $"{f.Team} team", TeamColor( f.Team ) );
		}
		else if ( m.Mode != "gungame" && _config.KillsToWin > 1 && f.Kills == _config.KillsToWin - 1 ) OneKillLeft( m, NameOf( killer ), "#ff9030" );
		if ( m.Mode == "gungame" )
		{
			f.Step++;
			won = f.Step >= _config.GunGameLevels.Count;
			if ( !won && HasBody( m, killer ) )
			{
				EquipBot( m.Bodies[killer], BotKit( m, f ) );
				Sparkle( m.Bodies[killer].GameObject );
			}
			if ( info.Weapon == _config.GunGameKnife && v.Step > 0 ) v.Step--;
		}
		if ( !won ) Reward( m, killer, f );
		var image = ItemImage( info.Weapon, true );
		foreach ( var p in Audience( m ) )
		{
			Notify( p, new PluginNotice { Style = "kill", Title = NameOf( killer ), Text = NameOf( victim ), Icon = image == "" ? "close" : image, Seconds = 4f,
				Color = m.Teams ? TeamColor( f.Team ) : p.SteamId == killer ? "#ccff00" : "#c0c0c0", TextCss = m.Teams ? $"color: {TeamColor( v.Team )};" : p.SteamId == victim ? "color: #ff5040;" : "" } );
			if ( f.Streak == 3 || f.Streak == 5 || f.Streak == 10 )
				Notify( p, new PluginNotice { Id = "streak", Style = "big", Place = "top", Title = $"{f.Streak} in a row", Text = NameOf( killer ), Color = "#ff9030", Seconds = 3f, Animation = "pop", Sound = f.Streak == 3 ? "plugin_streak_1" : f.Streak == 5 ? "plugin_streak_2" : "plugin_streak_3",
					TitleCss = "font-size: 40px", TextCss = "font-size: 24px" } );
		}
		if ( won ) EndRound( m, m.Teams ? f.Team : killer );
	}

	/// <summary>A kill: a medkit and the attachment of their streak, or full health and the next weapon of the gun game. Nothing for the dead and the ghosts.</summary>
	void Reward( ArenaMatch m, string id, ArenaFighter f )
	{
		var last = m.Mode == "gungame" && f.Step == _config.GunGameLevels.Count - 1;
		if ( last ) foreach ( var other in Audience( m ) )
			Notify( other, new PluginNotice { Id = "last", Style = "banner", Place = "top", Title = $"{NameOf( id )} is on the last weapon", Text = CurrentKit( m, f ).Name, Icon = "warning", Color = "#ff9030", Seconds = 4f, Sound = "plugin_alarm" } );
		foreach ( var p in m.Room.Players )
		{
			if ( p.SteamId != id || p.IsDead || p.Ghost ) continue;
			if ( m.Mode == "gungame" )
			{
				Heal( p );
				Equip( m, p );
				Sparkle( p.GameObject );
				var image = ItemImage( CurrentKit( m, f ).Name, true );
				if ( !last ) Notify( p, new PluginNotice { Id = "level", Title = CurrentKit( m, f ).Name, Text = $"Weapon {f.Step + 1} / {_config.GunGameLevels.Count}", Icon = image == "" ? "my_location" : image, Color = "#ccff00", Seconds = 3f, Sound = "plugin_level" } );
				return;
			}
			if ( _config.KillItem != "" ) Give( p, _config.KillItem );
			foreach ( var streak in _config.Streaks )
				if ( streak.Kills == f.Streak && FitMod( p, streak.Mod ) )
					Notify( p, new PluginNotice { Id = "mod", Title = $"{f.Streak} kills in a row", Text = $"{streak.Mod}, until you die", Icon = "center_focus_strong", Color = m.Teams ? TeamColor( f.Team ) : "#ccff00", Seconds = 5f } );
		}
	}

	/// <summary>The ten best players of all time, with their rounds won.</summary>
	void Top( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Arena: best players", Icon = "emoji_events", Color = "#ff5040", Wide = true };
		menu.Stats.Add( new PluginMenuStat { Label = "Your kills", Value = Count( _data.Kills, p.SteamId ).ToString(), Icon = "my_location" } );
		menu.Stats.Add( new PluginMenuStat { Label = "Your rounds won", Value = Count( _data.Wins, p.SteamId ).ToString(), Icon = "emoji_events" } );
		if ( _data.Kills.Count == 0 ) menu.Text = "No arena kill yet.";
		// plain loops: the script engine does not infer LINQ lambdas over KeyValuePair
		var left = new List<string>( _data.Kills.Keys );
		var first = 1;
		for ( var rank = 1; rank <= 10 && left.Count > 0; rank++ )
		{
			var best = left[0];
			foreach ( var id in left ) if ( _data.Kills[id] > _data.Kills[best] ) best = id;
			left.Remove( best );
			if ( rank == 1 ) first = Math.Max( 1, _data.Kills[best] );
			menu.Buttons.Add( new PluginMenuButton
			{
				Label = $"{rank}.  {(_data.Names.ContainsKey( best ) ? _data.Names[best] : best)}", Description = Count( _data.Wins, best ) == 1 ? "1 round won" : $"{Count( _data.Wins, best )} rounds won", Note = _data.Kills[best] == 1 ? "1 kill" : $"{_data.Kills[best]} kills",
				Icon = rank == 1 ? "emoji_events" : "person", Color = rank == 1 ? "#ffd700" : rank == 2 ? "#c0c0c0" : rank == 3 ? "#cd7f32" : "",
				Bar = (float)_data.Kills[best] / first, Selected = best == p.SteamId,
			} );
		}
		ShowMenu( p, menu );
	}

	// ------------------------------------------------------------------ hooks

	public override void OnPlayerConnected( RustPlayer player )
	{
		SetButton( player, "menu", "Arena", "/arena", 3 );
		GiveOld( player );
	}

	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "arena" && !IsAdmin( player ) ? "Leave the arena first: /arena leave" : null;

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		Forget( player );
		m.Room.Remove( player );
		Left( m );
	}

	/// <summary>Nobody is hurt in the first seconds at a spawn point nor between two rounds, nor by a teammate. Fighting works even with
	/// rl_pvp 0. The island and the other matches cannot touch this one: it has its own room.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		if ( Protected( m, victim.SteamId ) ) return false;
		var attacker = IdOf( m, info.Attacker );
		if ( m.Mode == "points" && Hit( m, victim.SteamId, attacker, info, victim.Health, victim.Inventory.ArmorProtection( info.Type ) ) )
		{
			Down( m, victim, info );
			ClearArrows( victim );
			Equip( m, victim );
			SendToSpawn( m, victim );
			Notify( victim, new PluginNotice { Id = "back", Title = "No resistance left", Text = "You start again somewhere else", Icon = "shield", Color = "#ff9030", Seconds = 4f } );
			return false;
		}
		if ( attacker == "" || attacker == victim.SteamId ) return null;
		if ( SameTeam( m, attacker, victim.SteamId ) ) return false;
		if ( !Grazes( m, info ) ) return true;
		victim.TakeDamage( Mortal( info ) );
		return false;
	}

	/// <summary>gungame: the Pick Axe kills in one blow, whatever the health and the armor. A lighter blow comes again as a deadly one.</summary>
	bool Grazes( ArenaMatch m, RustLegacy.DamageInfo info ) => m.Mode == "gungame" && info.Weapon == _config.GunGameKnife && info.Amount < 1000000f;
	RustLegacy.DamageInfo Mortal( RustLegacy.DamageInfo info )
	{
		info.Amount = 1000000f;
		return info;
	}

	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		var attacker = IdOf( m, info.Attacker );
		var may = attacker != "" && !Protected( m, bot.PluginName ) && !SameTeam( m, attacker, bot.PluginName );
		if ( may && Grazes( m, info ) )
		{
			bot.TakeDamage( Mortal( info ) );
			return false;
		}
		if ( !may || m.Mode != "points" || !Hit( m, bot.PluginName, attacker, info, bot.Health, BotArmor( info.Type ) ) ) return may;
		var name = bot.PluginName;
		Fell( m, name, attacker, info, bot.WorldPosition );
		RemoveBody( m, name );   // a new body somewhere else, as a player is teleported
		SpawnBody( m, name );
		return false;
	}

	/// <summary>points: steals a point for a bullet, a blow or a blast; the pellets of one shot, which come together, count once. Answers whether it takes
	/// all the resistance left (the host is about to take that damage off their health, with the same armor).</summary>
	bool Hit( ArenaMatch m, string victim, string attacker, RustLegacy.DamageInfo info, float resistance, float armor )
	{
		// a bleeding has its attacker too, but it is no hit
		var wound = info.Amount > 0f && (info.Type == RustLegacy.DamageType.Bullet || info.Type == RustLegacy.DamageType.Melee || info.Type == RustLegacy.DamageType.Explosion);
		var v = FighterOf( m, victim );
		if ( wound && attacker != "" && attacker != victim && (v.HitBy != attacker || RealTime.Now - v.HitAt > 0.02f) )
		{
			v.HitBy = attacker;
			v.HitAt = RealTime.Now;
			v.Kills--;
			FighterOf( m, attacker ).Kills++;
		}
		return RustLegacy.Protection.Apply( info.Amount, armor ) >= resistance;
	}

	/// <summary>The protection of the arena's armor, as HostileBot.TakeDamage adds it up.</summary>
	float BotArmor( RustLegacy.DamageType type )
	{
		var total = 0f;
		foreach ( var item in _config.Armor )
		{
			var def = ItemDatabase.Find( item.Item );
			if ( def != null && def.ArmorSlot != ArmorSlot.None ) total += def.ProtectionFor( type );
		}
		return total;
	}

	/// <summary>The winner only, at the end of a round. rounds: who is out sees their own team only. Who came from the island to watch sees everyone.</summary>
	public override bool CanWatch( RustPlayer watcher, RustPlayer target )
	{
		var m = MatchOf( target );
		if ( m == null ) return true;
		if ( m.Star != "" ) return target.SteamId == m.Star;
		return m.Mode != "rounds" || MatchOf( watcher ) != m || SameTeam( m, watcher.SteamId, target.SteamId );
	}

	/// <summary>The winner everyone watches takes nothing in hand: frozen, they could still shoot.</summary>
	public override bool? CanHoldItem( RustPlayer player, ItemDefinition item )
	{
		var m = MatchOf( player );
		return m != null && m.Star == player.SteamId ? false : null;
	}

	public override bool? CanBotTarget( HostileBot bot, RustPlayer player )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		return MatchOf( player ) == m && !Protected( m, player.SteamId ) && !SameTeam( m, bot.PluginName, player.SteamId );
	}

	// the kit stays in the arena
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;

	/// <summary>A player fell, or lost all their resistance (points).</summary>
	void Down( ArenaMatch m, RustPlayer player, RustLegacy.DamageInfo info )
	{
		var killer = IdOf( m, info.Attacker );
		// all time: players only
		if ( !m.Private && killer != player.SteamId && _fighters.ContainsKey( killer ) ) _data.Kills[killer] = Count( _data.Kills, killer ) + 1;
		Fell( m, player.SteamId, killer, info, player.WorldPosition );
		SaveData( _data );
	}

	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		Down( m, player, info );
		if ( m.Mode == "rounds" && !m.Waiting )
		{
			_fighters[player.SteamId].Out = true;
			m.Room.Watch( player );
			CheckRound( m );
			if ( !m.Break ) Notify( player, new PluginNotice { Id = "out", Title = "You are out", Text = "Watch your team until the next round", Icon = "visibility", Color = TeamColor( _fighters[player.SteamId].Team ), Seconds = 6f } );
			return;
		}
		_fighters[player.SteamId].ArmedAt = RealTime.Now + _config.RespawnDelay;
		After( Math.Min( 1.2f, _config.RespawnDelay ), () => { if ( MatchOf( player ) == m && player.IsDead ) Respawn( player ); } );
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return;
		bot.Inventory.Clear();   // no bag
		m.BackAt[bot.PluginName] = m.Mode == "rounds" ? float.MaxValue : RealTime.Now + _config.RespawnDelay;   // rounds: NewRound
		m.Bodies.Remove( bot.PluginName );
		Fell( m, bot.PluginName, IdOf( m, info.Attacker ), info, bot.WorldPosition );
		CheckRound( m );
	}

	public override Vector3? OnPlayerRespawn( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return null;
		return SpawnFor( m, player.SteamId );
	}

	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		var f = _fighters[player.SteamId];
		if ( f.Out )   // something else than the next round made them respawn (a wipe)
		{
			player.Inventory.Clear();
			m.Room.Watch( player );
			return;
		}
		if ( m.Star != "" ) { Equip( m, player ); return; }   // StartCam: armed for when it ends, no ghost
		LookAt( player, m.Center + Vector3.Up * 60f );
		var wait = f.ArmedAt - RealTime.Now;
		SetGhost( player, true );
		if ( wait < 0.2f ) { Arm( m, player ); return; }
		player.Inventory.Clear();
		SetHud( player, "ghost", new PluginHudBlock { X = 50, Y = 30, Look = "pill", Row = true, Icon = "hourglass_top", IconSize = 20, Color = m.Teams ? TeamColor( f.Team ) : "#ccff00", Text = "Back in the fight in <b>{time}</b>", Countdown = wait } );
		After( wait, () => Arm( m, player ) );
	}

	/// <summary>The end of their time as a ghost; not of an earlier one, when they died again, nor once a new round armed them.</summary>
	void Arm( ArenaMatch m, RustPlayer p )
	{
		if ( MatchOf( p ) != m || p.IsDead || !p.Ghost || RealTime.Now < _fighters[p.SteamId].ArmedAt - 0.3f ) return;
		Equip( m, p );
		m.SpawnedAt[p.SteamId] = RealTime.Now;
	}

	/// <summary>Who shoots can be shot.</summary>
	public override void OnAttack( RustPlayer player, ItemDefinition item )
	{
		var m = MatchOf( player );
		if ( m != null ) m.SpawnedAt.Remove( player.SteamId );
	}
}
