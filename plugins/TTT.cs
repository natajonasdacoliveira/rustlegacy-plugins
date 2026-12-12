// TTT: Trouble in Terrorist Town, after the Garry's Mod gamemode. One of you is not what they say. /ttt opens the Games window: create a match or join one.
// Bots fill it, one player is enough; without them it starts with 4. Everyone looks for a weapon in a rad town, then one player in four, at
// random and told in secret, must kill the others before the time runs out. Nobody announces a death: E on a body tells everyone who it was, what they were, and the weapon.
// The innocents win when the traitors are dead or the time is out, the traitors when no innocent is left. Who falls watches, and only talks
// to the others who watch.
// The bots are innocents or traitors like anyone. They look for a weapon, walk about and examine the bodies they meet; a traitor strikes who is alone with
// it, an innocent only shoots who hurt it or who it saw kill, and forgives once the body turns out to be a traitor's. When no player is left,
// the round ends and their side has lost.
// Several matches run at once, each in its own room (PluginRoom): the island and the other matches never see, hear or touch it.
// Your own inventory, health and position are put aside while you play and given back at the end, when you leave, when you disconnect and
// after a crash.
// Admins: /ttt start starts now, with fewer players too (alone without bots: a practice, you are the traitor), /ttt stop.
// Install: copy this file into the server's data folder, plugins/TTT.cs. Settings: plugins/config/TTT.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class TraitorItem
{
	public string Item { get; set; } = "";
	public int Amount { get; set; } = 1;
}

/// <summary>A weapon to find, with its ammo.</summary>
public class TraitorWeapon
{
	public string Gun { get; set; } = "";
	public string Ammo { get; set; } = "";
	public int Rounds { get; set; }
}

public class TraitorConfig
{
	/// <summary>Matches at the same time.</summary>
	public int MaxMatches { get; set; } = 4;
	/// <summary>Players choose the place and the length of a match they create; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	/// <summary>Players for a match without bots to start by itself, 4 at least.</summary>
	public int MinPlayers { get; set; } = 4;
	public int MaxPlayers { get; set; } = 12;
	/// <summary>Bots fill a match up to this many players; who creates one can change it. Less than 4: no bots.</summary>
	public int Bots { get; set; } = 8;
	/// <summary>Bots in all the matches together.</summary>
	public int MaxBots { get; set; } = 24;
	/// <summary>Aim of a bot, 0 (poor) to 1 (deadly).</summary>
	public float BotAccuracy { get; set; } = 0.35f;
	/// <summary>One traitor for this many players, one at least.</summary>
	public int PlayersPerTraitor { get; set; } = 4;
	/// <summary>Meters from the middle of the arena to its wall.</summary>
	public float Radius { get; set; } = 45f;
	/// <summary>Seconds between enough players and the start.</summary>
	public float LobbySeconds { get; set; } = 30f;
	/// <summary>Seconds to find a weapon while nobody can be hurt.</summary>
	public float SearchSeconds { get; set; } = 25f;
	public float Minutes { get; set; } = 5f;
	/// <summary>Bags in the arena, and more for each player. One in four holds medkits, the others one of Weapons.</summary>
	public int Bags { get; set; } = 6;
	public int BagsPerPlayer { get; set; } = 3;
	public List<TraitorWeapon> Weapons { get; set; } = new List<TraitorWeapon>
	{
		new TraitorWeapon { Gun = "P250", Ammo = "9mm Ammo", Rounds = 24 }, new TraitorWeapon { Gun = "Revolver", Ammo = "9mm Ammo", Rounds = 24 },
		new TraitorWeapon { Gun = "9mm Pistol", Ammo = "9mm Ammo", Rounds = 24 }, new TraitorWeapon { Gun = "MP5A4", Ammo = "9mm Ammo", Rounds = 30 },
		new TraitorWeapon { Gun = "Shotgun", Ammo = "Shotgun Shells", Rounds = 10 }, new TraitorWeapon { Gun = "Pipe Shotgun", Ammo = "Shotgun Shells", Rounds = 8 },
		new TraitorWeapon { Gun = "Bolt Action Rifle", Ammo = "556 Ammo", Rounds = 10 }, new TraitorWeapon { Gun = "Hunting Bow", Ammo = "Arrow", Rounds = 10 },
	};
	/// <summary>What a traitor has from the start; the guns get a silencer. Nothing to wear: it would give them away.</summary>
	public List<TraitorItem> TraitorKit { get; set; } = new List<TraitorItem>
	{
		new TraitorItem { Item = "P250" }, new TraitorItem { Item = "9mm Ammo", Amount = 40 }, new TraitorItem { Item = "F1 Grenade", Amount = 2 }, new TraitorItem { Item = "Large Medkit", Amount = 2 },
	};
}

/// <summary>A player or a bot.</summary>
public class TraitorPlayer
{
	/// <summary>Null for a bot.</summary>
	public RustPlayer P { get; set; }
	/// <summary>A bot: its body, null once dead.</summary>
	public HostileBot Body { get; set; }
	public string Nick { get; set; } = "";
	/// <summary>A traitor. Only ever told through ShowMenu and Notify, sent to that player alone: every game receives the HUD and the buttons of
	/// all the others, and a cheat would read it there.</summary>
	public bool Bad { get; set; }
	/// <summary>Dead, or gone.</summary>
	public bool Out { get; set; }
	public int Kills { get; set; }
	/// <summary>RealTime they last hurt someone who had done nothing: who kills them then is no murderer.</summary>
	public float StruckAt { get; set; } = -1000f;
	/// <summary>A bot: it has a weapon; it fights; who it is after.</summary>
	public bool Armed { get; set; }
	public bool Drawn { get; set; }
	public TraitorPlayer Prey { get; set; }
	/// <summary>A bot: who hurt it, and who it saw kill. The only roles it ever guesses; a traitor knows its own side, as the players do.</summary>
	public List<TraitorPlayer> Knows { get; set; } = new List<TraitorPlayer>();
	/// <summary>A bot, RealTime: of its next walk, of a traitor's next attempt, and until when it looks for a prey out of sight.</summary>
	public float MoveAt { get; set; }
	public float StrikeAt { get; set; }
	public float LostAt { get; set; }
}

