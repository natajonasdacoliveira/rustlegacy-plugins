using System;
using System.Collections.Generic;
using Sandbox;
using Sandbox.UI;
using RustLegacy;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "buildwheel-radial-local" ) )
		existing.Destroy();

	var buildWheelObject = Game.ActiveScene.CreateObject();
	buildWheelObject.Name = "BuildWheel Radial";
	buildWheelObject.Tags.Add( "buildwheel-radial-local" );
	buildWheelObject.NetworkMode = NetworkMode.Never;
	buildWheelObject.Flags = GameObjectFlags.NotSaved;
	var buildWheelScreen = buildWheelObject.Components.Create<ScreenPanel>();
	buildWheelScreen.ZIndex = 120;
	buildWheelObject.Components.Create<BuildWheelRadialClient>();
}

public class BuildWheelRadialOption
{
	public int Number { get; set; }
	public string Label { get; set; }
	public string Note { get; set; }
	public string Mode { get; set; }
	public string Item { get; set; }
	public bool Enabled { get; set; }
	public List<Panel> Sectors { get; set; } = new List<Panel>();
}

public class BuildWheelRadialClient : Component
{
	const string BlockKey = "BuildWheel.radial\t";
	const string BindKey = "BuildWheel.bind\t";
	const string CraftingKey = "BuildWheel.crafting\t";
	const float HoldSeconds = 0.14f;
	const string HammerKey = "BuildingTools.hammer\t";
	const string IconDirectory = "legacy_construction/";
	const string PlacementCursor = "models/triangular_building/cursor.vmdl";
	int Radius => _hammer ? 170 : 246;
	int RingRadius => Radius - 5;
	int InnerRadius => _hammer ? 59 : 74;
	int IconSize => _hammer ? 44 : 56;
	int IconRadius => (InnerRadius + RingRadius) / 2;
	readonly Dictionary<string, string> _itemIcons = new Dictionary<string, string>
	{
		["trianglebuilding_piece_1"] = "triangle_foundation",
		["trianglebuilding_piece_2"] = "triangle_roof",
		["trianglebuilding_piece_3"] = "triangle_metal_foundation",
		["trianglebuilding_piece_4"] = "triangle_metal_roof"
	};
	readonly List<BuildWheelRadialOption> _options = new List<BuildWheelRadialOption>();
	readonly Dictionary<Panel, DisplayMode?> _hiddenCraftPanels = new Dictionary<Panel, DisplayMode?>();
	readonly Game.Overlay _gameOverlay = new Game.Overlay();
	ScreenPanel _screen;
	Panel _overlay;
	Panel _placementFocus;
	Panel _wheel;
	Label _title;
	Label _detail;
	Texture _wheelGrain;
	Texture _planIcon;
	double _nextPlanIconUpdate;
	string _lastPayload;
	string _material;
	string _payment;
	int _paymentOptions;
	bool _twig;
	bool _hammer;
	string _tier;
	string _health;
	int _hover = -1;
	int _escapeFrames;
	int _iconRevision = -1;
	string _lastBindPayload;
	string _buildBind;
	bool _holdAvailable;
	string _gestureAction;
	string _gestureItem;
	double _gestureStarted;
	int _gestureSequence;
	int _wheelGesture;
	int _centeredGesture;
	bool _gestureRequested;
	bool _centerCursor;
	bool _rightHandled;
	bool _bindHandled;
	bool _waitForMouseMove;
	bool _hideBuildingRecipes;
	double _nextCraftCheck;
	Vector2 _mouseAtOpen;

	protected override void OnStart()
	{
		_screen = Components.Get<ScreenPanel>();
		_rightHandled = Input.Down( "Attack2" );
		_wheelGrain = Texture.Load( IconPath( "wheel_grain" ) );
		ApplyItemIcons();
	}

