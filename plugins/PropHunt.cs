// PropHunt: hide as a barrel, a crate or a stack of tires while the hunters look for you, /prophunt to play. One hunter for four
// players, blind while the others hide. Shooting a real object costs a hunter health, a hit gives some back. Roles change each round,
// and who is out watches the others until then. The hidden ones make a noise now and then, and can taunt. Each side sees its own team.
// Bots can fill a match: hidden ones stand still and sometimes move, hunters search the props one by one and make mistakes. With them one
// player is enough.
// Several matches run at once, even in the same place: each has its own room (PluginRoom), that the island and the other matches
// never see, hear or touch. It opens when the match starts: until then, those who joined go on with their survival.
// The game keeps your own inventory, health and position while you play, and gives them back however you leave.
// Whoever creates a match picks its place: a rad town, an open field, one at random or a vote of those who wait. Small scenes fill it
// (oil drums on a pallet, a workshop, a camp), never the same twice, and you hide as one of the things they are made of.
// Admins: /prophunt here adds a place where they stand, first choice of the next matches (/prophunt random: no more), /prophunt start
// (alone too: practice), /prophunt stop.
// Install: copy this file into the server's data folder, plugins/PropHunt.cs. Settings: plugins/config/PropHunt.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class PropHuntConfig
{
	/// <summary>Matches at the same time, with those that wait for players.</summary>
	public int MaxMatches { get; set; } = 8;
	/// <summary>Players choose the place, the rounds and their length of a match they create; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	/// <summary>The match starts by itself with this many players (2 at least).</summary>
	public int MinPlayers { get; set; } = 3;
	public int MaxPlayers { get; set; } = 20;
	/// <summary>Bots fill a match up to this many players; who creates one can change it. 0: no bots.</summary>
	public int Bots { get; set; } = 8;
	/// <summary>Bots in all the matches together.</summary>
	public int MaxBots { get; set; } = 24;
	/// <summary>A bot hunter's aim, 0 (poor) to 1 (deadly), and its chances to see through a prop it looks at.</summary>
	public float BotAccuracy { get; set; } = 0.35f;
	public float BotFinds { get; set; } = 0.5f;
	public float LobbySeconds { get; set; } = 30f;
	/// <summary>Meters from the middle of the field to its wall.</summary>
	public float Radius { get; set; } = 40f;
	public int Rounds { get; set; } = 4;
	public float HideSeconds { get; set; } = 25f;
	public float RoundMinutes { get; set; } = 3f;
	/// <summary>Objects of the scenes put in the field, 200 at most.</summary>
	public int Decoys { get; set; } = 110;
	/// <summary>Times a player can change prop in a round.</summary>
	public int Changes { get; set; } = 3;
	/// <summary>A hidden player makes a noise about this often, 5 seconds at least; a taunt of their own starts the wait again.</summary>
	public float TauntSeconds { get; set; } = 30f;
	/// <summary>Seconds between two taunts of their own (/prophunt taunt), 1 at least.</summary>
	public float TauntCooldown { get; set; } = 4f;
	public string TauntSound { get; set; } = "chicken_flee";
	/// <summary>A hidden player hears their heart when a hunter is this close, twice as fast at half of it; 0: never.</summary>
	public float HeartMeters { get; set; } = 12f;
	public string Gun { get; set; } = "MP5A4";
	public string Ammo { get; set; } = "9mm Ammo";
	/// <summary>Health a shot at a real object of the scenes costs the hunter (the ground, a wall or another hunter: nothing), and what a hit gives back.</summary>
	public float ShotCost { get; set; } = 3f;
	public float HitGain { get; set; } = 12f;
	/// <summary>What people hide as, when the scenes have some: models of the game about as big as a player, whose hitboxes stay inside.</summary>
	public List<string> Props { get; set; } = new List<string> { "barrelred", "barrelgreen", "barrelwhiterust1", "barrel_a1_01", "barrel_a2_01", "tirestack1", "tire_a1_02", "woodboxlarge", "furnace", "repairbench" };
	/// <summary>Against the walls, or in the open: model, meters from the wall, meters along it, yaw, height on the piece before it (room.Dress).</summary>
	public List<string> Scenes { get; set; } = new List<string>
	{
		// oil drums, some on a pallet
		"pallet 1.2 0 4; barrelred 0.8 0.45 0 0.19; barrelgreen 0.8 -0.45 40 0.19; barrelred 1.65 0.4 80 0.19; barrelwhiterust1 0.6 1.7; tirestack1 0.8 -1.9",
		"barrelgreen 0.55 0; barrelgreen 0.55 0.95 50; barrelwhiterust1 0.6 -0.95 120; barrel_a1_01 1.45 0.45 200",
		"barrel_a2_01 0.55 0; barrel_a1_01 0.6 0.95 70; barrelred 0.6 2.1; woodbox 0.8 -1.4 90",
		// a garage
		"tirestack1 0.85 0; tire_a1_02 0.85 1.5 60; tirestack1 0.9 -1.5 140; barrel_a2_01 2.1 0.7",
		"workbench 0.55 0 90; repairbench 0.55 1.5 90; tirestack1 0.85 -1.5; barrel_a1_01 0.6 2.8",
		// a delivery
		"longpallet 1.1 0 90; woodboxlarge 1.1 0.75 90 0.19; barrelred 1.1 -1 0 0.19; barrelgreen 0.6 2.6; woodbox 0.8 -2.9 80",
		"pallet 1.2 0; pallet 1.2 0 12 0.23; pallet 1.2 0 -7 0.46; barrelgreen 0.6 1.7; tire_a1_02 0.85 -1.9",
		"spool_a1_01 1.5 0; barrelwhiterust1 0.7 1.9; tirestack1 0.9 -2.1",
		// someone lives here
		"woodboxlarge 0.75 0 90; woodboxlarge 0.75 2.3 90; woodbox 0.85 -1.8 90; woodbox 0.85 -1.8 78 0.57",
		"furnace 0.85 0 90; furnace 0.85 1.6 90; woodpile 1.7 -2.5 90; barrelred 2.4 1.2",
		"singlebed 0.85 0 90; barrelwhiterust1 0.6 1.8; woodbox 0.8 -2 90; campfire 2.9 0.4",
		"campfire 2.6 0; sleepingbaga 1.9 2.2 20; sleepingbaga 2.6 -2.3 75; woodboxlarge 0.8 0 90; furnace 0.9 -2 90; repairbench 0.6 2.1 90",
	};
}

/// <summary>What a player had, kept here before the game did it (PluginRoom.Add, aside).</summary>
public class PropHuntOld
{
	public List<WorldSave.SlotData> Inventory { get; set; } = new List<WorldSave.SlotData>();
	public long Wipe { get; set; }
}

public class PropHuntData
{
	public bool Placed { get; set; }
	public Vector3 Field { get; set; }
	/// <summary>SteamID → what an older version of this plugin still owes them.</summary>
	public Dictionary<string, PropHuntOld> Kept { get; set; } = new Dictionary<string, PropHuntOld>();
}

