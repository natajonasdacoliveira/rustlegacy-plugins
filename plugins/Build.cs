// Build: a world everybody builds in together, with endless pieces, flying, and nothing that kills or raids. It is erased once a week, on
// Monday at 5:00 UTC, and not before: it stays when the last player leaves, when the plugins restart and when the server does.
// /build takes them there (or /games, or /games play build from a sign): what they carry waits for them on the island.
// Their first foundation marks their base, a circle of 25 m. Only they build and remove there, and who they choose: a player, their team, their clan.
// N opens the window (pieces, objects, posters, my base, the other bases), J stops flying or starts again. The red hatchet removes what it hits.
// Limits keep the server light: pieces and objects per base, and for the whole world. Admins may change every base.
// Where, how big, how many, and the pictures of the posters: plugins/config/Build.json. The world itself: plugins/data/rooms/Build/world.json.
// Install: copy this file into the server's data folder, plugins/Build.cs.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class BuildPicture
{
	public string Name { get; set; } = "";
	/// <summary>As in Spray: an https picture of an allowed site, or a .png of the game.</summary>
	public string Image { get; set; } = "";
	/// <summary>Paint for a white picture; "#ffffff" leaves one as it is.</summary>
	public string Color { get; set; } = "#ffffff";
}

public class BuildConfig
{
	/// <summary>The middle of the world, on the map: Hacker Valley South, the widest flat ground of the island. Nobody has a base further than WorldMeters from it.</summary>
	public float X { get; set; } = 23800f;
	public float Y { get; set; } = 65100f;
	public float WorldMeters { get; set; } = 300f;
	/// <summary>How far from its middle a base goes.</summary>
	public float BaseMeters { get; set; } = 25f;
	/// <summary>Foundations, walls... in one base, then what stands in it: doors, boxes, fires.</summary>
	public int PiecesPerBase { get; set; } = 400;
	public int ObjectsPerBase { get; set; } = 60;
	public int PostersPerBase { get; set; } = 10;
	/// <summary>Pieces and objects of all the bases together: every player's machine shows them, and the host saves them every minute.</summary>
	public int Total { get; set; } = 6000;
	public int MaxPlayers { get; set; } = 40;
	/// <summary>The time of day there, 0 to 24. It does not move.</summary>
	public float Hour { get; set; } = 14f;
	public List<BuildPicture> Pictures { get; set; } = new List<BuildPicture>
	{
		new BuildPicture { Name = "M4", Image = "ui/side/m4_white.png", Color = "#ff5a4d" },
		new BuildPicture { Name = "Grenade", Image = "ui/side/f1_grenade_white.png", Color = "#9be15d" },
		new BuildPicture { Name = "C4", Image = "ui/side/explosive_charge_white.png", Color = "#ff9a3c" },
		new BuildPicture { Name = "Bow", Image = "ui/side/uber_hunting_bow_white.png", Color = "#66ccff" },
		new BuildPicture { Name = "Hatchet", Image = "ui/side/hatchet_white.png", Color = "#ffffff" },
		new BuildPicture { Name = "Rock", Image = "ui/side/rock_white.png", Color = "#ffcc00" },
	};
}

/// <summary>Someone's base: who may build there, and who liked it.</summary>
public class BuildPlot
{
	/// <summary>SteamID.</summary>
	public string Owner { get; set; } = "";
	public string Name { get; set; } = "";
	public Vector3 At { get; set; }
	/// <summary>SteamID → name, of who may build there too.</summary>
	public Dictionary<string, string> Friends { get; set; } = new Dictionary<string, string>();
	public bool Team { get; set; }
	public bool Clan { get; set; }
	/// <summary>SteamIDs.</summary>
	public List<string> Likes { get; set; } = new List<string>();
}

/// <summary>A picture on a wall: the game saves the walls of a room, not what hangs on them.</summary>
public class BuildPoster
{
	/// <summary>Owner of the base it is in.</summary>
	public string Base { get; set; } = "";
	public string Image { get; set; } = "";
	public string Color { get; set; } = "#ffffff";
	public float Width { get; set; } = 1f;
	public Vector3 Spot { get; set; }
	/// <summary>Out of the wall.</summary>
	public Vector3 Normal { get; set; }
	/// <summary>Degrees, on the ground: the top of the picture is away from who put it.</summary>
	public float Turn { get; set; }
}

public class BuildData
{
	/// <summary>The week these bases are from (WeekOf).</summary>
	public long Week { get; set; }
	/// <summary>By the SteamID of their owner.</summary>
	public Dictionary<string, BuildPlot> Plots { get; set; } = new Dictionary<string, BuildPlot>();
	public List<BuildPoster> Posters { get; set; } = new List<BuildPoster>();
	/// <summary>Who was in as the plugins stopped: they go back in if they are still there.</summary>
	public List<string> Inside { get; set; } = new List<string>();
}

/// <summary>Someone in the build world.</summary>
public class BuildGuest
{
	public RustPlayer P;
	/// <summary>What their screen says now.</summary>
	public string Hud = "";
	/// <summary>The piece they hit that holds others: a second hit removes it.</summary>
	public GameObject Sure;
	public float SureUntil;
}

public class Build : RustPlugin
{
	const string Accent = "#b98cff";
	const string Red = "#ff5a50";
	const float M = 39.37f;
	const string Room = "world";
	const string Tool = "build_remover";
	/// <summary>Meters between two bases, to walk around them.</summary>
	const float Gap = 6f;

	static readonly string[] Pieces = new string[] { "Foundation", "Pillar", "Wall", "Doorway", "Window", "Ceiling", "Stairs", "Ramp" };
	static readonly string[] Objects = new string[]
	{
		"Wooden Door", "Metal Door", "Metal Window Bars", "Wood Storage Box", "Large Wood Storage", "Small Stash", "Camp Fire", "Furnace", "Workbench", "Repair Bench",
		"Bed", "Sleeping Bag", "Christmas Lights", "Wood Barricade", "Spike Wall", "Large Spike Wall", "Wood Shelter", "Wood Gateway", "Wood Gate",
	};
	/// <summary>Minutes before everything is erased when those inside are told.</summary>
	static readonly int[] Warnings = new int[] { 60, 15, 5, 1 };

