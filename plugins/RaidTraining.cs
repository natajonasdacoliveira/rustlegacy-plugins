// RaidTraining: learn to raid, against the clock. /raidtraining opens the Games window: create a raid, or join one that waits. A ready-made
// metal base stands in front of you (small, medium or large); you and your team get C4 and grenades, and the clock runs until one of you
// takes the loot in its last room. Best times are kept for each base, with the explosives they took, and the fewest explosives too.
// Armed bots defend it: some wait behind it and come one by one as walls and doors fall, the others are in the rooms you blast your way into.
// Each room is harder than the one before, the loot room the hardest, and so is a bigger base. You get a gun, armor and medkits. A kill takes
// seconds off the clock, a death adds some. "Defenders" off, when the raid is created or in the settings: the base alone, with its own best times.
// Server plugin key 4 (N), or a button, puts a new base up and starts again.
// Each raid has its own room (PluginRoom): nobody else sees, hears or touches it. A base always comes back at the same place, so that the
// times compare.
// Your own inventory, health and position are put aside while you play and given back at the end, when you leave, when you disconnect and
// after a crash. A death costs time only: back to the start, with the explosives you had left and a whole kit.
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
	/// <summary>Seconds to look at the base before the clock starts.</summary>
	public float ReadySeconds { get; set; } = 20f;
	/// <summary>A raid that takes longer is lost.</summary>
	public float MaxMinutes { get; set; } = 15f;
	/// <summary>What each player gets. The best times of before no longer compare once it changes.</summary>
	public List<RaidItem> Explosives { get; set; } = new List<RaidItem> { new RaidItem { Item = "Explosive Charge", Amount = 20 }, new RaidItem { Item = "F1 Grenade", Amount = 20 } };
	/// <summary>Armed bots defend the bases, unless who creates the raid turns them off; false: never, and nobody is asked. Each way has its own best times.</summary>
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

/// <summary>A base to raid. Cells are 5 m squares, doors are on the half-cell grid (BasePrefabs.All).</summary>
public class RaidBase
{
	public string Label { get; set; } = "";
	/// <summary>Name of the game's ready-made base. Not called Name: the script engine would take it for the plugin's in _bases.</summary>
	public string Prefab { get; set; } = "";
	/// <summary>The cell of its loot room.</summary>
	public int VaultX { get; set; }
	public int VaultY { get; set; }
	/// <summary>Its entrance, on the side of -x.</summary>
	public int DoorX { get; set; }
	public int DoorY { get; set; }
	/// <summary>Its cells: from 0 to LastX, and from FirstY to LastY.</summary>
	public int LastX { get; set; }
	public int FirstY { get; set; }
	public int LastY { get; set; }
}

/// <summary>Where a base comes up, always the same.</summary>
public class RaidSite
{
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
	public int Explosives { get; set; }
	/// <summary>Their raid with the fewest explosives, maybe another one.</summary>
	public int Fewest { get; set; }
	public float FewestSeconds { get; set; }
}

public class RaidTrainingData
{
	/// <summary>Base name → its place.</summary>
	public Dictionary<string, RaidSite> Sites { get; set; } = new Dictionary<string, RaidSite>();
	/// <summary>Base name, with " defended" after it for the raids against defenders → the best of each team.</summary>
	public Dictionary<string, List<RaidBest>> Best { get; set; } = new Dictionary<string, List<RaidBest>>();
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
	public RaidBase Base { get; set; }
	/// <summary>On invitation: no ranking.</summary>
	public bool Private { get; set; }
	public bool Defended { get; set; }
	/// <summary>How many started this raid.</summary>
	public int Raiders { get; set; } = 1;
	public PluginZone Field { get; set; }
	/// <summary>The defenders, the dead taken out.</summary>
	public List<HostileBot> Guards { get; set; } = new List<HostileBot>();
	/// <summary>Those of them who started outside.</summary>
	public List<HostileBot> Outside { get; set; } = new List<HostileBot>();
	/// <summary>"x,y" of the cells whose defenders have come.</summary>
	public List<string> Met { get; set; } = new List<string>();
	/// <summary>RealTime the last one outside was sent to fight.</summary>
	public float SentAt { get; set; }
	public int Downed { get; set; }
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
	public GameObject Loot { get; set; }
	/// <summary>Who raids, those who left since too: a helper who leaves does not make it a record for one.</summary>
	public string Key { get; set; } = "";
	public string Names { get; set; } = "";
	/// <summary>Item → used by those who left.</summary>
	public Dictionary<string, int> Used { get; set; } = new Dictionary<string, int>();
	/// <summary>How the last raid went, for its window.</summary>
	public bool Won { get; set; }
	public string Result { get; set; } = "";
	public string ResultUsed { get; set; } = "";
	public string ResultNote { get; set; } = "";
}

