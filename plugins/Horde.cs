// Horde: survive waves of zombies together. /horde opens the Games window: join a game, watch one, or create yours. Each wave is
// bigger: runners from wave 3, brutes from wave 4, a giant bear every 5 waves. Kills earn points, spent in the shop between two
// waves. Who falls watches the others until the next wave; when everyone is down, it is over, and each player gets the rewards of
// the waves they cleared (none in a private game).
// Bots can fight at your side: they have better guns as the waves go, fall and come back like players. No rewards and no ranking with them.
// Several games run at once, even in the same place: each has its own room (PluginRoom), that the island and the other games never
// see, hear or touch.
// Your own inventory, health and position are put aside while you play and given back at the end, when you leave, when you
// disconnect and after a crash.
// Whoever creates a game picks its place: a rad town, an open field or one at random.
// Admins: /horde here adds a field where they stand, first choice of the next games (/horde random: any place), /horde
// stop ends the game they are in or watch, or all of them.
// Install: copy this file into the server's data folder, plugins/Horde.cs. Settings: plugins/config/Horde.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class HordeItem
{
	public string Item { get; set; } = "";
	public int Amount { get; set; } = 1;
	/// <summary>Shop: its price in points.</summary>
	public int Price { get; set; }
	/// <summary>Rewards: the waves to clear for it.</summary>
	public int Wave { get; set; }
}

public class HordeConfig
{
	/// <summary>Meters from the middle of the field to its wall.</summary>
	public float Radius { get; set; } = 45f;
	/// <summary>Games at the same time.</summary>
	public int MaxMatches { get; set; } = 8;
	/// <summary>Players in one game.</summary>
	public int MaxPlayers { get; set; } = 10;
	/// <summary>Players choose the place of a game they create; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	/// <summary>Bots fill a game up to this many fighters, and leave as players come in; who creates one can change it. 0: no bots. A game with
	/// bots gives no rewards.</summary>
	public int Bots { get; set; } = 0;
	/// <summary>Bots in all the games together.</summary>
	public int MaxBots { get; set; } = 24;
	/// <summary>0 (poor) to 1 (deadly).</summary>
	public float BotAccuracy { get; set; } = 0.4f;
	/// <summary>Seconds between the first player and the first wave.</summary>
	public float FirstWaveSeconds { get; set; } = 25f;
	/// <summary>Seconds between two waves, with the shop open.</summary>
	public float BreakSeconds { get; set; } = 30f;
	/// <summary>A wave not cleared after this many seconds ends anyway; what is left of it stays.</summary>
	public float WaveSeconds { get; set; } = 150f;
	/// <summary>Zombies alive at once in a game; the rest of the wave waits.</summary>
	public int MaxAlive { get; set; } = 25;
	/// <summary>Zombies alive at once in all the games together, shared evenly.</summary>
	public int MaxAliveAll { get; set; } = 60;
	/// <summary>The same player gets rewards again after this many minutes.</summary>
	public int RewardMinutes { get; set; } = 60;
	public List<HordeItem> Kit { get; set; } = new List<HordeItem>
	{
		new HordeItem { Item = "P250" }, new HordeItem { Item = "Hatchet" }, new HordeItem { Item = "Small Medkit", Amount = 3 }, new HordeItem { Item = "9mm Ammo", Amount = 120 },
	};
	public List<HordeItem> Shop { get; set; } = new List<HordeItem>
	{
		new HordeItem { Item = "9mm Ammo", Amount = 60, Price = 40 }, new HordeItem { Item = "556 Ammo", Amount = 60, Price = 60 },
		new HordeItem { Item = "Shotgun Shells", Amount = 16, Price = 50 }, new HordeItem { Item = "Large Medkit", Amount = 1, Price = 40 },
		new HordeItem { Item = "F1 Grenade", Amount = 1, Price = 60 }, new HordeItem { Item = "Shotgun", Amount = 1, Price = 150 },
		new HordeItem { Item = "MP5A4", Amount = 1, Price = 200 }, new HordeItem { Item = "M4", Amount = 1, Price = 400 },
		new HordeItem { Item = "Kevlar Vest", Amount = 1, Price = 200 }, new HordeItem { Item = "Kevlar Pants", Amount = 1, Price = 150 },
	};
	/// <summary>Given at the end, in their own inventory, to who cleared that many waves. Item names as in the admin menu.</summary>
	public List<HordeItem> Rewards { get; set; } = new List<HordeItem>
	{
		new HordeItem { Wave = 3, Item = "9mm Ammo", Amount = 50 }, new HordeItem { Wave = 5, Item = "Large Medkit", Amount = 2 },
		new HordeItem { Wave = 8, Item = "556 Ammo", Amount = 100 }, new HordeItem { Wave = 10, Item = "MP5A4", Amount = 1 },
		new HordeItem { Wave = 15, Item = "M4", Amount = 1 },
	};
}

/// <summary>What a player had, kept here before the game did it (PluginRoom.Add, aside).</summary>
public class HordeKept
{
	public List<WorldSave.SlotData> Inventory { get; set; } = new List<WorldSave.SlotData>();
	public long Wipe { get; set; }
}

/// <summary>Rewards of someone who left the server from the game.</summary>
public class HordeOwed
{
	public int Cleared { get; set; }
	/// <summary>The world's last wipe then: nothing goes through a wipe.</summary>
	public long Wipe { get; set; }
}

public class HordeData
{
	/// <summary>The next games start on Field; false: on an empty field picked by itself.</summary>
	public bool Placed { get; set; }
	/// <summary>Where an admin typed /horde here.</summary>
	public Vector3 Field { get; set; }
	/// <summary>SteamID → what an older version of this plugin still owes them.</summary>
	public Dictionary<string, HordeKept> Kept { get; set; } = new Dictionary<string, HordeKept>();
	/// <summary>SteamID → rewards to give when they are back.</summary>
	public Dictionary<string, HordeOwed> Owed { get; set; } = new Dictionary<string, HordeOwed>();
	/// <summary>SteamID → most waves cleared in one game.</summary>
	public Dictionary<string, int> Best { get; set; } = new Dictionary<string, int>();
	/// <summary>SteamID → unix seconds of the last rewards.</summary>
	public Dictionary<string, long> Rewarded { get; set; } = new Dictionary<string, long>();
	public Dictionary<string, string> Names { get; set; } = new Dictionary<string, string>();
}

public class HordePlayer
{
	public RustPlayer P { get; set; }
	public int Points { get; set; }
	public int Kills { get; set; }
	/// <summary>Waves cleared in this game.</summary>
	public int Cleared { get; set; }
	/// <summary>Fell in this wave, or came during it: watches until the next.</summary>
	public bool Down { get; set; }
	/// <summary>Wants the next wave now.</summary>
	public bool Ready { get; set; }
	public int Outside { get; set; }
}

public class HordeBot
{
	/// <summary>Null: fell in this wave.</summary>
	public HostileBot Body { get; set; }
	public int Kills { get; set; }
}

