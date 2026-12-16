// Infection: everyone runs, then one of them (more in a big match) turns into a Fast Zombie, seen from behind. One hit, and whoever it touches is a zombie too. /infection to play.
// The fewer zombies there are for the survivors, the stronger each one is: the first ones catch someone, and the last survivors can still hold out.
// The survivors who hold out until the end of the time win; the last one is outlined for everybody, through the walls.
// Bots can fill a match: they move around and shoot as survivors. One that falls comes back as one of the game's zombies, which hunts the
// others. With them one player is enough.
// Several matches run at once, even in the same place: each has its own room (PluginRoom), that the island and the other matches
// never see, hear or touch. The game keeps your own inventory, health and position while you play, and gives them back however you leave.
// Admins: /infection stop ends the match they are in or watch, else all of them.
// Install: copy this file into the server's data folder, plugins/Infection.cs. Settings: plugins/config/Infection.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class InfectionItem
{
	public string Item { get; set; } = "";
	public int Amount { get; set; } = 1;
}

public class InfectionConfig
{
	/// <summary>Matches at the same time, with those that wait for players.</summary>
	public int MaxMatches { get; set; } = 8;
	/// <summary>Players choose the place, the length and the bots of a match they create; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	/// <summary>The match starts by itself with this many players (2 at least).</summary>
	public int MinPlayers { get; set; } = 3;
	public int MaxPlayers { get; set; } = 20;
	/// <summary>Bots fill a match up to this many players; who creates one can change it. 0: no bots.</summary>
	public int Bots { get; set; } = 9;
	/// <summary>Bots in all the matches together.</summary>
	public int MaxBots { get; set; } = 24;
	/// <summary>Their aim, 0 (poor) to 1 (deadly).</summary>
	public float BotAccuracy { get; set; } = 0.35f;
	public float LobbySeconds { get; set; } = 30f;
	/// <summary>Meters from the middle of the field to its wall.</summary>
	public float Radius { get; set; } = 50f;
	/// <summary>To run and hide before the first zombie.</summary>
	public float HeadStartSeconds { get; set; } = 15f;
	public float Minutes { get; set; } = 5f;
	/// <summary>A dead zombie comes back, far from the survivors, after this long.</summary>
	public float RespawnSeconds { get; set; } = 3f;
	/// <summary>What the zombies are: "Fast Zombie", "Zombie", "Slow Zombie", "Wolf" or "Bear"; their health and damage, 0: stronger
	/// when the survivors are many for each of them, else its own.</summary>
	public string Creature { get; set; } = "Fast Zombie";
	public float ZombieHealth { get; set; } = 0f;
	public float ZombieDamage { get; set; } = 0f;
	/// <summary>What a survivor fights with, the first one in hand. The ammunition never runs out.</summary>
	public List<InfectionItem> Kit { get; set; } = new List<InfectionItem>
	{
		new InfectionItem { Item = "P250" }, new InfectionItem { Item = "Hatchet" }, new InfectionItem { Item = "Small Medkit", Amount = 2 }, new InfectionItem { Item = "9mm Ammo", Amount = 120 },
	};
}

/// <summary>A player or a bot.</summary>
public class InfectionPlayer
{
	/// <summary>Null for a bot.</summary>
	public RustPlayer P { get; set; }
	/// <summary>A bot's name, "" for a player.</summary>
	public string Bot { get; set; } = "";
	/// <summary>A bot: its body as a survivor, then the one it has as a zombie. Null: dead for now.</summary>
	public HostileBot Body { get; set; }
	public Animal Mob { get; set; }
	public bool Zombie { get; set; }
	/// <summary>Survivors it turned.</summary>
	public int Turned { get; set; }
	/// <summary>RealTime a bot goes to another place, or comes back as a zombie.</summary>
	public float NextAt { get; set; }
	/// <summary>A bot's zombie: how close it came to a survivor, and the RealTime it did.</summary>
	public float Closest { get; set; } = float.MaxValue;
	public float ClosestAt { get; set; }
	public int Outside { get; set; }
}

/// <summary>One match, from its first player to its scoreboard. Never saved.</summary>
public class InfectionMatch
{
	public string Id { get; set; } = "";
	public bool Private { get; set; }
	/// <summary>An evening of Party plays it: they are all there.</summary>
	public bool Together { get; set; }
	public string Place { get; set; } = "Random";
	public float Length { get; set; }
	/// <summary>Bots join until there are this many players.</summary>
	public int Fill { get; set; }
	/// <summary>SteamIDs of those who joined, until it starts.</summary>
	public List<string> Waiting { get; set; } = new List<string>();
	/// <summary>RealTime of the start, 0: not enough players.</summary>
	public float StartsAt { get; set; }
	/// <summary>Null until it starts.</summary>
	public PluginRoom Room { get; set; }
	public PluginZone Field { get; set; }
	public Vector3 Center { get; set; }
	public PluginTeam Survivors { get; set; }
	public PluginTeam Zombies { get; set; }
	/// <summary>The players by SteamID, the bots by name.</summary>
	public Dictionary<string, InfectionPlayer> In { get; set; } = new Dictionary<string, InfectionPlayer>();
	public Dictionary<string, InfectionPlayer> Bots { get; set; } = new Dictionary<string, InfectionPlayer>();
	/// <summary>"" (waits for players), "run" (before the first zombie), "play" or "over".</summary>
	public string State { get; set; } = "";
	/// <summary>End of the state (RealTime).</summary>
	public float Until { get; set; }
	/// <summary>Everyone has been told who the last survivor is.</summary>
	public bool LastSaid { get; set; }
	/// <summary>Once over: some survivors held out.</summary>
	public bool Won { get; set; }
	/// <summary>Who turned last.</summary>
	public string Fallen { get; set; } = "";
}