/// <summary>A player or a bot.</summary>
public class PropHuntPlayer
{
	/// <summary>Null for a bot.</summary>
	public RustPlayer P { get; set; }
	/// <summary>A bot's name, "" for a player.</summary>
	public string Bot { get; set; } = "";
	/// <summary>Null while the bot is out, or a hunter who waits.</summary>
	public HostileBot Body { get; set; }
	/// <summary>RealTime until which the bots know this prop is someone.</summary>
	public float SeenUntil { get; set; }
	/// <summary>RealTime of the last hit on someone hidden: that shot is free.</summary>
	public float HitAt { get; set; } = -1f;
	/// <summary>RealTime of the last shot at a real object.</summary>
	public float WrongAt { get; set; } = -1f;
	/// <summary>Where it was a second ago: a prop that moves is seen.</summary>
	public Vector3 Last { get; set; }
	/// <summary>A hidden bot: RealTime it changes place. A bot hunter: RealTime it has looked enough at Suspect.</summary>
	public float NextAt { get; set; }
	/// <summary>A bot hunter: the prop it goes to, a real one or someone; null: none. And those it already looked at.</summary>
	public GameObject Suspect { get; set; }
	public List<GameObject> Looked { get; set; } = new List<GameObject>();
	/// <summary>Shots it still wastes on Suspect.</summary>
	public int Shots { get; set; }
	public bool Hunter { get; set; }
	/// <summary>Rounds as a hunter: who has the fewest is next.</summary>
	public int Hunts { get; set; }
	public bool Out { get; set; }
	public int Points { get; set; }
	public int Changes { get; set; }
	/// <summary>RealTime of the next noise they make by themselves, and from which they may taunt again.</summary>
	public float TauntAt { get; set; }
	public float TauntFrom { get; set; }
	public int Outside { get; set; }
}

/// <summary>One match, from its first player to its scoreboard. Never saved.</summary>
public class PropHuntMatch
{
	/// <summary>The time of day picked for it (SkyFields), null: the day.</summary>
	public Dictionary<string, string> Sky { get; set; }
	public string Id { get; set; } = "";
	public bool Private { get; set; }
	/// <summary>An evening of Party plays it: they are all there.</summary>
	public bool Together { get; set; }
	public int Rounds { get; set; }
	public float RoundMinutes { get; set; }
	/// <summary>"Random" until it starts; Vote: those who wait choose.</summary>
	public string Place { get; set; } = "Random";
	public PlaceVote Vote { get; set; }
	public Vector3 Center { get; set; }
	/// <summary>SteamIDs of those who joined, until it starts.</summary>
	public List<string> Waiting { get; set; } = new List<string>();
	/// <summary>RealTime of the start, 0: not enough players.</summary>
	public float StartsAt { get; set; }
	/// <summary>Null until it starts.</summary>
	public PluginRoom Room { get; set; }
	public PluginTeam Hunters { get; set; }
	public PluginTeam Hidden { get; set; }
	/// <summary>SteamID → who plays.</summary>
	public Dictionary<string, PropHuntPlayer> In { get; set; } = new Dictionary<string, PropHuntPlayer>();
	/// <summary>Bots join until there are this many players.</summary>
	public int Fill { get; set; }
	/// <summary>The bots, by name.</summary>
	public Dictionary<string, PropHuntPlayer> Bots { get; set; } = new Dictionary<string, PropHuntPlayer>();
	/// <summary>The real ones of what people hide as, and their models, the common ones more often.</summary>
	public List<GameObject> Decoys { get; set; } = new List<GameObject>();
	public List<string> Kinds { get; set; } = new List<string>();
	/// <summary>The outlines of the props that won the round (Reveal).</summary>
	public List<string> Glows { get; set; } = new List<string>();
	/// <summary>"" (waits for players), "hide", "hunt" or "break" (between two rounds).</summary>
	public string State { get; set; } = "";
	public int Round { get; set; }
	/// <summary>Started alone by an admin: hidden in odd rounds, hunter in even ones.</summary>
	public bool Practice { get; set; }
	/// <summary>End of the state (RealTime).</summary>
	public float Until { get; set; }
}

public class PropHunt : RustPlugin
{
	const string Accent = "#ccff00";
	const string HunterColor = "#ff5040";
	const string ServerField = "Server field";
	const string OpenField = "Open field";

	public override string Description => "Hide as a barrel or a crate while the hunters look for you, then swap. /prophunt";

	PropHuntConfig _config;
	PropHuntData _data;
	readonly List<PropHuntMatch> _matches = new List<PropHuntMatch>();
	int _lastId;
	/// <summary>SteamID → the card that player sees: sent again only when it changes.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>RealTime of the last call for players.</summary>
	float _saidAt = -1000f;
	readonly List<string> _names = new List<string> { "Bones", "Rusty", "Viper", "Gravel", "Moose", "Ghost", "Dagger", "Tank", "Pixel", "Scrap", "Wolf", "Nails" };

	public override string TileNote( RustPlayer player )
	{
		var waiting = 0;
		var playing = 0;
		foreach ( var m in _matches ) { waiting += m.Waiting.Count; playing += m.In.Count; }
		return waiting > 0 ? $"{waiting} waiting" : playing > 0 ? $"{playing} playing" : "";
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<PropHuntConfig>();
		_config.MinPlayers = Math.Max( 2, _config.MinPlayers );
		_config.Radius = Math.Clamp( _config.Radius, 15f, 150f );
		_config.TauntSeconds = Math.Clamp( _config.TauntSeconds, 5f, 600f );
		_config.TauntCooldown = Math.Clamp( _config.TauntCooldown, 1f, 60f );
		if ( _config.Props.Count == 0 ) _config.Props.Add( "barrelred" );
		_data = LoadData<PropHuntData>();
		AddCommand( "prophunt", OnCommand, "Prop hunt", false, "join | leave | change | taunt" );
		AddTile( new PluginTile { Label = "Prop Hunt", Command = "/prophunt", Icon = "inventory_2", Category = "Play", Description = "Hide as an object, or hunt them" } );
		List();
		foreach ( var p in Players.ToList() ) GiveOld( p );
		Every( 1f, Tick );
	}