	public override string Description => "A shared world to build in, with endless pieces, erased every Monday";

	BuildConfig _config;
	BuildData _data;
	PluginRoom _room;
	bool _changed;
	/// <summary>By SteamID.</summary>
	readonly Dictionary<string, BuildGuest> _in = new Dictionary<string, BuildGuest>();
	/// <summary>Owner → what stands in their base, as last counted.</summary>
	readonly Dictionary<string, int> _pieces = new Dictionary<string, int>();
	readonly Dictionary<string, int> _objects = new Dictionary<string, int>();
	readonly Dictionary<BuildPoster, GameObject> _hung = new Dictionary<BuildPoster, GameObject>();
	/// <summary>Minutes of the last warning given this week.</summary>
	int _warned = 100;
	int _ticks;

	public override void OnLoaded()
	{
		_config = LoadConfig<BuildConfig>();
		_config.BaseMeters = Math.Clamp( _config.BaseMeters, 5f, 100f );
		_data = LoadData<BuildData>();
		DefineItem( new PluginItem { Id = Tool, Base = "Hatchet", Title = "Remover", Description = "Hit a piece or an object of your base: it is gone", Tint = Red, PaintModel = true, Stats = new Dictionary<string, float> { ["Range"] = 5f * M, ["FireRate"] = 0.6f } } );
		AddCommand( "build", OnCommand, "Build in a shared world, with endless pieces", false, "[leave]" );
		AddTile( new PluginTile { Label = "Build", Command = "/build", Icon = "foundation", Category = "Play", Description = "Build in a shared world, with endless pieces" } );
		ListGame( new PluginGameInfo
		{
			Title = "Build", Command = "build", Icon = "foundation", Color = Accent, PlayersCreate = false, MaxMatches = 1, MaxPlayers = _config.MaxPlayers,
			Description = "One big world where everybody builds, with endless pieces, flying. Your base waits for you until Monday, 5:00 UTC.",
		} );
		var inside = new List<string>( _data.Inside );
		_data.Inside.Clear();
		CheckWeek( Now() );
		if ( _room == null ) Open();
		BackIn( inside );
		Every( 1f, Tick );
	}

	public override void OnUnloaded()
	{
		// they are out when the game closes the room; the next one of this plugin takes them back
		foreach ( var id in _in.Keys.ToList() ) { _data.Inside.Add( id ); Out( _in[id].P ); }
		SaveData( _data );
	}

	public override string TileNote( RustPlayer player ) => _in.Count > 0 ? $"{_in.Count} building" : "";

	/// <summary>For the sign of a portal: CallPlugin( "Build", "left" ).</summary>
	public override string OnPluginCall( string method, string[] args ) => method == "left" ? $"Erased in {Span( LeftAt( Now() ) )}" : null;

	// ------------------------------------------------------------------ the week

	long Now() => DateTime.UtcNow.Ticks / 10_000_000;

	/// <summary>Day 0 of the calendar was a Monday: weeks change on Monday at 5:00 UTC, as the ranking of the mini-games lobby.</summary>
	public long WeekOf( long seconds ) => (seconds - 18000) / 604800;

	/// <summary>Seconds until everything is erased.</summary>
	public long LeftAt( long seconds ) => (WeekOf( seconds ) + 1) * 604800 + 18000 - seconds;

	public string Span( long seconds )
	{
		var minutes = (seconds + 59) / 60;
		if ( minutes >= 1440 ) return $"{minutes / 1440} d {minutes % 1440 / 60} h";
		return minutes >= 60 ? $"{minutes / 60} h {minutes % 60} min" : $"{minutes} min";
	}

	/// <summary>A new week: everything goes, and who is inside starts again. Before it, they are told.</summary>
	public void CheckWeek( long now )
	{
		if ( _data.Week != WeekOf( now ) )
		{
			var inside = _in.Keys.ToList();
			foreach ( var id in inside ) Leave( _in[id].P );
			_room = null;
			DeleteSavedRoom( Room );
			_data = new BuildData { Week = WeekOf( now ) };
			_changed = true;
			_pieces.Clear();
			_objects.Clear();
			_hung.Clear();
			_warned = 100;
			Puts( $"New week: the build world is empty again" );
			Open();
			foreach ( var id in inside )
				if ( FindPlayer( id ) != null ) Notify( FindPlayer( id ), new PluginNotice { Id = "week", Style = "banner", Place = "top", Title = "A new week", Text = "The build world is empty again: pick a good place", Icon = "foundation", Color = Accent, Seconds = 8f } );
			BackIn( inside );
			return;
		}
		var left = LeftAt( now );
		var due = 100;
		foreach ( var minutes in Warnings ) if ( left <= minutes * 60 ) due = minutes;
		if ( due >= _warned ) return;
		_warned = due;
		foreach ( var g in _in.Values ) Warn( g.P, left );
	}

	void Warn( RustPlayer p, long left ) => Notify( p, new PluginNotice { Id = "week", Style = "banner", Place = "top", Title = $"Everything is erased in {Span( left )}", Text = "Every Monday at 5:00 UTC. Take your screenshots", Icon = "timer", Color = Red, Seconds = 10f, Sound = "plugin_alarm" } );

	// ------------------------------------------------------------------ the world

	void Open()
	{
		_room = OpenSavedRoom( Room, "Build", keep: true );
		if ( _room == null ) return;
		_room.Building = true;
		_room.NoWear = true;
		_room.SetHour( _config.Hour, true );
		var all = _room.AddZone( "all", new Vector3( _config.X, _config.Y, 0f ), 3f * _config.WorldMeters, 3000f );
		all.NoRadiation = true;
		all.NoCold = true;
		// once the buildings know their pieces and a trace meets their walls
		After( 2f, () =>
		{
			foreach ( var plot in _data.Plots.Values.ToList() ) Count( plot );
			HangAgain();
		} );
	}