public class RaidTraining : RustPlugin
{
	const string Accent = "#ff8a2a";
	const string Gold = "#ffd200";
	const string C4 = "Explosive Charge";
	/// <summary>Seconds a finished raid waits for another try.</summary>
	const float IdleSeconds = 120f;
	/// <summary>Seconds without a scratch after coming back.</summary>
	const float SafeSeconds = 4f;
	/// <summary>Defenders alive at once in all the raids together, those of the loot rooms on top of it.</summary>
	const int MostDefenders = 40;
	const string Medkit = "Small Medkit";

	public override string Description => "Raid a ready-made base against the clock, with the explosives given: best times for three bases. /raidtraining";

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
	readonly List<RaidBase> _bases = new List<RaidBase>
	{
		new RaidBase { Label = "Small", Prefab = "SOLO 2x1", VaultX = 1, VaultY = 0, DoorX = -1, DoorY = 0, LastX = 1 },
		new RaidBase { Label = "Medium", Prefab = "DUO 2x2", VaultX = 1, VaultY = 1, DoorX = -1, DoorY = 0, LastX = 1, LastY = 1 },
		new RaidBase { Label = "Large", Prefab = "CLAN 3x3", VaultX = 1, VaultY = 0, DoorX = -1, DoorY = -2, LastX = 2, FirstY = -1, LastY = 1 },
	};
	/// <summary>Outside and first room: the base's own number (from 0), then one further each room; the loot room: 2, 4 and 6. No shotgun: across a 5 m room it
	/// kills in one shot.</summary>
	readonly List<RaidDefender> _defenders = new List<RaidDefender>
	{
		new RaidDefender { Called = "Rookie", Gun = "9mm Pistol", Ammo = "9mm Ammo", Armor = "Cloth", Health = 60f, Accuracy = 0.1f },
		new RaidDefender { Called = "Watchman", Gun = "Revolver", Ammo = "9mm Ammo", Armor = "Cloth", Health = 80f, Accuracy = 0.2f },
		new RaidDefender { Called = "Gunman", Gun = "P250", Ammo = "9mm Ammo", Armor = "Leather", Health = 100f, Accuracy = 0.3f },
		new RaidDefender { Called = "Enforcer", Gun = "MP5A4", Ammo = "9mm Ammo", Armor = "Leather", Health = 100f, Accuracy = 0.35f },
		new RaidDefender { Called = "Veteran", Gun = "MP5A4", Ammo = "9mm Ammo", Armor = "Kevlar", Health = 120f, Accuracy = 0.45f },
		new RaidDefender { Called = "Soldier", Gun = "M4", Ammo = "556 Ammo", Armor = "Leather", Health = 120f, Accuracy = 0.5f },
		new RaidDefender { Called = "Warden", Gun = "M4", Ammo = "556 Ammo", Armor = "Kevlar", Health = 150f, Accuracy = 0.6f },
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
		AddCommand( "raidtraining", OnCommand, "Raid a base against the clock", false, "join | leave | retry | top" );
		AddTile( new PluginTile { Label = "Raid training", Command = "/raidtraining", Icon = "construction", Category = "Play", Description = "A base, explosives and a clock" } );
		var which = new PluginMenuField { Id = "base", Label = "Base", Type = "choice", Value = _bases[0].Label, Hint = "4 C4 reach the loot of the first two, 6 the large one's" };
		foreach ( var b in _bases ) which.Options.Add( b.Label );
		var fields = new List<PluginMenuField> { which };
		if ( _config.Defenders ) fields.Add( new PluginMenuField { Id = "defenders", Label = "Defenders", Type = "toggle", Value = "1", Hint = "Armed bots in the base and around it, harder the further you get" } );
		ListGame( new PluginGameInfo
		{
			Title = "Raid training", Command = "raidtraining", Icon = "construction", Color = Accent,
			Description = _config.Defenders ? "Blast your way to the loot of a base, alone or as a team: the clock stops when one of you takes it. Armed defenders wait in the rooms and outside. You lose nothing, and come back where you were."
				: "Blast your way to the loot of a base, alone or as a team: the clock stops when one of you takes it. You lose nothing, and come back where you were.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, Fields = fields,
			Pages = new List<PluginTile>
			{
				new PluginTile { Label = "Best times", Icon = "timer", Command = "/raidtraining top", Description = "And the fewest explosives, for each base" },
				new PluginTile { Label = "Stop", Icon = "stop", Command = "/raidtraining stop", Description = "The raid you are in or watch, else all of them", AdminOnly = true },
			},
		} );
		Every( 1f, Tick );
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

	float Clock( RaidMatch m ) => (float)(RealTime.NowDouble - m.GoAt);
	string Short( string name ) => (name.Length > 16 ? name.Substring( 0, 16 ) : name).Replace( "|", " " );

	// ------------------------------------------------------------------ the Games window

	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
			list.Add( new PluginMatch { Id = m.Id, Mode = m.Defended ? $"{m.Base.Label} base" : $"{m.Base.Label} base, no defenders", Place = MapCell( m.Start ), State = m.State == "raid" ? "raiding" : m.State == "ready" ? "about to start" : "between two raids", Players = m.In.Count, MaxPlayers = _config.MaxPlayers,
				Closed = m.State == "raid", Private = m.Private, Inside = MatchOf( player ) == m, Room = m.Room } );
		return list;
	}