public class TraitorBody
{
	public GameObject Bag { get; set; }
	public string Nick { get; set; } = "";
	public bool Bad { get; set; }
	public string Weapon { get; set; } = "";
	/// <summary>Who did it, null: nobody.</summary>
	public TraitorPlayer By { get; set; }
	/// <summary>RealTime of the death.</summary>
	public float At { get; set; }
	public bool Found { get; set; }
}

/// <summary>One match, from its first player to its end. Never saved.</summary>
public class TraitorMatch
{
	public string Id { get; set; } = "";
	public bool Private { get; set; }
	/// <summary>An evening of Party plays it: they are all there.</summary>
	public bool Together { get; set; }
	public float Minutes { get; set; }
	/// <summary>Bots join until there are this many players.</summary>
	public int Fill { get; set; }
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
	/// <summary>SteamID → who plays, or watches since they fell.</summary>
	public Dictionary<string, TraitorPlayer> In { get; set; } = new Dictionary<string, TraitorPlayer>();
	public List<TraitorPlayer> Bots { get; set; } = new List<TraitorPlayer>();
	/// <summary>Everyone who started, bots and those who left too.</summary>
	public List<TraitorPlayer> All { get; set; } = new List<TraitorPlayer>();
	public List<TraitorBody> Bodies { get; set; } = new List<TraitorBody>();
	/// <summary>The bags with a weapon, for the bots.</summary>
	public List<ItemContainer> Guns { get; set; } = new List<ItemContainer>();
	/// <summary>Ids of the bags' outlines.</summary>
	public List<string> Glows { get; set; } = new List<string>();
	/// <summary>"" (waits for players), "search", "round" or "over".</summary>
	public string State { get; set; } = "";
	/// <summary>Started alone by an admin, without bots.</summary>
	public bool Practice { get; set; }
	/// <summary>End of the state (RealTime).</summary>
	public float Until { get; set; }
	public string Result { get; set; } = "";
}

public class TTT : RustPlugin
{
	const string Accent = "#b98cff";
	const string Red = "#ff5040";
	const string Green = "#5be16b";
	const float Meter = 39.37f;
	/// <summary>Teams of the bots: a fighter leaves its own alone. Everyone is of the crowd but a traitor who attacks, or who a bot knows.</summary>
	const string Crowd = "crowd";
	const string Hunter = "hunter";

	public override string Description => "Trouble in Terrorist Town: a hidden traitor among you, weapons to find, bodies that talk. Bots fill the match. /ttt";

	TraitorConfig _config;
	readonly List<TraitorMatch> _matches = new List<TraitorMatch>();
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
		_config = LoadConfig<TraitorConfig>();
		_config.MinPlayers = Math.Max( 4, _config.MinPlayers );   // three: the first death tells who it is
		_config.MaxPlayers = Math.Clamp( _config.MaxPlayers, _config.MinPlayers, 30 );
		_config.Bots = Math.Clamp( _config.Bots, 0, Math.Min( _names.Count, _config.MaxPlayers ) );
		_config.PlayersPerTraitor = Math.Max( 3, _config.PlayersPerTraitor );
		_config.Radius = Math.Clamp( _config.Radius, 20f, 150f );
		AddCommand( "ttt", OnCommand, "Trouble in Terrorist Town: find the traitor", false, "join | leave | role" );
		AddTile( new PluginTile { Label = "TTT", Command = "/ttt", Icon = "theater_comedy", Category = "Play", Description = "One of you is not what they say" } );
		ListGame( new PluginGameInfo
		{
			Title = "TTT", Command = "ttt", Icon = "theater_comedy", Color = Accent,
			Description = $"One player in {_config.PlayersPerTraitor} is secretly a traitor and kills the others; find them first. {(_config.Bots >= 4 ? "Bots fill the match." : $"It starts by itself with {_config.MinPlayers} players.")} You lose nothing.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, MinPlayers = _config.Bots >= 4 ? 1 : _config.MinPlayers, MaxPlayers = _config.MaxPlayers,
			Fields = new List<PluginMenuField> { PlaceField( PlaceNames, "", true ), new PluginMenuField { Id = "minutes", Label = "Minutes", Type = "slider", Min = 2f, Max = 10f, Value = _config.Minutes.ToString() },
				new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They join until there are this many players, 4 at least", Type = "slider", Min = 0f, Max = Math.Min( _names.Count, _config.MaxPlayers ), Value = _config.Bots.ToString() } },
			Pages = new List<PluginTile>
			{
				new PluginTile { Label = "Rules", Icon = "help", Command = "/ttt role", Description = "And your role, during a match" },
				new PluginTile { Label = "Start now", Icon = "play_arrow", Command = "/ttt start", Description = "With fewer players too, or a practice alone", AdminOnly = true },
				new PluginTile { Label = "Stop", Icon = "stop", Command = "/ttt stop", Description = "The match you are in, else all of them", AdminOnly = true },
			},
		} );
		Every( 1f, Tick );
	}

