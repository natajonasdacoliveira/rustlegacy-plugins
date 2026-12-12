// Murder: one of you hides a hatchet, one of the others hides the only gun, and nobody knows who is who. /murder opens the Games window:
// create a match or join one. Everyone gets a made-up name and the clothes that go with it, for one round.
// The murderer kills in one blow and can throw the hatchet. The others look for clues: 5 of them make a gun. Who shoots an innocent loses the gun
// and sees almost nothing for a while. A murderer who waits too long smokes.
// The murderer wins when nobody else is left, the others when the murderer is dead or the time is out. Several short rounds, then the ranking.
// Bots fill a match: they look for clues, run from the hatchet, one of them has the gun. With them one player is enough: the murderer in odd rounds,
// hunted by a bot in even ones. Who falls watches, and only talks to the others who watch.
// Several matches run at once, each in its own room (PluginRoom): the island and the other matches never see, hear or touch it.
// Your own inventory, health and position are put aside while you play and given back at the end, when you leave, when you disconnect and
// after a crash.
// Admins: /murder start starts now, /murder stop.
// Install: copy this file into the server's data folder, plugins/Murder.cs. Settings: plugins/config/Murder.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class MurderConfig
{
	/// <summary>Matches at the same time.</summary>
	public int MaxMatches { get; set; } = 4;
	/// <summary>Players choose the place, the rounds and the bots of a match they create; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	/// <summary>Players for a match without bots to start by itself, 3 at least.</summary>
	public int MinPlayers { get; set; } = 3;
	/// <summary>12 at most: one color each.</summary>
	public int MaxPlayers { get; set; } = 12;
	/// <summary>Bots fill a match up to this many players; who creates one can change it. 0: no bots.</summary>
	public int Bots { get; set; } = 8;
	/// <summary>Bots in all the matches together.</summary>
	public int MaxBots { get; set; } = 24;
	/// <summary>Aim of a bot with the gun, 0 (poor) to 1 (deadly).</summary>
	public float BotAccuracy { get; set; } = 0.35f;
	public int Rounds { get; set; } = 4;
	public float RoundMinutes { get; set; } = 4f;
	/// <summary>Meters from the middle of the place to its wall.</summary>
	public float Radius { get; set; } = 40f;
	/// <summary>Seconds between enough players and the start.</summary>
	public float LobbySeconds { get; set; } = 30f;
	/// <summary>Seconds without a kill before the murderer smokes.</summary>
	public float SmokeSeconds { get; set; } = 90f;
	/// <summary>Seconds without a gun, slow and nearly blind, for who shot an innocent.</summary>
	public float PunishSeconds { get; set; } = 25f;
	public int CluesForGun { get; set; } = 5;
	/// <summary>Seconds between two new clues.</summary>
	public float ClueSeconds { get; set; } = 10f;
}

/// <summary>A player or a bot.</summary>
public class MurderPlayer
{
	/// <summary>Null for a bot.</summary>
	public RustPlayer P { get; set; }
	/// <summary>A bot: its body, null once dead.</summary>
	public HostileBot Body { get; set; }
	/// <summary>The made-up name of this round: its place in the plugin's list, which gives the color and the clothes.</summary>
	public int Mask { get; set; }
	/// <summary>The name that floats over the head.</summary>
	public GameObject Tag { get; set; }
	/// <summary>Only ever told through Notify and ShowMenu, sent to that player alone: every game receives the HUD and the buttons of all the others,
	/// and a cheat would read it there.</summary>
	public bool Murderer { get; set; }
	public bool Gun { get; set; }
	/// <summary>Dead, or gone.</summary>
	public bool Out { get; set; }
	public int Clues { get; set; }
	public int Points { get; set; }
	/// <summary>Rounds as the murderer.</summary>
	public int Turns { get; set; }
	/// <summary>RealTime the punishment ends, 0: none.</summary>
	public float PunishedUntil { get; set; }
	public int Outside { get; set; }
	/// <summary>A bot: RealTime of its next idea; until when it knows who the murderer is; it holds its weapon; who it is about to kill.</summary>
	public float NextAt { get; set; }
	public float KnowsUntil { get; set; }
	public bool Drawn { get; set; }
	public MurderPlayer Prey { get; set; }
}

/// <summary>The hatchet in the air.</summary>
public class MurderThrow
{
	public MurderPlayer By { get; set; }
	public GameObject Prop { get; set; }
	public Vector3 From { get; set; }
	public Vector3 To { get; set; }
	public float At { get; set; }
	public float Seconds { get; set; }
	public int Round { get; set; }
}

/// <summary>One match, from its first player to its ranking. Never saved.</summary>
public class MurderMatch
{
	public string Id { get; set; } = "";
	public bool Private { get; set; }
	/// <summary>An evening of Party plays it: they are all there.</summary>
	public bool Together { get; set; }
	public int Rounds { get; set; }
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
	public PluginZone Field { get; set; }
	public Dictionary<string, MurderPlayer> In { get; set; } = new Dictionary<string, MurderPlayer>();
	public List<MurderPlayer> Bots { get; set; } = new List<MurderPlayer>();
	/// <summary>"" (waits for players), "look" (nobody can be hurt yet), "round" or "break".</summary>
	public string State { get; set; } = "";
	public int Round { get; set; }
	/// <summary>End of the state (RealTime).</summary>
	public float Until { get; set; }
	public MurderPlayer Murderer { get; set; }
	/// <summary>RealTime of the last kill, of the next clue, and of the hatchet's return to who threw it (0: they have it).</summary>
	public float KillAt { get; set; }
	public float ClueAt { get; set; }
	public float KnifeAt { get; set; }
	public bool Warned { get; set; }
	public bool Smokes { get; set; }
	public List<GameObject> Clues { get; set; } = new List<GameObject>();
	public List<GameObject> Guns { get; set; } = new List<GameObject>();
	/// <summary>The thrown hatchet, on the ground.</summary>
	public GameObject Knife { get; set; }
}

public class Murder : RustPlugin
{
	const string Accent = "#d8434e";
	const string Green = "#5be16b";
	const string Gold = "#ffd200";
	const string KnifeId = "murder_hatchet";
	const string GunId = "murder_revolver";
	const float LookSeconds = 8f;   // nobody can be hurt yet
	const float Meter = 39.37f;

	public override string Description => "One of you is the murderer, one of you has the only gun, and nobody knows who. /murder";

	MurderConfig _config;
	readonly List<MurderMatch> _matches = new List<MurderMatch>();
	int _lastId;
	/// <summary>SteamID → the card that player sees: sent again only when it changes.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>RealTime of the last call for players.</summary>
	float _saidAt = -1000f;
	/// <summary>A name says its color: easy to remember, easy to shout.</summary>
	readonly List<string> _names = new List<string> { "Cherry", "Denim", "Fern", "Honey", "Ginger", "Violet", "Peony", "Chalk", "Lagoon", "Walnut", "Pickle", "Biscuit" };
	readonly List<string> _colors = new List<string> { "#d8323c", "#3f6fe0", "#2f9e44", "#f0c930", "#ee7d22", "#9448d6", "#f283bd", "#f2f2f2", "#35c5d6", "#9a6238", "#a5e03a", "#d9b27c" };
	/// <summary>What a clue looks like.</summary>
	readonly List<string> _clues = new List<string> { "Paper", "Bandage", "Flare", "Blood Draw Kit", "Handmade Lockpick", "Small Water Bottle", "Can of Tuna", "Empty 9mm Casing" };

