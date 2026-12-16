// Dungeon: every 60 to 90 minutes a door opens alone in a field, for 15 minutes, announced and on everyone's map. E on it takes you to a
// place of your own, with whoever presses E in the next 20 seconds: three waves of mobs, then the Warden. At the end a chest holds a share
// for each survivor, and everyone is back at the door.
// You come with your own things. Dying inside drops nothing: you wake up at the door with everything you had, hurt and without reward.
// Leaving the server, a reload of the plugins or a crash bring you back to the door the same way; a share already won waits for you.
// Groups do not meet: each is in its own room (PluginRoom). One reward per player and per portal.
// Admins: /dungeon open opens a portal now, /dungeon here near you, /dungeon stop closes it and empties the dungeons.
// Install: copy this file into the server's data folder, plugins/Dungeon.cs. Settings: plugins/config/Dungeon.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class DungeonReward
{
	public string Item { get; set; } = "";
	public int Min { get; set; } = 1;
	public int Max { get; set; } = 1;
	/// <summary>0 to 1, drawn for each player.</summary>
	public float Chance { get; set; } = 1f;
}

public class DungeonConfig
{
	/// <summary>Minutes between two portals, drawn between these; MinMinutes 0: only with /dungeon open.</summary>
	public float MinMinutes { get; set; } = 60f;
	public float MaxMinutes { get; set; } = 90f;
	/// <summary>Players online for one to open by itself.</summary>
	public int MinPlayers { get; set; } = 1;
	/// <summary>Minutes a portal stays open. Who is inside when it closes goes on.</summary>
	public float StayMinutes { get; set; } = 15f;
	/// <summary>How far from any building or placed object it opens, in meters.</summary>
	public float FromBuildings { get; set; } = 60f;
	/// <summary>Seconds the first one inside waits for the others.</summary>
	public float GatherSeconds { get; set; } = 20f;
	/// <summary>Players in one group, and groups at the same time.</summary>
	public int MaxPlayers { get; set; } = 6;
	public int MaxGroups { get; set; } = 3;
	/// <summary>Minutes to kill the Warden; after that everyone is sent out.</summary>
	public float RunMinutes { get; set; } = 12f;
	/// <summary>Meters from the middle to the wall.</summary>
	public float Radius { get; set; } = 40f;
	/// <summary>Mobs of the first wave for one player, and more for each other player and each next wave.</summary>
	public int Mobs { get; set; } = 5;
	public int MobsPerPlayer { get; set; } = 5;
	public int MobsPerWave { get; set; } = 3;
	/// <summary>Mobs alive at once in one dungeon; the rest of the wave waits.</summary>
	public int MaxAlive { get; set; } = 16;
	public float BossHealth { get; set; } = 1500f;
	public float BossHealthPerPlayer { get; set; } = 900f;
	/// <summary>Drawn for each survivor. Item names as in the admin menu.</summary>
	public List<DungeonReward> Rewards { get; set; } = new List<DungeonReward>
	{
		new DungeonReward { Item = "Low Quality Metal", Min = 20, Max = 40 }, new DungeonReward { Item = "Gunpowder", Min = 60, Max = 120 },
		new DungeonReward { Item = "556 Ammo", Min = 40, Max = 80, Chance = 0.6f }, new DungeonReward { Item = "Large Medkit", Min = 2, Max = 3, Chance = 0.6f },
		new DungeonReward { Item = "M4", Chance = 0.25f }, new DungeonReward { Item = "Kevlar Vest", Chance = 0.25f },
		new DungeonReward { Item = "Explosive Charge", Chance = 0.2f }, new DungeonReward { Item = "Supply Signal", Chance = 0.1f },
	};
}

public class DungeonData
{
	/// <summary>Unix seconds when the open portal closes, 0: none. A reload opens it again at the same place.</summary>
	public long ClosesAt { get; set; }
	public Vector3 Spot { get; set; }
	/// <summary>The world's last wipe when it opened: nothing goes through a wipe.</summary>
	public long Wipe { get; set; }
	/// <summary>SteamIDs who won a share from this portal.</summary>
	public List<string> Done { get; set; } = new List<string>();
	/// <summary>SteamID → the last wipe when they won the share they do not have yet.</summary>
	public Dictionary<string, long> Owed { get; set; } = new Dictionary<string, long>();
}

public class DungeonPlayer
{
	public RustPlayer P { get; set; }
	public int Kills { get; set; }
	public int Outside { get; set; }
	/// <summary>What they had when they fell, null: they did not. Only between their death and their respawn, in the same frame.</summary>
	public List<WorldSave.SlotData> Kept { get; set; }
	public float Calories { get; set; }
	/// <summary>As they came in: dying inside must not heal.</summary>
	public float Health { get; set; }
	public float Bleeding { get; set; }
	public float Radiation { get; set; }
}