	/// <summary>The match this player plays in, null: none.</summary>
	TraitorMatch MatchOf( RustPlayer p )
	{
		if ( p != null ) foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) ) return m;
		return null;
	}

	/// <summary>The match this player waits for, null: none.</summary>
	TraitorMatch WaitingFor( RustPlayer p )
	{
		foreach ( var m in _matches ) if ( m.Waiting.Contains( p.SteamId ) ) return m;
		return null;
	}

	TraitorMatch MatchOf( HostileBot bot )
	{
		foreach ( var m in _matches ) if ( Who( m, bot ) != null ) return m;
		return null;
	}

	TraitorPlayer Who( TraitorMatch m, HostileBot bot )
	{
		if ( bot != null ) foreach ( var f in m.Bots ) if ( f.Body == bot ) return f;
		return null;
	}

	/// <summary>The player or bot behind an attack, null: nobody of this match.</summary>
	TraitorPlayer Who( TraitorMatch m, GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		var bot = attacker.Components.GetInAncestorsOrSelf<HostileBot>();
		if ( bot != null ) return Who( m, bot );
		var player = attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
		return player != null && MatchOf( player ) == m ? m.In[player.SteamId] : null;
	}

	/// <summary>The living body, null: none.</summary>
	GameObject ThingOf( TraitorPlayer f )
	{
		if ( f.Out ) return null;
		if ( f.P != null ) return f.P.IsValid() && !f.P.IsDead ? f.P.GameObject : null;
		return f.Body != null && f.Body.IsValid() ? f.Body.GameObject : null;
	}

	int Left( TraitorMatch m, bool bad )
	{
		var n = 0;
		foreach ( var f in m.All ) if ( f.Bad == bad && !f.Out ) n++;
		return n;
	}

	/// <summary>With bots, one player is enough.</summary>
	int Needed( TraitorMatch m ) => m.Fill >= 4 ? 1 : _config.MinPlayers;

	// ------------------------------------------------------------------ the Games window

	/// <summary>No Room in it, so no Watch button: who came from the island could see the murders, leave and tell.</summary>
	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
		{
			var waits = m.State == "";
			list.Add( new PluginMatch { Id = m.Id, Place = m.Vote != null ? "Vote" : m.Place, State = !waits ? "playing" : Needed( m ) == 1 ? "waiting" : $"{m.Waiting.Count} of the {_config.MinPlayers} players it needs",
				Players = waits ? m.Waiting.Count : m.In.Count, MaxPlayers = _config.MaxPlayers, Closed = !waits, Private = m.Private, MayStart = Held( m ) && m.Waiting[0] == player.SteamId, Inside = m.Waiting.Contains( player.SteamId ) || MatchOf( player ) == m } );
		}
		return list;
	}

	public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate )
	{
		var why = Refusal( player );
		if ( why != "" ) { Reply( player, why ); return; }
		var m = NewMatch();
		m.Private = isPrivate;
		m.Place = options["place"];
		if ( m.Place == "Vote" ) m.Vote = new PlaceVote( PlaceNames );
		string typed = options["minutes"];   // a typed word: the script engine wants it for an out argument
		float minutes;
		if ( float.TryParse( typed, out minutes ) ) m.Minutes = minutes;
		string typedBots = options["bots"];
		int bots;
		if ( int.TryParse( typedBots, out bots ) ) m.Fill = bots;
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
			if ( waits.Waiting.Count == 0 ) _matches.Remove( waits );
			else Lobby( waits );
			Reply( player, "You left the match." );
		}
		else if ( m != null )
		{
			Gone( m, m.In[player.SteamId] );
			Reply( player, "Back with your things." );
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
		else if ( what == "vote" ) Vote( p, cmd.Arg( 1 ) );
		else if ( what == "role" || (what == "" && MatchOf( p ) != null) ) Role( p );
		else if ( what == "start" && IsAdmin( p ) ) ForceStart( p );
		else if ( what == "stop" && IsAdmin( p ) )
		{
			var own = MatchOf( p );
			var stopped = 0;
			foreach ( var m in _matches.ToList() )
			{
				if ( m.State == "" || (own != null && own != m) ) continue;
				m.Result = "An admin stopped the match";
				Finish( m );
				stopped++;
			}
			Reply( p, stopped == 0 ? "No match is running." : stopped == 1 ? "Match stopped." : $"{stopped} matches stopped." );
		}
		else ShowGames( p );
	}

	/// <summary>The match this admin waits for, or a public one; nobody waits: a practice alone.</summary>
	void ForceStart( RustPlayer p )
	{
		if ( MatchOf( p ) != null ) { Reply( p, "Your match has started." ); return; }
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

	/// <summary>The rules, and their own role during a match.</summary>
	void Role( RustPlayer p )
	{
		var m = MatchOf( p );
		var menu = new PluginMenu { Title = "TTT", Icon = "theater_comedy", Color = Accent };
		if ( m != null )
		{
			var f = m.In[p.SteamId];
			menu.Color = f.Bad ? Red : Green;
			menu.Text = f.Out ? "You are dead: watch, and talk with the others who fell." : f.Bad ? $"<b><color={Red}>You are a traitor.</color></b> Kill the innocents before the time runs out, and do not get caught." + Mates( m, f ) : $"<b><color={Green}>You are innocent.</color></b> Stay alive, and find out who is not.";
		}
		menu.Buttons.Add( new PluginMenuButton { Group = "Rules", Label = "Find a weapon", Description = $"Outlined bags lie in the arena. Nobody can be hurt for the first {_config.SearchSeconds:0} seconds", Icon = "search" } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Rules", Label = $"One player in {_config.PlayersPerTraitor} is a traitor", Description = "They know it, nobody else does, and they start armed, with a silencer", Icon = "theater_comedy", Color = Red } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Rules", Label = "Examine the bodies", Description = "No death is announced. E on the bag of a body tells everyone who it was, their role and the weapon", Icon = "person_search" } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Rules", Label = "The innocents win", Description = "When no traitor is left, or when the time runs out", Icon = "shield", Color = Green } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Rules", Label = "The traitors win", Description = "When no innocent is left", Icon = "skull", Color = Red } );
		menu.Footer = "Who falls watches, and only those who watch hear them.";
		ShowMenu( p, menu );
	}

	/// <summary>" With you: Bones, Viper." for a traitor who is not alone.</summary>
	string Mates( TraitorMatch m, TraitorPlayer me )
	{
		var names = new List<string>();
		foreach ( var f in m.All ) if ( f.Bad && f != me ) names.Add( f.Nick );
		return names.Count == 0 ? "" : $" With you: {string.Join( ", ", names )}.";
	}

	// ------------------------------------------------------------------ before the start

	/// <summary>A match with the server's settings.</summary>
	TraitorMatch NewMatch()
	{
		_lastId++;
		var m = new TraitorMatch { Id = _lastId.ToString(), Minutes = _config.Minutes, Fill = _config.Bots };
		_matches.Add( m );
		return m;
	}

	void Register( RustPlayer p, TraitorMatch m )
	{
		m.Waiting.Add( p.SteamId );
		Lobby( m );
		if ( m.Vote != null ) ShowVote( p, m.Vote, "/ttt vote", Accent );
		else if ( m.Waiting.Count < Needed( m ) ) Reply( p, $"It starts with {_config.MinPlayers} real players, {_config.MinPlayers - m.Waiting.Count} more needed. Go on with what you were doing: it takes you when it starts." );
	}

	/// <summary>With a number: their choice. Without: the choices again.</summary>
	void Vote( RustPlayer p, string number )
	{
		var m = WaitingFor( p );
		if ( m == null || m.Vote == null ) { Reply( p, "No vote now." ); return; }
		var place = m.Vote.Cast( p.SteamId, number );
		if ( place == "" ) ShowVote( p, m.Vote, "/ttt vote", Accent );
		else Reply( p, $"Your vote: <b>{place}</b>. <b>/ttt vote</b> to change it." );
		if ( place == "" || !OnlyBots( m ) ) return;
		m.StartsAt = 0f;   // nobody else to wait for
		Lobby( m );
	}

	void Unregister( RustPlayer p, TraitorMatch m )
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
	bool Held( TraitorMatch m ) => m.Private && !m.Together && m.StartsAt > RealTime.Now + 5f;

	/// <summary>Everyone on the server is in it, and has voted: only bots are missing.</summary>
	bool OnlyBots( TraitorMatch m ) => m.Fill >= 4 && Players.Count() <= m.Waiting.Count && (m.Vote == null || m.Vote.AllVoted( m.Waiting ));

	/// <summary>Who waits changed: the countdown, and what they see of it.</summary>
	void Lobby( TraitorMatch m )
	{
		var enough = m.Waiting.Count >= Needed( m );
		if ( !enough ) m.StartsAt = 0f;
		else if ( m.StartsAt == 0f ) m.StartsAt = RealTime.Now + (OnlyBots( m ) ? 5f : m.Together ? 10f : m.Private ? 180f : _config.LobbySeconds);
		foreach ( var p in Players )
		{
			if ( !m.Waiting.Contains( p.SteamId ) ) continue;
			StartCard( p, Held( m ) && m.Waiting[0] == p.SteamId ? m.Waiting.Count : 0, m.StartsAt - RealTime.Now );
			SetHud( p, "lobby", new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "theater_comedy", IconSize = 20, Row = true, Color = Accent,
				Text = Held( m ) ? $"TTT, private game: {m.Waiting.Count} here" : enough ? "TTT in <b>{time}</b>, " + (m.Waiting.Count == 1 ? "1 player" : $"{m.Waiting.Count} players") : $"TTT: {m.Waiting.Count} / {_config.MinPlayers} players, <b>{_config.MinPlayers - m.Waiting.Count} more needed</b>",
				Countdown = enough ? Math.Max( 1f, m.StartsAt - RealTime.Now ) : 0f } );
		}
	}

	/// <summary>Calls for players, once a minute at most: joining and leaving in a loop must not fill the chat.</summary>
	void Invite( RustPlayer by, TraitorMatch m )
	{
		if ( RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		var text = $"<b>{by.DisplayName}</b> wants to play <color={Accent}>TTT</color>{(Needed( m ) == 1 ? "." : $", from {_config.MinPlayers} players.")}";
		Broadcast( $"{text} <b>/ttt join</b> to play." );
		foreach ( var p in Players )
			if ( p != by && !p.IsDead && Playing( p ) == "" && RoomOf( p ) == null ) Notify( p, new PluginNotice { Id = "invite", Title = "TTT", Text = text, Icon = "theater_comedy", Color = Accent, Seconds = 12f, Accept = $"/games join ttt {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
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

	void Start( TraitorMatch m, bool forced )
	{
		m.StartsAt = 0f;
		var ready = new List<RustPlayer>();
		foreach ( var p in Players.ToList() )
		{
			if ( !m.Waiting.Contains( p.SteamId ) ) continue;
			var why = Refusal( p );
			if ( why == "" ) { ready.Add( p ); continue; }
			Unregister( p, m );
			Reply( p, $"You are out of the TTT match. {why}" );
		}
		var free = _config.MaxBots;
		foreach ( var other in _matches ) free -= other.Bots.Count;
		var bots = m.Fill < 4 ? 0 : Math.Max( 0, Math.Min( free, Math.Min( m.Fill, _names.Count ) - ready.Count ) );
		if ( ready.Count < (forced ? 1 : Needed( m )) || (!forced && ready.Count + bots < 4) )
		{
			var waits = ready.Count > 0 && Needed( m ) > 1;
			foreach ( var p in ready ) Reply( p, waits ? "Not enough players any more." : "Not enough players. Add bots, or try again later." );
			if ( waits ) { Lobby( m ); return; }   // they still wait
			foreach ( var p in ready ) Unregister( p, m );   // the other matches have the bots
			_matches.Remove( m );
			return;
		}
		if ( m.Vote != null ) m.Place = m.Vote.Winner( m.Waiting );
		m.Vote = null;
		foreach ( var p in ready ) Unregister( p, m );
		m.Place = PickPlace( m.Place, PlaceNames );
		var center = FindPlace( m.Place );
		if ( center != null ) m.Room = CreateRoom( $"TTT {m.Id}" );
		if ( m.Room == null )
		{
			foreach ( var p in ready ) Reply( p, "The match could not start. Try again." );
			_matches.Remove( m );
			return;
		}
		m.Center = center.Value;
		m.Room.SetHour( 11f, true );
		m.Room.SetGrass( false );   // a body in it would never be found
		m.Room.NoWear = true;
		var field = m.Room.AddZone( "field", m.Center, _config.Radius, 150f );
		field.Wall = Accent;
		field.WallStyle = "grid";
		field.WallDistance = 20f;
		field.Solid = "both";
		field.NoRadiation = true;
		m.Room.WatchFly = field;
		m.State = "search";
		m.Until = RealTime.Now + _config.SearchSeconds;
		foreach ( var p in ready )
		{
			if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); continue; }   // the game keeps their things and gives them back
			CloseMenu( p );
			var f = new TraitorPlayer { P = p, Nick = p.DisplayName };
			m.In[p.SteamId] = f;
			m.All.Add( f );
			// each in a team of one: no arrow over a friend of the server's teams, and friends can shoot each other
			m.Room.AddTeam( f.Nick, "#ffffff" ).Add( p );
			p.Teleport( Spot( m ) );
		}
		if ( m.In.Count == 0 ) { Close( m ); return; }
		for ( var i = 0; i < bots; i++ ) PutBot( m, _names[i] );
		m.Practice = m.All.Count == 1;
		var bags = SpawnBags( m );
		for ( var i = 0; i < Math.Max( 1, m.All.Count / _config.PlayersPerTraitor ); i++ ) PickTraitor( m );
		foreach ( var f in m.In.Values )
		{
			if ( f.Bad ) Arm( f.P );
			SetButton( f.P, "role", "My role", "/ttt role", 4 );
			foreach ( var bag in bags ) SetGlow( f.P, bag.Id.ToString(), bag.GameObject, new PluginGlow { Color = "#ffd200", Fill = 0.1f, Meters = 40f } );
			Notify( f.P, new PluginNotice { Id = "role", Style = "banner", Place = "top", Title = f.Bad ? "You are a traitor" : "You are innocent", Text = f.Bad ? "Kill them all, unseen." + Mates( m, f ) : "Find a weapon, then find the traitor", Icon = f.Bad ? "skull" : "shield", Color = f.Bad ? Red : Green, Seconds = 10f, Sound = "plugin_start" } );
		}
		Check( m );
	}

	void PickTraitor( TraitorMatch m )
	{
		var innocent = new List<TraitorPlayer>();
		foreach ( var f in m.All ) if ( !f.Bad ) innocent.Add( f );
		if ( innocent.Count > 0 ) innocent[Game.Random.Int( 0, innocent.Count - 1 )].Bad = true;
	}

	void Arm( RustPlayer p )
	{
		foreach ( var item in _config.TraitorKit )
		{
			var gun = ItemDatabase.Find( item.Item );
			if ( gun != null && gun.IsFirearm && !gun.IsBow && gun.ClipSize > 0 ) p.Inventory.Give( gun, 1, gun.ClipSize );
			else Give( p, item.Item, item.Amount );
		}
		FitMod( p, "Silencer" );
		HoldSlot( p, 0 );   // a pistol in hand in the first second would tell everyone
	}

	List<ItemContainer> SpawnBags( TraitorMatch m )
	{
		var bags = new List<ItemContainer>();
		if ( _config.Weapons.Count == 0 ) return bags;
		var count = Math.Clamp( _config.Bags + _config.BagsPerPlayer * m.All.Count, 0, 60 );
		for ( var i = 0; i < count; i++ )
		{
			var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.9f );
			if ( spot == null ) continue;
			var medical = i % 4 == 3;
			var model = medical ? "medicallootbox" : "weaponlootbox";
			var bag = m.Room.SpawnLootBag( spot.Value + Vector3.Up * 10f, medical ? "Medkits" : "Weapon", "", 3600f, 6, $"models/legacy/{model}/{model}.vmdl" );
			if ( bag == null ) continue;
			bags.Add( bag );
			m.Glows.Add( bag.Id.ToString() );
			if ( medical ) { Give( bag, "Small Medkit", 2 ); Give( bag, "Bandage", 2 ); continue; }
			var weapon = _config.Weapons[Game.Random.Int( 0, _config.Weapons.Count - 1 )];
			Give( bag, weapon.Gun, 1 );
			Give( bag, weapon.Ammo, weapon.Rounds );
			m.Guns.Add( bag );
		}
		return bags;
	}

	Vector3 Spot( TraitorMatch m )
	{
		var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.6f );
		return (spot == null ? m.Center : spot.Value) + Vector3.Up * 10f;
	}

	/// <summary>Every second.</summary>
	void Tick()
	{
		foreach ( var m in _matches.ToList() )
		{
			if ( m.State == "" )
			{
				if ( m.StartsAt > 0f && RealTime.Now >= m.StartsAt ) Start( m, false );
				continue;
			}
			foreach ( var f in new List<TraitorPlayer>( m.In.Values ) ) if ( !m.Room.Has( f.P ) ) Gone( m, f );   // taken out of the room by something else
			if ( RealTime.Now >= m.Until && _matches.Contains( m ) )
			{
				if ( m.State == "over" ) { Finish( m ); continue; }
				if ( m.State == "round" ) End( m, false, "Time is up" );
				else
				{
					m.State = "round";
					foreach ( var f in m.Bots ) f.StrikeAt = RealTime.Now + Game.Random.Float( 10f, 30f );
					m.Until = RealTime.Now + Math.Max( 1f, m.Minutes ) * 60f;
					m.Room.NotifyAll( new PluginNotice { Id = "role", Style = "banner", Place = "top", Title = "The hunt is on", Text = "From now on, weapons kill", Icon = "theater_comedy", Color = Accent, Seconds = 4f, Sound = "plugin_whistle" } );
				}
			}
			if ( !_matches.Contains( m ) ) continue;   // the last one just left
			foreach ( var f in m.Bots )
			{
				if ( f.Out || m.State == "over" ) continue;
				if ( ThingOf( f ) != null ) { LeadBot( m, f ); continue; }
				f.Out = true;   // something took its body away without a kill
				Check( m );
			}
			foreach ( var f in m.In.Values ) ShowCard( m, f.P );
		}
	}

	/// <summary>The same for everyone, living or dead: nothing here that a traitor or a victim alone knows (see TraitorPlayer.Bad).</summary>
	void ShowCard( TraitorMatch m, RustPlayer p )
	{
		var rows = new List<string> { $"Players|{m.All.Count}" };
		foreach ( var body in m.Bodies ) if ( body.Found ) rows.Add( $"{Short( body.Nick )}|<color={(body.Bad ? Red : Green)}>{(body.Bad ? "traitor" : "innocent")}</color>" );
		var title = (m.State == "search" ? "<b>Find a weapon</b>" : m.State == "round" ? "<b>Find the traitor</b>" : "<b>Back home</b>") + "  {time}";
		var card = $"{m.Id} {title} {string.Join( ";", rows )}";
		if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == card ) return;
		_shown[p.SteamId] = card;
		SetHud( p, "card", new PluginHudBlock { X = 100, Y = 50, Look = "card", Color = Accent, Text = title, Rows = rows, Countdown = Math.Max( 1f, m.Until - RealTime.Now ) } );
	}

	string Short( string name ) => (name.Length > 16 ? name.Substring( 0, 16 ) : name).Replace( "|", " " );

	/// <summary>Someone fell or left: is a side empty?</summary>
	void Check( TraitorMatch m )
	{
		if ( m.In.Count == 0 ) { Close( m ); return; }
		if ( m.State == "over" ) return;
		if ( m.Practice ) { if ( Left( m, true ) == 0 ) End( m, false, "The practice is over" ); }
		else if ( Left( m, true ) == 0 ) End( m, false, "No traitor is left" );
		else if ( Left( m, false ) == 0 ) End( m, true, "No innocent is left" );
		// the others are bots: nobody watches them for minutes, and their side does not win for the players
		else if ( m.In.Values.All( x => x.Out ) ) { var stoppers = m.In.Values.Any( x => !x.Bad ); End( m, stoppers, stoppers ? "No player is left to stop the traitors" : "No player is left" ); }
	}

	void End( TraitorMatch m, bool traitorsWin, string why )
	{
		m.State = "over";
		m.Until = RealTime.Now + 8f;
		var names = new List<string>();
		foreach ( var f in m.All ) if ( f.Bad ) names.Add( f.Nick );
		m.Result = traitorsWin ? "The traitors win" : "The innocents win";
		if ( names.Count == 1 && traitorsWin ) m.Result = "The traitor wins";
		foreach ( var f in m.Bots ) if ( ThingOf( f ) != null ) Calm( m, f );
		foreach ( var f in m.In.Values )
			Notify( f.P, new PluginNotice { Id = "role", Style = "banner", Place = "top", Title = m.Result, Text = $"{why}. Traitor: <b>{string.Join( ", ", names )}</b>", Icon = traitorsWin ? "skull" : "shield", Color = traitorsWin ? Red : Green, Seconds = 7f, Sound = f.Bad == traitorsWin ? "plugin_win" : "plugin_lose" } );
		var scores = new Dictionary<string, int>();
		foreach ( var f in m.In.Values ) scores[f.P.SteamId] = f.Bad == traitorsWin ? 1 : 0;
		MatchOver( m.Id, scores );
	}

	/// <summary>Everyone home, then who was what.</summary>
	void Finish( TraitorMatch m )
	{
		var menu = new PluginMenu { Title = m.Result, Icon = "theater_comedy", Color = Accent };
		AddRoles( menu, m, true );
		AddRoles( menu, m, false );
		menu.Buttons.Add( new PluginMenuButton { Label = "Play again", Icon = "replay", Color = Accent, Bottom = true, Command = "/ttt join" } );
		foreach ( var f in new List<TraitorPlayer>( m.In.Values ) )
		{
			TakeOut( m, f.P );
			ShowMenu( f.P, menu );
		}
		Close( m );
	}

	void AddRoles( PluginMenu menu, TraitorMatch m, bool bad )
	{
		foreach ( var f in m.All )
			if ( f.Bad == bad ) menu.Buttons.Add( new PluginMenuButton { Group = bad ? "Traitors" : "Innocents", Label = f.Nick, Description = (f.Out ? "Did not make it" : "Alive") + (f.Kills == 0 ? "" : f.Kills == 1 ? ", 1 kill" : $", {f.Kills} kills"), Icon = bad ? "skull" : "shield", Color = bad ? Red : Green } );
	}

	void Close( TraitorMatch m )
	{
		_matches.Remove( m );
		m.Room.Close();
	}

	/// <summary>They leave before the end: everyone knows, or they would be looked for.</summary>
	void Gone( TraitorMatch m, TraitorPlayer f )
	{
		var played = !f.Out && m.State != "over";
		f.Out = true;
		TakeOut( m, f.P );
		if ( played ) m.Room.NotifyAll( new PluginNotice { Title = $"{f.Nick} left the match", Icon = "logout", Color = Accent, Seconds = 5f } );
		Check( m );
	}

	/// <summary>Out of the room, which puts them back where they were, with their things; their HUD goes.</summary>
	void TakeOut( TraitorMatch m, RustPlayer p )
	{
		m.In.Remove( p.SteamId );
		_shown.Remove( p.SteamId );
		RemoveHud( p, "card" );
		RemoveButton( p, "role" );
		foreach ( var id in m.Glows ) RemoveGlow( p, id );
		CloseNotice( p, "role" );
		CloseMenu( p );
		m.Room.Remove( p );
	}

	// ------------------------------------------------------------------ the bodies

	/// <summary>The corpse goes after 80 seconds and has no name: a bag beside it stays, for who finds it.</summary>
	void LeaveBody( TraitorMatch m, TraitorPlayer f, TraitorPlayer by, string weapon )
	{
		var at = f.P != null ? f.P.WorldPosition : f.Body.WorldPosition;
		var ground = RoomTrace.RunIn( Scene.Trace.Ray( at + Vector3.Up * 30f, at + Vector3.Down * 2000f ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ), m.Room.Id );
		var bag = m.Room.SpawnProp( "models/legacy/lootsack/lootsack.vmdl", ground.Hit ? ground.EndPosition : at, Game.Random.Float( 0f, 360f ) );
		SetPropUse( bag, "Examine the body" );
		m.Bodies.Add( new TraitorBody { Bag = bag, Nick = f.Nick, Bad = f.Bad, Weapon = weapon, By = by, At = RealTime.Now } );
	}

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		var m = MatchOf( player );
		if ( m == null || m.In[player.SteamId].Out ) return;
		foreach ( var body in m.Bodies )
		{
			if ( body.Bag != prop || body.Found ) continue;
			Examine( m, body, player.DisplayName );
			return;
		}
	}

	void Examine( TraitorMatch m, TraitorBody body, string finder )
	{
		body.Found = true;
		var role = body.Bad ? "Traitor" : "Innocent";
		SetPropUse( body.Bag, "" );
		SetPropText( body.Bag, $"{body.Nick}\n{role}", body.Bad ? Red : Green, 14f, 0.8f, 25f );
		m.Room.NotifyAll( new PluginNotice { Style = "banner", Place = "top", Title = $"{body.Nick} is dead", Text = $"<b>{role}</b>, {(int)(RealTime.Now - body.At)} seconds ago{(body.Weapon == "" ? "" : $", {body.Weapon}")}. Found by {finder}", Icon = "person_search", Color = body.Bad ? Red : Green, Seconds = 7f, Sound = "plugin_horn" } );
		if ( body.Bad && body.By != null ) foreach ( var f in m.Bots ) f.Knows.Remove( body.By );   // who killed a traitor did well
	}

	// ------------------------------------------------------------------ the bots

	/// <summary>Empty-handed whatever its role: the others must not know either.</summary>
	void PutBot( TraitorMatch m, string name )
	{
		DefineBot( new PluginBot { Name = name, Behavior = "fighter", Kit = new Dictionary<string, int>(), Range = _config.Radius, Accuracy = _config.BotAccuracy, Team = Crowd } );   // each time: another game may use the name
		var body = m.Room.SpawnBot( name, Spot( m ), Game.Random.Float( 0f, 360f ) );
		if ( body == null ) return;
		body.Field = m.Room.WatchFly;
		var f = new TraitorPlayer { Nick = name, Body = body };
		m.Bots.Add( f );
		m.All.Add( f );
		Calm( m, f );
	}

	/// <summary>One of the crowd: it walks and fights nobody.</summary>
	void Calm( TraitorMatch m, TraitorPlayer f )
	{
		f.Drawn = false;
		f.Prey = null;
		f.MoveAt = 0f;
		f.Body.Home = m.Center;
		f.Body.FightRange = _config.Radius;
		f.Body.Rush = true;
		f.Body.GoTo = f.Body.WorldPosition;
		f.Body.Team = f.Bad && Known( m, f ) ? Hunter : Crowd;
	}

	/// <summary>It fights who is around its prey, and only them: the teams say which bots, CanBotTarget which players. shortcut: another traitor bot beside
	/// the prey is aimed at too, unhurt, until the game asks plugins which bot a bot may fight.</summary>
	void Draw( TraitorPlayer f, TraitorPlayer prey )
	{
		f.Drawn = true;
		f.Prey = prey;
		f.LostAt = RealTime.Now + 5f;
		if ( prey.Body != null ) prey.Body.Team = f.Bad ? Crowd : Hunter;
		if ( f.Bad )
		{
			f.Body.Team = Hunter;
			if ( !f.Armed ) Equip( f, _config.TraitorKit );
		}
		f.Body.Home = ThingOf( prey ).WorldPosition;
		f.Body.FightRange = 12f;
		f.Body.Rush = false;
		f.Body.GoTo = null;
	}

	void Equip( TraitorPlayer f, List<TraitorItem> items )
	{
		var kit = new Dictionary<string, int>();
		foreach ( var item in items ) kit[item.Item] = item.Amount;
		EquipBot( f.Body, kit );
		f.Armed = true;
	}

	/// <summary>The weapon of this bag, and ammo to last: the bag goes.</summary>
	void TakeGun( TraitorMatch m, TraitorPlayer f, ItemContainer bag )
	{
		m.Guns.Remove( bag );
		foreach ( var weapon in _config.Weapons )
		{
			var gun = ItemDatabase.Find( weapon.Gun );
			if ( f.Armed || gun == null || !bag.Has( gun, 1 ) ) continue;
			Equip( f, new List<TraitorItem> { new TraitorItem { Item = weapon.Gun }, new TraitorItem { Item = weapon.Ammo, Amount = 120 } } );
			bag.GameObject.Destroy();
		}
	}

	/// <summary>A living bot knows what this one did.</summary>
	bool Known( TraitorMatch m, TraitorPlayer f ) => m.Bots.Any( x => !x.Out && x.Bad != f.Bad && x.Knows.Contains( f ) );

	/// <summary>Who this bot may hurt: a traitor all the innocents, an innocent only who it knows something about.</summary>
	bool Foes( TraitorPlayer bot, TraitorPlayer other ) => bot != other && (bot.Bad ? !other.Bad : bot.Knows.Contains( other ));

	float Apart( GameObject a, GameObject b ) => a.WorldPosition.Distance( b.WorldPosition ) / Meter;

	/// <summary>Within this many meters, and nothing between them.</summary>
	bool Sees( TraitorMatch m, GameObject a, GameObject b, float meters ) => Apart( a, b ) < meters
		&& !RoomTrace.RunIn( Scene.Trace.Ray( a.WorldPosition + Vector3.Up * 60f, b.WorldPosition + Vector3.Up * 50f ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ), m.Room.Id ).Hit;

	/// <summary>Every second.</summary>
	void LeadBot( TraitorMatch m, TraitorPlayer f )
	{
		var me = f.Body.GameObject;
		if ( !f.Armed )
			foreach ( var bag in m.Guns.ToList() )
			{
				if ( !bag.IsValid() ) m.Guns.Remove( bag );   // a player emptied it
				else if ( !f.Armed && Apart( me, bag.GameObject ) < 2f ) TakeGun( m, f, bag );
			}
		if ( m.State == "round" && Fight( m, f ) ) return;
		if ( !f.Bad )
			foreach ( var body in m.Bodies )
			{
				if ( body.Found || !Sees( m, me, body.Bag, 20f ) ) continue;
				if ( Apart( me, body.Bag ) < 2.5f ) { Examine( m, body, f.Nick ); break; }
				if ( f.Body.GoTo != body.Bag.WorldPosition ) { f.Body.GoTo = body.Bag.WorldPosition; f.MoveAt = RealTime.Now + 10f; }   // 10 s: it may not get there
				break;
			}
		if ( RealTime.Now < f.MoveAt ) return;
		f.MoveAt = RealTime.Now + Game.Random.Float( 6f, 14f );
		f.Body.GoTo = Spot( m );
		if ( !f.Armed && m.Guns.Count > 0 )
		{
			// the nearest of a few: not all of them to the same one, nor for ever to one out of reach
			var best = m.Guns[Game.Random.Int( 0, m.Guns.Count - 1 )];
			for ( var i = 0; i < 4; i++ )
			{
				var bag = m.Guns[Game.Random.Int( 0, m.Guns.Count - 1 )];
				if ( Apart( me, bag.GameObject ) < Apart( me, best.GameObject ) ) best = bag;
			}
			f.Body.GoTo = best.WorldPosition;
		}
		else if ( Game.Random.Int( 0, 9 ) < (f.Bad ? 6 : 3) )   // toward someone, as people do
		{
			var to = ThingOf( m.All[Game.Random.Int( 0, m.All.Count - 1 )] );
			if ( to != null && to != me ) f.Body.GoTo = to.WorldPosition;
		}
	}

	/// <summary>False: nobody to fight, it walks on. A traitor waits to be alone with someone, unless it was found out, was hurt, or the time is short.</summary>
	bool Fight( TraitorMatch m, TraitorPlayer f )
	{
		var me = f.Body.GameObject;
		TraitorPlayer near = null;
		var best = 0f;
		var around = 0;
		foreach ( var other in m.All )
		{
			var body = ThingOf( other );
			if ( body == null || !Foes( f, other ) || !Sees( m, me, body, 30f ) ) continue;
			around++;
			var far = Apart( me, body ) * (f.Knows.Contains( other ) || other.Prey == f ? 0.4f : 1f);   // who shoots at it first
			if ( near != null && far >= best ) continue;
			near = other;
			best = far;
		}
		var now = RealTime.Now;
		if ( near == null )
		{
			if ( !f.Drawn ) return false;
			if ( now < f.LostAt && !f.Prey.Out ) return true;   // just behind that wall
			Calm( m, f );
			f.StrikeAt = now + Game.Random.Float( 12f, 25f );
			return false;
		}
		if ( !f.Bad )
		{
			if ( f.Armed ) { Draw( f, near ); return true; }
			if ( now < f.MoveAt ) return true;
			f.MoveAt = now + 3f;
			f.Body.GoTo = AwayFrom( m, ThingOf( near ).WorldPosition );
			return true;
		}
		var sure = f.Knows.Contains( near ) || Known( m, f );
		var hurried = m.Until - now < m.Minutes * 60f * 0.3f;
		if ( f.Drawn ? sure || around == 1 || hurried : sure || (now >= f.StrikeAt && best < 15f && (around == 1 || hurried)) ) { Draw( f, near ); return true; }
		if ( !f.Drawn ) return false;
		Calm( m, f );   // company came
		f.StrikeAt = now + Game.Random.Float( 12f, 25f );
		return false;
	}

	/// <summary>Of a few free spots, the one furthest from there.</summary>
	Vector3 AwayFrom( TraitorMatch m, Vector3 danger )
	{
		var best = Spot( m );
		for ( var i = 0; i < 4; i++ )
		{
			var spot = Spot( m );
			if ( spot.Distance( danger ) > best.Distance( danger ) ) best = spot;
		}
		return best;
	}

	/// <summary>A hit that counts: a bot knows who did it and turns on them. A bot that shoots who it saw kill is not the one who started.</summary>
	void Struck( TraitorPlayer by, TraitorPlayer victim )
	{
		if ( by == victim ) return;
		if ( RealTime.Now - victim.StruckAt > 15f && (by.P != null || by.Bad) ) by.StruckAt = RealTime.Now;
		if ( victim.P != null || (victim.Bad && by.Bad) ) return;
		if ( !victim.Knows.Contains( by ) ) victim.Knows.Add( by );
		if ( victim.Armed && !victim.Drawn && ThingOf( by ) != null ) Draw( victim, by );
	}

	/// <summary>The bots who saw it remember who killed. Not an innocent bot, which only fires at a killer, nor who stopped someone who had struck first.</summary>
	void Witness( TraitorMatch m, TraitorPlayer victim, TraitorPlayer by )
	{
		var killer = ThingOf( by );
		if ( killer == null || (by.P == null && !by.Bad) || RealTime.Now - victim.StruckAt < 15f ) return;
		foreach ( var f in m.Bots )
		{
			var me = ThingOf( f );
			if ( me == null || f.Bad || f.Knows.Contains( by ) || !Sees( m, me, killer, 25f ) ) continue;
			var way = killer.WorldPosition - me.WorldPosition;
			if ( way.Length < 4f * Meter || f.Body.WorldRotation.Forward.Dot( way ) > 0f ) f.Knows.Add( by );   // not behind its back
		}
	}

	public override bool? CanBotTarget( HostileBot bot, RustPlayer player )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		var f = Who( m, bot );
		return m.State == "round" && f.Drawn && MatchOf( player ) == m && !m.In[player.SteamId].Out && Foes( f, m.In[player.SteamId] );
	}

	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		var f = Who( m, bot );
		var by = Who( m, info.Attacker );
		if ( m.State != "round" || by == null || (by.P == null && !Foes( by, f )) ) return false;
		Struck( by, f );
		return true;
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return;
		bot.Inventory.Clear();   // no bag with a name on it
		Fell( m, Who( m, bot ), info );
	}

	// ------------------------------------------------------------------ hooks

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		if ( WaitingFor( player ) != null || MatchOf( player ) != null ) OnMatchLeave( player );
	}

	/// <summary>No /home or /tpa out of the game.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "ttt" && !IsAdmin( player ) ? "Leave the game first: /ttt leave" : null;

	/// <summary>Anyone may hurt anyone, once the search is over.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		var f = m.In[victim.SteamId];
		if ( m.State != "round" || f.Out ) return false;
		var by = Who( m, info.Attacker );
		if ( by == null ) return null;
		if ( by.P == null && !Foes( by, f ) ) return false;   // a bot hurts who it is after, never who stands in the way
		Struck( by, f );
		return null;
	}

	/// <summary>Nothing is said: the game makes them a watcher 2 seconds later.</summary>
	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null || m.In[player.SteamId].Out ) return;
		m.Room.Watch( player );
		Fell( m, m.In[player.SteamId], info );
	}

	void Fell( TraitorMatch m, TraitorPlayer f, RustLegacy.DamageInfo info )
	{
		f.Out = true;
		var by = Who( m, info.Attacker );
		if ( by == f ) by = null;
		if ( by != null ) by.Kills++;
		var weapon = by != null && info.Weapon != null ? info.Weapon : "";
		if ( info.Type == RustLegacy.DamageType.Explosion ) weapon = "an explosion";
		LeaveBody( m, f, by, weapon );
		if ( by != null ) Witness( m, f, by );
		After( 0f, () => { if ( _matches.Contains( m ) ) Check( m ); } );
	}

	/// <summary>Who watches is only heard by the others who do; this is for the 2 seconds before that, and for the admins, whom the game never
	/// limits.</summary>
	string Hush( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null || m.State == "over" || !m.In[player.SteamId].Out || player.HeardByWatchersOnly ) return null;
		Reply( player, "The dead do not talk." );
		return "";
	}

	public override string OnPlayerChat( RustPlayer player, string message ) => Hush( player );
	public override string OnChannelChat( RustPlayer player, string channel, string message ) => channel == "Watchers" ? null : Hush( player );

	public override Vector3? OnPlayerRespawn( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return null;
		return Spot( m );
	}

	/// <summary>Only a wipe of the island does it: who is out goes on watching.</summary>
	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		player.Inventory.Clear();
		if ( m.In[player.SteamId].Out ) m.Room.Watch( player );
	}

	// no bag with a name on it, and nothing made here
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