	public override string TileNote( RustPlayer player )
	{
		var waiting = 0;
		var playing = 0;
		foreach ( var m in _matches ) { waiting += m.Waiting.Count; playing += m.In.Count; }
		return waiting > 0 ? $"{waiting} waiting" : playing > 0 ? $"{playing} playing" : "";
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<MurderConfig>();
		_config.MinPlayers = Math.Clamp( _config.MinPlayers, 3, _names.Count );   // of two, each knows who the other is
		_config.MaxPlayers = Math.Clamp( _config.MaxPlayers, _config.MinPlayers, _names.Count );
		_config.Radius = Math.Clamp( _config.Radius, 20f, 150f );
		_config.CluesForGun = Math.Max( 1, _config.CluesForGun );
		DefineItem( new PluginItem { Id = KnifeId, Base = "Hatchet", Title = "Hidden Hatchet", Description = "One blow kills.", Tint = Accent,
			Stats = new Dictionary<string, float> { { "Damage", 1000f }, { "DamageMin", 1000f }, { "LosesCondition", 0f } } } );
		DefineItem( new PluginItem { Id = GunId, Base = "Revolver", Title = "One-Shot Revolver", Description = "One bullet kills. Then reload.", Tint = Gold,
			Stats = new Dictionary<string, float> { { "Damage", 200f }, { "DamageMin", 200f }, { "ClipSize", 1f }, { "LosesCondition", 0f } } } );
		for ( var i = 0; i < _names.Count; i++ )
		{
			DefineClothes( i, "Leather Vest", "vest" );
			DefineClothes( i, "Leather Pants", "pants" );
		}
		AddCommand( "murder", OnCommand, "Murder", false, "join | leave | role | throw" );
		AddTile( new PluginTile { Label = "Murder", Command = "/murder", Icon = "visibility_off", Category = "Play", Description = "One of you is the murderer, one has the only gun" } );
		var fields = new List<PluginMenuField>();
		fields.Add( PlaceField( PlaceNames, "", true ) );
		fields.Add( new PluginMenuField { Id = "rounds", Label = "Rounds", Type = "slider", Min = 1, Max = 10, Value = _config.Rounds.ToString() } );
		fields.Add( new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They join until there are this many players", Type = "slider", Min = 0, Max = _names.Count, Value = _config.Bots.ToString() } );
		ListGame( new PluginGameInfo
		{
			Title = "Murder", Command = "murder", Icon = "visibility_off", Color = Accent,
			Description = $"One of you is the murderer, one has the only gun, and nobody knows who. {(_config.Bots > 2 ? "Bots fill the match." : $"It starts by itself with {_config.MinPlayers} players.")} You lose nothing.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, MinPlayers = _config.Bots > 2 ? 1 : _config.MinPlayers, MaxPlayers = _config.MaxPlayers, Fields = fields,
			Pages = new List<PluginTile>
			{
				new PluginTile { Label = "Rules", Icon = "help", Command = "/murder role", Description = "And your role, during a match" },
				new PluginTile { Label = "Start now", Icon = "play_arrow", Command = "/murder start", Description = "With fewer players too", AdminOnly = true },
				new PluginTile { Label = "Stop", Icon = "stop", Command = "/murder stop", Description = "The match you are in, else all of them", AdminOnly = true },
			},
		} );
		Every( 1f, Tick );
	}

	/// <summary>For the color only: they stop nothing.</summary>
	void DefineClothes( int mask, string item, string piece ) =>
		DefineItem( new PluginItem { Id = $"murder_{piece}_{mask}", Base = item, Title = $"{_names[mask]} {item}", Dye = _colors[mask],
			Stats = new Dictionary<string, float> { { "Protection.Bullet", 0f }, { "Protection.Melee", 0f } } } );

	/// <summary>The match this player plays in, null: none.</summary>
	MurderMatch MatchOf( RustPlayer p )
	{
		if ( p != null ) foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) ) return m;
		return null;
	}

	MurderMatch MatchOf( HostileBot bot )
	{
		foreach ( var m in _matches ) if ( Who( m, bot ) != null ) return m;
		return null;
	}

	MurderPlayer Who( MurderMatch m, HostileBot bot )
	{
		if ( bot != null ) foreach ( var f in m.Bots ) if ( f.Body == bot ) return f;
		return null;
	}

	/// <summary>The player or bot behind an attack, null: nobody of this match.</summary>
	MurderPlayer Who( MurderMatch m, GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		var bot = attacker.Components.GetInAncestorsOrSelf<HostileBot>();
		if ( bot != null ) return Who( m, bot );
		var player = attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
		return player != null && MatchOf( player ) == m ? m.In[player.SteamId] : null;
	}

	/// <summary>The match this player waits for, null: none.</summary>
	MurderMatch WaitingFor( RustPlayer p )
	{
		foreach ( var m in _matches ) if ( m.Waiting.Contains( p.SteamId ) ) return m;
		return null;
	}

	/// <summary>Players and bots.</summary>
	List<MurderPlayer> All( MurderMatch m )
	{
		var list = new List<MurderPlayer>( m.In.Values );
		foreach ( var f in m.Bots ) list.Add( f );
		return list;
	}

	List<MurderPlayer> Alive( MurderMatch m )
	{
		var list = new List<MurderPlayer>();
		foreach ( var f in All( m ) ) if ( !f.Out && ThingOf( f ) != null ) list.Add( f );
		return list;
	}

	/// <summary>The body, null: none now.</summary>
	GameObject ThingOf( MurderPlayer f )
	{
		if ( f.P != null ) return f.P.IsValid() && !f.P.IsDead ? f.P.GameObject : null;
		return f.Body != null && f.Body.IsValid() ? f.Body.GameObject : null;
	}

	string Masked( MurderPlayer f ) => $"<color={_colors[f.Mask]}>{_names[f.Mask]}</color>";
	string RealName( MurderPlayer f ) => f.P != null ? f.P.DisplayName : $"{_names[f.Mask]} (bot)";

	/// <summary>With bots, one player is enough.</summary>
	int Needed( MurderMatch m ) => m.Fill > 2 ? 1 : _config.MinPlayers;

	// ------------------------------------------------------------------ the Games window

	/// <summary>No Room in it, so no Watch button: who came from the island could see the murders, leave and tell.</summary>
	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
		{
			var waits = m.State == "";
			list.Add( new PluginMatch { Id = m.Id, Place = m.Vote != null ? "Vote" : m.Place, State = waits ? $"waiting {m.Waiting.Count} / {Needed( m )}" : $"round {m.Round} / {m.Rounds}",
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
		string typedRounds = options["rounds"];   // a typed word: the script engine wants it for an out argument
		int rounds;
		if ( int.TryParse( typedRounds, out rounds ) ) m.Rounds = Math.Clamp( rounds, 1, 10 );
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
		else if ( what == "throw" ) Throw( p );
		else if ( what == "role" || (what == "" && MatchOf( p ) != null) ) Role( p );
		else if ( what == "start" && IsAdmin( p ) ) ForceStart( p );
		else if ( what == "stop" && IsAdmin( p ) )
		{
			var own = MatchOf( p );
			var stopped = 0;
			foreach ( var m in _matches.ToList() )
			{
				if ( m.State == "" || (own != null && own != m) ) continue;
				Finish( m, "An admin stopped the match." );
				stopped++;
			}
			Reply( p, stopped == 0 ? "No match is running." : stopped == 1 ? "Match stopped." : $"{stopped} matches stopped." );
		}
		else ShowGames( p );
	}

	/// <summary>The match this admin waits for, or a public one; nobody waits: a new one.</summary>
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
		var menu = new PluginMenu { Title = "Murder", Icon = "visibility_off", Color = Accent };
		if ( m != null )
		{
			var f = m.In[p.SteamId];
			menu.Text = f.Out ? "You are dead: watch, and talk with the others who fell."
				: $"You are <b>{Masked( f )}</b>. " + (f.Murderer ? $"<b><color={Accent}>You are the murderer.</color></b> Kill everyone, and do not get caught." : f.Gun ? $"<b><color={Gold}>You have a gun.</color></b> Find the murderer. Do not shoot anyone else." : $"<b><color={Green}>You are innocent.</color></b> Stay alive, look for clues.");
		}
		menu.Buttons.Add( new PluginMenuButton { Group = "Rules", Label = "One murderer", Description = "A hatchet that kills in one blow. Hide it, or throw it with Server plugin key 3 (K)", Icon = "skull", Color = Accent } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Rules", Label = "One gun", Description = "One innocent has it from the start. It falls when they die: the murderer cannot take it", Icon = "my_location", Color = Gold } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Rules", Label = $"{_config.CluesForGun} clues make a gun", Description = "Look for floating objects, E takes them. The murderer can take them too", Icon = "search", Color = Green } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Rules", Label = "Do not shoot an innocent", Description = $"You would lose the gun, slow and nearly blind for {_config.PunishSeconds:0} seconds", Icon = "block" } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Rules", Label = "Watch for smoke", Description = $"The murderer smokes after {_config.SmokeSeconds:0} seconds without a kill", Icon = "cloud" } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Points", Label = "Murderer: 3 points", Description = "When nobody else is left", Icon = "skull", Color = Accent } );
		menu.Buttons.Add( new PluginMenuButton { Group = "Points", Label = "Innocents: 1 point each", Description = "For those alive when the murderer is dead or the time is out. 2 more for who shot the murderer", Icon = "shield", Color = Green } );
		ShowMenu( p, menu );
	}

	// ------------------------------------------------------------------ before the start

	/// <summary>A match with the server's settings.</summary>
	MurderMatch NewMatch()
	{
		_lastId++;
		var m = new MurderMatch { Id = _lastId.ToString(), Rounds = Math.Max( 1, _config.Rounds ), Fill = _config.Bots };
		_matches.Add( m );
		return m;
	}

	void Register( RustPlayer p, MurderMatch m )
	{
		m.Waiting.Add( p.SteamId );
		Lobby( m );
		if ( m.Vote != null ) ShowVote( p, m.Vote, "/murder vote", Accent );
	}

	/// <summary>With a number: their choice. Without: the choices again.</summary>
	void Vote( RustPlayer p, string number )
	{
		var m = WaitingFor( p );
		if ( m == null || m.Vote == null ) { Reply( p, "No vote now." ); return; }
		var place = m.Vote.Cast( p.SteamId, number );
		if ( place == "" ) { ShowVote( p, m.Vote, "/murder vote", Accent ); return; }
		Reply( p, $"Your vote: <b>{place}</b>. <b>/murder vote</b> to change it." );
		if ( !OnlyBots( m ) ) return;
		m.StartsAt = 0f;   // nobody else to wait for
		Lobby( m );
	}

	void Unregister( RustPlayer p, MurderMatch m )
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
	bool Held( MurderMatch m ) => m.Private && !m.Together && m.StartsAt > RealTime.Now + 5f;

	/// <summary>Everyone on the server is in it, and has voted.</summary>
	bool OnlyBots( MurderMatch m ) => m.Fill > 2 && Players.Count() <= m.Waiting.Count && (m.Vote == null || m.Vote.AllVoted( m.Waiting ));

	/// <summary>Who waits changed: the countdown, and what they see of it.</summary>
	void Lobby( MurderMatch m )
	{
		var need = Needed( m );
		var enough = m.Waiting.Count >= need;
		if ( !enough ) m.StartsAt = 0f;
		else if ( m.StartsAt == 0f ) m.StartsAt = RealTime.Now + (OnlyBots( m ) ? 5f : m.Together ? 10f : m.Private ? 180f : _config.LobbySeconds);
		foreach ( var p in Players )
		{
			if ( !m.Waiting.Contains( p.SteamId ) ) continue;
			StartCard( p, Held( m ) && m.Waiting[0] == p.SteamId ? m.Waiting.Count : 0, m.StartsAt - RealTime.Now );
			SetHud( p, "lobby", new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "visibility_off", IconSize = 20, Row = true, Color = Accent,
				Text = Held( m ) ? $"Murder, private game: {m.Waiting.Count} here" : enough ? "Murder in <b>{time}</b>, " + (m.Waiting.Count == 1 ? "1 player" : $"{m.Waiting.Count} players") : $"Murder: {m.Waiting.Count} / {need} players, <b>{need - m.Waiting.Count} more needed</b>",
				Countdown = enough ? Math.Max( 1f, m.StartsAt - RealTime.Now ) : 0f } );
		}
	}

	/// <summary>Calls for players, once a minute at most: joining and leaving in a loop must not fill the chat.</summary>
	void Invite( RustPlayer by, MurderMatch m )
	{
		if ( RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		var text = $"<b>{by.DisplayName}</b> wants to play <color={Accent}>Murder</color>.";
		Broadcast( $"{text} <b>/murder join</b> to play." );
		foreach ( var p in Players )
			if ( p != by && !p.IsDead && Playing( p ) == "" && RoomOf( p ) == null ) Notify( p, new PluginNotice { Id = "invite", Title = "Murder", Text = text, Icon = "visibility_off", Color = Accent, Seconds = 12f, Accept = $"/games join murder {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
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

	void Start( MurderMatch m, bool forced )
	{
		m.StartsAt = 0f;
		var ready = new List<RustPlayer>();
		foreach ( var p in Players.ToList() )
		{
			if ( !m.Waiting.Contains( p.SteamId ) ) continue;
			var why = Refusal( p );
			if ( why == "" ) { ready.Add( p ); continue; }
			Unregister( p, m );
			Reply( p, $"You are out of the Murder match. {why}" );
		}
		var free = _config.MaxBots;
		foreach ( var other in _matches ) free -= other.Bots.Count;
		var bots = Math.Max( 0, Math.Min( free, Math.Min( m.Fill, _names.Count ) - ready.Count ) );
		// three at least, even forced: of two, each knows who the other is. The other matches may have taken all the bots.
		if ( ready.Count < (forced ? 1 : Needed( m )) || ready.Count + bots < 3 )
		{
			foreach ( var p in ready ) Reply( p, "Not enough players. Add bots, or try again later." );
			if ( ready.Count > 0 && Needed( m ) > 1 ) { Lobby( m ); return; }   // they still wait
			foreach ( var p in ready ) Unregister( p, m );
			_matches.Remove( m );
			return;
		}
		if ( m.Vote != null ) m.Place = m.Vote.Winner( m.Waiting );
		m.Vote = null;
		foreach ( var p in ready ) Unregister( p, m );
		m.Place = PickPlace( m.Place, PlaceNames );
		var center = FindPlace( m.Place );
		if ( center != null ) m.Room = CreateRoom( $"Murder {m.Id}" );
		if ( m.Room == null )
		{
			foreach ( var p in ready ) Reply( p, "The match could not start. Try again." );
			_matches.Remove( m );
			return;
		}
		m.Center = center.Value;
		m.Room.SetHour( 15.5f, true );
		m.Room.SetGrass( false );   // a clue in it would never be found
		m.Room.NoWear = true;
		m.Room.EndlessAmmo = true;
		m.Field = m.Room.AddZone( "field", m.Center, _config.Radius, 150f );
		m.Field.Wall = Accent;
		m.Field.WallStyle = "grid";
		m.Field.WallDistance = 15f;
		m.Field.Solid = "both";
		m.Field.NoRadiation = true;
		m.Room.WatchFly = m.Field;
		foreach ( var p in ready )
		{
			if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); continue; }   // the game keeps their things and gives them back
			CloseMenu( p );
			m.In[p.SteamId] = new MurderPlayer { P = p };
			// each in a team of one: no arrow over a friend of the server's teams, and friends can hurt each other
			m.Room.AddTeam( "Murder", "#ffffff" ).Add( p );
			// the real names, over the heads and of who talks
			SetHudStyle( p, "names", "display: none" );
			SetHudStyle( p, "voice", "display: none" );
			// the same buttons for everyone (see MurderPlayer.Murderer)
			SetButton( p, "role", "My role", "/murder role", 4 );
			SetButton( p, "throw", "Throw the hatchet", "/murder throw", 3 );
		}
		for ( var i = 0; i < bots; i++ ) m.Bots.Add( new MurderPlayer() );
		if ( m.In.Count == 0 || m.In.Count + m.Bots.Count < 3 ) { Finish( m, "Not enough players." ); return; }
		StartRound( m );
	}

	/// <summary>New names, new clothes, new roles.</summary>
	void StartRound( MurderMatch m )
	{
		m.Round++;
		m.State = "look";
		m.Until = RealTime.Now + LookSeconds;
		m.Warned = false;
		m.Smokes = false;
		m.KnifeAt = 0f;
		Clean( m );
		var masks = new List<int>();
		for ( var i = 0; i < _names.Count; i++ ) masks.Add( i );
		var all = All( m );
		foreach ( var f in all )
		{
			f.Mask = masks[Game.Random.Int( 0, masks.Count - 1 )];
			masks.Remove( f.Mask );
			f.Murderer = false;
			f.Gun = false;
			f.Out = false;
			f.Clues = 0;
			f.PunishedUntil = 0f;
			f.KnowsUntil = 0f;
			f.Drawn = false;
			f.Prey = null;
			f.NextAt = 0f;
		}
		m.Murderer = NextMurderer( m );
		m.Murderer.Murderer = true;
		m.Murderer.Turns++;
		all.Remove( m.Murderer );
		all[Game.Random.Int( 0, all.Count - 1 )].Gun = true;
		foreach ( var f in All( m ) )
		{
			if ( f.P == null ) { PutBot( m, f ); continue; }
			if ( f.P.IsDead ) Respawn( f.P );   // OnPlayerRespawned dresses them
			else
			{
				m.Room.Unwatch( f.P );
				Dress( m, f );
				f.P.Teleport( Spot( m ) );
			}
			Holster( f.P, LookSeconds );
			Notify( f.P, new PluginNotice { Id = "murder", Style = "banner", Place = "top", Title = f.Murderer ? "You are the murderer" : f.Gun ? "You have the only gun" : "You are innocent",
				Text = f.Murderer ? "Kill everyone, unseen. The hatchet is in your belt" : f.Gun ? "It is in your belt. Shoot the murderer, nobody else" : $"Trust nobody. {_config.CluesForGun} clues make a gun", Icon = f.Murderer ? "skull" : f.Gun ? "my_location" : "shield", Color = f.Murderer ? Accent : f.Gun ? Gold : Green, Seconds = 8f, Sound = "plugin_start" } );
		}
		for ( var i = 0; i < All( m ).Count + 4; i++ ) AddClue( m );
	}

	/// <summary>The hatchet and the gun stay in the belt while they cannot kill: one taken out would only tell.</summary>
	void Holster( RustPlayer p, float seconds )
	{
		SetItemCooldown( p, KnifeId, seconds );
		SetItemCooldown( p, GunId, seconds );
	}

	/// <summary>The player who was it the least. Alone with bots: the player, then a bot, then the player...</summary>
	MurderPlayer NextMurderer( MurderMatch m )
	{
		if ( m.In.Count == 1 && m.Bots.Count > 0 && m.Round % 2 == 0 ) return m.Bots[Game.Random.Int( 0, m.Bots.Count - 1 )];
		var least = new List<MurderPlayer>();
		foreach ( var f in m.In.Values )
		{
			if ( least.Count > 0 && f.Turns > least[0].Turns ) continue;
			if ( least.Count > 0 && f.Turns < least[0].Turns ) least.Clear();
			least.Add( f );
		}
		return least[Game.Random.Int( 0, least.Count - 1 )];
	}

	/// <summary>The clothes of their name, what their role gives, and the name over their head. Hands empty: a weapon out in the first second would tell.</summary>
	void Dress( MurderMatch m, MurderPlayer f )
	{
		var p = f.P;
		p.Health = p.MaxHealth;
		p.Bleeding = 0f;
		SetMovement( p );
		RemoveHud( p, "blind" );
		Refit( m, f );
		NameTag( m, f );
	}

	/// <summary>Their whole inventory again, from what they have now.</summary>
	void Refit( MurderMatch m, MurderPlayer f )
	{
		f.P.Inventory.Clear();
		Give( f.P, $"murder_vest_{f.Mask}" );
		Give( f.P, $"murder_pants_{f.Mask}" );
		if ( f.Murderer && m.KnifeAt == 0f ) Give( f.P, KnifeId );
		if ( f.Gun )
		{
			f.P.Inventory.Give( ItemVariants.Find( GunId ), 1, 1 );   // loaded
			Give( f.P, "9mm Ammo", 8 );
		}
		HoldSlot( f.P, 0 );
	}

	void NameTag( MurderMatch m, MurderPlayer f )
	{
		RemoveProp( f.Tag );
		var body = ThingOf( f );
		if ( body == null ) return;
		f.Tag = m.Room.SpawnProp( "", body.WorldPosition, 0f, false );
		SetPropText( f.Tag, _names[f.Mask], _colors[f.Mask], 24f, 0.45f, 20f );
		if ( f.P != null ) AttachProp( f.Tag, f.P, "head" );
		else AttachProp( f.Tag, f.Body, "head" );
	}

	/// <summary>Nothing of the round before stays on the ground.</summary>
	void Clean( MurderMatch m )
	{
		foreach ( var prop in m.Clues ) RemoveProp( prop );
		foreach ( var prop in m.Guns ) RemoveProp( prop );
		m.Clues.Clear();
		m.Guns.Clear();
		RemoveProp( m.Knife );
		m.Knife = null;
		foreach ( var corpse in Scene.GetAllComponents<PlayerCorpse>().ToList() ) if ( RoomOf( corpse.GameObject ) == m.Room ) corpse.GameObject.Destroy();
	}

	Vector3 Spot( MurderMatch m )
	{
		var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.8f );
		return (spot == null ? m.Center : spot.Value) + Vector3.Up * 10f;
	}

	/// <summary>An item that floats at knee height, taken with E.</summary>
	GameObject Floating( MurderMatch m, Vector3 at, string item, string style, float size, string use, string light )
	{
		var ground = RoomTrace.RunIn( Scene.Trace.Ray( at + Vector3.Up * 30f, at + Vector3.Down * 2000f ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ), m.Room.Id );
		var prop = m.Room.SpawnProp( "", ground.Hit ? ground.EndPosition : at, Game.Random.Float( 0f, 360f ), false );
		SetPropItem( prop, new PluginFloat { Item = item, Style = style, Size = size, Raise = -0.6f } );
		SetPropUse( prop, use );
		SetLight( prop, light, 2.5f );   // a small thing on dark ground: seen from afar, not through walls
		return prop;
	}

	// ------------------------------------------------------------------ the clock

	/// <summary>Every second.</summary>
	void Tick()
	{
		foreach ( var m in _matches.ToList() )
		{
			if ( m.State != "" ) Play( m );
			else if ( m.StartsAt > 0f && RealTime.Now >= m.StartsAt ) Start( m, false );
		}
	}

	void Play( MurderMatch m )
	{
		foreach ( var f in new List<MurderPlayer>( m.In.Values ) )
		{
			if ( !m.Room.Has( f.P ) ) { Gone( m, f ); return; }   // something else took them out of the room
			// another plugin's teleport, asked for before the start: back to the match (3 s: a teleport takes a moment to show here)
			f.Outside = f.Out || f.P.IsDead || m.Field.Contains( f.P.WorldPosition ) ? 0 : f.Outside + 1;
			if ( f.Outside >= 3 ) { f.Outside = 0; f.P.Teleport( Spot( m ) ); }
			if ( f.PunishedUntil == 0f || RealTime.Now < f.PunishedUntil ) continue;
			f.PunishedUntil = 0f;
			SetMovement( f.P );
			Earn( m, f );
		}
		if ( RealTime.Now >= m.Until )
		{
			if ( m.State == "round" ) EndRound( m, false, "Time is up" );
			else if ( m.State == "break" )
			{
				if ( m.Round >= m.Rounds ) { Finish( m, "" ); return; }
				StartRound( m );
			}
			else
			{
				m.State = "round";
				foreach ( var f in m.In.Values ) Holster( f.P, 0f );
				m.Until = RealTime.Now + Math.Max( 1f, _config.RoundMinutes ) * 60f;
				m.KillAt = RealTime.Now;
				m.ClueAt = RealTime.Now + _config.ClueSeconds;
				m.Murderer.NextAt = RealTime.Now + Game.Random.Float( 12f, 25f );
				m.Room.NotifyAll( new PluginNotice { Id = "start", Style = "banner", Place = "top", Title = "It begins", Text = "From now on, anyone can die", Icon = "visibility_off", Color = Accent, Seconds = 3f, Sound = "plugin_gong" } );
				Check( m );
			}
		}
		if ( m.State == "round" )
		{
			if ( RealTime.Now >= m.ClueAt )
			{
				m.ClueAt = RealTime.Now + _config.ClueSeconds;
				if ( m.Clues.Count < 24 ) AddClue( m );
			}
			if ( m.KnifeAt > 0f && RealTime.Now >= m.KnifeAt ) KnifeBack( m );
			Smoke( m );
		}
		if ( m.State == "round" || m.State == "look" ) foreach ( var f in m.Bots ) if ( !f.Out && ThingOf( f ) != null ) LeadBot( m, f );
		foreach ( var f in m.In.Values ) ShowCard( m, f );
	}

	/// <summary>A murderer who waits is given away, after a warning to them alone.</summary>
	void Smoke( MurderMatch m )
	{
		var body = ThingOf( m.Murderer );
		var idle = RealTime.Now - m.KillAt;
		if ( body == null || idle < _config.SmokeSeconds - 15f ) return;
		if ( !m.Warned )
		{
			m.Warned = true;
			if ( m.Murderer.P != null ) Notify( m.Murderer.P, new PluginNotice { Id = "murder", Style = "banner", Place = "top", Title = "Kill someone", Text = "In {time} you will smoke, and they will all know", Icon = "cloud", Color = Accent, Seconds = 15f, Sound = "plugin_heart" } );
		}
		if ( idle < _config.SmokeSeconds ) return;
		PlayEffect( new PluginEffect { Image = "smoke", Color = "#151515", Seconds = 1.2f, Count = 14, Size = 0.7f, Life = 2.5f, Speed = 0.5f, Gravity = -0.08f, Opacity = 0.8f, Trail = true }, body, new Vector3( 0f, 0f, 100f ) );
		if ( m.Smokes ) return;
		m.Smokes = true;
		m.Room.PlaySound( "plugin_smoke", body.WorldPosition, 30f );
		m.Room.NotifyAll( new PluginNotice { Id = "smoke", Style = "banner", Place = "top", Title = "The murderer smokes", Text = "Follow the black smoke, until the next kill", Icon = "cloud", Color = Gold, Seconds = 5f, Sound = "plugin_bell" } );
	}

	/// <summary>Nothing here that only the murderer or the gun has (see MurderPlayer.Murderer).</summary>
	void ShowCard( MurderMatch m, MurderPlayer f )
	{
		var rows = new List<string> { $"Round|{m.Round} / {m.Rounds}", $"Points|{f.Points}" };
		if ( !f.Out ) rows.Insert( 0, $"Clues|<b>{f.Clues} / {_config.CluesForGun}</b>" );
		var title = (f.Out ? "<b>You are dead</b>" : $"You are <b>{Masked( f )}</b>") + "  {time}";
		var key = $"{m.Id} {m.State} {title} {string.Join( ";", rows )}";
		if ( _shown.ContainsKey( f.P.SteamId ) && _shown[f.P.SteamId] == key ) return;
		_shown[f.P.SteamId] = key;
		SetHud( f.P, "card", new PluginHudBlock { X = 100, Y = 50, Look = "card", Color = _colors[f.Mask], Text = title, Rows = rows, Countdown = Math.Max( 1f, m.Until - RealTime.Now ) } );
	}

	/// <summary>Someone fell or left: is the round over?</summary>
	void Check( MurderMatch m )
	{
		if ( m.In.Count == 0 ) { Close( m ); return; }
		if ( m.In.Count + m.Bots.Count == 1 ) { Finish( m, "Everyone else left." ); return; }
		if ( m.State != "round" && m.State != "look" ) return;
		if ( m.Murderer.Out ) { EndRound( m, false, "The murderer is out" ); return; }
		var innocents = 0;
		foreach ( var f in Alive( m ) ) if ( !f.Murderer ) innocents++;
		if ( innocents == 0 ) EndRound( m, true, "Nobody else is left" );
		else if ( m.In.Values.All( x => x.Out ) ) EndRound( m, true, "No player is left to stop the murderer" );   // the murderer is a bot: nobody watches bots for minutes
	}

	/// <summary>Who it was, with the real names over the heads.</summary>
	void EndRound( MurderMatch m, bool murderer, string why )
	{
		m.State = "break";
		m.Until = RealTime.Now + 9f;
		if ( murderer ) m.Murderer.Points += 3;
		foreach ( var f in Alive( m ) )
		{
			if ( !murderer && !f.Murderer ) f.Points++;
			SetPropText( f.Tag, RealName( f ), _colors[f.Mask], 24f, 0.45f, 30f );
			if ( f.P == null ) { Calm( f ); f.Body.GoTo = f.Body.WorldPosition; }
		}
		foreach ( var f in m.In.Values )
		{
			RemoveHud( f.P, "blind" );
			SetMovement( f.P );
			f.PunishedUntil = 0f;
			Notify( f.P, new PluginNotice { Id = "murder", Style = "banner", Place = "top", Title = murderer ? "The murderer wins" : "The innocents win", Text = $"{why}. The murderer was {Masked( m.Murderer )}: <b>{RealName( m.Murderer )}</b>", Icon = murderer ? "skull" : "shield", Color = murderer ? Accent : Green, Seconds = 8f, Sound = f.Murderer == murderer ? "plugin_win" : "plugin_lose" } );
		}
	}

	/// <summary>Everyone home, then the ranking.</summary>
	void Finish( MurderMatch m, string stopped )
	{
		var menu = new PluginMenu { Title = "Murder", Icon = "emoji_events", Color = Accent, Text = stopped != "" ? stopped : "3 points for a murderer who killed everyone, 1 for an innocent still alive, 2 for who shot the murderer." };
		var left = All( m );
		for ( var rank = 1; left.Count > 0; rank++ )
		{
			var best = left[0];
			foreach ( var f in left ) if ( f.Points > best.Points ) best = f;
			left.Remove( best );
			if ( m.Round > 0 ) menu.Buttons.Add( new PluginMenuButton { Label = $"{rank}. {RealName( best )}", Description = best.Points == 1 ? "1 point" : $"{best.Points} points", Icon = rank == 1 ? "emoji_events" : "military_tech", Color = rank == 1 ? Gold : "" } );
		}
		if ( stopped == "" )
		{
			var scores = new Dictionary<string, int>();
			foreach ( var f in m.In.Values ) scores[f.P.SteamId] = f.Points;
			MatchOver( m.Id, scores );
		}
		menu.Buttons.Add( new PluginMenuButton { Label = "Play again", Icon = "replay", Color = Accent, Bottom = true, Command = "/murder join" } );
		foreach ( var f in new List<MurderPlayer>( m.In.Values ) )
		{
			TakeOut( m, f );
			ShowMenu( f.P, menu );
		}
		Close( m );
	}

	/// <summary>The bots, the props and the wall go with the room.</summary>
	void Close( MurderMatch m )
	{
		_matches.Remove( m );
		if ( m.Room != null ) m.Room.Close();
	}

	/// <summary>They leave before the end: everyone knows, or they would be looked for.</summary>
	void Gone( MurderMatch m, MurderPlayer f )
	{
		var played = !f.Out && m.State != "break";
		if ( played && f.Gun ) DropGun( m, f );
		f.Out = true;
		TakeOut( m, f );
		if ( played ) m.Room.NotifyAll( new PluginNotice { Title = $"{Masked( f )} left the match", Icon = "logout", Color = Accent, Seconds = 5f } );
		Check( m );
	}

	/// <summary>Out of the room, which puts them back where they were, with their things; what the match changed for them goes.</summary>
	void TakeOut( MurderMatch m, MurderPlayer f )
	{
		var p = f.P;
		m.In.Remove( p.SteamId );
		_shown.Remove( p.SteamId );
		RemoveProp( f.Tag );
		SetMovement( p );
		SetHudStyle( p, "names", "" );
		SetHudStyle( p, "voice", "" );
		RemoveHud( p, "card" );
		RemoveHud( p, "blind" );
		RemoveButton( p, "role" );
		RemoveButton( p, "throw" );
		CloseNotice( p, "murder" );
		CloseMenu( p );
		m.Room.Remove( p );
	}

	// ------------------------------------------------------------------ the clues and the gun

	void AddClue( MurderMatch m )
	{
		var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.9f );
		if ( spot != null ) m.Clues.Add( Floating( m, spot.Value, _clues[Game.Random.Int( 0, _clues.Count - 1 )], "turn", 50f, "Take the clue", Green ) );
	}

	/// <summary>The murderer takes them too, or a player who walks past one would give themselves away.</summary>
	void TakeClue( MurderMatch m, MurderPlayer f, GameObject clue )
	{
		m.Clues.Remove( clue );
		RemoveProp( clue );
		if ( f.P != null ) PlaySound( f.P, "plugin_paper" );
		f.Clues = Math.Min( f.Clues + 1, _config.CluesForGun );
		Earn( m, f );
		if ( f.P != null ) ShowCard( m, f );
	}

	/// <summary>Enough clues: a gun, once they may hold one. The count starts again for everyone: stuck at the top on the card, it would tell a cheat who
	/// has the gun.</summary>
	void Earn( MurderMatch m, MurderPlayer f )
	{
		if ( m.State == "break" || f.Out || f.PunishedUntil > 0f || f.Clues < _config.CluesForGun ) return;
		f.Clues = 0;
		if ( !f.Murderer && !f.Gun ) { GetGun( m, f, "Your clues made a gun" ); return; }
		if ( f.P != null ) Notify( f.P, new PluginNotice { Title = f.Murderer ? "No gun for the murderer" : "You already have a gun", Text = "But nobody else will find those clues", Icon = "search", Color = f.Murderer ? Accent : Gold, Seconds = 4f } );
	}

	void GetGun( MurderMatch m, MurderPlayer f, string title )
	{
		f.Gun = true;
		if ( f.P == null ) return;   // a bot only shows it to shoot
		Refit( m, f );
		Notify( f.P, new PluginNotice { Id = "murder", Style = "banner", Place = "top", Title = title, Text = "It is in your belt. Shoot the murderer, nobody else", Icon = "my_location", Color = Gold, Seconds = 5f, Sound = "plugin_latch" } );
	}

	void DropGun( MurderMatch m, MurderPlayer f )
	{
		f.Gun = false;
		var at = f.P != null ? f.P.WorldPosition : f.Body.WorldPosition;
		m.Guns.Add( Floating( m, at, GunId, "turn", 60f, "Take the gun", Gold ) );
		m.Room.PlaySound( "plugin_metal_fall", at, 25f );
	}

	/// <summary>A player: a bot never shoots an innocent (Aims).</summary>
	void Punish( MurderMatch m, MurderPlayer f )
	{
		DropGun( m, f );
		f.PunishedUntil = RealTime.Now + _config.PunishSeconds;
		Refit( m, f );
		SetMovement( f.P, 0.55f, 0.7f );
		SetHud( f.P, "blind", new PluginHudBlock { X = 50, Y = 50, Blind = true, Color = Accent, Text = "You shot an innocent  <b>{time}</b>", Countdown = _config.PunishSeconds, Css = "width: 6000px; height: 4000px; font-size: 30px; background-color: rgba( 20, 0, 0, 0.86 ); justify-content: center; align-items: center;" } );
		PlaySound( f.P, "plugin_lose" );
	}

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		var m = MatchOf( player );
		if ( m == null || m.State == "break" || m.In[player.SteamId].Out ) return;
		var f = m.In[player.SteamId];
		if ( m.Clues.Contains( prop ) ) TakeClue( m, f, prop );
		else if ( prop == m.Knife )
		{
			if ( f.Murderer ) KnifeBack( m );
			else Notify( player, "Better not touch it. Someone will come back for it...", "", 3f );
		}
		else if ( m.Guns.Contains( prop ) )
		{
			// only this player reads it: who is refused keeps the secret
			if ( f.Murderer ) Notify( player, "A murderer cannot take the gun", "", 3f );
			else if ( f.Gun ) Notify( player, "You already have one", "", 3f );
			else if ( f.PunishedUntil > 0f ) Notify( player, $"Not for {Math.Max( 1, (int)(f.PunishedUntil - RealTime.Now) )} seconds: you shot an innocent", "", 3f );
			else TakeGun( m, f, prop );
		}
	}

	void TakeGun( MurderMatch m, MurderPlayer f, GameObject gun )
	{
		m.Guns.Remove( gun );
		RemoveProp( gun );
		GetGun( m, f, "You have a gun" );
	}

	// ------------------------------------------------------------------ the hatchet

	/// <summary>It flies straight for 18 m at most and kills the first body on its way. Every machine plays the same move, the host decides who is hit.</summary>
	void Throw( RustPlayer p )
	{
		var m = MatchOf( p );
		if ( m == null ) { Reply( p, "Only during a match." ); return; }
		var f = m.In[p.SteamId];
		if ( f.Out || !f.Murderer ) { Notify( p, "Only the murderer has something to throw", "", 3f ); return; }
		if ( m.State != "round" || m.KnifeAt > 0f ) return;
		if ( !IsItem( p.Inventory.ActiveStack, KnifeId ) ) { Notify( p, "Take the hatchet in hand first", "", 3f ); return; }
		var way = p.Controller.EyeAngles.ToRotation().Forward;
		var from = p.WorldPosition + Vector3.Up * 58f;
		var to = from + way * 18f * Meter;
		var wall = RoomTrace.RunIn( Scene.Trace.Ray( from, to ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ), m.Room.Id );
		if ( wall.Hit ) to = wall.EndPosition - way * 6f;
		var yaw = p.Controller.EyeAngles.yaw;
		var fly = new MurderThrow { By = f, From = from, To = to, At = RealTime.Now, Seconds = Math.Max( 0.05f, from.Distance( to ) / (20f * Meter) ), Round = m.Round };
		fly.Prop = m.Room.SpawnProp( "models/legacy/held_hatchet/held_hatchet.vmdl", from, yaw, false );
		MoveProp( fly.Prop, to, yaw, fly.Seconds, 900f );
		m.Room.PlaySound( "plugin_slice", from, 20f );
		m.KnifeAt = RealTime.Now + 15f;   // back in their belt by then, if they do not fetch it
		Refit( m, f );
		Fly( m, fly, from );
	}

	void Fly( MurderMatch m, MurderThrow fly, Vector3 last )
	{
		if ( !_matches.Contains( m ) || m.State != "round" || m.Round != fly.Round ) { RemoveProp( fly.Prop ); return; }
		var part = Math.Min( 1f, (RealTime.Now - fly.At) / fly.Seconds );
		var now = fly.From + (fly.To - fly.From) * part;
		MurderPlayer hit = null;
		foreach ( var f in Alive( m ) )
		{
			if ( f == fly.By ) continue;
			// the nearest point of this step to the middle of the body, half a meter wide and 1.9 m tall
			var middle = ThingOf( f ).WorldPosition + Vector3.Up * 37f;
			var step = now - last;
			var along = step.Length < 1f ? 0f : Math.Clamp( (middle - last).Dot( step ) / step.Dot( step ), 0f, 1f );
			var off = middle - (last + step * along);
			if ( off.WithZ( 0f ).Length < 22f && Math.Abs( off.z ) < 40f ) { hit = f; break; }
		}
		if ( hit == null && part < 1f ) { After( 0.04f, () => Fly( m, fly, now ) ); return; }
		RemoveProp( fly.Prop );
		m.Room.PlaySound( hit != null ? "plugin_chop" : "plugin_wood_hit", now, 25f );
		m.Knife = Floating( m, now, KnifeId, "still", 60f, "Take the hatchet", Accent );
		if ( hit == null ) return;
		var blow = new RustLegacy.DamageInfo( 1000f, RustLegacy.DamageType.Melee, fly.By.P.GameObject, now );
		blow.Weapon = "Hidden Hatchet";
		if ( hit.P != null ) hit.P.TakeDamage( blow );
		else hit.Body.TakeDamage( blow );
	}

	void KnifeBack( MurderMatch m )
	{
		m.KnifeAt = 0f;
		RemoveProp( m.Knife );
		m.Knife = null;
		if ( m.Murderer.Out || m.Murderer.P == null ) return;
		Refit( m, m.Murderer );
		Notify( m.Murderer.P, "The hatchet is back in your belt", "", 3f );
	}

	// ------------------------------------------------------------------ bots

	/// <summary>A new body, empty-handed whatever its role: the others must not know either.</summary>
	void PutBot( MurderMatch m, MurderPlayer f )
	{
		RemoveBot( f.Body );
		var name = _names[f.Mask];
		DefineBot( new PluginBot { Name = name, Behavior = "fighter", Kit = BotKit( f ), Range = _config.Radius, Accuracy = _config.BotAccuracy, Team = f.Murderer ? "murderer" : "crowd", HideName = true } );
		f.Body = m.Room.SpawnBot( name, Spot( m ), Game.Random.Float( 0f, 360f ) );
		if ( f.Body == null ) { f.Out = true; return; }
		f.Body.Home = m.Center;
		f.Body.Field = m.Field;
		f.Body.Rush = true;   // it fights nobody until Draw
		f.Body.GoTo = f.Body.WorldPosition;
		NameTag( m, f );
	}

	Dictionary<string, int> BotKit( MurderPlayer f )
	{
		var kit = new Dictionary<string, int>();
		kit[$"murder_vest_{f.Mask}"] = 1;
		kit[$"murder_pants_{f.Mask}"] = 1;
		if ( f.Drawn && f.Murderer ) kit[KnifeId] = 1;
		else if ( f.Drawn )
		{
			kit["Revolver"] = 1;   // a bot shoots as the game's own item whatever its kit says: Mortal makes one hit enough
			kit["9mm Ammo"] = 60;
		}
		return kit;
	}

	/// <summary>Weapon out: it fights now. The murderer goes for the nearest of them all, the others only for the murderer: CanBotTarget says which players, the
	/// teams say which bots.</summary>
	void Draw( MurderPlayer f, MurderPlayer foe )
	{
		f.Prey = foe;
		if ( f.Drawn ) return;
		f.Drawn = true;
		EquipBot( f.Body, BotKit( f ) );
		f.Body.Rush = false;
		f.Body.GoTo = null;
	}

	/// <summary>Weapon away, one of the crowd again.</summary>
	void Calm( MurderPlayer f )
	{
		f.Prey = null;
		f.Body.Rush = true;
		if ( !f.Drawn ) return;
		f.Drawn = false;
		EquipBot( f.Body, BotKit( f ) );
	}

	float Apart( GameObject a, GameObject b ) => a.WorldPosition.Distance( b.WorldPosition ) / Meter;

	/// <summary>Within this many meters, and nothing between them.</summary>
	bool Sees( MurderMatch m, GameObject a, GameObject b, float meters ) => Apart( a, b ) < meters
		&& !RoomTrace.RunIn( Scene.Trace.Ray( a.WorldPosition + Vector3.Up * 60f, b.WorldPosition + Vector3.Up * 50f ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ), m.Room.Id ).Hit;

	/// <summary>Every second.</summary>
	void LeadBot( MurderMatch m, MurderPlayer f )
	{
		if ( m.State == "round" && f.Murderer ) { LeadMurderer( m, f ); return; }
		var me = f.Body.GameObject;
		var killer = ThingOf( m.Murderer );
		if ( m.State == "round" && killer != null && m.Murderer != f && (m.Smokes || ShowsKnife( m ))
			&& Sees( m, me, killer, f.Gun && !m.Smokes ? 9f : 18f ) )   // the gun sees less far, or it would end each round at the first hatchet drawn
			f.KnowsUntil = RealTime.Now + 6f;
		if ( killer != null && RealTime.Now < f.KnowsUntil )
		{
			if ( f.Gun ) { Draw( f, m.Murderer ); return; }
			if ( RealTime.Now < f.NextAt ) return;
			f.NextAt = RealTime.Now + 3f;
			f.Body.GoTo = AwayFrom( m, killer.WorldPosition );
			return;
		}
		if ( f.Drawn ) { Calm( f ); f.NextAt = 0f; }
		// what it came for, or what it walks past
		foreach ( var clue in m.Clues ) if ( Apart( me, clue ) < 1.5f ) { TakeClue( m, f, clue ); break; }
		if ( !f.Gun && !f.Murderer ) foreach ( var gun in m.Guns ) if ( Apart( me, gun ) < 1.5f ) { TakeGun( m, f, gun ); break; }
		if ( RealTime.Now < f.NextAt ) return;
		f.NextAt = RealTime.Now + Game.Random.Float( 6f, 14f );
		var dice = Game.Random.Int( 0, 9 );
		// seldom straight to a clue: seven of them would leave none to a player
		if ( !f.Gun && !f.Murderer && m.Guns.Count > 0 && dice < 4 ) f.Body.GoTo = m.Guns[0].WorldPosition;
		else if ( m.Clues.Count > 0 && dice > 7 ) f.Body.GoTo = m.Clues[Game.Random.Int( 0, m.Clues.Count - 1 )].WorldPosition;
		else f.Body.GoTo = Spot( m );
	}

	/// <summary>The murderer has the hatchet in hand.</summary>
	bool ShowsKnife( MurderMatch m ) => m.Murderer.P != null ? IsItem( m.Murderer.P.Inventory.ActiveStack, KnifeId ) : m.Murderer.Drawn;

	/// <summary>Of a few free spots, the one furthest from there.</summary>
	Vector3 AwayFrom( MurderMatch m, Vector3 danger )
	{
		var best = Spot( m );
		for ( var i = 0; i < 4; i++ )
		{
			var spot = Spot( m );
			if ( spot.Distance( danger ) > best.Distance( danger ) ) best = spot;
		}
		return best;
	}

	/// <summary>It walks among the others, strikes someone nobody else is near, then goes away and waits.</summary>
	void LeadMurderer( MurderMatch m, MurderPlayer f )
	{
		var me = f.Body.GameObject;
		if ( f.Prey != null )
		{
			if ( !f.Prey.Out && ThingOf( f.Prey ) != null && RealTime.Now < f.NextAt ) return;
			Calm( f );
			f.NextAt = RealTime.Now + Game.Random.Float( 14f, 28f );
			f.Body.GoTo = AwayFrom( m, f.Body.WorldPosition );
			return;
		}
		MurderPlayer near = null;
		var around = 0;
		foreach ( var other in Alive( m ) )
		{
			if ( other == f || !Sees( m, me, ThingOf( other ), 16f ) ) continue;
			around++;
			if ( near == null || Apart( me, ThingOf( other ) ) < Apart( me, ThingOf( near ) ) ) near = other;
		}
		// about to smoke, it strikes whoever looks on
		var hurried = RealTime.Now - m.KillAt > _config.SmokeSeconds * 0.7f;
		if ( near != null && RealTime.Now >= f.NextAt && Apart( me, ThingOf( near ) ) < 10f && (around == 1 || hurried) )
		{
			f.NextAt = RealTime.Now + 9f;   // then it gives up
			Draw( f, near );
			return;
		}
		foreach ( var clue in m.Clues ) if ( Apart( me, clue ) < 1.5f ) { TakeClue( m, f, clue ); break; }
		if ( (f.Body.GoTo.Value - f.Body.WorldPosition).WithZ( 0f ).Length > 80f && Game.Random.Int( 0, 7 ) > 0 ) return;
		// toward someone, as anyone looking for clues would
		var all = Alive( m );
		var to = all[Game.Random.Int( 0, all.Count - 1 )];
		f.Body.GoTo = to == f ? Spot( m ) : ThingOf( to ).WorldPosition;
	}

	/// <summary>A bot hurts who it is after, never who stands in the way: only players make that mistake.</summary>
	bool Aims( MurderPlayer by, MurderPlayer victim ) => by.P != null || by.Murderer || victim.Murderer;

	public override bool? CanBotTarget( HostileBot bot, RustPlayer player )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		var f = Who( m, bot );
		return m.State == "round" && f.Drawn && MatchOf( player ) == m && !m.In[player.SteamId].Out && Aims( f, m.In[player.SteamId] );
	}

	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		var by = Who( m, info.Attacker );
		if ( m.State != "round" || by == null || !Aims( by, Who( m, bot ) ) ) return false;
		if ( !Grazes( info ) ) return true;
		bot.TakeDamage( Mortal( info ) );
		return false;
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return;
		bot.Inventory.Clear();   // no bag
		Fell( m, Who( m, bot ), Who( m, info.Attacker ) );
	}

	// ------------------------------------------------------------------ deaths

	/// <summary>Nothing is announced: the body says it. <paramref name="by"/>: who did it, null: nobody.</summary>
	void Fell( MurderMatch m, MurderPlayer f, MurderPlayer by )
	{
		f.Out = true;
		RemoveProp( f.Tag );
		if ( f.Gun ) DropGun( m, f );
		if ( by != null && by != f && by.Murderer )
		{
			m.KillAt = RealTime.Now;
			m.Warned = false;
			m.Smokes = false;
			if ( by.P != null ) CloseNotice( by.P, "murder" );
		}
		else if ( by != null && by != f && f.Murderer ) by.Points += 2;
		else if ( by != null && by != f && by.Gun ) Punish( m, by );
		After( 0f, () => { if ( _matches.Contains( m ) ) Check( m ); } );
	}

	/// <summary>The game makes them a watcher 2 seconds later.</summary>
	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null || m.In[player.SteamId].Out ) return;
		RemoveHud( player, "blind" );
		m.Room.Watch( player );
		Fell( m, m.In[player.SteamId], Who( m, info.Attacker ) );
	}

	/// <summary>Anyone may hurt anyone once the round is on, whatever the server's PvP says.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		if ( m.State != "round" || m.In[victim.SteamId].Out ) return false;
		if ( info.Attacker == null ) return null;
		var by = Who( m, info.Attacker );
		if ( by == null || !Aims( by, m.In[victim.SteamId] ) ) return false;
		if ( !Grazes( info ) ) return true;
		victim.TakeDamage( Mortal( info ) );
		return false;
	}

	/// <summary>One bullet kills anyone, the murderer too, whoever shoots: a lighter one comes again as a deadly one.</summary>
	bool Grazes( RustLegacy.DamageInfo info ) => info.Type == RustLegacy.DamageType.Bullet && info.Amount < 1000f;
	RustLegacy.DamageInfo Mortal( RustLegacy.DamageInfo info )
	{
		info.Amount = 1000f;
		return info;
	}

	// ------------------------------------------------------------------ hooks

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		if ( WaitingFor( player ) != null || MatchOf( player ) != null ) OnMatchLeave( player );
	}

	/// <summary>No /home or /tpa out of the game.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "murder" && !IsAdmin( player ) ? "Leave the game first: /murder leave" : null;

	/// <summary>The living write to their match under their made-up name; the dead, who are only heard by those who watch, wait the 2 seconds before
	/// that. Null: the line goes out as it is.</summary>
	string Say( RustPlayer player, string message )
	{
		var m = MatchOf( player );
		if ( m == null || m.State == "break" || player.HeardByWatchersOnly ) return null;
		var f = m.In[player.SteamId];
		if ( f.Out ) { Reply( player, "The dead do not talk." ); return ""; }
		message = FilterChat( player, message );   // muted, or stopped by another plugin: a muted player's unknown /command comes this far
		if ( message == "" ) return "";
		Puts( $"match {m.Id}, {player.DisplayName} as {_names[f.Mask]}: {message}" );   // the real name, for the moderators
		m.Room.Broadcast( $"<b>{Masked( f )}</b>: {message.Replace( "<", "" )}" );
		return "";
	}

	public override string OnPlayerChat( RustPlayer player, string message ) => Say( player, message );
	public override string OnChannelChat( RustPlayer player, string channel, string message ) => channel == "Watchers" || channel == Name ? null : Say( player, message );   // Name: FilterChat asks here too

	public override Vector3? OnPlayerRespawn( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return null;
		return Spot( m );
	}

	/// <summary>A new round, or a wipe of the island: who is out goes on watching.</summary>
	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		if ( !m.In[player.SteamId].Out ) { Dress( m, m.In[player.SteamId] ); return; }
		player.Inventory.Clear();
		m.Room.Watch( player );
	}

	// no bag with a name on it, nothing thrown away, nothing made here
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
