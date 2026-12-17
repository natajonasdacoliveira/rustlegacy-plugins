using System;
using System.Collections.Generic;
using RustLegacy;
using Sandbox;
using Sandbox.UI;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "action-wheel-local" ) )
		existing.Destroy();

	var actionWheel = Game.ActiveScene.CreateObject();
	actionWheel.Name = "ActionWheel";
	actionWheel.Tags.Add( "action-wheel-local" );
	actionWheel.Flags = GameObjectFlags.NotSaved;
	actionWheel.NetworkMode = NetworkMode.Never;
	actionWheel.Components.Create<ScreenPanel>().ZIndex = 125;
	actionWheel.Components.Create<LegacyActionWheel>();
}

public class LegacyActionWheel : Component
{
	const string ServerKey = "ActionWheel.enabled\t";
	const int Radius = 200;
	const int DeadZone = 51;
	const int IconRadius = 121;
	readonly List<PlayerInteract.UseOption> _options = new List<PlayerInteract.UseOption>();
	readonly List<List<Panel>> _sectors = new List<List<Panel>>();
	ScreenPanel _screen;
	Panel _overlay;
	Panel _ring;
	Panel _nativePanel;
	DisplayMode? _nativeDisplay;
	Label _label;
	Label _detail;
	int _hover = -1;
	double _hoverSince;
	bool _centered;
	bool _waitingForPointer;
	Vector2 _pointerAtOpen;
	bool _dismissed;
	bool _heldLastFrame;
	int _closePauseFrames;

	protected override void OnStart()
	{
		_screen = Components.Get<ScreenPanel>();
		_heldLastFrame = Input.Down( "use", false );
	}

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		bool useHeld = Input.Down( "use", false );
		bool released = _heldLastFrame && !useHeld;
		_heldLastFrame = useHeld;

		if ( _closePauseFrames > 0 )
		{
			_closePauseFrames--;
			ClosePause();
		}

		if ( player == null || player.IsDead || !EnabledFor( player ) )
		{
			ResetWheel();
			return;
		}

		bool escape = PauseMenu.EscapePressed || Input.EscapePressed || Input.Pressed( "Escape" ) || Input.Keyboard.Pressed( "ESCAPE" );
		if ( _overlay != null && escape )
		{
			DismissWithEscape();
			return;
		}
		if ( PauseMenu.IsPaused || Game.IsPaused || Game.IsMainMenuVisible )
		{
			ResetWheel();
			return;
		}

		if ( released )
		{
			if ( _overlay != null && !_dismissed && Input.Released( "use" ) ) Confirm();
			ResetWheel();
			return;
		}

		var current = PlayerInteract.MenuOptions;
		if ( !useHeld || !PlayerInteract.MenuOpen || current.Count == 0 )
		{
			ResetWheel();
			return;
		}

		if ( _dismissed ) return;

		if ( _overlay == null && !OpenWheel() ) return;

