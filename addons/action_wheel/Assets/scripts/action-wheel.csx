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

public class ActionWheelGeometry
{
	public double SectorAngle( int index, int count ) => index * 2d * Math.PI / count + (count == 2 ? Math.PI / 2d : 0d);

	public ActionWheelPointer CreatePointer() => new ActionWheelPointer( this );

	public int SelectSector( Vector2 offset, int count, int innerRadius, int outerRadius )
	{
		float distance = offset.LengthSquared;
		if ( count < 1 || distance < innerRadius * innerRadius || (outerRadius > 0 && distance > outerRadius * outerRadius) ) return -1;
		double sector = (Math.Atan2( offset.x, -offset.y ) - SectorAngle( 0, count )) * count / (2d * Math.PI);
		return ((int)Math.Floor( sector + 0.5d ) + count) % count;
	}

	public List<string> SectorPolygons( int radius, int outer, int inner, int index, int count, int segments )
	{
		var polygons = new List<string>();
		double arc = 2d * Math.PI / count;
		for ( int segment = 0; segment < segments; segment++ )
		{
			var points = new List<string>();
			for ( int j = 0; j <= 3; j++ )
				points.Add( ShapePoint( radius, outer, SectorAngle( index, count ) + arc * (-0.5d + (segment + j / 3d) / segments) ) );
			for ( int j = 3; j >= 0; j-- )
				points.Add( ShapePoint( radius, inner, SectorAngle( index, count ) + arc * (-0.5d + (segment + j / 3d) / segments) ) );
			polygons.Add( $"polygon({string.Join( ", ", points )})" );
		}
		return polygons;
	}

	string ShapePoint( int radius, int distance, double angle )
	{
		int x = radius + (int)Math.Round( Math.Sin( angle ) * distance );
		int y = radius - (int)Math.Round( Math.Cos( angle ) * distance );
		return $"{x}px {y}px";
	}
}

public class ActionWheelPointer
{
	readonly ActionWheelGeometry _geometry;
	Vector2 _atOpen;
	bool _ready;
	bool _waitingForMotion;

	public ActionWheelPointer( ActionWheelGeometry geometry ) => _geometry = geometry;

	public bool Center( Vector2 center, float width )
	{
		if ( width <= 0f ) return false;
		Mouse.Position = center;
		_atOpen = Mouse.Position;
		_waitingForMotion = (_atOpen - center).LengthSquared > 4f;
		_ready = true;
		return true;
	}

	public int Point( Vector2 center, float width, int radius, int count, int inner, int outer )
	{
		if ( !_ready || width <= 0f ) return -1;
		var point = Mouse.Position;
		if ( _waitingForMotion )
		{
			if ( (point - _atOpen).LengthSquared <= 4f ) return -1;
			_waitingForMotion = false;
		}
		return _geometry.SelectSector( (point - center) * (radius * 2 / width), count, inner, outer );
	}

	public int Release( Vector2 center, float width, int radius, int count, int inner, int outer )
	{
		int index = Point( center, width, radius, count, inner, outer );
		Cancel();
		return index;
	}

	public void Cancel() => _ready = false;
}

public class LegacyActionWheel : Component
{
	const string ServerKey = "ActionWheel.enabled\t";
	const string HideRepairKey = "BuildingTools.hide-interaction-repair\t";
	const string GeometryKey = "rustlegacy.actionwheel.geometry-v1";
	const int Radius = 200;
	const int DeadZone = 51;
	const int IconRadius = 121;
	readonly List<PlayerInteract.UseOption> _options = new List<PlayerInteract.UseOption>();
	readonly List<int> _nativeIndices = new List<int>();
	readonly List<List<Panel>> _sectors = new List<List<Panel>>();
	readonly ActionWheelGeometry _geometry = new ActionWheelGeometry();
	ActionWheelPointer _pointer;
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
	bool _dismissed;
	bool _heldLastFrame;
	int _closePauseFrames;

	protected override void OnStart()
	{
		_screen = Components.Get<ScreenPanel>();
		_heldLastFrame = Input.Down( "use", false );
		_pointer = _geometry.CreatePointer();
		Game.Scripting.Globals.Set<object>( GeometryKey, _geometry );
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

		if ( RefreshOptions( current, HasBlock( player, HideRepairKey ) ) ) DrawSectors();
		if ( _options.Count == 0 ) return;
		if ( !_centered )
		{
			var rect = _ring.Box.Rect;
			_centered = _pointer.Center( rect.Center, rect.Width );
			if ( !_centered ) return;
		}
		Highlight( OptionAtCursor() );
	}

	bool EnabledFor( RustPlayer player ) => HasBlock( player, ServerKey );