	public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate )
	{
		var why = Refusal( player );
		if ( why != "" ) { Reply( player, why ); return; }
		if ( TooSoon( player ) ) return;
		_lastId++;
		var m = new RaidMatch { Id = _lastId.ToString(), Private = isPrivate, Base = _bases[0], Leader = player.SteamId };
		foreach ( var b in _bases ) if ( b.Label == options["base"] ) m.Base = b;
		m.Defended = _config.Defenders && options["defenders"] == "1";
		if ( !Build( m ) ) { Reply( player, "No flat ground was found for the base. Try again." ); return; }
		_matches.Add( m );
		Join( player, m );
		if ( m.In.Count == 0 ) { Close( m ); return; }
		Ready( m );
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
		var text = $"<b>{by.DisplayName}</b> raids a {m.Base.Label.ToLower()} base, for training.";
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
		else if ( what == "top" ) Top( p, cmd.Arg( 1 ), cmd.Arg( 2 ) );
		else if ( what == "stop" && IsAdmin( p ) )
		{
			var stopped = 0;
			foreach ( var m in _matches.ToList() )
			{
				if ( RoomOf( p ) != null && RoomOf( p ) != m.Room ) continue;
				m.Room.NotifyAll( new PluginNotice { Id = "raid", Style = "banner", Place = "top", Title = "An admin stopped the raid", Icon = "construction", Color = "#ff5040", Seconds = 5f } );
				Finish( m );
				stopped++;
			}
			Reply( p, stopped == 0 ? "No raid now." : stopped == 1 ? "1 raid stopped." : $"{stopped} raids stopped." );
		}
		else ShowGames( p );
	}

	/// <summary>The base of a number clicked (from 1), null: none.</summary>
	RaidBase BaseOf( string number )
	{
		int n = 0;
		if ( !int.TryParse( number, out n ) || n < 1 || n > _bases.Count ) return null;
		return _bases[n - 1];
	}

	/// <summary>The button of the moment: start now, or a new base, the same or another one. Once the clock runs, only the leader's works.</summary>
	void Retry( RustPlayer p, string number )
	{
		var m = MatchOf( p );
		if ( m == null ) { ShowGames( p ); return; }
		if ( m.State != "over" && m.Leader != p.SteamId ) { Reply( p, $"{m.In[m.Leader].P.DisplayName} opened this raid, and starts it." ); return; }
		if ( m.State == "ready" )
		{
			m.Until = Math.Min( m.Until, RealTime.Now + 3f );
			ShowWait( m );
			return;
		}
		if ( TooSoon( p ) ) return;
		var old = m.Base;
		if ( BaseOf( number ) != null ) m.Base = BaseOf( number );
		if ( Build( m ) ) { Ready( m ); return; }
		m.Base = old;
		Reply( p, "No flat ground was found for the base. Try again." );
	}

	bool TooSoon( RustPlayer p )
	{
		var left = _builtAt.ContainsKey( p.SteamId ) ? _builtAt[p.SteamId] + 15f - RealTime.Now : 0f;
		if ( left > 0f ) { Reply( p, $"The next base can be built in {Math.Ceiling( left )} s." ); return true; }
		_builtAt[p.SteamId] = RealTime.Now;
		return false;
	}

	/// <summary>The times of a base: with and without defenders are two races. Those of before they came are the ones without.</summary>
	List<RaidBest> BestOf( RaidBase b, bool defended )
	{
		var key = defended ? $"{b.Prefab} defended" : b.Prefab;
		if ( !_data.Best.ContainsKey( key ) ) _data.Best[key] = new List<RaidBest>();
		return _data.Best[key];
	}

	/// <param name="kind">"open": without defenders, "defended"; else as the raid they are in.</param>
	void Top( RustPlayer p, string number, string kind )
	{
		var m = MatchOf( p );
		var shown = BaseOf( number );
		if ( shown == null ) shown = m != null ? m.Base : _bases[0];
		var defended = kind == "defended" || (kind != "open" && (m != null ? m.Defended : _config.Defenders));
		var all = BestOf( shown, defended );
		var menu = new PluginMenu { Title = defended ? "Raid training, with defenders" : "Raid training, without defenders", Icon = "timer", Color = Accent, Text = all.Count == 0 ? "Nobody has reached the loot of this base yet." : "The best of each team. Private raids do not count." };
		for ( var i = 0; i < _bases.Count; i++ ) menu.Tabs.Add( new PluginMenuButton { Label = _bases[i].Label, Icon = "home", Command = $"/raidtraining top {i + 1} {(defended ? "defended" : "open")}", Selected = _bases[i] == shown } );
		AddRanks( menu, p, all, false );
		AddRanks( menu, p, all, true );
		menu.Buttons.Add( new PluginMenuButton { Label = defended ? "Without defenders" : "With defenders", Icon = "shield", Bottom = true, Command = $"/raidtraining top {_bases.IndexOf( shown ) + 1} {(defended ? "open" : "defended")}" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Back", Icon = "arrow_back", Bottom = true, Command = "/raidtraining" } );
		ShowMenu( p, menu );
	}

	void AddRanks( PluginMenu menu, RustPlayer p, List<RaidBest> all, bool fewest )
	{
		var rank = 0;
		foreach ( var r in Ranked( all, fewest, 10 ) )
		{
			rank++;
			menu.Buttons.Add( new PluginMenuButton { Group = fewest ? "Fewest explosives" : "Best times", Label = $"{rank}. {r.Names}", Description = fewest ? Span( r.FewestSeconds ) : r.Explosives == 1 ? "1 explosive" : $"{r.Explosives} explosives", Note = fewest ? r.Fewest.ToString() : Span( r.Seconds ),
				Icon = rank == 1 ? "emoji_events" : fewest ? "local_fire_department" : "timer", Color = rank == 1 ? Gold : "", Selected = r.Key.Contains( p.SteamId ) } );
		}
	}

	/// <summary>By time, or by explosives; the other one decides between equals.</summary>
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

	/// <summary>A new room with an untouched base; whoever plays or watches moves there, and the old room goes with all that was blown up in
	/// it. False: nothing changed.</summary>
	bool Build( RaidMatch m )
	{
		RaidSite site = null;
		if ( _data.Sites.ContainsKey( m.Base.Prefab ) ) site = _data.Sites[m.Base.Prefab];
		var known = site != null;
		PluginRoom room = null;
		GameObject built = null;
		for ( var i = 0; i < 30 && built == null; i++ )
		{
			if ( room == null ) room = CreateRoom( $"Raid training {m.Id}" );
			if ( room == null ) return false;
			if ( site == null )
			{
				var ground = room.FreeSpot( RustGameManager.FindSpawnPosition( Scene ), 250f );
				if ( ground == null ) continue;
				site = new RaidSite { Position = ground.Value, Yaw = Game.Random.Int( 0, 3 ) * 90f };
			}
			built = room.SpawnBase( m.Base.Prefab, site.Position, site.Yaw );
			if ( built != null && !known )
			{
				// the base may have turned to its lowest doorstep: 12 m in front of the entrance it has
				var door = built.WorldTransform.PointToWorld( BuildGrid.ToLocal( m.Base.DoorX, 1, m.Base.DoorY ) );
				var start = room.FreeSpot( door + built.WorldRotation.Backward * 12f * 39.37f, 3f );
				if ( start != null ) site.Start = start.Value;
				else
				{
					room.Close();   // its doors and furniture too
					room = null;
					built = null;
				}
			}
			if ( built != null ) continue;
			site = null;   // also when the map changed where it used to stand
			known = false;
		}
		if ( built == null )
		{
			if ( room != null ) room.Close();
			return false;
		}
		if ( !known )
		{
			_data.Sites[m.Base.Prefab] = site;
			SaveData( _data );
		}

		room.SetHour( 11f, true );
		room.SetGrass( false );
		var field = room.AddZone( "field", site.Position, 45f, 150f );
		field.Wall = Accent;
		field.WallStyle = "grid";
		field.WallDistance = 20f;
		field.Solid = "both";
		field.NoRadiation = true;
		room.WatchFly = field;
		room.NoWear = true;
		room.EndlessAmmo = true;   // a raider out of ammo could only die
		m.Field = field;
		m.Side = room.AddTeam( "Raiders", Accent );
		m.Built = built;
		m.Start = site.Start;
		m.Loot = room.SpawnProp( "models/legacy/weaponlootbox/weaponlootbox.vmdl", built.WorldTransform.PointToWorld( Vault( m.Base ) ), built.WorldRotation.Yaw() );
		SetPropUse( m.Loot, "Take the loot" );
		SetLight( m.Loot, Gold, 5f );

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

	/// <summary>The floor of the loot room, in its middle: the furniture is along the walls.</summary>
	Vector3 Vault( RaidBase b ) => BuildGrid.ToLocal( 2 * b.VaultX, 1, 2 * b.VaultY );

	/// <summary>Judged by the host: the E key alone reaches through a wall.</summary>
	bool InVault( RaidMatch m, Vector3 feet )
	{
		var away = m.Built.WorldTransform.PointToLocal( feet ) - Vault( m.Base );
		return Math.Abs( away.x ) < BuildGrid.Half && Math.Abs( away.y ) < BuildGrid.Half && away.z > -40f && away.z < BuildGrid.Level * 0.8f;
	}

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
		var b = m.Base;
		var middle = m.Built.WorldTransform.PointToWorld( BuildGrid.ToLocal( b.LastX, 0, b.FirstY + b.LastY ) );
		var behind = Rotation.LookAt( (middle - m.Start).WithZ( 0f ) ).Yaw();
		var away = (Math.Max( b.LastX, b.LastY - b.FirstY ) + 1) * BuildGrid.Half * 1.2f + 4f * 39.37f;
		var first = _bases.IndexOf( b );
		var many = Math.Min( first + 1 + m.Raiders / 2, (_config.MaxDefenders + 1) / 2 );
		for ( var i = 0; i < many; i++ )
		{
			var turn = (i + 1) / 2 * (i % 2 == 0 ? 25f : -25f);
			var spot = m.Room.FreeSpot( middle + Rotation.FromYaw( behind + turn ).Forward * away, 3f );
			if ( spot == null ) continue;
			var bot = Guard( m, spot.Value, behind + turn, first, false );
			if ( bot != null ) m.Outside.Add( bot );
		}
	}

	/// <summary>Something happens to a wall or a door there: the rooms on both sides of it, still closed, get their defenders. Never before: nobody stands in
	/// a room no one goes for. Nobody sees them appear either: what closes the room still stands.</summary>
	void Defend( RaidMatch m, Vector3 at )
	{
		if ( !m.Defended || m.State != "raid" ) return;
		var local = m.Built.WorldTransform.PointToLocal( at );
		var b = m.Base;
		for ( var x = 0; x <= b.LastX; x++ )
			for ( var y = b.FirstY; y <= b.LastY; y++ )
			{
				var off = local - BuildGrid.ToLocal( 2 * x, 1, 2 * y );
				// in the cell or on one of its sides, a charge on the outer face too; not at a corner, which a pillar shares between four
				var along = BuildGrid.Half * 0.85f;
				var across = BuildGrid.Half + 14f;
				if ( !(Math.Abs( off.x ) <= across && Math.Abs( off.y ) <= along) && !(Math.Abs( off.y ) <= across && Math.Abs( off.x ) <= along) ) continue;
				if ( m.Met.Contains( $"{x},{y}" ) ) continue;
				var first = _bases.IndexOf( b );
				var vault = x == b.VaultX && y == b.VaultY;
				var last = 2 + 2 * first;
				var tier = vault ? last : Math.Min( first + m.Met.Count, last - 1 );
				m.Met.Add( $"{x},{y}" );
				var many = 1 + (vault && first > 0 ? 1 : 0) + (m.Raiders >= 3 ? 1 : 0);
				foreach ( var post in Posts( m, x, y, at, many ) ) Guard( m, post, Rotation.LookAt( (at - post).WithZ( 0f ) ).Yaw(), tier, vault );
			}
	}

	/// <summary>Where they stand in a room: clear of its furniture and of each other, as far from the blast as it gets. Fewer when the room is full.</summary>
	List<Vector3> Posts( RaidMatch m, int x, int y, Vector3 blast, int many )
	{
		var free = new List<Vector3>();
		for ( var i = -2; i <= 2; i++ )
			for ( var j = -2; j <= 2; j++ )
			{
				var at = m.Built.WorldTransform.PointToWorld( BuildGrid.ToLocal( 2 * x, 1, 2 * y ) + new Vector3( i * 32f, j * 32f, 0f ) );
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
		LookAt( f.P, m.Loot.WorldPosition + Vector3.Up * 40f );
		SetMarker( f.P, "loot", m.Loot.WorldPosition + Vector3.Up * 50f, "Loot", "inventory_2", Gold );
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

	/// <summary>The explosives; against defenders the gun in hand first, then 5 of each in the belt, before the rest of them.</summary>
	void Equip( RaidMatch m, RaidRaider f )
	{
		if ( m.Defended ) Arm( f, false );
		var first = m.Defended ? 5 : int.MaxValue;
		foreach ( var item in _config.Explosives ) Give( f.P, item.Item, Math.Min( first, item.Amount ) );
		foreach ( var item in _config.Explosives ) if ( item.Amount > first ) Give( f.P, item.Item, item.Amount - first );
		foreach ( var item in _config.Explosives ) f.Given[item.Item] = CountItem( f.P, item.Item );
		if ( m.Defended ) Arm( f, true );
		HoldSlot( f.P, 1 );
	}

	void Ready( RaidMatch m )
	{
		m.State = "ready";
		m.Until = RealTime.Now + (Players.Count() == m.In.Count ? 6f : _config.ReadySeconds);   // 6: nobody else to wait for
		foreach ( var f in m.In.Values )
		{
			CloseMenu( f.P );
			Place( m, f );
		}
		ShowWait( m );
	}

	/// <summary>The countdown, to the raid or to the way home, and the button of the moment.</summary>
	void ShowWait( RaidMatch m )
	{
		var ready = m.State == "ready";
		foreach ( var p in Audience( m ) )
		{
			Show( p, new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "construction", IconSize = 20, Row = true, Color = Accent, Text = ready ? $"{m.Base.Label} base, raid in " + "<b>{time}</b>" : "Back home in <b>{time}</b>", Countdown = Math.Max( 1f, m.Until - RealTime.Now ) } );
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
		m.Raiders = m.In.Count;
		m.Downed = 0;
		m.SentAt = 0f;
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
		m.Room.NotifyAll( new PluginNotice { Id = "raid", Style = "banner", Place = "top", Title = "GO", Text = m.Defended ? "Blast your way to the loot. Armed defenders wait for you" : "Blast your way to the loot", Icon = "construction", Color = "#5be16b", Seconds = 3f, Sound = "plugin_whistle" } );
		ShowCards( m );
	}

	/// <summary>Item → how many were used so far: what each one got less what they still carry.</summary>
	Dictionary<string, int> Used( RaidMatch m )
	{
		var used = new Dictionary<string, int>();
		foreach ( var item in m.Used.Keys ) used[item] = m.Used[item];
		foreach ( var f in m.In.Values ) AddUsed( used, f );
		return used;
	}

	void AddUsed( Dictionary<string, int> used, RaidRaider f )
	{
		foreach ( var item in new List<string>( f.Given.Keys ) )
			used[item] = (used.ContainsKey( item ) ? used[item] : 0) + Math.Max( 0, f.Given[item] - CountItem( f.P, item ) );
	}

	int Total( Dictionary<string, int> used )
	{
		var total = 0;
		foreach ( var n in used.Values ) total += n;
		return total;
	}

	/// <summary>"4 x C4, 2 x F1 Grenade".</summary>
	string Listed( Dictionary<string, int> used )
	{
		var text = "";
		foreach ( var item in new List<string>( used.Keys ) )
			if ( used[item] > 0 ) text += (text == "" ? "" : ", ") + $"{used[item]} x {(item == C4 ? "C4" : item)}";
		return text == "" ? "None" : text;
	}

	/// <summary>Sent each second: the HUD only counts down by itself.</summary>
	void ShowCards( RaidMatch m )
	{
		var first = Ranked( BestOf( m.Base, m.Defended ), false, 1 );
		var seconds = (int)Clock( m );
		var rows = new List<string> { $"Explosives used|{Total( Used( m ) )}", $"Time to beat|{(first.Count == 0 ? "-" : Span( first[0].Seconds ))}" };
		if ( m.Defended ) rows.Insert( 1, $"Defenders killed|{m.Downed}" );
		foreach ( var p in Audience( m ) )
			Show( p, new PluginHudBlock { X = 100, Y = 50, Look = "card", Color = Accent, Text = $"<b>{m.Base.Label} base</b>  {seconds / 60}:{seconds % 60:00}", Rows = rows } );
	}

	/// <summary>The loot is taken, or the time is up (nobody).</summary>
	void End( RaidMatch m, RustPlayer winner )
	{
		var time = Clock( m );
		var used = Used( m );
		m.State = "over";
		Dismiss( m );
		m.Until = RealTime.Now + IdleSeconds;
		m.Won = winner != null;
		m.Result = Span( time );
		m.ResultUsed = Listed( used );
		m.ResultNote = m.Won ? "A private raid has no ranking." : "The loot was not reached.";
		if ( m.Won && !m.Private ) Rank( m, time, Total( used ) );
		ShowWait( m );
		m.Room.NotifyAll( new PluginNotice { Id = "raid", Style = "banner", Place = "top", Title = m.Won ? $"Loot taken in {m.Result}" : "Time is up", Text = m.Won ? $"{winner.DisplayName} has it" : "", Icon = m.Won ? "emoji_events" : "timer", Color = m.Won ? Gold : "#ff5040", Seconds = 6f, Sound = m.Won ? "plugin_win" : "plugin_lose" } );
		foreach ( var f in m.In.Values )
		{
			RemoveMarker( f.P, "loot" );
			Result( m, f.P );
		}
	}

	void Rank( RaidMatch m, float time, int explosives )
	{
		var all = BestOf( m.Base, m.Defended );
		var first = Ranked( all, false, 1 );
		RaidBest own = null;
		foreach ( var r in all ) if ( r.Key == m.Key ) own = r;
		var run = new RaidBest { Key = m.Key, Names = m.Names, Seconds = time, Explosives = explosives, Fewest = explosives, FewestSeconds = time };
		var record = first.Count == 0 || Ahead( run, first[0], false );
		var faster = own == null || Ahead( run, own, false );
		var fewer = own == null || Ahead( run, own, true );
		m.ResultNote = record ? "The best time of this base." : faster ? "Your best time on this base." : fewer ? "Your fewest explosives on this base." : $"Your best time here: {Span( own.Seconds )}.";
		if ( own == null ) all.Add( run );
		else
		{
			own.Names = m.Names;
			if ( faster ) { own.Seconds = time; own.Explosives = explosives; }
			if ( fewer ) { own.Fewest = explosives; own.FewestSeconds = time; }
		}
		if ( faster || fewer ) SaveData( _data );
		if ( record && first.Count > 0 ) Broadcast( $"<color={Gold}><b>{m.Names}</b></color> raided the {m.Base.Label.ToLower()} training base{(m.Defended ? "" : ", without defenders,")} in {Span( time )}: the new best time." );
	}

	void Result( RaidMatch m, RustPlayer p )
	{
		var menu = new PluginMenu { Title = m.Won ? "Loot taken" : "Time is up", Icon = m.Won ? "emoji_events" : "timer", Color = m.Won ? Gold : Accent, Text = m.ResultNote };
		menu.Stats.Add( new PluginMenuStat { Label = "Time", Value = m.Result, Icon = "timer", Color = Gold } );
		menu.Stats.Add( new PluginMenuStat { Label = "Explosives", Value = m.ResultUsed, Icon = "local_fire_department", Color = Accent } );
		if ( m.Defended ) menu.Stats.Add( new PluginMenuStat { Label = "Defenders killed", Value = m.Downed.ToString(), Icon = "my_location", Color = Accent } );
		for ( var i = 0; i < _bases.Count; i++ )
			menu.Buttons.Add( new PluginMenuButton { Group = "Raid again", Label = $"{_bases[i].Label} base", Icon = _bases[i] == m.Base ? "restart_alt" : "home", Selected = _bases[i] == m.Base, Command = $"/raidtraining retry {i + 1}" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Best times", Icon = "timer", Bottom = true, Command = "/raidtraining top" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Leave", Icon = "logout", Bottom = true, Command = "/raidtraining leave" } );
		ShowMenu( p, menu );
	}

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
				if ( left <= 0f ) End( m, null );
				else ShowCards( m );
			}
			else if ( m.State == "over" ) { if ( left <= 0f ) Finish( m ); }
			else if ( left <= 0f ) Go( m );
			else if ( left <= 3f ) m.Room.NotifyAll( new PluginNotice { Id = "raid", Style = "banner", Place = "top", Title = $"{Math.Ceiling( left ):0}", Icon = "construction", Color = Gold, Seconds = 1.5f, Sound = "plugin_coin" } );
		}
		// who stopped watching
		foreach ( var p in Players )
		{
			if ( !_shown.Contains( p.SteamId ) || RoomOf( p ) != null ) continue;
			_shown.Remove( p.SteamId );
			RemoveHud( p, "raid" );
		}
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
		CloseMenu( p );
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

	// ------------------------------------------------------------------ hooks

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		var m = MatchOf( player );
		if ( m == null || prop != m.Loot || m.State != "raid" ) return;
		if ( !InVault( m, player.WorldPosition ) ) { Reply( player, "Get into the loot room first." ); return; }
		foreach ( var bot in m.Guards )
			if ( Alive( bot ) && InVault( m, bot.WorldPosition ) ) { Reply( player, "Kill the defenders in the loot room first." ); return; }
		End( m, player );
	}

	/// <summary>Rooms build nothing but charges: this one ticks for 5 seconds, and the room behind hears it.</summary>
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
		var m = info.Amount >= 60f ? MatchAt( target ) : null;
		if ( m != null ) Defend( m, target.WorldPosition );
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
		if ( m.State != "raid" || killer == null || MatchOf( killer ) != m ) return;
		m.Downed++;
		m.GoAt = Math.Min( RealTime.NowDouble, m.GoAt + _config.KillSeconds );
		var healed = !killer.IsDead && CountItem( killer, Medkit ) < 5 && Give( killer, Medkit, 1 ) == 0;
		Notify( killer, new PluginNotice { Id = "kill", Title = $"{bot.DisplayName} killed", Text = healed ? $"-{_config.KillSeconds:0} s, and a medkit" : $"-{_config.KillSeconds:0} s", Icon = "my_location", Color = "#5be16b", Seconds = 3f } );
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

	/// <summary>Back to the start at once, the clock runs on.</summary>
	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		m.In[player.SteamId].Kept = SaveInventory( player );
		if ( m.Defended && m.State == "raid" )
		{
			m.GoAt -= _config.DeathSeconds;
			foreach ( var bot in m.Outside ) if ( Alive( bot ) ) bot.GoTo = bot.Home;   // not at the start, waiting for them
		}
		Respawn( player );
		Notify( player, new PluginNotice { Title = "You died", Text = m.Defended ? $"Back to the start, +{_config.DeathSeconds:0} s" : "Back to the start: the clock runs on", Icon = "favorite", Color = "#ff5040", Seconds = 4f } );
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
		LookAt( player, m.Built.WorldPosition + Vector3.Up * 60f );
	}

	/// <summary>No key and no code: only explosives open them.</summary>
	public override bool? CanUseDoor( RustPlayer player, GameObject door )
	{
		if ( MatchOf( player ) == null ) return null;
		Notify( player, "Locked: blow it up" );
		return false;
	}

	// what was given stays in the game, and a box of the base would hide what was not used
	public override bool? CanLoot( RustPlayer player, GameObject container ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
