// Home: a perk for a group. Players with the permission home.use (the vip group, and admins) save homes with /sethome
// [name] and go back with /home: 10 seconds standing still, then a teleport, once every 15 minutes (admins: at once, no
// wait). Moving or being hurt cancels it. With several homes, /home opens a window to choose, or to forget one. Everyone else
// is told the command is a VIP perk. Grant it to another group with rl_perm grant <group> home.use.
// With RaidBlock.cs, no /home during a raid.
// Install: copy this file into the server's data folder, plugins/Home.cs. Settings: plugins/config/Home.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class HomeConfig
{
	public float WarmupSeconds { get; set; } = 10f;
	public float CooldownMinutes { get; set; } = 15f;
	/// <summary>Homes each player can save.</summary>
	public int MaxHomes { get; set; } = 3;
}

public class HomeData
{
	/// <summary>SteamID (the home called "home") or "SteamID name" → its place.</summary>
	public Dictionary<string, Vector3> Homes { get; set; } = new Dictionary<string, Vector3>();
	/// <summary>The world's last wipe these homes belong to; -1: not known yet.</summary>
	public long Wipe { get; set; } = -1;
	/// <summary>The vip group got home.use once: the server owner can take it back, it is not given again.</summary>
	public bool DefaultsGranted { get; set; }
}

public class Home : RustPlugin
{
	const string Accent = "#ccff00";

	public override string Description => "Save homes and teleport back to them, a perk for VIP players. /sethome, /home";

	HomeConfig _config;
	HomeData _data;
	/// <summary>SteamID → RealTime of the last teleport.</summary>
	readonly Dictionary<string, float> _lastUse = new Dictionary<string, float>();
	/// <summary>SteamID → number of their teleport under way; gone once cancelled.</summary>
	readonly Dictionary<string, int> _leaving = new Dictionary<string, int>();
	int _count;

	public override void OnLoaded()
	{
		_config = LoadConfig<HomeConfig>();
		_data = LoadData<HomeData>();
		RegisterPermission( "home.use" );
		if ( !_data.DefaultsGranted )
		{
			CreateGroup( "vip" );
			GrantPermission( "vip", "home.use" );
			_data.DefaultsGranted = true;
			SaveData( _data );
		}
		Every( 10f, CheckWipe );
		foreach ( var p in Players ) ShowMap( p );
		AddCommand( "sethome", OnSetHome, "Save a home here (VIP)", false, "[name]" );
		AddCommand( "home", OnHome, "Go back to a home (VIP)", false, "[name]" );
		AddTile( new PluginTile { Label = "Homes", Command = "/home list", Icon = "home", Category = "Bases and friends", Description = "Go back home, save a place" } );
	}

	public override void OnPlayerConnected( RustPlayer player ) => ShowMap( player );

	/// <summary>Their homes on their own map: a click goes there.</summary>
	void ShowMap( RustPlayer p )
	{
		foreach ( var name in HomesOf( p ) ) SetMapIcon( p, name, _data.Homes[Key( p, name )], new PluginMapIcon { Icon = "home", Color = Accent, Label = name, Edge = false, Command = $"/home {name}" } );
	}

	/// <summary>Another world than the one they were saved in: the homes go with it.</summary>
	void CheckWipe()
	{
		// the lobbies of this machine share one data folder, each with its own world
		if ( ServerSession.LobbyRequested ) return;
		foreach ( var save in Scene.GetAllComponents<WorldSave>() )
		{
			if ( !save.IsLoaded || save.LastWipe == _data.Wipe ) return;
			if ( _data.Wipe != -1 )
			{
				foreach ( var p in Players ) foreach ( var name in HomesOf( p ) ) RemoveMapIcon( p, name );
				_data.Homes.Clear();
			}
			_data.Wipe = save.LastWipe;
			SaveData( _data );
			return;
		}
	}