	bool HasBlock( RustPlayer player, string key )
	{
		foreach ( var block in player.PluginBlocks )
			if ( block.StartsWith( key ) ) return true;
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
			"align-items: center; justify-content: center; pointer-events: none;" );
		_overlay.AddEventListener( "onescape", e =>
		{
			e.StopPropagation();
			DismissWithEscape();
		} );
		_overlay.Focus();
		return true;
	}

	bool RefreshOptions( IReadOnlyList<PlayerInteract.UseOption> current, bool hideRepair )
	{
		bool changed = false;
		int visible = 0;
		for ( int i = 0; i < current.Count; i++ )
		{
			var option = current[i];
			if ( hideRepair && IsRepair( option ) ) continue;
			if ( visible == _options.Count )
			{
				_options.Add( option );
				_nativeIndices.Add( i );
				changed = true;
			}
			else
			{
				var previous = _options[visible];
				if ( !SameOption( previous, option ) || previous.Disabled != option.Disabled ) changed = true;
				_options[visible] = option;
				_nativeIndices[visible] = i;
			}
			visible++;
		}
		if ( visible < _options.Count )
		{
			_options.RemoveRange( visible, _options.Count - visible );
			_nativeIndices.RemoveRange( visible, _nativeIndices.Count - visible );
			changed = true;
		}
		return changed;
	}

	bool IsRepair( PlayerInteract.UseOption option )
	{
		if ( option.Icon == "handyman" ) return option.Label == Lang.T( "Repair All" );
		if ( option.Icon != "build" ) return false;
		if ( option.Label == Lang.T( "Repair 10%" ) ) return true;
		var format = Lang.T( "Repair ({0}%)", "#" ).Split( '#' );
		return format.Length == 2 && option.Label.StartsWith( format[0] ) && option.Label.EndsWith( format[1] );
	}

	bool SameOption( PlayerInteract.UseOption a, PlayerInteract.UseOption b ) =>
		a.Label == b.Label && a.Icon == b.Icon && a.HoldSeconds == b.HoldSeconds;

	void DrawSectors()
	{
		if ( _ring != null ) _ring.Delete( true );
		_ring = null;
		_sectors.Clear();
		_hover = -1;
		_overlay.Style.Set( "pointer-events", _options.Count == 0 ? "none" : "all" );
		if ( _options.Count == 0 ) return;
		_ring = _overlay.AddChild<Panel>();
		_ring.Style.Set( $"position: relative; width: {2 * Radius}px; height: {2 * Radius}px; pointer-events: none;" );

		for ( int i = 0; i < _options.Count; i++ )
		{
			var option = _options[i];
			int segments = Math.Max( 1, 12 / _options.Count );
			var panels = new List<Panel>();
			foreach ( var polygon in _geometry.SectorPolygons( Radius, Radius - 4, DeadZone, i, _options.Count, segments ) )
			{
				var sector = _ring.AddChild<Panel>();
				sector.Style.Set( $"position: absolute; left: 0; top: 0; width: {Radius * 2}px; height: {Radius * 2}px; " +
					$"border-shape: {polygon}; pointer-events: none;" );
				panels.Add( sector );
			}
			_sectors.Add( panels );
			ColorSector( i, false );

			double angle = _geometry.SectorAngle( i, _options.Count );
			int x = Radius + (int)Math.Round( Math.Sin( angle ) * IconRadius );
			int y = Radius - (int)Math.Round( Math.Cos( angle ) * IconRadius );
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

	int OptionAtCursor( bool release = false )
	{
		if ( !_centered || _options.Count == 0 || _ring == null ) return -1;
		var box = _ring.Box.Rect;
		return release ? _pointer.Release( box.Center, box.Width, Radius, _options.Count, DeadZone, 0 )
			: _pointer.Point( box.Center, box.Width, Radius, _options.Count, DeadZone, 0 );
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
		int index = OptionAtCursor( true );
		if ( index < 0 ) return;
		var option = _options[index];

		if ( option.Disabled || (option.HoldSeconds > 0f
			&& (_hover != index || RealTime.NowDouble - _hoverSince < option.HoldSeconds)) ) return;

		var live = PlayerInteract.MenuOptions;
		if ( PlayerInteract.MenuOpen )
		{
			int nativeIndex = _nativeIndices[index];
			if ( nativeIndex < live.Count && SameOption( option, live[nativeIndex] ) && !live[nativeIndex].Disabled )
				PlayerInteract.ChooseMenuOption( nativeIndex );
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
		_nativeIndices.Clear();
		_sectors.Clear();
		_hover = -1;
		_centered = false;
		if ( _pointer != null ) _pointer.Cancel();
	}

	void ResetWheel()
	{
		HideOverlay();
		if ( _nativePanel != null && _nativePanel.IsValid ) _nativePanel.Style.Display = _nativeDisplay;
		_nativePanel = null;
		_dismissed = false;
	}

	protected override void OnDestroy()
	{
		if ( Game.Scripting.Globals.Get<object>( GeometryKey, null ) == _geometry )
			Game.Scripting.Globals.Set<object>( GeometryKey, null );
		ResetWheel();
	}
}
