// Race: races in the Catamount. /race opens the Games window: join a race, watch one, or create yours (circuit, 1 to 5 laps). It starts
// after 30 seconds, or at once when who opened it presses Y, alone against the clock or with others; you go on with your survival meanwhile.
// Each racer sits in a car of their own color on the grid; the engines start at GO. Pass the checkpoints in order (marker on the next
// one); /race reset puts the car back at the last one, and so do 3 seconds on its roof or off an assembled track. Who has finished watches
// the others. Best laps are kept per circuit and per vehicle.
// Shift with the throttle is the car's boost: 4 seconds of it, on a gauge that fills up again in 15 seconds, and by a quarter at each checkpoint.
// Emptied, it only comes back from a quarter.
// Bots fill the grid: they drive every checkpoint like the others, boost on the straights, wait for the players a little, catch them up a
// little, and set no record.
// With the Workshop addons Rust Motorbike and Rust Minicopter on the server, a race can also be run on those. Minicopters fly through upright
// rings, one for each checkpoint, in order.
// Several races run at once, even on the same circuit: each has its own room (PluginRoom), that the island and the other races never see,
// hear or touch. Nobody is hurt and no race car takes damage; the cars go with the room.
// Your own inventory and health are put aside while you race and given back at the end, when you leave, when you disconnect and after a
// crash; you come back where you were.
// Admins make the circuits: /race new <name>, then drive and /race point at each checkpoint (the first is the start line, the
// grid is behind it: 30 m of free, flat ground), then /race save.
// /race delete <number>. /race stop ends the race they are in or watch, else all of them.
// Assembled tracks stand on flat ground, in the race's room only: after /race new <name>, /race piece straight 50 and so on (see PieceHelp), back
// to the start line. A fork gives a long way and a short one: both count. Two tracks come with the plugin, Easy Loop and Ramp Run, and a circuit
// on the island as it is, Barn Road: half a lap of its real road, half through the woods, with tires, containers and spools on the way.
// Another plugin adds a track with CallPlugin( "Race", "track", ... ).
// Install: copy this file into the server's data folder, plugins/Race.cs. Settings: plugins/config/Race.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class RaceConfig
{
	/// <summary>Races at the same time, those that wait for their start too.</summary>
	public int MaxMatches { get; set; } = 8;
	/// <summary>Players choose the circuit and the laps of a race they create; false: only admins.</summary>
	public bool PlayersCreate { get; set; } = true;
	public int MaxRacers { get; set; } = 12;
	/// <summary>Bots fill a race up to this many racers; who creates one can change it. 0: no bots.</summary>
	public int Bots { get; set; } = 4;
	/// <summary>Bots in all the races together.</summary>
	public int MaxBots { get; set; } = 16;
	/// <summary>The race starts by itself after this many seconds in the lobby.</summary>
	public float LobbySeconds { get; set; } = 30f;
	/// <summary>Seconds to get in the car before the countdown.</summary>
	public float GridSeconds { get; set; } = 8f;
	/// <summary>How far from a checkpoint a car still passes it.</summary>
	public float GateMeters { get; set; } = 12f;
	/// <summary>Minicopter races: height of the rings over the ground, in meters, where the checkpoint was not marked in the air.</summary>
	public float RingHeight { get; set; } = 25f;
	/// <summary>Seconds left to the others once the first has finished.</summary>
	public float LastSeconds { get; set; } = 60f;
	public float MaxMinutes { get; set; } = 20f;
}

/// <summary>What a player had, kept here before the game did it (PluginRoom.Add, aside).</summary>
public class RaceKept
{
	public List<WorldSave.SlotData> Inventory { get; set; } = new List<WorldSave.SlotData>();
	public long Wipe { get; set; }
	/// <summary>Already given back, when that version stopped, to this body (its object's id).</summary>
	public string Given { get; set; } = "";
}

public class RaceCircuit
{
	public string Name { get; set; } = "";
	/// <summary>The checkpoints in order, the start line first. Of an assembled track: worked out from its pieces.</summary>
	public List<Vector3> Points { get; set; } = new List<Vector3>();
	/// <summary>An assembled track: its pieces in order ("straight 50", "curve 90 22"...), laid on the ground from the start line. Empty: checkpoints on the island as it is.
	/// With a <see cref="Road"/>: what stands on it ("tires left 135").</summary>
	public List<string> Pieces { get; set; } = new List<string>();
	/// <summary>A lap over the island as it is, through these points, the start line first. Empty: none.</summary>
	public List<Vector3> Road { get; set; } = new List<Vector3>();
	/// <summary>The start line of an assembled track, and the way it starts (degrees).</summary>
	public Vector3 At { get; set; }
	public float Yaw { get; set; }
	/// <summary>Built with MapMaker: its objects come from there.</summary>
	public bool Map { get; set; }
	/// <summary>SteamID → best lap in seconds, in the car.</summary>
	public Dictionary<string, float> Best { get; set; } = new Dictionary<string, float>();
	/// <summary>The same for each other vehicle, by its name.</summary>
	public Dictionary<string, Dictionary<string, float>> Others { get; set; } = new Dictionary<string, Dictionary<string, float>>();
}

public class RaceData
{
	public List<RaceCircuit> Circuits { get; set; } = new List<RaceCircuit>();
	/// <summary>SteamID → what an older version of this plugin still owes them.</summary>
	public Dictionary<string, RaceKept> Kept { get; set; } = new Dictionary<string, RaceKept>();
	public Dictionary<string, string> Names { get; set; } = new Dictionary<string, string>();
	/// <summary>The plugin's own tracks were added: one that is deleted stays deleted.</summary>
	public bool Delivered { get; set; }
	/// <summary>The same for what came later; 2: Barn Road, and the Ramp Run that forks.</summary>
	public int Deliveries { get; set; }
	/// <summary>Tracks of MapMaker that cannot be played now (a checkpoint short, an unreadable file): their records wait for them.</summary>
	public List<RaceCircuit> Shelved { get; set; } = new List<RaceCircuit>();
}

/// <summary>A point of the middle of an assembled track: one every 3 m.</summary>
public class RaceSpot
{
	public Vector3 At { get; set; }
	public float Yaw { get; set; }
	/// <summary>Meters from the start line.</summary>
	public float Along { get; set; }
	/// <summary>Meters of the road over the ground: on a ramp, in a jump, on a landing.</summary>
	public float Up { get; set; }
	/// <summary>The top of a ramp or of a landing: the spot where it meets the ground; -1 elsewhere.</summary>
	public int Foot { get; set; } = -1;
	/// <summary>What stands here: "tires" across a half of the road, a "container" along it, "spools" on both sides; "": nothing.</summary>
	public string Block { get; set; } = "";
	/// <summary>The half of the road it takes: 1 the left, -1 the right, 0: the middle is free.</summary>
	public int Side { get; set; }
	/// <summary>Meters to the left of the middle where a bot passes.</summary>
	public float Aside { get; set; }
	/// <summary>The fork this spot is on a branch of, from 1; 0: the road everyone takes.</summary>
	public int Fork { get; set; }
}

/// <summary>The pieces of a track laid end to end.</summary>
public class RaceTrack
{
	public List<RaceSpot> Spots { get; set; } = new List<RaceSpot>();
	/// <summary>The spots that are checkpoints, the start line first.</summary>
	public List<int> Gates { get; set; } = new List<int>();
	public float Meters { get; set; }
	/// <summary>A piece that cannot be: which one and why.</summary>
	public string Error { get; set; } = "";
	/// <summary>Why it is not a lap yet.</summary>
	public string Open { get; set; } = "";
	/// <summary>The same lap by the short way at each fork, with the same checkpoints; null: no fork.</summary>
	public RaceTrack Short { get; set; }
}

/// <summary>A player or a bot of the race.</summary>
public class RacePlayer
{
	/// <summary>Null for a bot.</summary>
	public RustPlayer P { get; set; }
	/// <summary>A bot's name, "" for a player.</summary>
	public string Bot { get; set; } = "";
	public HostileBot Body { get; set; }
	/// <summary>Share of the top speed the bot dares.</summary>
	public float Pace { get; set; } = 1f;
	/// <summary>Where the bot's car was when it last got on, and the RealTime of it: stuck, it goes back to its last checkpoint.</summary>
	public Vector3 MovedFrom { get; set; }
	public float MovedAt { get; set; }
	public Vehicle Car { get; set; }
	/// <summary>Place on the grid, from 0.</summary>
	public int Slot { get; set; }
	/// <summary>When each checkpoint was passed, in seconds since GO; the first entry is the start.</summary>
	public List<float> Passed { get; set; } = new List<float>();
	public Vector3 Last { get; set; }
	public float LastAt { get; set; }
	/// <summary>The last position was of them at the wheel: the way from it counts.</summary>
	public bool Drove { get; set; }
	public float BestLap { get; set; }
	public bool Done { get; set; }
	/// <summary>RealTime of the last reset.</summary>
	public float ResetAt { get; set; } = -100f;
	/// <summary>The spot of the track they are at, and that of its short way.</summary>
	public int Spot { get; set; }
	public int Cut { get; set; }
	/// <summary>A bot that takes the short ways in this lap.</summary>
	public bool Dares { get; set; }
	/// <summary>Boost left, 0 to 1.</summary>
	public float Boost { get; set; } = 1f;
	/// <summary>A bot that boosts now.</summary>
	public bool Pushes { get; set; }
	/// <summary>The gauge was emptied: no boost until it holds <c>BoostAtGate</c> again.</summary>
	public bool Empty { get; set; }
	/// <summary>What the gauge on their screen shows, in 20ths; -1: no gauge.</summary>
	public int Gauge { get; set; } = -1;
	/// <summary>RealTime since when their car cannot go on, 0: it can.</summary>
	public float LostAt { get; set; }
}

public class RaceMatch
{
	public string Id { get; set; } = "";
	/// <summary>Null until the race starts.</summary>
	public PluginRoom Room { get; set; }
	/// <summary>"lobby", "grid", "race" or "over".</summary>
	public string State { get; set; } = "lobby";
	/// <summary>On invitation: no record, nothing said to the others.</summary>
	public bool Private { get; set; }
	public RaceCircuit Circuit { get; set; }
	/// <summary>Its checkpoints, on the ground of its room or in the middle of the rings.</summary>
	public List<Vector3> Gates { get; set; } = new List<Vector3>();
	/// <summary>The way each ring looks, in degrees.</summary>
	public List<float> Rings { get; set; } = new List<float>();
	/// <summary>Null: no assembled track.</summary>
	public RaceTrack Track { get; set; }
	/// <summary>Where each car starts, by place on the grid; empty on an assembled track, which keeps its road free for them.</summary>
	public List<RaceSpot> Grid { get; set; } = new List<RaceSpot>();
	/// <summary>What everyone rides: "Car", "Motorbike"...</summary>
	public string Vehicle { get; set; } = "Car";
	public int Laps { get; set; } = 3;
	/// <summary>SteamIDs of who waits for the start; the first one may start the race.</summary>
	public List<string> Queue { get; set; } = new List<string>();
	public Dictionary<string, RacePlayer> In { get; set; } = new Dictionary<string, RacePlayer>();
	/// <summary>For MatchOver: minus their place as they finish, gone home since or not.</summary>
	public Dictionary<string, int> Scores { get; set; } = new Dictionary<string, int>();
	/// <summary>What its creator chose: the time of day (SkyFields), and all of it again for the next one.</summary>
	public Dictionary<string, string> Options { get; set; }
	/// <summary>The race this one follows, "": none. Its racers find each other here.</summary>
	public string Follows { get; set; } = "";
	/// <summary>Bots come until there are this many racers.</summary>
	public int Fill { get; set; }
	public List<RacePlayer> Bots { get; set; } = new List<RacePlayer>();
	/// <summary>End of the lobby, of the grid or of the race (RealTime).</summary>
	public float Until { get; set; }
	/// <summary>RealTime of GO; a double: a lap time needs hundredths, also after a week of uptime.</summary>
	public double GoAt { get; set; }
	public int Count { get; set; } = 4;
	public bool Finished { get; set; }
	/// <summary>Who finished first, a player or a bot.</summary>
	public string Winner { get; set; } = "";
	/// <summary>Racers who finished, those who left since too.</summary>
	public int Places { get; set; }
}