	/// <summary>The match this player plays in, null: none.</summary>
	PropHuntMatch MatchOf( RustPlayer p )
	{
		if ( p != null ) foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) ) return m;
		return null;
	}

	/// <summary>The match this player waits for, null: none.</summary>
	PropHuntMatch WaitingFor( RustPlayer p )
	{
		foreach ( var m in _matches ) if ( m.Waiting.Contains( p.SteamId ) ) return m;
		return null;
	}

	string RandomProp( PropHuntMatch m ) => m.Kinds[Game.Random.Int( 0, m.Kinds.Count - 1 )];
	string PathOf( string model ) => $"models/legacy/{model}/{model}.vmdl";
	List<string> Places()
	{
		var list = PlaceNames;
		list.Add( OpenField );
		if ( _data.Placed ) list.Insert( 0, ServerField );
		return list;
	}

	/// <summary>Players and bots.</summary>
	List<PropHuntPlayer> All( PropHuntMatch m )
	{
		var list = new List<PropHuntPlayer>( m.In.Values );
		foreach ( var f in m.Bots.Values ) list.Add( f );
		return list;
	}

	string Short( string name ) => (name.Length > 16 ? name.Substring( 0, 16 ) : name).Replace( "|", " " );
	string NameOf( PropHuntPlayer f ) => f.P != null ? f.P.DisplayName : f.Bot;
	/// <summary>In the round, with a body.</summary>
	bool Alive( PropHuntPlayer f ) => !f.Out && (f.P != null ? !f.P.IsDead : f.Body != null && f.Body.IsValid());
	/// <summary>Only for one who is alive.</summary>
	GameObject BodyOf( PropHuntPlayer f ) => f.P != null ? f.P.GameObject : f.Body.GameObject;
	/// <summary>With bots, one player is enough.</summary>
	int Needed( PropHuntMatch m ) => m.Fill > 1 ? 1 : _config.MinPlayers;

	int Left( PropHuntMatch m, bool hunters )
	{
		var n = 0;
		foreach ( var f in All( m ) ) if ( f.Hunter == hunters && !f.Out ) n++;
		return n;
	}

	// ------------------------------------------------------------------ the Games window

	/// <summary>Prop Hunt in the Games window, with the server's settings as first choices.</summary>
	void List()
	{
		var fields = new List<PluginMenuField>();
		fields.Add( PlaceField( Places(), ServerField, true ) );
		fields.Add( new PluginMenuField { Id = "rounds", Label = "Rounds", Type = "slider", Min = 1f, Max = Math.Max( 10f, (float)_config.Rounds ), Value = _config.Rounds.ToString() } );
		fields.Add( new PluginMenuField { Id = "minutes", Label = "Minutes to find them", Type = "slider", Min = 1f, Max = Math.Max( 10f, _config.RoundMinutes ), Step = 0.5f, Value = _config.RoundMinutes.ToString() } );
		fields.Add( new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They join until there are this many players", Type = "slider", Min = 0, Max = _names.Count, Value = _config.Bots.ToString() } );
		fields.AddRange( SkyFields() );
		ListGame( new PluginGameInfo
		{
			Title = "Prop Hunt", Command = "prophunt", Icon = "inventory_2", Color = Accent, Description = $"Hide as an object, or find the ones that are not. {(_config.Bots > 1 ? "Bots fill the match." : $"It starts by itself with {_config.MinPlayers} players.")} You lose nothing.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, Fields = fields, MinPlayers = _config.Bots > 1 ? 1 : _config.MinPlayers, MaxPlayers = _config.MaxPlayers,
			Pages = new List<PluginTile> { new PluginTile { Label = "Settings", Icon = "settings", Command = "/prophunt settings", AdminOnly = true } },
		} );
	}

	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
		{
			var waits = m.State == "";
			list.Add( new PluginMatch { Id = m.Id, Place = m.Vote != null ? "Vote" : m.Place, State = waits ? $"waiting {m.Waiting.Count} / {Needed( m )}" : $"round {m.Round} / {m.Rounds}" + (m.Bots.Count == 0 ? "" : m.Bots.Count == 1 ? ", 1 bot" : $", {m.Bots.Count} bots"),
				Players = waits ? m.Waiting.Count : m.In.Count, MaxPlayers = _config.MaxPlayers, Closed = !waits, Private = m.Private, MayStart = Held( m ) && m.Waiting[0] == player.SteamId,
				Inside = m.Waiting.Contains( player.SteamId ) || m.In.ContainsKey( player.SteamId ), Room = m.Room } );
		}
		return list;
	}

	public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate )
	{
		var why = Refusal( player );
		if ( why != "" ) { Reply( player, why ); return; }
		var m = NewMatch();
		m.Private = isPrivate;
		m.Sky = options;
		m.Place = options["place"];
		if ( m.Place == "Vote" ) m.Vote = new PlaceVote( Places() );
		string typedRounds = options["rounds"];   // a typed word: the script engine wants it for an out argument
		int rounds;
		if ( int.TryParse( typedRounds, out rounds ) ) m.Rounds = rounds;
		string fill = options["bots"];
		int bots;
		if ( int.TryParse( fill, out bots ) ) m.Fill = bots;
		string typedMinutes = options["minutes"];
		float minutes;
		if ( float.TryParse( typedMinutes, out minutes ) ) m.RoundMinutes = minutes;
		Register( player, m );
		if ( !isPrivate ) Invite( player, m );
	}

	public override void OnMatchJoin( RustPlayer player, PluginMatch match )
	{
		var why = Refusal( player );
		if ( why != "" ) { Reply( player, why ); return; }
		foreach ( var m in _matches ) if ( m.Id == match.Id ) { Register( player, m ); return; }
	}

	public override void OnMatchLeave( RustPlayer player )
	{
		var waits = WaitingFor( player );
		var m = MatchOf( player );
		if ( waits != null )
		{
			Unregister( player, waits );
			if ( waits.Waiting.Count == 0 ) Close( waits );
			else Lobby( waits );
			Reply( player, "You left the match." );
		}
		else if ( m != null )
		{
			TakeOut( player, m );
			Reply( player, "Back with your things." );
			CheckRound( m );
		}
		else Reply( player, "You are not playing." );
	}

	// ------------------------------------------------------------------ commands

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "join" ) PlayGame( p );
		else if ( what == "leave" ) OnMatchLeave( p );
		else if ( what == "change" ) Change( p );
		else if ( what == "taunt" ) Taunt( p );
		else if ( what == "vote" ) Vote( p, cmd.Arg( 1 ) );
		else if ( what == "" || !IsAdmin( p ) ) ShowGames( p );
		else if ( what == "here" || what == "random" )
		{
			if ( what == "here" )
			{
				if ( RoomOf( p ) != null ) { Reply( p, "Leave the game first, then type it where the field should be." ); return; }
				_data.Field = p.WorldPosition;
			}
			_data.Placed = what == "here";
			SaveData( _data );
			List();
			Reply( p, _data.Placed ? "The next matches are here." : "The next matches pick a place at random." );
		}
		else if ( what == "start" ) ForceStart( p );
		else if ( what == "stop" ) Stop( p );
		else Settings( p );
	}

	void Settings( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Prop Hunt settings", Icon = "settings", Color = Accent, Text = "The field is for the next matches: those in the list do not change." };
		menu.Buttons.Add( new PluginMenuButton { Group = "Field", Label = "Where I stand now", Icon = "my_location", Selected = _data.Placed, Command = "/prophunt here" } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Field", Label = "Random place", Icon = "casino", Selected = !_data.Placed, Command = "/prophunt random" } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Matches", Label = "Start now", Description = "The match that waits, or a practice alone", Icon = "play_arrow", Command = "/prophunt start" } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Matches", Label = "Stop", Description = "The match you play or watch, otherwise all of them", Icon = "stop", Command = "/prophunt stop" } );
		ShowMenu( p, menu );
	}

	/// <summary>The match this admin waits for, or a public one; nobody waits: a practice alone.</summary>
	void ForceStart( RustPlayer p )
	{
		var m = WaitingFor( p );
		foreach ( var other in _matches ) if ( m == null && other.State == "" && !other.Private ) m = other;
		if ( m == null )
		{
			var why = Refusal( p );
			if ( why != "" ) { Reply( p, why ); return; }
			m = NewMatch();
			Register( p, m );
		}
		Start( m, true );
	}

	void Stop( RustPlayer p )
	{
		var room = RoomOf( p );
		var here = room != null && _matches.Any( x => x.Room == room );
		var stopped = 0;
		foreach ( var m in _matches.ToList() )
		{
			if ( m.State == "" || (here && m.Room != room) ) continue;
			End( m );
			stopped++;
		}
		Reply( p, stopped == 0 ? "No match is running." : stopped == 1 ? "Match stopped." : $"{stopped} matches stopped." );
	}

	// ------------------------------------------------------------------ before the start

	/// <summary>A match with the server's settings.</summary>
	PropHuntMatch NewMatch()
	{
		_lastId++;
		var m = new PropHuntMatch { Id = _lastId.ToString(), Place = _data.Placed ? ServerField : "Random", Rounds = _config.Rounds, RoundMinutes = _config.RoundMinutes, Fill = _config.Bots };
		_matches.Add( m );
		return m;
	}

	void Register( RustPlayer p, PropHuntMatch m )
	{
		m.Waiting.Add( p.SteamId );
		Lobby( m );
		if ( m.Vote != null ) ShowVote( p, m.Vote, "/prophunt vote", Accent );
	}

	/// <summary>With a number: their choice. Without: the choices again.</summary>
	void Vote( RustPlayer p, string number )
	{
		var m = WaitingFor( p );
		if ( m == null || m.Vote == null ) { Reply( p, "No vote now." ); return; }
		var place = m.Vote.Cast( p.SteamId, number );
		if ( place == "" ) { ShowVote( p, m.Vote, "/prophunt vote", Accent ); return; }
		Reply( p, $"Your vote: <b>{place}</b>. <b>/prophunt vote</b> to change it." );
		if ( OnlyBots( m ) ) m.StartsAt = 0f;   // nobody else to wait for
		Lobby( m );
	}

	/// <summary>Everyone here has joined and voted: only bots are missing.</summary>
	bool OnlyBots( PropHuntMatch m ) => m.Fill > 1 && Players.Count() <= m.Waiting.Count && (m.Vote == null || m.Vote.AllVoted( m.Waiting ));

	void Unregister( RustPlayer p, PropHuntMatch m )
	{
		m.Waiting.Remove( p.SteamId );
		RemoveHud( p, "lobby" );
		StartCard( p, 0 );
	}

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
			Lobby( m );
		}
		return null;
	}

	/// <summary>A private match waits for its friends: who opened it starts it, or 3 minutes do.</summary>
	bool Held( PropHuntMatch m ) => m.Private && !m.Together && m.StartsAt > RealTime.Now + 5f;

	/// <summary>Who waits changed: the countdown, and what they see of it.</summary>
	void Lobby( PropHuntMatch m )
	{
		var enough = m.Waiting.Count >= Needed( m );
		if ( !enough ) m.StartsAt = 0f;
		else if ( m.StartsAt == 0f ) m.StartsAt = RealTime.Now + (OnlyBots( m ) ? 5f : m.Together ? 10f : m.Private ? 180f : _config.LobbySeconds);
		foreach ( var p in Players )
		{
			if ( !m.Waiting.Contains( p.SteamId ) ) continue;
			StartCard( p, Held( m ) && m.Waiting[0] == p.SteamId ? m.Waiting.Count : 0, m.StartsAt - RealTime.Now );
			SetHud( p, "lobby", new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "inventory_2", IconSize = 20, Row = true, Color = Accent,
				Text = Held( m ) ? $"Prop Hunt, private game: {m.Waiting.Count} here" : enough ? "Prop Hunt in <b>{time}</b>, " + (m.Waiting.Count == 1 ? "1 player" : $"{m.Waiting.Count} players") : $"Prop Hunt: {m.Waiting.Count} / {Needed( m )} players, {Needed( m ) - m.Waiting.Count} more needed",
				Countdown = enough ? Math.Max( 1f, m.StartsAt - RealTime.Now ) : 0f } );
		}
	}

	/// <summary>Calls for players, once a minute at most: joining and leaving in a loop must not fill the chat.</summary>
	void Invite( RustPlayer by, PropHuntMatch m )
	{
		if ( RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		var text = $"<b>{by.DisplayName}</b> wants to play <color={Accent}>Prop Hunt</color>.";
		Broadcast( $"{text} <b>/prophunt join</b> to play." );
		foreach ( var p in Players )
			if ( p != by && !p.IsDead && Playing( p ) == "" && RoomOf( p ) == null ) Notify( p, new PluginNotice { Id = "invite", Title = "Prop Hunt", Text = text, Icon = "inventory_2", Color = Accent, Seconds = 12f, Accept = $"/games join prophunt {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
	}

	/// <summary>Why this player cannot come in now; "" when they can.</summary>
	string Refusal( RustPlayer p )
	{
		var why = CannotPlay( p );
		if ( why != "" ) return why;
		var blocked = CallPlugin( "RaidBlock", "blocked", p.SteamId );
		return blocked == null || blocked == "" || blocked == "0" ? "" : "Not during a raid.";
	}

	// ------------------------------------------------------------------ the match

	void Start( PropHuntMatch m, bool forced )
	{
		m.StartsAt = 0f;
		var ready = new List<RustPlayer>();
		foreach ( var p in Players.ToList() )
		{
			if ( !m.Waiting.Contains( p.SteamId ) ) continue;
			var why = Refusal( p );
			if ( why == "" ) { ready.Add( p ); continue; }
			Unregister( p, m );
			Reply( p, $"You are out of the Prop Hunt match. {why}" );
		}
		if ( ready.Count < (forced ? 1 : Needed( m )) )
		{
			foreach ( var p in ready ) Reply( p, "Not enough players any more." );
			if ( ready.Count == 0 ) Close( m );
			else Lobby( m );   // they still wait
			return;
		}
		if ( m.Vote != null ) m.Place = m.Vote.Winner( m.Waiting );
		m.Vote = null;
		foreach ( var p in ready ) Unregister( p, m );
		m.Room = CreateRoom( $"Prop Hunt {m.Id}" );
		if ( m.Room == null || !PickField( m ) )
		{
			foreach ( var p in ready ) Reply( p, "No open field was found. An admin can place one: /prophunt here" );
			Close( m );
			return;
		}
		// also hides from a hunter the arrow of a friend (the server's teams) who is a prop
		m.Room.SetSky( m.Sky );
		m.Room.SetGrass( true );
		m.Room.NoWear = true;
		m.Room.EndlessAmmo = true;
		m.Hunters = m.Room.AddTeam( "Hunters", HunterColor );
		m.Hidden = m.Room.AddTeam( "Props", Accent );
		var field = m.Room.AddZone( "field", m.Center, _config.Radius, 150f );
		field.Wall = Accent;
		field.WallStyle = "grid";
		field.WallDistance = 20f;
		field.Solid = "both";
		field.NoRadiation = true;
		foreach ( var prop in m.Room.Dress( m.Center, _config.Radius * 0.95f, _config.Scenes, _config.Decoys ) )
		{
			SetPropHealth( prop, 1000000f );   // never broken: OnPropDamaged tells who shoots a real object
			var model = prop.GetComponent<PluginProp>().Asset;
			foreach ( var name in _config.Props )
			{
				if ( PathOf( name ) != model ) continue;
				m.Decoys.Add( prop );
				m.Kinds.Add( name );
			}
		}
		if ( m.Kinds.Count == 0 ) m.Kinds.AddRange( _config.Props );
		foreach ( var p in ready )
		{
			if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); continue; }   // the game keeps their things and gives them back
			CloseMenu( p );
			SetCompass( p, true );   // where their team is
			m.In[p.SteamId] = new PropHuntPlayer { P = p };
		}
		var free = _config.MaxBots;
		foreach ( var other in _matches ) free -= other.Bots.Count;
		for ( var i = 0; i < Math.Min( Math.Min( free, _names.Count ), m.Fill - m.In.Count ); i++ ) m.Bots[$"{_names[i]}"] = new PropHuntPlayer { Bot = _names[i] };
		m.Practice = ready.Count + m.Bots.Count == 1;
		StartRound( m );
		CheckRound( m );
	}

	bool PickField( PropHuntMatch m )
	{
		m.Place = PickPlace( m.Place, Places() );
		m.Center = _data.Field;
		if ( m.Place == ServerField ) return true;
		var town = FindPlace( m.Place );
		if ( town != null ) { m.Center = town.Value; return true; }
		for ( var i = 0; i < 30; i++ )
		{
			var spot = m.Room.FreeSpot( RustGameManager.FindSpawnPosition( Scene ), 250f );
			if ( spot == null ) continue;
			m.Center = spot.Value;
			return true;
		}
		return false;
	}

	void StartRound( PropHuntMatch m )
	{
		m.Round++;
		m.State = "hide";
		Reveal( m, false );
		m.Until = RealTime.Now + _config.HideSeconds;
		var all = All( m );
		foreach ( var f in all ) f.Hunter = false;
		var hunters = m.Practice ? (m.Round + 1) % 2 : Math.Max( 1, all.Count / 4 );
		for ( var i = 0; i < hunters; i++ )
		{
			PropHuntPlayer next = null;
			foreach ( var f in all ) if ( !f.Hunter && (next == null || f.Hunts < next.Hunts) ) next = f;
			if ( next == null ) break;
			next.Hunter = true;
			next.Hunts++;
		}
		foreach ( var f in all )
		{
			f.Out = false;
			f.SeenUntil = 0f;
			f.Changes = _config.Changes;
			f.TauntAt = m.Until + Game.Random.Float( 0.5f, 1f ) * _config.TauntSeconds;
			if ( f.P == null ) { PutBot( m, f ); continue; }
			if ( f.P.IsDead ) Respawn( f.P );   // OnPlayerRespawned gives the role
			else
			{
				m.Room.Unwatch( f.P );
				SetRole( m, f );
				f.P.Teleport( f.Hunter ? FarSpot( m ) : Spot( m ) );
			}
			Notify( f.P, new PluginNotice { Id = "hunt", Style = "banner", Place = "top", Title = f.Hunter ? "You are a hunter" : "Hide", Text = f.Hunter ? "Shooting a real object costs health" : $"The hunters come in {(int)_config.HideSeconds} seconds", Icon = f.Hunter ? "my_location" : "inventory_2", Color = Accent, Seconds = 7f, Sound = "plugin_start" } );
		}
	}

	Vector3 Spot( PropHuntMatch m )
	{
		var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.5f );
		return (spot == null ? m.Center : spot.Value) + Vector3.Up * 10f;
	}

	/// <summary>Far outside the wall: the hunters while the others hide (the black screen goes away with the HUD).</summary>
	Vector3 FarSpot( PropHuntMatch m )
	{
		var spot = m.Room.FreeSpot( m.Center + Rotation.FromYaw( Game.Random.Float( 0f, 360f ) ).Forward * (_config.Radius + 150f) * 39.37f, 20f );
		return spot == null ? Spot( m ) : spot.Value + Vector3.Up * 10f;
	}

	/// <summary>A hunter: the gun, held blind until the hunt. The others: a prop, bare hands.</summary>
	void SetRole( PropHuntMatch m, PropHuntPlayer f )
	{
		var p = f.P;
		p.Inventory.Clear();
		p.Health = p.MaxHealth;
		p.Bleeding = 0f;
		if ( f.Hunter ) m.Hunters.Add( p );
		else m.Hidden.Add( p );
		SetDisguise( p, f.Hunter ? "" : PathOf( RandomProp( m ) ) );
		SetFrozen( p, f.Hunter && m.State == "hide" );
		HideKeys( p );
		if ( !f.Hunter )
		{
			SetButton( p, "taunt", "Taunt", "/prophunt taunt", 4 );
			SetButton( p, "change", "Change prop", "/prophunt change", 3 );
			ShowKeys( f );
			return;
		}
		if ( m.State == "hide" ) SetHud( p, "blind", new PluginHudBlock { X = 50, Y = 50, Blind = true, Color = Accent, Text = "They are hiding: <b>{time}</b>", Countdown = Math.Max( 1f, m.Until - RealTime.Now ), Animation = "none", Css = "width: 6000px; height: 4000px; font-size: 34px; background-color: #050505; justify-content: center; align-items: center;" } );
		var gun = ItemDatabase.Find( _config.Gun );
		if ( gun != null ) p.Inventory.Give( gun, 1, gun.ClipSize );
		Give( p, _config.Ammo, 500 );
		HoldSlot( p, 1 );
	}

	/// <summary>What a hidden player can do, on their screen as long as they hide.</summary>
	void ShowKeys( PropHuntPlayer f )
	{
		SetHud( f.P, "keys", new PluginHudBlock { X = 0, Y = 50, Look = "card", Color = Accent, Rows = new List<string> { $"Taunt|{KeyOf( f.P, "taunt" )}", $"Change prop ({f.Changes} left)|{KeyOf( f.P, "change" )}" } } );
	}

	/// <summary>The key their button got, by the game's default one, and the command: a key another plugin has stays its own, and the host does not know one the
	/// player changed.</summary>
	string KeyOf( RustPlayer p, string what )
	{
		foreach ( var line in p.PluginButtons )
		{
			var button = PluginButton.Parse( line );
			if ( button.Id == $"{Name}.{what}" && button.Key > 0 ) return $"<b>{"HJKN".Substring( button.Key - 1, 1 )}</b> or /prophunt {what}";
		}
		return $"/prophunt {what}";
	}

	void HideKeys( RustPlayer p )
	{
		RemoveButton( p, "taunt" );
		RemoveButton( p, "change" );
		RemoveHud( p, "keys" );
		RemoveHud( p, "noise" );
	}

	// ------------------------------------------------------------------ bots

	/// <summary>A new body: hidden as a prop, or a hunter with the gun once the hunt is on.</summary>
	void PutBot( PropHuntMatch m, PropHuntPlayer f )
	{
		RemoveBot( f.Body );
		f.Body = null;
		f.Suspect = null;
		f.Looked.Clear();
		if ( f.Hunter && m.State == "hide" ) return;
		var kit = new Dictionary<string, int>();
		if ( f.Hunter )
		{
			kit[_config.Gun] = 1;
			kit[_config.Ammo] = 500;
		}
		DefineBot( new PluginBot { Name = f.Bot, Behavior = "fighter", Kit = kit, Range = _config.Radius, Accuracy = _config.BotAccuracy, Team = "hunt" } );
		f.Body = m.Room.SpawnBot( f.Bot, Spot( m ), Game.Random.Float( 0f, 360f ) );
		if ( f.Body == null ) return;
		f.Body.Home = m.Center;
		f.Body.Field = m.Room.FindZone( "field" );   // the wall only stops players
		f.Body.GoTo = f.Body.WorldPosition;
		// its side sees it as one of theirs, and has no hit marker on it
		if ( f.Hunter ) m.Hunters.Add( f.Body );
		else m.Hidden.Add( f.Body );
		f.Body.Team = "hunt";   // Add gave it the side's name: hidden bots would be shot at sight (LeadBots)
		if ( f.Hunter ) return;
		f.Body.Rush = true;   // it never fights
		SetDisguise( f.Body, PathOf( RandomProp( m ) ) );
		Hide( m, f );
	}

	/// <summary>To another place, where it stays a while.</summary>
	void Hide( PropHuntMatch m, PropHuntPlayer f )
	{
		Vector3? spot = null;
		if ( m.Decoys.Count > 0 ) spot = m.Room.FreeSpot( m.Decoys[Game.Random.Int( 0, m.Decoys.Count - 1 )].WorldPosition, 2.5f );   // among its kind
		if ( spot == null ) spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.9f );
		if ( spot != null ) f.Body.GoTo = spot.Value;
		f.NextAt = RealTime.Now + Game.Random.Float( 40f, 100f );
	}

	float Apart( GameObject a, GameObject b ) => a.WorldPosition.Distance( b.WorldPosition ) / 39.37f;

	/// <summary>Every second of the hunt.</summary>
	void LeadBots( PropHuntMatch m )
	{
		foreach ( var f in All( m ) )
		{
			if ( f.Hunter || !Alive( f ) ) continue;
			var at = BodyOf( f ).WorldPosition;
			var moves = at.Distance( f.Last ) > 40f;
			f.Last = at;
			foreach ( var h in m.Bots.Values )
				if ( h.Hunter && Alive( h ) && moves && Apart( h.Body.GameObject, BodyOf( f ) ) < 25f && Game.Random.Float( 0f, 1f ) < _config.BotFinds ) f.SeenUntil = RealTime.Now + 8f;
			if ( f.P != null ) continue;
			// the hunters' team: they leave it alone until one of them sees through it
			f.Body.Team = RealTime.Now < f.SeenUntil ? "seen" : "hunt";
			if ( RealTime.Now >= f.NextAt ) Hide( m, f );
		}
		foreach ( var f in m.Bots.Values ) if ( f.Hunter && Alive( f ) ) Search( m, f );
	}

	/// <summary>One prop after the other, the nearest first: a look, then nothing, a few wasted shots, or someone.</summary>
	void Search( PropHuntMatch m, PropHuntPlayer f )
	{
		if ( f.Shots > 0 && f.Suspect != null && f.Suspect.IsValid() )
		{
			if ( f.Body.ShootAt( f.Suspect.WorldPosition + Vector3.Up * 20f ) ) f.Shots--;
			return;
		}
		if ( f.Suspect == null || !f.Suspect.IsValid() )
		{
			f.Suspect = Nearest( m, f );
			if ( f.Suspect == null ) { f.Looked.Clear(); return; }
			f.Looked.Add( f.Suspect );
			f.NextAt = RealTime.Now + 20f;   // it gives up on one it cannot reach
		}
		var way = (f.Body.WorldPosition - f.Suspect.WorldPosition).WithZ( 0f );
		f.Body.GoTo = f.Suspect.WorldPosition + way.Normal * 120f;
		if ( way.Length < 200f && f.NextAt > RealTime.Now + 2.5f ) f.NextAt = RealTime.Now + Game.Random.Float( 1f, 2.5f );
		if ( RealTime.Now < f.NextAt ) return;
		if ( way.Length < 200f )
		{
			var someone = false;
			foreach ( var other in All( m ) )
			{
				if ( other.Hunter || !Alive( other ) || BodyOf( other ) != f.Suspect ) continue;
				someone = true;
				if ( Game.Random.Float( 0f, 1f ) < _config.BotFinds ) other.SeenUntil = RealTime.Now + 10f;
			}
			if ( !someone && Game.Random.Int( 0, 5 ) == 0 ) { f.Shots = Game.Random.Int( 1, 3 ); return; }
		}
		f.Suspect = null;
	}

	GameObject Nearest( PropHuntMatch m, PropHuntPlayer f )
	{
		var props = new List<GameObject>( m.Decoys );
		foreach ( var other in All( m ) ) if ( !other.Hunter && Alive( other ) ) props.Add( BodyOf( other ) );
		GameObject best = null;
		foreach ( var prop in props )
			if ( prop != null && prop.IsValid() && !f.Looked.Contains( prop ) && (best == null || Apart( prop, f.Body.GameObject ) < Apart( best, f.Body.GameObject )) ) best = prop;
		return best;
	}

	PropHuntMatch MatchOf( HostileBot bot )
	{
		foreach ( var m in _matches ) if ( bot.PluginName != null && m.Bots.ContainsKey( bot.PluginName ) && m.Bots[bot.PluginName].Body == bot ) return m;
		return null;
	}

	/// <summary>The player or bot behind an attack, null: nobody of this match.</summary>
	PropHuntPlayer FighterOf( PropHuntMatch m, GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		var bot = attacker.Components.GetInAncestorsOrSelf<HostileBot>();
		if ( bot != null ) return MatchOf( bot ) == m ? m.Bots[bot.PluginName] : null;
		var player = PlayerOf( attacker );
		return MatchOf( player ) == m ? m.In[player.SteamId] : null;
	}

	public override bool? CanBotTarget( HostileBot bot, RustPlayer player )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		return m.State == "hunt" && m.Bots[bot.PluginName].Hunter && MatchOf( player ) == m && !m.In[player.SteamId].Hunter && !m.In[player.SteamId].Out && RealTime.Now < m.In[player.SteamId].SeenUntil;
	}

	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		return m == null ? null : m.State == "hunt" && Hits( FighterOf( m, info.Attacker ), m.Bots[bot.PluginName] );
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return;
		bot.Inventory.Clear();   // no bag
		Fell( m, m.Bots[bot.PluginName], info );
	}

	/// <summary>A hunter hits a hidden one: that shot costs nothing, and pays for missed ones.</summary>
	bool Hits( PropHuntPlayer by, PropHuntPlayer victim )
	{
		if ( by == null || !by.Hunter || by.Out || victim.Hunter || victim.Out ) return false;
		by.HitAt = RealTime.Now;
		if ( by.P != null ) by.P.Health = Math.Min( by.P.MaxHealth, by.P.Health + _config.HitGain );
		victim.SeenUntil = RealTime.Now + 10f;
		return true;
	}

	/// <summary>Out until the next round.</summary>
	void Fell( PropHuntMatch m, PropHuntPlayer f, RustLegacy.DamageInfo info )
	{
		f.Out = true;
		var by = FighterOf( m, info.Attacker );
		var found = by != null && by != f;
		if ( found ) by.Points++;
		foreach ( var other in m.In.Values )
			Notify( other.P, new PluginNotice { Title = other == f ? "You are out" : found ? $"{NameOf( by )} found {NameOf( f )}" : $"{NameOf( f )} is out", Text = other == f ? "Watch the others until the next round" : "", Icon = f.Hunter ? "my_location" : "inventory_2", Color = Accent, Seconds = 5f, Sound = found ? "plugin_coin" : "" } );
		// only bots are left: nobody waits three minutes for them
		if ( m.State == "hunt" && m.In.Values.All( x => x.Out ) ) m.Until = Math.Min( m.Until, RealTime.Now + 10f );
		After( 0f, () => { if ( _matches.Contains( m ) ) CheckRound( m ); } );
	}

	// ------------------------------------------------------------------ the round

	void Change( RustPlayer p )
	{
		var m = MatchOf( p );
		if ( m == null || (m.State != "hide" && m.State != "hunt") ) { Reply( p, "Only during a round." ); return; }
		var f = m.In[p.SteamId];
		if ( f.Hunter || f.Out || p.IsDead ) { Reply( p, "Only hidden players change." ); return; }
		if ( f.Changes < 1 ) { Reply( p, "No change left in this round." ); return; }
		f.Changes--;
		ShowKeys( f );
		SetDisguise( p, PathOf( RandomProp( m ) ) );
		Notify( p, new PluginNotice { Id = "change", Title = "New prop", Text = $"{f.Changes} left in this round", Icon = "autorenew", Color = Accent, Seconds = 3f } );
	}

	/// <summary>A hidden player makes a noise of their own.</summary>
	void Taunt( RustPlayer p )
	{
		var m = MatchOf( p );
		if ( m == null || (m.State != "hide" && m.State != "hunt") ) { Reply( p, "Only during a round." ); return; }
		var f = m.In[p.SteamId];
		if ( f.Hunter || f.Out || p.IsDead ) { Reply( p, "Only hidden players taunt." ); return; }
		if ( RealTime.Now < f.TauntFrom ) return;   // silent: the key is pressed again and again
		f.TauntFrom = RealTime.Now + _config.TauntCooldown;
		NextNoise( m, f );
		Noise( m, f );
	}

	void Tick()
	{
		foreach ( var m in _matches.ToList() )
		{
			if ( m.State != "" ) Play( m );
			else if ( m.StartsAt > 0f && RealTime.Now >= m.StartsAt ) Start( m, false );
		}
		foreach ( var p in Players.ToList() )
		{
			// who stopped watching
			if ( !_shown.ContainsKey( p.SteamId ) ) continue;
			var room = RoomOf( p );
			if ( room != null && _matches.Any( x => x.Room == room ) ) continue;
			RemoveHud( p, "card" );
			_shown.Remove( p.SteamId );
		}
	}

	/// <summary>Every second of a match that started.</summary>
	void Play( PropHuntMatch m )
	{
		if ( RealTime.Now >= m.Until )
		{
			if ( m.State == "hide" ) StartHunt( m );
			else if ( m.State == "hunt" ) EndRound( m, false );
			else if ( m.Round >= m.Rounds ) { End( m ); return; }
			else StartRound( m );
		}
		var field = m.Room.FindZone( "field" );
		foreach ( var f in new List<PropHuntPlayer>( m.In.Values ) )
		{
			if ( !m.Room.Has( f.P ) ) { OnMatchLeave( f.P ); return; }   // something else took them out of the room
			// another plugin's teleport, asked for before the start: back to the match (3 s: a teleport takes a moment to show here)
			f.Outside = f.Out || f.P.IsDead || (f.Hunter && m.State == "hide") || field == null || field.Contains( f.P.WorldPosition ) ? 0 : f.Outside + 1;
			if ( f.Outside >= 3 ) { f.Outside = 0; f.P.Teleport( Spot( m ) ); }
			if ( m.State == "hunt" && !f.Hunter && !f.Out && !f.P.IsDead ) Heart( m, f.P );
			ShowCard( m, f.P, f );
		}
		if ( m.State == "hunt" ) { Noises( m ); LeadBots( m ); }
		foreach ( var p in m.Room.Watchers ) if ( !m.In.ContainsKey( p.SteamId ) ) ShowCard( m, p, null );
	}

	/// <summary>Hidden players and bots make a noise now and then, each after its own wait and at its own moment of the second: not all at once.</summary>
	void Noises( PropHuntMatch m )
	{
		foreach ( var f in All( m ) )
		{
			if ( f.Hunter || !Alive( f ) || RealTime.Now < f.TauntAt ) continue;
			NextNoise( m, f );
			NoiseSoon( m, f );
		}
	}

	void NoiseSoon( PropHuntMatch m, PropHuntPlayer f ) => After( Game.Random.Float( 0f, 0.9f ), () =>
	{
		if ( _matches.Contains( m ) && m.State == "hunt" && All( m ).Contains( f ) && !f.Hunter && Alive( f ) ) Noise( m, f );
	} );

	void NextNoise( PropHuntMatch m, PropHuntPlayer f ) => f.TauntAt = (m.State == "hunt" ? RealTime.Now : m.Until) + _config.TauntSeconds * Game.Random.Float( 0.8f, 1.2f );

	/// <summary>Heard from where they are, fainter with the distance, up to one and a half times the radius of the field.</summary>
	void Noise( PropHuntMatch m, PropHuntPlayer f )
	{
		m.Room.PlaySound( _config.TauntSound, BodyOf( f ).WorldPosition + Vector3.Up * 30f, _config.Radius * 1.5f );
		ShowNoise( m, f );
	}

	/// <summary>A hidden player sees their next noise come.</summary>
	void ShowNoise( PropHuntMatch m, PropHuntPlayer f )
	{
		if ( f.P != null && m.State == "hunt" ) SetHud( f.P, "noise", new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "volume_up", IconSize = 20, Row = true, Color = Accent, Text = "You make a noise in <b>{time}</b>", Countdown = Math.Max( 1f, f.TauntAt - RealTime.Now ) } );
	}

	/// <summary>Between two rounds, everyone sees through the walls those still hidden: the winners, themselves included.</summary>
	void Reveal( PropHuntMatch m, bool show )
	{
		// of everyone: some left the match or stopped watching meanwhile
		foreach ( var p in Players.ToList() ) foreach ( var id in m.Glows ) RemoveGlow( p, id );
		m.Glows.Clear();
		if ( !show ) return;
		foreach ( var f in All( m ) )
		{
			if ( f.Hunter || !Alive( f ) ) continue;
			var id = $"won {m.Id} {(f.P != null ? f.P.SteamId : f.Bot)}";
			m.Glows.Add( id );
			foreach ( var p in m.Room.Players.Concat( m.Room.Watchers ).ToList() ) SetGlow( p, id, BodyOf( f ), new PluginGlow { Color = Accent, Fill = 0.25f, Width = 0.35f, ThroughWalls = true } );
		}
	}

	/// <summary>The card on the right, with their own team for who plays. <paramref name="f"/>: null for who came to watch, who reads no name.</summary>
	void ShowCard( PropHuntMatch m, RustPlayer p, PropHuntPlayer f )
	{
		var rows = new List<string> { $"Hunters|{Left( m, true )}", $"Hidden|{Left( m, false )}" };
		if ( f != null )
		{
			rows.Add( $"My points|<color={Accent}>{f.Points}</color>" );
			AddMates( m, f, rows );
		}
		var title = (m.State == "hide" ? "<b>Hiding</b>" : m.State == "hunt" ? $"<b>Round {m.Round} / {m.Rounds}</b>" : "<b>Next round</b>") + "  {time}";
		var key = $"{m.Id} {m.Round} {title} {string.Join( ";", rows )}";
		if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == key ) return;
		_shown[p.SteamId] = key;
		SetHud( p, "card", new PluginHudBlock { X = 100, Y = 50, Look = "card", Color = Accent, Text = title, Rows = rows, Countdown = Math.Max( 1f, m.Until - RealTime.Now ) } );
	}

	/// <summary>The others of their side, those still in the round first.</summary>
	void AddMates( PropHuntMatch m, PropHuntPlayer me, List<string> rows )
	{
		var mates = new List<PropHuntPlayer>();
		foreach ( var f in All( m ) ) if ( f != me && f.Hunter == me.Hunter && !f.Out ) mates.Add( f );
		foreach ( var f in All( m ) ) if ( f != me && f.Hunter == me.Hunter && f.Out ) mates.Add( f );
		if ( mates.Count > 0 ) rows.Add( "<b>My team</b>|" );
		for ( var i = 0; i < mates.Count && i < 8; i++ )
			rows.Add( $"<color={(mates[i].Out ? "#8a8a8a" : me.Hunter ? HunterColor : Accent)}>{Short( NameOf( mates[i] ) )}</color>|{(!mates[i].Out ? "" : me.Hunter ? "out" : "found")}" );
		if ( mates.Count > 8 ) rows.Add( $"+{mates.Count - 8}|" );
	}

	/// <summary>Every second, for the hidden player alone.</summary>
	void Heart( PropHuntMatch m, RustPlayer p )
	{
		var near = _config.HeartMeters;
		foreach ( var h in All( m ) )
			if ( h.Hunter && Alive( h ) ) near = Math.Min( near, Apart( BodyOf( h ), p.GameObject ) );
		if ( near >= _config.HeartMeters ) return;
		PlaySound( p, "plugin_heart" );
		if ( near < _config.HeartMeters / 2f ) After( 0.5f, () => PlaySound( p, "plugin_heart" ) );
	}

	void StartHunt( PropHuntMatch m )
	{
		m.State = "hunt";
		m.Until = RealTime.Now + m.RoundMinutes * 60f;
		foreach ( var f in m.Bots.Values ) if ( f.Hunter ) PutBot( m, f );
		foreach ( var f in m.In.Values )
		{
			if ( f.Hunter && !f.Out ) { SetFrozen( f.P, false ); RemoveHud( f.P, "blind" ); if ( !f.P.IsDead ) f.P.Teleport( Spot( m ) ); }
			Notify( f.P, new PluginNotice { Id = "hunt", Style = "banner", Place = "top", Title = "The hunt is on", Icon = "my_location", Color = Accent, Seconds = 4f, Sound = "plugin_whistle" } );
			if ( !f.Hunter && Alive( f ) ) ShowNoise( m, f );
		}
	}

	/// <summary>Someone fell or left: a side with nobody left has lost.</summary>
	void CheckRound( PropHuntMatch m )
	{
		if ( m.In.Count == 0 ) { Close( m ); return; }
		if ( m.In.Count + m.Bots.Count == 1 && !m.Practice ) { End( m ); return; }
		if ( m.State != "hide" && m.State != "hunt" ) return;
		if ( m.Practice ? Left( m, true ) + Left( m, false ) == 0 : Left( m, false ) == 0 ) EndRound( m, true );
		else if ( !m.Practice && Left( m, true ) == 0 ) EndRound( m, false );
	}

	void EndRound( PropHuntMatch m, bool found )
	{
		m.State = "break";
		Reveal( m, true );
		m.Until = RealTime.Now + 7f;
		foreach ( var f in m.Bots.Values )
		{
			if ( !f.Hunter && !f.Out ) f.Points += 2;
			if ( Alive( f ) ) f.Body.GoTo = f.Body.WorldPosition;
		}
		foreach ( var f in m.In.Values )
		{
			if ( !f.Hunter && !f.Out ) f.Points += 2;
			RemoveHud( f.P, "blind" );
			HideKeys( f.P );
			ClearArrows( f.P );
			Notify( f.P, new PluginNotice { Id = "hunt", Style = "banner", Place = "top", Title = found ? "The hunters found everyone" : "The props win the round", Text = found ? "" : "+2 points for everyone still hidden", Icon = found ? "my_location" : "inventory_2", Color = Accent, Seconds = 6f, Sound = f.Hunter == found ? "plugin_win" : "plugin_lose" } );
		}
	}

	/// <summary>Everyone home, then the scoreboard.</summary>
	void End( PropHuntMatch m )
	{
		var menu = new PluginMenu { Title = "Prop Hunt", Icon = "emoji_events", Color = Accent, Text = "1 point for each prop found, 2 for each round survived." };
		var left = All( m );
		for ( var rank = 1; rank <= 10 && left.Count > 0; rank++ )
		{
			var best = left[0];
			foreach ( var f in left ) if ( f.Points > best.Points ) best = f;
			left.Remove( best );
			menu.Buttons.Add( new PluginMenuButton { Label = $"{rank}. {NameOf( best )}", Description = best.Points == 1 ? "1 point" : $"{best.Points} points", Icon = rank == 1 ? "emoji_events" : "military_tech", Color = rank == 1 ? "#ffd200" : "" } );
		}
		var scores = new Dictionary<string, int>();
		foreach ( var f in m.In.Values ) scores[f.P.SteamId] = f.Points;
		MatchOver( m.Id, scores );
		menu.Buttons.Add( new PluginMenuButton { Label = "Play again", Icon = "replay", Color = Accent, Bottom = true, Command = "/prophunt join" } );
		foreach ( var f in new List<PropHuntPlayer>( m.In.Values ) ) { TakeOut( f.P, m ); ShowMenu( f.P, menu ); }
		Close( m );
	}

	/// <summary>Its last player is gone. The props and the wall go with the room; who was watching goes back where they were.</summary>
	void Close( PropHuntMatch m )
	{
		_matches.Remove( m );
		Reveal( m, false );
		if ( m.Room != null ) m.Room.Close();
	}

	/// <summary>Out of the room, which puts them back where they were, with their things; their HUD goes.</summary>
	void TakeOut( RustPlayer p, PropHuntMatch m )
	{
		m.In.Remove( p.SteamId );
		_shown.Remove( p.SteamId );
		SetDisguise( p, "" );
		SetFrozen( p, false );
		SetCompass( p, null );
		HideKeys( p );
		RemoveHud( p, "card" );
		RemoveHud( p, "blind" );
		CloseNotice( p, "hunt" );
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
		if ( old.Wipe != 0 && old.Wipe != LastWipe() ) return;
		if ( p.IsDead ) Respawn( p );
		RestoreInventory( p, old.Inventory );
		Reply( p, "Your things from before the game are back." );
	}

	// ------------------------------------------------------------------ hooks

	public override void OnPlayerConnected( RustPlayer player ) => GiveOld( player );

	/// <summary>Who is out sees everyone: they only talk to the other watchers. Who came from the island could leave and tell: the hunters
	/// only, and no free flight over the field.</summary>
	public override bool CanWatch( RustPlayer watcher, RustPlayer target )
	{
		var m = MatchOf( target );
		return m != null && (m.In.ContainsKey( watcher.SteamId ) || m.In[target.SteamId].Hunter);
	}

	/// <summary>No /home or /tpa out of the game.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "prophunt" && !IsAdmin( player ) ? "Leave the game first: /prophunt leave" : null;

	RustPlayer PlayerOf( GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		return attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
	}

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		_shown.Remove( player.SteamId );
		if ( WaitingFor( player ) != null || MatchOf( player ) != null ) OnMatchLeave( player );
	}

	/// <summary>Only a hunter hurts, and only a hidden player. The hit pays for the shots.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		var v = m.In[victim.SteamId];
		if ( m.State != "hunt" || v.Out ) return false;
		if ( info.Attacker == null ) return null;
		return Hits( FighterOf( m, info.Attacker ), v );
	}

	/// <summary>A shot at a real object is paid, once for all its pellets, and a moment later: once it is known that none of them hit someone.</summary>
	public override void OnPropDamaged( GameObject prop, RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null || m.State != "hunt" || !m.In[player.SteamId].Hunter ) return;
		var f = m.In[player.SteamId];
		var shot = RealTime.Now;
		if ( shot - f.WrongAt < 0.05f ) return;
		f.WrongAt = shot;
		After( 0.1f, () => { if ( MatchOf( player ) == m && m.State == "hunt" && !player.IsDead && f.HitAt < shot - 0.05f ) player.TakeDamage( new RustLegacy.DamageInfo( _config.ShotCost, RustLegacy.DamageType.Generic ) ); } );
	}

	/// <summary>Out until the next round: the game makes them a watcher 2 seconds later.</summary>
	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null || m.In[player.SteamId].Out ) return;
		SetFrozen( player, false );
		RemoveHud( player, "blind" );
		HideKeys( player );
		m.Room.Watch( player );
		Fell( m, m.In[player.SteamId], info );
	}

	public override Vector3? OnPlayerRespawn( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return null;
		return m.In[player.SteamId].Hunter && m.State == "hide" ? FarSpot( m ) : Spot( m );
	}

	/// <summary>A new round, or a wipe of the island: who is out goes on watching.</summary>
	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		if ( !m.In[player.SteamId].Out ) { SetRole( m, m.In[player.SteamId] ); return; }
		player.Inventory.Clear();
		m.Room.Watch( player );
	}

	// the gun stays in the match
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