/// <summary>One group in its dungeon. Never saved.</summary>
public class DungeonRun
{
	public PluginRoom Room { get; set; }
	public PluginTeam Side { get; set; }
	public PluginZone Field { get; set; }
	public Vector3 Center { get; set; }
	public GameObject Exit { get; set; }
	public GameObject Chest { get; set; }
	/// <summary>SteamID → player.</summary>
	public Dictionary<string, DungeonPlayer> In { get; set; } = new Dictionary<string, DungeonPlayer>();
	public List<Animal> Mobs { get; set; } = new List<Animal>();
	/// <summary>How close each mob (its Id) came to somebody, and the RealTime it did.</summary>
	public Dictionary<string, float> Closest { get; set; } = new Dictionary<string, float>();
	public Dictionary<string, float> ClosestAt { get; set; } = new Dictionary<string, float>();
	/// <summary>Mobs of the wave still to appear, by name.</summary>
	public List<string> Coming { get; set; } = new List<string>();
	/// <summary>"gather" (others can still come), "break", "wave" or "won".</summary>
	public string State { get; set; } = "gather";
	/// <summary>4: the Warden.</summary>
	public int Wave { get; set; }
	/// <summary>RealTime of the next wave, or of the way out once it is won.</summary>
	public float Until { get; set; }
	/// <summary>RealTime when everyone is sent out.</summary>
	public float Ends { get; set; }
	public Animal Boss { get; set; }
	public float BossHealth { get; set; } = 1f;
	/// <summary>Ids of the mobs outlined in this wave.</summary>
	public List<string> Glows { get; set; } = new List<string>();
	/// <summary>The Warden called its guards, and everyone was told that the time runs out.</summary>
	public bool Called { get; set; }
	public bool Warned { get; set; }
}

public class Dungeon : RustPlugin
{
	const float Meter = 39.37f;
	const string Accent = "#b07cff";
	const string Gold = "#ffd200";
	const string Red = "#ff5040";
	const string Door = "models/legacy/metaldoor/metaldoor.vmdl";   // 1.8 m wide, 2.9 m high
	const string Warden = "Dungeon Warden";
	const string DeathRule = "Dying inside drops nothing: you wake up at the portal with everything you had, hurt and without reward.";

	public override string Description => "A portal opens on the island: three waves and a boss in a place of your own, your things are safe. /dungeon";

	DungeonConfig _config;
	DungeonData _data;
	GameObject _portal;
	readonly List<DungeonRun> _runs = new List<DungeonRun>();
	/// <summary>RealTime of the next portal.</summary>
	float _next;
	int _ticks;
	int _lastId;
	/// <summary>SteamID → the card that player sees: sent again only when it changes.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();

	public override string TileNote( RustPlayer player ) => _portal == null ? "" : $"{MapCell( _data.Spot )}, {MinutesLeft()} min";

	public override void OnLoaded()
	{
		_config = LoadConfig<DungeonConfig>();
		_config.Radius = Math.Clamp( _config.Radius, 20f, 150f );
		_config.FromBuildings = Math.Clamp( _config.FromBuildings, 0f, 200f );
		_config.MaxPlayers = Math.Max( 1, _config.MaxPlayers );
		_data = LoadData<DungeonData>();
		Define( "Dungeon Zombie", "Zombie", 90f, 14f, 0.9f, 1f, "#b9a0d8" );
		Define( "Dungeon Runner", "Fast Zombie", 60f, 10f, 0.75f, 0.95f, "#8a6ad0" );
		Define( "Dungeon Brute", "Slow Zombie", 400f, 35f, 1.6f, 1.35f, "#5a4a7a" );
		AddCommand( "dungeon", OnCommand, "The dungeon's portal", false, "leave" );
		AddTile( new PluginTile { Label = "Dungeon", Command = "/dungeon", Icon = "door_open", Category = "Play", Description = "A portal, three waves, a boss" } );
		Plan();
		if ( _data.ClosesAt > Now() && _data.Wipe == LastWipe() ) PlacePortal();
		else _data.ClosesAt = 0L;
		foreach ( var p in Players.ToList() ) PayOwed( p );   // won just before a reload
		Every( 1f, Tick );
	}

	void Define( string name, string from, float health, float damage, float speed, float scale, string tint )
	{
		var mob = new PluginMob { Name = name, Base = from, Health = health, Damage = damage, Speed = speed, Scale = scale, Tint = tint, Aggressive = "yes" };
		mob.Loot.Add( new PluginMobLoot { Item = "Cloth", Min = 0, Max = 0 } );   // nothing to butcher
		DefineMob( mob );
	}

	void Plan() => _next = RealTime.Now + Game.Random.Float( _config.MinMinutes, Math.Max( _config.MinMinutes, _config.MaxMinutes ) ) * 60f;
	long Now() => DateTime.UtcNow.Ticks / 10000000L;
	long MinutesLeft() => Math.Max( 0L, _data.ClosesAt - Now() ) / 60L + 1L;
	bool Alive( Animal mob ) => mob != null && mob.IsValid && !mob.IsDead;

	long LastWipe()
	{
		foreach ( var save in Scene.GetAllComponents<WorldSave>() ) return save.LastWipe;
		return 0;
	}

	/// <summary>The dungeon this player is in, null: none.</summary>
	DungeonRun RunOf( RustPlayer p )
	{
		if ( p != null ) foreach ( var r in _runs ) if ( r.In.ContainsKey( p.SteamId ) ) return r;
		return null;
	}

	int AliveIn( DungeonRun r )
	{
		var n = 0;
		foreach ( var mob in r.Mobs ) if ( Alive( mob ) ) n++;
		return n;
	}