public class Race : RustPlugin
{
	const string Accent = "#ccff00";
	/// <summary>Followed by a number from 1: one color each.</summary>
	const string CarName = "Race Catamount";
	const string ByCar = "Car";
	/// <summary>Vehicles of the Workshop addons, named as there: each is offered while its addon (Rust + the name) runs.</summary>
	static readonly string[] Extras = new string[] { "Motorbike", ByCopter };
	const string ByCopter = "Minicopter";
	static readonly string[] Paints = new string[] { "#a01810", "#1840a0", "#c89610", "#187830", "#c8c8c8", "#6a2090", "#d05a10", "#1890a0" };
	/// <summary>The same on the scoreboard, light enough to read.</summary>
	static readonly string[] Inks = new string[] { "#ff5a50", "#6a9cff", "#ffd23c", "#50dc70", "#ffffff", "#c878ff", "#ff9040", "#40dcf0" };
	const int MostPoints = 60;
	const float M = 39.37f;
	/// <summary>From the middle of an assembled track to its side walls.</summary>
	const float HalfRoad = 6f;
	const float LongestTrack = 1500f;
	/// <summary>Free road before the start line, for the grid.</summary>
	const float GridRoad = 60f;
	/// <summary>Meters of road a car needs to clear a jump from a standstill: no checkpoint, where cars are put back, is nearer to a ramp.</summary>
	const float RunUp = 40f;
	/// <summary>How much harder the engine of a race car pulls with its boost (the Catamount of the island: 1.5), and the gauge in seconds.</summary>
	const float BoostPower = 2f;
	const float BoostSeconds = 4f;
	const float BoostRefill = 15f;
	/// <summary>Of a full gauge, at each checkpoint; an emptied one works again from there.</summary>
	const float BoostAtGate = 0.25f;
	const string PieceHelp = "straight 5-300 (meters), curve 10-180 15-100 (degrees, minus for the right, then radius), ramp 8-20 0.5-4 (degrees, height), landing 8-20 0.5-4 1-12 (degrees, height, meters of air before it), barrier left or right, fork then the pieces of the long way, or then those of the short way, join";
	/// <summary>The tracks that come with the plugin, both on the same plain. A car put back at the checkpoint before a ramp leaves it at
	/// 19 m/s and lands on the slope, as from 14 to 27 m/s; the jump of the shortcut takes 18 m/s (tools/tests/test_race_tracks.py).</summary>
	const string EasyLoop = "straight 50; curve 90 22; straight 10; curve 90 22; straight 110; curve 90 22; straight 10; curve 90 22; straight 60";
	/// <summary>Two forks: four bends or a jump over 9 m, then four bends or a slalom between barriers.</summary>
	const string RampRun = "straight 62; curve 60 30; straight 55; ramp 10 2; landing 10 2 4; straight 30; curve -35 40; curve 35 40; straight 20; curve 120 24; straight 34; fork; curve -90 25; straight 14; curve 90 25; straight 20; curve 90 25; straight 14; curve -90 25; or; straight 52; ramp 12 2.5; landing 12 2.5 9; straight 35.5; join; straight 90; curve 90 28; straight 30; fork; curve 90 22; straight 14; curve -90 22; straight 16; curve -90 22; straight 14; curve 90 22; or; straight 20; barrier left; straight 28; barrier right; straight 28; barrier left; straight 28; join; straight 21.6; curve 90 28; straight 6; curve 40 30; curve -40 30; straight 30.9";
	/// <summary>A lap around the middle of a real stretch of the island's road (RoadFootprintData), past the barn, then back through the woods: no
	/// slope over 15 %, no tree, rock or fence nearer than 5.5 m (worked out from the terrain and the scene).</summary>
	const string BarnRoad = "20579,-6507; 20918,-7637; 21621,-8563; 22759,-8816; 23937,-8750; 25117,-8697; 26292,-8805; 27467,-8928; 28644,-8871; 29788,-8588; 30794,-7981; 31560,-7086; 32180,-6081; 32736,-4270; 32168,-3130; 30527,-2834; 29296,-2877; 28599,-2675; 27897,-2016; 27019,-1809; 25333,-1830; 23631,-1303; 22632,-1669; 22029,-2362; 21408,-2848; 20418,-4164; 20383,-5344";
	const string BarnBlocks = "tires left 140; tires right 168; container right 245; spools both 280; tires left 350; tires right 378; container left 470; spools both 590; tires right 655; tires left 697";
	/// <summary>Models of the island: a wall 9.7 m long (sunk, 1.1 m shows), a wall 33 m long and 5.8 m high (laid down: half the width of a ramp), tires.</summary>
	const string SideWall = "models/legacy/concretewall2/concretewall2.vmdl";
	const string Slab = "models/legacy/concretewall1/concretewall1.vmdl";
	const string Tires = "models/legacy/tirestack1/tirestack1.vmdl";
	/// <summary>9.8 m long and 3.6 m wide; 2.4 m wide.</summary>
	const string Container = "models/legacy/containerredclosed/containerredclosed.vmdl";
	const string Spool = "models/legacy/spool_a1_01/spool_a1_01.vmdl";
	/// <summary>A metal pillar 4 m long: eight of them, made 1.7 times longer, are a ring 16 m wide.</summary>
	const string Pillar = "models/legacy/metal_pillar/metal_pillar.vmdl";
	const float RingMeters = 8f;

	public override string Description => "Car races on the server's circuits: checkpoints, laps and records, alone or together. /race";

	RaceConfig _config;
	RaceData _data;
	readonly List<RaceMatch> _matches = new List<RaceMatch>();
	int _lastId;
	/// <summary>SteamID → the card that player sees: sent again only when it changes.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>RealTime of the last call for players.</summary>
	float _saidAt = -1000f;
	/// <summary>The circuit an admin is making, and who.</summary>
	RaceCircuit _draft;
	string _draftBy = "";
	int _ticks;
	/// <summary>SteamID → the last public race they ran to its end.</summary>
	readonly Dictionary<string, RaceMatch> _played = new Dictionary<string, RaceMatch>();
	/// <summary>What a race can be run with on this server.</summary>
	readonly List<string> _vehicles = new List<string> { ByCar };
	readonly List<string> _names = new List<string> { "Bones", "Rusty", "Viper", "Gravel", "Moose", "Ghost", "Dagger", "Tank", "Pixel", "Scrap", "Wolf", "Nails" };

	public override string TileNote( RustPlayer player )
	{
		var racing = 0;
		var waiting = 0;
		foreach ( var m in _matches )
		{
			racing += m.In.Count;
			waiting += m.Queue.Count;
		}
		return waiting > 0 ? $"{waiting} waiting" : racing > 0 ? $"{racing} racing" : "";
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<RaceConfig>();
		_config.GateMeters = Math.Clamp( _config.GateMeters, 4f, 12f );   // checkpoints are 25 m apart at least
		_config.MaxRacers = Math.Clamp( _config.MaxRacers, 1, 30 );
		_config.RingHeight = Math.Clamp( _config.RingHeight, RingMeters + 2f, 120f );   // minicopters fly up to 175 m
		_data = LoadData<RaceData>();
		for ( var i = 0; i < Paints.Length; i++ )
		{
			DefineVehicle( new PluginVehicle { Name = $"{CarName} {i + 1}", Base = "Catamount", Skin = "none", Paint = $"catamount_body={Paints[i]}", Boost = BoostPower, NoSeats = true, NoStorages = true } );
			WorldVehicles( new PluginWorldVehicle { Vehicle = $"{CarName} {i + 1}", Count = 0 } );   // none along the roads
		}
		ReadMaps();
		foreach ( var circuit in _data.Circuits )
		{
			if ( circuit.Pieces.Count == 0 ) continue;
			var why = Measure( circuit );   // the file may have been edited
			if ( why != "" ) Log.Warning( $"[Race] {circuit.Name}: {why}" );
		}
		if ( _data.Deliveries < 2 )
		{
			// the first Ramp Run gives way, with its records; one that an admin made or deleted is left alone
			var renewed = !_data.Delivered;
			for ( var i = _data.Circuits.Count - 1; i >= 0; i-- )
			{
				var old = _data.Circuits[i];
				if ( old.Name != "Ramp Run" || old.Pieces.Count == 0 || old.At.Distance( new Vector3( 25000f, 60551f, 5195f ) ) > 1f ) continue;
				_data.Circuits.RemoveAt( i );
				renewed = true;
			}
			if ( !_data.Delivered ) Deliver( new RaceCircuit { Name = "Easy Loop", Pieces = Split( EasyLoop ), At = new Vector3( 24803f, 61732f, 5167f ), Yaw = 90f } );
			if ( renewed ) Deliver( new RaceCircuit { Name = "Ramp Run", Pieces = Split( RampRun ), At = new Vector3( 23750f, 71750f, 4947f ), Yaw = 195f } );
			var road = new List<Vector3>();
			foreach ( var point in BarnRoad.Split( ';' ) ) road.Add( Vector3.Parse( point.Trim() + ",5337" ) );
			Deliver( new RaceCircuit { Name = "Barn Road", Pieces = Split( BarnBlocks ), Road = road } );
			_data.Delivered = true;
			_data.Deliveries = 2;
			SaveData( _data );
		}
		AddCommand( "race", OnCommand, "Car races", false, "join | leave | reset" );
		AddTile( new PluginTile { Label = "Race", Command = "/race", Icon = "sports_score", Category = "Play", Description = "Car races" } );
		List();
		foreach ( var p in Players.ToList() ) GiveOld( p );
		Sweep();
		Every( 0.2f, Tick );   // a car covers 6 m in that time: a second would miss a checkpoint
		After( 30f, Sweep );
		After( 1f, Addons );   // they load after this plugin; every plugin starts again when one comes or goes
	}

	/// <summary>The vehicles of the addons that run here, with nothing to ride along or to carry.</summary>
	void Addons()
	{
		foreach ( var name in Extras )
		{
			if ( !HasPlugin( "Rust" + name ) ) continue;
			DefineVehicle( new PluginVehicle { Name = $"Race {name}", Base = name, NoSeats = true, NoStorages = true } );
			WorldVehicles( new PluginWorldVehicle { Vehicle = $"Race {name}", Count = 0 } );
			_vehicles.Add( name );
		}
		if ( _vehicles.Count > 1 ) List();
	}

	bool IsRaceCar( Vehicle car )
	{
		if ( car.Name.StartsWith( CarName ) ) return true;
		foreach ( var name in Extras ) if ( car.Name == $"Race {name}" ) return true;
		return false;
	}

	/// <summary>Race cars on the island: an older version of this plugin made them there, and a crash left them in the world's save.</summary>
	void Sweep()
	{
		foreach ( var car in Vehicles.ToList() ) if ( IsRaceCar( car ) && RoomOf( car.GameObject ) == null ) RemoveVehicle( car );
	}

	/// <summary>The race this player drives in, null: none. Out of the room by something else, they already have their own things: not emptied again.</summary>
	RaceMatch MatchOf( RustPlayer p )
	{
		if ( p == null ) return null;
		foreach ( var m in _matches ) if ( m.In.ContainsKey( p.SteamId ) && m.Room.Has( p ) ) return m;
		return null;
	}

	/// <summary>The race this player waits for.</summary>
	RaceMatch QueueOf( string id )
	{
		foreach ( var m in _matches ) if ( m.Queue.Contains( id ) ) return m;
		return null;
	}

	/// <summary>The race whose room this player is in, to drive or to watch.</summary>
	RaceMatch SeenBy( RustPlayer p )
	{
		var room = RoomOf( p );
		if ( room == null ) return null;
		foreach ( var m in _matches ) if ( m.Room == room ) return m;
		return null;
	}

	string NameOf( RacePlayer f ) => f.P != null ? f.P.DisplayName : f.Bot;
	/// <summary>Who races, and who watches.</summary>
	List<RustPlayer> Audience( RaceMatch m )
	{
		var all = m.Room.Players;
		foreach ( var p in m.Room.Watchers ) if ( !all.Contains( p ) ) all.Add( p );
		return all;
	}

	/// <summary>Players and bots.</summary>
	List<RacePlayer> All( RaceMatch m )
	{
		var list = new List<RacePlayer>( m.In.Values );
		list.AddRange( m.Bots );
		return list;
	}
	string NameOf( string id ) => _data.Names.ContainsKey( id ) ? _data.Names[id] : "Unknown";
	string Short( string name ) => (name.Length > 16 ? name.Substring( 0, 16 ) : name).Replace( "|", " " );
	float Clock( RaceMatch m ) => (float)(RealTime.NowDouble - m.GoAt);
	/// <summary>Checkpoints from GO to the finish, the start included.</summary>
	int Total( RaceMatch m ) => m.Gates.Count * m.Laps + 1;
	Vector3 Gate( RaceMatch m, int passed ) => m.Gates[passed % m.Gates.Count];
	string LapsOf( RaceMatch m ) => (m.Laps == 1 ? "1 lap" : $"{m.Laps} laps") + (m.Vehicle == ByCar ? "" : $", {m.Vehicle.ToLowerInvariant()}");
	/// <summary>The circuit of a race, with the vehicle when it is not the car: records are kept for each.</summary>
	string TrackOf( RaceMatch m ) => m.Vehicle == ByCar ? m.Circuit.Name : $"{m.Circuit.Name} ({m.Vehicle.ToLowerInvariant()})";
	/// <summary>With its number: the window only sends letters and digits, two names could look the same.</summary>
	const string AnyCircuit = "Random circuit";
	string LabelOf( int index ) => $"{index + 1}. {_data.Circuits[index].Name}";

	string Lap( float seconds )
	{
		var hundredths = (int)(seconds * 100f);
		return $"{hundredths / 6000}:{hundredths / 100 % 60:00}.{hundredths % 100:00}";
	}

	/// <summary>SteamID → best lap of a circuit with that vehicle.</summary>
	Dictionary<string, float> Records( RaceCircuit circuit, string vehicle )
	{
		if ( vehicle == ByCar ) return circuit.Best;
		if ( !circuit.Others.ContainsKey( vehicle ) ) circuit.Others[vehicle] = new Dictionary<string, float>();
		return circuit.Others[vehicle];
	}

	/// <summary>SteamIDs of the best laps, the fastest first.</summary>
	List<string> Fastest( Dictionary<string, float> laps, int count )
	{
		var ranked = new List<string>();
		var left = new List<string>( laps.Keys );
		while ( ranked.Count < count && left.Count > 0 )
		{
			var best = left[0];
			foreach ( var id in left ) if ( laps[id] < laps[best] ) best = id;
			left.Remove( best );
			ranked.Add( best );
		}
		return ranked;
	}

	// ------------------------------------------------------------------ the Games window

	/// <summary>The tracks of MapMaker are circuits like the others; one whose checkpoints moved loses its records.</summary>
	void ReadMaps()
	{
		var told = CallPlugin( "MapMaker", "maps", "race" );
		if ( told == null ) return;   // not running: the records wait for it
		var names = new List<string>( told.Split( '\n', StringSplitOptions.RemoveEmptyEntries ) );
		for ( var i = _data.Circuits.Count - 1; i >= 0; i-- )
			if ( _data.Circuits[i].Map && !names.Contains( _data.Circuits[i].Name ) ) { _data.Shelved.Add( _data.Circuits[i] ); _data.Circuits.RemoveAt( i ); }
		for ( var i = _data.Shelved.Count - 1; i >= 0; i-- )
			if ( names.Contains( _data.Shelved[i].Name ) ) { _data.Circuits.Add( _data.Shelved[i] ); _data.Shelved.RemoveAt( i ); }
		foreach ( var name in names )
		{
			var points = new List<Vector3>();
			foreach ( var t in PluginMap.Read( CallPlugin( "MapMaker", "places", name ) ) ) if ( t.Type == "checkpoint" ) points.Add( new Vector3( t.X, t.Y, t.Z ) );
			var known = MapCircuit( name );
			var same = known != null && known.Points.Count == points.Count;
			for ( var i = 0; same && i < points.Count; i++ ) if ( known.Points[i].Distance( points[i] ) > 1f ) same = false;
			if ( same ) continue;
			if ( known != null ) _data.Circuits.Remove( known );
			_data.Circuits.Add( new RaceCircuit { Name = name, Points = points, Map = true } );
		}
		SaveData( _data );
	}