/// <summary>One game: its room, its players and its wave.</summary>
public class HordeMatch
{
	/// <summary>Everyone, bots too: names, arrows and map between them.</summary>
	public PluginTeam Side { get; set; }
	/// <summary>The last zombies are outlined.</summary>
	public bool Marked { get; set; }
	/// <summary>All that was picked for it, its time of day too (SkyFields); null: the day.</summary>
	public Dictionary<string, string> Sky { get; set; }
	/// <summary>Id of the game it is the second try of.</summary>
	public string After { get; set; } = "";
	public string Id { get; set; } = "";
	public PluginRoom Room { get; set; }
	public PluginZone Field { get; set; }
	/// <summary>"Random" until it opens.</summary>
	public string Place { get; set; } = "Random";
	public Vector3 Center { get; set; }
	/// <summary>On invitation: no rewards, nothing counts for the best survivors.</summary>
	public bool Private { get; set; }
	/// <summary>SteamID → player.</summary>
	public Dictionary<string, HordePlayer> In { get; set; } = new Dictionary<string, HordePlayer>();
	/// <summary>Bots join until there are this many fighters.</summary>
	public int Fill { get; set; }
	/// <summary>The bots, by name.</summary>
	public Dictionary<string, HordeBot> Bots { get; set; } = new Dictionary<string, HordeBot>();
	/// <summary>Bots helped: no rewards, nothing for the best survivors.</summary>
	public bool Helped { get; set; }
	public List<Animal> Mobs { get; set; } = new List<Animal>();
	/// <summary>How close each mob (its Id) came to somebody, and the RealTime it did.</summary>
	public Dictionary<string, float> Closest { get; set; } = new Dictionary<string, float>();
	public Dictionary<string, float> ClosestAt { get; set; } = new Dictionary<string, float>();
	/// <summary>Mobs of the wave still to appear, by name.</summary>
	public List<string> Coming { get; set; } = new List<string>();
	/// <summary>"break", "wave" or "over".</summary>
	public string State { get; set; } = "break";
	public int Wave { get; set; }
	/// <summary>End of the break or of the wave (RealTime).</summary>
	public float Until { get; set; }
	public Animal Boss { get; set; }
	public float BossHealth { get; set; } = 1f;
}

public class Horde : RustPlugin
{
	const string Accent = "#ccff00";
	const string Boss = "Horde Bear";
	const string OpenField = "Open field";
	const string ServerField = "Server field";

	public override string Description => "Survive waves of zombies together, with a shop between waves and a giant bear every five. /horde";

	HordeConfig _config;
	HordeData _data;
	readonly List<HordeMatch> _matches = new List<HordeMatch>();
	int _lastId;
	/// <summary>SteamID → the card that player sees: sent again only when it changes.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>RealTime of the last call for players.</summary>
	float _saidAt = -1000f;
	/// <summary>SteamID → the last game they finished, to play again.</summary>
	readonly Dictionary<string, HordeMatch> _last = new Dictionary<string, HordeMatch>();
	int _ticks;
	readonly List<string> _names = new List<string> { "Bones", "Rusty", "Viper", "Gravel", "Moose", "Ghost", "Dagger", "Tank" };

	public override string TileNote( RustPlayer player )
	{
		var playing = 0;
		foreach ( var m in _matches ) playing += m.In.Count;
		return playing > 0 ? $"{playing} playing" : "";
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<HordeConfig>();
		_config.Radius = Math.Clamp( _config.Radius, 20f, 150f );
		_data = LoadData<HordeData>();
		Define( "Horde Zombie", "Zombie", 80f, 14f, 0.9f, 1f, "" );
		Define( "Horde Runner", "Fast Zombie", 55f, 10f, 0.75f, 0.95f, "#ff9a8a" );
		Define( "Horde Brute", "Slow Zombie", 400f, 35f, 1.6f, 1.35f, "#6a7a5a" );
		AddCommand( "horde", OnCommand, "Survive the zombies together", false, "join | leave | shop | ready | again | top" );
		AddTile( new PluginTile { Label = "Horde", Command = "/horde", Icon = "waves", Category = "Play", Description = "Zombies, wave after wave" } );
		List();
		foreach ( var p in Players.ToList() ) GiveOld( p );
		Every( 1f, Tick );
	}

	void Define( string name, string from, float health, float damage, float speed, float scale, string tint )
	{
		var mob = new PluginMob { Name = name, Base = from, Health = health, Damage = damage, Speed = speed, Scale = scale, Tint = tint, Aggressive = "yes", Relentless = true };
		mob.Loot.Add( new PluginMobLoot { Item = "Cloth", Min = 0, Max = 0 } );   // nothing to butcher
		DefineMob( mob );
	}

	/// <summary>"50 x 9mm Ammo": "50 9mm Ammo" cannot be read.</summary>
	string Pack( HordeItem item ) => item.Amount > 1 ? $"{item.Amount} x {item.Item}" : item.Item;
	string Waves( int n ) => n == 1 ? "1 wave" : $"{n} waves";
	string Short( string name ) => (name.Length > 16 ? name.Substring( 0, 16 ) : name).Replace( "|", " " );
	int Best( string id ) => _data.Best.ContainsKey( id ) ? _data.Best[id] : 0;
	long Now() => DateTime.UtcNow.Ticks / 10000000L;
	bool Alive( Animal mob ) => mob != null && mob.IsValid && !mob.IsDead;