	/// <summary>This place is in someone else's base: a home there would lead back behind its locked doors. The floor alone counts, also from on top
	/// of a box or a bed, and when it was built over the place.</summary>
	bool Trespassing( RustPlayer p, Vector3 at )
	{
		var hit = RoomTrace.RunIn( Scene.Trace.Ray( at + Vector3.Up * 60f, at + Vector3.Down * 120f ).WithTag( "structure" ), 0 );
		if ( !hit.Hit || hit.GameObject == null ) return false;
		var piece = hit.GameObject.Components.GetInAncestorsOrSelf<StructurePiece>();
		var owner = piece != null ? OwnerOf( piece.GameObject ) : "";
		return owner != "" && owner != p.SteamId && !TeamOf( p.SteamId ).Contains( owner ) && CallPlugin( "Clans", "same", p.SteamId, owner ) != "yes";
	}

	bool Allowed( RustPlayer p )
	{
		// a place of a second island is someone's closed base on this one
		if ( RoomOf( p ) != null ) { Reply( p, "Homes are on the main island." ); return false; }
		if ( HasPermission( p.SteamId, "home.use" ) ) return true;
		Reply( p, "Homes are a <color=#ffd200><b>VIP</b></color> perk on this server." );
		return false;
	}

	static string Key( RustPlayer p, string name ) => name == "" || name == "home" ? p.SteamId : $"{p.SteamId} {name}";

	/// <summary>Names of this player's homes.</summary>
	List<string> HomesOf( RustPlayer p )
	{
		var names = new List<string>();
		foreach ( var key in _data.Homes.Keys )
			if ( key == p.SteamId ) names.Add( "home" );
			else if ( key.StartsWith( p.SteamId + " " ) ) names.Add( key.Substring( p.SteamId.Length + 1 ) );
		names.Sort();
		return names;
	}

	/// <summary>The words from this one on: a name may have spaces, typed or in the field of the window.</summary>
	static string Words( ChatCommand cmd, int from )
	{
		var name = "";
		for ( var i = from; i < cmd.Args.Length; i++ ) name += (name == "" ? "" : " ") + cmd.Arg( i );
		return name.Trim();
	}

	void OnSetHome( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( !Allowed( p ) || p.IsDead ) return;
		var name = Words( cmd, 0 );
		if ( name == "" ) name = "home";
		if ( name.Length > 16 ) { Reply( p, "16 letters at most." ); return; }
		if ( $"{name} ".StartsWith( "forget " ) || $"{name} ".StartsWith( "list " ) ) { Reply( p, "Pick another name: <b>/home</b> already uses this word." ); return; }
		var mine = HomesOf( p );
		if ( !mine.Contains( name ) && mine.Count >= Math.Max( 1, _config.MaxHomes ) ) { Reply( p, $"No room for another home. <b>/home forget {mine[0]}</b> frees a place." ); return; }
		if ( !IsAdmin( p ) && Trespassing( p, p.WorldPosition ) ) { Reply( p, "This base isn't yours." ); return; }
		_data.Homes[Key( p, name )] = p.WorldPosition;
		SaveData( _data );
		ShowMap( p );
		Notify( p, new PluginNotice { Title = "Home saved", Text = $"{name}, map {MapCell( p.WorldPosition )}", Icon = "home", Color = Accent } );
	}

	/// <summary>Seconds before this player's next teleport (0: now).</summary>
	float Wait( RustPlayer p )
	{
		if ( IsAdmin( p ) || !_lastUse.ContainsKey( p.SteamId ) ) return 0f;
		return Math.Max( 0f, _config.CooldownMinutes * 60f - (RealTime.Now - _lastUse[p.SteamId]) );
	}

	void OnHome( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( !Allowed( p ) || p.IsDead ) return;
		var mine = HomesOf( p );
		if ( cmd.Arg( 0 ) == "list" ) { Menu( p ); return; }
		if ( mine.Count == 0 ) { Reply( p, "No home yet: <b>/sethome</b> where you want it." ); return; }
		if ( cmd.Arg( 0 ) == "forget" )
		{
			var old = Words( cmd, 1 );
			if ( !mine.Contains( old ) ) { Reply( p, "/home forget <name>" ); return; }
			_data.Homes.Remove( Key( p, old ) );
			RemoveMapIcon( p, old );
			SaveData( _data );
			Reply( p, $"Home <b>{old}</b> forgotten." );
			if ( HomesOf( p ).Count > 0 ) Menu( p );
			else CloseMenu( p );
			return;
		}
		if ( cmd.Args.Length == 0 && mine.Count > 1 ) { Menu( p ); return; }
		var name = cmd.Args.Length == 0 ? mine[0] : Words( cmd, 0 );
		if ( !mine.Contains( name ) ) { Reply( p, $"You have no home called <b>{name}</b>." ); return; }
		if ( Wait( p ) > 0f ) { Reply( p, $"/home again in {(int)(Wait( p ) / 60f) + 1} min." ); return; }
		var home = _data.Homes[Key( p, name )];
		if ( IsAdmin( p ) ) { p.Teleport( home ); return; }
		var from = p.WorldPosition;
		_count++;
		var number = _count;
		_leaving[p.SteamId] = number;
		Notify( p, new PluginNotice { Id = "home", Title = $"Going to {name}", Text = "Don't move: {time}", Icon = "home", Color = Accent, Seconds = _config.WarmupSeconds, Progress = true, Place = "top" } );
		After( _config.WarmupSeconds, () => Arrive( p, from, home, number ) );
	}

