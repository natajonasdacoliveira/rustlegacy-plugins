// OfflineRaid: no raid while nobody is home. Once the owners of a base have all been gone for 15 minutes, its walls, its doors and
// what stands on it take no damage; boxes and Wood Shelters are safe anywhere. The owners are who built it and the guests of their
// doors, with their team and their clan (Clans.cs). Anyone of them back: the base can be raided again. /offline tells about the
// base you look at.
// Leaving does not stop a raid: a base hit by an explosive, or that lost a piece, stays open for 15 minutes after the last hit.
// Off by default: raid hours (RaidHoursOn: no base is protected during them) and DamagePercent, the part of the damage a protected
// base still takes. Bot bases are never protected.
// With RaidBlock or SafeZones: plugins are asked in the order of their names and this one stops a hit before they hear of it, so a
// refused hit starts no raid block and alerts nobody.
// Install: copy this file into the server's data folder, plugins/OfflineRaid.cs. Settings: plugins/config/OfflineRaid.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class OfflineRaidConfig
{
	/// <summary>Minutes after the last owner left before their base is protected.</summary>
	public int OfflineMinutes { get; set; } = 15;
	/// <summary>Minutes a base stays open after the last hit of a raid, whoever is online.</summary>
	public int FightMinutes { get; set; } = 15;
	/// <summary>Part of the damage a protected base takes, from 0 (none) to 100.</summary>
	public int DamagePercent { get; set; } = 0;
	/// <summary>true: no base is protected during the raid hours.</summary>
	public bool RaidHoursOn { get; set; } = false;
	/// <summary>Hours, UTC. From 20 to 2 ends the next morning; the same hour twice: all day.</summary>
	public int RaidFromHour { get; set; } = 18;
	public int RaidToHour { get; set; } = 23;
}

public class OfflineRaidFight
{
	public List<string> Owners { get; set; } = new List<string>();
	public Vector3 Position { get; set; }
	public long Until { get; set; }
}

public class OfflineRaidData
{
	/// <summary>SteamID → unix seconds they were last online. Whoever is not in it has been gone for long.</summary>
	public Dictionary<string, long> Seen { get; set; } = new Dictionary<string, long>();
	public List<OfflineRaidFight> Fights { get; set; } = new List<OfflineRaidFight>();
}

/// <summary>What was found about a base a moment ago: a blast asks for each of its pieces.</summary>
public class OfflineRaidBase
{
	public long At;
	public List<string> Owners = new List<string>();
	public bool Away;
}

public class OfflineRaid : RustPlugin
{
	const string Red = "#ff5a4d";
	const string Green = "#9be15d";
	/// <summary>Meters around its first hit a raid opens the things of the same owners.</summary>
	const int FightRadius = 100;

	OfflineRaidConfig _config;
	OfflineRaidData _data;
	readonly Dictionary<string, OfflineRaidBase> _bases = new Dictionary<string, OfflineRaidBase>();
	/// <summary>SteamID → unix seconds they were last told a base is protected: not at each bullet.</summary>
	readonly Dictionary<string, long> _told = new Dictionary<string, long>();
	/// <summary>The thing DamagePercent is being taken from, let through.</summary>
	GameObject _hurting;

	public override string Description => "Bases take no damage while their owners are offline. /offline";

	public override void OnLoaded()
	{
		_config = LoadConfig<OfflineRaidConfig>();
		_data = LoadData<OfflineRaidData>();
		AddCommand( "offline", OnCommand, "Is the base you look at protected while its owners are offline?", false, "" );
		AddTile( new PluginTile { Label = "Offline protection", Command = "/offline", Icon = "shield", Category = "Fights and raids", Description = "Is the base you look at protected?" } );
		Every( 60f, Save );
	}