	/// <summary>The match this player plays in, null: none.</summary>
	HordeMatch MatchOf( RustPlayer p )
	{
		if ( p == null ) return null;
		foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) && m.Room.Has( p ) ) return m;
		return null;
	}

	/// <summary>Who sees this match: its players, and those who came to watch.</summary>
	List<RustPlayer> Audience( HordeMatch m )
	{
		var all = m.Room.Players;
		foreach ( var p in m.Room.Watchers ) if ( !all.Contains( p ) ) all.Add( p );
		return all;
	}

	/// <summary>Those who can fight now.</summary>
	List<HordePlayer> Standing( HordeMatch m )
	{
		var list = new List<HordePlayer>();
		foreach ( var f in m.In.Values ) if ( !f.Down && !f.P.IsDead ) list.Add( f );
		return list;
	}

	bool Alive( HordeBot b ) => b.Body != null && b.Body.IsValid();

	/// <summary>The bodies of those who can fight now, bots too.</summary>
	List<GameObject> Bodies( HordeMatch m )
	{
		var list = new List<GameObject>();
		foreach ( var f in Standing( m ) ) list.Add( f.P.GameObject );
		foreach ( var b in m.Bots.Values ) if ( Alive( b ) ) list.Add( b.Body.GameObject );
		return list;
	}

	int AliveIn( HordeMatch m )
	{
		var n = 0;
		foreach ( var mob in m.Mobs ) if ( Alive( mob ) ) n++;
		return n;
	}

	int Left( HordeMatch m ) => m.Coming.Count + AliveIn( m );

	// ------------------------------------------------------------------ the Games window

	/// <summary>The horde in the Games window, with the server's field as first choice.</summary>
	void List()
	{
		var place = PlaceField( Places(), _data.Placed ? ServerField : "" );
		ListGame( new PluginGameInfo
		{
			Title = "Horde", Command = "horde", Icon = "waves", Color = Accent, Description = "Hold out together, wave after wave. You lose nothing, and come back where you were.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, MinPlayers = 1, MaxPlayers = _config.MaxPlayers,
			Fields = new List<PluginMenuField> { place, new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They join until there are this many fighters. No rewards with them", Type = "slider", Min = 0, Max = _names.Count, Value = _config.Bots.ToString() } }.Concat( SkyFields() ).ToList(),
			Pages = new List<PluginTile>
			{
				new PluginTile { Label = "Shop", Icon = "storefront", Description = "Open between two waves", Command = "/horde shop" },
				new PluginTile { Label = "Best survivors", Icon = "emoji_events", Description = "And the rewards", Command = "/horde top" },
				new PluginTile { Label = "Settings", Icon = "settings", Command = "/horde settings", AdminOnly = true },
			},
		} );
	}

	/// <summary>Who comes during a wave watches it, then plays: another game would leave two friends alone.</summary>
	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
			list.Add( new PluginMatch { Id = m.Id, Place = $"{m.Place}, {MapCell( m.Center )}", State = m.State == "wave" ? $"wave {m.Wave}" : m.State == "over" ? "over" : $"before wave {m.Wave + 1}",
				Players = m.In.Count, MaxPlayers = _config.MaxPlayers, Closed = m.State == "over", Private = m.Private, Inside = MatchOf( player ) == m, Room = m.Room } );
		return list;
	}

	public override void OnMatchJoin( RustPlayer player, PluginMatch match )
	{
		foreach ( var m in _matches ) if ( m.Id == match.Id ) { Join( player, m ); return; }
	}

	public override void OnMatchLeave( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) { Reply( player, "You are not playing." ); return; }
		var f = m.In[player.SteamId];
		m.Room.Remove( player );
		TakeOut( player, m );
		Reward( m, f, false );
		Reply( player, "Back with your things." );
		CheckStanding( m );
	}

	public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate )
	{
		var why = Refusal( player );
		if ( why != "" ) { Reply( player, why ); return; }
		var m = new HordeMatch { Private = isPrivate, Fill = _config.Bots, Sky = options };
		string fill = options["bots"];   // a typed word: the script engine wants it for an out argument
		int bots;
		if ( int.TryParse( fill, out bots ) ) m.Fill = bots;
		m.Place = options["place"];
		Start( player, m );
	}

	void Start( RustPlayer player, HordeMatch m )
	{
		if ( !Open( m ) ) { Reply( player, "No empty field was found. An admin can place one: /horde here" ); return; }
		Join( player, m );
		if ( m.In.Count == 0 ) Close( m );
	}

	/// <summary>The same game once more; who was in it with them and clicks too joins it.</summary>
	void Again( RustPlayer p )
	{
		var last = _last.ContainsKey( p.SteamId ) ? _last[p.SteamId] : null;
		if ( last == null || MatchOf( p ) != null ) { ShowGames( p ); return; }
		foreach ( var m in _matches ) if ( m.After == last.Id && m.State != "over" && m.In.Count < _config.MaxPlayers ) { Join( p, m ); return; }
		if ( !_config.PlayersCreate && !IsAdmin( p ) ) { PlayGame( p ); return; }
		var why = Refusal( p );
		if ( why != "" ) { Reply( p, why ); return; }
		if ( _matches.Count >= _config.MaxMatches ) { Reply( p, "Too many games are running: join one, or try again later." ); return; }
		_last.Remove( p.SteamId );   // once: no opening one field after the other
		Start( p, new HordeMatch { Private = last.Private, Fill = last.Fill, Sky = last.Sky, Place = last.Place, After = last.Id } );
	}

	/// <summary>Everyone is ready: the next wave at once.</summary>
	void Ready( RustPlayer p )
	{
		var m = MatchOf( p );
		if ( m == null || m.State != "break" ) { Reply( p, "Only between two waves." ); return; }
		CloseMenu( p );
		RemoveButton( p, "ready" );
		m.In[p.SteamId].Ready = true;
		StartIfReady( m );
	}

	void StartIfReady( HordeMatch m )
	{
		if ( m.State != "break" || m.Until < RealTime.Now + 3f || ReadyIn( m ) < m.In.Count ) return;
		m.Until = RealTime.Now + 3f;
		foreach ( var p in Audience( m ) ) _shown.Remove( p.SteamId );   // the card counts down by itself
	}

	int ReadyIn( HordeMatch m )
	{
		var n = 0;
		foreach ( var f in m.In.Values ) if ( f.Ready ) n++;
		return n;
	}

	// ------------------------------------------------------------------ commands

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "join" ) PlayGame( p );
		else if ( what == "leave" ) OnMatchLeave( p );
		else if ( what == "shop" ) Shop( p );
		else if ( what == "buy" ) Buy( p, cmd.Arg( 1 ) );
		else if ( what == "ready" ) Ready( p );
		else if ( what == "again" ) Again( p );
		else if ( what == "top" ) Top( p );
		else if ( what == "settings" && IsAdmin( p ) ) Settings( p, false );
		else if ( what == "here" && IsAdmin( p ) )
		{
			if ( RoomOf( p ) != null ) { Reply( p, "Leave the game first, then type it where the field should be." ); return; }
			_data.Field = p.WorldPosition;
			SetPlace( p, true, "The horde of the next games comes here. /horde join" );
		}
		else if ( what == "random" && IsAdmin( p ) ) SetPlace( p, false, "Each of the next games picks a place at random." );
		else if ( what == "stop" && IsAdmin( p ) )
		{
			var stopped = 0;
			foreach ( var m in _matches )
			{
				if ( m.State == "over" || (RoomOf( p ) != null && RoomOf( p ) != m.Room) ) continue;
				End( m, true );
				stopped++;
			}
			Reply( p, stopped == 0 ? "No game now." : stopped == 1 ? "1 game stopped." : $"{stopped} games stopped." );
		}
		else ShowGames( p );
	}

	void SetPlace( RustPlayer p, bool placed, string text )
	{
		_data.Placed = placed;
		SaveData( _data );
		List();
		Reply( p, text );
		Settings( p, true );
	}

	void Settings( RustPlayer p, bool refresh )
	{
		var menu = new PluginMenu { Title = "Horde settings", Icon = "settings", Color = Accent, Refresh = refresh, KeepOpen = true, Text = "The field is for the next games: those running do not move." };
		menu.Buttons.Add( new PluginMenuButton { Label = "Field here", Icon = "my_location", Selected = _data.Placed, Command = "/horde here" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Random place", Icon = "casino", Selected = !_data.Placed, Command = "/horde random" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Stop the games", Description = "Only the one you are in or watch, if any", Icon = "stop", Command = "/horde stop" } );
		ShowMenu( p, menu );
	}

	void Top( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Best survivors", Icon = "emoji_events", Color = Accent, Text = _data.Best.Count == 0 ? "No wave cleared yet." : "Most waves cleared in one game." };
		menu.Stats.Add( new PluginMenuStat { Label = "My best", Value = Best( p.SteamId ).ToString(), Icon = "military_tech", Color = "#ffd200" } );
		// plain loops: the script engine does not infer LINQ lambdas over KeyValuePair
		var left = new List<string>( _data.Best.Keys );
		for ( var rank = 1; rank <= 10 && left.Count > 0; rank++ )
		{
			var best = left[0];
			foreach ( var id in left ) if ( _data.Best[id] > _data.Best[best] ) best = id;
			left.Remove( best );
			menu.Buttons.Add( new PluginMenuButton { Label = $"{rank}. {(_data.Names.ContainsKey( best ) ? _data.Names[best] : "Unknown")}", Description = Waves( _data.Best[best] ),
				Icon = rank == 1 ? "emoji_events" : "military_tech", Color = rank == 1 ? "#ffd200" : "", Selected = best == p.SteamId } );
		}
		var m = MatchOf( p );
		foreach ( var reward in _config.Rewards )
			menu.Buttons.Add( new PluginMenuButton { Group = $"Rewards, once every {_config.RewardMinutes} minutes", Label = Pack( reward ), Item = reward.Item, Note = Waves( reward.Wave ), Selected = m != null && !m.Private && !m.Helped && m.In[p.SteamId].Cleared >= reward.Wave } );
		ShowMenu( p, menu );
	}

	/// <summary>They can buy now.</summary>
	bool ShopOpen( RustPlayer p, HordeMatch m ) => m != null && m.State == "break" && !p.IsDead;

	/// <summary>Outside a break, only to look at.</summary>
	void Shop( RustPlayer p )
	{
		var m = MatchOf( p );
		var open = ShopOpen( p, m );
		var points = m == null ? 0 : m.In[p.SteamId].Points;
		var menu = new PluginMenu { Title = "Horde shop", Icon = "storefront", Color = Accent, Grid = true, KeepOpen = true, Text = open ? $"Before wave {m.Wave + 1}." : "Opens between two waves, for those who play." };
		menu.Stats.Add( new PluginMenuStat { Label = "Points", Value = $"{points:#,0}", Icon = "bolt", Color = Accent } );
		for ( var i = 0; i < _config.Shop.Count; i++ )
		{
			var offer = _config.Shop[i];
			menu.Buttons.Add( new PluginMenuButton { Label = Pack( offer ), Item = offer.Item, Note = $"{offer.Price:#,0}", Disabled = !open || points < offer.Price, Command = $"/horde buy {i}" } );
		}
		if ( open && !m.In[p.SteamId].Ready ) menu.Buttons.Add( new PluginMenuButton { Label = "Ready for the next wave", Icon = "play_arrow", Bottom = true, Command = "/horde ready" } );
		ShowMenu( p, menu );
	}

	void Buy( RustPlayer p, string number )
	{
		int i = -1;
		if ( !int.TryParse( number, out i ) || i < 0 || i >= _config.Shop.Count ) return;
		var m = MatchOf( p );
		if ( !ShopOpen( p, m ) ) { Reply( p, "The shop opens at the end of the wave." ); return; }
		var f = m.In[p.SteamId];
		var offer = _config.Shop[i];
		if ( offer.Amount < 1 || f.Points < offer.Price ) return;
		f.Points -= offer.Price;
		var left = GiveLoaded( p, offer );
		if ( left > 0 )
		{
			f.Points += offer.Price * left / offer.Amount;
			Reply( p, "Your inventory is full." );
		}
		else Notify( p, new PluginNotice { Id = "buy", Title = offer.Item, Text = $"-{offer.Price:#,0} points", Icon = offer.Item, Color = Accent, Seconds = 3f, Sound = "plugin_coin" } );
		Shop( p );
	}

	/// <summary>A gun comes loaded. What did not fit.</summary>
	int GiveLoaded( RustPlayer p, HordeItem item )
	{
		var gun = ItemDatabase.Find( item.Item );
		if ( gun != null && gun.IsFirearm && !gun.IsBow && gun.ClipSize > 0 ) return p.Inventory.Give( gun, 1, gun.ClipSize );
		return Give( p, item.Item, item.Amount );
	}

	// ------------------------------------------------------------------ the game

	List<string> Places()
	{
		var list = PlaceNames;
		list.Add( OpenField );
		if ( _data.Field != Vector3.Zero ) list.Insert( 0, ServerField );
		return list;
	}

	/// <summary>The room and its field, until the last player leaves.</summary>
	bool Open( HordeMatch m )
	{
		_lastId++;
		m.Id = _lastId.ToString();
		m.Room = CreateRoom( $"Horde {m.Id}" );
		if ( m.Room == null ) return false;
		m.Room.SetSky( m.Sky );
		m.Room.SetGrass( false );
		m.Room.NoWear = true;
		m.Side = m.Room.AddTeam( "Horde", Accent );
		m.Place = PickPlace( m.Place, Places() );
		var center = FindPlace( m.Place );
		if ( m.Place == ServerField ) center = _data.Field;
		for ( var i = 0; i < 10 && center == null; i++ ) center = m.Room.FreeSpot( RustGameManager.FindSpawnPosition( Scene ), 250f );
		if ( center == null ) { m.Room.Close(); return false; }
		m.Center = center.Value;
		m.Field = m.Room.AddZone( "field", m.Center, _config.Radius, 150f );
		m.Field.Wall = Accent;
		m.Field.WallStyle = "grid";
		m.Field.WallDistance = 25f;
		m.Field.Solid = "both";
		m.Field.NoRadiation = true;
		m.Room.WatchFly = m.Field;
		m.Until = RealTime.Now + _config.FirstWaveSeconds;
		_matches.Add( m );
		return true;
	}

	/// <summary>The wall, the mobs, the bots and their bodies go with the room; who was watching goes back where they were.</summary>
	void Close( HordeMatch m )
	{
		_matches.Remove( m );
		m.Room.Close();
	}

	Vector3 Spot( HordeMatch m )
	{
		var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.4f );
		return (spot == null ? m.Center : spot.Value) + Vector3.Up * 10f;
	}

	/// <summary>In the field with a fresh kit: a new player, or one who fell in the last wave.</summary>
	void Enter( HordeMatch m, HordePlayer f )
	{
		f.Down = false;
		f.Outside = 0;
		m.Room.Unwatch( f.P );
		if ( f.P.IsDead ) { Respawn( f.P ); return; }   // fell less than 2 s ago, not watching yet; OnPlayerRespawned equips them
		Equip( f.P );
		f.P.Health = f.P.MaxHealth;
		f.P.Teleport( Spot( m ) );
	}

	void Equip( RustPlayer p )
	{
		p.Inventory.Clear();
		foreach ( var item in _config.Kit ) GiveLoaded( p, item );
		HoldSlot( p, 1 );
	}

	void StartWave( HordeMatch m )
	{
		m.Wave++;
		m.State = "wave";
		if ( m.Bots.Count > 0 ) m.Helped = true;
		m.Until = RealTime.Now + _config.WaveSeconds;
		var boss = m.Wave % 5 == 0;
		var fighters = m.In.Count + m.Bots.Count;
		// a third of the pack against one alone, two thirds against two
		var count = Math.Min( 80, (4 + m.Wave * 2) * Math.Min( 3, fighters ) / 3 + fighters * (1 + m.Wave / 2) );
		for ( var i = 0; i < count; i++ )
		{
			var name = "Horde Zombie";
			if ( m.Wave >= 3 && i % 3 == 1 ) name = "Horde Runner";
			if ( m.Wave >= 4 && i % 8 == 7 ) name = "Horde Brute";
			m.Coming.Add( name );
		}
		if ( boss )
		{
			m.BossHealth = 600f + fighters * 400f + m.Wave * 60f;
			m.Coming.Insert( 0, Boss );
		}
		foreach ( var f in m.In.Values )
		{
			f.Ready = false;
			CloseMenu( f.P );
			RemoveButton( f.P, "ready" );
		}
		m.Room.NotifyAll( new PluginNotice { Id = "wave", Style = "banner", Place = "top", Title = $"Wave {m.Wave}", Text = boss ? "A giant bear leads them" : $"{count} zombies", Icon = boss ? "pets" : "local_fire_department",
			Color = boss ? "#ff5040" : Accent, Seconds = 5f, Sound = boss ? "plugin_siren" : "plugin_horn" } );
	}

	/// <summary>The wave is dead, or its time is over: points, the fallen come back, the shop opens.</summary>
	void EndWave( HordeMatch m, bool cleared )
	{
		m.State = "break";
		m.Until = RealTime.Now + _config.BreakSeconds;
		m.Coming.Clear();
		Sweep( m );
		m.Room.NotifyAll( new PluginNotice { Id = "wave", Style = "banner", Place = "top", Title = cleared ? $"Wave {m.Wave} cleared" : "Time is up", Text = "The shop is open: /horde shop", Icon = "storefront", Color = Accent, Seconds = 6f, Sound = "plugin_level" } );
		foreach ( var f in new List<HordePlayer>( m.In.Values ) )
		{
			if ( cleared )
			{
				f.Points += 20 + m.Wave * 5;
				if ( !f.Down )
				{
					f.Cleared++;
					if ( !m.Private && !m.Helped && f.Cleared > Best( f.P.SteamId ) ) _data.Best[f.P.SteamId] = f.Cleared;
				}
			}
			if ( f.Down || f.P.IsDead ) Enter( m, f );
			SetButton( f.P, "ready", "Ready", "/horde ready", 4 );
			if ( cleared ) After( 0.5f, () => { if ( MatchOf( f.P ) == m && ShopOpen( f.P, m ) ) Shop( f.P ); } );   // who was dead has respawned; not with zombies still around
		}
		SaveData( _data );
		foreach ( var b in m.Bots.Values ) if ( Alive( b ) ) Arm( m, b.Body );
	}

	// ------------------------------------------------------------------ bots

	/// <summary>Between two waves: bots join or leave until there are enough fighters, and those who fell come back.</summary>
	void FillBots( HordeMatch m )
	{
		if ( m.Wave > 0 && !m.Helped ) return;   // played without them so far: one would take the players' rewards
		var left = _config.MaxBots;
		foreach ( var other in _matches ) if ( other != m ) left -= other.Bots.Count;
		var wanted = Math.Max( 0, Math.Min( left, Math.Min( m.Fill - m.In.Count, _names.Count ) ) );
		foreach ( var name in _names )
		{
			if ( m.Bots.Count > wanted && m.Bots.ContainsKey( name ) )
			{
				RemoveBot( m.Bots[name].Body );
				m.Bots.Remove( name );
			}
			else if ( m.Bots.Count < wanted && !m.Bots.ContainsKey( name ) ) m.Bots[name] = new HordeBot();
			if ( !m.Bots.ContainsKey( name ) || Alive( m.Bots[name] ) ) continue;
			DefineBot( new PluginBot { Name = name, Behavior = "fighter", Range = _config.Radius * 0.95f, Accuracy = _config.BotAccuracy, Team = "Horde", HuntsMobs = true } );
			var bot = m.Room.SpawnBot( name, Spot( m ), Game.Random.Float( 0f, 360f ) );
			m.Bots[name].Body = bot;
			if ( bot == null ) continue;
			bot.Home = m.Center;
			bot.Field = m.Field;
			m.Side.Add( bot );
			Arm( m, bot );
		}
	}

	/// <summary>In good health, with the gun a player has by that wave.</summary>
	void Arm( HordeMatch m, HostileBot bot )
	{
		var kit = new Dictionary<string, int>();
		kit[m.Wave >= 6 ? "M4" : m.Wave >= 3 ? "MP5A4" : "P250"] = 1;
		kit[m.Wave >= 6 ? "556 Ammo" : "9mm Ammo"] = 250;
		kit["Hatchet"] = 1;
		if ( m.Wave >= 3 ) kit["Kevlar Vest"] = 1;
		EquipBot( bot, kit );
		bot.Health = bot.MaxHealth;
	}

	HordeMatch MatchOf( HostileBot bot )
	{
		foreach ( var m in _matches ) if ( bot != null && bot.PluginName != null && m.Bots.ContainsKey( bot.PluginName ) && m.Bots[bot.PluginName].Body == bot ) return m;
		return null;
	}

	HostileBot BotOf( GameObject attacker )
	{
		if ( attacker == null || !attacker.IsValid() ) return null;
		return attacker.Components.GetInAncestorsOrSelf<HostileBot>();
	}

	/// <summary>Only the horde hurts them.</summary>
	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return null;
		return m.State != "over" && (info.Attacker == null || !info.Attacker.IsValid() || info.Attacker.Components.GetInAncestorsOrSelf<RustPlayer>() == null);
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( bot );
		if ( m == null ) return;
		bot.Inventory.Clear();   // no bag
		m.Bots[bot.PluginName].Body = null;
		m.Room.NotifyAll( new PluginNotice { Title = $"{bot.DisplayName} is down", Icon = "favorite", Color = "#ff5040", Seconds = 5f } );
		After( 0f, () => { if ( _matches.Contains( m ) ) CheckStanding( m ); } );
	}

	// ------------------------------------------------------------------ the clock

	/// <summary>Every second.</summary>
	void Tick()
	{
		_ticks++;
		foreach ( var m in _matches.ToList() )
		{
			var gone = false;
			foreach ( var f in new List<HordePlayer>( m.In.Values ) )
			{
				if ( m.Room.Has( f.P ) ) continue;   // else taken out of the room by something else
				TakeOut( f.P, m );
				gone = true;
			}
			if ( gone ) CheckStanding( m );
			if ( m.State != "over" && _matches.Contains( m ) ) Run( m );
		}
		foreach ( var p in Players.ToList() )
			if ( _shown.ContainsKey( p.SteamId ) && RoomOf( p ) == null ) HideCard( p );   // who stopped watching
	}

	void Run( HordeMatch m )
	{
		if ( m.State == "break" ) FillBots( m );
		if ( m.State == "break" && RealTime.Now >= m.Until ) StartWave( m );
		else if ( m.State == "wave" )
		{
			for ( var i = 0; i < 4 && m.Coming.Count > 0; i++ ) SpawnNext( m );
			if ( Left( m ) == 0 ) EndWave( m, true );
			else if ( RealTime.Now >= m.Until ) EndWave( m, false );
		}
		HoldMobs( m );
		ShowLast( m );
		KeepFewCorpses( m, 12 );
		foreach ( var f in m.In.Values )
		{
			// another plugin moved them: back to the game (3 s: a teleport takes a moment to show here)
			f.Outside = f.Down || f.P.IsDead || m.Field.Contains( f.P.WorldPosition ) ? 0 : f.Outside + 1;
			if ( f.Outside < 3 ) continue;
			f.Outside = 0;
			f.P.Teleport( Spot( m ) );
		}
		foreach ( var p in Audience( m ) ) ShowCard( m, p );
	}

	/// <summary>An even share of MaxAliveAll for each match: the first ones would leave nothing to the others.</summary>
	void SpawnNext( HordeMatch m )
	{
		if ( AliveIn( m ) >= Math.Min( _config.MaxAlive, Math.Max( 1, _config.MaxAliveAll / _matches.Count ) ) ) return;
		var all = 0;
		foreach ( var other in _matches ) all += AliveIn( other );
		if ( all >= _config.MaxAliveAll ) return;
		var spot = FarSpot( m );
		if ( spot == null ) return;
		var name = m.Coming[0];
		m.Coming.RemoveAt( 0 );
		if ( name == Boss ) Define( Boss, "Bear", m.BossHealth, 35f, 1.3f, 2.3f, "#7a4a3a" );   // just before: the bear of another match has another health
		var born = m.Room.SpawnMob( name, spot.Value + Vector3.Up * 10f );
		if ( born == null ) return;
		m.Mobs.Add( born );
		if ( name == Boss ) m.Boss = born;
	}

	/// <summary>Of a few free spots, the one furthest from the players.</summary>
	Vector3? FarSpot( HordeMatch m )
	{
		Vector3? best = null;
		var bestRoom = -1f;
		for ( var i = 0; i < 4; i++ )
		{
			var spot = m.Room.FreeSpot( m.Center, _config.Radius * 0.9f );
			if ( spot == null ) continue;
			var room = 100000f;
			foreach ( var body in Bodies( m ) ) room = Math.Min( room, body.WorldPosition.Distance( spot.Value ) );
			if ( room <= bestRoom ) continue;
			bestRoom = room;
			best = spot;
		}
		return best;
	}

	/// <summary>Whether a wall or the ground stands between a mob and who it is after.</summary>
	bool Walled( PluginRoom room, Vector3 mob, Vector3 prey ) =>
		RoomTrace.RunIn( Scene.Trace.Ray( mob + Vector3.Up * 45f, prey + Vector3.Up * 45f ).WithoutTags( "player", "trigger", "animal", "zombie", "ragdoll" ), room.Id ).Hit;

	/// <summary>A mob finds no way round a big building and walks up and down behind its wall for good: true when it came no closer to anybody for 8 s
	/// and the nearest is behind a wall.</summary>
	bool IsStuck( HordeMatch m, Animal mob, List<GameObject> standing )
	{
		if ( standing.Count == 0 ) return false;
		var id = mob.Id.ToString();
		var away = float.MaxValue;
		var near = mob.WorldPosition;
		foreach ( var body in standing )
		{
			var far = body.WorldPosition.Distance( mob.WorldPosition );
			if ( far >= away ) continue;
			away = far;
			near = body.WorldPosition;
		}
		if ( m.Closest.ContainsKey( id ) && away > m.Closest[id] - 2f * 39.37f )
		{
			if ( RealTime.Now - m.ClosestAt[id] < 8f || !Walled( m.Room, mob.WorldPosition, near ) ) return false;
			m.Closest.Remove( id );
			return true;
		}
		m.Closest[id] = away;
		m.ClosestAt[id] = RealTime.Now;
		return false;
	}

	/// <summary>No mob out of the field or stuck; one that lost track of the players is sent after the nearest.</summary>
	void HoldMobs( HordeMatch m )
	{
		var standing = Bodies( m );
		foreach ( var mob in m.Mobs )
		{
			if ( !Alive( mob ) ) continue;
			if ( !m.Field.Contains( mob.WorldPosition ) || IsStuck( m, mob, standing ) )
			{
				var spot = FarSpot( m );
				if ( spot != null ) mob.WorldPosition = spot.Value + Vector3.Up * 10f;
			}
			if ( _ticks % 5 != 0 || standing.Count == 0 ) continue;
			var near = standing[0];
			foreach ( var body in standing ) if ( body.WorldPosition.Distance( mob.WorldPosition ) < near.WorldPosition.Distance( mob.WorldPosition ) ) near = body;
			// a blow of 0 from them: the mob turns on them, unless it already hunts someone
			if ( near.WorldPosition.Distance( mob.WorldPosition ) > 400f ) mob.TakeDamage( new RustLegacy.DamageInfo( 0f, RustLegacy.DamageType.Melee, near, mob.WorldPosition ) );
		}
	}

	/// <summary>The last three of a wave are outlined through everything: nobody looks for them for a minute.</summary>
	void ShowLast( HordeMatch m )
	{
		var few = m.State == "wave" && m.Coming.Count == 0 && AliveIn( m ) <= 3;
		if ( !few && !m.Marked ) return;
		m.Marked = few;
		foreach ( var mob in m.Mobs )
		{
			if ( mob == null || !mob.IsValid ) continue;
			foreach ( var p in Audience( m ) )
			{
				if ( few && Alive( mob ) ) SetGlow( p, mob.Id.ToString(), mob.GameObject, new PluginGlow { Color = "#ff5040", Fill = 0.15f, ThroughWalls = true } );
				else RemoveGlow( p, mob.Id.ToString() );
			}
		}
	}

	/// <summary>A zombie's body stays 5 minutes: a long game would pile up hundreds.</summary>
	void KeepFewCorpses( HordeMatch m, int most )
	{
		var corpses = new List<PlayerCorpse>();
		foreach ( var corpse in Scene.GetAllComponents<PlayerCorpse>() ) if ( RoomOf( corpse.GameObject ) == m.Room ) corpses.Add( corpse );
		for ( var i = 0; i < corpses.Count - most; i++ ) corpses[i].GameObject.Destroy();
	}

	/// <summary>Takes the dead bears away.</summary>
	void Sweep( HordeMatch m )
	{
		for ( var i = m.Mobs.Count - 1; i >= 0; i-- )
		{
			if ( Alive( m.Mobs[i] ) ) continue;
			if ( m.Mobs[i] != null && m.Mobs[i].IsValid ) m.Mobs[i].GameObject.Destroy();
			m.Mobs.RemoveAt( i );
		}
	}

	/// <summary>The wave on the right and the bear's health on top, for a player or who came to watch.</summary>
	void ShowCard( HordeMatch m, RustPlayer p )
	{
		var title = m.State == "wave" ? $"Wave {m.Wave}" : $"Wave {m.Wave + 1} in";
		var rows = new List<string>();
		if ( m.State == "wave" ) rows.Add( $"Zombies left|{Left( m )}" );
		else if ( m.In.Count > 0 ) rows.Add( $"Ready (N)|{ReadyIn( m )} / {m.In.Count}" );
		if ( m.In.ContainsKey( p.SteamId ) ) rows.Add( $"Points|<color={Accent}>{m.In[p.SteamId].Points:#,0}</color>" );
		foreach ( var other in m.In.Values )
			if ( other.P != p && rows.Count < 9 ) rows.Add( $"{Short( other.P.DisplayName )}|{(other.Down ? "<color=#ff5040>down</color>" : $"{other.Kills} {(other.Kills == 1 ? "kill" : "kills")}")}" );
		foreach ( var name in m.Bots.Keys )
			if ( rows.Count < 9 ) rows.Add( $"{name}|{(!Alive( m.Bots[name] ) ? "<color=#ff5040>down</color>" : $"{m.Bots[name].Kills} {(m.Bots[name].Kills == 1 ? "kill" : "kills")}")}" );
		var percent = Alive( m.Boss ) ? Math.Max( 1, (int)(m.Boss.Health / m.BossHealth * 100f) ) : -1;
		var card = $"{m.Id} {percent} {title} {string.Join( ";", rows )}";
		if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == card ) return;
		_shown[p.SteamId] = card;
		SetHud( p, "card", new PluginHudBlock { X = 100, Y = 50, Look = "card", Color = Accent, Text = $"<b>{title}</b>" + "  {time}", Rows = rows, Countdown = Math.Max( 1f, m.Until - RealTime.Now ) } );
		if ( percent < 0 ) RemoveHud( p, "boss" );
		else SetHud( p, "boss", new PluginHudBlock { X = 50, Y = 9, Look = "card", Icon = "pets", IconSize = 24, Row = true, Color = "#ff5040", Text = $"<b>Giant bear</b>  {percent}%", Bar = percent / 100f, BarCss = "width: 320px" } );
	}

	void HideCard( RustPlayer p )
	{
		_shown.Remove( p.SteamId );
		RemoveHud( p, "card" );
		RemoveHud( p, "boss" );
	}

	/// <summary>A player or a bot fell, or is gone. The bots alone can still clear the wave: the fallen then come back.</summary>
	void CheckStanding( HordeMatch m )
	{
		if ( m.In.Count == 0 ) Close( m );
		else if ( m.State == "wave" && Bodies( m ).Count == 0 ) End( m, false );
	}

	void End( HordeMatch m, bool stopped )
	{
		m.State = "over";
		foreach ( var p in Audience( m ) )
		{
			var text = "";
			if ( m.In.ContainsKey( p.SteamId ) )
			{
				var f = m.In[p.SteamId];
				text = $"{Waves( f.Cleared )} cleared, {f.Kills} {(f.Kills == 1 ? "kill" : "kills")}. ";
				if ( !stopped && MatchIn( "party", p ) == null ) _last[p.SteamId] = m;   // an evening goes on with its own window
			}
			Notify( p, new PluginNotice { Id = "wave", Style = "banner", Place = "top", Title = stopped ? "An admin stopped the game" : $"The horde won at wave {m.Wave}", Text = text + "Back home in {time}", Icon = "emoji_events", Color = "#ff5040", Seconds = 7f, Sound = "plugin_lose" } );
		}
		if ( m.Wave >= 5 && !stopped && !m.Private && !m.Helped ) Broadcast( $"The <color={Accent}>horde</color> won at wave {m.Wave}." );
		var scores = new Dictionary<string, int>();
		foreach ( var f in m.In.Values ) scores[f.P.SteamId] = f.Cleared * 10000 + f.Kills;   // the waves first, then the kills
		if ( !stopped ) MatchOver( m.Id, scores );
		After( 7f, () => { if ( _matches.Contains( m ) ) Finish( m ); } );
	}

	void Finish( HordeMatch m )
	{
		foreach ( var f in new List<HordePlayer>( m.In.Values ) )
		{
			m.Room.Remove( f.P );
			TakeOut( f.P, m );
			Reward( m, f, false );
			if ( _last.ContainsKey( f.P.SteamId ) && _last[f.P.SteamId] == m ) Result( m, f );
		}
		Close( m );
	}

	/// <summary>At home, with the button to go again.</summary>
	void Result( HordeMatch m, HordePlayer f )
	{
		var counts = !m.Private && !m.Helped;
		var menu = new PluginMenu { Title = $"The horde won at wave {m.Wave}", Icon = "waves", Color = Accent, Text = counts ? "" : m.Helped ? "With bots, nothing counts for the best survivors." : "A private game does not count for the best survivors." };
		menu.Stats.Add( new PluginMenuStat { Label = "Waves cleared", Value = f.Cleared.ToString(), Icon = "waves", Color = Accent } );
		menu.Stats.Add( new PluginMenuStat { Label = "Kills", Value = f.Kills.ToString(), Icon = "my_location", Color = "#ff5040" } );
		menu.Stats.Add( new PluginMenuStat { Label = "My best", Value = Best( f.P.SteamId ).ToString(), Icon = "military_tech", Color = "#ffd200" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Play again", Icon = "restart_alt", Color = Accent, Bottom = true, Command = "/horde again" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Best survivors", Icon = "emoji_events", Bottom = true, Command = "/horde top" } );
		ShowMenu( f.P, menu );
	}

	/// <summary>Once they are out of the room, with their own things. <paramref name="gone"/>: they leave the server, the game keeps those
	/// for its save and a prize given now would be lost: it waits for their return.</summary>
	void Reward( HordeMatch m, HordePlayer f, bool gone )
	{
		var earned = false;
		foreach ( var reward in _config.Rewards ) if ( f.Cleared >= reward.Wave ) earned = true;
		if ( m.Private || m.Helped || !earned ) return;
		var id = f.P.SteamId;
		var wait = _data.Rewarded.ContainsKey( id ) ? _data.Rewarded[id] + _config.RewardMinutes * 60L - Now() : 0L;
		if ( wait > 0 ) { Reply( f.P, $"Your next horde rewards are {wait / 60 + 1} min away." ); return; }
		_data.Rewarded[id] = Now();
		_data.Owed[id] = new HordeOwed { Cleared = f.Cleared, Wipe = LastWipe() };
		SaveData( _data );
		if ( !gone ) PayOwed( f.P );
	}

	void PayOwed( RustPlayer p )
	{
		if ( p.IsDead || Playing( p ) != "" || !_data.Owed.ContainsKey( p.SteamId ) ) return;
		var owed = _data.Owed[p.SteamId];
		_data.Owed.Remove( p.SteamId );
		SaveData( _data );
		if ( owed.Wipe != LastWipe() ) return;
		var given = "";
		foreach ( var reward in _config.Rewards )
		{
			if ( owed.Cleared < reward.Wave ) continue;
			Pay( p, reward.Item, reward.Amount );
			given += (given == "" ? "" : ", ") + Pack( reward );
		}
		Notify( p, new PluginNotice { Title = $"{Waves( owed.Cleared )} cleared", Text = given, Icon = "emoji_events", Color = "#ffd200", Seconds = 8f, Sound = "plugin_win" } );
	}

	/// <summary>In their own inventory; what does not fit falls in a bag at their feet (SavedPosition: where they were just sent back
	/// to, their body gets there a moment later).</summary>
	void Pay( RustPlayer p, string item, int amount )
	{
		var left = Give( p, item, amount );
		if ( left > 0 ) Give( SpawnLootBag( WorldSave.SavedPosition( p ), "Your prize", "", 600f ), item, left );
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

	void Join( RustPlayer p, HordeMatch m )
	{
		var why = Refusal( p );
		if ( why != "" ) { Reply( p, why ); return; }
		if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); return; }   // the game keeps their things and gives them back
		CloseMenu( p );
		_data.Names[p.SteamId] = p.DisplayName;
		SaveData( _data );
		m.In[p.SteamId] = new HordePlayer { P = p };
		m.Side.Add( p );
		if ( m.State == "wave" )
		{
			m.In[p.SteamId].Down = true;
			p.Teleport( Spot( m ) );
			m.Room.Watch( p );
			Notify( p, new PluginNotice { Title = $"Wave {m.Wave} is on", Text = "You fight from the next one", Icon = "waves", Color = Accent, Seconds = 6f } );
			return;
		}
		Enter( m, m.In[p.SteamId] );
		SetButton( p, "ready", "Ready", "/horde ready", 4 );
		// once a minute at most: joining and leaving in a loop must not fill the chat
		if ( m.Private || m.In.Count > 1 || RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		var text = $"<b>{p.DisplayName}</b> faces the <color={Accent}>horde</color> in {MapCell( m.Center )}.";
		Broadcast( $"{text} <b>/horde join</b> to play." );
		foreach ( var other in Players )
			if ( !other.IsDead && Playing( other ) == "" && RoomOf( other ) == null ) Notify( other, new PluginNotice { Id = "invite", Title = "Horde", Text = text, Icon = "waves", Color = Accent, Seconds = 12f, Accept = $"/games join horde {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
	}

	/// <summary>No more part of the game: their HUD goes.</summary>
	void TakeOut( RustPlayer p, HordeMatch m )
	{
		m.In.Remove( p.SteamId );
		HideCard( p );
		CloseMenu( p );
		RemoveButton( p, "ready" );
		StartIfReady( m );
	}

	long LastWipe()
	{
		foreach ( var save in Scene.GetAllComponents<WorldSave>() ) return save.LastWipe;
		return 0;
	}

	/// <summary>They left the server from the game of an older version, which kept their things.</summary>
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

	public override void OnPlayerConnected( RustPlayer player )
	{
		GiveOld( player );
		PayOwed( player );
	}

	/// <summary>No /home or /tpa out of the game.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "horde" && !IsAdmin( player ) ? "Leave the game first: /horde leave" : null;

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		var f = m.In[player.SteamId];
		TakeOut( player, m );
		m.Room.Remove( player );
		Reward( m, f, true );
		CheckStanding( m );
	}

	/// <summary>Players do not hurt each other, only themselves with their grenades; nobody is hurt once it is over.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( victim );
		if ( m == null ) return null;
		if ( m.State == "over" || m.In[victim.SteamId].Down ) return false;
		if ( info.Attacker == null || !info.Attacker.IsValid() ) return null;
		if ( BotOf( info.Attacker ) != null ) return false;
		var attacker = info.Attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
		return attacker == null || attacker == victim ? null : false;
	}

	public override void OnAnimalKilled( string kind, string species, Vector3 position, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var bot = BotOf( info.Attacker );
		var m = bot != null ? MatchOf( bot ) : MatchOf( killer );
		if ( m == null || !species.StartsWith( "Horde " ) ) return;
		if ( bot != null ) m.Bots[bot.PluginName].Kills++;
		else
		{
			var f = m.In[killer.SteamId];
			f.Kills++;
			f.Points += species == Boss ? 200 : species == "Horde Brute" ? 30 : species == "Horde Runner" ? 12 : 8;
		}
		if ( species != Boss ) return;
		foreach ( var other in m.In.Values ) other.Points += 100;
		m.Room.NotifyAll( new PluginNotice { Id = "wave", Style = "banner", Place = "top", Title = "The giant bear is dead", Text = $"{(bot != null ? bot.DisplayName : killer.DisplayName)} finished it, +100 points each", Icon = "pets", Color = "#ffd200", Seconds = 5f, Sound = "plugin_win" } );
	}

	/// <summary>The game's sack of a dead zombie: free weapons.</summary>
	public override void OnLootBagSpawned( LootSack bag )
	{
		var contents = bag.GetComponent<ItemContainer>();
		if ( contents != null && contents.DisplayName != null && contents.DisplayName.StartsWith( "Horde " ) && contents.DisplayName.EndsWith( " Sack" ) ) bag.GameObject.Destroy();
	}

	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		// between two waves nobody is out: back at once
		if ( m.State != "wave" ) { After( 3f, () => { if ( MatchOf( player ) == m && player.IsDead && !m.In[player.SteamId].Down && m.State != "over" ) Respawn( player ); } ); return; }
		m.In[player.SteamId].Down = true;
		m.Room.Watch( player );
		foreach ( var p in Audience( m ) )
			Notify( p, new PluginNotice { Title = p == player ? "You are down" : $"{player.DisplayName} is down", Text = p == player ? "Back at the end of the wave" : "", Icon = "favorite", Color = "#ff5040", Seconds = 5f } );
		CheckStanding( m );
	}

	public override Vector3? OnPlayerRespawn( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return null;
		return Spot( m );
	}

	/// <summary>Who fell in a wave watches and does not respawn, but a wipe makes everyone do it: they are back in the game.</summary>
	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) { PayOwed( player ); return; }   // they were dead when they came back to the server
		m.In[player.SteamId].Down = false;
		Equip( player );
	}

	// the kit stays in the game
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