	void Tick()
	{
		CheckWeek( Now() );
		if ( _room == null || !_room.IsOpen ) return;
		_ticks++;
		if ( _ticks % 2 == 0 ) CountNext();
		foreach ( var id in _in.Keys.ToList() )
		{
			var g = _in[id];
			if ( g.P == null || !_room.Has( g.P ) ) { Out( g.P ); _in.Remove( id ); continue; }
			var p = g.P;
			if ( p.IsDead ) continue;
			p.Health = p.MaxHealth;
			p.Bleeding = p.Poison = p.Radiation = 0f;
			if ( p.Calories < RustPlayer.StartCalories ) p.Calories = RustPlayer.StartCalories;
			Hud( g );
		}
		foreach ( var poster in _data.Posters.ToList() )
			if ( _hung.ContainsKey( poster ) && !_hung[poster].IsValid() ) Forget( poster );   // gone with its wall
		if ( !_changed ) return;
		_changed = false;
		SaveData( _data );
	}

	bool IsIn( RustPlayer p ) => p != null && _in.ContainsKey( p.SteamId ) && _room != null && _room.Has( p );

	bool IsHere( GameObject thing ) => _room != null && RoomOf( thing ) == _room;

	/// <summary>Once they are back on the island: a player's own machine moves them, and where they stand now is where they will come out.</summary>
	void BackIn( List<string> ids )
	{
		if ( ids.Count == 0 ) return;
		After( 2f, () =>
		{
			foreach ( var id in ids ) if ( FindPlayer( id ) != null ) Enter( FindPlayer( id ) );
		} );
	}

