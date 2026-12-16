// FloorIsLava: lava rises over the island, step by step, and touching it kills. /lava opens the Games window: join a match, watch one, or create
// yours. Everyone starts low with a Rock, in a walled field; crates lie on the way up, and more come above the lava after each rise. A warning says how far
// the next one goes. After the last step the lava never stops. One life: the last one alive wins, the fallen watch.
// A match waits for enough players (2 for a private one), who go on with their survival meanwhile. Several run at once, even in the same
// place: each has its own room (PluginRoom) with its own sea (SetSea, with lava), and the rest of the island keeps its shore.
// Bots can fill a match: they run uphill, empty the crates and fight. With them one player is enough.
// The game puts your own inventory and health aside while you play, and gives them back where you were however you leave.
// Whoever creates a match picks its place: a rad town (its roofs are the last refuge), a hill, or one at random.
// Admins: /lava start starts now, even alone (practice), /lava stop ends the match they are in or watch, else all of them.
// Install: copy this file into the server's data folder, plugins/FloorIsLava.cs. Settings: plugins/config/FloorIsLava.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class LavaItem
{
	public string Item { get; set; } = "";
	public int Amount { get; set; } = 1;
}

/// <summary>A crate that can lie in the field, with everything in it.</summary>
public class LavaCrate
{
	public string Title { get; set; } = "";
	/// <summary>Folder of its model in models/legacy: weaponlootbox, medicallootbox, ammolootbox, boxloot.</summary>
	public string Model { get; set; } = "boxloot";
	/// <summary>2 is found twice as often as 1.</summary>
	public int Weight { get; set; } = 1;
	public List<LavaItem> Items { get; set; } = new List<LavaItem>();
}

public class LavaConfig
{
	/// <summary>Matches at the same time, those that wait for players too.</summary>
	public int MaxMatches { get; set; } = 8;
	/// <summary>Players create matches; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	/// <summary>A public match starts by itself with this many players (2 at least), a private one with 2.</summary>
	public int MinPlayers { get; set; } = 3;
	public int MaxPlayers { get; set; } = 20;
	/// <summary>Bots fill a match up to this many fighters; who creates one can change it. 0: no bots.</summary>
	public int Bots { get; set; } = 8;
	/// <summary>Bots in all the matches together.</summary>
	public int MaxBots { get; set; } = 20;
	/// <summary>0 (poor) to 1 (deadly).</summary>
	public float BotAccuracy { get; set; } = 0.3f;
	public float LobbySeconds { get; set; } = 45f;
	/// <summary>Meters from the middle of the field to its wall.</summary>
	public float Radius { get; set; } = 120f;
	/// <summary>Rises before the last one, which never stops. Each takes the same share of the ground.</summary>
	public int Steps { get; set; } = 7;
	/// <summary>Seconds between two rises.</summary>
	public float CalmSeconds { get; set; } = 25f;
	/// <summary>Seconds a rise takes; a high one takes longer, or nobody would outrun it.</summary>
	public float RiseSeconds { get; set; } = 15f;
	/// <summary>Crates at the start, and more for each fighter.</summary>
	public int Crates { get; set; } = 25;
	public int CratesPerPlayer { get; set; } = 2;
	/// <summary>Crates that come above the next level after each rise.</summary>
	public int CratesPerRise { get; set; } = 5;
	public List<LavaCrate> Loot { get; set; } = new List<LavaCrate>
	{
		new LavaCrate { Title = "MP5A4 crate", Model = "weaponlootbox", Weight = 2, Items = new List<LavaItem> { new LavaItem { Item = "MP5A4" }, new LavaItem { Item = "9mm Ammo", Amount = 40 } } },
		new LavaCrate { Title = "Shotgun crate", Model = "weaponlootbox", Weight = 3, Items = new List<LavaItem> { new LavaItem { Item = "Shotgun" }, new LavaItem { Item = "Shotgun Shells", Amount = 16 } } },
		new LavaCrate { Title = "P250 crate", Model = "weaponlootbox", Weight = 4, Items = new List<LavaItem> { new LavaItem { Item = "P250" }, new LavaItem { Item = "9mm Ammo", Amount = 30 } } },
		new LavaCrate { Title = "Hunter's box", Model = "boxloot", Weight = 5, Items = new List<LavaItem> { new LavaItem { Item = "Hunting Bow" }, new LavaItem { Item = "Arrow", Amount = 15 }, new LavaItem { Item = "Bandage", Amount = 2 } } },
		new LavaCrate { Title = "Ammo box", Model = "ammolootbox", Weight = 2, Items = new List<LavaItem> { new LavaItem { Item = "9mm Ammo", Amount = 40 }, new LavaItem { Item = "Shotgun Shells", Amount = 16 }, new LavaItem { Item = "F1 Grenade", Amount = 2 } } },
		new LavaCrate { Title = "Medical box", Model = "medicallootbox", Weight = 5, Items = new List<LavaItem> { new LavaItem { Item = "Large Medkit" }, new LavaItem { Item = "Bandage", Amount = 3 } } },
		new LavaCrate { Title = "Kevlar box", Model = "boxloot", Weight = 1, Items = new List<LavaItem> { new LavaItem { Item = "Kevlar Helmet" }, new LavaItem { Item = "Kevlar Vest" } } },
		new LavaCrate { Title = "Leather box", Model = "boxloot", Weight = 3, Items = new List<LavaItem> { new LavaItem { Item = "Leather Helmet" }, new LavaItem { Item = "Leather Vest" }, new LavaItem { Item = "Leather Pants" }, new LavaItem { Item = "Leather Boots" } } },
	};
}

