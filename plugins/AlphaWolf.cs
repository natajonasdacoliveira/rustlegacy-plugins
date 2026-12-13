// AlphaWolf: a custom mob. Every 20 minutes an Alpha Wolf (a black wolf half again as big, four times as tough, with
// more leather and fat) appears somewhere on the island, and everyone is told the map square. One at a time. One death out of four
// calls a supply drop over its body, for whoever gets there first.
// It is made from the game's wolf: same model and animations, its own name, health, damage, size, color and loot.
// Admins: /alpha spawns one where you look, /alpha clear removes it.
// Install: copy this file into the server's data folder, plugins/AlphaWolf.cs.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class AlphaWolfConfig
{
	public float EveryMinutes { get; set; } = 20f;
	public float Health { get; set; } = 500f;
	public float Damage { get; set; } = 35f;
	public float Scale { get; set; } = 1.5f;
	public string Tint { get; set; } = "#141416";
	/// <summary>Chance that its death calls a supply drop, 0 to 1.</summary>
	public float AirdropChance { get; set; } = 0.25f;
}

public class AlphaWolf : RustPlugin
{
	AlphaWolfConfig _config;
	Animal _alpha;

	public override void OnLoaded()
	{
		_config = LoadConfig<AlphaWolfConfig>();
		var mob = new PluginMob { Name = "Alpha Wolf", Base = "Wolf", Health = _config.Health, Damage = _config.Damage, Scale = _config.Scale, Speed = 1.1f, Aggressive = "yes", Tint = _config.Tint };
		mob.Loot.Add( new PluginMobLoot { Item = "Leather", Min = 15, Max = 20 } );
		mob.Loot.Add( new PluginMobLoot { Item = "Animal Fat", Min = 10, Max = 15 } );
		mob.Loot.Add( new PluginMobLoot { Item = "Raw Chicken Breast", Min = 8, Max = 10 } );
		DefineMob( mob );
		AddCommand( "alpha", OnCommand, "The Alpha Wolf", true, "[clear]" );
		AddTile( new PluginTile { Label = "Alpha Wolf", Command = "/alpha", Icon = "pets", AdminOnly = true, Description = "An Alpha Wolf where you look" } );
		Every( _config.EveryMinutes * 60f, Appear );
	}

	bool Alive => _alpha != null && _alpha.IsValid && !_alpha.IsDead;

	void Appear()
	{
		if ( Alive ) return;
		// not where new players wake up
		var start = RustGameManager.FindSpawnPosition( Scene );
		var spot = FreeSpot( start, 300f );
		var at = spot == null ? start : spot.Value;
		_alpha = SpawnMob( "Alpha Wolf", at );
		if ( _alpha == null ) return;
		NotifyAll( new PluginNotice { Title = "Alpha Wolf", Text = $"Hunting near {MapCell( at )}", Icon = "pets", Color = "#ff6a4d", Sound = "plugin_alarm", Seconds = 8f } );
	}

	/// <summary>Its death may call a supply drop on the spot: whoever sees the plane can come and steal it.</summary>
	public override void OnAnimalKilled( string kind, string species, Vector3 position, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		if ( species != "Alpha Wolf" ) return;
		var drop = killer != null && Game.Random.Float( 0f, 1f ) < _config.AirdropChance;
		if ( killer != null ) Broadcast( $"<b>{killer.DisplayName}</b> killed the <color=#ff6a4d>Alpha Wolf</color> in <b>{MapCell( position )}</b>{(drop ? ": a supply drop is on its way there" : "")}." );
		if ( drop ) CallAirdrop( position );
	}

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( cmd.Arg( 0 ) == "clear" )
		{
			Reply( p, Alive ? "Alpha Wolf removed." : "There is no Alpha Wolf." );
			if ( Alive ) _alpha.GameObject.Destroy();
			return;
		}
		if ( Alive ) { Reply( p, $"One is already out, near {MapCell( _alpha.WorldPosition )}. /alpha clear removes it." ); return; }
		var forward = p.Controller.EyeAngles.ToRotation().Forward.WithZ( 0f ).Normal;
		_alpha = SpawnMob( "Alpha Wolf", p.WorldPosition + forward * 400f + Vector3.Up * 20f );
		Reply( p, _alpha != null ? "Alpha Wolf spawned in front of you." : "Could not spawn it (see the console)." );
	}
}