	void Menu( RustPlayer p )
	{
		var menu = new PluginMenu { Title = "Homes", Icon = "home", Color = Accent, Text = $"{HomesOf( p ).Count} of {Math.Max( 1, _config.MaxHomes )} saved." };
		var names = HomesOf( p );
		if ( names.Count < Math.Max( 1, _config.MaxHomes ) )
		{
			menu.Fields.Add( new PluginMenuField { Id = "name", Label = "Name", Hint = "16 letters at most", Value = names.Contains( "home" ) ? "" : "home" } );
			menu.Buttons.Add( new PluginMenuButton { Label = "Save a home here", Icon = "add_location", Color = Accent, Command = "/sethome {name}" } );
		}
		foreach ( var name in names )
		{
			var at = _data.Homes[Key( p, name )];
			menu.Buttons.Add( new PluginMenuButton { Label = name, Description = $"Map {MapCell( at )}, {Meters( p.WorldPosition, at ):#,0} m {Compass( p.WorldPosition, at )}", Icon = "home", Command = $"/home {name}", Wait = Wait( p ), Color = Accent } );
		}
		foreach ( var name in names ) menu.Buttons.Add( new PluginMenuButton { Group = "Forget", Label = name, Icon = "delete", Command = $"/home forget {name}" } );
		ShowMenu( p, menu );
	}

	void Cancel( RustPlayer p, string why )
	{
		if ( !_leaving.Remove( p.SteamId ) ) return;
		Notify( p, new PluginNotice { Id = "home", Title = "Teleport cancelled", Text = why, Icon = "close", Color = "#ff5a4d", Place = "top", Seconds = 3f } );
	}

	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		if ( info.Attacker == null || !_leaving.ContainsKey( victim.SteamId ) ) return null;
		// a moment later: a safe zone or a server without PvP may refuse this hit
		var before = victim.Health;
		After( 0f, () => { if ( victim.IsValid() && victim.Health < before ) Cancel( victim, "You were hurt" ); } );
		return null;   // only watching
	}

	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info ) => _leaving.Remove( player.SteamId );
	public override void OnPlayerDisconnected( RustPlayer player ) => _leaving.Remove( player.SteamId );

	void Arrive( RustPlayer p, Vector3 from, Vector3 home, int number )
	{
		if ( p != null && p.IsValid && RoomOf( p ) != null ) { Cancel( p, "You left the island" ); return; }
		if ( p == null || !p.IsValid || p.IsDead || !_leaving.ContainsKey( p.SteamId ) || _leaving[p.SteamId] != number ) return;
		if ( p.WorldPosition.Distance( from ) > 50f ) { Cancel( p, "You moved" ); return; }
		// a raid that started meanwhile (RaidBlock.cs)
		var blocked = CallPlugin( "RaidBlock", "blocked", p.SteamId );
		if ( blocked != null && blocked != "0" ) { Cancel( p, "A raid is under way" ); return; }
		// they left the team since, or someone built there
		if ( !IsAdmin( p ) && Trespassing( p, home ) ) { Cancel( p, "This base isn't yours." ); return; }
		_leaving.Remove( p.SteamId );
		_lastUse[p.SteamId] = RealTime.Now;
		PlaySound( "plugin_teleport", from );
		p.Teleport( home );
		PlaySound( "plugin_teleport", home );
	}
}