	protected override void OnUpdate()
	{
		ApplyItemIcons();
		var player = RustPlayer.Local;
		if ( player == null || player.IsDead )
		{
			Reset();
			_lastPayload = null;
			return;
		}
		UpdatePlanIcon();
		bool placing = player.PlacingTool?.Contains( PlacementCursor ) == true;
		UpdatePlacementFocus( placing );
		bool escapeHandled = _escapeFrames > 0;
		if ( escapeHandled )
		{
			_escapeFrames--;
			ClosePauseMenu();
		}

		ReadHud( player );
		UpdateCrafting();
		bool rightDown = Input.Down( "Attack2" );
		bool bindDown = _buildBind != null && Input.Down( _buildBind );
		if ( !rightDown ) _rightHandled = false;
		if ( !bindDown ) _bindHandled = false;
		string held = player.Inventory?.ActiveStack.Definition?.DisplayTitle;
		if ( _overlay != null && ((_twig && held != "Building Plan") || (_hammer && held != "Building Hammer")) )
		{
			Close();
			return;
		}
		if ( !escapeHandled && (_overlay != null || placing || _gestureAction != null)
			&& (PauseMenu.EscapePressed || Input.EscapePressed || Input.Pressed( "Escape" ) || Input.Keyboard.Pressed( "ESCAPE" )) )
		{
			HandleEscape();
			return;
		}

		bool paused = PauseMenu.IsPaused || Game.IsPaused || Game.IsMainMenuVisible;
		if ( _gestureAction != null )
		{
			if ( paused || held != _gestureItem || (!_holdAvailable && _gestureItem != "Building Hammer") )
			{
				CancelGesture();
				return;
			}
			if ( !Input.Down( _gestureAction ) )
			{
				if ( _overlay != null && _wheelGesture == _gestureSequence && _centeredGesture == _wheelGesture )
					Confirm( true );
				else CancelGesture();
				return;
			}
			if ( !_gestureRequested && RealTime.NowDouble - _gestureStarted >= HoldSeconds )
			{
				_gestureRequested = true;
				Send( _gestureItem == "Building Hammer" ? $"/buildinghammer menu {_gestureSequence}" : $"/buildwheelhold {_gestureSequence}" );
			}
		}
		else if ( _overlay == null && !paused && !Mouse.Visible )
		{
			bool plan = held == "Building Plan";
			bool hammer = held == "Building Hammer";
			if ( (hammer || (_holdAvailable && plan)) && rightDown && !_rightHandled )
			{
				_rightHandled = true;
				BeginGesture( "Attack2", held );
			}
			else if ( bindDown && !_bindHandled && !hammer )
			{
				_bindHandled = true;
				BeginGesture( _buildBind, held );
			}
			else if ( hammer && !placing && Input.Pressed( "Attack1" ) )
				Send( "/buildinghammer repair" );
		}

		if ( _overlay == null ) return;
		if ( _centerCursor )
		{
			var box = _wheel.Box.Rect;
			if ( box.Width > 0 )
			{
				Mouse.Position = box.Center;
				_mouseAtOpen = Mouse.Position;
				_waitForMouseMove = (_mouseAtOpen - box.Center).LengthSquared > 4f;
				_centeredGesture = _wheelGesture;
				_centerCursor = false;
			}
			return;
		}
		if ( _wheelGesture == 0 && rightDown && !_rightHandled )
		{
			_rightHandled = true;
			Input.Clear( "Attack2" );
			Close();
			return;
		}
		string command = WheelCommand();
		if ( UseShortcut( "UiLeft", !_hammer && !_twig && _material != "wood", command + " wood" ) ||
			UseShortcut( "UiRight", !_hammer && !_twig && _material != "metal", command + " metal" ) ||
			UseShortcut( "UiUp", _paymentOptions > 0 && _payment != "recipe", $"{command} {_material} recipe" ) ) return;
		SetHighlight( HoverIndex() );
	}

