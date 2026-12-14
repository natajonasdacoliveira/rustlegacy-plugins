// Stations: puts the other plugins in the world. A merchant opens the shop, a spool signs you up for the race, a crate opens the cases:
// walk up and press E, nothing to type.
// Admins: look at the ground, type /station (or Stations in the plugin menu, P), choose a look, click a plugin. Then its window: the
// body (pose, clothes, item in hand, turn, size), the sign, an item that floats over it, a halo and a light, all shown in 3D before you save.
// Whatever a plugin put in the plugin menu can be placed (AddTile), or any other command you write ("info rules").
// "Walk through" (Body tab) opens it to whoever walks into it, without E: the Gate look is made for that. The Winners board look opens
// nothing: it shows the five players who won the most matches of the mini-games.
// The objects to choose from are in the settings: add your own models, from the game or a sbox.game package.
// It shows Tiles, RunCommand, signs, floating items, glows, posed NPCs and props of the plugin API.
// Install: copy this file into the server's data folder, plugins/Stations.cs. Settings: plugins/config/Stations.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class StationsLook
{
	public string Name { get; set; } = "";
	/// <summary>A model of the game or a sbox.game package; empty: a person, with the body below.</summary>
	public string Model { get; set; } = "";
	/// <summary>"Survivor", "Pilot" or "Soldier"; "None": nobody, only the floating item and the sign.</summary>
	public string Body { get; set; } = "Survivor";
	/// <summary>What a person wears and holds: item → amount.</summary>
	public Dictionary<string, int> Kit { get; set; } = new Dictionary<string, int>();
	/// <summary>The item that floats there when the station has none; a look without it and without a body is a sign alone.</summary>
	public string Item { get; set; } = "";
	/// <summary>Its heading in the Look tab.</summary>
	public string Group { get; set; } = "";
	/// <summary>A second model at the same place, that nobody bumps into, in the station's color: the veil of a gate.</summary>
	public string Veil { get; set; } = "";
	/// <summary>Players walk through it instead of pressing E, unless the station says otherwise.</summary>
	public bool Walk { get; set; }
	/// <summary>The board of the winners, and nothing else.</summary>
	public bool Board { get; set; }
	/// <summary>Degrees added so that its front looks at whoever places it.</summary>
	public float Turn { get; set; }
}

public class StationsConfig
{
	public List<StationsLook> Looks { get; set; } = new List<StationsLook>
	{
		new StationsLook { Name = "Merchant", Group = "People", Body = "Pilot" },
		new StationsLook { Name = "Guard", Group = "People", Body = "Soldier" },
		new StationsLook { Name = "Survivor", Group = "People", Kit = new Dictionary<string, int> { ["Leather Vest"] = 1, ["Leather Pants"] = 1, ["Leather Boots"] = 1 } },
		new StationsLook { Name = "Gate", Group = "Gates", Model = "models/plugins/outpost/portal.vmdl", Veil = "models/plugins/outpost/portal_glow.vmdl", Walk = true },
		new StationsLook { Name = "Sign only", Group = "No body", Body = "None" },
		new StationsLook { Name = "Floating item", Group = "No body", Body = "None", Item = "M4" },
		new StationsLook { Name = "Winners board", Group = "No body", Body = "None", Board = true },
		new StationsLook { Name = "Crate", Group = "Boxes", Model = "models/legacy/woodboxlarge/woodboxlarge.vmdl", Turn = 90f },
		new StationsLook { Name = "Supply crate", Group = "Boxes", Model = "models/legacy/supplycrate/supplycrate_box.vmdl" },
		new StationsLook { Name = "Weapon box", Group = "Boxes", Model = "models/legacy/weaponlootbox/weaponlootbox.vmdl" },
		new StationsLook { Name = "Medical box", Group = "Boxes", Model = "models/legacy/medicallootbox/medicallootbox.vmdl" },
		new StationsLook { Name = "Ammo box", Group = "Boxes", Model = "models/legacy/ammolootbox/ammolootbox.vmdl" },
		new StationsLook { Name = "Loot box", Group = "Boxes", Model = "models/legacy/boxloot/boxloot.vmdl" },
		new StationsLook { Name = "Sack", Group = "Boxes", Model = "models/legacy/lootsack/lootsack.vmdl" },
		new StationsLook { Name = "Workbench", Group = "Furniture", Model = "models/legacy/workbench/workbench.vmdl", Turn = 90f },
		new StationsLook { Name = "Repair bench", Group = "Furniture", Model = "models/legacy/repairbench/repairbench.vmdl" },
		new StationsLook { Name = "Furnace", Group = "Furniture", Model = "models/legacy/furnace/furnace.vmdl" },
		new StationsLook { Name = "Camp fire", Group = "Furniture", Model = "models/legacy/campfire/campfire.vmdl" },
		new StationsLook { Name = "Bed", Group = "Furniture", Model = "models/legacy/singlebed/singlebed.vmdl" },
		new StationsLook { Name = "Barrel", Group = "Decor", Model = "models/legacy/barrelgreen/barrelgreen.vmdl" },
		new StationsLook { Name = "Red barrel", Group = "Decor", Model = "models/legacy/barrelred/barrelred.vmdl" },
		new StationsLook { Name = "Spool", Group = "Decor", Model = "models/legacy/spool_a1_01/spool_a1_01.vmdl" },
		new StationsLook { Name = "Tires", Group = "Decor", Model = "models/legacy/tirestack1/tirestack1.vmdl" },
		new StationsLook { Name = "Pallet", Group = "Decor", Model = "models/legacy/pallet/pallet.vmdl" },
		new StationsLook { Name = "Wood pile", Group = "Decor", Model = "models/legacy/woodpile/woodpile.vmdl" },
	};
	/// <summary>The colors to choose from, name → "#rrggbb". "Auto" follows what the station opens: money amber, fights red, games lime, the rest white.</summary>
	public Dictionary<string, string> Colors { get; set; } = new Dictionary<string, string> { ["Lime"] = "#ccff00", ["White"] = "#f2eade", ["Amber"] = "#ffcc00", ["Orange"] = "#f97316", ["Red"] = "#ff5a4d" };
}