public class Infection : RustPlugin
{
	const string Accent = "#9be04a";
	const string Blood = "#ff5040";
	const string OpenField = "Open field";

	public override string Description => "One player is a zombie, and whoever it hits becomes one too. Hold out until the end. /infection";

	InfectionConfig _config;
	readonly List<InfectionMatch> _matches = new List<InfectionMatch>();
	int _lastId;
	/// <summary>SteamID → the card that player sees: sent again only when it changes.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>RealTime of the last call for players.</summary>
	float _saidAt = -1000f;
	/// <summary>The zombies, from the creature as it is to the strongest: the bots' are mobs of these names, the players' take the same health and damage.</summary>
	readonly List<PluginMob> _zombies = new List<PluginMob>();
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
		_config = LoadConfig<InfectionConfig>();
		_config.MinPlayers = Math.Max( 2, _config.MinPlayers );
		_config.MaxPlayers = Math.Max( _config.MinPlayers, _config.MaxPlayers );
		_config.Radius = Math.Clamp( _config.Radius, 20f, 150f );
		var grows = _config.Creature.ToLower() == "fast zombie" || _config.Creature.ToLower() == "zombie";   // the others are strong enough
		AddZombie( "Infected", 0f, 0f );
		AddZombie( "Strong Infected", grows ? 100f : 0f, 0f );
		AddZombie( "Raging Infected", grows ? 160f : 0f, 0f );   // health only: one blow is enough whatever the damage
		AddCommand( "infection", OnCommand, "Infection", false, "join | leave" );
		AddTile( new PluginTile { Label = "Infection", Command = "/infection", Icon = "coronavirus", Category = "Play", Description = "Survive, or turn everyone into a zombie" } );
		List();
		Every( 1f, Tick );
	}

	void AddZombie( string name, float health, float damage )
	{
		var mob = new PluginMob { Name = name, Base = _config.Creature, Health = _config.ZombieHealth > 0f ? _config.ZombieHealth : health, Damage = _config.ZombieDamage > 0f ? _config.ZombieDamage : damage };
		DefineMob( mob );
		_zombies.Add( mob );
	}

	/// <summary>How many turn first: 1 up to 6 players and bots, 2 from 7, 3 from 12, 4 from 17.</summary>
	int FirstZombies( int players ) => Math.Max( 1, (players + 3) / 5 );

	/// <summary>The body a zombie takes now: the strongest against 3 survivors or more each, the creature as it is once they are about as many.</summary>
	PluginMob ZombieOf( InfectionMatch m )
	{
		var alive = Side( m, false ).Count;
		var zombies = Math.Max( 1, Side( m, true ).Count );
		return _zombies[alive >= zombies * 3 ? 2 : alive * 2 >= zombies * 3 ? 1 : 0];
	}

	/// <summary>The match this player plays in, null: none.</summary>
	InfectionMatch MatchOf( RustPlayer p )
	{
		if ( p != null ) foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) ) return m;
		return null;
	}

	InfectionMatch MatchOf( HostileBot bot )
	{
		foreach ( var m in _matches ) if ( bot != null && bot.PluginName != null && m.Bots.ContainsKey( bot.PluginName ) && m.Bots[bot.PluginName].Body == bot ) return m;
		return null;
	}

	/// <summary>The match this player waits for, null: none.</summary>
	InfectionMatch WaitingFor( RustPlayer p )
	{
		foreach ( var m in _matches ) if ( m.Waiting.Contains( p.SteamId ) ) return m;
		return null;
	}

	List<string> Places()
	{
		var list = PlaceNames;
		list.Add( OpenField );
		return list;
	}

	/// <summary>The survivors or the zombies, players and bots.</summary>
	List<InfectionPlayer> Side( InfectionMatch m, bool zombies )
	{
		var list = new List<InfectionPlayer>();
		foreach ( var f in m.In.Values ) if ( f.Zombie == zombies ) list.Add( f );
		foreach ( var f in m.Bots.Values ) if ( f.Zombie == zombies ) list.Add( f );
		return list;
	}

	/// <summary>Players, and those who came to watch.</summary>
	List<RustPlayer> Audience( InfectionMatch m )
	{
		var list = m.Room.Players;
		foreach ( var p in m.Room.Watchers ) if ( !list.Contains( p ) ) list.Add( p );
		return list;
	}

	string NameOf( InfectionPlayer f ) => f.P != null ? f.P.DisplayName : f.Bot;
	bool Alive( Animal mob ) => mob != null && mob.IsValid && !mob.IsDead;

	/// <summary>Null: dead for now.</summary>
	GameObject BodyOf( InfectionPlayer f )
	{
		if ( f.P != null ) return f.P.IsDead ? null : f.P.GameObject;
		if ( f.Zombie ) return Alive( f.Mob ) ? f.Mob.GameObject : null;
		return f.Body != null && f.Body.IsValid() ? f.Body.GameObject : null;
	}

	/// <summary>With bots, one player is enough.</summary>
	int Needed( InfectionMatch m ) => m.Fill > 1 ? 1 : _config.MinPlayers;

	// ------------------------------------------------------------------ the Games window

	void List()
	{
		var fields = new List<PluginMenuField>();
		fields.Add( PlaceField( Places() ) );
		fields.Add( new PluginMenuField { Id = "minutes", Label = "Minutes to survive", Type = "slider", Min = 1f, Max = Math.Max( 15f, _config.Minutes ), Step = 0.5f, Value = _config.Minutes.ToString() } );
		fields.Add( new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They join until there are this many players", Type = "slider", Min = 0, Max = _names.Count, Value = _config.Bots.ToString() } );
		ListGame( new PluginGameInfo
		{
			Title = "Infection", Command = "infection", Icon = "coronavirus", Color = Accent, Description = $"One of you is a zombie, and whoever it hits becomes one. {(_config.Bots > 1 ? "Bots fill the match." : $"It starts by itself with {_config.MinPlayers} players.")} You lose nothing.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, Fields = fields, MinPlayers = _config.Bots > 1 ? 1 : _config.MinPlayers, MaxPlayers = _config.MaxPlayers,
		} );
	}

	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
		{
			var waits = m.State == "";
			list.Add( new PluginMatch { Id = m.Id, Place = m.Place, State = waits ? $"waiting {m.Waiting.Count} / {Needed( m )}" : $"{Side( m, false ).Count} alive, {Side( m, true ).Count} infected",
				Players = waits ? m.Waiting.Count : m.In.Count, MaxPlayers = _config.MaxPlayers, Closed = !waits, Private = m.Private, MayStart = Held( m ) && m.Waiting[0] == player.SteamId,
				Inside = m.Waiting.Contains( player.SteamId ) || m.In.ContainsKey( player.SteamId ), Room = m.Room } );
		}
		return list;
	}

	public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate )
	{
		var why = Refusal( player );
		if ( why != "" ) { Reply( player, why ); return; }
		_lastId++;
		var m = new InfectionMatch { Id = _lastId.ToString(), Private = isPrivate, Place = options["place"], Length = _config.Minutes, Fill = _config.Bots };
		string typedMinutes = options["minutes"];   // a typed word: the script engine wants it for an out argument
		float minutes;
		if ( float.TryParse( typedMinutes, out minutes ) ) m.Length = minutes;
		string fill = options["bots"];
		int bots;
		if ( int.TryParse( fill, out bots ) ) m.Fill = bots;
		_matches.Add( m );
		m.Waiting.Add( player.SteamId );
		Lobby( m );
		if ( !isPrivate ) Invite( player, m );
	}

	public override void OnMatchJoin( RustPlayer player, PluginMatch match )
	{
		var why = Refusal( player );
		if ( why != "" ) { Reply( player, why ); return; }
		foreach ( var m in _matches )
		{
			if ( m.Id != match.Id ) continue;
			m.Waiting.Add( player.SteamId );
			Lobby( m );
			return;
		}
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
			Check( m );
		}
		else Reply( player, "You are not playing." );
	}

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "join" ) PlayGame( p );
		else if ( what == "leave" ) OnMatchLeave( p );
		else if ( what == "stop" && IsAdmin( p ) ) Stop( p );
		else ShowGames( p );
	}

	void Stop( RustPlayer p )
	{
		var room = RoomOf( p );
		var here = room != null && _matches.Any( x => x.Room == room );
		var stopped = 0;
		foreach ( var m in _matches.ToList() )
		{
			if ( m.State == "" || (here && m.Room != room) ) continue;
			Finish( m );
			stopped++;
		}
		Reply( p, stopped == 0 ? "No match is running." : stopped == 1 ? "Match stopped." : $"{stopped} matches stopped." );
	}

	// ------------------------------------------------------------------ before the start

	void Unregister( RustPlayer p, InfectionMatch m )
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
	bool Held( InfectionMatch m ) => m.Private && !m.Together && m.StartsAt > RealTime.Now + 5f;

	/// <summary>Who waits changed: the countdown, and what they see of it.</summary>
	void Lobby( InfectionMatch m )
	{
		var enough = m.Waiting.Count >= Needed( m );
		var onlyBots = m.Fill > 1 && Players.Count() <= m.Waiting.Count;   // nobody else to wait for
		if ( !enough ) m.StartsAt = 0f;
		else if ( m.StartsAt == 0f ) m.StartsAt = RealTime.Now + (onlyBots ? 5f : m.Together ? 10f : m.Private ? 180f : _config.LobbySeconds);
		foreach ( var p in Players )
		{
			if ( !m.Waiting.Contains( p.SteamId ) ) continue;
			StartCard( p, Held( m ) && m.Waiting[0] == p.SteamId ? m.Waiting.Count : 0, m.StartsAt - RealTime.Now );
			SetHud( p, "lobby", new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "coronavirus", IconSize = 20, Row = true, Color = Accent,
				Text = Held( m ) ? $"Infection, private game: {m.Waiting.Count} here" : enough ? "Infection in <b>{time}</b>, " + (m.Waiting.Count == 1 ? "1 player" : $"{m.Waiting.Count} players") : $"Infection: {m.Waiting.Count} / {Needed( m )} players, {Needed( m ) - m.Waiting.Count} more needed",
				Countdown = enough ? Math.Max( 1f, m.StartsAt - RealTime.Now ) : 0f } );
		}
	}

	/// <summary>Calls for players, once a minute at most: joining and leaving in a loop must not fill the chat.</summary>
	void Invite( RustPlayer by, InfectionMatch m )
	{
		if ( RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		var text = $"<b>{by.DisplayName}</b> wants to play <color={Accent}>Infection</color>.";
		Broadcast( $"{text} <b>/infection join</b> to play." );
		foreach ( var p in Players )
			if ( p != by && !p.IsDead && Playing( p ) == "" && RoomOf( p ) == null ) Notify( p, new PluginNotice { Id = "invite", Title = "Infection", Text = text, Icon = "coronavirus", Color = Accent, Seconds = 12f, Accept = $"/games join infection {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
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

	void Start( InfectionMatch m )
	{
		m.StartsAt = 0f;
		var ready = new List<RustPlayer>();
		foreach ( var p in Players.ToList() )
		{
			if ( !m.Waiting.Contains( p.SteamId ) ) continue;
			var why = Refusal( p );
			if ( why == "" ) { ready.Add( p ); continue; }
			Unregister( p, m );
			Reply( p, $"You are out of the Infection match. {why}" );
		}
		if ( ready.Count < Needed( m ) )
		{
			foreach ( var p in ready ) Reply( p, "Not enough players any more." );
			if ( ready.Count == 0 ) Close( m );
			else Lobby( m );   // they still wait
			return;
		}
		foreach ( var p in ready ) Unregister( p, m );
		m.Room = CreateRoom( $"Infection {m.Id}" );
		if ( m.Room == null || !PickField( m ) )
		{
			foreach ( var p in ready ) Reply( p, "No open field was found, try again." );
			Close( m );
			return;
		}
		m.Room.SetSky( null );
		m.Room.NoWear = true;
		m.Room.EndlessAmmo = true;
		m.Survivors = m.Room.AddTeam( "Survivors", "#4da6ff" );
		m.Zombies = m.Room.AddTeam( "Zombies", Blood );
		m.Field = m.Room.AddZone( "field", m.Center, _config.Radius, 150f );
		m.Field.Wall = Accent;
		m.Field.WallStyle = "grid";
		m.Field.WallDistance = 20f;
		m.Field.Solid = "both";
		m.Field.NoRadiation = true;
		m.Room.WatchFly = m.Field;
		m.State = "run";
		m.Until = RealTime.Now + _config.HeadStartSeconds;
		foreach ( var p in ready )
		{
			if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); continue; }   // the game keeps their things and gives them back
			CloseMenu( p );
			m.In[p.SteamId] = new InfectionPlayer { P = p };
			p.Teleport( Spot( m ) );
			Equip( m, m.In[p.SteamId] );
			Notify( p, new PluginNotice { Id = "infection", Style = "banner", Place = "top", Title = "Run and hide", Text = "One of you is about to turn. Shoot the zombies, hold out until the end", Icon = "directions_run", Color = Accent, Seconds = 7f, Sound = "plugin_start" } );
		}
		var free = _config.MaxBots;
		foreach ( var other in _matches ) free -= other.Bots.Count;
		var count = Math.Min( Math.Min( free, _names.Count ), m.Fill - m.In.Count );
		for ( var i = 0; i < count; i++ ) PutBot( m, _names[i] );
		Check( m );
	}

	bool PickField( InfectionMatch m )
	{
		m.Place = PickPlace( m.Place, Places() );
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

	Vector3 Spot( InfectionMatch m )
	{
		var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.6f );
		return (spot == null ? m.Center : spot.Value) + Vector3.Up * 10f;
	}

	/// <summary>Of a few free spots, the one furthest from the survivors: where the zombies come back.</summary>
	Vector3 FarSpot( InfectionMatch m )
	{
		var best = Spot( m );
		var bestRoom = -1f;
		for ( var i = 0; i < 4; i++ )
		{
			var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.9f );
			if ( spot == null ) continue;
			var near = Nearest( m, false, spot.Value );
			var room = near == null ? 0f : near.WorldPosition.Distance( spot.Value );
			if ( room <= bestRoom ) continue;
			bestRoom = room;
			best = spot.Value + Vector3.Up * 10f;
		}
		return best;
	}

	/// <summary>Whether a wall or the ground stands between a mob and who it is after.</summary>
	bool Walled( PluginRoom room, Vector3 mob, Vector3 prey ) =>
		RoomTrace.RunIn( Scene.Trace.Ray( mob + Vector3.Up * 45f, prey + Vector3.Up * 45f ).WithoutTags( "player", "trigger", "animal", "zombie", "ragdoll" ), room.Id ).Hit;

	/// <summary>Of a few free spots, the one nearest to this survivor, but not close to anybody nor in front of a player: where a zombie that is stuck
	/// comes back into the hunt. Null: none this time.</summary>
	Vector3? NearSpot( InfectionMatch m, GameObject prey )
	{
		Vector3? best = null;
		var bestAway = float.MaxValue;
		for ( var i = 0; i < 12; i++ )
		{
			var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.9f );
			if ( spot == null || Nearest( m, false, spot.Value ).WorldPosition.Distance( spot.Value ) < 15f * 39.37f ) continue;
			var away = prey.WorldPosition.Distance( spot.Value );
			if ( away >= bestAway ) continue;
			var seen = false;
			foreach ( var f in m.In.Values )
				if ( (spot.Value - f.P.WorldPosition).Normal.Dot( f.P.Controller.EyeAngles.ToRotation().Forward ) > 0.4f && f.P.WorldPosition.Distance( spot.Value ) < 60f * 39.37f ) seen = true;
			if ( seen ) continue;
			bestAway = away;
			best = spot.Value + Vector3.Up * 10f;
		}
		return best;
	}

	/// <summary>The nearest living body of a side, null: none.</summary>
	GameObject Nearest( InfectionMatch m, bool zombies, Vector3 from )
	{
		GameObject best = null;
		foreach ( var f in Side( m, zombies ) )
		{
			var body = BodyOf( f );
			if ( body != null && (best == null || body.WorldPosition.Distance( from ) < best.WorldPosition.Distance( from )) ) best = body;
		}
		return best;
	}

	/// <summary>A living player gets what their side has: the kit, or the body of a zombie.</summary>
	void Equip( InfectionMatch m, InfectionPlayer f )
	{
		f.P.Inventory.Clear();
		if ( f.Zombie )
		{
			m.Zombies.Add( f.P );
			var body = ZombieOf( m );
			SetBody( f.P, _config.Creature, body.Health, body.Damage );
			return;
		}
		m.Survivors.Add( f.P );
		foreach ( var item in _config.Kit )
		{
			var gun = ItemDatabase.Find( item.Item );
			if ( gun != null && gun.IsFirearm && !gun.IsBow && gun.ClipSize > 0 ) f.P.Inventory.Give( gun, 1, gun.ClipSize );
			else Give( f.P, item.Item, item.Amount );
		}
		HoldSlot( f.P, 1 );
	}

	/// <summary>The end of the head start, or the last zombie left the game: one of the survivors turns, a player if there are two or more and none turned yet.</summary>
	void Infect( InfectionMatch m )
	{
		var all = Side( m, false );
		var players = new List<InfectionPlayer>();
		foreach ( var one in all ) if ( one.P != null ) players.Add( one );
		var from = m.In.Count > 1 && players.Count == m.In.Count ? players : all;
		if ( from.Count == 0 ) return;
		Change( m, from[Game.Random.Int( 0, from.Count - 1 )], null );
	}

	/// <summary>A survivor becomes a zombie on the spot.</summary>
	void Change( InfectionMatch m, InfectionPlayer f, InfectionPlayer by )
	{
		var body = BodyOf( f );
		Turn( m, f, by );
		if ( f.P != null ) { if ( body != null ) Equip( m, f ); return; }   // dead: OnPlayerRespawned does it
		RemoveBot( f.Body );
		PutMob( m, f, body != null ? body.WorldPosition + Vector3.Up * 10f : FarSpot( m ) );
	}

	void PutMob( InfectionMatch m, InfectionPlayer f, Vector3 at )
	{
		f.Mob = m.Room.SpawnMob( ZombieOf( m ).Name, at );
		if ( f.Mob != null ) f.Mob.Field = m.Field;   // the wall only stops players
	}

	/// <summary>One more zombie. <paramref name="by"/>: who hit them, null: nobody.</summary>
	void Turn( InfectionMatch m, InfectionPlayer f, InfectionPlayer by )
	{
		f.Zombie = true;
		f.NextAt = RealTime.Now + _config.RespawnSeconds;
		m.Fallen = NameOf( f );
		if ( by != null ) by.Turned++;
		Puts( $"match {m.Id}: {m.Fallen} turned{(by != null ? $", hit by {NameOf( by )}" : "")}, {Side( m, false ).Count} left" );
		foreach ( var p in Audience( m ) )
		{
			if ( f.P == p ) Notify( p, new PluginNotice { Id = "infection", Style = "banner", Place = "top", Title = "You are a zombie", Text = "One hit, and they join you", Icon = "coronavirus", Color = Blood, Seconds = 6f, Sound = "plugin_horn" } );
			else Notify( p, new PluginNotice { Title = by != null ? $"{NameOf( by )} turned {NameOf( f )}" : $"{NameOf( f )} is a zombie", Icon = "coronavirus", Color = Blood } );
		}
	}

	// ------------------------------------------------------------------ bots

	void PutBot( InfectionMatch m, string name )
	{
		var kit = new Dictionary<string, int>();
		foreach ( var item in _config.Kit )
		{
			var def = ItemDatabase.Find( item.Item );
			kit[item.Item] = def != null && def.Kind == ItemKind.Ammo ? item.Amount * 5 : item.Amount;   // only the players reload for nothing
		}
		DefineBot( new PluginBot { Name = name, Behavior = "fighter", Kit = kit, Range = _config.Radius, Accuracy = _config.BotAccuracy } );
		var bot = m.Room.SpawnBot( name, Spot( m ), Game.Random.Float( 0f, 360f ) );
		if ( bot == null ) return;
		bot.Home = m.Center;
		bot.Field = m.Field;
		m.Survivors.Add( bot );
		m.Bots[name] = new InfectionPlayer { Bot = name, Body = bot };
	}

	/// <summary>Every second. A survivor goes from one place to another and shoots the zombies it sees; a zombie comes back after its death.</summary>
	void LeadBot( InfectionMatch m, InfectionPlayer f )
	{
		if ( !f.Zombie )
		{
			if ( BodyOf( f ) == null ) return;
			// a fighter shoots the players or the mobs, never both: whichever zombie is nearer
			var near = Nearest( m, true, f.Body.WorldPosition );
			f.Body.HuntsMobs = near != null && near.Components.GetInAncestorsOrSelf<Animal>() != null;
			if ( RealTime.Now < f.NextAt ) return;
			f.NextAt = RealTime.Now + Game.Random.Float( 8f, 20f );
			f.Body.GoTo = Spot( m );
			return;
		}
		if ( !Alive( f.Mob ) )
		{
			if ( f.Mob != null ) { f.Mob = null; f.NextAt = RealTime.Now + _config.RespawnSeconds; }
			else if ( RealTime.Now >= f.NextAt )
			{
				PutMob( m, f, FarSpot( m ) );
				f.Closest = float.MaxValue;
			}
			return;
		}
		var prey = Nearest( m, false, f.Mob.WorldPosition );
		// a mob finds no way round a big building and walks up and down behind its wall for good
		var away = prey == null ? 0f : prey.WorldPosition.Distance( f.Mob.WorldPosition );
		if ( away < f.Closest - 2f * 39.37f )
		{
			f.Closest = away;
			f.ClosestAt = RealTime.Now;
		}
		else if ( prey != null && RealTime.Now - f.ClosestAt > 6f && Walled( m.Room, f.Mob.WorldPosition, prey.WorldPosition ) && NearSpot( m, prey ) is Vector3 open )
		{
			f.Mob.WorldPosition = open;
			f.Closest = float.MaxValue;
		}
		// a blow of 0 from them: the mob turns on them, unless it already hunts someone
		if ( prey != null && prey.WorldPosition.Distance( f.Mob.WorldPosition ) > 400f ) f.Mob.TakeDamage( new RustLegacy.DamageInfo( 0f, RustLegacy.DamageType.Melee, prey, f.Mob.WorldPosition ) );
	}

	/// <summary>The player, the bot or the bot's zombie behind an attack, null: nobody of this match.</summary>
	InfectionPlayer FighterOf( InfectionMatch m, GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		var player = attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
		if ( player != null ) return MatchOf( player ) == m ? m.In[player.SteamId] : null;
		var bot = attacker.Components.GetInAncestorsOrSelf<HostileBot>();
		if ( bot != null ) return MatchOf( bot ) == m ? m.Bots[bot.PluginName] : null;
		var mob = attacker.Components.GetInAncestorsOrSelf<Animal>();
		if ( mob != null ) foreach ( var f in m.Bots.Values ) if ( f.Mob == mob ) return f;
		return null;
	}

	public override bool? CanBotTarget( HostileBot bot, RustPlayer player )
	{
		var m = MatchOf( bot );
		return m == null ? null : m.State == "play" && MatchOf( player ) == m && m.In[player.SteamId].Zombie;
	}

	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		var by = FighterOf( m, info.Attacker );
		if ( m.State == "play" && by != null && by.Zombie ) Bite( m, m.Bots[bot.PluginName], by );
		return false;
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return;
		bot.Inventory.Clear();   // no bag
		Turn( m, m.Bots[bot.PluginName], FighterOf( m, info.Attacker ) );
		After( 0f, () => { if ( _matches.Contains( m ) ) Check( m ); } );
	}

	/// <summary>The game's sack of a dead zombie: free weapons.</summary>
	public override void OnLootBagSpawned( LootSack bag )
	{
		var room = RoomOf( bag.GameObject );
		if ( room != null && _matches.Any( x => x.Room == room ) ) bag.GameObject.Destroy();
	}

	// ------------------------------------------------------------------ the clock

	void Tick()
	{
		foreach ( var m in _matches.ToList() )
		{
			if ( m.State != "" ) Play( m );
			else if ( m.StartsAt > 0f && RealTime.Now >= m.StartsAt ) Start( m );
		}
		foreach ( var p in Players.ToList() )
		{
			// who stopped watching
			if ( !_shown.ContainsKey( p.SteamId ) ) continue;
			var room = RoomOf( p );
			if ( room == null || !_matches.Any( x => x.Room == room ) ) HideAll( p );
		}
	}

	/// <summary>Every second of a match that started.</summary>
	void Play( InfectionMatch m )
	{
		if ( RealTime.Now >= m.Until )
		{
			if ( m.State == "over" ) { Finish( m ); return; }
			if ( m.State == "play" ) End( m, true );
			else
			{
				m.State = "play";
				m.Until = RealTime.Now + m.Length * 60f;
				var first = FirstZombies( m.In.Count + m.Bots.Count );
				for ( var i = 0; i < first; i++ ) Infect( m );
				Check( m );
			}
		}
		foreach ( var f in new List<InfectionPlayer>( m.In.Values ) )
		{
			if ( !m.Room.Has( f.P ) ) { OnMatchLeave( f.P ); return; }   // something else took them out of the room
			// another plugin's teleport, asked for before the start: back to the match (3 s: a teleport takes a moment to show here)
			f.Outside = f.P.IsDead || m.Field.Contains( f.P.WorldPosition ) ? 0 : f.Outside + 1;
			if ( f.Outside >= 3 ) { f.Outside = 0; f.P.Teleport( Spot( m ) ); }
		}
		if ( m.State == "play" ) foreach ( var f in m.Bots.Values ) LeadBot( m, f );
		ShowLast( m );
		KeepFewCorpses( m, 12 );
		foreach ( var p in Audience( m ) ) ShowCard( m, p );
	}

	/// <summary>The last survivor is outlined for everyone else, through the walls.</summary>
	void ShowLast( InfectionMatch m )
	{
		var left = Side( m, false );
		var last = m.State == "play" && left.Count == 1 && m.In.Count + m.Bots.Count > 2 ? BodyOf( left[0] ) : null;   // of two, they would be seen from the start
		foreach ( var p in Audience( m ) )
		{
			if ( last != null && last != p.GameObject ) SetGlow( p, "last", last, new PluginGlow { Color = "#ffd200", Fill = 0.2f, Width = 0.4f, ThroughWalls = true } );
			else RemoveGlow( p, "last" );
		}
		if ( last == null || m.LastSaid ) return;
		m.LastSaid = true;
		foreach ( var p in Audience( m ) )
		{
			var me = left[0].P == p;
			Notify( p, new PluginNotice { Id = "infection", Style = "banner", Place = "top", Title = me ? "You are the last one" : $"{NameOf( left[0] )} is the last one", Text = me ? "They all see you: hold out" : "", Icon = "person_alert", Color = "#ffd200", Seconds = 5f, Sound = "plugin_horn" } );
		}
	}

	/// <summary>A zombie's body stays 5 minutes: they would pile up.</summary>
	void KeepFewCorpses( InfectionMatch m, int most )
	{
		var corpses = new List<PlayerCorpse>();
		foreach ( var corpse in Scene.GetAllComponents<PlayerCorpse>() ) if ( RoomOf( corpse.GameObject ) == m.Room ) corpses.Add( corpse );
		for ( var i = 0; i < corpses.Count - most; i++ ) corpses[i].GameObject.Destroy();
	}

	void ShowCard( InfectionMatch m, RustPlayer p )
	{
		var rows = new List<string> { $"Survivors|{Side( m, false ).Count}", $"Zombies|<color={Blood}>{Side( m, true ).Count}</color>" };
		if ( m.In.ContainsKey( p.SteamId ) && m.In[p.SteamId].Zombie ) rows.Add( $"You turned|{m.In[p.SteamId].Turned}" );
		var title = (m.State == "run" ? "<b>First zombie</b>" : m.State == "play" ? "<b>Infection</b>" : "<b>It is over</b>") + "  {time}";
		var key = $"{m.Id} {title} {string.Join( ";", rows )}";
		if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == key ) return;
		_shown[p.SteamId] = key;
		SetHud( p, "card", new PluginHudBlock { X = 100, Y = 50, Look = "card", Color = Accent, Text = title, Rows = rows, Countdown = Math.Max( 1f, m.Until - RealTime.Now ) } );
	}

	void HideAll( RustPlayer p )
	{
		_shown.Remove( p.SteamId );
		RemoveHud( p, "card" );
		RemoveGlow( p, "last" );
	}

	/// <summary>The first zombie is due, or someone turned or left.</summary>
	void Check( InfectionMatch m )
	{
		if ( m.In.Count == 0 ) { Close( m ); return; }
		if ( m.State == "over" ) return;
		if ( m.In.Count + m.Bots.Count == 1 ) { Finish( m ); return; }   // the others left
		if ( m.State != "play" ) return;
		if ( Side( m, true ).Count == 0 ) Infect( m );
		if ( Side( m, false ).Count == 0 ) End( m, false );
	}

	/// <summary>A few seconds to see who won, then everyone home.</summary>
	void End( InfectionMatch m, bool survived )
	{
		m.State = "over";
		m.Won = survived;
		m.Until = RealTime.Now + 7f;
		var left = Side( m, false );
		foreach ( var p in Audience( m ) )
		{
			var won = !m.In.ContainsKey( p.SteamId ) || m.In[p.SteamId].Zombie != survived;
			Notify( p, new PluginNotice { Id = "infection", Style = "banner", Place = "top", Title = survived ? "The survivors win" : "The zombies win", Text = !survived ? (m.Fallen != "" ? $"{m.Fallen} was the last one" : "Nobody is left") : left.Count == 1 ? $"{NameOf( left[0] )} held out alone" : $"{left.Count} held out",
				Icon = survived ? "emoji_events" : "coronavirus", Color = survived ? Accent : Blood, Seconds = 6f, Sound = won ? "plugin_win" : "plugin_lose" } );
		}
		var scores = new Dictionary<string, int>();
		foreach ( var f in m.In.Values ) scores[f.P.SteamId] = f.Zombie ? f.Turned : 1000;   // as on the scoreboard: who held out first
		MatchOver( m.Id, scores );
		Puts( $"match {m.Id}: {(survived ? $"the survivors win, {left.Count} left" : "the zombies win")}" );
	}

	/// <summary>Everyone home, then the scoreboard: who held out, then who turned the most.</summary>
	void Finish( InfectionMatch m )
	{
		var alone = m.In.Count + m.Bots.Count == 1;
		if ( m.State != "over" ) Puts( $"match {m.Id}: {(alone ? "the others left" : "stopped")}" );
		var menu = new PluginMenu { Title = "Infection", Icon = "emoji_events", Color = Accent, Text = m.State != "over" ? (alone ? "Everyone else left." : "The match was stopped.") : m.Won ? "The survivors win." : "The zombies win." };
		foreach ( var f in Side( m, false ) ) menu.Buttons.Add( new PluginMenuButton { Group = "Survivors", Label = NameOf( f ), Icon = "person" } );
		var left = Side( m, true );
		while ( left.Count > 0 )
		{
			var best = left[0];
			foreach ( var f in left ) if ( f.Turned > best.Turned ) best = f;
			left.Remove( best );
			menu.Buttons.Add( new PluginMenuButton { Group = "Zombies", Label = NameOf( best ), Description = $"{best.Turned} turned", Icon = "coronavirus" } );
		}
		menu.Buttons.Add( new PluginMenuButton { Label = "Play again", Icon = "replay", Color = Accent, Bottom = true, Command = "/infection join" } );
		foreach ( var f in new List<InfectionPlayer>( m.In.Values ) ) { TakeOut( f.P, m ); ShowMenu( f.P, menu ); }
		Close( m );
	}

	/// <summary>The bots, the zombies and the wall go with the room; who was watching goes back where they were.</summary>
	void Close( InfectionMatch m )
	{
		_matches.Remove( m );
		if ( m.Room != null ) m.Room.Close();
	}

	/// <summary>Themselves again and out of the room, which puts them back where they were, with their things.</summary>
	void TakeOut( RustPlayer p, InfectionMatch m )
	{
		m.In.Remove( p.SteamId );
		m.Fallen = "";   // the last survivor may have left, not fallen
		SetBody( p, "" );
		HideAll( p );
		CloseNotice( p, "infection" );
		m.Room.Remove( p );
	}

	// ------------------------------------------------------------------ hooks

	/// <summary>No /home or /tpa out of the game.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "infection" && !IsAdmin( player ) ? "Leave the game first: /infection leave" : null;

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		_shown.Remove( player.SteamId );
		if ( WaitingFor( player ) != null || MatchOf( player ) != null ) OnMatchLeave( player );
	}

	/// <summary>The zombies and the survivors hurt each other, once there is a zombie. Falls and hunger still hurt.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		if ( m.State != "play" ) return false;
		var by = FighterOf( m, info.Attacker );
		if ( by == null || by.P == victim ) return null;
		if ( by.Zombie && !m.In[victim.SteamId].Zombie ) Bite( m, m.In[victim.SteamId], by );
		return !by.Zombie && m.In[victim.SteamId].Zombie;
	}

	/// <summary>One hit of a zombie: they turn where they stand. A moment later: this runs inside the damage.</summary>
	void Bite( InfectionMatch m, InfectionPlayer f, InfectionPlayer by ) => After( 0f, () =>
	{
		if ( !_matches.Contains( m ) || m.State != "play" || f.Zombie || BodyOf( f ) == null || f.P != null && (f.P.IsDead || MatchOf( f.P ) != m) ) return;
		Change( m, f, by );
		Check( m );
	} );

	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		var f = m.In[player.SteamId];
		if ( !f.Zombie && m.State == "play" )
		{
			var by = FighterOf( m, info.Attacker );
			Turn( m, f, by == f ? null : by );
			After( 0f, () => { if ( _matches.Contains( m ) ) Check( m ); } );
		}
		After( _config.RespawnSeconds, () => { if ( MatchOf( player ) == m && player.IsDead ) Respawn( player ); } );
	}

	public override Vector3? OnPlayerRespawn( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return null;
		return m.In[player.SteamId].Zombie ? FarSpot( m ) : Spot( m );
	}

	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m != null ) Equip( m, m.In[player.SteamId] );
	}

	// the kit stays in the match
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
