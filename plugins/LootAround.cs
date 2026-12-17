using System;
using System.Collections.Generic;
using RustLegacy;
using Sandbox;

public class LootAroundConfig
{
	public float RadiusMeters { get; set; } = 3f;
}

public class LootAround : RustPlugin
{
	float _range;
	public override string Description => "Pick up nearby dropped items from the inventory.";

	public override void OnLoaded()
	{
		var config = LoadConfig<LootAroundConfig>() ?? new LootAroundConfig();
		_range = Math.Clamp( config.RadiusMeters, 1f, 5f ) * 39.3701f;
		AddTranslations( "pt", new Dictionary<string, string> { [Description] = "Recolha itens caídos por perto pelo inventário." } );
		AddCommand( "lootaround", Take, Description, false, "<dropped item>" );
		foreach ( var player in Players ) OnPlayerConnected( player );
	}

	public override void OnPlayerConnected( RustPlayer player ) =>
		SetHud( player, "range", new PluginHudBlock { Text = ((int)_range).ToString(), Css = "display: none" } );

	public override void OnUnloaded()
	{
		foreach ( var player in Players ) RemoveHud( player, "range" );
	}

	void Take( ChatCommand command )
	{
		var player = command.Player;
		if ( player == null || player.IsDead || player.Inventory == null || Playing( player ) != "" || BodyOf( player ) != ""
			|| !Guid.TryParse( command.Arg( 0 ), out var id ) ) return;
		LootSack bag = null;
		foreach ( var candidate in player.Scene.GetAllComponents<LootSack>() )
			if ( candidate.IsDropBag && candidate.GameObject.Id == id ) { bag = candidate; break; }
		if ( bag == null || !bag.IsValid() ) return;
		var target = bag.GameObject;
		if ( Rooms.Apart( player.GameObject, target ) ) return;
		var point = target.WorldPosition + Vector3.Up * 6f;
		var eye = player.Controller.EyePosition;
		if ( (point - eye).LengthSquared > _range * _range ) return;
		var hit = player.Scene.Trace.Ray( eye, point ).IgnoreGameObjectHierarchy( player.GameObject ).IgnoreGameObjectHierarchy( target ).Run();
		if ( hit.Hit ) return;
		if ( target.Components.Get<ItemContainer>()?.IsEmpty != false || !PluginHost.CanLoot( player, target ) ) return;
		if ( !bag.Take( player.Inventory ) )
			Notify( player, new PluginNotice { Text = T( player, "Inventory full" ), Seconds = 1.5f } );
	}
}