	void ReadHud( RustPlayer player )
	{
		string build = null;
		string hammer = null;
		string bind = null;
		_hideBuildingRecipes = false;
		foreach ( var line in player.PluginBlocks )
		{
			if ( line.StartsWith( HammerKey ) ) hammer = line.Substring( HammerKey.Length );
			else if ( line.StartsWith( BlockKey ) ) build = line.Substring( BlockKey.Length );
			else if ( line.StartsWith( BindKey ) ) bind = line.Substring( BindKey.Length );
			else if ( line.StartsWith( CraftingKey ) ) _hideBuildingRecipes = true;
		}

		if ( bind != _lastBindPayload )
		{
			_lastBindPayload = bind;
			var config = bind == null ? null : Json.Deserialize<PluginHudBlock>( bind );
			_holdAvailable = config != null;
			_buildBind = config != null && int.TryParse( config.Text, out var slot ) && slot >= 1 && slot <= 4 ? $"PluginKey{slot}" : null;
		}

		string payload = _gestureItem == "Building Hammer" ? hammer : _gestureAction != null ? build : hammer ?? build;
		if ( payload == _lastPayload ) return;
		_lastPayload = payload;
		if ( payload == null && _wheelGesture != 0 ) ClearGesture();
		Hide();
		if ( payload != null ) Show( payload );
	}

	bool IsBuildingRecipe( ItemDefinition item ) => item != null && (item.StructureType != StructureType.None
		|| (item.VariantId != 0 && (item.DisplayTitle == "Wood Triangle Foundation" || item.DisplayTitle == "Metal Triangle Foundation"
			|| item.DisplayTitle == "Wood Triangle Roof" || item.DisplayTitle == "Metal Triangle Roof")));

	void UpdateCrafting()
	{
		if ( !_hideBuildingRecipes || !InventoryScreen.ShowCrafting )
		{
			RestoreCraftingPanels();
			return;
		}
		if ( RealTime.NowDouble < _nextCraftCheck ) return;
		_nextCraftCheck = RealTime.NowDouble + 0.2d;

		var hidden = new HashSet<Panel>();
		var buildingNames = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
		foreach ( var recipe in ItemDatabase.Blueprints )
		{
			if ( !IsBuildingRecipe( recipe.Result ) ) continue;
			buildingNames.Add( recipe.Result.DisplayTitle );
			buildingNames.Add( recipe.Result.LocalTitle );
		}
		foreach ( var inventory in Scene.GetAllComponents<InventoryScreen>() )
		{
			if ( !inventory.Open || inventory.Panel == null ) continue;
			bool hideDetails = IsBuildingRecipe( inventory.SelectedBlueprint?.Result );
			foreach ( var window in inventory.Panel.Children )
			{
				if ( !window.HasClass( "crafting" ) ) continue;
				foreach ( var panel in window.Children )
				{
					if ( panel.HasClass( "scroll" ) )
					{
						foreach ( var list in panel.Children )
						{
							if ( !list.HasClass( "list" ) ) continue;
							foreach ( var row in list.Children )
							{
								if ( !row.HasClass( "plaque" ) ) continue;
								foreach ( var child in row.Children )
									if ( child is Label label && buildingNames.Contains( label.Text ) )
										hidden.Add( row );
							}
						}
					}
					else if ( hideDetails && (panel.HasClass( "ingredients-title" ) || panel.HasClass( "ingredients" )
						|| panel.HasClass( "progress" ) || panel.HasClass( "small" ) || panel.HasClass( "craft-amount" )
						|| panel.HasClass( "craft" )) ) hidden.Add( panel );
				}
			}
		}

		var previous = new List<Panel>( _hiddenCraftPanels.Keys );
		foreach ( var panel in previous )
		{
			if ( hidden.Contains( panel ) ) continue;
			if ( panel.IsValid ) panel.Style.Display = _hiddenCraftPanels[panel];
			_hiddenCraftPanels.Remove( panel );
		}
		foreach ( var panel in hidden )
		{
			if ( !_hiddenCraftPanels.ContainsKey( panel ) ) _hiddenCraftPanels[panel] = panel.Style.Display;
			panel.Style.Display = DisplayMode.None;
		}
	}

	void RestoreCraftingPanels()
	{
		foreach ( var entry in _hiddenCraftPanels )
			if ( entry.Key.IsValid ) entry.Key.Style.Display = entry.Value;
		_hiddenCraftPanels.Clear();
	}

