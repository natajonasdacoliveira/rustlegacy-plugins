using System;
using System.Linq;
using RustLegacy;
using Sandbox;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "craft-sprint-local" ) ) existing.Destroy();
	var gameObject = Game.ActiveScene.CreateObject();
	gameObject.Name = "Craft Sprint";
	gameObject.Tags.Add( "craft-sprint-local" );
	gameObject.Flags = GameObjectFlags.NotSaved;
	gameObject.NetworkMode = NetworkMode.Never;
	gameObject.Components.Create<CraftSprintInput>();
}

public class CraftSprintInput : Component
{
	const string EnabledHud = "CraftSprint.enabled\t";
	const double CommandInterval = 0.16d;
	const double RefreshInterval = 0.34d;
	bool _pressed;
	bool _sprintToggled;
	bool _requestedSprint;
	double _lastSent;
	double _nextCommand;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || !player.PluginBlocks.Any( block => block.StartsWith( EnabledHud ) ) )
		{
			_pressed = false;
			_sprintToggled = false;
			_requestedSprint = false;
			return;
		}

		bool forward = Input.Down( "Forward" ) && !Input.Down( "Backward" );
		bool toggle = GameSettings.ToggleSprint;
		bool activePlay = !Input.UsingController && !player.IsDead && !player.UiOpen && !PauseMenu.IsPaused && !Game.IsPaused && !Game.IsMainMenuVisible;
		bool down = Input.Down( "Run" ) || SprintKeyDown();
		if ( !activePlay || !forward ) _sprintToggled = false;
		else if ( toggle && down && !_pressed ) _sprintToggled = !_sprintToggled;
		_pressed = down;

		bool sprint = activePlay && forward && !Input.Down( "Duck" )
			&& player.Crafting?.IsCrafting == true && (toggle ? _sprintToggled : down);

		double now = RealTime.NowDouble;
		if ( now < _nextCommand || (sprint == _requestedSprint && (!sprint || now - _lastSent < RefreshInterval)) ) return;
		_requestedSprint = sprint;
		_lastSent = now;
		_nextCommand = now + CommandInterval;
		player.RequestPluginCommand( sprint ? "/craftsprint run" : "/craftsprint stop" );
	}

	bool SprintKeyDown()
	{
		string origin = Input.GetButtonOrigin( "Run", true );
		if ( string.IsNullOrWhiteSpace( origin ) ) return false;
		string key = origin.ToUpperInvariant();
		key = key switch
		{
			"LEFT SHIFT" => "SHIFT", "RIGHT SHIFT" => "RSHIFT",
			"LEFT ALT" => "ALT", "RIGHT ALT" => "RALT",
			"LEFT CTRL" => "CTRL", "RIGHT CTRL" => "RCTRL",
			"RETURN" => "ENTER", "ESC" => "ESCAPE", "PAGE UP" => "PGUP", "PAGE DOWN" => "PGDN",
			"UP" => "UPARROW", "DOWN" => "DOWNARROW", "LEFT" => "LEFTARROW", "RIGHT" => "RIGHTARROW",
			_ => key
		};
		return Input.Keyboard.Down( key );
	}
}