public class LavaPlayer
{
	public RustPlayer P { get; set; }
	public int Kills { get; set; }
	/// <summary>Fell: they watch.</summary>
	public bool Out { get; set; }
	/// <summary>Under the next level: told to climb.</summary>
	public bool Low { get; set; }
}

public class LavaBot
{
	public HostileBot Body { get; set; }
	/// <summary>The crate it runs to, null: none.</summary>
	public ItemContainer Crate { get; set; }
	/// <summary>RealTime it gives up on where it goes: a cliff.</summary>
	public float Until { get; set; }
}

public class LavaMatch
{
	public string Id { get; set; } = "";
	/// <summary>Null until the match starts.</summary>
	public PluginRoom Room { get; set; }
	/// <summary>"wait" (for players), "play" or "over".</summary>
	public string State { get; set; } = "wait";
	/// <summary>On invitation: nothing said to the others.</summary>
	public bool Private { get; set; }
	/// <summary>An evening of Party plays it: they are all there.</summary>
	public bool Together { get; set; }
	/// <summary>"Random" until it starts.</summary>
	public string Place { get; set; } = "Random";
	/// <summary>The time of day picked for it (SkyFields), null: the day.</summary>
	public Dictionary<string, string> Sky { get; set; }
	/// <summary>SteamIDs of who waits for the start.</summary>
	public List<string> Queue { get; set; } = new List<string>();
	public Dictionary<string, LavaPlayer> In { get; set; } = new Dictionary<string, LavaPlayer>();
	/// <summary>For MatchOver: minus their place as they fall, gone home since or not; 0 for the winner.</summary>
	public Dictionary<string, int> Scores { get; set; } = new Dictionary<string, int>();
	/// <summary>Bots join until there are this many fighters.</summary>
	public int Fill { get; set; }
	/// <summary>The bots still standing, by name.</summary>
	public Dictionary<string, LavaBot> Bots { get; set; } = new Dictionary<string, LavaBot>();
	public List<ItemContainer> Crates { get; set; } = new List<ItemContainer>();
	/// <summary>Crate id → the color of what it holds.</summary>
	public Dictionary<string, string> Colors { get; set; } = new Dictionary<string, string>();
	/// <summary>Fighters at the start, bots too; 1 is an admin's practice.</summary>
	public int Started { get; set; }
	public Vector3 Center { get; set; }
	/// <summary>Free ground of the field, the lowest first.</summary>
	public List<Vector3> Spots { get; set; } = new List<Vector3>();
	/// <summary>Height of the lava, in meters, at the start and after each rise.</summary>
	public List<float> Levels { get; set; } = new List<float>();
	/// <summary>Rises so far, the one going on too.</summary>
	public int Step { get; set; }
	public bool Rising { get; set; }
	public bool Warned { get; set; }
	/// <summary>End of the wait or of the rise (RealTime), and of the lobby.</summary>
	public float Until { get; set; }
	public float StartsAt { get; set; }
}

public class FloorIsLava : RustPlugin
{
	const string Accent = "#ff8a2a";
	const string Danger = "#ff4b3a";
	const string HillPlace = "Hill";
	/// <summary>Ground looked at in the field: it decides how far each rise goes.</summary>
	const int Survey = 200;
	/// <summary>Spots this near are tried for a way from one to the other.</summary>
	const float WalkMeters = 25f;
	/// <summary>Meters per second the lava never passes during a step, and its pace once it no longer stops.</summary>
	const float FastestRise = 1.5f;
	const float LastRise = 0.4f;
	const float WarningSeconds = 10f;
	/// <summary>The compass and the minimap show this many crates that still hold something, the nearest, within these meters.</summary>
	const int CratesShown = 5;
	const float CrateMeters = 80f;

	public override string Description => "Lava rises over the island and kills: climb, find crates on the way, the last one alive wins. /lava";

	LavaConfig _config;
	readonly List<LavaMatch> _matches = new List<LavaMatch>();
	int _lastId;
	// not those of BattleRoyale: a bot is defined by its name, for every plugin
	readonly List<string> _names = new List<string> { "Ember", "Cinder", "Magma", "Basalt", "Obsidian", "Soot", "Flint", "Pumice", "Blaze", "Coal", "Char", "Kindle", "Flare", "Slag", "Torch", "Crater", "Geyser", "Scorch", "Spark", "Furnace" };
	/// <summary>SteamID → the card that player sees: sent again only when it changes.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>SteamID → the crates on that player's minimap and compass.</summary>
	readonly Dictionary<string, List<string>> _icons = new Dictionary<string, List<string>>();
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
		return waiting > 0 ? $"{waiting} waiting" : standing > 0 ? $"{standing} alive" : "";
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<LavaConfig>();
		_config.MinPlayers = Math.Max( 2, _config.MinPlayers );
		_config.MaxPlayers = Math.Max( _config.MinPlayers, _config.MaxPlayers );
		_config.Steps = Math.Clamp( _config.Steps, 1, 20 );
		_config.Radius = Math.Clamp( _config.Radius, 40f, 400f );
		_config.CalmSeconds = Math.Clamp( _config.CalmSeconds, WarningSeconds + 2f, 600f );
		_config.RiseSeconds = Math.Clamp( _config.RiseSeconds, 5f, 600f );
		AddCommand( "lava", OnCommand, "The Floor is Lava: climb, the last one alive wins", false, "join | leave" );
		AddTile( new PluginTile { Label = "The Floor is Lava", Command = "/lava", Icon = "volcano", Category = "Play", Description = "The lava rises, the last one alive wins" } );
		var fields = new List<PluginMenuField>();
		fields.Add( PlaceField( Places(), "Random", false ) );
		fields.Add( new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They join until there are this many fighters", Type = "slider", Min = 0, Max = _names.Count, Value = _config.Bots.ToString() } );
		fields.AddRange( SkyFields() );
		ListGame( new PluginGameInfo
		{
			Title = "The Floor is Lava", Command = "lava", Icon = "volcano", Color = Accent, Description = "The lava rises step by step and kills. Climb, find weapons on the way, be the last one alive. You lose nothing.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, Fields = fields, MinPlayers = _config.Bots > 1 ? 1 : 2, MaxPlayers = _config.MaxPlayers,
		} );
		Every( 1f, Tick );
	}

