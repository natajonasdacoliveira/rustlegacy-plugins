// RaidBlock: no teleporting out of a raid. When an explosive (C4, F1 grenade) hits someone else's base, everyone within 150 m
// is raid blocked for 5 minutes, and each piece destroyed starts the 5 minutes again: no /home, /kit, /shop... The owner, if
// online, gets one alert per raid with the map square. /raid shows your block.
// Off by default: raid hours (RaidHoursOn: outside them explosives do nothing to other people's bases) and a number of raids a
// day for each player and their team (MaxRaidsPerDay).
// Blowing up your own base, your team's or your clan's (Clans.cs) blocks nobody. Other plugins ask
// CallPlugin( "RaidBlock", "blocked", steamId ): the seconds left, "0" when free.
// Install: copy this file into the server's data folder, plugins/RaidBlock.cs. Settings: plugins/config/RaidBlock.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class RaidBlockConfig
{
	public int BlockMinutes { get; set; } = 5;
	/// <summary>Meters around each explosion.</summary>
	public float Radius { get; set; } = 150f;
	/// <summary>Commands refused to a blocked player, without the /. With a second word, only that use of it ("karma claim"). Joining any
	/// mini-game ("/arena join") is refused without being here.</summary>
	public List<string> Commands { get; set; } = new List<string>
	{
		"home", "sethome", "tp", "tpr", "tpa", "tpaccept", "warp", "kit", "outpost", "shop", "sell", "backpack", "trade", "remove", "karma claim",
		"arena join", "br join", "ctf join", "duel", "horde join", "prophunt join", "race join",
	};
	/// <summary>true: other people's bases only take explosive damage during the raid hours.</summary>
	public bool RaidHoursOn { get; set; } = false;
	/// <summary>Days a raid window opens; empty: every day.</summary>
	public List<string> RaidDays { get; set; } = new List<string> { "Friday", "Saturday", "Sunday" };
	/// <summary>Hours, UTC. From 20 to 2 ends the next morning; the same hour twice: all day.</summary>
	public int RaidFromHour { get; set; } = 18;
	public int RaidToHour { get; set; } = 23;
	/// <summary>Bases a player may raid each day (UTC); a raid counts for their whole team, and going back to the same base the same
	/// day is the same raid. 0: no limit.</summary>
	public int MaxRaidsPerDay { get; set; } = 0;
}

public class RaidBlockBase
{
	public string Owner { get; set; } = "";
	public Vector3 Position { get; set; }
	/// <summary>The owner's team when the raid began: leaving it meanwhile makes nobody's door another base.</summary>
	public List<string> Team { get; set; } = new List<string>();
}

public class RaidBlockCharge
{
	public string Owner = "";
	public Vector3 Position;
	public long At;
}

public class RaidBlockData
{
	/// <summary>The day the bases are for, in days since 1970.</summary>
	public long Day { get; set; }
	/// <summary>SteamID → bases raided that day.</summary>
	public Dictionary<string, List<RaidBlockBase>> Bases { get; set; } = new Dictionary<string, List<RaidBlockBase>>();
}

public class RaidBlockRaid
{
	public string Owner = "";
	public Vector3 Position;
	public long Until;
	public bool Alerted;
}

public class RaidBlock : RustPlugin
{
	const string Red = "#ff5a4d";
	const string Green = "#9be15d";

	RaidBlockConfig _config;
	RaidBlockData _data;
	readonly List<RaidBlockRaid> _raids = new List<RaidBlockRaid>();
	/// <summary>SteamID → unix seconds their block ends. Leaving the server does not clear it.</summary>
	readonly Dictionary<string, long> _until = new Dictionary<string, long>();
	/// <summary>SteamID → text of their plaque.</summary>
	readonly Dictionary<string, string> _plaque = new Dictionary<string, string>();
	/// <summary>SteamID → unix seconds they were last told their explosive does nothing (a blast asks for each piece).</summary>
	readonly Dictionary<string, long> _told = new Dictionary<string, long>();
	/// <summary>The charges about to explode: their owner may leave the server before they do.</summary>
	readonly List<RaidBlockCharge> _charges = new List<RaidBlockCharge>();