		if ( RefreshOptions( current ) ) DrawSectors();
		if ( !_centered )
		{
			if ( _ring.Box.Rect.Width <= 0 ) return;
			Mouse.Position = _ring.Box.Rect.Center;
			_pointerAtOpen = Mouse.Position;
			_waitingForPointer = (_pointerAtOpen - _ring.Box.Rect.Center).LengthSquared > 4f;
			_centered = true;
		}
		Highlight( OptionAtCursor() );
	}

	bool EnabledFor( RustPlayer player )
	{
		foreach ( var block in player.PluginBlocks )
			if ( block.StartsWith( ServerKey ) ) return true;
		return false;
	}

	bool OpenWheel()
	{
		var root = _screen.GetPanel();
		if ( root == null ) return false;

		foreach ( var menu in Scene.GetAllComponents<UseMenu>() )
		{
			if ( menu.Panel == null ) continue;
			_nativePanel = menu.Panel;
			_nativeDisplay = _nativePanel.Style.Display;
			_nativePanel.Style.Display = DisplayMode.None;
			break;
		}

		_overlay = root.AddChild<Panel>();
		_overlay.AcceptsFocus = true;
		_overlay.ButtonInput = PanelInputType.Game;
		_overlay.Style.Set( "position: absolute; left: 0; top: 0; right: 0; bottom: 0; " +
			"align-items: center; justify-content: center; pointer-events: all;" );
		_overlay.AddEventListener( "onescape", e =>
		{
			e.StopPropagation();
			DismissWithEscape();
		} );
		_overlay.Focus();
		return true;
	}

	bool RefreshOptions( IReadOnlyList<PlayerInteract.UseOption> current )
	{
		bool changed = _options.Count != current.Count;
		for ( int i = 0; !changed && i < current.Count; i++ )
			changed = !SameOption( _options[i], current[i] ) || _options[i].Disabled != current[i].Disabled;

		_options.Clear();
		foreach ( var option in current ) _options.Add( option );
		return changed;
	}

	bool SameOption( PlayerInteract.UseOption a, PlayerInteract.UseOption b ) =>
		a.Label == b.Label && a.Icon == b.Icon && a.HoldSeconds == b.HoldSeconds;

	void DrawSectors()
	{
		if ( _ring != null ) _ring.Delete( true );
		_ring = _overlay.AddChild<Panel>();
		_ring.Style.Set( $"position: relative; width: {2 * Radius}px; height: {2 * Radius}px; pointer-events: none;" );
		_sectors.Clear();
		_hover = -1;

		for ( int i = 0; i < _options.Count; i++ )
		{
			var option = _options[i];
			double arc = 2d * Math.PI / _options.Count;
			int segments = Math.Max( 1, 12 / _options.Count );
			var panels = new List<Panel>();
			for ( int segment = 0; segment < segments; segment++ )
			{
				var points = new List<string>();
				for ( int j = 0; j <= 3; j++ )
					points.Add( ShapePoint( Radius - 4, arc * (i - 0.5d + (segment + j / 3d) / segments) ) );
				for ( int j = 3; j >= 0; j-- )
					points.Add( ShapePoint( DeadZone, arc * (i - 0.5d + (segment + j / 3d) / segments) ) );
				var sector = _ring.AddChild<Panel>();
				sector.Style.Set( $"position: absolute; left: 0; top: 0; width: {Radius * 2}px; height: {Radius * 2}px; " +
					$"border-shape: polygon({string.Join( ", ", points )}); pointer-events: none;" );
				panels.Add( sector );
			}
			_sectors.Add( panels );
			ColorSector( i, false );

			int x = Radius + (int)Math.Round( Math.Sin( i * arc ) * IconRadius );
			int y = Radius - (int)Math.Round( Math.Cos( i * arc ) * IconRadius );
			string style = $"position: absolute; left: {x - 50}px; top: {y - 23}px; width: 100px; height: 46px; " +
				"color: #f2e9d7; align-items: center; justify-content: center; text-align: center; " +
				"font-weight: 800; pointer-events: none;";
			if ( !string.IsNullOrWhiteSpace( option.Icon ) )
			{
				var icon = _ring.AddChild<IconPanel>();
				icon.Text = option.Icon;
				icon.Style.Set( style + "font-size: 31px;" );
				if ( option.Disabled ) icon.Style.Opacity = 0.55f;
			}
			else
			{
				var text = _ring.AddChild<Label>();
				text.Text = option.Label;
				text.Style.Set( style + "font-size: 13px;" );
				if ( option.Disabled ) text.Style.Opacity = 0.55f;
			}
		}
		_label = Hint( 2 * Radius + 4, 21, "#f2e9d7" );
		_detail = Hint( 2 * Radius + 31, 14, "#d5c8b2" );
	}

	Label Hint( int top, int size, string color )
	{
		var label = _ring.AddChild<Label>();
		label.Style.Set( $"position: absolute; top: {top}px; width: 100%; justify-content: center; text-align: center; " +
			$"font-size: {size}px; font-weight: 700; color: {color}; text-shadow: 0 2px 3px black; pointer-events: none;" );
		return label;
	}

	string ShapePoint( int distance, double angle )
	{
		int x = Radius + (int)Math.Round( Math.Sin( angle ) * distance );
		int y = Radius - (int)Math.Round( Math.Cos( angle ) * distance );
		return $"{x}px {y}px";
	}

	int OptionAtCursor()
	{
		if ( !_centered || _options.Count == 0 || _ring == null ) return -1;
		var box = _ring.Box.Rect;
		if ( box.Width <= 0 ) return -1;
		var point = Mouse.Position;
		if ( _waitingForPointer )
		{
			if ( (point - _pointerAtOpen).LengthSquared <= 4f ) return -1;
			_waitingForPointer = false;
		}
		var offset = (point - box.Center) * (Radius * 2 / box.Width);
		if ( offset.LengthSquared < DeadZone * DeadZone ) return -1;
		double sector = Math.Atan2( offset.x, -offset.y ) * _options.Count / (2 * Math.PI);
		return ((int)Math.Floor( sector + .5d ) + _options.Count) % _options.Count;
	}

	void ColorSector( int index, bool selected )
	{
		string color = index % 2 == 0 ? "#282621e5" : "#302d28e5";
		if ( selected ) color = _options[index].Disabled ? "#484139e8" : "#805b38ed";
		foreach ( var panel in _sectors[index] ) panel.Style.Set( "background-color", color );
	}

	void Highlight( int index )
	{
		if ( _hover != index )
		{
			if ( _hover >= 0 ) ColorSector( _hover, false );
			if ( index >= 0 ) ColorSector( index, true );
			_hover = index;
			_hoverSince = RealTime.NowDouble;
		}

		if ( index < 0 )
		{
			_label.Text = "";
			_detail.Text = "";
			return;
		}

		var option = _options[index];
		_label.Text = option.Label;
		float left = option.HoldSeconds - (float)(RealTime.NowDouble - _hoverSince);
		_detail.Text = option.Disabled ? Local( "Unavailable", "Indisponível" )
			: left > 0f ? $"{Local( "Hold", "Segure" )} {left:0.0}s" : "";
	}

	void Confirm()
	{
		int index = OptionAtCursor();
		if ( index < 0 ) return;
		var option = _options[index];

		if ( option.Disabled || (option.HoldSeconds > 0f
			&& (_hover != index || RealTime.NowDouble - _hoverSince < option.HoldSeconds)) ) return;

		var live = PlayerInteract.MenuOptions;
		if ( PlayerInteract.MenuOpen )
		{
			if ( index < live.Count && SameOption( option, live[index] ) && !live[index].Disabled )
				PlayerInteract.ChooseMenuOption( index );
			return;
		}

		// The native menu can close on the release frame before this component updates.
		// Use only the enabled option supplied by the native interaction during this hold.
		option.Run?.Invoke();
	}

	void DismissWithEscape()
	{
		PauseMenu.EscConsumedAt = Time.Now;
		Input.EscapePressed = false;
		Input.Clear( "Escape" );
		_closePauseFrames = 2;
		ClosePause();
		_dismissed = true;
		HideOverlay();
	}

	void ClosePause()
	{
		if ( PauseMenu.IsPaused ) PauseMenu.CloseForFeedback();
	}

	string Local( string english, string portuguese ) => Lang.Code == "pt" ? portuguese : english;

	void HideOverlay()
	{
		if ( _overlay != null ) _overlay.Delete( true );
		_overlay = null;
		_ring = null;
		_label = null;
		_detail = null;
		_options.Clear();
		_sectors.Clear();
		_hover = -1;
		_centered = false;
	}

	void ResetWheel()
	{
		HideOverlay();
		if ( _nativePanel != null && _nativePanel.IsValid ) _nativePanel.Style.Display = _nativeDisplay;
		_nativePanel = null;
		_dismissed = false;
	}

	protected override void OnDestroy() => ResetWheel();
}