	float High( Vector3 at ) => at.z / 39.37f;
	float Flat( Vector3 a, Vector3 b ) => a.WithZ( 0f ).Distance( b.WithZ( 0f ) ) / 39.37f;
	string KillsOf( LavaPlayer f ) => f.Kills == 1 ? "1 kill" : $"{f.Kills} kills";
	/// <summary>Friends start with two; the server's number is for strangers.</summary>
	int Needed( LavaMatch m ) => m.Fill > 1 ? 1 : m.Private ? 2 : _config.MinPlayers;
	/// <summary>Players and bots.</summary>
	int Left( LavaMatch m ) => Standing( m ).Count + m.Bots.Count;
	/// <summary>The lava no longer stops: it is under way, or the next one will be.</summary>
	bool Endless( LavaMatch m ) => Rise( m ) > _config.Steps;
	/// <summary>The rise going on, else the next one.</summary>
	int Rise( LavaMatch m ) => m.Rising ? m.Step : m.Step + 1;
	/// <summary>Until the first rise nobody hurts anybody: everyone starts close to the others, the fight was over before the lava had moved.</summary>
	bool Truce( LavaMatch m ) => m.Step == 0;
	/// <summary>Meters to be above: where that rise ends, or the lava itself when it has no end.</summary>
	float Safe( LavaMatch m ) => Endless( m ) ? m.Room.SeaLevel : m.Levels[Rise( m )];

	List<string> Places()
	{
		var list = PlaceNames;
		list.Add( HillPlace );
		return list;
	}