	// ------------------------------------------------------------------ the window

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		var r = RunOf( p );
		if ( what == "leave" )
		{
			if ( r == null ) Reply( p, "You are not in the dungeon." );
			else Leave( r, p );
		}
		else if ( (what == "open" || what == "here") && IsAdmin( p ) )
		{
			if ( _portal != null ) { Reply( p, $"There is already a portal in {MapCell( _data.Spot )}. /dungeon stop closes it." ); return; }
			var spot = what == "here" ? FindSpot( p.WorldPosition, 60f, 8 ) : FindSpot();
			if ( spot == null ) { Reply( p, $"No open ground {_config.FromBuildings:0} m away from every building was found. Try again." ); return; }
			OpenPortal( spot.Value );
			Reply( p, $"The portal is {Meters( p.WorldPosition, _data.Spot ):#,0} m {Compass( p.WorldPosition, _data.Spot )} of you." );
		}
		else if ( what == "stop" && IsAdmin( p ) )
		{
			foreach ( var run in _runs.ToList() ) SendOut( run, "An admin closed the dungeon" );
			ClosePortal();
			Reply( p, "No dungeon now." );
		}
		else Window( p );
	}

	void Window( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Dungeon", Icon = "door_open", Color = Accent };
		menu.Text = _portal == null ? "No portal is open now. It is announced to everyone when one opens." : $"A portal is open in <b>{MapCell( _data.Spot )}</b>, {Meters( p.WorldPosition, _data.Spot ):#,0} m {Compass( p.WorldPosition, _data.Spot )} of you, for {MinutesLeft()} more minutes. It is on your map.";
		menu.Buttons.Add( new PluginMenuButton { Label = "E on the portal", Description = $"You go in with your own things. Whoever presses E within {_config.GatherSeconds:0} seconds comes with you, {_config.MaxPlayers} players at most", Icon = "door_open" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Three waves, then the Warden", Description = $"{_config.RunMinutes:0} minutes to kill it. Players cannot hurt each other inside", Icon = "skull" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "A chest for the survivors", Description = "Each has their own share, once per portal", Icon = "redeem", Color = Gold } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Your things are safe", Description = DeathRule, Icon = "shield", Color = "#5be16b" } );
		menu.Footer = "The door inside takes you out at any time. If you are disconnected, you are back at the portal with your things.";
		if ( RunOf( p ) != null ) menu.Buttons.Add( new PluginMenuButton { Label = "Leave the dungeon", Icon = "logout", Bottom = true, Command = "/dungeon leave" } );
		if ( IsAdmin( p ) )
		{
			if ( _portal == null ) menu.Buttons.Add( new PluginMenuButton { Label = "Open near me", Icon = "add", Bottom = true, Command = "/dungeon here" } );
			else menu.Buttons.Add( new PluginMenuButton { Label = "Close it", Icon = "stop", Bottom = true, Command = "/dungeon stop" } );
		}
		ShowMenu( p, menu );
	}

	// ------------------------------------------------------------------ the portal

	/// <summary>Open ground around one of the towns, where players go, but not in it.</summary>
	Vector3? FindSpot()
	{
		for ( var i = 0; i < 4; i++ )
		{
			var town = FindPlace( PickPlace( "Random", PlaceNames ) );
			if ( town == null ) continue;
			var spot = FindSpot( town.Value, 900f, 200 );
			if ( spot != null ) return spot;
		}
		return null;
	}

	Vector3? FindSpot( Vector3 center, float meters, int notWithin )
	{
		for ( var i = 0; i < 10; i++ )
		{
			var spot = FreeSpot( center, meters );
			if ( spot != null && Meters( spot.Value, center ) >= notWithin && !Built( spot.Value ) ) return spot;
		}
		return null;
	}

	/// <summary>Is something built or placed that close?</summary>
	bool Built( Vector3 at )
	{
		foreach ( var hit in Scene.FindInPhysics( new Sphere( at, _config.FromBuildings * Meter ) ) )
		{
			// the collider may sit on a child of the wall or the box
			var go = hit;
			while ( go != null )
			{
				if ( PlacedItem( go ) != null ) return true;
				go = go.Parent;
			}
		}
		return false;
	}

	/// <summary>Nobody walls it in. The host asks for each piece placed.</summary>
	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( _portal == null || RoomOf( player ) != null || Meters( position, _data.Spot ) > 20 ) return null;
		Reply( player, "Too close to the dungeon's portal." );
		return false;
	}

	void OpenPortal( Vector3 spot )
	{
		Plan();
		_data.Spot = spot;
		_data.ClosesAt = Now() + (long)(Math.Max( 1f, _config.StayMinutes ) * 60f);
		_data.Wipe = LastWipe();
		_data.Done.Clear();
		SaveData( _data );
		PlacePortal();
		NotifyAll( new PluginNotice { Style = "banner", Place = "top", Title = "A dungeon opens", Text = $"In {MapCell( spot )}, for {_config.StayMinutes:0} minutes. Your things are safe inside", Icon = "door_open", Color = Accent, Seconds = 8f, Sound = "plugin_siren" } );
	}

	void PlacePortal()
	{
		_portal = SpawnProp( Door, _data.Spot + Vector3.Down * 4f, Game.Random.Float( 0f, 360f ) );
		SetPropLook( _portal, Accent, 1.3f );
		SetLight( _portal, Accent, 14f );
		SetPropUse( _portal, "Enter the dungeon" );
	}

	void ClosePortal()
	{
		if ( _portal != null ) RemoveProp( _portal );
		_portal = null;
		_data.ClosesAt = 0L;
		SaveData( _data );
		foreach ( var p in Players )
		{
			RemoveMapIcon( p, "portal" );
			RemoveMarker( p, "portal" );
			RemoveGlow( p, "portal" );
		}
	}

	/// <summary>The door itself stays dark against the sky, whatever light it has: a colour over it, and a pillar of sparks 40 m high.</summary>
	PluginGlow DoorGlow() => new PluginGlow { Color = Accent, Fill = 0.5f, Width = 1f };

	void TickPortal()
	{
		if ( _portal == null )
		{
			if ( _config.MinMinutes <= 0f || RealTime.Now < _next ) return;
			var spot = PlayerCount >= _config.MinPlayers ? FindSpot() : null;
			if ( spot != null ) OpenPortal( spot.Value );
			else _next = RealTime.Now + 60f;
			return;
		}
		if ( !_portal.IsValid || Now() >= _data.ClosesAt || _data.Wipe != LastWipe() ) { ClosePortal(); return; }
		var text = $"DUNGEON\nCloses in {MinutesLeft()} min";
		foreach ( var r in _runs ) if ( r.State == "gather" && r.In.Count > 0 ) text = $"{r.In.Count} inside\n{Math.Max( 0f, r.Until - RealTime.Now ):0} s to go with them";
		SetPropText( _portal, text, "#d9c2ff", 40f, 4.6f, 100f );
		// 4 seconds of it, again and again: who comes near in between sees it too
		if ( _ticks % 4 == 0 ) PlayEffect( new PluginEffect { Image = "dot", Color = Accent, Seconds = 4f, Count = 25, Size = 1f, Life = 3f, Speed = 14f, Spread = 1f, Radius = 0.4f, Opacity = 0.8f }, _data.Spot + Vector3.Up * 3f * Meter, Vector3.Up, 800f );
		foreach ( var p in Players )
		{
			if ( Meters( p.WorldPosition, _data.Spot ) <= 150 && RoomOf( p ) == null )
			{
				RemoveMapIcon( p, "portal" );
				SetMarker( p, "portal", _data.Spot + Vector3.Up * 2f * Meter, "Dungeon", "door_open", Accent );
				SetGlow( p, "portal", _portal, DoorGlow() );
			}
			else
			{
				RemoveMarker( p, "portal" );
				RemoveGlow( p, "portal" );
				SetMapIcon( p, "portal", _data.Spot, new PluginMapIcon { Icon = "door_open", Color = Accent, Size = 24f, Label = "Dungeon" } );
			}
		}
	}

	// ------------------------------------------------------------------ in and out

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		if ( prop == _portal ) { Enter( player ); return; }
		var r = RunOf( player );
		if ( r != null && (prop == r.Exit || prop == r.Chest) ) Leave( r, player );
	}

	/// <summary>Why this player cannot come in now; "" when they can.</summary>
	string Refusal( RustPlayer p )
	{
		var why = CannotPlay( p );   // within 30 seconds of a fight too: the portal is no way out of one
		if ( why != "" ) return why;
		if ( _data.Done.Contains( p.SteamId ) ) return "You already have your share of this portal. Wait for the next one.";
		var blocked = CallPlugin( "RaidBlock", "blocked", p.SteamId );
		return blocked == null || blocked == "" || blocked == "0" ? "" : "Not during a raid.";
	}

	void Enter( RustPlayer p )
	{
		var why = Refusal( p );
		if ( why != "" ) { Reply( p, why ); return; }
		DungeonRun r = null;
		foreach ( var run in _runs ) if ( run.State == "gather" && run.In.Count < _config.MaxPlayers ) r = run;
		if ( r == null )
		{
			if ( _runs.Count >= _config.MaxGroups ) { Reply( p, "The dungeon is full. Try again in a few minutes." ); return; }
			r = Open();
			if ( r == null ) { Reply( p, "The portal does not answer. Try again." ); return; }
		}
		p.Crafting.CancelAll( refund: true );   // else their death inside would take what is in them
		if ( !r.Room.Add( p ) ) { Reply( p, "You cannot go in now." ); return; }   // not aside: they fight with their own things
		CloseMenu( p );
		r.In[p.SteamId] = new DungeonPlayer { P = p, Health = p.Health, Bleeding = p.Bleeding, Radiation = p.Radiation };
		r.Side.Add( p );
		p.Teleport( Spot( r ) );
		SetGlow( p, "exit", r.Exit, DoorGlow() );
		Notify( p, new PluginNotice { Id = "dungeon", Style = "banner", Place = "top", Title = "The dungeon", Text = DeathRule, Icon = "door_open", Color = Accent, Seconds = 9f, Sound = "plugin_teleport" } );
	}

	/// <summary>An empty one in one of the towns, null: not possible now. With nobody in it, the next tick closes it.</summary>
	DungeonRun Open()
	{
		_lastId++;
		var center = FindPlace( PickPlace( "Random", PlaceNames ) );
		var room = center == null ? null : CreateRoom( $"Dungeon {_lastId}" );
		if ( room == null ) return null;
		var r = new DungeonRun { Room = room, Center = center.Value, Warned = _config.RunMinutes <= 3f };
		room.SetHour( 11f, true );
		room.SetGrass( false );
		r.Side = room.AddTeam( "Dungeon", Accent );
		r.Field = room.AddZone( "field", r.Center, _config.Radius, 150f );
		r.Field.Wall = Accent;
		r.Field.WallStyle = "grid";
		r.Field.WallDistance = 25f;
		r.Field.Solid = "both";
		r.Field.NoRadiation = true;
		var at = room.FreeSpot( r.Center, 12f );
		r.Exit = room.SpawnProp( Door, (at == null ? r.Center : at.Value) + Vector3.Down * 4f, Game.Random.Float( 0f, 360f ) );
		SetPropLook( r.Exit, Accent, 1.3f );
		SetLight( r.Exit, Accent, 14f );
		SetPropUse( r.Exit, "Leave the dungeon" );
		SetPropText( r.Exit, "WAY OUT", "#d9c2ff", 16f, 4.1f, 30f );
		r.Until = RealTime.Now + Math.Max( 3f, _config.GatherSeconds );
		r.Ends = r.Until + Math.Max( 1f, _config.RunMinutes ) * 60f;
		_runs.Add( r );
		return r;
	}

	Vector3 Spot( DungeonRun r )
	{
		var spot = r.Room.FreeSpot( r.Center, _config.Radius * 0.35f );
		return (spot == null ? r.Center : spot.Value) + Vector3.Up * 10f;
	}

	void Leave( DungeonRun r, RustPlayer p )
	{
		var won = r.State == "won";
		Out( r, p );
		if ( won ) PayOwed( p );
		else Reply( p, "Back at the portal." );
	}

	/// <summary>Out of the room, which puts them back where they pressed E; nothing of it stays on their screen. An empty room closes at the
	/// next tick.</summary>
	void Out( DungeonRun r, RustPlayer p )
	{
		r.In.Remove( p.SteamId );
		HideCard( p );
		foreach ( var id in r.Glows ) RemoveGlow( p, id );
		RemoveGlow( p, "exit" );
		CloseNotice( p, "dungeon" );
		r.Room.Remove( p );
	}

	void SendOut( DungeonRun r, string why )
	{
		var won = r.State == "won";
		foreach ( var f in new List<DungeonPlayer>( r.In.Values ) )
		{
			Leave( r, f.P );
			if ( !won ) Notify( f.P, new PluginNotice { Title = why, Text = "You are back at the portal, without reward", Icon = "logout", Color = Red, Seconds = 6f, Sound = "plugin_lose" } );
		}
	}

	// ------------------------------------------------------------------ the fight

	/// <summary>Every second.</summary>
	void Tick()
	{
		_ticks++;
		TickPortal();
		foreach ( var r in _runs.ToList() )
		{
			foreach ( var f in new List<DungeonPlayer>( r.In.Values ) ) if ( !r.Room.Has( f.P ) ) { Out( r, f.P ); PayOwed( f.P ); }   // taken out of the room by something else
			if ( r.In.Count == 0 )
			{
				_runs.Remove( r );
				r.Room.Close();   // the mobs, the wall and the doors go with it
			}
			else if ( RealTime.Now >= r.Ends ) SendOut( r, "Time is up" );
			else Run( r );
		}
	}

	void Run( DungeonRun r )
	{
		if ( r.State == "gather" && r.Until > RealTime.Now + 5f && Players.Count() == r.In.Count )   // nobody else to wait for
		{
			r.Until = RealTime.Now + 5f;
			foreach ( var f in r.In.Values ) _shown.Remove( f.P.SteamId );   // the card counts down by itself
		}
		if ( (r.State == "gather" || r.State == "break") && RealTime.Now >= r.Until ) StartWave( r );
		if ( !r.Warned && r.State != "won" && r.Ends - RealTime.Now < 120f )
		{
			r.Warned = true;
			r.Room.NotifyAll( new PluginNotice { Id = "dungeon", Style = "banner", Place = "top", Title = "2 minutes left", Text = "Then everyone is sent out, without reward", Icon = "timer", Color = Red, Seconds = 5f, Sound = "plugin_alarm" } );
		}
		if ( r.State == "wave" )
		{
			if ( r.Wave == 4 && !r.Called && Alive( r.Boss ) && r.Boss.Health < r.BossHealth * 0.5f ) CallGuards( r );
			for ( var i = 0; i < 4 && r.Coming.Count > 0; i++ ) SpawnNext( r );
			if ( r.Coming.Count == 0 && AliveIn( r ) == 0 ) EndWave( r );
		}
		HoldMobs( r );
		ShowLast( r );
		KeepFewCorpses( r, 12 );
		foreach ( var f in r.In.Values )
		{
			// another plugin moved them: back to the fight (3 s: a teleport takes a moment to show here)
			f.Outside = f.P.IsDead || r.Field.Contains( f.P.WorldPosition ) ? 0 : f.Outside + 1;
			if ( f.Outside >= 3 ) { f.Outside = 0; f.P.Teleport( Spot( r ) ); }
			ShowCard( r, f );
		}
	}

	void StartWave( DungeonRun r )
	{
		r.Wave++;
		r.State = "wave";
		var boss = r.Wave == 4;
		var count = boss ? 2 + r.In.Count : _config.Mobs + (r.In.Count - 1) * _config.MobsPerPlayer + (r.Wave - 1) * _config.MobsPerWave;
		if ( boss )
		{
			r.BossHealth = Math.Max( 1f, _config.BossHealth + (r.In.Count - 1) * _config.BossHealthPerPlayer );
			r.Coming.Add( Warden );
		}
		for ( var i = 0; i < count; i++ ) r.Coming.Add( r.Wave >= 3 && i % 6 == 5 ? "Dungeon Brute" : r.Wave >= 2 && i % 3 == 1 ? "Dungeon Runner" : "Dungeon Zombie" );
		r.Room.NotifyAll( new PluginNotice { Id = "dungeon", Style = "banner", Place = "top", Title = boss ? "The Warden" : $"Wave {r.Wave} of 3", Text = boss ? "Kill them all to open the chest" : $"{count} of them", Icon = "skull", Color = boss ? Red : Accent, Seconds = 5f, Sound = boss ? "plugin_siren" : "plugin_horn" } );
	}

	/// <summary>At half its health: a slow giant alone is only walked around.</summary>
	void CallGuards( DungeonRun r )
	{
		r.Called = true;
		for ( var i = 0; i < 3 + r.In.Count; i++ ) r.Coming.Add( "Dungeon Runner" );
		r.Room.NotifyAll( new PluginNotice { Id = "dungeon", Style = "banner", Place = "top", Title = "The Warden calls its guards", Text = $"{3 + r.In.Count} runners are coming", Icon = "skull", Color = Red, Seconds = 5f, Sound = "plugin_horn" } );
	}

	void EndWave( DungeonRun r )
	{
		r.Mobs.Clear();
		foreach ( var f in r.In.Values ) foreach ( var id in r.Glows ) RemoveGlow( f.P, id );
		r.Glows.Clear();
		if ( r.Wave == 4 ) { Win( r ); return; }
		r.State = "break";
		r.Until = RealTime.Now + 10f;
		r.Room.NotifyAll( new PluginNotice { Id = "dungeon", Style = "banner", Place = "top", Title = "Wave cleared", Text = r.Wave == 3 ? "The Warden comes in {time}" : "The next one in {time}", Icon = "check", Color = Accent, Seconds = 10f, Sound = "plugin_level" } );
	}

	/// <summary>The shares are written down first: whoever leaves the server now finds theirs when they are back.</summary>
	void Win( DungeonRun r )
	{
		r.State = "won";
		r.Until = RealTime.Now + 90f;
		r.Ends = r.Until;
		var names = new List<string>();
		foreach ( var f in r.In.Values )
		{
			names.Add( f.P.DisplayName );
			_data.Done.Add( f.P.SteamId );
			_data.Owed[f.P.SteamId] = LastWipe();
		}
		SaveData( _data );
		var at = r.Room.FreeSpot( r.Center, 8f );
		r.Chest = r.Room.SpawnProp( "models/legacy/weaponlootbox/weaponlootbox.vmdl", at == null ? r.Center : at.Value, Game.Random.Float( 0f, 360f ) );
		SetPropLook( r.Chest, "#ffffff", 1.6f );
		SetLight( r.Chest, Gold, 12f );
		SetPropUse( r.Chest, "Take your share and go back" );
		foreach ( var f in r.In.Values ) SetMarker( f.P, "chest", r.Chest.WorldPosition + Vector3.Up * 1.5f * Meter, "Chest", "redeem", Gold );
		r.Room.NotifyAll( new PluginNotice { Id = "dungeon", Style = "banner", Place = "top", Title = "The Warden is dead", Text = "The chest is open. It also takes you back to the portal", Icon = "redeem", Color = Gold, Seconds = 8f, Sound = "plugin_win" } );
		Broadcast( $"<b>{string.Join( ", ", names )}</b> cleared the <color={Accent}>dungeon</color>." );
	}

	void SpawnNext( DungeonRun r )
	{
		if ( AliveIn( r ) >= _config.MaxAlive ) return;
		var spot = FarSpot( r );
		if ( spot == null ) return;
		var mob = r.Coming[0];
		if ( mob == Warden ) Define( Warden, "Slow Zombie", r.BossHealth, 40f, 1.7f, 2.2f, "#9a5cff" );   // just before: the one of another group has another health
		var born = r.Room.SpawnMob( mob, spot.Value + Vector3.Up * 10f );
		if ( born == null ) return;
		r.Coming.RemoveAt( 0 );
		born.Field = r.Field;   // the wall only stops players
		r.Mobs.Add( born );
		if ( mob == Warden ) r.Boss = born;
	}

	/// <summary>Of a few free spots, the one furthest from the players.</summary>
	Vector3? FarSpot( DungeonRun r )
	{
		Vector3? best = null;
		var bestRoom = -1f;
		for ( var i = 0; i < 4; i++ )
		{
			var spot = r.Room.FreeSpot( r.Center, _config.Radius * 0.9f );
			if ( spot == null ) continue;
			var room = 100000f;
			foreach ( var f in r.In.Values ) room = Math.Min( room, f.P.WorldPosition.Distance( spot.Value ) );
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
	bool IsStuck( DungeonRun r, Animal mob )
	{
		if ( r.In.Count == 0 ) return false;
		var id = mob.Id.ToString();
		var away = float.MaxValue;
		var near = mob.WorldPosition;
		foreach ( var f in r.In.Values )
		{
			var far = f.P.WorldPosition.Distance( mob.WorldPosition );
			if ( far >= away ) continue;
			away = far;
			near = f.P.WorldPosition;
		}
		if ( r.Closest.ContainsKey( id ) && away > r.Closest[id] - 2f * Meter )
		{
			if ( RealTime.Now - r.ClosestAt[id] < 8f || !Walled( r.Room, mob.WorldPosition, near ) ) return false;
			r.Closest.Remove( id );
			return true;
		}
		r.Closest[id] = away;
		r.ClosestAt[id] = RealTime.Now;
		return false;
	}

	/// <summary>No mob stuck; one that lost track of the players is sent after the nearest.</summary>
	void HoldMobs( DungeonRun r )
	{
		foreach ( var mob in r.Mobs )
		{
			if ( !Alive( mob ) ) continue;
			if ( IsStuck( r, mob ) )
			{
				var spot = FarSpot( r );
				if ( spot != null ) mob.WorldPosition = spot.Value + Vector3.Up * 10f;
			}
			if ( _ticks % 5 != 0 ) continue;
			RustPlayer near = null;
			foreach ( var f in r.In.Values ) if ( near == null || f.P.WorldPosition.Distance( mob.WorldPosition ) < near.WorldPosition.Distance( mob.WorldPosition ) ) near = f.P;
			// a blow of 0 from them: the mob turns on them, unless it already hunts someone
			if ( near != null && near.WorldPosition.Distance( mob.WorldPosition ) > 400f ) mob.TakeDamage( new RustLegacy.DamageInfo( 0f, RustLegacy.DamageType.Melee, near.GameObject, mob.WorldPosition ) );
		}
	}

	/// <summary>The last three of a wave are outlined through everything: nobody looks for them for a minute.</summary>
	void ShowLast( DungeonRun r )
	{
		if ( r.State != "wave" || r.Coming.Count > 0 || AliveIn( r ) > 3 ) return;
		foreach ( var mob in r.Mobs )
		{
			if ( !Alive( mob ) ) continue;
			var id = mob.Id.ToString();
			if ( !r.Glows.Contains( id ) ) r.Glows.Add( id );
			foreach ( var f in r.In.Values ) SetGlow( f.P, id, mob.GameObject, new PluginGlow { Color = Red, Fill = 0.15f, ThroughWalls = true } );
		}
	}

	/// <summary>A zombie's body stays 5 minutes.</summary>
	void KeepFewCorpses( DungeonRun r, int most )
	{
		var corpses = new List<PlayerCorpse>();
		foreach ( var corpse in Scene.GetAllComponents<PlayerCorpse>() ) if ( RoomOf( corpse.GameObject ) == r.Room ) corpses.Add( corpse );
		for ( var i = 0; i < corpses.Count - most; i++ ) corpses[i].GameObject.Destroy();
	}

	/// <summary>The wave on the right, and the Warden's health on top.</summary>
	void ShowCard( DungeonRun r, DungeonPlayer me )
	{
		var p = me.P;
		var ends = r.State == "gather" ? r.Until : r.Ends;
		var title = r.State == "gather" ? "First wave in" : r.State == "won" ? "Back at the portal in" : r.Wave == 4 ? "The Warden" : $"Wave {r.Wave} of 3";
		var rows = new List<string>();
		if ( r.State == "wave" ) rows.Add( $"Left|{r.Coming.Count + AliveIn( r )}" );
		foreach ( var f in r.In.Values ) rows.Add( $"{Short( f.P.DisplayName )}|{f.Kills} {(f.Kills == 1 ? "kill" : "kills")}" );
		var percent = Alive( r.Boss ) ? Math.Max( 1, (int)(r.Boss.Health / r.BossHealth * 100f) ) : -1;
		var card = $"{percent} {title} {string.Join( ";", rows )}";
		if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == card ) return;
		_shown[p.SteamId] = card;
		SetHud( p, "card", new PluginHudBlock { X = 100, Y = 50, Look = "card", Color = Accent, Text = $"<b>{title}</b>" + "  {time}", Rows = rows, Countdown = Math.Max( 1f, ends - RealTime.Now ) } );
		if ( percent < 0 ) RemoveHud( p, "boss" );
		else SetHud( p, "boss", new PluginHudBlock { X = 50, Y = 9, Look = "card", Icon = "skull", IconSize = 24, Row = true, Color = Red, Text = $"<b>The Warden</b>  {percent}%", Bar = percent / 100f, BarCss = "width: 320px" } );
	}

	string Short( string name ) => (name.Length > 16 ? name.Substring( 0, 16 ) : name).Replace( "|", " " );

	void HideCard( RustPlayer p )
	{
		_shown.Remove( p.SteamId );
		RemoveHud( p, "card" );
		RemoveHud( p, "boss" );
		RemoveMarker( p, "chest" );
	}

	// ------------------------------------------------------------------ the share

	/// <summary>On the island, in their own inventory; what does not fit falls in a bag at their feet (SavedPosition: where they were just sent
	/// back to, their body gets there a moment later).</summary>
	void PayOwed( RustPlayer p )
	{
		if ( !_data.Owed.ContainsKey( p.SteamId ) || p.IsDead || RoomOf( p ) != null || Playing( p ) != "" ) return;
		var wipe = _data.Owed[p.SteamId];
		_data.Owed.Remove( p.SteamId );
		SaveData( _data );
		if ( wipe != LastWipe() ) return;
		ItemContainer bag = null;
		var given = new List<string>();
		foreach ( var reward in _config.Rewards )
		{
			if ( Game.Random.Float( 0f, 1f ) > reward.Chance ) continue;
			var amount = Game.Random.Int( reward.Min, Math.Max( reward.Min, reward.Max ) );
			var left = Give( p, reward.Item, amount );
			if ( left > 0 && bag == null ) bag = SpawnLootBag( WorldSave.SavedPosition( p ), "Your share", Gold, 600f );
			if ( left > 0 ) Give( bag, reward.Item, left );
			given.Add( amount > 1 ? $"{amount} x {reward.Item}" : reward.Item );
		}
		Notify( p, new PluginNotice { Title = "Your share of the dungeon", Text = string.Join( ", ", given ) + (bag == null ? "" : ". The rest is in the bag at your feet"), Icon = "redeem", Color = Gold, Seconds = 9f, Sound = "plugin_coin" } );
	}

	// ------------------------------------------------------------------ hooks

	public override void OnPlayerConnected( RustPlayer player ) => PayOwed( player );

	/// <summary>The game puts them back at the portal with what they carry.</summary>
	public override void OnPlayerDisconnected( RustPlayer player )
	{
		var r = RunOf( player );
		if ( r != null ) Out( r, player );
	}

	/// <summary>No /home or /tpa out of the fight.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		RunOf( player ) != null && command != "dungeon" && !IsAdmin( player ) ? "Leave the dungeon first: /dungeon leave" : null;

	/// <summary>Players do not hurt each other, only themselves with their grenades; nobody is hurt once it is won.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		var r = RunOf( victim );
		if ( r == null ) return null;
		if ( r.State == "won" ) return false;
		if ( info.Attacker == null || !info.Attacker.IsValid() ) return null;
		var attacker = info.Attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
		return attacker == null || attacker == victim ? null : false;
	}

	public override void OnAnimalKilled( string kind, string species, Vector3 position, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		var r = RunOf( killer );
		if ( r != null && species.StartsWith( "Dungeon " ) ) r.In[killer.SteamId].Kills++;
	}

	/// <summary>The game's sack of a dead zombie: free weapons.</summary>
	public override void OnLootBagSpawned( LootSack bag )
	{
		var contents = bag.GetComponent<ItemContainer>();
		if ( contents != null && contents.DisplayName != null && contents.DisplayName.StartsWith( "Dungeon " ) && contents.DisplayName.EndsWith( " Sack" ) ) bag.GameObject.Destroy();
	}

	/// <summary>The host calls this with their inventory still full, then empties it (no bag: CanDropDeathBag), and Respawn makes it call
	/// OnPlayerRespawned in the same frame, where they get it back: no save in between can miss it.</summary>
	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		var r = RunOf( player );
		if ( r == null ) return;
		var f = r.In[player.SteamId];
		f.Kept = SaveInventory( player );
		f.Calories = player.Calories;
		Respawn( player );
	}

	public override Vector3? OnPlayerRespawn( RustPlayer player )
	{
		var r = RunOf( player );
		if ( r == null ) return null;
		return Spot( r );
	}

	public override void OnPlayerRespawned( RustPlayer player )
	{
		var r = RunOf( player );
		if ( r == null ) { PayOwed( player ); return; }   // they were dead when they came back to the server
		var f = r.In[player.SteamId];
		if ( f.Kept == null ) return;   // a wipe of the island: they start over
		RestoreInventory( player, f.Kept );
		player.Calories = f.Calories;
		player.Health = Math.Min( f.Health, player.MaxHealth / 2f );   // dying is no medkit
		player.Bleeding = f.Bleeding;
		player.Radiation = f.Radiation;
		Out( r, player );
		Notify( player, new PluginNotice { Title = "You fell in the dungeon", Text = "You are back with all your things, without reward." + (_portal == null ? "" : " Press E on the portal to try again"), Icon = "skull", Color = Red, Seconds = 8f, Sound = "plugin_lose" } );
		foreach ( var other in r.In.Values ) Notify( other.P, new PluginNotice { Title = $"{player.DisplayName} fell", Icon = "skull", Color = Red, Seconds = 5f } );
	}

	// nothing is left behind: the room takes it with it
	public override bool? CanDropDeathBag( RustPlayer player ) => RunOf( player ) != null ? false : null;
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => RunOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => RunOf( player ) != null ? false : null;
}