public class StationsPlace
{
	public int Id { get; set; }
	public string Look { get; set; } = "";
	public string Text { get; set; } = "";
	/// <summary>The chat command E runs, as the player who pressed it.</summary>
	public string Command { get; set; } = "";
	public string Icon { get; set; } = "extension";
	public bool Map { get; set; }
	/// <summary>Walking into it runs the command, E does nothing.</summary>
	public bool Walk { get; set; }
	public Vector3 Position { get; set; }
	public float Yaw { get; set; }
	/// <summary>Its sign: a smaller line, the heading of its plugin in the menu (color Auto), a name of the settings' Colors.</summary>
	public string Note { get; set; } = "";
	public string Category { get; set; } = "";
	public string Color { get; set; } = "Auto";
	public string Style { get; set; } = "Plate";
	public string Side { get; set; } = "Above";
	/// <summary>Height of the letters in centimeters, then centimeters from its usual place, degrees round the station (Front), and percents.</summary>
	public float Letters { get; set; } = 15f;
	public float Raise { get; set; }
	public float Right { get; set; }
	public float Forward { get; set; }
	public float Around { get; set; }
	public float Opacity { get; set; } = 100f;
	public float Glow { get; set; }
	/// <summary>A person: their pose, an armor set ("Default": the look's own kit), what they hold.</summary>
	public string Pose { get; set; } = "Idle";
	public string Wears { get; set; } = "Default";
	public string Holds { get; set; } = "";
	/// <summary>An object's size in percent.</summary>
	public float Scale { get; set; } = 100f;
	/// <summary>The item that floats over it, Turning, Still or Icon; centimeters, and degrees a second.</summary>
	public string Item { get; set; } = "";
	public string ItemStyle { get; set; } = "Turning";
	public float ItemSize { get; set; } = 50f;
	public float ItemRaise { get; set; }
	public float ItemForward { get; set; }
	public float ItemSpeed { get; set; } = 60f;
	/// <summary>"None", "Auto" (the sign's color) or a name of the settings' Colors; meters of the light.</summary>
	public string Halo { get; set; } = "None";
	public float HaloWidth { get; set; } = 25f;
	public string Light { get; set; } = "None";
	public float LightMeters { get; set; } = 4f;
}

public class StationsWinner
{
	public string Name { get; set; } = "";
	public int Wins { get; set; }
}

public class StationsData
{
	public int LastId { get; set; }
	public List<StationsPlace> Places { get; set; } = new List<StationsPlace>();
	/// <summary>SteamID → matches won, for the winners board.</summary>
	public Dictionary<string, StationsWinner> Winners { get; set; } = new Dictionary<string, StationsWinner>();
	/// <summary>Settings written by an older version got the Gate and the Winners board: one that is taken out of them stays out.</summary>
	public bool Looks2 { get; set; }
}

/// <summary>Which stations may take a player who walks into them.</summary>
public class StationsWalker
{
	/// <summary>RealTime from which the place the host reads for them is sure.</summary>
	public float Sure { get; set; }
	/// <summary>Stations they were seen out of since these last took them.</summary>
	public List<int> Open { get; set; } = new List<int>();
}

/// <summary>What an admin is changing, not saved yet, and the tab they are on.</summary>
public class StationsDraft
{
	public int Id { get; set; }
	public string Tab { get; set; } = "look";
	public StationsPlace Place { get; set; }
}

public class Stations : RustPlugin
{
	const string Accent = "#ccff00";
	const string BoardTitle = "Most wins";
	const float M = 39.37f;

	public override string Description => "People and objects that open the other plugins: walk up, press E. /station places them (admins)";

	StationsConfig _config;
	StationsData _data;
	readonly Dictionary<int, HostileBot> _people = new Dictionary<int, HostileBot>();
	readonly Dictionary<int, GameObject> _props = new Dictionary<int, GameObject>();
	readonly Dictionary<int, GameObject> _veils = new Dictionary<int, GameObject>();
	readonly Dictionary<int, PluginZone> _zones = new Dictionary<int, PluginZone>();
	/// <summary>Two players of a match → RealTime from which a win between them counts again.</summary>
	readonly Dictionary<string, float> _rated = new Dictionary<string, float>();
	readonly Dictionary<string, StationsWalker> _walkers = new Dictionary<string, StationsWalker>();
	readonly Dictionary<string, StationsDraft> _drafts = new Dictionary<string, StationsDraft>();

	public override void OnLoaded()
	{
		_config = LoadConfig<StationsConfig>();
		_data = LoadData<StationsData>();
		if ( !_data.Looks2 )
		{
			var added = false;
			foreach ( var look in new StationsConfig().Looks )
			{
				if ( (!look.Walk && !look.Board) || LookOf( look.Name ) != null ) continue;
				_config.Looks.Add( look );
				added = true;
			}
			if ( added ) SaveConfig( _config );
			_data.Looks2 = true;
			SaveData( _data );
		}
		AddCommand( "station", OnCommand, "Place people and objects that open the plugins", true, "" );
		AddTile( new PluginTile { Label = "Stations", Command = "/station", Icon = "add_location", AdminOnly = true, Description = "Place people and objects that open the plugins" } );
		foreach ( var place in _data.Places ) Build( place );
		foreach ( var p in Players ) Show( p );
		Every( 1f, Watch );
	}

	public override void OnPlayerConnected( RustPlayer player )
	{
		_walkers.Remove( player.SteamId );
		Show( player );
	}
	public override void OnPlayerRespawned( RustPlayer player ) { _walkers.Remove( player.SteamId ); }
	public override void OnPlayerDisconnected( RustPlayer player )
	{
		_drafts.Remove( player.SteamId );
		_walkers.Remove( player.SteamId );
	}