	public override string Description => "No teleport, kits or shop near a raid for 5 minutes. /raid";

	public override string TileNote( RustPlayer player ) => Blocked( player.SteamId ) > 0 ? $"Blocked {Clock( Blocked( player.SteamId ) )}" : "";

	public override void OnLoaded()
	{
		_config = LoadConfig<RaidBlockConfig>();
		if ( _config.BlockMinutes < 1 ) _config.BlockMinutes = 1;
		_data = LoadData<RaidBlockData>();
		AddCommand( "raid", OnCommand, "Your raid block and the raid hours", false, "" );
		AddTile( new PluginTile { Label = "Raid block", Command = "/raid", Icon = "gavel", Category = "Fights and raids", Description = "Your raid block and the raid hours" } );
		Every( 5f, Tick );
	}

	/// <summary>Unix seconds. TimeSpan is not available in the script engine: 10,000,000 ticks per second since year 1.</summary>
	long Now() => DateTime.UtcNow.Ticks / 10_000_000 - 62135596800;

	string Clock( long seconds ) => $"{seconds / 60}:{seconds % 60:00}";

	string Span( long seconds )
	{
		if ( seconds >= 86400 ) return $"{seconds / 86400} d {seconds % 86400 / 3600} h";
		if ( seconds >= 3600 ) return $"{seconds / 3600} h {seconds % 3600 / 60:00} min";
		return $"{Math.Max( 1, seconds / 60 )} min";
	}

	/// <summary>Seconds this player is still blocked, 0 when free.</summary>
	long Blocked( string steamId ) => _until.ContainsKey( steamId ) ? Math.Max( 0, _until[steamId] - Now() ) : 0;

	public override string OnPluginCall( string method, string[] args ) => method == "blocked" && args.Length > 0 && args[0] != null ? Blocked( args[0] ).ToString() : null;

	public override string CanRunCommand( RustPlayer player, string command, string[] args )
	{
		var left = Blocked( player.SteamId );
		if ( left <= 0 ) return null;
		var use = args.Length > 0 ? $"{command} {args[0].ToLowerInvariant()}" : command;
		foreach ( var refused in _config.Commands )
			if ( refused == command || refused == use ) return $"<color={Red}>Raid block</color>: /{refused} in {Clock( left )}.";
		// the Games window asks with the same word: a game added later is a way out too
		return use == $"{command} join" ? $"<color={Red}>Raid block</color>: mini-games in {Clock( left )}." : null;
	}

	// ------------------------------------------------------------------ explosions

	string AttackerId( RustLegacy.DamageInfo info )
	{
		if ( info.Attacker == null || !info.Attacker.IsValid() )
		{
			foreach ( var charge in _charges ) if ( Now() - charge.At < 60 && Meters( charge.Position, info.Position ) < 1 ) return charge.Owner;
			return "";
		}
		var player = info.Attacker.Components.GetInAncestorsOrSelf<RustPlayer>();
		return player != null ? player.SteamId : "";
	}

	bool Friends( string a, string b ) => a == b || TeamOf( a ).Contains( b ) || CallPlugin( "Clans", "same", a, b ) == "yes";

	/// <summary>An explosive on somebody else's base. No attacker (a bot's raid, or who placed the charge left the server) counts too.</summary>
	bool IsRaid( GameObject target, RustLegacy.DamageInfo info )
	{
		if ( info.Type != RustLegacy.DamageType.Explosion ) return false;
		var owner = OwnerOf( target );
		if ( owner == "" ) return false;
		var attacker = AttackerId( info );
		return attacker == "" || !Friends( attacker, owner );
	}