	/// <summary>The match this player is in, fallen or not, null: none. Out of the room by something else, they already have their own things.</summary>
	LavaMatch MatchOf( RustPlayer p )
	{
		if ( p == null ) return null;
		foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) && m.Room.Has( p ) ) return m;
		return null;
	}

	LavaMatch MatchOf( HostileBot bot )
	{
		foreach ( var m in _matches ) if ( bot != null && bot.PluginName != null && m.Bots.ContainsKey( bot.PluginName ) && m.Bots[bot.PluginName].Body == bot ) return m;
		return null;
	}

	/// <summary>The match this player waits for.</summary>
	LavaMatch QueueOf( string id )
	{
		foreach ( var m in _matches ) if ( m.Queue.Contains( id ) ) return m;
		return null;
	}

	/// <summary>The match whose room this player is in, to play or to watch.</summary>
	LavaMatch SeenBy( RustPlayer p )
	{
		var room = RoomOf( p );
		if ( room == null ) return null;
		foreach ( var m in _matches ) if ( m.Room == room ) return m;
		return null;
	}

	/// <summary>Who sees this match: its players, and those who came to watch.</summary>
	List<RustPlayer> Audience( LavaMatch m )
	{
		var all = m.Room.Players;
		foreach ( var p in m.Room.Watchers ) if ( !all.Contains( p ) ) all.Add( p );
		return all;
	}

	List<LavaPlayer> Standing( LavaMatch m )
	{
		var list = new List<LavaPlayer>();
		foreach ( var f in m.In.Values ) if ( !f.Out ) list.Add( f );
		return list;
	}

	// ------------------------------------------------------------------ the Games window

	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
		{
			var waits = m.Room == null;
			list.Add( new PluginMatch { Id = m.Id, Mode = $"{_config.Steps} rises", Place = waits ? m.Place : $"{m.Place}, {MapCell( m.Center )}",
				State = waits ? $"waiting {m.Queue.Count} / {Needed( m )}" : $"{Left( m )} / {m.Started} alive", Players = waits ? m.Queue.Count : m.In.Count, MaxPlayers = _config.MaxPlayers,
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
		m.Place = options["place"];
		string fill = options["bots"];   // a typed word: the script engine wants it for an out argument
		int bots;
		if ( int.TryParse( fill, out bots ) ) m.Fill = bots;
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
			CheckLeft( m );
		}
		else if ( LeaveQueue( player.SteamId ) )
		{
			Lobby();
			Reply( player, "You left the queue." );
		}
		else Reply( player, "You are not playing." );
	}

	LavaMatch NewMatch()
	{
		_lastId++;
		var m = new LavaMatch { Id = _lastId.ToString(), Fill = _config.Bots };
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
		else if ( what == "start" && IsAdmin( p ) ) StartCommand( p );
		else if ( what == "stop" && IsAdmin( p ) ) StopCommand( p );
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

	// ------------------------------------------------------------------ lobby

	void Join( RustPlayer p, LavaMatch m )
	{
		var why = Refusal( p );
		if ( why != "" ) { Reply( p, why ); return; }
		m.Queue.Add( p.SteamId );
		Reply( p, "You are in the queue. Go on with what you were doing: the match takes you when it starts." );
		if ( m.Queue.Count == 1 && !m.Private ) Invite( p, m );
		Lobby();
	}

	/// <summary>Everyone here has joined: only bots are missing.</summary>
	bool OnlyBots( LavaMatch m ) => m.Fill > 1 && Players.Count() <= m.Queue.Count;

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
	bool Held( LavaMatch m ) => m.Private && !m.Together && m.StartsAt > RealTime.Now + 5f;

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
			SetHud( p, "lobby", new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "volcano", IconSize = 20, Row = true, Color = Accent,
				Text = Held( m ) ? $"The Floor is Lava, private game: {m.Queue.Count} here" : enough ? "The Floor is Lava in <b>{time}</b>, " + (m.Queue.Count == 1 ? "1 player" : $"{m.Queue.Count} players") : $"The Floor is Lava: {m.Queue.Count} / {Needed( m )} players",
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

	/// <summary>Calls for players, once a minute at most: joining and leaving in a loop must not fill the chat.</summary>
	void Invite( RustPlayer by, LavaMatch m )
	{
		if ( RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		var text = $"<b>{by.DisplayName}</b> wants to play <color={Accent}>The Floor is Lava</color>.";
		Broadcast( $"{text} <b>/lava join</b> to play." );
		foreach ( var p in Players )
			if ( p != by && !p.IsDead && Playing( p ) == "" && RoomOf( p ) == null ) Notify( p, new PluginNotice { Id = "invite", Title = "The Floor is Lava", Text = text, Icon = "volcano", Color = Accent, Seconds = 12f, Accept = $"/games join lava {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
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

	void StartMatch( LavaMatch m, bool forced )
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
		m.Queue.Clear();
		m.StartsAt = 0f;
		if ( !enough || !Open( m ) )
		{
			foreach ( var p in ready )
			{
				Reply( p, enough ? "No place was found. Try another one." : "Not enough players any more. You are still in the queue." );
				if ( !enough ) m.Queue.Add( p.SteamId );
			}
			if ( m.Queue.Count == 0 ) _matches.Remove( m );
			Lobby();
			return;
		}
		Lobby();
		m.State = "play";
		var taken = new List<Vector3>();
		foreach ( var p in ready )
		{
			if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); continue; }   // the game keeps their things and gives them back
			CloseMenu( p );
			m.In[p.SteamId] = new LavaPlayer { P = p };
			p.Teleport( StartSpot( m, taken ) + Vector3.Up * 10f );
			Give( p, "Rock" );
		}
		var real = m.In.Count;
		if ( real == 0 ) { Close( m ); return; }
		AddBots( m, real, taken );
		m.Started = real + m.Bots.Count;
		// it comes up around them: a few seconds, the owner of a body has to be there first
		m.Room.SetSea( m.Levels[0], 6f, lava: true );
		m.Until = RealTime.Now + _config.CalmSeconds * 1.5f;
		SpawnCrates( m, _config.Crates + _config.CratesPerPlayer * m.Started );
		m.Room.NotifyAll( new PluginNotice { Id = "lava", Style = "banner", Place = "top", Title = "The Floor is Lava", Text = $"{(m.Started == 1 ? "1 player" : $"{m.Started} players")}{(m.Bots.Count == 1 ? ", 1 is a bot" : m.Bots.Count > 1 ? $", {m.Bots.Count} are bots" : "")}. Find a crate and climb: touching the lava kills. No fighting before it rises", Icon = "volcano", Color = Accent, Seconds = 7f, Sound = "plugin_horn" } );
		if ( real > 1 && !m.Private ) Broadcast( $"<color={Accent}><b>The Floor is Lava</b></color> started in {MapCell( m.Center )} with {real} players. <b>/lava</b> to watch, <b>/lava join</b> for the next one." );
	}

	/// <summary>The room, its field and its wall. False: no place was found.</summary>
	bool Open( LavaMatch m )
	{
		m.Room = CreateRoom( $"The Floor is Lava {m.Id}" );
		if ( m.Room == null ) return false;
		m.Place = PickPlace( m.Place, Places() );
		var town = FindPlace( m.Place );
		if ( town != null ) m.Center = town.Value;
		if ( (town == null && !FindHill( m )) || !PlanLava( m ) )
		{
			m.Room.Close();
			m.Room = null;
			return false;
		}
		var zone = m.Room.AddZone( "field", m.Center, _config.Radius, 400f );
		zone.Wall = Accent;
		zone.WallStyle = "grid";
		zone.WallDistance = 25f;
		zone.Solid = "both";
		zone.NoRadiation = true;
		m.Room.WatchFly = zone;
		m.Room.Cameras.Add( new WatchCamera( Top( m ) + new Vector3( -1200f, 0f, 900f ), 35f, 0f ) );
		m.Room.SetSky( m.Sky );
		m.Room.SetGrass( false );
		m.Room.NoWear = true;
		return true;
	}

	/// <summary>The highest free ground.</summary>
	Vector3 Top( LavaMatch m ) => m.Spots[m.Spots.Count - 1];

	/// <summary>The highest of a few places drawn at random, from its foot to its top, with the field around that top.</summary>
	bool FindHill( LavaMatch m )
	{
		var best = 0f;
		for ( var i = 0; i < 8; i++ )
		{
			var start = m.Room.FreeSpot( RustGameManager.FindSpawnPosition( Scene ), 250f );
			if ( start == null ) continue;
			var top = start.Value;
			var low = High( top );
			for ( var k = 0; k < 12; k++ )
			{
				var spot = m.Room.FreeSpot( start.Value, _config.Radius );
				if ( spot == null ) continue;
				low = Math.Min( low, High( spot.Value ) );
				if ( spot.Value.z > top.z ) top = spot.Value;
			}
			if ( High( top ) - low <= best ) continue;
			best = High( top ) - low;
			m.Center = top;
		}
		return best > 0f;
	}

	/// <summary>Looks at the ground of the field, and sets how far each rise goes: every one covers the same share of it, and the last leaves 3 %.</summary>
	bool PlanLava( LavaMatch m )
	{
		for ( var i = 0; i < Survey; i++ )
		{
			var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.92f );
			if ( spot == null ) continue;
			var at = m.Spots.Count;
			while ( at > 0 && m.Spots[at - 1].z > spot.Value.z ) at--;
			m.Spots.Insert( at, spot.Value );
		}
		if ( m.Spots.Count < 40 ) return false;
		KeepTogether( m );
		var low = High( m.Spots[0] );
		var least = Math.Min( 0.5f, (High( Top( m ) ) - low) / (_config.Steps + 1) );   // flat ground: still a rise to see
		m.Levels.Add( Math.Max( 0f, low - 1f ) );
		for ( var step = 1; step <= _config.Steps; step++ )
		{
			var share = High( m.Spots[(int)((m.Spots.Count - 1) * 0.97f * step / _config.Steps)] );
			// on a flat top the smallest rises added up and covered the marked high ground: each leaves room for those after it
			m.Levels.Add( Math.Min( Math.Max( m.Levels[step - 1] + least, share ), High( Top( m ) ) - least * (_config.Steps - step + 1) ) );
		}
		return true;
	}

	/// <summary>Only the largest part of the field one can walk all over: a summit between cliffs would be the marked high ground, where nobody gets. All
	/// of it when no part is large enough.</summary>
	void KeepTogether( LavaMatch m )
	{
		var left = new List<Vector3>( m.Spots );
		var best = new List<Vector3>();
		while ( left.Count > best.Count )
		{
			var part = new List<Vector3> { left[0] };
			left.RemoveAt( 0 );
			for ( var i = 0; i < part.Count; i++ )
				for ( var j = left.Count - 1; j >= 0; j-- )
				{
					if ( Flat( part[i], left[j] ) > WalkMeters || !Walkable( m, part[i], left[j] ) ) continue;
					part.Add( left[j] );
					left.RemoveAt( j );
				}
			if ( part.Count > best.Count ) best = part;
		}
		if ( best.Count < 40 ) return;
		var kept = new List<Vector3>();
		foreach ( var spot in m.Spots ) if ( best.Contains( spot ) ) kept.Add( spot );   // the lowest first, still
		m.Spots = kept;
	}

	/// <summary>Straight from one to the other, meter by meter: no step up or down steeper than the 45 degrees the bots climb, no wall.
	/// shortcut: a ledge they could hop on counts as a wall, until a hill loses good ground for it.</summary>
	bool Walkable( LavaMatch m, Vector3 from, Vector3 to )
	{
		var steps = (int)Math.Ceiling( Flat( from, to ) );
		var z = from.z;
		for ( var i = 1; i <= steps; i++ )
		{
			var at = Vector3.Lerp( from, to, (float)i / steps ).WithZ( z );
			var hit = RoomTrace.RunIn( Scene.Trace.Ray( at + Vector3.Up * 60f, at + Vector3.Down * 60f ).WithoutTags( "player", "trigger", "animal", "ragdoll" ), m.Room.Id );
			if ( !hit.Hit || hit.StartedSolid || Math.Abs( hit.EndPosition.z - z ) > 39.37f ) return false;
			z = hit.EndPosition.z;
		}
		return Math.Abs( z - to.z ) < 39.37f;   // not under a bridge, nor on a roof
	}

	/// <summary>A place to start: low, but above the first rise, and far from the others.</summary>
	Vector3 StartSpot( LavaMatch m, List<Vector3> taken )
	{
		var low = FirstAbove( m, m.Levels[1] );
		var best = Top( m );
		var far = -1f;
		for ( var i = 0; i < 12; i++ )
		{
			var spot = m.Spots[Game.Random.Int( low, Math.Min( m.Spots.Count - 1, low + m.Spots.Count / 3 ) )];
			var near = 10000f;
			foreach ( var other in taken ) near = Math.Min( near, Flat( other, spot ) );
			if ( near <= far ) continue;
			far = near;
			best = spot;
		}
		taken.Add( best );
		return best;
	}

	/// <summary>The lowest free ground above that height (m.Spots), the highest one when there is none.</summary>
	int FirstAbove( LavaMatch m, float level )
	{
		var i = 0;
		while ( i < m.Spots.Count - 1 && High( m.Spots[i] ) < level + 0.5f ) i++;
		return i;
	}

	/// <summary>By its first item, seen from afar: a gun red, a bow or a tool orange, armor blue, medicine green, the rest (ammo) yellow.</summary>
	string ColorOf( LavaCrate kind )
	{
		var item = kind.Items.Count == 0 ? null : ItemDatabase.Find( kind.Items[0].Item );
		if ( item == null ) return "#ffe640";
		if ( item.IsFirearm && !item.IsBow ) return "#ff3b30";
		if ( item.Kind == ItemKind.Weapon || item.Kind == ItemKind.Tool ) return "#ff9a2e";
		if ( item.ArmorSlot != ArmorSlot.None ) return "#3fa9ff";
		return item.Kind == ItemKind.Medical ? "#4dff6a" : "#ffe640";
	}

	/// <summary>Above the next rise, 4 m from each other: fewer come as the safe ground shrinks.</summary>
	void SpawnCrates( LavaMatch m, int count )
	{
		var total = 0;
		foreach ( var kind in _config.Loot ) total += Math.Max( 0, kind.Weight );
		if ( total == 0 ) return;
		var low = FirstAbove( m, Safe( m ) );
		for ( var i = 0; i < Math.Clamp( count, 0, 150 ); i++ )
		{
			var spot = m.Spots[Game.Random.Int( low, m.Spots.Count - 1 )];
			var free = true;
			foreach ( var other in m.Crates ) if ( other.IsValid() && Flat( other.WorldPosition, spot ) < 4f ) free = false;
			if ( !free ) continue;
			var draw = Game.Random.Int( 1, total );
			foreach ( var kind in _config.Loot )
			{
				draw -= Math.Max( 0, kind.Weight );
				if ( draw > 0 ) continue;
				var crate = m.Room.SpawnLootBag( spot + Vector3.Up * 10f, kind.Title, "", 3600f, 8, $"models/legacy/{kind.Model}/{kind.Model}.vmdl" );
				if ( crate == null ) break;
				m.Crates.Add( crate );
				m.Colors[crate.Id.ToString()] = ColorOf( kind );
				foreach ( var item in kind.Items ) Give( crate, item.Item, item.Amount );
				break;
			}
		}
	}

	// ------------------------------------------------------------------ bots

	void AddBots( LavaMatch m, int real, List<Vector3> taken )
	{
		var room = _config.MaxBots;
		foreach ( var other in _matches ) room -= other.Bots.Count;
		var count = Math.Min( Math.Min( room, _names.Count ), m.Fill - real );
		var rock = new Dictionary<string, int>();
		rock["Rock"] = 1;
		for ( var i = 0; i < count; i++ )
		{
			DefineBot( new PluginBot { Name = _names[i], Behavior = "fighter", Kit = rock, Range = _config.Radius * 2f, Accuracy = _config.BotAccuracy } );
			var bot = m.Room.SpawnBot( _names[i], StartSpot( m, taken ), Game.Random.Float( 0f, 360f ) );
			if ( bot == null ) continue;
			bot.Home = m.Center;
			bot.Field = m.Room.WatchFly;   // the wall only stops players
			m.Bots[_names[i]] = new LavaBot { Body = bot };
		}
	}

	/// <summary>Each second: above the next rise first, then to a crate until it is armed, then around the safe ground. It shoots who it sees on the way,
	/// unless it has to climb.</summary>
	void Lead( LavaMatch m, LavaBot b )
	{
		var bot = b.Body;
		var safe = Safe( m ) + 0.5f;
		var low = High( bot.WorldPosition ) < safe;
		bot.HoldFire = Truce( m );
		bot.Rush = low || bot.Weapon == null || Truce( m );
		if ( b.Crate != null && (!b.Crate.IsValid() || b.Crate.IsEmpty || High( b.Crate.WorldPosition ) < safe) ) b.Crate = null;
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
		if ( Endless( m ) && (low || bot.Weapon != null) ) { bot.GoTo = Top( m ); return; }
		// still on its way to a place that stays safe
		if ( bot.GoTo != null && RealTime.Now < b.Until && Flat( bot.GoTo.Value, bot.WorldPosition ) > 2f && High( bot.GoTo.Value ) >= safe ) return;
		b.Crate = bot.Weapon == null || Game.Random.Int( 0, 2 ) == 0 ? CrateFor( m, bot, safe ) : null;
		var first = FirstAbove( m, Safe( m ) );
		var spot = m.Spots[Game.Random.Int( first, m.Spots.Count - 1 )];
		if ( low ) for ( var i = first; i < m.Spots.Count; i++ ) if ( Flat( m.Spots[i], bot.WorldPosition ) < Flat( spot, bot.WorldPosition ) ) spot = m.Spots[i];
		bot.GoTo = b.Crate != null ? b.Crate.WorldPosition : spot;
		b.Until = RealTime.Now + 15f + Flat( bot.GoTo.Value, bot.WorldPosition ) / 3f;
	}

	/// <summary>The nearest crate that stays safe with something in it, that no other bot runs to; one without a weapon looks for a weapon.</summary>
	ItemContainer CrateFor( LavaMatch m, HostileBot bot, float safe )
	{
		ItemContainer best = null;
		foreach ( var crate in m.Crates )
		{
			if ( !crate.IsValid() || crate.IsEmpty || High( crate.WorldPosition ) < safe ) continue;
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
		return m == null ? null : m.State == "play" && !Truce( m ) && MatchOf( player ) == m && !m.In[player.SteamId].Out;
	}

	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		return m == null ? null : m.State == "play" && (info.Attacker == null || !Truce( m ));
	}

	/// <summary>Its bag holds what it found.</summary>
	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return;
		m.Bots.Remove( bot.PluginName );
		Feed( m, bot.DisplayName, info );
		After( 0f, () => { if ( _matches.Contains( m ) ) CheckLeft( m ); } );
	}

	/// <summary>The kill feed, and the kill of who did it.</summary>
	void Feed( LavaMatch m, string victim, RustLegacy.DamageInfo info )
	{
		var lava = info.Weapon == "Lava";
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
		}
		var icon = lava ? "volcano" : ItemImage( info.Weapon, true );
		m.Room.NotifyAll( new PluginNotice { Style = "kill", Title = lava ? "The lava" : by != "" ? by : "Died", Icon = icon == "" ? "close" : icon, Text = victim, Color = Accent, Seconds = 5f } );
	}

	// ------------------------------------------------------------------ the clock

	void Tick()
	{
		foreach ( var m in _matches.ToList() )
		{
			foreach ( var f in new List<LavaPlayer>( m.In.Values ) )
			{
				if ( m.Room.Has( f.P ) ) continue;
				TakeOut( m, f.P );   // taken out of the room by something else
				CheckLeft( m );
			}
			if ( m.State == "wait" && m.StartsAt > 0f && RealTime.Now >= m.StartsAt ) StartMatch( m, false );
			else if ( m.State == "play" ) Second( m );
		}
		// who stopped watching
		foreach ( var p in Players ) if ( _shown.ContainsKey( p.SteamId ) && SeenBy( p ) == null ) ClearScreen( p );
	}

	void Second( LavaMatch m )
	{
		if ( RealTime.Now >= m.Until ) Next( m );
		else if ( !m.Rising && !m.Warned && RealTime.Now >= m.Until - WarningSeconds ) Warn( m );
		foreach ( var f in Standing( m ) )
		{
			var low = High( f.P.WorldPosition ) < Safe( m ) + 0.2f;
			if ( low == f.Low ) continue;
			f.Low = low;
			if ( low ) SetStatus( f.P, "climb", "The next rise reaches you: climb", Danger, "volcano" );
			else RemoveStatus( f.P, "climb" );
		}
		foreach ( var b in m.Bots.Values ) if ( b.Body != null && b.Body.IsValid() ) Lead( m, b );
		foreach ( var p in Audience( m ) )
		{
			ShowCard( m, p );
			Guide( m, p );
		}
	}

	void Warn( LavaMatch m )
	{
		m.Warned = true;
		var up = (int)Math.Ceiling( Safe( m ) - m.Room.SeaLevel );
		m.Room.NotifyAll( new PluginNotice { Id = "lava", Title = "The lava rises in {time}", Text = Endless( m ) ? "And it will not stop any more" : $"{up} m higher. The marker shows the high ground", Icon = "volcano", Color = Danger, Seconds = WarningSeconds, Progress = true, Sound = "plugin_alarm" } );
	}

	/// <summary>Wait, rise, wait... After the last step the lava rises for good: no match lasts for ever.</summary>
	void Next( LavaMatch m )
	{
		m.Rising = !m.Rising;
		m.Warned = false;
		if ( !m.Rising )
		{
			m.Until = RealTime.Now + _config.CalmSeconds;
			SpawnCrates( m, _config.CratesPerRise );
			return;
		}
		m.Step++;
		if ( m.Step == 1 ) m.Room.NotifyAll( new PluginNotice { Id = "lava", Style = "banner", Place = "top", Title = "Fight", Text = "The lava is rising: be the last one alive", Icon = "volcano", Color = Danger, Seconds = 4f, Sound = "plugin_horn" } );
		var sea = m.Room.SeaLevel;
		var to = Endless( m ) ? sea + 400f : m.Levels[m.Step];
		var seconds = Endless( m ) ? 400f / LastRise : Math.Max( _config.RiseSeconds, (to - sea) / FastestRise );
		m.Until = RealTime.Now + seconds;
		m.Room.SetSea( to, seconds, lava: true );
	}

	/// <summary>The high ground, the field on the minimap, and the nearest crates there, on the compass and outlined.</summary>
	void Guide( LavaMatch m, RustPlayer p )
	{
		SetMinimap( p, new PluginMinimap { Meters = _config.Radius * 2.4f, Monuments = false, Beds = false } );
		SetCompass( p, true );
		SetMarker( p, "top", Top( m ) + Vector3.Up * 90f, "High ground", "landscape", Accent );
		var before = _icons.ContainsKey( p.SteamId ) ? _icons[p.SteamId] : new List<string>();
		var now = new List<string>();
		var near = new List<ItemContainer>();
		foreach ( var crate in m.Crates ) if ( crate.IsValid() && !crate.IsEmpty && High( crate.WorldPosition ) > m.Room.SeaLevel && Flat( crate.WorldPosition, p.WorldPosition ) < CrateMeters ) near.Add( crate );
		for ( var n = 0; n < CratesShown && near.Count > 0; n++ )
		{
			var best = near[0];
			foreach ( var crate in near ) if ( Flat( crate.WorldPosition, p.WorldPosition ) < Flat( best.WorldPosition, p.WorldPosition ) ) best = crate;
			near.Remove( best );
			var id = best.Id.ToString();
			now.Add( id );
			SetMapIcon( p, id, best.WorldPosition, new PluginMapIcon { Icon = "package_2", Color = m.Colors[id], Size = 17f, Edge = false, OnCompass = true } );
			SetGlow( p, id, best.GameObject, new PluginGlow { Color = m.Colors[id], Fill = 0.2f, Width = 0.3f } );
		}
		foreach ( var id in before ) if ( !now.Contains( id ) ) RemoveIcon( p, id );
		_icons[p.SteamId] = now;
	}

	void RemoveIcon( RustPlayer p, string id )
	{
		RemoveMapIcon( p, id );
		RemoveGlow( p, id );
	}

	void ShowCard( LavaMatch m, RustPlayer p )
	{
		var title = m.Rising && Endless( m ) ? "<b>The lava no longer stops</b>" : m.Rising ? "<b>Lava rising</b>  {time}" : Truce( m ) ? "<b>Truce until it rises</b>  {time}" : "<b>Next rise</b>  {time}";
		var rows = new List<string> { $"Still alive|<color={Accent}>{Left( m )}</color>" };
		rows.Add( Endless( m ) ? "Next level|no end" : $"Next level|+{(int)Math.Ceiling( Safe( m ) - m.Room.SeaLevel )} m" );
		if ( m.In.ContainsKey( p.SteamId ) )
		{
			var f = m.In[p.SteamId];
			var above = (int)Math.Floor( High( p.WorldPosition ) - Safe( m ) );
			if ( !f.Out ) rows.Add( above >= 0 ? $"You|<color=#4dff6a>{above} m above it</color>" : $"You|<color={Danger}>{-above} m too low</color>" );
			rows.Add( $"Kills|{f.Kills}" );
		}
		var card = m.Id + " " + m.Step + title + string.Join( "\n", rows );
		if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == card ) return;
		_shown[p.SteamId] = card;
		SetHud( p, "card", new PluginHudBlock { X = 100, Y = 70, Look = "card", Color = Accent, Text = title, Rows = rows, Countdown = title.Contains( "{time}" ) ? Math.Max( 1f, m.Until - RealTime.Now ) : 0f } );
	}

	/// <summary>The match is over for them, or they no longer watch: nothing of it stays on their screen.</summary>
	void ClearScreen( RustPlayer p )
	{
		RemoveStatus( p, "climb" );
		RemoveMarker( p, "top" );
		RemoveHud( p, "card" );
		_shown.Remove( p.SteamId );
		RemoveMinimap( p );
		SetCompass( p, null );
		if ( !_icons.ContainsKey( p.SteamId ) ) return;
		foreach ( var id in _icons[p.SteamId] ) RemoveIcon( p, id );
		_icons.Remove( p.SteamId );
	}

	// ------------------------------------------------------------------ the end

	/// <summary>Someone fell or left: one left has won (alone from the start, they practice until they fall). No player left: the bots won.</summary>
	void CheckLeft( LavaMatch m )
	{
		if ( m.In.Count == 0 ) { Close( m ); return; }
		if ( m.State != "play" ) return;
		var left = Standing( m );
		if ( left.Count == 0 ) End( m, null );
		else if ( left.Count == 1 && m.Bots.Count == 0 && m.Started > 1 ) End( m, left[0] );
	}

	/// <summary><paramref name="winner"/>: null for nobody.</summary>
	void End( LavaMatch m, LavaPlayer winner )
	{
		m.State = "over";
		m.Room.SetSea( m.Room.SeaLevel - 3f, 8f, lava: true );   // off the winner's feet
		foreach ( var b in m.Bots.Values ) if ( b.Body != null && b.Body.IsValid() ) b.Body.HoldFire = true;
		foreach ( var p in Audience( m ) )
		{
			ClearScreen( p );
			var won = winner != null && winner.P == p;
			var kills = m.In.ContainsKey( p.SteamId ) ? $"{KillsOf( m.In[p.SteamId] )}, back" : "Back";
			Notify( p, new PluginNotice { Id = "lava", Style = "banner", Place = "top", Title = won ? "You are the last one alive" : winner != null ? $"{winner.P.DisplayName} is the last one alive" : m.Bots.Count > 0 && Standing( m ).Count == 0 ? "The bots win" : "The match is over", Text = kills + " home in {time}", Icon = "emoji_events", Color = won ? "#ffd200" : Accent, Seconds = 8f, Sound = won ? "plugin_win" : "plugin_lose" } );
		}
		if ( winner != null && m.In.Count > 1 && !m.Private ) Broadcast( $"<color=#ffd200><b>{winner.P.DisplayName}</b></color> is the last one alive, out of {m.Started} players." );
		if ( winner != null ) m.Scores[winner.P.SteamId] = 0;
		if ( winner != null || Standing( m ).Count == 0 ) MatchOver( m.Id, m.Scores );   // not when an admin stops it
		After( 8f, () => { if ( _matches.Contains( m ) ) Finish( m ); } );
	}

	void Finish( LavaMatch m )
	{
		foreach ( var f in new List<LavaPlayer>( m.In.Values ) )
		{
			Leave( m, f.P );
			if ( !m.Private && Refusal( f.P ) == "" ) Notify( f.P, new PluginNotice { Id = "invite", Title = "The Floor is Lava", Text = "Play again?", Icon = "volcano", Color = Accent, Seconds = 12f, Accept = "/games play lava", AcceptText = "Play again", RefuseText = "Not now" } );
		}
		Close( m );
	}

	/// <summary>The crates, the bots and the lava go with the room; who was watching goes back where they were.</summary>
	void Close( LavaMatch m )
	{
		_matches.Remove( m );
		m.State = "over";
		m.Room.Close();
	}

	/// <summary>Out of the room, which puts them back where they were, with their own things.</summary>
	void Leave( LavaMatch m, RustPlayer p )
	{
		TakeOut( m, p );   // first: the room respawns the dead, who must not get the hooks of a player here
		m.Room.Remove( p );
	}

	/// <summary>No more part of the match: their HUD goes.</summary>
	void TakeOut( LavaMatch m, RustPlayer p )
	{
		m.In.Remove( p.SteamId );
		ClearScreen( p );
	}

	// ------------------------------------------------------------------ hooks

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
		MatchOf( player ) != null && command != "lava" && !IsAdmin( player ) ? "Leave the game first: /lava leave" : null;

	RustPlayer PlayerOf( GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		return attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
	}

	/// <summary>The fighters hurt each other whatever rl_pvp says, teammates or not; nobody is hurt once it is over, by the lava either.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		if ( m.State != "play" || m.In[victim.SteamId].Out || (info.Attacker != null && Truce( m )) ) return false;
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
		RemoveStatus( player, "climb" );
		Feed( m, player.DisplayName, info );
		CheckLeft( m );
		if ( m.Started > 1 ) Notify( player, new PluginNotice { Id = "place", Title = $"Place {place} of {m.Started}", Text = $"{KillsOf( fallen )}.{(m.State == "play" ? " Watch the end, or /lava leave: your things wait for you." : "")}", Icon = "military_tech", Color = Accent, Seconds = 9f, Sound = "plugin_lose" } );
	}

	/// <summary>They pressed Respawn before the game made them watch.</summary>
	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null || !m.In[player.SteamId].Out ) return;
		player.Inventory.Clear();
		m.Room.Watch( player );
	}

	/// <summary>A blueprint read here would be known at home.</summary>
	public override bool? CanUseItem( RustPlayer player, ItemDefinition item ) => item.Kind == ItemKind.Blueprint && MatchOf( player ) != null ? false : null;
	/// <summary>Everyone starts equal, whatever blueprints they know.</summary>
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