	StationsLook LookOf( string name )
	{
		foreach ( var look in _config.Looks ) if ( string.Equals( look.Name, name, StringComparison.OrdinalIgnoreCase ) ) return look;
		return null;
	}

	string AutoColor( StationsPlace place ) => place.Category == "Money" ? "#ffcc00" : place.Category == "Fights and raids" ? "#ff5a4d" : place.Category == "Play" ? Accent : "#f2eade";
	string ColorOf( StationsPlace place ) => _config.Colors.ContainsKey( place.Color ) ? _config.Colors[place.Color] : AutoColor( place );
	/// <summary>Of its halo or its light; "": none.</summary>
	string GlowColor( StationsPlace place, string name ) => name == "None" ? "" : _config.Colors.ContainsKey( name ) ? _config.Colors[name] : ColorOf( place );
	bool IsPerson( StationsLook look ) => look.Model == "" && look.Body != "None";

	PluginSign SignOf( StationsPlace place, StationsLook look ) => new PluginSign
	{
		Text = look.Board ? BoardTitle : place.Text, Note = place.Note, Icon = place.Icon, Color = ColorOf( place ), Style = place.Style == "Text" ? "text" : "plate",
		Place = place.Side == "Front" && (look.Body != "None" || SignAlone( place, look )) ? "front" : "above", Person = IsPerson( look ), Yaw = place.Around - look.Turn,
		Raise = place.Raise / 100f + (SignAlone( place, look ) ? 1.3f : place.Side == "Front" || ItemOf( place, look ) != null ? 0f : Lower( place, look )), Right = place.Right / 100f,
		Forward = place.Forward / 100f + (place.Side == "Front" && Lower( place, look ) != 0f ? 0.3f : 0f), Opacity = place.Opacity / 100f, Glow = place.Glow / 100f,
		Size = place.Letters, Meters = place.Letters > 20f ? 50f : 25f,
	};

	bool SignAlone( StationsPlace place, StationsLook look ) => look.Model == "" && look.Body == "None" && ItemOf( place, look ) == null;

	PluginFloat ItemOf( StationsPlace place, StationsLook look )
	{
		var item = place.Item == "" ? look.Item : place.Item;
		if ( item == "" ) return null;
		return new PluginFloat { Item = item, Style = place.ItemStyle == "Icon" ? "icon" : place.ItemStyle == "Still" ? "still" : "turn", Size = place.ItemSize,
			Raise = place.ItemRaise / 100f + Lower( place, look ), Forward = place.ItemForward / 100f, Speed = place.ItemSpeed };
	}

	PluginGlow HaloOf( StationsPlace place )
	{
		var color = GlowColor( place, place.Halo );
		return color == "" ? null : new PluginGlow { Color = color, Width = place.HaloWidth / 100f, Meters = 40f };
	}

	Dictionary<string, int> KitOf( StationsPlace place, StationsLook look )
	{
		if ( place.Wears == "Default" ) return look.Kit;
		var kit = new Dictionary<string, int>();
		if ( place.Wears != "Nothing" ) foreach ( var part in new string[] { "Helmet", "Vest", "Pants", "Boots" } ) kit[$"{place.Wears} {part}"] = 1;
		return kit;
	}

	/// <summary>"survivor", "soldier", "none" or "object": the fields its Body tab shows.</summary>
	string KindOf( StationsLook look ) => look == null ? "" : look.Model != "" ? "object" : look.Body == "None" ? "none" : look.Body == "Survivor" ? "survivor" : "soldier";
	List<string> Poses( string kind ) => kind == "survivor" ? new List<string> { "Idle", "Crouch", "Work", "Walk", "Run", "Sleep" } : new List<string> { "Idle", "Aim", "Reload", "Crouch", "Walk", "Run" };
	/// <summary>Meters between a standing head and this one.</summary>
	float Lower( StationsPlace place, StationsLook look ) => !IsPerson( look ) ? 0f : place.Pose == "Crouch" ? -0.45f : place.Pose == "Sleep" ? -1.3f : 0f;

	string PoseOf( StationsPlace place ) => place.Pose == "Idle" ? "" : place.Pose.ToLowerInvariant();

	List<string> Worn( StationsPlace place, StationsLook look )
	{
		var wears = new List<string>();
		foreach ( var item in KitOf( place, look ).Keys ) wears.Add( item );
		return wears;
	}

	/// <summary>What the window shows on its right.</summary>
	PluginPreview PreviewOf( StationsPlace place, StationsLook look )
	{
		return new PluginPreview { Model = look.Model, Body = look.Body, Wears = Worn( place, look ), Pose = PoseOf( place ), Holds = place.Holds, Scale = look.Model == "" ? 1f : place.Scale / 100f,
			Sign = SignOf( place, look ), Item = ItemOf( place, look ), Light = GlowColor( place, place.Light ) };
	}