	public override bool? CanDamageBuilding( GameObject target, RustLegacy.DamageInfo info )
	{
		if ( !IsRaid( target, info ) ) return null;
		var attacker = AttackerId( info );
		var why = Refusal( attacker, OwnerOf( target ), target.WorldPosition );
		if ( why == "" )
		{
			Explosion( OwnerOf( target ), target.WorldPosition, false );
			return null;
		}
		if ( attacker != "" && (!_told.ContainsKey( attacker ) || Now() - _told[attacker] >= 10) )
		{
			_told[attacker] = Now();
			if ( FindPlayer( attacker ) != null ) Reply( FindPlayer( attacker ), why );
		}
		return false;
	}

	public override void OnBuildingDestroyed( GameObject target, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		if ( !IsRaid( target, info ) ) return;
		Explosion( OwnerOf( target ), target.WorldPosition, true );
		Count( AttackerId( info ), OwnerOf( target ), target.WorldPosition );
	}

	/// <summary>A charge that would do nothing stays in the player's inventory.</summary>
	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( item.Title != "Explosive Charge" || (!_config.RaidHoursOn && _config.MaxRaidsPerDay <= 0) ) return null;
		var target = Aimed( player, 6f );
		var owner = target != null ? OwnerOf( target ) : "";
		if ( owner == "" || Friends( player.SteamId, owner ) ) return null;
		var why = Refusal( player.SteamId, owner, position );
		if ( why == "" ) return null;
		Reply( player, why );
		return false;
	}

	public override void OnBuilt( RustPlayer player, GameObject placed )
	{
		if ( placed.Components.Get<RustLegacy.TimedExplosive>() == null ) return;
		for ( var i = _charges.Count - 1; i >= 0; i-- ) if ( Now() - _charges[i].At >= 60 ) _charges.RemoveAt( i );
		_charges.Add( new RaidBlockCharge { Owner = player.SteamId, Position = placed.WorldPosition, At = Now() } );
	}

	RaidBlockRaid RaidAt( string owner, Vector3 position )
	{
		foreach ( var raid in _raids )
			if ( raid.Owner == owner && raid.Until > Now() && Meters( raid.Position, position ) <= _config.Radius ) return raid;
		return null;
	}

	/// <summary>The raid this explosion belongs to. Damage starts one, only a destroyed piece starts its minutes again.</summary>
	RaidBlockRaid Explosion( string owner, Vector3 position, bool destroyed )
	{
		var until = Now() + _config.BlockMinutes * 60;
		var raid = RaidAt( owner, position );
		if ( raid == null )
		{
			raid = new RaidBlockRaid { Owner = owner };
			_raids.Add( raid );
		}
		else if ( !destroyed || raid.Until >= until ) return raid;   // the other pieces of the same blast
		raid.Position = position;
		raid.Until = until;
		Alert( raid );
		BlockAround( raid );
		return raid;
	}

	void Alert( RaidBlockRaid raid )
	{
		if ( raid.Alerted ) return;
		foreach ( var p in Players )
		{
			if ( p.SteamId != raid.Owner ) continue;
			raid.Alerted = true;
			Notify( p, new PluginNotice { Title = "Your base is under attack", Text = $"Explosion in <b>{MapCell( raid.Position )}</b>", Icon = "local_fire_department", Color = Red, Seconds = 10, Sound = "plugin_alarm" } );
		}
	}

	void BlockAround( RaidBlockRaid raid )
	{
		foreach ( var p in Players )
		{
			if ( RoomOf( p ) != null || Meters( p.WorldPosition, raid.Position ) > _config.Radius ) continue;
			if ( Blocked( p.SteamId ) <= 0 ) CloseBox( p );   // a backpack (Backpack.cs) opened just before would stay open through the raid
			if ( !_until.ContainsKey( p.SteamId ) || _until[p.SteamId] < raid.Until ) _until[p.SteamId] = raid.Until;
			Plaque( p );
		}
	}

	/// <summary>Who walks up to a raid is blocked with the others, and an owner who connects gets the alert.</summary>
	void Tick()
	{
		for ( var i = _raids.Count - 1; i >= 0; i-- )
		{
			if ( _raids[i].Until <= Now() ) { _raids.RemoveAt( i ); continue; }
			Alert( _raids[i] );
			BlockAround( _raids[i] );
		}
		if ( _until.Count == 0 ) return;
		foreach ( var p in Players ) if ( _until.ContainsKey( p.SteamId ) ) Plaque( p );
		foreach ( var id in new List<string>( _until.Keys ) ) if ( Blocked( id ) <= 0 ) _until.Remove( id );
	}

	public override void OnPlayerConnected( RustPlayer player )
	{
		_plaque.Remove( player.SteamId );
		if ( Blocked( player.SteamId ) > 0 ) Plaque( player );
	}

	/// <summary>The time left in steps of 10 seconds: one message to the player each.</summary>
	void Plaque( RustPlayer p )
	{
		var left = Blocked( p.SteamId );
		var text = left > 0 ? $"RAID BLOCK {Clock( (left + 9) / 10 * 10 )}" : "";
		if ( text == (_plaque.ContainsKey( p.SteamId ) ? _plaque[p.SteamId] : "") ) return;
		if ( text == "" )
		{
			_plaque.Remove( p.SteamId );
			RemoveStatus( p, "raid" );
			return;
		}
		_plaque[p.SteamId] = text;
		SetStatus( p, "raid", text, Red );   // no icon: the plaque is just wide enough for the text
	}

	// ------------------------------------------------------------------ raid hours and raids a day

	/// <summary>Why this raid may not go on, "" when it may. A charge whose owner left the server counts for nobody's raids a day.</summary>
	string Refusal( string attacker, string owner, Vector3 position )
	{
		if ( _config.RaidHoursOn && OpenUntil() == 0 )
		{
			var next = NextOpening();
			return "Raid hours are closed: explosives do nothing to other people's bases." + (next > 0 ? $" They open in <b>{Span( next - Now() )}</b>." : "");
		}
		if ( _config.MaxRaidsPerDay <= 0 || attacker == "" || RaidsToday( attacker ) < _config.MaxRaidsPerDay ) return "";
		foreach ( var id in TeamWith( attacker ) ) if ( Raided( id, owner, position ) ) return "";   // the raid they are in
		return $"Daily raid limit reached ({_config.MaxRaidsPerDay}). It resets at 00:00 UTC.";
	}

	List<string> TeamWith( string steamId )
	{
		var team = TeamOf( steamId );
		if ( !team.Contains( steamId ) ) team.Add( steamId );
		return team;
	}

	/// <summary>Raids of the member of their team who did the most: the number the limit is compared with.</summary>
	int RaidsToday( string steamId )
	{
		var most = 0;
		if ( _data.Day != Now() / 86400 ) return most;
		foreach ( var id in TeamWith( steamId ) ) if ( _data.Bases.ContainsKey( id ) ) most = Math.Max( most, _data.Bases[id].Count );
		return most;
	}

	/// <summary>Did this player raid this base today? A base holds pieces, doors and boxes of several teammates: any of their things is the same base,
	/// and so is what stands beside its first destroyed piece, whoever placed it.</summary>
	bool Raided( string steamId, string owner, Vector3 position )
	{
		if ( _data.Day != Now() / 86400 || !_data.Bases.ContainsKey( steamId ) ) return false;
		foreach ( var known in _data.Bases[steamId] )
			if ( Meters( known.Position, position ) <= 15 || (Meters( known.Position, position ) <= _config.Radius && (known.Team.Contains( owner ) || Friends( known.Owner, owner ))) ) return true;
		return false;
	}

	void Count( string attacker, string owner, Vector3 position )
	{
		if ( _config.MaxRaidsPerDay <= 0 || attacker == "" || Raided( attacker, owner, position ) ) return;
		if ( _data.Day != Now() / 86400 )
		{
			_data.Bases.Clear();
			_data.Day = Now() / 86400;
		}
		foreach ( var id in TeamWith( attacker ) )
		{
			if ( Raided( id, owner, position ) ) continue;
			if ( !_data.Bases.ContainsKey( id ) ) _data.Bases[id] = new List<RaidBlockBase>();
			_data.Bases[id].Add( new RaidBlockBase { Owner = owner, Position = position, Team = TeamWith( owner ) } );
		}
		SaveData( _data );
	}

	/// <summary>1 January 1970, day 0, was a Thursday.</summary>
	string DayName( long day )
	{
		var names = new string[] { "Thursday", "Friday", "Saturday", "Sunday", "Monday", "Tuesday", "Wednesday" };
		return names[(int)(day % 7)];
	}

	bool DayOn( long day )
	{
		if ( _config.RaidDays.Count == 0 ) return true;
		foreach ( var name in _config.RaidDays ) if ( string.Equals( name, DayName( day ), StringComparison.OrdinalIgnoreCase ) ) return true;
		return false;
	}

	long Opening( long day ) => day * 86400 + _config.RaidFromHour * 3600;

	/// <summary>Unix seconds today's window closes (or yesterday's, past midnight); 0 when closed.</summary>
	long OpenUntil()
	{
		var hours = ((_config.RaidToHour - _config.RaidFromHour) % 24 + 24) % 24;
		if ( hours == 0 ) hours = 24;
		var today = Now() / 86400;
		for ( var day = today; day >= today - 1; day-- )
			if ( DayOn( day ) && Now() >= Opening( day ) && Now() < Opening( day ) + hours * 3600 ) return Opening( day ) + hours * 3600;
		return 0;
	}

	long NextOpening()
	{
		var today = Now() / 86400;
		for ( var day = today; day <= today + 7; day++ ) if ( DayOn( day ) && Opening( day ) > Now() ) return Opening( day );
		return 0;
	}

	// ------------------------------------------------------------------ /raid

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( cmd.Arg( 0 ) == "test" && IsAdmin( p ) ) Explosion( p.SteamId, p.WorldPosition, true );   // as if their base was hit here
		var left = Blocked( p.SteamId );
		var menu = new PluginMenu { Title = "Raid block", Icon = "gavel", Color = Red };
		menu.Stats.Add( new PluginMenuStat { Label = "You", Value = left > 0 ? $"Blocked {Clock( left )}" : "Free", Icon = left > 0 ? "lock" : "lock_open", Color = left > 0 ? Red : Green } );
		if ( _config.MaxRaidsPerDay > 0 ) menu.Stats.Add( new PluginMenuStat { Label = "Raids today, team included", Value = $"{RaidsToday( p.SteamId )} / {_config.MaxRaidsPerDay}", Icon = "local_fire_department" } );
		menu.Buttons.Add( new PluginMenuButton { Label = $"{_config.BlockMinutes} min within {_config.Radius:0} m of an explosion", Icon = "my_location",
			Description = "No teleport, kit, shop or trade. Each destroyed piece starts it again", Tooltip = "/" + string.Join( ", /", _config.Commands ) } );
		if ( _config.RaidHoursOn )
		{
			var open = OpenUntil();
			var next = NextOpening();
			var days = _config.RaidDays.Count == 0 ? "Every day" : string.Join( ", ", _config.RaidDays );
			var row = new PluginMenuButton { Label = "Raid hours", Icon = "schedule", Description = $"{days}, {_config.RaidFromHour:00}:00 to {_config.RaidToHour:00}:00 UTC" };
			if ( open > 0 ) { row.Note = $"Open, closes in {Span( open - Now() )}"; row.Color = Green; }
			else row.Note = next > 0 ? $"Closed, opens in {Span( next - Now() )}" : "Closed";
			menu.Buttons.Add( row );
		}
		if ( IsAdmin( p ) ) menu.Footer = "Admins: /raid test blocks everyone around you, as if your base was hit here.";
		ShowMenu( p, menu );
	}
}