	RaceCircuit MapCircuit( string name )
	{
		foreach ( var c in _data.Circuits ) if ( c.Map && c.Name == name ) return c;
		return null;
	}

	/// <summary>The races in the Games window, with the circuits of now.</summary>
	void List()
	{
		var fields = new List<PluginMenuField>();
		if ( _data.Circuits.Count > 0 )
		{
			var circuit = new PluginMenuField { Id = "circuit", Label = "Circuit", Type = "choice", Value = LabelOf( 0 ) };
			for ( var i = 0; i < _data.Circuits.Count; i++ ) circuit.Options.Add( LabelOf( i ) );
			if ( _data.Circuits.Count > 1 ) circuit.Options.Add( AnyCircuit );
			fields.Add( circuit );
		}
		fields.Add( new PluginMenuField { Id = "laps", Label = "Laps", Type = "slider", Min = 1f, Max = 5f, Value = "3" } );
		fields.Add( new PluginMenuField { Id = "bots", Label = "Bots", Hint = "They come until there are this many racers", Type = "slider", Min = 0, Max = Math.Min( _names.Count, _config.MaxRacers ), Value = _config.Bots.ToString() } );
		fields.AddRange( SkyFields() );
		// last: the words of a typed command keep their places
		if ( _vehicles.Count > 1 ) fields.Add( new PluginMenuField { Id = "vehicle", Label = "Vehicle", Hint = _vehicles.Contains( ByCopter ) ? "Minicopter: rings to fly through, no bots" : "", Type = "choice", Value = ByCar, Options = new List<string>( _vehicles ) } );
		ListGame( new PluginGameInfo
		{
			Title = "Race", Command = "race", Icon = "sports_score", Color = Accent, Description = "Your car waits on the grid. You lose nothing, and come back where you were.",
			PlayersCreate = _config.PlayersCreate, MaxMatches = _config.MaxMatches, Fields = fields, MinPlayers = 1, MaxPlayers = _config.MaxRacers,
			Pages = new List<PluginTile>
			{
				new PluginTile { Label = "Start now", Icon = "play_arrow", Command = "/race start", Description = "For who opened the race, alone or with others" },
				new PluginTile { Label = "Reset my car", Icon = "restart_alt", Command = "/race reset", Description = "Back at the last checkpoint" },
				new PluginTile { Label = "Best laps", Icon = "timer", Command = "/race circuits" },
				new PluginTile { Label = "Stop", Icon = "stop", Command = "/race stop", Description = "The race you are in or watch, else all of them", AdminOnly = true },
			},
		} );
	}

	public override List<PluginMatch> Matches( RustPlayer player )
	{
		var list = new List<PluginMatch>();
		foreach ( var m in _matches )
		{
			var waits = m.State == "lobby";
			list.Add( new PluginMatch { Id = m.Id, Mode = LapsOf( m ), Place = m.Circuit.Name, State = waits ? "waiting" : "racing" + (m.Bots.Count == 0 ? "" : m.Bots.Count == 1 ? ", 1 bot" : $", {m.Bots.Count} bots"), Players = waits ? m.Queue.Count : m.In.Count, MaxPlayers = _config.MaxRacers,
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
		if ( _data.Circuits.Count == 0 ) { Reply( player, "No circuit yet: an admin makes one with /race new <name>." ); return; }
		_lastId++;
		var m = new RaceMatch { Id = _lastId.ToString(), Private = isPrivate, Circuit = _data.Circuits[0], Until = RealTime.Now + (isPrivate ? 180f : _config.LobbySeconds), Options = options, Fill = _config.Bots };
		for ( var i = 0; i < _data.Circuits.Count; i++ ) if ( LabelOf( i ) == options["circuit"] ) m.Circuit = _data.Circuits[i];
		if ( options["circuit"] == AnyCircuit ) m.Circuit = _data.Circuits[Game.Random.Int( 0, _data.Circuits.Count - 1 )];
		if ( m.Circuit.Map && !HasPlugin( "MapMaker" ) ) { Reply( player, "This track needs the MapMaker plugin." ); return; }
		if ( m.Circuit.Points.Count < 2 ) { Reply( player, $"{m.Circuit.Name} cannot be raced: an admin must put its pieces right." ); return; }
		string laps = options["laps"];   // a typed word: the script engine wants it for an out argument
		int n;
		if ( int.TryParse( laps, out n ) ) m.Laps = n;
		string fill = options["bots"];
		if ( int.TryParse( fill, out n ) ) m.Fill = n;
		if ( options.ContainsKey( "vehicle" ) && _vehicles.Contains( options["vehicle"] ) ) m.Vehicle = options["vehicle"];
		if ( m.Vehicle == ByCopter ) m.Fill = 0;   // bots drive, they do not fly
		if ( Players.Count() == 1 ) m.Until = RealTime.Now + 5f;   // nobody to wait for
		_matches.Add( m );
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
			CheckDone( m );
		}
		else if ( LeaveQueue( player.SteamId ) )
		{
			Lobby();
			Reply( player, "You left the lobby." );
		}
		else Reply( player, "You are not racing." );
	}

	// ------------------------------------------------------------------ commands

	/// <summary>The circuit of a number typed or clicked (from 1); null when there is none.</summary>
	RaceCircuit CircuitOf( string number )
	{
		int n = 0;
		if ( !int.TryParse( number, out n ) || n < 1 || n > _data.Circuits.Count ) return null;
		return _data.Circuits[n - 1];
	}

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "join" ) PlayGame( p );
		else if ( what == "leave" ) OnMatchLeave( p );
		else if ( what == "reset" ) ResetCommand( p );
		else if ( what == "start" ) StartCommand( p );
		else if ( what == "again" ) Again( p );
		else if ( what == "circuits" ) CircuitsMenu( p );
		else if ( what == "circuit" && CircuitOf( cmd.Arg( 1 ) ) != null ) CircuitMenu( p, CircuitOf( cmd.Arg( 1 ) ) );
		else if ( what == "" || !IsAdmin( p ) ) ShowGames( p );
		else if ( what == "new" ) NewCircuit( p, cmd.Args );
		else if ( what == "point" ) AddPoint( p );
		else if ( what == "piece" ) AddPiece( p, cmd.Args );
		else if ( what == "save" ) SaveCircuit( p );
		else if ( what == "delete" )
		{
			var circuit = CircuitOf( cmd.Arg( 1 ) );
			if ( circuit == null ) { Reply( p, "Which one? /race delete <number>, as in /race circuits." ); return; }
			_data.Circuits.Remove( circuit );
			SaveData( _data );
			List();
			Reply( p, $"{circuit.Name} is deleted, with its records." );
		}
		else if ( what == "stop" ) StopCommand( p );
		else ShowGames( p );
	}

	void StopCommand( RustPlayer p )
	{
		var own = SeenBy( p );
		if ( own == null ) own = QueueOf( p.SteamId );
		var stopped = false;
		foreach ( var m in _matches.ToList() )
		{
			if ( (own != null && own != m) || m.State == "over" ) continue;
			if ( m.State == "lobby" ) _matches.Remove( m );
			else End( m );
			stopped = true;
		}
		if ( stopped ) Lobby();
		else Reply( p, "No race now." );
	}

	/// <summary>The same race once more: who says yes first opens it, the others join them.</summary>
	void Again( RustPlayer p )
	{
		if ( !_played.ContainsKey( p.SteamId ) || MatchOf( p ) != null || QueueOf( p.SteamId ) != null ) { ShowGames( p ); return; }
		var last = _played[p.SteamId];
		foreach ( var m in _matches ) if ( m.Follows == last.Id && m.State == "lobby" && m.Queue.Count < _config.MaxRacers ) { Join( p, m ); return; }
		if ( _matches.Count >= _config.MaxMatches ) { Reply( p, "Too many races are running, try again later." ); return; }
		OnMatchCreate( p, last.Options, false );
		var next = QueueOf( p.SteamId );
		if ( next != null ) next.Follows = last.Id;
	}

	void CircuitsMenu( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Best laps", Icon = "timer", Color = Accent, Text = _data.Circuits.Count == 0 ? "No circuit yet: an admin makes one with /race new <name>." : "" };
		for ( var i = 0; i < _data.Circuits.Count; i++ )
		{
			var circuit = _data.Circuits[i];
			var first = Fastest( circuit.Best, 1 );
			menu.Buttons.Add( new PluginMenuButton { Label = LabelOf( i ), Description = first.Count == 0 ? "No lap yet" : $"Record by {NameOf( first[0] )}", Icon = "sports_score",
				Note = first.Count == 0 ? "" : Lap( circuit.Best[first[0]] ), Command = $"/race circuit {i + 1}" } );
		}
		menu.Buttons.Add( new PluginMenuButton { Label = "Back", Icon = "arrow_back", Command = "/race" } );
		ShowMenu( p, menu );
	}

	void CircuitMenu( RustPlayer p, RaceCircuit circuit )
	{
		if ( circuit.Points.Count == 0 ) { Reply( p, $"{circuit.Name}: {Measure( circuit )}" ); return; }
		var meters = 0;
		for ( var i = 0; i < circuit.Points.Count; i++ ) meters += Meters( circuit.Points[i], circuit.Points[(i + 1) % circuit.Points.Count] );
		if ( circuit.Pieces.Count > 0 ) meters = (int)Lay( circuit ).Meters;
		var menu = new PluginMenu { Title = circuit.Name, Icon = "sports_score", Color = Accent, Text = $"Starts in {MapCell( circuit.Points[0] )}." };
		menu.Stats.Add( new PluginMenuStat { Label = "Lap", Value = $"{meters:#,0} m", Icon = "route", Color = Accent } );
		menu.Stats.Add( new PluginMenuStat { Label = "Checkpoints", Value = circuit.Points.Count.ToString(), Icon = "flag", Color = Accent } );
		menu.Stats.Add( new PluginMenuStat { Label = "My best", Value = circuit.Best.ContainsKey( p.SteamId ) ? Lap( circuit.Best[p.SteamId] ) : "-", Icon = "timer", Color = "#ffd200" } );
		// also those of an addon that does not run now
		var vehicles = new List<string> { ByCar };
		vehicles.AddRange( circuit.Others.Keys );
		foreach ( var vehicle in vehicles )
		{
			var laps = Records( circuit, vehicle );
			if ( vehicle != ByCar && laps.ContainsKey( p.SteamId ) ) menu.Stats.Add( new PluginMenuStat { Label = $"My best, {vehicle.ToLowerInvariant()}", Value = Lap( laps[p.SteamId] ), Icon = "timer", Color = "#ffd200" } );
			var rank = 0;
			foreach ( var id in Fastest( laps, 8 ) )
			{
				rank++;
				menu.Buttons.Add( new PluginMenuButton { Group = vehicle == ByCar ? "Best laps" : $"Best laps, {vehicle.ToLowerInvariant()}", Label = $"{rank}. {NameOf( id )}", Note = Lap( laps[id] ), Icon = rank == 1 ? "emoji_events" : "timer", Color = rank == 1 ? "#ffd200" : "",
					Selected = id == p.SteamId } );
			}
		}
		menu.Buttons.Add( new PluginMenuButton { Label = "Back", Icon = "arrow_back", Command = "/race circuits" } );
		ShowMenu( p, menu );
	}

	// ------------------------------------------------------------------ circuits (admins)

	string Title( string name )
	{
		name = name.Replace( "<", "" ).Replace( ">", "" ).Trim();
		return name.Length > 24 ? name.Substring( 0, 24 ) : name;
	}

	void NewCircuit( RustPlayer p, string[] args )
	{
		var name = "";
		for ( var i = 1; i < args.Length; i++ ) name += (i > 1 ? " " : "") + args[i];
		name = Title( name );
		if ( name == "" ) { Reply( p, "Give it a name: /race new <name>" ); return; }
		ClearDraft();
		_draft = new RaceCircuit { Name = name };
		_draftBy = p.SteamId;
		Reply( p, $"<color={Accent}>{name}</color>: go to the start line, facing the race, and type /race point. On flat ground, /race piece straight 50 assembles a track instead." );
	}

	void AddPoint( RustPlayer p )
	{
		if ( _draft == null || _draftBy != p.SteamId ) { Reply( p, "Start with /race new <name>." ); return; }
		if ( _draft.Pieces.Count > 0 ) { Reply( p, "This track is made of pieces, which set its checkpoints." ); return; }
		var count = _draft.Points.Count;
		if ( count >= MostPoints ) { Reply( p, $"{MostPoints} checkpoints is the most. /race save" ); return; }
		if ( count > 0 && Meters( _draft.Points[count - 1], p.WorldPosition ) < 25 ) { Reply( p, "Too close to the last one: 25 m at least." ); return; }
		_draft.Points.Add( p.WorldPosition );
		SetMarker( p, $"draft{count}", p.WorldPosition + Vector3.Up * 60f, count == 0 ? "Start" : $"{count}", "flag", Accent );
		Reply( p, count == 0 ? "Start line set. Drive, and /race point at each checkpoint." : $"Checkpoint {count} set. /race save to finish: the lap closes at the start line." );
	}

	/// <summary>"/race piece straight 50", or several with ";" between them; "/race piece undo" takes the last one away.</summary>
	void AddPiece( RustPlayer p, string[] args )
	{
		if ( _draft == null || _draftBy != p.SteamId ) { Reply( p, "Start with /race new <name>." ); return; }
		if ( _draft.Points.Count > 0 ) { Reply( p, "This circuit has checkpoints: /race new <name> for a track of pieces." ); return; }
		if ( _draft.Pieces.Count == 0 )
		{
			_draft.At = p.WorldPosition;
			_draft.Yaw = p.Controller.EyeAngles.yaw;
		}
		var words = "";
		for ( var i = 1; i < args.Length; i++ ) words += args[i] + " ";
		var pieces = new List<string>( _draft.Pieces );
		if ( words.Trim().ToLowerInvariant() != "undo" ) pieces.AddRange( Split( words ) );
		else if ( pieces.Count > 0 ) pieces.RemoveAt( pieces.Count - 1 );
		var track = Lay( new RaceCircuit { Pieces = pieces, At = _draft.At, Yaw = _draft.Yaw } );
		if ( track.Error != "" ) { Reply( p, track.Error ); return; }
		_draft.Pieces = pieces;
		SetMarker( p, "draft0", _draft.At + Vector3.Up * 60f, "Start", "flag", Accent );
		SetMarker( p, "draft1", track.Spots[track.Spots.Count - 1].At + Vector3.Up * 60f, "End", "flag", Accent );
		Reply( p, $"{pieces.Count} pieces, {(int)track.Meters} m. " + (track.Open == "" ? "The lap is closed: /race save" : track.Open) );
	}