	void Build( StationsPlace place )
	{
		var look = LookOf( place.Look );
		if ( look == null ) { Log.Warning( $"[Stations] {place.Text}: no look called '{place.Look}' in the settings" ); return; }
		GameObject prop = null;
		if ( IsPerson( look ) )
		{
			DefineBot( new PluginBot { Name = look.Name, Base = look.Body, Kit = KitOf( place, look ), Pose = PoseOf( place ), Holds = place.Holds, Behavior = "passive", Invulnerable = true, HideName = true, UseLabel = place.Walk ? "" : "Open" } );
			var person = SpawnBot( look.Name, place.Position, place.Yaw );
			if ( person == null ) return;
			_people[place.Id] = person;
			prop = SpawnSign( place.Position, SignOf( place, look ), place.Yaw );
		}
		else if ( look.Board ) prop = SpawnBoard( place.Position + Vector3.Up * (1f + place.Raise / 100f) * M, place.Yaw, WinnersOf( place ) );
		else
		{
			prop = look.Model == "" ? SpawnSign( place.Position, null, place.Yaw ) : SpawnProp( look.Model, place.Position, place.Yaw + look.Turn );
			if ( prop == null ) return;
			if ( look.Model != "" ) SetPropLook( prop, "#ffffff", place.Scale / 100f );
			if ( !place.Walk ) SetPropUse( prop, "Open" );
			SetPropSign( prop, SignOf( place, look ) );
		}
		_props[place.Id] = prop;
		if ( look.Veil != "" )
		{
			_veils[place.Id] = SpawnProp( look.Veil, place.Position, place.Yaw + look.Turn, false );
			SetPropLook( _veils[place.Id], ColorOf( place ), place.Scale / 100f );
		}
		if ( place.Walk && !look.Board )
		{
			var size = look.Model == "" ? 1f : place.Scale / 100f;
			// a gate: its opening, 4 m wide and 4.2 m high, and 1 m on each side of the veil. The rest is solid: 1.5 m around it
			_zones[place.Id] = look.Veil != "" ? AddBoxZone( $"walk{place.Id}", place.Position + Vector3.Up * 1.6f * size * M, 2f, 4f * size, 2.6f * size, place.Yaw + look.Turn )
				: AddZone( $"walk{place.Id}", place.Position, 1.5f * Math.Max( 1f, size ), 2.5f );
		}
		SetPropItem( prop, ItemOf( place, look ) );
		var light = GlowColor( place, place.Light );
		if ( light != "" ) SetLight( prop, light, place.LightMeters );
	}

	void Clear( StationsPlace place )
	{
		foreach ( var p in Players ) { RemoveMapIcon( p, $"station{place.Id}" ); RemoveGlow( p, $"station{place.Id}" ); }
		if ( _people.ContainsKey( place.Id ) ) RemoveBot( _people[place.Id] );
		if ( _props.ContainsKey( place.Id ) ) RemoveProp( _props[place.Id] );
		if ( _veils.ContainsKey( place.Id ) ) RemoveProp( _veils[place.Id] );
		RemoveZone( $"walk{place.Id}" );
		_people.Remove( place.Id );
		_props.Remove( place.Id );
		_veils.Remove( place.Id );
		_zones.Remove( place.Id );
		foreach ( var walker in _walkers.Values ) walker.Open.Remove( place.Id );   // moved onto someone, it does not take them
	}

	/// <summary>Each player has their own map and halos.</summary>
	void Show( RustPlayer p )
	{
		foreach ( var place in _data.Places )
		{
			if ( place.Map ) SetMapIcon( p, $"station{place.Id}", place.Position, new PluginMapIcon { Icon = place.Icon, Color = ColorOf( place ), Label = place.Text, Edge = false } );
			var halo = HaloOf( place );
			if ( halo == null || !_props.ContainsKey( place.Id ) ) continue;
			SetGlow( p, $"station{place.Id}", _people.ContainsKey( place.Id ) ? _people[place.Id].GameObject : _props[place.Id], halo );
		}
	}

	void Rebuild( StationsPlace place )
	{
		Clear( place );
		Build( place );
	}

	// ------------------------------------------------------------------ players