	public override void OnUnloaded() => Save();

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		_data.Seen[player.SteamId] = Now();
		Save();
	}

	/// <summary>Unix seconds: kept in the file, so a restart changes nothing to who left when.</summary>
	long Now() => DateTime.UtcNow.Ticks / 10_000_000 - 62135596800;

	string Clock( long seconds ) => $"{seconds / 60}:{seconds % 60:00}";

	void Save()
	{
		foreach ( var p in Players ) _data.Seen[p.SteamId] = Now();
		foreach ( var id in new List<string>( _data.Seen.Keys ) ) if ( Now() - _data.Seen[id] > _config.OfflineMinutes * 60 ) _data.Seen.Remove( id );
		for ( var i = _data.Fights.Count - 1; i >= 0; i-- ) if ( _data.Fights[i].Until <= Now() ) _data.Fights.RemoveAt( i );
		_bases.Clear();
		_told.Clear();
		SaveData( _data );
	}

	// ------------------------------------------------------------------ whose base, and are they away

	bool Friends( string a, string b ) => a == b || TeamOf( a ).Contains( b ) || CallPlugin( "Clans", "same", a, b ) == "yes";

	bool Related( List<string> owners, List<string> others )
	{
		foreach ( var a in owners ) foreach ( var b in others ) if ( Friends( a, b ) ) return true;
		return false;
	}

	/// <summary>The base this thing is part of; null: nothing to protect. What stands alone on the ground is not, except boxes and
	/// shelters: nobody could clear the barricades and gateways of a player who left.</summary>
	OfflineRaidBase BaseOf( GameObject target )
	{
		var owner = target != null ? OwnerOf( target ) : "";
		if ( owner == "" || RoomOf( target ) != null ) return null;
		var placed = target.Components.Get<RustLegacy.DeployableObject>();
		var building = placed != null ? placed.Carrier() : target.Components.Get<RustLegacy.StructurePiece>().Master;
		if ( placed != null && building == null && placed.Type != RustLegacy.DeployableType.Storage && !placed.IsShelter )
		{
			var frame = placed.Socket != null && placed.Socket.IsValid() ? placed.Socket.Components.Get<RustLegacy.DeployableObject>() : null;
			if ( frame == null || !frame.IsShelter ) return null;
		}

		var key = owner + (building != null ? building.GameObject.Id.ToString() : "");
		if ( _bases.ContainsKey( key ) && Now() - _bases[key].At < 5 ) return _bases[key];
		var found = new OfflineRaidBase { At = Now() };
		found.Owners.Add( owner );
		if ( building != null ) foreach ( var id in building.Owners() ) if ( !found.Owners.Contains( id ) ) found.Owners.Add( id );
		foreach ( var p in Players ) _data.Seen[p.SteamId] = Now();
		var here = new List<string>();
		foreach ( var id in _data.Seen.Keys ) if ( Now() - _data.Seen[id] <= _config.OfflineMinutes * 60 ) here.Add( id );
		found.Away = !Related( found.Owners, here );
		foreach ( var id in found.Owners ) if ( id.StartsWith( "bot:" ) ) found.Away = false;
		_bases[key] = found;
		return found;
	}

	OfflineRaidFight FightAt( List<string> owners, Vector3 position )
	{
		foreach ( var fight in _data.Fights )
			if ( fight.Until > Now() && Meters( fight.Position, position ) <= FightRadius && Related( fight.Owners, owners ) ) return fight;
		return null;
	}

	bool RaidHour()
	{
		if ( !_config.RaidHoursOn ) return false;
		var hour = Now() % 86400 / 3600;
		if ( _config.RaidFromHour < _config.RaidToHour ) return hour >= _config.RaidFromHour && hour < _config.RaidToHour;
		return hour >= _config.RaidFromHour || hour < _config.RaidToHour;
	}

	bool Protected( GameObject target )
	{
		var home = BaseOf( target );
		return home != null && home.Away && !RaidHour() && FightAt( home.Owners, target.WorldPosition ) == null;
	}

	// ------------------------------------------------------------------ damage

	public override bool? CanDamageBuilding( GameObject target, RustLegacy.DamageInfo info )
	{
		if ( target == _hurting ) return null;
		if ( !Protected( target ) )
		{
			if ( info.Type == RustLegacy.DamageType.Explosion ) After( 0f, () => Hit( target ) );
			return null;
		}
		Tell( info.Attacker );
		if ( _config.DamagePercent > 0 )
		{
			_hurting = target;
			info.Amount = info.Amount * Math.Min( 100, _config.DamagePercent ) / 100f;
			target.Components.Get<RustLegacy.IDamageable>().TakeDamage( info );
			_hurting = null;
		}
		return false;
	}

	/// <summary>An explosive went off on a base that is not protected: another plugin may still have refused the damage (raid hours, safe
	/// zone), so only a thing it really hurt opens the base. One it destroyed was told to OnBuildingDestroyed.</summary>
	void Hit( GameObject target )
	{
		if ( !target.IsValid() ) return;
		var piece = target.Components.Get<RustLegacy.StructurePiece>();
		var hurtAt = piece != null ? piece.HurtAt : target.Components.Get<RustLegacy.DeployableObject>().HurtAt;
		if ( Now() - hurtAt <= 2 ) Fight( target );
	}

	public override void OnBuildingDestroyed( GameObject target, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		if ( target != _hurting ) Fight( target );
	}

	void Fight( GameObject target )
	{
		var home = BaseOf( target );
		if ( home == null ) return;
		// an object only counts for who placed it: a raider would open the base by blowing up a box of their own on it
		var owners = target.Components.Get<RustLegacy.DeployableObject>() != null ? new List<string> { home.Owners[0] } : home.Owners;
		var fight = FightAt( owners, target.WorldPosition );
		if ( fight == null )
		{
			fight = new OfflineRaidFight { Owners = owners, Position = target.WorldPosition };
			_data.Fights.Add( fight );
		}
		fight.Until = Now() + _config.FightMinutes * 60;
	}

	string Rule() => _config.DamagePercent > 0 ? $"only {_config.DamagePercent}% of the damage" : "no damage";

	void Tell( GameObject attacker )
	{
		var player = attacker != null && attacker.IsValid() ? attacker.Components.GetInAncestorsOrSelf<RustPlayer>() : null;
		if ( player == null || (_told.ContainsKey( player.SteamId ) && Now() - _told[player.SteamId] < 20) ) return;
		_told[player.SteamId] = Now();
		Reply( player, $"<color={Green}>Protected base</color>: its owners are offline, it takes {Rule()}. /offline" );
	}

	/// <summary>A charge that would do nothing stays in the player's inventory.</summary>
	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( item.Title != "Explosive Charge" || _config.DamagePercent > 0 || !Protected( Aimed( player, 6f ) ) ) return null;
		Tell( player.GameObject );
		return false;
	}

	// ------------------------------------------------------------------ /offline

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var target = Aimed( p, 30f );
		var home = BaseOf( target );
		var safe = Protected( target );
		var menu = new PluginMenu { Title = "Offline protection", Icon = "shield", Color = Green };
		menu.Stats.Add( new PluginMenuStat { Label = "The base you look at", Value = home == null ? "None" : safe ? "Protected" : "Can be raided", Icon = safe ? "shield" : "lock_open", Color = home == null ? "" : safe ? Green : Red } );
		// who is online is nobody else's business: the others only learn if the base is protected
		if ( home != null && !safe && (IsAdmin( p ) || Related( home.Owners, new List<string> { p.SteamId } )) )
		{
			var fight = FightAt( home.Owners, target.WorldPosition );
			menu.Stats.Add( new PluginMenuStat { Label = "Why", Icon = "info",
				Value = fight != null ? $"Raided, open {Clock( fight.Until - Now() )}" : RaidHour() ? "Raid hours" : home.Owners[0].StartsWith( "bot:" ) ? "Bots" : "Online or just left" } );
		}
		menu.Buttons.Add( new PluginMenuButton { Label = $"{_config.OfflineMinutes} min after you leave", Icon = "logout",
			Description = $"Your base and your boxes take {Rule()}, if nobody of your team or clan is online" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Leaving does not stop a raid", Icon = "local_fire_department",
			Description = $"A base under attack stays open {_config.FightMinutes} min after the last hit" } );
		if ( _config.RaidHoursOn )
			menu.Buttons.Add( new PluginMenuButton { Label = "Raid hours", Icon = "schedule", Note = RaidHour() ? "Now" : "", Color = RaidHour() ? Red : "",
				Description = $"Every day, {_config.RaidFromHour:00}:00 to {_config.RaidToHour:00}:00 UTC: no base is protected" } );
		ShowMenu( p, menu );
	}
}