	void BeginGesture( string action, string item )
	{
		_gestureAction = action;
		_gestureItem = item;
		_gestureStarted = RealTime.NowDouble;
		_gestureSequence++;
		_gestureRequested = false;
	}

	void CancelGesture()
	{
		if ( _overlay != null )
		{
			Close();
			return;
		}
		if ( _gestureRequested )
			Send( _gestureItem == "Building Hammer" ? $"/buildinghammer close {_gestureSequence}" : "/buildwheelclose" );
		ClearGesture();
	}

	void ClearGesture()
	{
		_gestureAction = null;
		_gestureItem = null;
		_gestureRequested = false;
	}

	string WheelCommand() => _wheelGesture > 0 ? $"/buildwheelhold {_wheelGesture}" : "/buildwheel radial";

	bool UseShortcut( string input, bool available, string command )
	{
		if ( !available || !Input.Pressed( input ) ) return false;
		Input.Clear( input );
		Send( command );
		return true;
	}

	void Show( string payload )
	{
		var data = Json.Deserialize<PluginHudBlock>( payload );
		if ( data == null || data.Text == null || data.Rows == null ) return;
		var header = data.Text.Split( '|' );
		if ( header.Length < 3 || header.Length > 6 ) return;
		bool hammer = header[0] == "hammer" && (header.Length == 4 || header.Length == 5);
		if ( !hammer && header[0] != "buildwheel" ) return;
		int gestureIndex = hammer ? 4 : 5;
		int gesture = 0;
		if ( header.Length > gestureIndex ) int.TryParse( header[gestureIndex], out gesture );
		if ( gesture > 0 && (_gestureAction == null || !_gestureRequested || gesture != _gestureSequence
			|| hammer != (_gestureItem == "Building Hammer")) )
		{
			if ( hammer ) Send( $"/buildinghammer close {gesture}" );
			else if ( _gestureAction == null ) Send( "/buildwheelclose" );
			return;
		}
		_hammer = hammer;
		_wheelGesture = gesture;
		_centerCursor = gesture == 0 || gesture != _centeredGesture;
		_twig = !_hammer && header.Length >= 5 && header[4] == "twig";
		_tier = _hammer ? header[2] : null;
		_health = _hammer ? header[3] : null;
		_material = header[2] == "metal" ? "metal" : "wood";
		var paymentOptions = !_hammer && header.Length >= 4 ? header[3].Split( ',' ) : Array.Empty<string>();
		_payment = paymentOptions.Length == 2 ? paymentOptions[0] : "auto";
		_paymentOptions = paymentOptions.Length == 2 && int.TryParse( paymentOptions[1], out var count ) ? count : 0;

		var root = _screen.GetPanel();
		if ( root == null )
		{
			_lastPayload = null;
			return;
		}
		_overlay = root.AddChild<Panel>();
		_overlay.AcceptsFocus = true;
		_overlay.ButtonInput = PanelInputType.Game;
		_overlay.Style.Set( "position: absolute; left: 0px; top: 0px; right: 0px; bottom: 0px; " +
			$"align-items: center; justify-content: center; background-color: {(_hammer ? "#00000000" : "#16151440")}; pointer-events: all;" );
		_overlay.AddEventListener( "onclick", e =>
		{
			e.StopPropagation();
			if ( _wheelGesture == 0 ) Confirm( false );
			else if ( HoverIndex( true ) < 0 ) Close();
		} );
		_overlay.AddEventListener( "onescape", OnEscape );
		_overlay.Focus();

		_wheel = _overlay.AddChild<Panel>();
		_wheel.Style.Set( $"position: relative; width: {Radius * 2}px; height: {Radius * 2}px; flex-shrink: 0; align-items: center; " +
			"justify-content: center; pointer-events: none; font-family: Roboto;" );

		foreach ( var row in data.Rows )
		{
			var fields = row.Split( '|' );
			int number = 0;
			if ( fields.Length < 5 || fields.Length > 6 || !int.TryParse( fields[0], out number ) || number < 1 || number > 20 ) continue;
			string mode = fields[3];
			if ( _hammer )
			{
				if ( mode != "repair" && mode != "rotate" && mode != "remove" && mode != "upgrade recipe" && mode != "upgrade-metal recipe" ) continue;
			}
			else if ( mode != "equip" && mode != "recipe" && mode != "triangle" && mode != "auto" ) continue;
			_options.Add( new BuildWheelRadialOption
			{
				Number = number,
				Label = fields[1],
				Note = fields[2],
				Mode = fields[3],
				Item = fields.Length == 6 ? fields[5] : null,
				Enabled = fields[4] == "1"
			} );
		}

		for ( int i = 0; i < _options.Count; i++ )
		{
			var option = _options[i];
			AddSectors( option, i );
			SetSectorColor( i, false );
		}
		for ( int i = 0; i < _options.Count; i++ ) AddPieceIcon( _options[i], i );

		var controls = _wheel.AddChild<Panel>();
		controls.Style.Set( "position: absolute; left: 0px; right: 0px; top: 100%; flex-direction: column; align-items: center; gap: 4px; pointer-events: none;" );
		_title = MakeLabel( controls, "", "font-size: 18px; font-weight: 800; color: #f2ebe4; text-align: center; text-shadow: 0px 2px 3px #141110;" );
		_detail = MakeLabel( controls, "", "font-size: 12px; color: #e2d6cd; text-align: center; text-shadow: 0px 2px 3px #141110;" );
		SetHighlight( -1 );
		if ( _twig || _hammer ) return;

		var tabs = controls.AddChild<Panel>();
		tabs.Style.Set( "gap: 4px; pointer-events: none;" );
		AddTab( tabs, ShortcutLabel( Local( "Wood", "Madeira" ), "UiLeft" ), _material == "wood", WheelCommand() + " wood" );
		AddTab( tabs, ShortcutLabel( "Metal", "UiRight" ), _material == "metal", WheelCommand() + " metal" );
		if ( _paymentOptions > 0 )
		{
			var payment = controls.AddChild<Panel>();
			payment.Style.Set( "gap: 4px; pointer-events: none;" );
			string command = $"{WheelCommand()} {_material} ";
			AddTab( payment, "Auto", _payment == "auto", command + "auto" );
			AddTab( payment, ShortcutLabel( _material == "metal" ? "LQM" : Local( "Planks", "Tábuas" ), "UiUp" ), _payment == "recipe", command + "recipe" );
		}

	}

	string Local( string english, string portuguese ) =>
		Lang.Code?.StartsWith( "pt", StringComparison.OrdinalIgnoreCase ) == true ? portuguese : english;

	string ShortcutLabel( string label, string action )
	{
		string key = Input.GetButtonOrigin( action, true );
		if ( string.IsNullOrEmpty( key ) || key == "UNBOUND" ) return label;
		if ( key == "Left" ) key = "←";
		else if ( key == "Right" ) key = "→";
		else if ( key == "Up" ) key = "↑";
		else if ( key == "Down" ) key = "↓";
		return $"{key} {label}";
	}

	void AddSectors( BuildWheelRadialOption option, int index )
	{
		double arc = 2d * Math.PI / _options.Count;
		// Small option counts need several polygons per option to keep long edges curved.
		int sections = (8 + _options.Count - 1) / _options.Count;
		for ( int section = 0; section < sections; section++ )
		{
			var points = new List<string>();
			for ( int step = 0; step <= 3; step++ )
				points.Add( SectorPoint( RingRadius, arc * (index - 0.5d + (section + step / 3d) / sections) ) );
			for ( int step = 3; step >= 0; step-- )
				points.Add( SectorPoint( InnerRadius, arc * (index - 0.5d + (section + step / 3d) / sections) ) );

			var sector = _wheel.AddChild<Panel>();
			sector.Style.Set( $"position: absolute; left: 0; top: 0; width: {Radius * 2}px; height: {Radius * 2}px; " +
				$"border-shape: polygon({string.Join( ", ", points )}); background-size: cover; pointer-events: none;" );
			if ( _wheelGrain != null && !_wheelGrain.IsError ) sector.Style.SetBackgroundImage( _wheelGrain );
			option.Sectors.Add( sector );
		}
	}

	string SectorPoint( int radius, double angle )
	{
		int x = Radius + (int)Math.Round( Math.Sin( angle ) * radius );
		int y = Radius - (int)Math.Round( Math.Cos( angle ) * radius );
		return $"{x}px {y}px";
	}

	// Local addon paths are used by the native inventory, hotbar and crafting panels.
	void ApplyItemIcons()
	{
		if ( _iconRevision == ItemVariants.Revision ) return;
		_iconRevision = ItemVariants.Revision;
		bool changed = false;
		foreach ( var pair in _itemIcons )
		{
			var item = ItemVariants.Find( pair.Key );
			string icon = IconDirectory + pair.Value;
			if ( item == null || item.IconName == icon || !FileSystem.Mounted.FileExists( IconPath( pair.Value ) ) ) continue;
			item.IconName = icon;
			changed = true;
		}
		if ( changed )
			foreach ( var panel in _screen.Scene.GetAllComponents<PanelComponent>() )
				RefreshItemIcons( panel.Panel );
	}

	void RefreshItemIcons( Panel panel )
	{
		if ( panel == null ) return;
		if ( panel is ItemIcon icon && icon.Stack.Definition?.IconName?.StartsWith( IconDirectory ) == true )
			icon.StateHasChanged();
		foreach ( var child in panel.Children )
			RefreshItemIcons( child );
	}

	void UpdatePlanIcon()
	{
		if ( RealTime.NowDouble < _nextPlanIconUpdate || ItemVariants.Find( "buildingtools_plan" ) == null ) return;
		_nextPlanIconUpdate = RealTime.NowDouble + 0.5d;
		if ( _planIcon == null )
		{
			var texture = Texture.Load( "https://files.facepunch.com/rust/item/building.planner_512.png" );
			_planIcon = texture != null && !texture.IsError ? texture : Texture.Load( "ui/icons/blueprint_icon.png" );
		}
		foreach ( var component in Scene.GetAllComponents<PanelComponent>() ) ApplyPlanIcon( component.Panel );
	}

	void ApplyPlanIcon( Panel panel )
	{
		if ( panel == null ) return;
		if ( panel is ItemIcon icon && icon.Stack.Definition?.DisplayTitle == "Building Plan" )
		{
			foreach ( var child in icon.Children )
				if ( child.HasClass( "image" ) && child.Style.BackgroundImage != _planIcon ) child.Style.SetBackgroundImage( _planIcon );
			return;
		}
		foreach ( var child in panel.Children ) ApplyPlanIcon( child );
	}

	string IconPath( string icon ) => $"ui/icons/{IconDirectory}{icon}.png";

	void AddPieceIcon( BuildWheelRadialOption option, int index )
	{
		Texture texture = null;
		bool repair = _hammer && option.Mode == "repair";
		bool remove = _hammer && option.Mode == "remove";
		if ( repair ) texture = Texture.Load( IconPath( "repair_wrench" ) );
		if ( _twig )
		{
			string path = IconPath( $"twig_{option.Number}" );
			if ( FileSystem.Mounted.FileExists( path ) ) texture = Texture.Load( path );
		}
		if ( texture == null && option.Number >= 17 )
		{
			string shape = option.Number == 17 || option.Number == 19 ? "foundation" : "roof";
			string model = option.Number >= 19 ? "metal_" + shape : shape;
			var localIcons = Game.Scripting.Globals.Get<Dictionary<string, Texture>>( "BuildWheelTriangleIcons" );
			if ( localIcons != null && localIcons.ContainsKey( model ) ) texture = localIcons[model];
			else texture = Texture.Load( IconPath( "triangle_" + model ) );
		}
		else if ( texture == null && !string.IsNullOrEmpty( option.Item ) )
		{
			var iconPath = ItemDatabase.Find( option.Item )?.IconPath;
			if ( !string.IsNullOrEmpty( iconPath ) ) texture = Texture.Load( iconPath );
		}
		double angle = 2d * Math.PI * index / _options.Count;
		int left = Radius + (int)Math.Round( Math.Sin( angle ) * IconRadius ) - IconSize / 2;
		int top = Radius - (int)Math.Round( Math.Cos( angle ) * IconRadius ) - IconSize / 2;
		if ( remove )
			MakeLabel( _wheel, "−", $"position: absolute; left: {left}px; top: {top - 8}px; width: {IconSize}px; height: {IconSize}px; " +
				"align-items: center; justify-content: center; font-size: 36px; font-weight: 800; color: #fff3db;" );
		if ( repair || remove )
			MakeLabel( _wheel, option.Label, $"position: absolute; left: {left - 21}px; top: {top + IconSize - 5}px; width: {IconSize + 42}px; " +
				"justify-content: center; text-align: center; font-size: 15px; font-weight: 800; color: #fff3db; text-shadow: 0px 1px 3px #171511;" );
		if ( texture == null || !texture.IsValid() || texture.IsError ) return;
		var image = _wheel.AddChild<Panel>();
		image.Style.Set( $"position: absolute; left: {left}px; top: {top - (repair ? 8 : 0)}px; width: {IconSize}px; height: {IconSize}px; " +
			"background-size: contain; background-repeat: no-repeat; background-position: center; pointer-events: none;" );
		image.Style.SetBackgroundImage( texture );
		if ( !option.Enabled ) image.Style.Opacity = _hammer ? 0.82f : 0.45f;
	}

	Label MakeLabel( Panel parent, string text, string style )
	{
		var label = parent.AddChild<Label>();
		label.Text = text;
		label.Style.Set( style + "pointer-events: none;" );
		return label;
	}

	void AddTab( Panel parent, string label, bool selected, string command )
	{
		var tab = parent.AddChild<Button>();
		tab.Text = label;
		tab.FocusOnClick = false;
		string background = selected ? "#924a39" : "#383531";
		tab.Style.Set( $"padding: 6px 16px; background-color: {background}; color: #f2ebe4; " +
			"border: 1px solid #8f7a6b; border-radius: 3px; pointer-events: all;" );
		tab.AddEventListener( "onclick", e =>
		{
			e.StopPropagation();
			if ( !selected ) Send( command );
		} );
	}

	int HoverIndex( bool ringOnly = false )
	{
		if ( _options.Count == 0 || _wheel == null ) return -1;
		var point = Mouse.Position;
		if ( _waitForMouseMove )
		{
			if ( (point - _mouseAtOpen).LengthSquared <= 4f ) return -1;
			_waitForMouseMove = false;
		}
		var wheelBox = _wheel.Box.Rect;
		if ( wheelBox.Width <= 0 ) return -1;

		var offset = (point - wheelBox.Center) * (Radius * 2 / wheelBox.Width);
		float distance = offset.LengthSquared;
		if ( distance < InnerRadius * InnerRadius ) return -1;
		if ( (ringOnly || _wheelGesture == 0) && distance > RingRadius * RingRadius ) return -1;
		double sector = Math.Atan2( offset.x, -offset.y ) * _options.Count / (2d * Math.PI);
		return ((int)Math.Floor( sector + 0.5d ) + _options.Count) % _options.Count;
	}

	void SetSectorColor( int index, bool active )
	{
		var option = _options[index];
		string background = index % 2 == 0 ? "#282621dc" : "#302d28dc";
		if ( active ) background = option.Enabled ? (option.Mode == "remove" ? "#83463be8" : "#805b38e8") : "#484139e8";
		foreach ( var sector in option.Sectors ) sector.Style.Set( "background-color", background );
	}

	void SetHighlight( int index )
	{
		if ( _hover >= 0 && _hover != index ) SetSectorColor( _hover, false );
		if ( index >= 0 )
		{
			var option = _options[index];
			if ( _hover != index ) SetSectorColor( index, true );
			_title.Text = option.Label;
			_detail.Text = option.Enabled || option.Note == Local( "Full health", "Vida cheia" )
				? option.Note : option.Note + " · " + Local( "Unavailable", "Indisponível" );
		}
		else
		{
			_title.Text = _hammer ? _tier : _twig ? Local( "Twig", "Gravetos" ) : _material == "metal" ? "Metal" : Local( "Wood", "Madeira" );
			_detail.Text = _hammer ? _health : _options.Count == 0 ? Local( "No learned blueprints", "Nenhuma planta aprendida" ) : "";
		}
		_hover = index;
	}

	void Confirm( bool release )
	{
		int index = HoverIndex();
		if ( index < 0 || (release && !_options[index].Enabled) )
		{
			Close();
			return;
		}
		var option = _options[index];
		if ( !option.Enabled ) return;
		int gesture = _wheelGesture;
		ClearGesture();
		Hide();
		if ( _placementFocus != null ) _placementFocus.Focus();
		if ( !_hammer ) Send( $"/buildwheelpick {option.Number} {option.Mode}" );
		else if ( gesture == 0 ) Send( $"/buildinghammer {option.Mode}" );
		else
		{
			string action = option.Mode.Contains( ' ' ) ? option.Mode : option.Mode + " auto";
			Send( $"/buildinghammer {action} {gesture}" );
		}
	}

	void Close()
	{
		int gesture = _wheelGesture;
		ClearGesture();
		Hide();
		if ( _placementFocus != null ) _placementFocus.Focus();
		Send( !_hammer ? "/buildwheelclose" : gesture == 0 ? "/buildinghammer close" : $"/buildinghammer close {gesture}" );
	}

	void OnEscape( PanelEvent e )
	{
		e.StopPropagation();
		HandleEscape();
	}

	void HandleEscape()
	{
		PauseMenu.EscConsumedAt = Time.Now;
		Input.EscapePressed = false;
		Input.Clear( "Escape" );
		_escapeFrames = 2;
		ClosePauseMenu();
		if ( _overlay != null || _gestureAction != null ) CancelGesture();
		else CancelPlacement();
	}

	void ClosePauseMenu()
	{
		if ( PauseMenu.IsPaused ) PauseMenu.CloseForFeedback();
		if ( _gameOverlay.IsPauseMenuOpen ) Game.Overlay.Close();
	}

	void UpdatePlacementFocus( bool placing )
	{
		if ( !placing )
		{
			ClearPlacementFocus();
			return;
		}
		if ( _placementFocus != null ) return;
		var root = _screen.GetPanel();
		if ( root == null ) return;
		_placementFocus = root.AddChild<Panel>();
		_placementFocus.AcceptsFocus = true;
		_placementFocus.ButtonInput = PanelInputType.Game;
		_placementFocus.Style.Set( "position: absolute; width: 1px; height: 1px; pointer-events: none;" );
		_placementFocus.AddEventListener( "onescape", OnEscape );
		if ( _overlay == null ) _placementFocus.Focus();
	}

	void CancelPlacement()
	{
		ClearPlacementFocus();
		Send( "/trianglecancel" );
	}

	void ClearPlacementFocus()
	{
		if ( _placementFocus != null ) _placementFocus.Delete( true );
		_placementFocus = null;
	}

	protected override void OnDestroy() => Reset();

	void Reset()
	{
		_escapeFrames = 0;
		_rightHandled = false;
		_bindHandled = false;
		ClearGesture();
		Hide();
		ClearPlacementFocus();
		RestoreCraftingPanels();
	}

	void Send( string command )
	{
		var player = RustPlayer.Local;
		if ( player != null ) player.RequestPluginCommand( command );
	}

	void Hide()
	{
		if ( _overlay != null ) _overlay.Delete( true );
		_overlay = null;
		_wheel = null;
		_wheelGesture = 0;
		_centerCursor = false;
		_waitForMouseMove = false;
		_hover = -1;
		_options.Clear();
	}
}