	public override void OnBotUse( RustPlayer player, HostileBot bot )
	{
		foreach ( var place in _data.Places ) if ( _people.ContainsKey( place.Id ) && _people[place.Id] == bot ) { Open( player, place ); return; }
	}

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		foreach ( var place in _data.Places ) if ( _props.ContainsKey( place.Id ) && _props[place.Id] == prop ) { Open( player, place ); return; }
	}

	void Open( RustPlayer p, StationsPlace place )
	{
		if ( !RunCommand( p, place.Command ) ) Notify( p, "Closed for now" );   // its plugin is off
	}

	bool IsAway( RustPlayer p ) => p.IsDead || p.Watching || RoomOf( p ) != null || Playing( p ) != "";

	/// <summary>A mini-game gives a player back where they stood, perhaps inside the gate that sent them there: a station takes again only who was seen
	/// out of it since, alive and on the island. So neither who arrives, respawns or is brought inside it.</summary>
	public override void OnZoneEnter( RustPlayer player, PluginZone zone )
	{
		if ( IsAway( player ) || player.IsFlying || player.Seated || !_walkers.ContainsKey( player.SteamId ) ) return;
		foreach ( var place in _data.Places )
			if ( _zones.ContainsKey( place.Id ) && _zones[place.Id] == zone && _walkers[player.SteamId].Open.Remove( place.Id ) ) { Open( player, place ); return; }
	}

	void Watch()
	{
		if ( _zones.Count == 0 ) return;
		foreach ( var p in Players )
		{
			if ( !_walkers.ContainsKey( p.SteamId ) ) _walkers[p.SteamId] = new StationsWalker { Sure = RealTime.Now + 3f };
			var walker = _walkers[p.SteamId];
			if ( IsAway( p ) )
			{
				// their own machine does the move back: until then the host still reads where they were in the game, which looks like out of the gate
				walker.Sure = RealTime.Now + 3f;
				walker.Open.Clear();
			}
			if ( RealTime.Now < walker.Sure ) continue;
			foreach ( var zone in _zones ) if ( !walker.Open.Contains( zone.Key ) && !zone.Value.Contains( p.WorldPosition ) ) walker.Open.Add( zone.Key );
		}
	}

	// ------------------------------------------------------------------ the winners board

	PluginBoard WinnersOf( StationsPlace place )
	{
		var left = new List<StationsWinner>( _data.Winners.Values );
		var rows = new List<string>();
		while ( rows.Count < 5 && left.Count > 0 )
		{
			var best = left[0];
			foreach ( var w in left ) if ( w.Wins > best.Wins ) best = w;
			left.Remove( best );
			rows.Add( $"{rows.Count + 1}. {best.Name} | {best.Wins}" );
		}
		if ( rows.Count == 0 ) rows.Add( Lang.Msg( "Could be you" ) );
		// the title takes two lines, and the edges one and a half
		return new PluginBoard { Title = BoardTitle, Icon = "emoji_events", Color = ColorOf( place ), Size = place.Letters, Width = place.Letters * 0.2f, Height = place.Letters * 0.093f,
			Columns = new List<PluginBoardColumn> { new PluginBoardColumn { Rows = rows } } };
	}

	public override void OnMatchOver( string game, string id, Dictionary<string, int> scores )
	{
		var best = "";
		var even = false;
		foreach ( var score in scores )
		{
			if ( best != "" && score.Value < scores[best] ) continue;
			even = best != "" && score.Value == scores[best];
			best = score.Key;
		}
		if ( scores.Count < 2 || even ) return;
		// bots are not in the scores: the best of who lost to them did not win, and these games give their real winner a score of their own. The horde always wins
		var top = scores[best];
		if ( game == "horde" || ((game == "br" || game == "lava") && top != 0) || (game == "race" && top != -1) || (game == "arena" && top != int.MaxValue) ) return;
		var p = FindPlayer( best );
		var match = p == null ? null : MatchIn( game, p );
		if ( p == null || (match != null && match.Private) ) return;   // two friends in private would climb as they please
		if ( scores.Count == 2 )
		{
			// nor in public: a win counts once per pair and per half hour, whoever wins (as Duel's own ranking)
			var ids = new List<string>( scores.Keys );
			ids.Sort();
			var pair = $"{ids[0]} {ids[1]}";
			if ( _rated.ContainsKey( pair ) && RealTime.Now < _rated[pair] ) return;
			_rated[pair] = RealTime.Now + 1800f;
		}
		if ( !_data.Winners.ContainsKey( best ) ) _data.Winners[best] = new StationsWinner();
		_data.Winners[best].Name = p.DisplayName.Replace( "|", "" );   // it cuts the cells of a board
		_data.Winners[best].Wins++;
		SaveData( _data );
		foreach ( var place in _data.Places )
		{
			var look = LookOf( place.Look );
			if ( look != null && look.Board && _props.ContainsKey( place.Id ) ) SetBoard( _props[place.Id], WinnersOf( place ) );
		}
	}

	// ------------------------------------------------------------------ admins

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "place" && cmd.Args.Length >= 2 ) PlaceTile( p, cmd.Args );
		else if ( what == "own" && cmd.Args.Length == 2 ) Place( p, cmd.Args[1], cmd.Args[1], "extension", "" );
		else if ( what == "remove" ) Remove( p, cmd.Arg( 1 ) );
		else if ( what == "try" ) Try( p, cmd.Args );
		else if ( what == "edit" ) Edit( p, Find( cmd.Arg( 1 ) ) );
		else if ( what == "tab" ) Tab( p, cmd.Arg( 1 ) );
		else if ( what == "move" ) Move( p );
		else if ( what == "save" || what == "all" ) Save( p, what == "all" );
		else if ( what == "list" ) List( p );
		else New( p );
	}

	PluginMenu Window( string tab )
	{
		var menu = new PluginMenu { Title = "Stations", Icon = "add_location", Color = Accent, KeepOpen = true };
		menu.Tabs.Add( new PluginMenuButton { Label = "New", Icon = "add", Command = "/station", Selected = tab == "new" } );
		menu.Tabs.Add( new PluginMenuButton { Label = $"Placed ({_data.Places.Count})", Icon = "list", Command = "/station list", Selected = tab == "list" } );
		return menu;
	}

	void New( RustPlayer p )
	{
		var menu = Window( "new" );
		menu.Text = "Click what it opens: it goes on the ground you look at. Its look comes next.";
		menu.Search = true;
		if ( _config.Looks.Count == 0 ) { Reply( p, "No look in plugins/config/Stations.json." ); return; }
		menu.Fields.Add( new PluginMenuField { Id = "own", Label = "Other command", Hint = "Without the /", Placeholder = "info rules" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Place the other command", Icon = "terminal", Bottom = true, Command = "/station own {own}" } );
		foreach ( var tile in Tiles( p ) )
			if ( !tile.AdminOnly ) menu.Buttons.Add( new PluginMenuButton { Group = "Plugins", Label = tile.Label, Icon = tile.Icon, Tooltip = tile.Command, Command = "/station place " + tile.Label } );
		ShowMenu( p, menu );
	}

	void List( RustPlayer p )
	{
		var menu = Window( "list" );
		menu.Text = _data.Places.Count == 0 ? "None yet." : "Click one to change its sign, move it or remove it.";
		foreach ( var place in _data.Places )
			menu.Buttons.Add( new PluginMenuButton { Label = place.Text, Description = $"{place.Look}, map {MapCell( place.Position )}, {Meters( p.WorldPosition, place.Position ):#,0} m {Compass( p.WorldPosition, place.Position )}", Icon = place.Icon, Note = place.Command, Command = $"/station edit {place.Id}" } );
		ShowMenu( p, menu );
	}

	/// <summary>/station place label of the tile, its spaces included.</summary>
	void PlaceTile( RustPlayer p, string[] args )
	{
		var label = args[1];
		for ( var i = 2; i < args.Length; i++ ) label += " " + args[i];
		foreach ( var tile in Tiles( p ) )
			if ( tile.Label == label && !tile.AdminOnly ) { Place( p, tile.Command, tile.Label, tile.Icon, tile.Category ); return; }
		Notify( p, "That plugin is off" );
	}

	/// <summary>It looks like the last one placed, until the window that opens changes it.</summary>
	void Place( RustPlayer p, string command, string label, string icon, string category )
	{
		if ( command.Trim() == "" ) { Notify( p, "Write the command" ); return; }
		var look = _data.Places.Count > 0 ? LookOf( _data.Places[_data.Places.Count - 1].Look ) : null;
		if ( look == null || look.Board ) look = _config.Looks[0];
		var aim = Ground( p );
		if ( aim == null ) return;
		_data.LastId++;
		var place = new StationsPlace { Id = _data.LastId, Look = look.Name, Text = label.Trim(), Command = "/" + command.Trim().TrimStart( '/' ), Icon = icon, Category = category, Walk = look.Walk,
			Position = aim.Point, Yaw = p.Controller.EyeAngles.yaw + 180f };
		_data.Places.Add( place );
		SaveData( _data );
		Build( place );
		foreach ( var other in Players ) Show( other );
		Notify( p, $"{place.Text} placed" );
		Edit( p, place );
	}

	PluginAim Ground( RustPlayer p )
	{
		var aim = Aim( p, 8f );
		if ( aim != null && (aim.Kind == "world" || aim.Kind == "building") && aim.Normal.z >= 0.7f ) return aim;
		Notify( p, "Look at the ground or a floor, within 8 m" );
		return null;
	}

	StationsPlace Find( string id )
	{
		foreach ( var place in _data.Places ) if ( place.Id.ToString() == id ) return place;
		return null;
	}

	static void Copy( StationsPlace a, StationsPlace b )
	{
		b.Id = a.Id; b.Look = a.Look; b.Text = a.Text; b.Command = a.Command; b.Icon = a.Icon; b.Map = a.Map; b.Walk = a.Walk; b.Position = a.Position; b.Yaw = a.Yaw; b.Note = a.Note; b.Category = a.Category;
		b.Pose = a.Pose; b.Wears = a.Wears; b.Holds = a.Holds; b.Scale = a.Scale;
		b.Item = a.Item; b.ItemStyle = a.ItemStyle; b.ItemSize = a.ItemSize; b.ItemRaise = a.ItemRaise; b.ItemForward = a.ItemForward; b.ItemSpeed = a.ItemSpeed;
		Style( a, b );
	}

	/// <summary>What "Same style for all" gives to the others.</summary>
	static void Style( StationsPlace a, StationsPlace b )
	{
		b.Color = a.Color; b.Style = a.Style; b.Side = a.Side; b.Letters = a.Letters; b.Raise = a.Raise; b.Right = a.Right; b.Forward = a.Forward; b.Around = a.Around; b.Opacity = a.Opacity; b.Glow = a.Glow;
		b.Halo = a.Halo; b.HaloWidth = a.HaloWidth; b.Light = a.Light; b.LightMeters = a.LightMeters;
	}

	void Edit( RustPlayer p, StationsPlace place )
	{
		if ( place == null ) { List( p ); return; }
		var draft = new StationsDraft { Id = place.Id, Place = new StationsPlace() };
		Copy( place, draft.Place );
		_drafts[p.SteamId] = draft;
		Page( p, draft );
	}

	void Tab( RustPlayer p, string tab )
	{
		if ( !_drafts.ContainsKey( p.SteamId ) ) { List( p ); return; }
		_drafts[p.SteamId].Tab = tab;
		Page( p, _drafts[p.SteamId] );
	}

	void AddSlider( PluginMenu menu, string id, string label, string hint, float min, float max, float step, float value ) =>
		menu.Fields.Add( new PluginMenuField { Id = id, Label = label, Hint = hint, Type = "slider", Min = min, Max = max, Step = step, Value = $"{value:0}" } );
	void AddChoice( PluginMenu menu, string id, string label, List<string> options, string value ) =>
		menu.Fields.Add( new PluginMenuField { Id = id, Label = label, Type = "choice", Options = options, Value = value } );

	/// <summary>One tab of a station's window; its fields go to the draft as they change (/station try), Save puts the draft in the world.</summary>
	void Page( RustPlayer p, StationsDraft draft )
	{
		var place = draft.Place;
		var look = LookOf( place.Look );
		var menu = new PluginMenu { Title = "Stations", Icon = "add_location", Color = Accent, KeepOpen = true, Text = look != null && look.Board ? "The five players who won the most matches of the mini-games. Nothing to press." : $"<b>{place.Text}</b> opens {place.Command}." };
		menu.Tabs.Add( new PluginMenuButton { Label = $"Placed ({_data.Places.Count})", Icon = "list", Command = "/station list" } );
		menu.Tabs.Add( new PluginMenuButton { Label = "Look", Icon = "view_in_ar", Command = "/station tab look", Selected = draft.Tab == "look" } );
		menu.Tabs.Add( new PluginMenuButton { Label = "Body", Icon = "accessibility", Command = "/station tab body", Selected = draft.Tab == "body" } );
		menu.Tabs.Add( new PluginMenuButton { Label = "Sign", Icon = "signpost", Command = "/station tab sign", Selected = draft.Tab == "sign" } );
		menu.Tabs.Add( new PluginMenuButton { Label = "Item", Icon = "category", Command = "/station tab item", Selected = draft.Tab == "item" } );
		menu.Tabs.Add( new PluginMenuButton { Label = "Light", Icon = "lightbulb", Command = "/station tab light", Selected = draft.Tab == "light" } );
		if ( look != null ) menu.Preview = PreviewOf( place, look );
		var colors = new List<string> { "Auto" };
		foreach ( var color in _config.Colors.Keys ) colors.Add( color );
		var glows = new List<string> { "None" };
		glows.AddRange( colors );
		if ( draft.Tab == "sign" )
		{
			menu.Changed = "/station try sign {text} {note} {color} {style} {side} {letters} {raise} {right} {forward} {around} {opacity} {glow}";
			menu.Fields.Add( new PluginMenuField { Id = "text", Label = "Name", Value = place.Text } );
			menu.Fields.Add( new PluginMenuField { Id = "note", Label = "Small line", Value = place.Note, Placeholder = "None" } );
			AddChoice( menu, "color", "Color", colors, place.Color );
			AddChoice( menu, "style", "Style", new List<string> { "Plate", "Text" }, place.Style );
			AddChoice( menu, "side", "Where", new List<string> { "Above", "Front" }, place.Side );
			AddSlider( menu, "letters", "Letters", "Centimeters", 5f, 60f, 1f, place.Letters );
			AddSlider( menu, "raise", "Higher or lower", "Centimeters", -150f, 150f, 5f, place.Raise );
			AddSlider( menu, "right", "Left or right", "Centimeters", -150f, 150f, 5f, place.Right );
			AddSlider( menu, "forward", "Back or forward", "Centimeters", -150f, 150f, 5f, place.Forward );
			AddSlider( menu, "around", "Turn", "Degrees, a Front sign", -180f, 180f, 5f, place.Around );
			AddSlider( menu, "opacity", "Plate opacity", "Percent", 0f, 100f, 5f, place.Opacity );
			AddSlider( menu, "glow", "Halo of the sign", "Percent", 0f, 100f, 5f, place.Glow );
		}
		else if ( draft.Tab == "item" )
		{
			menu.Changed = "/station try item {item} {style} {size} {raise} {forward} {speed}";
			menu.Fields.Add( new PluginMenuField { Id = "item", Label = "Floating item", Type = "item", Value = place.Item, Placeholder = "None" } );
			AddChoice( menu, "style", "Shown as", new List<string> { "Turning", "Still", "Icon" }, place.ItemStyle );
			AddSlider( menu, "size", "Size", "Centimeters", 10f, 200f, 5f, place.ItemSize );
			AddSlider( menu, "raise", "Higher or lower", "Centimeters", -150f, 150f, 5f, place.ItemRaise );
			AddSlider( menu, "forward", "Back or forward", "Centimeters", -150f, 150f, 5f, place.ItemForward );
			AddSlider( menu, "speed", "Speed", "Degrees a second", -360f, 360f, 10f, place.ItemSpeed );
			menu.Footer = "Wood, ammo, clothes and other items without a 3D model show their icon.";
		}
		else if ( draft.Tab == "light" )
		{
			menu.Changed = "/station try light {halo} {width} {light} {meters}";
			AddChoice( menu, "halo", "Halo", glows, place.Halo );
			AddSlider( menu, "width", "Halo width", "Percent. The halo shows in the world, once saved", 5f, 100f, 5f, place.HaloWidth );
			AddChoice( menu, "light", "Light", glows, place.Light );
			AddSlider( menu, "meters", "Light reach", "Meters", 1f, 15f, 1f, place.LightMeters );
		}
		else if ( draft.Tab == "body" )
		{
			menu.Changed = "/station try body {pose} {wears} {holds} {turn} {scale} {map} {walk}";
			var kind = KindOf( look );
			if ( look != null && IsPerson( look ) )
			{
				var poses = new List<PluginPreview>();
				foreach ( var pose in Poses( kind ) ) poses.Add( new PluginPreview { Body = look.Body, Wears = Worn( place, look ), Pose = pose.ToLowerInvariant(), Holds = pose == "Work" ? "Hatchet" : pose == "Aim" || pose == "Reload" ? "M4" : "" } );
				menu.Fields.Add( new PluginMenuField { Id = "pose", Label = "Pose", Type = "choice", Options = Poses( kind ), Pictures = poses, Value = place.Pose } );
			}
			if ( kind == "survivor" )
			{
				var sets = new List<string> { "Default", "Nothing", "Cloth", "Leather", "Kevlar", "Rad Suit" };
				var dressed = new List<PluginPreview>();
				foreach ( var set in sets ) dressed.Add( new PluginPreview { Body = look.Body, Wears = Worn( new StationsPlace { Wears = set }, look ) } );
				menu.Fields.Add( new PluginMenuField { Id = "wears", Label = "Wears", Type = "choice", Options = sets, Pictures = dressed, Value = place.Wears } );
			}
			if ( look != null && IsPerson( look ) ) menu.Fields.Add( new PluginMenuField { Id = "holds", Label = "Holds", Hint = kind == "survivor" ? "Work needs a tool" : "", Type = "item", Options = Hands, Value = place.Holds, Placeholder = "Nothing" } );
			AddSlider( menu, "turn", "Turn", "Degrees", 0f, 355f, 5f, MathF.Round( (place.Yaw % 360f + 360f) % 360f / 5f ) * 5f % 360f );
			if ( kind == "object" ) AddSlider( menu, "scale", "Size", "Percent", 25f, 300f, 5f, place.Scale );
			menu.Fields.Add( new PluginMenuField { Id = "map", Label = "On the map", Type = "toggle", Value = place.Map ? "1" : "0" } );
			if ( look != null && !look.Board ) menu.Fields.Add( new PluginMenuField { Id = "walk", Label = "Walk through", Hint = "Opens to whoever walks into it, no E", Type = "toggle", Value = place.Walk ? "1" : "0" } );
		}
		else
		{
			menu.Changed = "/station try look {look}";
			var field = new PluginMenuField { Id = "look", Type = "choice", Value = place.Look, Pictures = new List<PluginPreview>(), Groups = new List<string>() };
			foreach ( var l in _config.Looks )
			{
				field.Options.Add( l.Name );
				field.Groups.Add( l.Group );
				var bare = new StationsPlace { Text = "Sign", Icon = "", ItemStyle = "Still" };
				field.Pictures.Add( new PluginPreview { Model = l.Model, Body = l.Body, Wears = Worn( bare, l ), Item = ItemOf( bare, l ), Sign = SignAlone( bare, l ) ? SignOf( bare, l ) : null } );
			}
			menu.Fields.Add( field );
		}
		menu.Buttons.Add( new PluginMenuButton { Label = "Save", Bottom = true, Icon = "check", Color = Accent, Command = "/station save" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Same style for all", Bottom = true, Icon = "format_paint", Tooltip = "Saves, and gives this sign style, halo and light to every station", Command = "/station all" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Move here", Bottom = true, Icon = "open_with", Tooltip = "To the ground you are looking at, facing you", Command = "/station move" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Remove", Bottom = true, Icon = "delete", Color = "#ff5a4d", Command = $"/station remove {draft.Id}" } );
		ShowMenu( p, menu );
	}

	static readonly List<string> Hands = new List<string> { "M4", "MP5A4", "Bolt Action Rifle", "Shotgun", "Pipe Shotgun", "9mm Pistol", "P250", "Revolver", "HandCannon", "Hunting Bow",
		"Hatchet", "Stone Hatchet", "Pick Axe", "Rock", "Torch", "Flare", "F1 Grenade", "Supply Signal", "Explosive Charge", "Large Medkit", "Small Medkit", "Bandage" };

	static float Number( string word, float min, float max )
	{
		var value = 0f;
		return float.TryParse( word, out value ) ? Math.Clamp( value, min, max ) : Math.Clamp( 0f, min, max );
	}

	/// <summary>/station try tab, its fields: into the draft and the preview, nothing saved.</summary>
	void Try( RustPlayer p, string[] a )
	{
		if ( !_drafts.ContainsKey( p.SteamId ) || a.Length < 2 ) return;
		var place = _drafts[p.SteamId].Place;
		if ( a[1] == "sign" && a.Length == 14 )
		{
			if ( a[2].Trim() != "" ) place.Text = a[2].Trim();
			place.Note = a[3].Trim();
			place.Color = a[4]; place.Style = a[5]; place.Side = a[6];
			place.Letters = Number( a[7], 5f, 60f );
			place.Raise = Number( a[8], -150f, 150f ); place.Right = Number( a[9], -150f, 150f ); place.Forward = Number( a[10], -150f, 150f );
			place.Around = Number( a[11], -180f, 180f );
			place.Opacity = Number( a[12], 0f, 100f ); place.Glow = Number( a[13], 0f, 100f );
		}
		else if ( a[1] == "item" && a.Length == 8 )
		{
			place.Item = a[2].Trim(); place.ItemStyle = a[3];
			place.ItemSize = Number( a[4], 10f, 200f );
			place.ItemRaise = Number( a[5], -150f, 150f ); place.ItemForward = Number( a[6], -150f, 150f );
			place.ItemSpeed = Number( a[7], -360f, 360f );
		}
		else if ( a[1] == "light" && a.Length == 6 )
		{
			place.Halo = a[2]; place.HaloWidth = Number( a[3], 5f, 100f );
			place.Light = a[4]; place.LightMeters = Number( a[5], 1f, 15f );
		}
		else if ( a[1] == "look" )
		{
			var name = a.Length > 2 ? a[2] : "";
			var chosen = LookOf( name );
			if ( chosen != null && chosen.Name != place.Look )
			{
				place.Look = chosen.Name;
				place.Walk = chosen.Walk;
			}
			var kind = KindOf( LookOf( place.Look ) );
			if ( !Poses( kind ).Contains( place.Pose ) ) place.Pose = "Idle";
			if ( kind != "survivor" ) place.Wears = "Default";
		}
		else if ( a[1] == "body" && a.Length == 9 )
		{
			// a field this kind of body does not have comes as its own name, "{pose}"
			if ( !a[2].StartsWith( "{" ) ) place.Pose = a[2];
			if ( !a[3].StartsWith( "{" ) ) place.Wears = a[3];
			if ( !a[4].StartsWith( "{" ) ) place.Holds = a[4].Trim();
			if ( !a[6].StartsWith( "{" ) ) place.Scale = Number( a[6], 25f, 300f );
			place.Yaw = Number( a[5], 0f, 355f );
			place.Map = a[7] == "1";
			if ( !a[8].StartsWith( "{" ) ) place.Walk = a[8] == "1";
		}
		var look = LookOf( place.Look );
		if ( look != null ) UpdatePreview( p, PreviewOf( place, look ) );
	}

	void Save( RustPlayer p, bool all )
	{
		var draft = _drafts.ContainsKey( p.SteamId ) ? _drafts[p.SteamId] : null;
		var place = draft == null ? null : Find( draft.Id.ToString() );
		if ( place == null ) { List( p ); return; }
		Copy( draft.Place, place );
		foreach ( var other in _data.Places )
		{
			if ( other != place && !all ) continue;
			if ( other != place ) Style( place, other );
			Rebuild( other );
		}
		SaveData( _data );
		foreach ( var other in Players ) Show( other );
		Notify( p, all ? "Every station changed" : "Station saved" );
		Page( p, draft );
	}

	/// <summary>Where it stands is saved at once; what the window has not saved stays in the draft.</summary>
	void Move( RustPlayer p )
	{
		var draft = _drafts.ContainsKey( p.SteamId ) ? _drafts[p.SteamId] : null;
		var place = draft == null ? null : Find( draft.Id.ToString() );
		if ( place == null ) { List( p ); return; }
		var aim = Ground( p );
		if ( aim == null ) return;
		place.Position = aim.Point;
		place.Yaw = p.Controller.EyeAngles.yaw + 180f;
		draft.Place.Position = place.Position;
		draft.Place.Yaw = place.Yaw;
		SaveData( _data );
		Rebuild( place );
		foreach ( var other in Players ) Show( other );
		Page( p, draft );
	}

	void Remove( RustPlayer p, string id )
	{
		foreach ( var place in _data.Places )
		{
			if ( place.Id.ToString() != id ) continue;
			Clear( place );
			_data.Places.Remove( place );
			SaveData( _data );
			break;
		}
		List( p );
	}
}