	// ------------------------------------------------------------------ in and out (the Games window)

	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		if ( _room == null || !_room.IsOpen ) return list;
		list.Add( new PluginMatch { Id = "world", Mode = "Shared world", State = $"{Many( _data.Plots.Count, "base" )}, erased in {Span( LeftAt( Now() ) )}", Players = _in.Count, MaxPlayers = _config.MaxPlayers, Inside = IsIn( player ) } );
		return list;
	}

	public override void OnMatchCreate( RustPlayer player, Dictionary<string, string> options, bool isPrivate ) => Reply( player, "The build world is not open yet: try again in a moment." );
	public override void OnMatchJoin( RustPlayer player, PluginMatch match ) => Enter( player );
	public override void OnMatchLeave( RustPlayer player ) => Leave( player );

	void Enter( RustPlayer p )
	{
		if ( IsIn( p ) ) return;
		var why = CannotPlay( p );
		if ( why != "" ) { Reply( p, why ); return; }
		if ( _room == null || !_room.IsOpen ) { Reply( p, "The build world is not open yet: try again in a moment." ); return; }
		var mine = PlotOf( p.SteamId );
		var place = mine == null ? FreePlace() : null;
		if ( mine == null && place == null ) { Reply( p, "There is no room left for one more base: come back after Monday, 5:00 UTC." ); return; }
		if ( !_room.Add( p, true ) ) { Reply( p, "Not from here: get out of what you are in first." ); return; }
		_in[p.SteamId] = new BuildGuest { P = p };
		Equip( p );
		if ( mine != null )
		{
			mine.Name = p.DisplayName;
			_changed = true;
			Edge( mine );
			See( p, mine );
		}
		else p.Teleport( place.Value );
		SetButton( p, "menu", "Build", "/build menu", 4 );
		SetButton( p, "fly", "Fly or walk", "/build fly", 2 );
		Notify( p, new PluginNotice { Id = "hello", Title = mine != null ? "Your base is as you left it" : "Build what you want", Icon = "foundation", Color = Accent, Seconds = 14f,
			Text = (mine != null ? "" : "Your first foundation marks your base: 25 m around it are yours. ".Replace( "25", $"{_config.BaseMeters:0}" )) + "<b>N</b>: pieces and objects. <b>J</b>: fly or walk. Everything is erased on Monday at 5:00 UTC." } );
		if ( LeftAt( Now() ) < 3600 ) Warn( p, LeftAt( Now() ) );
	}

	void Equip( RustPlayer p )
	{
		for ( var i = 0; i < 5; i++ ) Hold( p, i, "Wood " + new string[] { "Foundation", "Pillar", "Wall", "Doorway", "Ceiling" }[i] );
		p.Inventory.SetSlot( PlayerInventory.BeltStart + 5, new ItemStack( ItemDatabase.Find( "Hatchet" ).ItemId, 1 ) { Variant = ItemVariants.Find( Tool ).VariantId } );
		HoldSlot( p, 1 );
		SetFly( p, true );
	}

	/// <summary>A full stack in a slot of their belt, from 0.</summary>
	void Hold( RustPlayer p, int slot, string item )
	{
		var def = ItemDatabase.Find( item );
		if ( def != null ) p.Inventory.SetSlot( PlayerInventory.BeltStart + slot, new ItemStack( def.ItemId, Math.Max( 1, def.MaxStack ) ) );
	}

	void Leave( RustPlayer p )
	{
		if ( !IsIn( p ) ) return;
		Out( p );
		_in.Remove( p.SteamId );
		_room.Remove( p );
		if ( PlotOf( p.SteamId ) != null ) Count( PlotOf( p.SteamId ) );
	}

	/// <summary>What is theirs only in here. The game gives their own things back.</summary>
	void Out( RustPlayer p )
	{
		if ( p == null ) return;
		if ( PlotOf( p.SteamId ) != null && _room != null && _room.IsOpen ) _room.RemoveZone( $"base {p.SteamId}" );
		SetFly( p, false );
		CloseMenu( p );
		RemoveHudText( p, "base" );
		RemoveButton( p, "menu" );
		RemoveButton( p, "fly" );
	}

	public override void OnPlayerDisconnected( RustPlayer player ) => _in.Remove( player.SteamId );

	/// <summary>Nobody dies here, but a /kill: they go on in front of their base.</summary>
	public override Vector3? OnPlayerRespawn( RustPlayer player ) => !IsIn( player ) ? null : PlotOf( player.SteamId ) != null ? ViewOf( PlotOf( player.SteamId ) ) : FreePlace();
	public override void OnPlayerRespawned( RustPlayer player )
	{
		if ( !IsIn( player ) ) return;
		player.Inventory.Clear();
		Equip( player );
	}

	// ------------------------------------------------------------------ whose ground it is

	BuildPlot PlotOf( string steamId ) => _data.Plots.ContainsKey( steamId ) ? _data.Plots[steamId] : null;

	float Flat( Vector3 a, Vector3 b )
	{
		var x = a.x - b.x;
		var y = a.y - b.y;
		return MathF.Sqrt( x * x + y * y ) / M;
	}

	/// <summary>The base this point is in; null: nobody's ground.</summary>
	public BuildPlot PlotAt( Vector3 at )
	{
		foreach ( var plot in _data.Plots.Values ) if ( Flat( plot.At, at ) <= _config.BaseMeters ) return plot;
		return null;
	}

	/// <summary>The base too close for a new one there, null: none.</summary>
	BuildPlot Neighbour( Vector3 at )
	{
		foreach ( var plot in _data.Plots.Values ) if ( Flat( plot.At, at ) < 2f * _config.BaseMeters + Gap ) return plot;
		return null;
	}

	Vector3 Middle() => new Vector3( _config.X, _config.Y, 0f );

	public bool MayEdit( RustPlayer p, BuildPlot plot )
	{
		if ( plot == null ) return IsAdmin( p );
		if ( plot.Owner == p.SteamId || plot.Friends.ContainsKey( p.SteamId ) || IsAdmin( p ) ) return true;
		if ( plot.Team && TeamOf( plot.Owner ).Contains( p.SteamId ) ) return true;
		return plot.Clan && CallPlugin( "Clans", "same", plot.Owner, p.SteamId ) == "yes";
	}

	/// <summary>Open ground for one more base, the nearest to the middle; null: the world is full. Rings of six more places each.</summary>
	Vector3? FreePlace()
	{
		var step = 2f * _config.BaseMeters + Gap;
		for ( var ring = 0; ring * step <= _config.WorldMeters; ring++ )
			for ( var i = 0; i < Math.Max( 1, ring * 6 ); i++ )
			{
				var turn = i * MathF.PI / 3f / Math.Max( 1, ring );
				var at = Middle() + new Vector3( MathF.Cos( turn ), MathF.Sin( turn ), 0f ) * ring * step * M;
				if ( Neighbour( at ) != null || Waits( at ) ) continue;
				var ground = _room.FreeSpot( at, 4f );
				if ( ground != null ) return ground;
			}
		return null;
	}

	/// <summary>Someone who has no base yet looks at this place.</summary>
	bool Waits( Vector3 at )
	{
		foreach ( var g in _in.Values ) if ( g.P != null && PlotOf( g.P.SteamId ) == null && Flat( g.P.WorldPosition, at ) < _config.BaseMeters ) return true;
		return false;
	}

	/// <summary>On its edge and above it.</summary>
	Vector3 ViewOf( BuildPlot plot ) => plot.At + new Vector3( -0.8f * _config.BaseMeters, 0f, 14f ) * M;

	void See( RustPlayer p, BuildPlot plot )
	{
		SetFly( p, true );
		p.Teleport( ViewOf( plot ) );
		SetLook( p, 0f, 25f );
	}

	/// <summary>Its owner sees where their ground ends.</summary>
	void Edge( BuildPlot plot )
	{
		var zone = _room.AddZone( $"base {plot.Owner}", plot.At, _config.BaseMeters, 60f );
		zone.Wall = Accent;
		zone.WallStyle = "grid";
		zone.WallDistance = 8f;
	}

	// ------------------------------------------------------------------ building

	/// <summary>Why this player cannot put that there, "": they can.</summary>
	public string Refusal( RustPlayer p, ItemDefinition item, Vector3 at )
	{
		if ( item.DeployableType == DeployableType.Explosive ) return "No explosives here";
		var plot = PlotAt( at );
		if ( plot == null )
		{
			if ( PlotOf( p.SteamId ) != null ) return $"Your base ends here: {_config.BaseMeters:0} m around its middle";
			if ( Flat( Middle(), at ) > _config.WorldMeters ) return "Too far from the others: the world ends here";
			var near = Neighbour( at );
			if ( near != null ) return $"Too close to {BaseOf( near )}: go {2f * _config.BaseMeters + Gap - Flat( near.At, at ) + 1f:0} m further";
		}
		else if ( !MayEdit( p, plot ) ) return $"This is {BaseOf( plot )}: only who they choose builds here";
		if ( Everything() >= _config.Total ) return "The build world is full: remove something, or wait for Monday";
		if ( plot == null ) return "";
		if ( item.StructureType != StructureType.None ) return PiecesOf( plot ) >= _config.PiecesPerBase ? $"This base is full: {_config.PiecesPerBase} pieces at most" : "";
		return ObjectsOf( plot ) >= _config.ObjectsPerBase ? $"This base is full: {_config.ObjectsPerBase} objects at most" : "";
	}

	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( !IsIn( player ) ) return null;
		var why = Refusal( player, item, position );
		if ( why == "" ) return true;
		Notify( player, why );
		return false;
	}

	public override void OnBuilt( RustPlayer player, GameObject placed )
	{
		if ( !IsIn( player ) ) return;
		var item = PlacedItem( placed );
		if ( item == null ) return;
		var plot = PlotAt( placed.WorldPosition );
		if ( plot == null )
		{
			plot = new BuildPlot { Owner = player.SteamId, Name = player.DisplayName, At = placed.WorldPosition };
			_data.Plots[plot.Owner] = plot;
			_changed = true;
			Edge( plot );
			Notify( player, new PluginNotice { Id = "hello", Title = "This is your base now", Text = $"{_config.BaseMeters:0} m around here are yours. <b>N</b>, then <b>My base</b>, to let friends build too", Icon = "home", Color = Accent, Seconds = 10f, Sound = "plugin_level" } );
		}
		var piece = item.StructureType != StructureType.None;
		if ( piece ) _pieces[plot.Owner] = PiecesOf( plot ) + 1;
		else _objects[plot.Owner] = ObjectsOf( plot ) + 1;
		Refill( player, item );
		var left = piece ? _config.PiecesPerBase - PiecesOf( plot ) : _config.ObjectsPerBase - ObjectsOf( plot );
		var all = _config.Total - Everything();
		if ( left == 50 || left == 10 ) Notify( player, $"{left} {(piece ? "pieces" : "objects")} left in this base" );
		else if ( all == 500 || all == 100 || all == 20 ) foreach ( var g in _in.Values ) Notify( g.P, $"The build world is almost full: {all} pieces left for everyone" );
	}

	/// <summary>The one just used comes back, in the same slot when it was the last.</summary>
	void Refill( RustPlayer p, ItemDefinition item )
	{
		var slot = p.Inventory.ActiveSlotIndex;
		if ( p.Inventory.ActiveBeltSlot >= 0 && p.Inventory.Get( slot ).IsEmpty ) p.Inventory.SetSlot( slot, new ItemStack( item.ItemId, 1 ) );
		else Give( p, item.DisplayTitle, 1 );
	}

	/// <summary>In their hand, in place of what they hold; what is in the belt already is only taken out.</summary>
	void Take( RustPlayer p, string item )
	{
		var def = ItemDatabase.Find( item );
		if ( def == null ) return;
		var slot = -1;
		for ( var i = 0; i < PlayerInventory.BeltSlots; i++ ) if ( p.Inventory.Get( PlayerInventory.BeltStart + i ).ItemId == def.ItemId ) slot = i;
		if ( slot < 0 )
		{
			slot = p.Inventory.ActiveBeltSlot;
			if ( slot < 0 || p.Inventory.Get( PlayerInventory.BeltStart + slot ).Variant != 0 ) slot = 0;   // not the remover
			Hold( p, slot, item );
		}
		HoldSlot( p, slot + 1 );
	}

	/// <summary>Nothing breaks here. The remover does it, and what it holds up asks for a second hit.</summary>
	public override bool? CanDamageBuilding( GameObject target, RustLegacy.DamageInfo info )
	{
		if ( !IsHere( target ) ) return null;
		var p = info.Type == RustLegacy.DamageType.Melee && info.Attacker != null ? info.Attacker.Components.GetInAncestorsOrSelf<RustPlayer>() : null;
		var at = info.Position;
		if ( p != null && IsIn( p ) ) After( 0f, () => Hit( p, target, at ) );
		return false;
	}

	void Hit( RustPlayer p, GameObject target, Vector3 at )
	{
		if ( !IsIn( p ) || target == null || !target.IsValid() ) return;
		var plot = PlotAt( target.WorldPosition );
		if ( !MayEdit( p, plot ) ) { Notify( p, plot == null ? "This is nobody's" : $"This is {BaseOf( plot )}" ); return; }
		foreach ( var poster in _data.Posters )
			if ( _hung.ContainsKey( poster ) && poster.Spot.Distance( at ) < poster.Width * 0.5f * M + 8f ) { RemoveProp( _hung[poster] ); Forget( poster ); return; }
		var g = _in[p.SteamId];
		var piece = target.Components.Get<StructurePiece>();
		var held = piece != null ? piece.Supported().Item1.Count + piece.Supported().Item2.Count : 0;
		if ( held > 0 && (g.Sure != target || RealTime.Now > g.SureUntil) )
		{
			g.Sure = target;
			g.SureUntil = RealTime.Now + 5f;
			Notify( p, $"It holds {Many( held, "other" )}: hit it again to remove them all" );
			return;
		}
		Demolish( target );
		if ( plot != null ) After( 0.1f, () => Count( plot ) );
	}

	/// <summary>What was in a box that is removed: there is nothing to keep here.</summary>
	public override void OnLootBagSpawned( LootSack bag )
	{
		if ( IsHere( bag.GameObject ) ) After( 0f, () => { if ( bag != null && bag.GameObject.IsValid() ) bag.GameObject.Destroy(); } );
	}

	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info ) => IsIn( victim ) ? false : null;
	public override bool? CanDropDeathBag( RustPlayer player ) => IsIn( player ) ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => IsIn( player ) ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => IsIn( player ) ? false : null;
	public override bool? CanUseDoor( RustPlayer player, GameObject door ) => IsIn( player ) && MayEdit( player, PlotAt( door.WorldPosition ) ) ? true : null;

	/// <summary>Boxes, and the game's Pick up, which asks the same.</summary>
	public override bool? CanLoot( RustPlayer player, GameObject container )
	{
		if ( !IsIn( player ) ) return null;
		var plot = PlotAt( container.WorldPosition );
		if ( MayEdit( player, plot ) ) return null;
		if ( plot != null ) Notify( player, $"This is {BaseOf( plot )}" );
		return false;
	}

	/// <summary>As in the mini-games. A backpack or a shop would take endless things out of here, Spray asks nobody whose wall it is.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		command != "build" && IsIn( player ) && !IsAdmin( player ) ? "Leave the build world first: /build leave" : null;

	// ------------------------------------------------------------------ how much there is

	int PiecesOf( BuildPlot plot ) => _pieces.ContainsKey( plot.Owner ) ? _pieces[plot.Owner] : 0;
	int ObjectsOf( BuildPlot plot ) => _objects.ContainsKey( plot.Owner ) ? _objects[plot.Owner] : 0;

	public int Everything()
	{
		var all = 0;
		foreach ( var plot in _data.Plots.Values ) all += PiecesOf( plot ) + ObjectsOf( plot );
		return all;
	}

	void Count( BuildPlot plot )
	{
		if ( _room == null || !_room.IsOpen ) return;   // with no room open, Rooms.All is the island
		var pieces = 0;
		var objects = 0;
		// a building starts in a base and never leaves it: its own place tells for all its pieces
		foreach ( var master in Rooms.All<StructureMaster>( Scene, _room.Id ) ) if ( Flat( plot.At, master.WorldPosition ) <= _config.BaseMeters ) pieces += master.Pieces.Count;
		foreach ( var thing in Rooms.All<DeployableObject>( Scene, _room.Id ) )
		{
			if ( Flat( plot.At, thing.WorldPosition ) > _config.BaseMeters ) continue;
			objects++;
			// endless wood too: a fire that burns stays lit
			var fire = thing.Components.Get<FireContainer>();
			if ( fire == null || fire.IsFurnace ) continue;
			var box = thing.Components.Get<ItemContainer>();
			if ( box != null && box.Get( FireContainer.FuelSlot ).Amount < 5 ) box.SetSlot( FireContainer.FuelSlot, new ItemStack( ItemDatabase.Find( "Wood" ).ItemId, 250 ) );
		}
		_pieces[plot.Owner] = pieces;
		_objects[plot.Owner] = objects;
		if ( pieces + objects > 0 || _in.ContainsKey( plot.Owner ) ) return;
		// nothing left and nobody there: someone else can have the place
		_data.Plots.Remove( plot.Owner );
		_changed = true;
	}

	/// <summary>The base where one of those inside is, each in turn: the game's own Pick up and Remove tell no plugin.</summary>
	void CountNext()
	{
		if ( _in.Count == 0 ) return;
		var g = _in.Values.ToList()[_ticks / 2 % _in.Count];
		var plot = g.P != null ? PlotAt( g.P.WorldPosition ) : null;
		if ( plot != null ) Count( plot );
	}

	string Many( int count, string what ) => $"{count} {what}{(count == 1 ? "" : "s")}";
	string BaseOf( BuildPlot plot ) => $"the base of {RichChat.Strip( plot.Name )}";

	void Hud( BuildGuest g )
	{
		var mine = PlotOf( g.P.SteamId );
		var plot = PlotAt( g.P.WorldPosition );
		var text = "";
		var full = 0f;
		if ( plot != null )
		{
			text = $"<b>{(plot == mine ? "Your base" : RichChat.Strip( plot.Name ))}</b>  {PiecesOf( plot )} / {_config.PiecesPerBase} pieces, {ObjectsOf( plot )} / {_config.ObjectsPerBase} objects";
			full = Math.Max( PiecesOf( plot ) / (float)_config.PiecesPerBase, ObjectsOf( plot ) / (float)_config.ObjectsPerBase );
		}
		else if ( mine != null ) text = $"<b>Your base</b>  {Flat( mine.At, g.P.WorldPosition ):0} m away";
		else
		{
			var near = Neighbour( g.P.WorldPosition );
			text = near != null ? $"Too close to {BaseOf( near )}" : "<b>Free ground</b>  your first foundation makes it yours";
		}
		text += $"\nErased in {Span( LeftAt( Now() ) )}  ·  N: pieces and bases  ·  J: fly";
		if ( text == g.Hud ) return;
		g.Hud = text;
		if ( plot != null ) SetHudBar( g.P, "base", text, full, full > 0.9f ? "#ff9a3c" : Accent );
		else SetHudText( g.P, "base", text );
	}

	// ------------------------------------------------------------------ posters

	void HangAgain()
	{
		foreach ( var poster in _data.Posters.ToList() )
		{
			if ( _hung.ContainsKey( poster ) || _room == null ) continue;
			var wall = RoomTrace.RunIn( Scene.Trace.Ray( poster.Spot + poster.Normal * 4f, poster.Spot - poster.Normal * 4f ).WithoutTags( "player", "trigger" ), _room.Id );
			var hung = wall.Hit && wall.GameObject != null ? Hang( poster, Carrier( wall.GameObject ) ) : null;
			if ( hung != null ) _hung[poster] = hung;
			else Forget( poster );
		}
	}

	/// <summary>What a poster goes away with, as Aim's Target.</summary>
	GameObject Carrier( GameObject hit )
	{
		var thing = hit.Components.GetInAncestorsOrSelf<DeployableObject>();
		if ( thing != null ) return thing.GameObject;
		var piece = hit.Components.GetInAncestorsOrSelf<StructurePiece>();
		return piece != null ? piece.GameObject : hit;
	}

	GameObject Hang( BuildPoster poster, GameObject on, RustPlayer by = null ) =>
		_room.SpawnPoster( new PluginPoster { Image = poster.Image, Color = poster.Color, Width = poster.Width, Turn = poster.Turn }, poster.Spot, poster.Normal, on, by );

	void Forget( BuildPoster poster )
	{
		_hung.Remove( poster );
		_data.Posters.Remove( poster );
		_changed = true;
	}

	void Poster( RustPlayer p, BuildPicture picture, float width )
	{
		var aim = Aim( p, 8f );
		if ( aim == null || aim.Kind == "player" ) { Notify( p, "Look at a wall or the ground, closer" ); return; }
		var plot = PlotAt( aim.Point );
		if ( plot == null || !MayEdit( p, plot ) ) { Notify( p, "Only in your base, or where you may build" ); return; }
		var there = 0;
		foreach ( var old in _data.Posters ) if ( old.Base == plot.Owner ) there++;
		if ( there >= _config.PostersPerBase ) { Notify( p, $"This base has its {_config.PostersPerBase} posters: hit one with the remover first" ); return; }
		var poster = new BuildPoster { Base = plot.Owner, Image = picture.Image, Color = picture.Color, Width = width, Spot = aim.Point, Normal = aim.Normal };
		var hung = Hang( poster, aim.Target, p );
		if ( hung == null ) { Reply( p, $"The picture \"{picture.Name}\" does not work: tell an admin." ); return; }
		// on the ground the picture is turned for who puts it, who may be gone when it is put back
		if ( MathF.Abs( aim.Normal.z ) >= 0.9f ) poster.Turn = (Rotation.LookAt( -aim.Normal, Vector3.Forward ).Inverse * hung.WorldRotation).Angles().roll;
		_data.Posters.Add( poster );
		_hung[poster] = hung;
		_changed = true;
	}

	// ------------------------------------------------------------------ the window

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( !IsIn( p ) ) { PlayGame( p ); return; }
		var what = cmd.Arg( 0 );
		var rest = "";
		for ( var i = 1; i < cmd.Args.Length; i++ ) rest += (i > 1 ? " " : "") + cmd.Args[i];
		var mine = PlotOf( p.SteamId );
		if ( what == "leave" ) { Leave( p ); return; }
		if ( what == "fly" ) { SetFly( p, !p.IsFlying ); return; }
		if ( what == "take" ) { if ( CanTake( rest ) ) Take( p, rest ); return; }
		if ( what == "poster" )
		{
			int number = 0;
			if ( int.TryParse( cmd.Arg( 2 ), out number ) && number >= 1 && number <= _config.Pictures.Count ) Poster( p, _config.Pictures[number - 1], cmd.Arg( 1 ) == "Large" ? 2.5f : cmd.Arg( 1 ) == "Small" ? 0.7f : 1.4f );
			return;
		}
		if ( what == "visit" && PlotOf( rest ) != null ) { See( p, PlotOf( rest ) ); return; }
		if ( what == "like" && PlotOf( rest ) != null ) { Like( p, PlotOf( rest ) ); Window( p, "bases" ); return; }
		if ( what == "erase" || what == "erase!" ) { Erase( p, rest == "" ? mine : IsAdmin( p ) ? PlotOf( rest ) : null, what == "erase!" ); return; }
		if ( mine != null && (what == "team" || what == "clan" || what == "share" || what == "unshare") )
		{
			if ( what == "team" ) mine.Team = !mine.Team;
			if ( what == "clan" ) mine.Clan = !mine.Clan;
			if ( what == "unshare" ) mine.Friends.Remove( rest );
			if ( what == "share" ) Share( p, mine, rest );
			_changed = true;
			Window( p, "mine" );
			return;
		}
		Window( p, what == "menu" && rest != "" ? rest : "pieces" );
	}

	bool CanTake( string item )
	{
		foreach ( var thing in Objects ) if ( thing == item ) return true;
		foreach ( var piece in Pieces ) if ( item == "Wood " + piece || item == "Metal " + piece ) return true;
		return false;
	}

	void Share( RustPlayer p, BuildPlot mine, string name )
	{
		var friend = FindPlayer( name );
		if ( friend == null || friend == p ) { Reply( p, "No such player here." ); return; }
		mine.Friends[friend.SteamId] = friend.DisplayName;
		Notify( friend, new PluginNotice { Id = "share", Title = $"You may build in {BaseOf( mine )}", Text = "N, then Bases, to go there", Icon = "handyman", Color = Accent, Seconds = 8f } );
	}

	void Like( RustPlayer p, BuildPlot plot )
	{
		if ( plot.Owner == p.SteamId ) return;
		if ( !plot.Likes.Remove( p.SteamId ) ) plot.Likes.Add( p.SteamId );
		_changed = true;
	}

	/// <summary>The whole base goes, and its place with it: how to start somewhere else.</summary>
	void Erase( RustPlayer p, BuildPlot plot, bool sure )
	{
		if ( plot == null ) return;
		if ( !sure )
		{
			var ask = new PluginMenu { Title = "Build", Icon = "foundation", Color = Accent, Text = $"{(plot.Owner == p.SteamId ? "Your base" : BaseOf( plot ))}: {Many( PiecesOf( plot ), "piece" )} and {Many( ObjectsOf( plot ), "object" )} will be gone for good." };
			ask.Buttons.Add( new PluginMenuButton { Label = "Back", Icon = "undo", Command = "/build menu mine" } );
			ask.Buttons.Add( new PluginMenuButton { Label = "Erase it all", Icon = "delete", Color = Red, Command = plot.Owner == p.SteamId ? "/build erase!" : $"/build erase! {plot.Owner}" } );
			ShowMenu( p, ask );
			return;
		}
		foreach ( var master in Rooms.All<StructureMaster>( Scene, _room.Id ).ToList() ) if ( IsHere( master.GameObject ) && Flat( plot.At, master.WorldPosition ) <= _config.BaseMeters ) master.GameObject.Destroy();
		foreach ( var thing in Rooms.All<DeployableObject>( Scene, _room.Id ).ToList() ) if ( IsHere( thing.GameObject ) && Flat( plot.At, thing.WorldPosition ) <= _config.BaseMeters ) thing.Remove( false );
		for ( var i = _data.Posters.Count - 1; i >= 0; i-- )
		{
			var poster = _data.Posters[i];
			if ( poster.Base != plot.Owner ) continue;
			if ( _hung.ContainsKey( poster ) ) RemoveProp( _hung[poster] );
			Forget( poster );
		}
		_room.RemoveZone( $"base {plot.Owner}" );
		_data.Plots.Remove( plot.Owner );
		_pieces.Remove( plot.Owner );
		_objects.Remove( plot.Owner );
		_changed = true;
		Puts( $"{p.DisplayName} ({p.SteamId}) erased {BaseOf( plot )} ({plot.Owner})" );
		Notify( p, "Erased. The next foundation makes a new base" );
	}

	PluginMenuButton Tab( string label, string icon, string tab, string now ) => new PluginMenuButton { Label = label, Icon = icon, Command = $"/build menu {tab}", Selected = tab == now };
	PluginMenuButton Item( string group, string title ) => new PluginMenuButton { Group = group, Label = title, Item = title, Command = $"/build take {title}" };

	void Window( RustPlayer p, string tab )
	{
		var mine = PlotOf( p.SteamId );
		var menu = new PluginMenu { Title = "Build", Icon = "foundation", Color = Accent, Wide = true };
		menu.Tabs.Add( Tab( "Pieces", "foundation", "pieces", tab ) );
		menu.Tabs.Add( Tab( "Objects", "chair", "objects", tab ) );
		menu.Tabs.Add( Tab( "Posters", "image", "posters", tab ) );
		menu.Tabs.Add( Tab( "My base", "home", "mine", tab ) );
		menu.Tabs.Add( Tab( "Bases", "location_city", "bases", tab ) );
		menu.Footer = $"Erased on Monday at 5:00 UTC, in {Span( LeftAt( Now() ) )}.  {Everything()} / {_config.Total} pieces and objects in the world.";
		if ( tab == "objects" )
		{
			menu.Grid = true;
			menu.Text = "Click one: it goes in your hand. It never runs out.";
			foreach ( var thing in Objects ) menu.Buttons.Add( Item( "", thing ) );
		}
		else if ( tab == "posters" )
		{
			menu.Grid = true;
			menu.Text = "Look at a wall of your base, or at the ground, then pick a picture.";
			menu.Fields.Add( new PluginMenuField { Id = "size", Label = "Size", Type = "choice", Value = "Medium", Options = new List<string> { "Small", "Medium", "Large" } } );
			for ( var i = 0; i < _config.Pictures.Count; i++ ) menu.Buttons.Add( new PluginMenuButton { Label = _config.Pictures[i].Name, Icon = _config.Pictures[i].Image, Color = _config.Pictures[i].Color, Command = $"/build poster {{size}} {i + 1}" } );
		}
		else if ( tab == "mine" ) MinePage( p, mine, menu );
		else if ( tab == "bases" ) BasesPage( p, menu );
		else
		{
			menu.Grid = true;
			menu.Text = "Click one: it goes in your hand. It never runs out.";
			foreach ( var piece in Pieces ) menu.Buttons.Add( Item( "Wood", "Wood " + piece ) );
			foreach ( var piece in Pieces ) menu.Buttons.Add( Item( "Metal", "Metal " + piece ) );
		}
		if ( mine != null ) menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = "Go to my base", Icon = "home", Command = $"/build visit {p.SteamId}" } );
		menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = "Leave", Icon = "logout", Command = "/build leave" } );
		ShowMenu( p, menu );
	}

	void MinePage( RustPlayer p, BuildPlot mine, PluginMenu menu )
	{
		if ( mine == null ) { menu.Text = "You have no base yet: put a foundation on free ground, it marks the middle of yours."; return; }
		menu.Stats.Add( new PluginMenuStat { Label = "Pieces", Value = $"{PiecesOf( mine )} / {_config.PiecesPerBase}", Icon = "foundation", Color = Accent } );
		menu.Stats.Add( new PluginMenuStat { Label = "Objects", Value = $"{ObjectsOf( mine )} / {_config.ObjectsPerBase}", Icon = "chair", Color = Accent } );
		menu.Stats.Add( new PluginMenuStat { Label = "Likes", Value = $"{mine.Likes.Count}", Icon = "favorite", Color = Red } );
		menu.Text = "Who else may build and remove here:";
		menu.Buttons.Add( new PluginMenuButton { Group = "Groups", Label = "My team", Icon = "group", Note = mine.Team ? "Yes" : "No", Selected = mine.Team, Command = "/build team" } );
		if ( HasPlugin( "Clans" ) ) menu.Buttons.Add( new PluginMenuButton { Group = "Groups", Label = "My clan", Icon = "shield", Note = mine.Clan ? "Yes" : "No", Selected = mine.Clan, Command = "/build clan" } );
		foreach ( var id in mine.Friends.Keys ) menu.Buttons.Add( new PluginMenuButton { Group = "Friends", Label = RichChat.Strip( mine.Friends[id] ), Icon = "person", Selected = true, Note = "Click to remove", Command = $"/build unshare {id}" } );
		foreach ( var other in Players ) if ( other != p && !mine.Friends.ContainsKey( other.SteamId ) ) menu.Buttons.Add( new PluginMenuButton { Group = "Let a player build here", Label = RichChat.Strip( other.DisplayName ), Icon = "person_add", Command = $"/build share {other.SteamId}" } );
		menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = "Erase my base", Icon = "delete", Color = Red, Command = "/build erase" } );
	}

	void BasesPage( RustPlayer p, PluginMenu menu )
	{
		// plain loops: sorting with LINQ lambdas is fragile in the script engine
		var sorted = new List<BuildPlot>();
		foreach ( var plot in _data.Plots.Values )
		{
			var i = 0;
			while ( i < sorted.Count && (sorted[i].Likes.Count > plot.Likes.Count || (sorted[i].Likes.Count == plot.Likes.Count && PiecesOf( sorted[i] ) >= PiecesOf( plot ))) ) i++;
			sorted.Insert( i, plot );
		}
		menu.Text = sorted.Count == 0 ? "No base yet this week: yours can be the first." : "Click a base to fly there. The most liked come first.";
		menu.Search = sorted.Count > 8;
		foreach ( var plot in sorted )
		{
			var own = plot.Owner == p.SteamId;
			var liked = plot.Likes.Contains( p.SteamId );
			menu.Buttons.Add( new PluginMenuButton
			{
				Label = own ? "Your base" : RichChat.Strip( plot.Name ), Icon = "home", Description = Many( PiecesOf( plot ), "piece" ) + (!own && MayEdit( p, plot ) ? ", you may build there" : ""), Note = Many( plot.Likes.Count, "like" ),
				Command = $"/build visit {plot.Owner}", Side = own ? "" : liked ? "Liked" : "Like", SideCommand = own ? "" : $"/build like {plot.Owner}",
			} );
		}
		var here = PlotAt( p.WorldPosition );
		if ( here != null && here.Owner != p.SteamId && IsAdmin( p ) ) menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = $"Erase {BaseOf( here )}", Icon = "delete", Color = Red, Command = $"/build erase {here.Owner}" } );
	}
}
