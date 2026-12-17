// CraftSprint. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System;
using System.Collections.Generic;
using RustLegacy;
using Sandbox;

public class CraftSprintMovement
{
	public Vector3 Original { get; set; }
	public Vector3 Applied { get; set; }
}

public class CraftSprint : RustPlugin
{
	readonly Dictionary<RustPlayer, RealTimeUntil> _requests = new Dictionary<RustPlayer, RealTimeUntil>();
	readonly Dictionary<RustPlayer, CraftSprintMovement> _movement = new Dictionary<RustPlayer, CraftSprintMovement>();

	public override string Description => "Keep sprinting while crafting with the Craft Sprint client addon.";

	public override void OnLoaded()
	{
		AddTranslations( "pt", new Dictionary<string, string> { [Description] = "Corra enquanto fabrica com o addon Craft Sprint." } );
		AddCommand( "craftsprint", Request, Description, false, "<run|stop>" );
		foreach ( var player in Players ) OnPlayerConnected( player );
		Every( 0.05f, UpdateMovement );
	}

	public override void OnPlayerConnected( RustPlayer player ) =>
		SetHud( player, "enabled", new PluginHudBlock { Text = "1", Css = "display: none" } );

	public override void OnPlayerDisconnected( RustPlayer player ) => Stop( player );

	public override void OnUnloaded()
	{
		foreach ( var player in Players )
		{
			Stop( player );
			RemoveHud( player, "enabled" );
		}
	}

	void Request( ChatCommand command )
	{
		var player = command.Player;
		if ( player == null ) return;
		if ( command.Arg( 0 ) == "stop" ) { Stop( player ); return; }
		if ( command.Arg( 0 ) != "run" || !CanSprint( player, out var strafing ) ) return;
		_requests[player] = 0.8f;
		Apply( player, strafing );
	}

	bool CanSprint( RustPlayer player, out bool strafing )
	{
		strafing = false;
		if ( !player.IsValid() || player.IsDead || player.IsInjured || player.Watching || player.Seated || player.Parachuting
			|| player.Crafting?.IsCrafting != true || Playing( player ) != "" || BodyOf( player ) != "" ) return false;
		var controller = player.Controller;
		if ( !controller.IsValid() || !controller.UseInputControls || controller.IsSwimming || controller.IsDucking
			|| (controller.IsAirborne && !_movement.ContainsKey( player )) || player.Components.Get<PlayerTools>()?.IsAiming == true ) return false;

		var input = player.GameObject.Network.Owner ?? (player == RustPlayer.Local ? Connection.Local : null);
		if ( input == null || input.Down( "Duck" ) || !input.Down( "Forward" ) || input.Down( "Backward" ) ) return false;
		strafing = input.Down( "Left" ) != input.Down( "Right" );
		return !strafing || ServerConfig.SprintStrafe > 0f;
	}

	void UpdateMovement()
	{
		foreach ( var player in new List<RustPlayer>( _requests.Keys ) )
		{
			if ( _requests[player] || !CanSprint( player, out var strafing ) ) Stop( player );
			else Apply( player, strafing );
		}
	}

	void Apply( RustPlayer player, bool strafing )
	{
		float sprintBonus = strafing ? ServerConfig.SprintStrafe : 1f;
		float factor = (ServerConfig.EasyCrafting ? 1f : 2f) * (1f + sprintBonus);
		var current = player.PluginMovement;
		if ( !_movement.TryGetValue( player, out var movement ) ) _movement[player] = movement = new CraftSprintMovement { Original = current, Applied = current };
		else if ( current != movement.Applied ) movement.Original = current;

		var original = movement.Original;
		var next = new Vector3( Math.Clamp( original.x * factor, 0.1f, 5f ), original.y, original.z );
		if ( next != current ) SetMovement( player, next.x, next.y, next.z );
		movement.Applied = next;
	}

	void Stop( RustPlayer player )
	{
		_requests.Remove( player );
		if ( !_movement.Remove( player, out var movement ) || !player.IsValid() || player.PluginMovement != movement.Applied ) return;
		var original = movement.Original;
		SetMovement( player, original.x, original.y, original.z );
	}
}