	void SaveCircuit( RustPlayer p )
	{
		if ( _draft == null || _draftBy != p.SteamId ) { Reply( p, "Start with /race new <name>." ); return; }
		if ( _draft.Pieces.Count > 0 )
		{
			var why = Keep( _draft );
			Reply( p, why != "" ? why : $"<color={Accent}>{_draft.Name}</color> is ready. /race to try it." );
			if ( why == "" ) ClearDraft();
			return;
		}
		var count = _draft.Points.Count;
		// a last checkpoint on the start line: the lap closes there by itself
		if ( count > 1 && Meters( _draft.Points[0], _draft.Points[count - 1] ) < 25 )
		{
			count--;
			_draft.Points.RemoveAt( count );
			RemoveMarker( p, $"draft{count}" );
		}
		if ( count < 2 ) { Reply( p, "Two checkpoints at least." ); return; }
		for ( var i = _data.Circuits.Count - 1; i >= 0; i-- )
		{
			if ( _data.Circuits[i].Name != _draft.Name ) continue;
			_data.Circuits.RemoveAt( i );   // a new track: its old records mean nothing
		}
		_data.Circuits.Add( _draft );
		SaveData( _data );
		List();
		Reply( p, $"<color={Accent}>{_draft.Name}</color> is ready. /race to try it." );
		ClearDraft();
	}

	void ClearDraft()
	{
		foreach ( var p in Players )
			if ( p.SteamId == _draftBy && _draft != null )
				for ( var i = 0; i < Math.Max( 2, _draft.Points.Count ); i++ ) RemoveMarker( p, $"draft{i}" );
		_draft = null;
		_draftBy = "";
	}

	// ------------------------------------------------------------------ assembled tracks

	List<string> Split( string pieces )
	{
		while ( pieces.Contains( "  " ) ) pieces = pieces.Replace( "  ", " " );
		var list = new List<string>();
		foreach ( var part in pieces.Split( ';' ) ) if ( part.Trim() != "" ) list.Add( part.Trim().ToLowerInvariant() );
		return list;
	}

	void Deliver( RaceCircuit track )
	{
		foreach ( var circuit in _data.Circuits ) if ( circuit.Name == track.Name ) return;
		var why = Keep( track );
		if ( why != "" ) Log.Warning( $"[Race] {track.Name}: {why}" );
	}

	/// <summary>Its checkpoints from its pieces; why it is not a lap, "" when it is one.</summary>
	string Measure( RaceCircuit circuit )
	{
		var track = Lay( circuit );
		circuit.Points = new List<Vector3>();
		if ( track.Error != "" || track.Open != "" ) return track.Error + track.Open;
		foreach ( var gate in track.Gates ) circuit.Points.Add( track.Spots[gate].At );
		return "";
	}

	/// <summary>Saves an assembled track, in the place of the one of that name; "", or why not. The same track again keeps its records.</summary>
	string Keep( RaceCircuit track )
	{
		var why = Measure( track );
		if ( why != "" ) return why;
		for ( var i = _data.Circuits.Count - 1; i >= 0; i-- )
		{
			var old = _data.Circuits[i];
			if ( old.Name != track.Name ) continue;
			if ( old.At == track.At && old.Yaw == track.Yaw && string.Join( ";", old.Pieces ) == string.Join( ";", track.Pieces ) ) return "";
			_data.Circuits.RemoveAt( i );
		}
		_data.Circuits.Add( track );
		SaveData( _data );
		List();
		return "";
	}

	/// <summary>Another plugin adds a track: CallPlugin( "Race", "track", name, "x,y,z" of the start line, its yaw, "straight 50; curve 90 22; ..." ). "ok", or why not.</summary>
	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "mapschanged" ) { ReadMaps(); List(); }
		if ( method == "grid" ) return Fits( args );
		if ( method == "start" && args.Length > 0 ) foreach ( var m in _matches ) if ( m.Id == args[0] && m.State == "lobby" ) m.Until = RealTime.Now;
		if ( method != "track" ) return null;
		float yaw = 0f;
		if ( args.Length < 4 || Title( args[0] ) == "" || !float.TryParse( args[2], out yaw ) ) return "Give a name, a position, a yaw and the pieces.";
		var at = Vector3.Parse( args[1] );
		if ( at == Vector3.Zero ) return "The position is x,y,z.";
		var why = Keep( new RaceCircuit { Name = Title( args[0] ), At = at, Yaw = yaw, Pieces = Split( args[3] ) } );
		return why == "" ? "ok" : why;
	}

	/// <summary>MapMaker asks how many cars, up to a number, fit behind the start line of a map it builds: CallPlugin( "Race", "grid", id of the room, "x,y,z" of the
	/// start line, of the next checkpoint, the number ).</summary>
	string Fits( string[] args )
	{
		int id = 0;
		int wanted = 0;
		if ( args.Length < 4 || !int.TryParse( args[0], out id ) || !int.TryParse( args[3], out wanted ) || FindRoom( id ) == null ) return null;
		var m = new RaceMatch { Room = FindRoom( id ), Circuit = new RaceCircuit { Map = true } };
		m.Gates.Add( Vector3.Parse( args[1] ) );
		m.Gates.Add( Vector3.Parse( args[2] ) );
		Behind( m, wanted );
		return m.Grid.Count.ToString();
	}

	/// <summary>A number of a piece; -1000 when it is missing, not a number or out of bounds.</summary>
	float Size( string[] words, int index, float min, float max )
	{
		float n = 0f;
		if ( index >= words.Length || !float.TryParse( words[index], out n ) || !(n >= min && n <= max) ) return -1000f;
		return n;
	}

	/// <summary>The way round a circuit of pieces, with its short one when it forks, or along a road. Flat, at the height of the start line: Grounded
	/// puts it on the ground.</summary>
	RaceTrack Lay( RaceCircuit circuit )
	{
		var track = circuit.Road.Count > 0 ? Along( circuit ) : Assemble( circuit.Pieces, circuit.At, circuit.Yaw, false );
		if ( track.Error != "" || track.Open != "" ) return track;
		if ( circuit.Pieces.Contains( "fork" ) ) Shorten( track, Assemble( circuit.Pieces, circuit.At, circuit.Yaw, true ) );
		KeepOff( track );
		if ( track.Short != null ) KeepOff( track.Short );
		return track;
	}

	/// <summary>Joins the two ways round. Only the checkpoints that both pass are left, with one at least between two forks: there a car is found
	/// again whatever way it took.</summary>
	void Shorten( RaceTrack track, RaceTrack cut )
	{
		if ( cut.Error != "" || cut.Open != "" ) { track.Open = $"The short way: {cut.Error}{cut.Open}"; return; }
		var both = new List<int>();
		var same = new List<int>();
		foreach ( var gate in track.Gates )
			foreach ( var other in cut.Gates )
				if ( track.Spots[gate].At.Distance( cut.Spots[other].At ) < M ) { both.Add( gate ); same.Add( other ); }
		track.Gates = both;
		cut.Gates = same;
		track.Short = cut;
		if ( both.Count < 2 ) { track.Open = NoGate; return; }
		var fork = 0;   // the last one, until a checkpoint comes
		for ( var i = 0; i < track.Spots.Count; i++ )
		{
			if ( both.Contains( i ) ) fork = 0;
			if ( track.Spots[i].Fork == 0 || track.Spots[i].Fork == fork ) continue;
			if ( fork > 0 ) { track.Open = "Two forks need a checkpoint between them: 25 m of road, 40 m before a ramp."; return; }
			fork = track.Spots[i].Fork;
		}
	}

	/// <summary>Bots pass on the free side of what takes half the road: they swerve from 18 m before it.</summary>
	void KeepOff( RaceTrack track )
	{
		var count = track.Spots.Count;
		for ( var i = 0; i < count; i++ )
		{
			var nearest = 18f;
			for ( var j = -6; j <= 6; j++ )
			{
				var block = track.Spots[(i + j + count) % count];
				if ( block.Side == 0 || Math.Abs( j ) * 3f >= nearest ) continue;
				nearest = Math.Abs( j ) * 3f;
				track.Spots[i].Aside = block.Side * -3f * Math.Clamp( (18f - nearest) / 10f, 0f, 1f );
			}
		}
	}

	/// <summary>A smooth lap through the points of a road, a checkpoint every 100 m or so, and what stands on it: "tires left 135", "spools both 560"
	/// (meters from the start line).</summary>
	RaceTrack Along( RaceCircuit circuit )
	{
		var track = new RaceTrack();
		var road = circuit.Road;
		var fine = new List<Vector3>();
		for ( var i = 0; i < road.Count; i++ )
		{
			// Catmull-Rom, from one point to the next
			var a = road[(i + road.Count - 1) % road.Count];
			var b = road[i];
			var c = road[(i + 1) % road.Count];
			var d = road[(i + 2) % road.Count];
			for ( var k = 0; k < 16; k++ )
			{
				var t = k / 16f;
				fine.Add( (b * 2f + (c - a) * t + (a * 2f - b * 5f + c * 4f - d) * (t * t) + (b * 3f - a - c * 3f + d) * (t * t * t)) * 0.5f );
			}
		}
		for ( var i = 0; i < fine.Count; i++ ) track.Meters += fine[i].Distance( fine[(i + 1) % fine.Count] ) / M;
		var count = Math.Max( 8, (int)(track.Meters / 3f) );
		var next = 0f;   // meters from this point to the next spot
		for ( var i = 0; i < fine.Count; i++ )
		{
			var way = fine[(i + 1) % fine.Count] - fine[i];
			var length = way.Length / M;
			while ( next < length && track.Spots.Count < count )
			{
				track.Spots.Add( new RaceSpot { At = fine[i] + way * (next / length), Yaw = Rotation.LookAt( way ).Yaw(), Along = track.Meters * track.Spots.Count / count } );
				next += track.Meters / count;
			}
			next -= length;
		}
		var gates = Math.Max( 2, (int)(track.Meters / 100f) );
		for ( var i = 0; i < gates; i++ ) track.Gates.Add( track.Spots.Count * i / gates );
		foreach ( var piece in circuit.Pieces )
		{
			var words = piece.Split( ' ' );
			var meters = Size( words, 2, 0f, track.Meters );
			if ( meters < 0f ) { track.Error = $"{piece}: not possible here."; return track; }
			var spot = track.Spots[SpotAt( track, meters )];
			spot.Block = words[0];
			spot.Side = words[1] == "left" ? 1 : words[1] == "right" ? -1 : 0;
		}
		return track;
	}

	/// <summary>The pieces laid end to end, those of the long way or of the short one at each fork.</summary>
	RaceTrack Assemble( List<string> pieces, Vector3 at, float yaw, bool cut )
	{
		var track = new RaceTrack();
		var mine = new List<int>();    // the pieces of this way round
		var forks = new List<int>();   // the fork each of them is on a branch of, 0: none
		var branch = 0;                // 1: the long way, 2: the short one
		var fork = 0;
		for ( var i = 0; i < pieces.Count; i++ )
		{
			if ( pieces[i] != "fork" && pieces[i] != "or" && pieces[i] != "join" )
			{
				if ( branch != 0 && branch != (cut ? 2 : 1) ) continue;
				mine.Add( i );
				forks.Add( branch == 0 ? 0 : fork );
				continue;
			}
			var wanted = branch == 0 ? "fork" : branch == 1 ? "or" : "join";
			if ( pieces[i] != wanted || (branch > 0 && (pieces[i - 1] == "fork" || pieces[i - 1] == "or")) )
			{
				track.Error = $"Piece {i + 1}, {pieces[i]}: not possible here. {PieceHelp}.";
				return track;
			}
			if ( branch == 0 ) fork++;
			branch = (branch + 1) % 3;
		}
		track.Spots.Add( new RaceSpot { At = at, Yaw = yaw } );
		var ramps = new List<float>();   // where each one starts
		var ends = new List<int>();      // spots where a checkpoint may be
		var busy = 0f;                   // where the last jump or barrier ends
		var kind = "";
		for ( var n = 0; n < mine.Count; n++ )
		{
			var i = mine[n];
			var words = pieces[i].Split( ' ' );
			var before = kind;
			kind = words[0];
			var last = track.Spots.Count - 1;
			var from = track.Spots[last];
			var ok = before != "ramp" || kind == "landing";
			if ( kind == "straight" )
			{
				var meters = Size( words, 1, 5f, 300f );
				if ( meters < 0f ) ok = false;
				else Go( track, meters, 0f, 0f );
			}
			else if ( kind == "curve" )
			{
				var degrees = Size( words, 1, -180f, 180f );
				var radius = Size( words, 2, 15f, 100f );
				if ( Math.Abs( degrees ) > 180f || Math.Abs( degrees ) < 10f || radius < 0f ) ok = false;
				else Go( track, Math.Abs( degrees ) * MathF.PI / 180f * radius, degrees, 0f );
			}
			else if ( kind == "ramp" || kind == "landing" )
			{
				var degrees = Size( words, 1, 8f, 20f );
				var height = Size( words, 2, 0.5f, 4f );
				var air = kind == "ramp" ? 0f : Size( words, 3, 1f, 12f );
				if ( degrees < 0f || height < 0f || air < 0f || (kind == "landing" && before != "ramp") ) ok = false;
				else
				{
					var slope = height / MathF.Tan( degrees * MathF.PI / 180f );
					if ( kind == "ramp" )
					{
						ramps.Add( from.Along );
						Go( track, slope, 0f, height );
						track.Spots[track.Spots.Count - 1].Foot = last;
					}
					else
					{
						Go( track, air, 0f, height );
						var top = track.Spots[track.Spots.Count - 1];
						Go( track, slope, 0f, 0f );
						top.Foot = track.Spots.Count - 1;
						busy = track.Meters;
					}
				}
			}
			else if ( kind == "barrier" && words.Length > 1 && (words[1] == "left" || words[1] == "right") )
			{
				from.Block = "tires";
				from.Side = words[1] == "left" ? 1 : -1;
				busy = track.Meters;
			}
			else ok = false;
			if ( !ok )
			{
				track.Error = before == "ramp" && kind != "landing" ? $"Piece {i + 1}: a landing comes right after a ramp." : $"Piece {i + 1}, {pieces[i]}: not possible here. {PieceHelp}.";
				return track;
			}
			for ( var k = last + 1; k < track.Spots.Count; k++ ) track.Spots[k].Fork = forks[n];
			var next = n + 1 < mine.Count ? pieces[mine[n + 1]] : "";
			if ( forks[n] == 0 && kind != "ramp" && kind != "barrier" && !next.StartsWith( "barrier" ) ) ends.Add( track.Spots.Count - 1 );
		}
		if ( track.Meters > LongestTrack ) { track.Error = $"{track.Meters:0} m: {LongestTrack:0} m is the most."; return track; }
		track.Open = branch != 0 ? "The fork is open: or, the pieces of the short way, then join." : WhyOpen( track, ramps, busy, kind );
		if ( track.Open != "" ) return track;
		track.Spots.RemoveAt( track.Spots.Count - 1 );   // the start line again
		track.Gates.Add( 0 );
		foreach ( var end in ends )
		{
			if ( end >= track.Spots.Count || track.Gates.Count >= MostPoints ) continue;
			var along = track.Spots[end].Along;
			if ( along - track.Spots[track.Gates[track.Gates.Count - 1]].Along < 25f || track.Meters - along < 25f ) continue;
			var near = false;
			foreach ( var ramp in ramps ) if ( ramp >= along - 1f && ramp - along < RunUp ) near = true;
			if ( !near ) track.Gates.Add( end );
		}
		if ( track.Gates.Count < 2 ) track.Open = NoGate;
		return track;
	}

	const string NoGate = "No place for a checkpoint: 25 m from the start line, 40 m before a ramp.";

	string WhyOpen( RaceTrack track, List<float> ramps, float busy, string kind )
	{
		if ( kind == "ramp" ) return "A landing comes next.";
		var first = track.Spots[0];
		var end = track.Spots[track.Spots.Count - 1];
		var off = end.At - first.At;
		var turn = Rotation.FromYaw( first.Yaw );
		var ahead = off.Dot( turn.Forward ) / M;
		var left = off.Dot( turn.Left ) / M;
		var turned = (end.Yaw - first.Yaw) % 360f;
		if ( turned < 0f ) turned += 360f;
		if ( track.Meters < 1f || off.Length > 3f * M || (turned > 5f && turned < 355f) )
			return $"It ends {Math.Abs( ahead ):0} m {(ahead < 0f ? "behind" : "ahead of")} the start line and {Math.Abs( left ):0} m to its {(left < 0f ? "right" : "left")}, turned {turned:0}° from it: bring it back there.";
		if ( ramps.Count > 0 && ramps[0] < RunUp ) return $"Leave {RunUp:0} m between the start line and the first ramp.";
		if ( track.Meters - busy < GridRoad ) return $"Leave {GridRoad:0} m without a jump or a barrier before the start line, for the grid.";
		return "";
	}

	/// <summary>The spots of a piece: so many meters, turned by so many degrees, up to that height over the ground.</summary>
	void Go( RaceTrack track, float meters, float degrees, float up )
	{
		var from = track.Spots[track.Spots.Count - 1];
		var steps = (int)MathF.Ceiling( meters / 3f );
		// of the arc of one step
		var half = Math.Abs( degrees ) / steps * MathF.PI / 360f;
		var chord = meters / steps * (half == 0f ? 1f : MathF.Sin( half ) / half);
		var at = from.At;
		for ( var i = 1; i <= steps; i++ )
		{
			at += Rotation.FromYaw( from.Yaw + degrees * (i - 0.5f) / steps ).Forward * chord * M;
			track.Spots.Add( new RaceSpot { At = at, Yaw = from.Yaw + degrees * i / steps, Along = from.Along + meters * i / steps, Up = from.Up + (up - from.Up) * i / steps } );
		}
		track.Meters = from.Along + meters;
	}

	/// <summary>The track of a race on the ground of its room, its road as high as its ramps. Each spot is looked for from the height of the one before.</summary>
	RaceTrack Grounded( RaceMatch m )
	{
		var track = Lay( m.Circuit );
		for ( var loop = track; loop != null; loop = loop.Short )
		{
			var ground = loop.Spots[0].At.z;
			foreach ( var spot in loop.Spots )
			{
				ground = Ground( m, spot.At.WithZ( ground ) ).z;
				spot.At = spot.At.WithZ( ground + spot.Up * M );
			}
		}
		return track;
	}

	void Build( RaceMatch m )
	{
		var track = m.Track;
		if ( m.Circuit.Road.Count == 0 )
		{
			m.Room.SetGrass( false );   // it hides the foot of the ramps and the tires
			for ( var side = -1f; side <= 1f; side += 2f )
			{
				Walls( m, track.Spots, side, true, track.Short );
				if ( track.Short != null ) foreach ( var branch in Branches( track.Short ) ) Walls( m, branch, side, false, track );
			}
		}
		for ( var loop = track; loop != null; loop = loop.Short )
		{
			for ( var i = 0; i < loop.Spots.Count; i++ )
			{
				var spot = loop.Spots[i];
				if ( loop != track && spot.Fork == 0 ) continue;   // the road everyone takes is there once
				if ( spot.Foot >= 0 ) Deck( m, spot.At, loop.Spots[spot.Foot].At );
				if ( spot.Block != "" ) Block( m, loop, i );
			}
			var color = loop == track ? "#ffffff" : "#ff9040";
			if ( track.Short != null )
				foreach ( var branch in Branches( loop ) ) SetLight( m.Room.SpawnText( branch[Math.Min( 10, branch.Count - 1 )].At + Vector3.Up * 130f, loop == track ? "LONG WAY" : "SHORTCUT", color, 60f, 120f ), color, 10f );
		}
	}

	/// <summary>The spots of each branch of the forks, from the one before it to its last.</summary>
	List<List<RaceSpot>> Branches( RaceTrack track )
	{
		var all = new List<List<RaceSpot>>();
		for ( var i = 1; i < track.Spots.Count; i++ )
		{
			if ( track.Spots[i].Fork == 0 ) continue;
			if ( track.Spots[i - 1].Fork == 0 ) all.Add( new List<RaceSpot> { track.Spots[i - 1] } );
			all[all.Count - 1].Add( track.Spots[i] );
		}
		return all;
	}

	/// <summary>What stands on the road at a spot, as steep as the road there.</summary>
	void Block( RaceMatch m, RaceTrack track, int index )
	{
		var spot = track.Spots[index];
		var count = track.Spots.Count;
		var left = Rotation.FromYaw( spot.Yaw ).Left;
		if ( spot.Block == "tires" )
			for ( var i = 0; i < 4; i++ ) m.Room.SpawnProp( Tires, Ground( m, spot.At + left * spot.Side * (0.9f + 1.4f * i) * M ), spot.Yaw );
		else if ( spot.Block == "spools" )
		{
			m.Room.SpawnProp( Spool, Ground( m, spot.At + left * 3.4f * M ), spot.Yaw );
			m.Room.SpawnProp( Spool, Ground( m, spot.At - left * 3.4f * M ), spot.Yaw );
		}
		else if ( spot.Block == "container" )
		{
			var way = track.Spots[(index + 2) % count].At - track.Spots[(index + count - 2) % count].At;
			m.Room.SpawnProp( Container, Ground( m, spot.At + left * spot.Side * 3f * M ), spot.Yaw, true, MathF.Atan2( -way.z, way.WithZ( 0f ).Length ) * 180f / MathF.PI );
		}
	}

	/// <summary>A side of the road, walls end to end all along it, each as steep as the ground under it; none across the other way round.</summary>
	void Walls( RaceMatch m, List<RaceSpot> spots, float side, bool closed, RaceTrack other )
	{
		var road = new List<Vector3>();   // the middle of the branches of the other way
		if ( other != null ) foreach ( var spot in other.Spots ) if ( spot.Fork > 0 ) road.Add( spot.At.WithZ( 0f ) );
		var edge = new List<Vector3>();
		foreach ( var spot in spots ) edge.Add( spot.At + Vector3.Down * spot.Up * M + Rotation.FromYaw( spot.Yaw ).Left * side * (HalfRoad + 0.2f) * M );
		var parts = closed ? edge.Count : edge.Count - 1;
		var total = 0f;
		for ( var i = 0; i < parts; i++ ) total += (edge[(i + 1) % edge.Count] - edge[i]).WithZ( 0f ).Length;
		var count = (int)MathF.Ceiling( total / (9.6f * M) );
		var joints = new List<Vector3>();
		var across = new List<bool>();
		var next = 0f;   // from this spot to the next joint
		for ( var i = 0; i < parts; i++ )
		{
			var way = edge[(i + 1) % edge.Count] - edge[i];
			var length = way.WithZ( 0f ).Length;
			var meet = false;   // the two ways only meet near a fork
			for ( var k = i - 5; k <= i + 5 && road.Count > 0; k++ ) if ( spots[(k + spots.Count) % spots.Count].Fork > 0 ) meet = true;
			while ( next < length && joints.Count < count )
			{
				joints.Add( Ground( m, edge[i] + way * (next / length) ) );
				across.Add( meet && OnRoad( road, joints[joints.Count - 1] ) );
				next += total / count;
			}
			next -= length;
		}
		if ( !closed )
		{
			joints.Add( Ground( m, edge[edge.Count - 1] ) );
			across.Add( OnRoad( road, edge[edge.Count - 1] ) );
		}
		for ( var i = 0; i < (closed ? joints.Count : joints.Count - 1); i++ )
		{
			if ( across[i] || across[(i + 1) % joints.Count] ) continue;
			var way = joints[(i + 1) % joints.Count] - joints[i];
			var slope = MathF.Atan2( way.z, way.WithZ( 0f ).Length ) * 180f / MathF.PI;
			m.Room.SpawnProp( SideWall, joints[i] + way * 0.5f + Vector3.Down * 2.8f * M, Rotation.LookAt( way.WithZ( 0f ) ).Yaw() + 90f, true, 0f, -slope );
		}
	}

	bool OnRoad( List<Vector3> road, Vector3 at )
	{
		foreach ( var middle in road ) if ( at.WithZ( 0f ).Distance( middle ) < (HalfRoad - 0.5f) * M ) return true;
		return false;
	}

	/// <summary>A ramp or a landing, from its top down to the ground and under it: two slabs side by side, 11.6 m in all.</summary>
	void Deck( RaceMatch m, Vector3 top, Vector3 foot )
	{
		var way = foot - top;
		var yaw = Rotation.LookAt( way.WithZ( 0f ) ).Yaw();
		var down = MathF.Atan2( -way.z, way.WithZ( 0f ).Length ) * 180f / MathF.PI;
		for ( var roll = -90f; roll <= 90f; roll += 180f )
		{
			// the wall lies on its face: its front is up, its top outwards
			var turn = Rotation.From( down - 90f, yaw, roll );
			m.Room.SpawnProp( Slab, top + way.Normal * 16.6f * M - turn.Forward * 0.84f * M + turn.Up * 0.19f * M, yaw, true, down - 90f, roll );
		}
	}

	/// <summary>The last spot of an assembled track before that many meters from the start line; from its end when negative.</summary>
	int SpotAt( RaceTrack track, float meters )
	{
		meters = meters % track.Meters;
		if ( meters < 0f ) meters += track.Meters;
		var low = 0;
		var high = track.Spots.Count - 1;
		while ( low < high )
		{
			var middle = (low + high + 1) / 2;
			if ( track.Spots[middle].Along <= meters ) low = middle;
			else high = middle - 1;
		}
		return low;
	}

	/// <summary>On its roof or its side, off both ways of an assembled track, or down in the gap of a jump: it does not get out of there by itself.</summary>
	bool Lost( RaceMatch m, RacePlayer f )
	{
		if ( f.Car.WorldRotation.Up.z < 0f || (f.Car.Tipped && f.Car.TrackedSpeed < 3f * M) ) return true;
		if ( m.Track == null ) return false;
		var at = f.Car.WorldPosition;
		f.Spot = Nearest( m.Track, f.Spot, at );
		if ( m.Track.Short != null ) f.Cut = Nearest( m.Track.Short, f.Cut, at );
		// beside a road of the island there is the island
		return m.Circuit.Road.Count == 0 && Off( m.Track.Spots[f.Spot], at ) && (m.Track.Short == null || Off( m.Track.Short.Spots[f.Cut], at ));
	}

	int Nearest( RaceTrack track, int from, Vector3 at )
	{
		var spots = track.Spots;
		var near = from;
		for ( var i = -10; i <= 20; i++ )   // around the last one: the other side of the lap may pass close by
		{
			var index = (from + i + spots.Count * 10) % spots.Count;
			if ( (spots[index].At - at).WithZ( 0f ).Length < (spots[near].At - at).WithZ( 0f ).Length ) near = index;
		}
		return near;
	}

	bool Off( RaceSpot spot, Vector3 at ) => (spot.At - at).WithZ( 0f ).Length > (HalfRoad + 1f) * M || (spot.Up > 1f && spot.At.z - at.z > spot.Up * 0.6f * M);

	/// <summary>Five times a second: a car that cannot go on for 3 seconds is put back at the last checkpoint.</summary>
	void Rescue( RaceMatch m, RacePlayer f )
	{
		if ( f.Car == null || !f.Car.IsValid() || !Lost( m, f ) ) f.LostAt = 0f;
		else if ( f.LostAt == 0f ) f.LostAt = RealTime.Now;
		else if ( RealTime.Now - f.LostAt >= 3f ) Place( m, f );
	}

	// ------------------------------------------------------------------ lobby

	void Join( RustPlayer p, RaceMatch m )
	{
		var why = Refusal( p );
		if ( why != "" ) { Reply( p, why ); return; }
		m.Queue.Add( p.SteamId );
		_data.Names[p.SteamId] = p.DisplayName;
		Reply( p, "Go on with what you were doing: the race takes you when it starts." );
		var wait = m.Until - RealTime.Now;
		if ( m.Queue.Count == 1 && wait > 6f && !m.Private )
			// not "start": Lobby closes that one, the private game's card (StartCard)
			Notify( p, new PluginNotice { Id = "opened", Title = $"Race on {m.Circuit.Name}", Text = "It starts in {time}: others can join", Icon = "sports_score", Color = Accent, Seconds = wait, Accept = "/race start", AcceptText = "Start now", RefuseText = "Wait" } );
		if ( m.Queue.Count == 1 && !m.Private ) Invite( p, m, $"<b>{p.DisplayName}</b> opens a <color={Accent}>race</color> on {TrackOf( m )}." );
		Lobby();
	}

	/// <summary>A private race waits for its friends: who opened it starts it, or 3 minutes do.</summary>
	bool Held( RaceMatch m ) => m.Private && m.State == "lobby" && m.Until > RealTime.Now + 5f;

	void Lobby()
	{
		foreach ( var p in Players )
		{
			var m = QueueOf( p.SteamId );
			if ( m == null ) { RemoveHud( p, "lobby" ); StartCard( p, 0 ); continue; }
			StartCard( p, Held( m ) && m.Queue[0] == p.SteamId ? m.Queue.Count : 0, m.Until - RealTime.Now );
			SetHud( p, "lobby", new PluginHudBlock { X = 50, Y = 9, Look = "pill", Icon = "sports_score", IconSize = 20, Row = true, Color = Accent,
				Text = Held( m ) ? $"{m.Circuit.Name}, private race: {m.Queue.Count} here" : $"{m.Circuit.Name} in " + "<b>{time}</b>, " + (m.Queue.Count == 1 ? "1 racer" : $"{m.Queue.Count} racers"), Countdown = Math.Max( 1f, m.Until - RealTime.Now ) } );
		}
	}

	/// <summary>Out of the lobby; the last one takes the race with them.</summary>
	bool LeaveQueue( string id )
	{
		var m = QueueOf( id );
		if ( m == null ) return false;
		m.Queue.Remove( id );
		foreach ( var p in Players ) if ( p.SteamId == id ) CloseNotice( p, "opened" );
		if ( m.Queue.Count == 0 ) _matches.Remove( m );
		return true;
	}

	void StartCommand( RustPlayer p )
	{
		var m = QueueOf( p.SteamId );
		if ( m == null ) { Reply( p, "Join a race that waits first: /race" ); return; }
		if ( m.Queue[0] != p.SteamId && !IsAdmin( p ) ) { Reply( p, $"{NameOf( m.Queue[0] )} starts the race." ); return; }
		CloseMenu( p );
		StartRace( m );
	}

	// ------------------------------------------------------------------ the race

	void StartRace( RaceMatch m )
	{
		if ( m.Circuit.Map )
		{
			// its builder may have changed it, or taken it away, while the racers waited
			var now = HasPlugin( "MapMaker" ) ? MapCircuit( m.Circuit.Name ) : null;
			if ( now == null )
			{
				foreach ( var p in Players ) if ( m.Queue.Contains( p.SteamId ) ) { CloseNotice( p, "opened" ); Reply( p, "The race is off: its track is gone." ); }
				m.Queue.Clear();
				Lobby();
				_matches.Remove( m );
				return;
			}
			m.Circuit = now;
		}
		var ready = new List<RustPlayer>();
		foreach ( var p in Players )
		{
			if ( !m.Queue.Contains( p.SteamId ) ) continue;
			CloseNotice( p, "opened" );
			var why = Refusal( p );
			if ( why == "" ) ready.Add( p );
			else Reply( p, $"The race starts without you. {why}" );
		}
		m.Queue.Clear();
		Lobby();
		if ( ready.Count > 0 ) m.Room = CreateRoom( $"Race {m.Id}: {m.Circuit.Name}" );
		if ( m.Room == null ) { _matches.Remove( m ); return; }
		m.Room.SetSky( m.Options );
		m.State = "grid";
		m.Until = RealTime.Now + _config.GridSeconds;
		// no wall: a circuit may cross a rad town
		var reach = 0f;
		foreach ( var point in m.Circuit.Points ) reach = Math.Max( reach, Meters( point, m.Circuit.Points[0] ) );
		m.Room.AddZone( "track", m.Circuit.Points[0], reach + 300f, 1000f ).NoRadiation = true;
		var flies = m.Vehicle == ByCopter;
		var points = m.Circuit.Points;
		if ( m.Circuit.Pieces.Count > 0 )
		{
			var track = Grounded( m );
			points = new List<Vector3>();
			foreach ( var gate in track.Gates ) points.Add( track.Spots[gate].At );
			if ( !flies ) m.Track = track;
		}
		if ( m.Circuit.Map ) CallPlugin( "MapMaker", "load", m.Circuit.Name, m.Room.Id.ToString() );
		if ( flies ) Rings( m, points );
		else if ( m.Circuit.Map ) m.Gates.AddRange( points );   // already on the ground, or on one of its objects
		else
			foreach ( var point in points )
			{
				var ground = Ground( m, point );
				m.Gates.Add( point.z - ground.z > 5f * M ? ground : point );   // marked in the air, for the minicopters
			}
		if ( m.Track != null ) Build( m );
		else LineUp( m, ready );
		for ( var i = 0; i < m.Gates.Count; i++ )
			SetLight( m.Room.SpawnText( m.Gates[i] + Vector3.Up * (flies ? (RingMeters + 2f) * M : 130f), i == 0 ? "START" : i.ToString(), Accent, 90f, 150f ), Accent, 15f );
		// from above the track, towards the grid
		var ahead = (m.Circuit.Points[1] - m.Circuit.Points[0]).WithZ( 0f ).Normal;
		m.Room.Cameras.Add( new WatchCamera( m.Circuit.Points[0] + ahead * 500f + Vector3.Up * 300f, 20f, Rotation.LookAt( ahead * -1f ).Yaw() ) );
		foreach ( var p in ready )
		{
			if ( !PutAside( m, p ) ) continue;
			var f = new RacePlayer { P = p, Slot = m.In.Count };
			f.Passed.Add( 0f );
			m.In[p.SteamId] = f;
			Place( m, f );
			ShowNext( m, f );
			SetButton( p, "reset", "Back to the last checkpoint", "/race reset", 4 );
			SetMinimap( p, new PluginMinimap { Meters = 400f, Vehicles = true, Monuments = false, Beds = false } );
			Notify( p, new PluginNotice { Id = "race", Style = "banner", Place = "top", Title = m.Circuit.Name, Text = LapsOf( m ) + (flies ? ". Through every ring, in order" : m.Vehicle == ByCar ? ". Shift: boost" : "") + ". Stuck: plugin key 4 (N) or /race reset", Icon = "sports_score", Color = Accent, Seconds = _config.GridSeconds - 1f, Sound = "plugin_start" } );
		}
		CheckDone( m );
		if ( m.In.Count > 0 ) AddBots( m );
	}

	/// <summary>The checkpoints of a minicopter race: each is an upright ring across the way from the one before to the next.</summary>
	void Rings( RaceMatch m, List<Vector3> points )
	{
		for ( var i = 0; i < points.Count; i++ )
		{
			var ground = Ground( m, points[i] );
			var marked = points[i].z - ground.z > (RingMeters + 2f) * M;
			var middle = marked ? points[i] : ground + Vector3.Up * _config.RingHeight * M;
			var next = points[(i + 1) % points.Count];
			var way = (next - points[(i + points.Count - 1) % points.Count]).WithZ( 0f );
			if ( way.Length < M ) way = (next - points[i]).WithZ( 0f );   // there and back between two
			var yaw = Rotation.LookAt( way ).Yaw();
			m.Gates.Add( middle );
			m.Rings.Add( yaw );
			for ( var roll = 0f; roll < 360f; roll += 45f )
			{
				var turn = Rotation.From( 0f, yaw, roll );
				var bar = m.Room.SpawnProp( Pillar, middle + (turn.Left * RingMeters - turn.Up * 3.24f) * M, yaw, false, 0f, roll );   // its foot is at its origin
				if ( bar != null ) SetPropLook( bar, i == 0 ? "#ffffff" : Accent, 1.7f );
			}
		}
	}

	/// <summary>The grid of a circuit on the island or on a map: two lanes behind the start line, only where a car fits and can drive to it. The
	/// straight way back first, then bent ones; ahead of the line when there is no more room, and the admins are told.</summary>
	void LineUp( RaceMatch m, List<RustPlayer> racers )
	{
		var wanted = Math.Min( _config.MaxRacers, Math.Max( racers.Count, m.Fill ) );
		Behind( m, wanted );
		var behind = m.Grid.Count;
		if ( behind >= wanted ) return;
		Lanes( m, Ahead( m ), wanted, true );
		Log.Warning( $"[Race] {m.Circuit.Name}: {behind} of {wanted} cars fit behind the start line" );
		foreach ( var p in racers )
			if ( IsAdmin( p ) ) Reply( p, $"<b>{m.Circuit.Name}</b>: only {behind} of {wanted} cars fit behind the start line, the ground there is too steep or under water, or something is in the way. Move the start line to have 30 m of free, flat ground behind it." );
	}

	Vector3 Ahead( RaceMatch m ) => (m.Gates[1] - m.Gates[0]).WithZ( 0f ).Normal;

	void Behind( RaceMatch m, int wanted )
	{
		foreach ( var bend in new float[] { 0f, 25f, -25f, 50f, -50f, 75f, -75f } ) Lanes( m, Rotation.FromYaw( bend ) * Ahead( m ) * -1f, wanted, false );
	}

	/// <summary>Two lanes from the start line, followed over the ground 3 m at a time until something stops a car; a place every 9 m, from 6 m on.</summary>
	void Lanes( RaceMatch m, Vector3 way, int wanted, bool ahead )
	{
		var line = Ground( m, m.Gates[0] );
		var yaw = Rotation.LookAt( ahead ? way : way * -1f ).Yaw();
		var half = m.Vehicle == ByCopter ? 5f : 3f;
		var at = new Vector3[2];
		var open = new bool[2];
		for ( var i = 0; i < 2; i++ )
		{
			at[i] = Ground( m, line + Rotation.FromYaw( yaw ).Left * (i == 0 ? half : -half) * M );
			open[i] = Clear( m, line, at[i] );
		}
		for ( var meters = 3; meters <= 60 && m.Grid.Count < wanted; meters += 3 )
		{
			for ( var i = 0; i < 2; i++ )
			{
				if ( !open[i] ) continue;
				var from = at[i];
				var to = Ground( m, from + way * 3f * M );
				open[i] = Clear( m, from, to );
				at[i] = to;
				// a car is 5.4 m long: its place is good once the ground behind it is
				if ( !open[i] || meters % 9 != 0 || m.Grid.Count >= wanted ) continue;
				var taken = false;
				foreach ( var spot in m.Grid ) if ( Meters( spot.At, from ) < 5 ) taken = true;
				if ( !taken ) m.Grid.Add( new RaceSpot { At = from, Yaw = yaw } );
			}
		}
	}

	/// <summary>A car can go from one point of the ground to another a few meters away: no step, no water, and no rock, tree or wall from 50 cm up.</summary>
	bool Clear( RaceMatch m, Vector3 from, Vector3 to )
	{
		if ( Math.Abs( to.z - from.z ) > 1.2f * M || Waters.UnderWater( Scene, to, m.Room.Id ) ) return false;
		var up = Vector3.Up * 1.5f * M;
		var hit = RoomTrace.RunIn( Scene.Trace.Sphere( M, from + up, to + up ).WithoutTags( "player", "trigger", "animal", "ragdoll", "mapmarker" ), m.Room.Id );
		return !hit.Hit && !hit.StartedSolid;
	}

	/// <summary>Behind the players on the grid.</summary>
	void AddBots( RaceMatch m )
	{
		var left = _config.MaxBots;
		foreach ( var other in _matches ) left -= other.Bots.Count;
		var wanted = Math.Min( left, Math.Min( _names.Count, Math.Min( m.Fill, _config.MaxRacers ) - m.In.Count ) );
		if ( m.Track == null ) wanted = Math.Min( wanted, m.Grid.Count - m.In.Count );   // none where no car fits
		for ( var i = 0; i < wanted; i++ )
		{
			var f = new RacePlayer { Bot = _names[i], Slot = m.In.Count + i, Pace = Game.Random.Float( 0.7f, 1f ) };
			f.Passed.Add( 0f );
			f.Dares = Dares( f );
			m.Bots.Add( f );
			Place( m, f );
		}
	}

	/// <summary>The fast bots take the short ways, two laps out of three.</summary>
	bool Dares( RacePlayer f ) => f.Pace > 0.85f && Game.Random.Float( 0f, 1f ) < 0.67f;

	/// <summary>Five times a second: to its next checkpoint. Stuck for 8 seconds, or without its car: back at the last one.</summary>
	void Drive( RaceMatch m, RacePlayer f )
	{
		if ( f.Car == null || !f.Car.IsValid() || f.Body == null || !f.Body.IsValid() )
		{
			if ( RealTime.Now - f.ResetAt > 5f ) Place( m, f );
			return;
		}
		if ( Meters( f.Car.WorldPosition, f.MovedFrom ) > 5 )
		{
			f.MovedFrom = f.Car.WorldPosition;
			f.MovedAt = RealTime.Now;
		}
		else if ( RealTime.Now - Math.Max( f.MovedAt, f.ResetAt ) > 8f ) { Place( m, f ); return; }
		// it waits a little for the best player, or catches them up: nobody races alone
		var best = 0;
		foreach ( var other in m.In.Values ) if ( !other.Done ) best = Math.Max( best, other.Passed.Count );
		var pace = best == 0 ? f.Pace : Math.Clamp( f.Pace + (best - f.Passed.Count) * 0.07f, 0.6f, 1f );
		var gate = Gate( m, f.Passed.Count );
		if ( m.Track == null )
		{
			Push( m, f, Meters( f.Car.WorldPosition, gate ) > 50, gate );
			f.Car.DriveTo( gate, Gate( m, f.Passed.Count + 1 ), f.Pushes ? 1f : pace );
			return;
		}
		// along the road, looking further ahead the faster it goes
		var dares = f.Dares && m.Track.Short != null;
		var track = dares ? m.Track.Short : m.Track;
		var here = track.Spots[dares ? f.Cut : f.Spot];
		if ( dares && here.Fork > 0 ) pace = Math.Max( pace, 0.85f );   // slower, it would fall short of the far side of a jump
		var ahead = 8f + Math.Max( 0f, f.Car.ForwardSpeed ) * 0.6f;
		var to = track.Spots[SpotAt( track, here.Along + ahead )];
		var far = track.Spots[SpotAt( track, here.Along + 55f )];
		Push( m, f, MathF.Cos( (far.Yaw - here.Yaw) * MathF.PI / 180f ) > 0.99f && here.Aside == 0f && to.Aside == 0f, far.At );
		f.Car.DriveTo( Beside( to ), Beside( track.Spots[SpotAt( track, here.Along + ahead * 2f )] ), f.Pushes ? 1f : pace );
	}

	/// <summary>Where a bot passes at a spot: the middle of the road, or beside what stands on it.</summary>
	Vector3 Beside( RaceSpot spot ) => spot.At + Rotation.FromYaw( spot.Yaw ).Left * spot.Aside * M;

	/// <summary>A bot boosts where the road is straight up to a point, from a full gauge to its last drops. The game leaves the boost to players: the
	/// server, which drives the bots' cars, adds the speed by hand.</summary>
	void Push( RaceMatch m, RacePlayer f, bool straight, Vector3 to )
	{
		var nose = f.Car.WorldRotation.Forward;
		f.Pushes = m.Vehicle == ByCar && straight && f.Boost > (f.Pushes ? 0.1f : 0.9f) && nose.Dot( (to - f.Car.WorldPosition).Normal ) > 0.97f;
		if ( f.Pushes && f.Car.Driveable && f.Car.ForwardSpeed > 5f && f.Car.ForwardSpeed < 25f ) f.Car.Body.Velocity += nose * 0.5f * M;
	}

	/// <summary>Five times a second: the gauge empties while the car boosts, else it fills up.</summary>
	void Boost( RaceMatch m, RacePlayer f )
	{
		if ( m.Vehicle != ByCar || f.Car == null || !f.Car.IsValid() ) return;
		if ( !f.Empty && (f.P == null ? f.Pushes : f.Car.Boosting && f.Car.Driver == f.P) ) f.Boost = Math.Max( 0f, f.Boost - 0.2f / BoostSeconds );
		else f.Boost = Math.Min( 1f, f.Boost + 0.2f / BoostRefill );
		f.Empty = f.Boost <= 0f || (f.Empty && f.Boost < BoostAtGate);
		f.Car.NoBoost = f.Empty;
		if ( f.P != null ) ShowBoost( f );
	}

	/// <summary>Sent again only when the bar moves by a 20th.</summary>
	void ShowBoost( RacePlayer f )
	{
		var gauge = (int)MathF.Ceiling( f.Boost * 20f );
		if ( gauge == f.Gauge ) return;
		f.Gauge = gauge;
		SetHud( f.P, "boost", new PluginHudBlock { X = 50, Y = 88, Look = "pill", Icon = "bolt", IconSize = 20, Row = true, Color = f.Empty ? "#ff5040" : gauge <= 5 ? "#ffd200" : Accent,
			Text = f.Empty ? "<b>Recharging</b>" : "Boost: <b>Shift</b>", Bar = gauge / 20f, BarCss = "width: 180px" } );
	}

	void HideBoost( RacePlayer f )
	{
		RemoveHud( f.P, "boost" );
		f.Gauge = -1;
	}

	/// <summary>A bot's car goes with its driver.</summary>
	void RemoveBotCar( RacePlayer f )
	{
		if ( f.Body != null ) RemoveBot( f.Body );
		if ( f.Car != null ) RemoveVehicle( f.Car );
		f.Body = null;
		f.Car = null;
	}

	/// <summary>A new car on the grid or at their last checkpoint, and the racer by its door. The driver's machine moves the car: the
	/// server can only make another one.</summary>
	void Place( RaceMatch m, RacePlayer f )
	{
		f.ResetAt = RealTime.Now;
		f.LostAt = 0f;
		f.Drove = false;
		if ( f.P == null ) RemoveBotCar( f );
		var old = f.Car;
		f.Car = null;
		if ( old != null ) RemoveVehicle( old );
		var passed = f.Passed.Count;
		var from = Gate( m, passed - 1 );
		var way = (Gate( m, passed ) - from).WithZ( 0f ).Normal;
		var yaw = Rotation.LookAt( way ).Yaw();
		var at = from;
		var behind = passed == 1 ? 6f + f.Slot / 2 * 9f : 0f;   // the grid
		var placed = m.Track == null && passed == 1 && f.Slot < m.Grid.Count;
		if ( placed )
		{
			at = m.Grid[f.Slot].At;
			yaw = m.Grid[f.Slot].Yaw;
		}
		else if ( m.Track == null ) at -= way * behind * M;
		else
		{
			AtGate( m, f );
			if ( passed > 1 ) f.Dares = false;   // a bot that fell on a short way takes the long one
			else
			{
				f.Spot = SpotAt( m.Track, -behind );
				if ( m.Track.Short != null ) f.Cut = SpotAt( m.Track.Short, -behind );
			}
			at = m.Track.Spots[f.Spot].At;
			yaw = m.Track.Spots[f.Spot].Yaw;
		}
		var left = Rotation.FromYaw( yaw ).Left;
		if ( passed == 1 && !placed ) at += left * (f.Slot % 2 == 0 ? 1f : -1f) * (m.Vehicle == ByCopter ? 5f : 3f) * M;
		at = Ground( m, at );
		f.Car = m.Room.SpawnVehicle( m.Vehicle == ByCar ? $"{CarName} {f.Slot % Paints.Length + 1}" : $"Race {m.Vehicle}", at + Vector3.Up * 40f, yaw, 0 );
		if ( f.Car != null )
		{
			f.Car.FreeFuel = true;
			f.Car.Held = m.State != "race";
		}
		if ( f.P == null )
		{
			if ( f.Car == null ) return;
			DefineBot( new PluginBot { Name = f.Bot, Behavior = "passive", Invulnerable = true } );   // each time: another game may use the name
			f.Body = m.Room.SpawnBot( f.Bot, at + Vector3.Up * 40f, yaw );
			if ( f.Body != null ) DriveBot( f.Body, f.Car );
			return;
		}
		f.P.LegInjury = 0f;
		f.P.Bleeding = 0f;
		f.P.Teleport( Ground( m, at + left * 90f ) + Vector3.Up * 10f );
		LookAt( f.P, at + Vector3.Up * 40f );
	}

	/// <summary>At the checkpoint they passed last, on both ways round.</summary>
	void AtGate( RaceMatch m, RacePlayer f )
	{
		var gate = (f.Passed.Count - 1) % m.Track.Gates.Count;
		f.Spot = m.Track.Gates[gate];
		if ( m.Track.Short != null ) f.Cut = m.Track.Short.Gates[gate];
	}

	/// <summary>The ground under a point, for this room: what was built or parked on the island is not there.</summary>
	Vector3 Ground( RaceMatch m, Vector3 at )
	{
		var top = at + Vector3.Up * 200f;
		if ( m.Circuit.Map )
		{
			// under a ceiling of the map, not on it
			var roof = RoomTrace.RunIn( Scene.Trace.Ray( at + Vector3.Up * 30f, top ).WithoutTags( "player", "trigger", "animal", "ragdoll", "mapmarker" ), m.Room.Id );
			if ( roof.Hit ) top = roof.EndPosition;
		}
		var hit = RoomTrace.RunIn( Scene.Trace.Ray( top, at + Vector3.Down * 8000f ).WithoutTags( "player", "trigger", "animal", "ragdoll", "mapmarker" ), m.Room.Id );
		return hit.Hit ? hit.EndPosition : at;
	}

	void ResetCommand( RustPlayer p )
	{
		var m = MatchOf( p );
		if ( m == null || m.State != "race" || m.In[p.SteamId].Done ) { Reply( p, "Only during a race." ); return; }
		var f = m.In[p.SteamId];
		if ( p.IsDead ) return;
		if ( RealTime.Now - f.ResetAt < 5f ) { Reply( p, "Wait a moment." ); return; }
		Place( m, f );
	}

	/// <summary>Five times a second: the cars. Every second: the lobbies, the clock, the cards.</summary>
	void Tick()
	{
		_ticks++;
		foreach ( var m in _matches.ToList() )
		{
			foreach ( var f in new List<RacePlayer>( m.In.Values ) )
			{
				if ( m.Room.Has( f.P ) ) continue;
				TakeOut( m, f.P );   // taken out of the room by something else
				CheckDone( m );
			}
			foreach ( var f in m.Bots ) if ( m.State == "race" && !f.Done ) Drive( m, f );
			foreach ( var f in All( m ) )
			{
				if ( m.State == "race" && !f.Done ) Follow( m, f );
				if ( m.State == "race" && !f.Done ) Rescue( m, f );
				if ( m.State == "race" && !f.Done ) Boost( m, f );
			}
			if ( _ticks % 5 == 0 ) Second( m );
		}
		if ( _ticks % 5 != 0 ) return;
		// who stopped watching
		foreach ( var p in Players )
		{
			if ( !_shown.ContainsKey( p.SteamId ) || SeenBy( p ) != null ) continue;
			RemoveHud( p, "card" );
			_shown.Remove( p.SteamId );
		}
	}

	void Second( RaceMatch m )
	{
		if ( m.State == "over" ) return;
		if ( m.State == "lobby" ) { if ( RealTime.Now >= m.Until ) StartRace( m ); return; }
		if ( m.State == "grid" && RealTime.Now >= m.Until ) CountDown( m );
		if ( m.State == "race" && RealTime.Now >= m.Until ) { End( m ); return; }
		foreach ( var f in new List<RacePlayer>( m.In.Values ) )
		{
			if ( !f.P.IsDead && f.P.DrivingVehicle == null ) f.P.LegInjury = 0f;   // thrown off a bike: with a bad leg nobody gets back on
			if ( f.P.IsDead ) Respawn( f.P );
			else if ( !f.Done && f.P.DrivingVehicle == null && RealTime.Now - f.ResetAt > 1f && SeatPlayer( f.P, f.Car ) ) continue;
			else if ( !f.Done && RealTime.Now - f.ResetAt > 5f && (f.Car == null || !f.Car.IsValid() || Meters( f.Car.WorldPosition, f.P.WorldPosition ) > 15) ) Place( m, f );
		}
		if ( m.State == "race" ) ShowCards( m );
	}

	/// <summary>3, 2, 1, GO, one a second.</summary>
	void CountDown( RaceMatch m )
	{
		m.Count--;
		foreach ( var f in m.In.Values )
		{
			Notify( f.P, new PluginNotice { Id = "race", Style = "banner", Place = "top", Title = m.Count > 0 ? m.Count.ToString() : "GO", Icon = "sports_score", Color = m.Count > 0 ? "#ffd200" : "#5be16b", Seconds = m.Count > 0 ? 1.5f : 2f, Sound = m.Count > 0 ? "plugin_coin" : "plugin_whistle" } );
			if ( m.Count == 0 && f.Car != null && f.Car.IsValid() ) f.Car.Held = false;
		}
		if ( m.Count > 0 ) return;
		m.GoAt = RealTime.NowDouble;
		m.Until = RealTime.Now + _config.MaxMinutes * 60f;
		m.State = "race";
	}

	/// <summary>The way since the last look against the next checkpoint: only that one counts, only at the wheel of their own car.</summary>
	void Follow( RaceMatch m, RacePlayer f )
	{
		var drives = f.Car != null && f.Car.IsValid() && (f.P == null || f.Car.Driver == f.P);
		var now = Clock( m );
		var at = drives ? f.Car.WorldPosition : Vector3.Zero;
		var from = f.Last;
		var since = f.LastAt;
		var moved = drives && f.Drove;
		f.Drove = drives;
		f.Last = at;
		f.LastAt = now;
		if ( !moved ) return;
		var share = m.Vehicle == ByCopter ? ThroughRing( m, f.Passed.Count, from, at ) : NearGate( m, f.Passed.Count, from.WithZ( 0f ), at.WithZ( 0f ) );
		if ( share >= 0f ) Pass( m, f, since + (now - since) * share );
	}

	/// <summary>Share of the way at which a car was the nearest to a checkpoint; -1: not near enough.</summary>
	float NearGate( RaceMatch m, int passed, Vector3 from, Vector3 at )
	{
		var gate = Gate( m, passed ).WithZ( 0f );
		var way = at - from;
		var share = way.LengthSquared < 0.01f ? 1f : Math.Clamp( (gate - from).Dot( way ) / way.LengthSquared, 0f, 1f );
		return (from + way * share).Distance( gate ) > _config.GateMeters * 39.37f ? -1f : share;
	}

	/// <summary>Share of the way at which a minicopter went through a ring, from either side; -1: it did not.</summary>
	float ThroughRing( RaceMatch m, int passed, Vector3 from, Vector3 at )
	{
		var middle = Gate( m, passed );
		var across = Rotation.FromYaw( m.Rings[passed % m.Rings.Count] ).Forward;
		var before = (from - middle).Dot( across );
		var after = (at - middle).Dot( across );
		if ( before == after || before * after > 0f ) return -1f;
		var share = before / (before - after);
		return (from + (at - from) * share).Distance( middle ) > RingMeters * M ? -1f : share;
	}

	void Pass( RaceMatch m, RacePlayer f, float time )
	{
		f.Passed.Add( time );
		if ( m.Track != null ) AtGate( m, f );
		f.Boost = Math.Min( 1f, f.Boost + BoostAtGate );
		var gates = m.Gates.Count;
		var lapDone = (f.Passed.Count - 1) % gates == 0;
		if ( f.P == null )
		{
			if ( lapDone ) f.Dares = Dares( f );
			if ( f.Passed.Count == Total( m ) ) BotDone( m, f );
			return;
		}
		if ( lapDone ) LapDone( m, f, time - f.Passed[f.Passed.Count - 1 - gates] );
		if ( f.Passed.Count < Total( m ) )
		{
			ShowNext( m, f );
			if ( lapDone && f.Passed.Count + gates == Total( m ) )
				Notify( f.P, new PluginNotice { Id = "race", Style = "banner", Place = "top", Title = "Last lap", Icon = "sports_score", Color = "#ffd200", Seconds = 3f, Sound = "plugin_bell" } );
			if ( !lapDone ) m.Room.PlaySound( "plugin_coin", f.P.WorldPosition );
			return;
		}
		f.Done = true;
		HideBoost( f );
		RemoveMarker( f.P, "next" );
		m.Places++;
		var place = m.Places;
		m.Scores[f.P.SteamId] = -place;
		Notify( f.P, new PluginNotice { Id = "race", Style = "banner", Place = "top", Title = m.In.Count + m.Bots.Count == 1 ? "Finished" : $"Finished, place {place}", Text = $"{Lap( time )}, best lap {Lap( f.BestLap )}", Icon = "emoji_events", Color = place == 1 ? "#ffd200" : Accent, Seconds = 7f, Sound = place == 1 && m.In.Count > 1 ? "plugin_cheer" : "plugin_win" } );
		if ( !m.Finished )
		{
			FirstDone( m, f );
			if ( m.In.Count > 1 && !m.Private ) Broadcast( $"<color=#ffd200><b>{f.P.DisplayName}</b></color> wins the race on {TrackOf( m )} in {Lap( time )}." );
		}
		CheckDone( m );
		if ( m.State == "race" ) After( 4f, () => { if ( m.State == "race" && MatchOf( f.P ) == m ) WatchOthers( m, f ); } );
	}

	/// <summary>The others have a minute left.</summary>
	void FirstDone( RaceMatch m, RacePlayer f )
	{
		m.Finished = true;
		m.Winner = NameOf( f );
		m.Until = Math.Min( m.Until, RealTime.Now + _config.LastSeconds );
		foreach ( var other in m.In.Values )
			if ( !other.Done ) Notify( other.P, new PluginNotice { Id = "end", Title = $"{NameOf( f )} finished", Text = "The race ends in {time}", Icon = "sports_score", Color = Accent, Seconds = Math.Max( 1f, m.Until - RealTime.Now ), Progress = true } );
	}

	/// <summary>It brakes, then leaves the track.</summary>
	void BotDone( RaceMatch m, RacePlayer f )
	{
		f.Done = true;
		m.Places++;
		if ( f.Car != null ) f.Car.StopDriving();
		if ( !m.Finished ) FirstDone( m, f );
		After( 4f, () => { if ( m.State == "race" ) RemoveBotCar( f ); } );
	}

	/// <summary>Finished before the others: they watch them, and their car is no obstacle.</summary>
	void WatchOthers( RaceMatch m, RacePlayer f )
	{
		m.Room.Watch( f.P );
		var car = f.Car;
		f.Car = null;
		if ( car != null ) RemoveVehicle( car );
	}

	void LapDone( RaceMatch m, RacePlayer f, float lap )
	{
		if ( f.BestLap == 0f || lap < f.BestLap ) f.BestLap = lap;
		var id = f.P.SteamId;
		var laps = Records( m.Circuit, m.Vehicle );
		var first = Fastest( laps, 1 );
		// a private race is between friends
		var record = !m.Private && (first.Count == 0 || lap < laps[first[0]]);
		var own = !m.Private && (!laps.ContainsKey( id ) || lap < laps[id]);
		if ( own )
		{
			laps[id] = lap;
			SaveData( _data );
		}
		Notify( f.P, new PluginNotice { Id = "lap", Title = Lap( lap ), Text = record ? "Circuit record" : own ? "Your best lap" : "", Icon = "timer", Color = record ? "#ffd200" : Accent, Seconds = 5f, Sound = record ? "plugin_streak_2" : "plugin_level" } );
		if ( record && first.Count > 0 ) Broadcast( $"<b>{f.P.DisplayName}</b> sets the lap record of {TrackOf( m )}: <color={Accent}>{Lap( lap )}</color>." );
	}

	void ShowNext( RaceMatch m, RacePlayer f )
	{
		var number = f.Passed.Count % m.Gates.Count;
		var label = number > 0 ? $"Checkpoint {number}" : f.Passed.Count + 1 == Total( m ) ? "Finish" : "Start line";
		SetMarker( f.P, "next", Gate( m, f.Passed.Count ) + Vector3.Up * 80f, label, "sports_score", Accent );
	}

	/// <summary>Who passed more checkpoints is ahead; at the same one, who passed it first. The gap is taken there.</summary>
	void ShowCards( RaceMatch m )
	{
		var left = All( m );
		if ( left.Count == 0 ) return;
		var rows = new List<string>();
		RacePlayer leader = null;
		while ( left.Count > 0 )
		{
			var best = left[0];
			foreach ( var f in left )
			{
				var n = f.Passed.Count;
				if ( n > best.Passed.Count || (n == best.Passed.Count && f.Passed[n - 1] < best.Passed[n - 1]) ) best = f;
			}
			left.Remove( best );
			if ( leader == null ) leader = best;
			var last = best.Passed.Count - 1;
			var tenths = Math.Max( 0, (int)((best.Passed[last] - leader.Passed[last]) * 10f) );   // under 0: ahead of the leader there, overtaken since
			var gap = best.Done ? Lap( best.Passed[last] ) : best == leader ? "-" : $"+{tenths / 10}.{tenths % 10}";
			rows.Add( $"<color={Inks[best.Slot % Inks.Length]}>{rows.Count + 1}.</color> {Short( NameOf( best ) )}|{Math.Min( m.Laps, last / m.Gates.Count + 1 )}/{m.Laps}|{gap}" );
		}
		foreach ( var p in Audience( m ) )
		{
			RacePlayer f = null;   // null: they came to watch
			if ( m.In.ContainsKey( p.SteamId ) ) f = m.In[p.SteamId];
			var text = f != null && f.BestLap > 0f ? $"<b>{m.Circuit.Name}</b>  best {Lap( f.BestLap )}" : $"<b>{m.Circuit.Name}</b>";
			var shown = new List<string> { "Racer|Lap|Gap" };
			foreach ( var row in rows ) shown.Add( f != null && row.Contains( $"</color> {Short( p.DisplayName )}|" ) ? row.Replace( "</color> ", $"</color> <color={Accent}>" ).Replace( "|", $"</color>|<color={Accent}>" ) + "</color>" : row );
			var card = m.Id + text + string.Join( "\n", shown );
			if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == card ) continue;
			_shown[p.SteamId] = card;
			SetHud( p, "card", new PluginHudBlock { X = 100, Y = 50, Look = "card", Color = Accent, Text = text, Header = true, Rows = shown } );
		}
	}

	void CheckDone( RaceMatch m )
	{
		if ( m.In.Count == 0 ) { Close( m ); return; }
		if ( m.State != "race" ) return;
		foreach ( var f in m.In.Values ) if ( !f.Done ) return;
		End( m );
	}

	void End( RaceMatch m )
	{
		if ( m.State == "race" ) ShowCards( m );
		m.State = "over";
		foreach ( var f in m.In.Values ) HideBoost( f );
		foreach ( var f in m.Bots ) if ( f.Car != null && f.Car.IsValid() ) f.Car.StopDriving();
		foreach ( var f in m.In.Values )
			if ( !f.Done ) Notify( f.P, new PluginNotice { Id = "race", Style = "banner", Place = "top", Title = "The race is over", Text = "Back home in {time}", Icon = "sports_score", Color = Accent, Seconds = 7f, Sound = "plugin_lose" } );
		// who finished before the others sees who won too
		if ( m.In.Count + m.Bots.Count > 1 )
			foreach ( var p in Audience( m ) )
				Notify( p, new PluginNotice { Id = "end", Title = m.Winner == "" ? "Nobody finished" : $"{m.Winner} wins the race", Text = "Back home in {time}", Icon = "emoji_events", Color = "#ffd200", Seconds = 7f } );
		foreach ( var f in m.In.Values ) if ( !f.Done ) m.Scores[f.P.SteamId] = f.Passed.Count - 10000;   // after those who finished, the farthest first
		MatchOver( m.Id, m.Scores );
		After( 7f, () => { if ( _matches.Contains( m ) ) Finish( m ); } );
	}

	void Finish( RaceMatch m )
	{
		foreach ( var f in new List<RacePlayer>( m.In.Values ) )
		{
			Leave( m, f.P );
			if ( !m.Finished || m.Private ) continue;   // an admin's stop; an evening of Party has its own order
			_played[f.P.SteamId] = m;
			Notify( f.P, new PluginNotice { Id = "again", Title = $"Race on {m.Circuit.Name}", Text = f.BestLap > 0f ? $"Your best lap: {Lap( f.BestLap )}. Race again?" : "Race again?", Icon = "sports_score", Color = Accent, Seconds = 15f, Accept = "/race again", AcceptText = "Again", RefuseText = "No" } );
		}
		Close( m );
	}

	/// <summary>The cars and the checkpoints go with the room; who was watching goes back where they were.</summary>
	void Close( RaceMatch m )
	{
		_matches.Remove( m );
		m.State = "over";
		m.Room.Close();
	}

	/// <summary>No more part of the race: their car and HUD go.</summary>
	void TakeOut( RaceMatch m, RustPlayer p )
	{
		var car = m.In[p.SteamId].Car;
		HideBoost( m.In[p.SteamId] );
		m.In.Remove( p.SteamId );
		if ( car != null ) RemoveVehicle( car );   // they get out first: the room then puts them back on foot
		RemoveHud( p, "card" );
		_shown.Remove( p.SteamId );
		RemoveMarker( p, "next" );
		RemoveButton( p, "reset" );
		RemoveMinimap( p );
	}

	// ------------------------------------------------------------------ in and out

	/// <summary>Calls for players, once a minute at most: joining and leaving in a loop must not fill the chat.</summary>
	void Invite( RustPlayer by, RaceMatch m, string text )
	{
		if ( RealTime.Now - _saidAt < 60f ) return;
		_saidAt = RealTime.Now;
		Broadcast( $"{text} <b>/race join</b> to play." );
		foreach ( var p in Players )
			if ( p != by && !p.IsDead && Playing( p ) == "" && RoomOf( p ) == null ) Notify( p, new PluginNotice { Id = "invite", Title = "Race", Text = text, Icon = "sports_score", Color = Accent, Seconds = 12f, Accept = $"/games join race {m.Id}", AcceptText = "Join", RefuseText = "Not now" } );
	}

	/// <summary>Why this player cannot come in now; "" when they can.</summary>
	string Refusal( RustPlayer p )
	{
		var why = CannotPlay( p );
		if ( why != "" ) return why;
		var blocked = CallPlugin( "RaidBlock", "blocked", p.SteamId );
		return blocked == null || blocked == "" || blocked == "0" ? "" : "Not during a raid.";
	}

	/// <summary>Into the room. False: they stay out.</summary>
	bool PutAside( RaceMatch m, RustPlayer p )
	{
		if ( !m.Room.Add( p, aside: true ) ) { Reply( p, "You cannot play now." ); return false; }   // the game keeps their things and gives them back
		CloseMenu( p );
		_data.Names[p.SteamId] = p.DisplayName;
		SaveData( _data );
		return true;
	}

	/// <summary>Out of the room, which puts them back where they were, with their own things.</summary>
	void Leave( RaceMatch m, RustPlayer p )
	{
		TakeOut( m, p );   // first: the room respawns the dead, who must not get the hooks of a player here
		m.Room.Remove( p );
		CloseNotice( p, "end" );   // its time left is of this race
	}

	long LastWipe()
	{
		foreach ( var save in Scene.GetAllComponents<WorldSave>() ) return save.LastWipe;
		return 0;
	}

	/// <summary>They left the server from a game of an older version, which kept their things.</summary>
	void GiveOld( RustPlayer p )
	{
		if ( !_data.Kept.ContainsKey( p.SteamId ) ) return;
		var old = _data.Kept[p.SteamId];
		_data.Kept.Remove( p.SteamId );
		SaveData( _data );
		if ( (old.Wipe != 0 && old.Wipe != LastWipe()) || old.Given == p.GameObject.Id.ToString() ) return;
		if ( p.IsDead ) Respawn( p );
		RestoreInventory( p, old.Inventory );
		Reply( p, "Your things from before the game are back." );
	}

	// ------------------------------------------------------------------ hooks

	public override void OnPlayerConnected( RustPlayer player ) => GiveOld( player );

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		if ( LeaveQueue( player.SteamId ) ) After( 0f, Lobby );
		foreach ( var m in _matches.ToList() )
		{
			if ( !m.In.ContainsKey( player.SteamId ) ) continue;
			Leave( m, player );
			CheckDone( m );
		}
	}

	/// <summary>No /home or /tpa out of the game.</summary>
	public override string CanRunCommand( RustPlayer player, string command, string[] args ) =>
		MatchOf( player ) != null && command != "race" && !IsAdmin( player ) ? "Leave the game first: /race leave" : null;

	/// <summary>Racers are not hurt.</summary>
	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info ) => MatchOf( victim ) != null ? false : null;

	public override void OnPlayerRespawned( RustPlayer player )
	{
		var m = MatchOf( player );
		if ( m == null ) return;
		player.Inventory.Clear();
		m.In[player.SteamId].Drove = false;
	}

	public override bool? CanDamageVehicle( Vehicle vehicle, RustLegacy.DamageInfo info ) => IsRaceCar( vehicle ) ? false : null;

	/// <summary>Their own car only, and nobody else takes it.</summary>
	public override bool? CanEnterVehicle( RustPlayer player, Vehicle vehicle )
	{
		var m = MatchOf( player );
		if ( m == null ) return IsRaceCar( vehicle ) ? false : null;
		return m.In[player.SteamId].Car == vehicle && (m.State == "race" || m.State == "grid");
	}

	public override bool? CanExitVehicle( RustPlayer player, Vehicle vehicle )
	{
		var m = MatchOf( player );
		if ( m == null || m.In[player.SteamId].Done || m.State == "over" ) return null;
		Reply( player, "/race reset puts your car back, /race leave ends your race." );
		return false;
	}

	// racers own nothing
	public override bool? CanDropDeathBag( RustPlayer player ) => MatchOf( player ) != null ? false : null;
	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) => MatchOf( player ) != null ? false : null;
}
