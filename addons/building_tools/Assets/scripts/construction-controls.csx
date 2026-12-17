using System;
using System.Collections.Generic;
using Sandbox;
using Sandbox.UI;
using RustLegacy;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "building-tools-controls-local" ) )
		existing.Destroy();

	var toolsObject = Game.ActiveScene.CreateObject();
	toolsObject.Name = "BuildingTools Controls";
	toolsObject.Tags.Add( "building-tools-controls-local" );
	toolsObject.NetworkMode = NetworkMode.Never;
	toolsObject.Flags = GameObjectFlags.NotSaved;
	var toolsScreen = toolsObject.Components.Create<ScreenPanel>();
	toolsScreen.ZIndex = 120;
	toolsObject.Components.Create<ConstructionControls>();
}

public class ConstructionOption
{
	public int Number { get; set; }
	public string Label { get; set; }
	public string Note { get; set; }
	public string Mode { get; set; }
	public string Item { get; set; }
	public bool Enabled { get; set; }
	public List<Panel> Sectors { get; set; } = new List<Panel>();
}

public class ConstructionControls : Component
{
	const string BlockKey = "BuildingTools.plan\t";
	const string BindKey = "BuildingTools.bind\t";
	const string CraftingKey = "BuildingTools.crafting\t";
	const string HammerKey = "BuildingTools.hammer\t";
	const string HammerHealthKey = "BuildingTools.hammer-health\t";
	const string FoundationSnapKey = "SnapAssist.foundation-snap\t";
	const string IconDirectory = "legacy_construction/";
	const string PlacementCursor = "models/triangular_building/cursor.vmdl";
	// Rust Legacy discards plugin commands less than 150 ms after the previous command.
	const double CommandInterval = 0.16d;
	const double HammerSwingSeconds = 0.75d;
	int Radius => _hammer ? 170 : 246;
	int RingRadius => Radius - 5;
	int InnerRadius => _hammer ? 59 : 74;
	int IconSize => _hammer ? 47 : 68;
	int IconRadius => (InnerRadius + RingRadius) / 2;
	readonly List<ConstructionOption> _options = new List<ConstructionOption>();
	readonly Queue<string> _commands = new Queue<string>();
	readonly Dictionary<Panel, DisplayMode?> _hiddenCraftPanels = new Dictionary<Panel, DisplayMode?>();
	readonly Game.Overlay _gameOverlay = new Game.Overlay();
	object _actionWheelGeometry;
	object _pointer;
	ScreenPanel _screen;
	Panel _overlay;
	Panel _placementFocus;
	Panel _targetHealth;
	Panel _targetHealthFill;
	Label _targetHealthLabel;
	Label _foundationSnapHint;
	Panel _wheel;
	Label _title;
	Label _detail;
	Texture _wheelGrain;
	string _lastPayload;
	string _healthPayload;
	string _displayedHealthPayload;
	bool _twig;
	bool _hammer;
	string _tier;
	string _health;
	int _hover = -1;
	int _rememberedIndex = -1;
	int _escapeFrames;
	string _lastBindPayload;
	string _buildBind;
	string _lastSnapPayload;
	string _snapBind;
	string _snapStatus;
	bool _snapHintDirty;
	bool _holdAvailable;
	string _gestureAction;
	string _gestureItem;
	int _gestureSequence;
	int _wheelGesture;
	int _centeredGesture;
	bool _centerCursor;
	bool _rightHandled;
	bool _bindHandled;
	bool _hideBuildingRecipes;
	double _nextCraftCheck;
	double _nextCommandAt;
	double _nextHammerSwingAt;

	protected override void OnStart()
	{
		_screen = Components.Get<ScreenPanel>();
		_rightHandled = Input.Down( "Attack2" );
		_wheelGrain = Texture.Load( IconPath( "wheel_grain" ) );
	}

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || player.IsDead )
		{
			Reset();
			_lastPayload = null;
			return;
		}
		SendNext( player );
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
		bool plan = held == "Building Plan";
		bool paused = PauseMenu.IsPaused || Game.IsPaused || Game.IsMainMenuVisible;
		UpdateFoundationSnapHint( plan && !paused && !player.UiOpen );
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

		UpdateTargetHealth( held == "Building Hammer" && !paused && !player.UiOpen && _overlay == null && _gestureAction == null && !Mouse.Visible );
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
		}
		else if ( _overlay == null && !paused && !Mouse.Visible )
		{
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
			else if ( plan && !player.UiOpen && !player.ClickClosedUi && _snapBind != null && _snapBind != _buildBind && Input.Pressed( _snapBind ) )
			{
				Send( "/snap plan" );
			}
			else if ( hammer && !placing && !player.UiOpen && !player.ClickClosedUi )
			{
				bool pressed = Input.Pressed( "Attack1" );
				bool repeat = Input.Down( "Attack1" ) && _commands.Count == 0 && RealTime.NowDouble >= _nextCommandAt;
				if ( (pressed || repeat) && SwingHammer( player ) ) Send( "/buildinghammer hit" );
			}
			else if ( plan && placing && ServerConfig.InventoryComfort && !player.UiOpen && !player.ClickClosedUi )
			{
				// The game reserves scroll for stock placement. The plan cursor uses its own snap resolver.
				int step = -Math.Sign( Input.MouseWheel.y );
				if ( step != 0 )
				{
					int slots = PlayerInventory.BeltSlots;
					player.Inventory.ActiveBeltSlot = (player.Inventory.ActiveBeltSlot + step + slots) % slots;
				}
			}
		}

		if ( _overlay == null ) return;
		if ( _centerCursor )
		{
			var box = _wheel.Box.Rect;
			if ( _pointer.Center( box.Center, box.Width ) )
			{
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
		int hovered = HoverIndex();
		SetHighlight( hovered >= 0 ? hovered : _rememberedIndex );
	}

	bool SwingHammer( RustPlayer player )
	{
		double now = RealTime.NowDouble;
		if ( now < _nextHammerSwingAt ) return false;
		_nextHammerSwingAt = now + HammerSwingSeconds;
		player.Components.Get<PlayerTools>()?.PreviewSequence( "attack1", 0f );
		return true;
	}

	void ReadHud( RustPlayer player )
	{
		string build = null;
		string hammer = null;
		string bind = null;
		string snap = null;
		_hideBuildingRecipes = false;
		_healthPayload = null;
		foreach ( var line in player.PluginBlocks )
		{
			if ( line.StartsWith( HammerKey ) ) hammer = line.Substring( HammerKey.Length );
			else if ( line.StartsWith( HammerHealthKey ) ) _healthPayload = line.Substring( HammerHealthKey.Length );
			else if ( line.StartsWith( BlockKey ) ) build = line.Substring( BlockKey.Length );
			else if ( line.StartsWith( BindKey ) ) bind = line.Substring( BindKey.Length );
			else if ( line.StartsWith( FoundationSnapKey ) ) snap = line.Substring( FoundationSnapKey.Length );
			else if ( line.StartsWith( CraftingKey ) ) _hideBuildingRecipes = true;
		}

		if ( bind != _lastBindPayload )
		{
			_lastBindPayload = bind;
			_snapHintDirty = true;
			var config = bind == null ? null : Json.Deserialize<PluginHudBlock>( bind );
			_holdAvailable = config != null;
			_buildBind = config != null && int.TryParse( config.Text, out var slot ) && slot >= 1 && slot <= 4 ? $"PluginKey{slot}" : null;
		}
		if ( snap != _lastSnapPayload )
		{
			_lastSnapPayload = snap;
			_snapHintDirty = true;
			var block = snap == null ? null : Json.Deserialize<PluginHudBlock>( snap );
			var values = block?.Text?.Split( '|' );
			_snapStatus = values?.Length == 2 ? values[1] : null;
			_snapBind = values?.Length == 2 && int.TryParse( values[0], out var slot ) && slot >= 1 && slot <= 4 ? $"PluginKey{slot}" : null;
		}

		string payload = _gestureItem == "Building Hammer" ? hammer : _gestureAction != null ? build : hammer ?? build;
		if ( payload == _lastPayload ) return;
		_lastPayload = payload;
		if ( payload == null && _wheelGesture != 0 ) ClearGesture();
		Hide();
		if ( payload != null ) Show( payload );
	}

	void UpdateFoundationSnapHint( bool visible )
	{
		if ( !visible || string.IsNullOrEmpty( _snapStatus ) )
		{
			if ( _foundationSnapHint?.IsValid == true ) _foundationSnapHint.Delete( true );
			_foundationSnapHint = null;
			return;
		}
		if ( _foundationSnapHint?.IsValid != true )
		{
			var root = _screen.GetPanel();
			if ( root == null ) return;
			_foundationSnapHint = root.AddChild<Label>( "building-foundation-snap" );
			_foundationSnapHint.Style.Set( "position: absolute; left: 50%; bottom: 124px; transform: translateX(-50%); padding: 5px 10px; " +
				"font-size: 15px; font-weight: 700; color: #fff6e8; background-color: #13181bf5; border: 1px solid #ffffff30; " +
				"border-radius: 4px; pointer-events: none;" );
		}
		else if ( !_snapHintDirty ) return;
		_snapHintDirty = false;
		string key = _snapBind != null && _snapBind != _buildBind ? Input.GetButtonOrigin( _snapBind, true ) : null;
		string text = string.IsNullOrEmpty( key ) ? _snapStatus : $"[{key}]  {_snapStatus}";
		if ( _foundationSnapHint.Text != text ) _foundationSnapHint.Text = text;
	}

	void UpdateTargetHealth( bool visible )
	{
		if ( !visible || _healthPayload == null ) { HideTargetHealth(); return; }
		if ( _targetHealth != null && _targetHealth.IsValid && _displayedHealthPayload == _healthPayload ) return;
		var block = Json.Deserialize<PluginHudBlock>( _healthPayload );
		var values = block?.Text?.Split( '|' );
		if ( values == null || values.Length != 2 || !int.TryParse( values[0], out var value )
			|| !int.TryParse( values[1], out var maximum ) || maximum <= 0 )
		{
			HideTargetHealth();
			return;
		}
		if ( _targetHealth == null || !_targetHealth.IsValid )
		{
			var root = _screen.GetPanel();
			if ( root == null ) return;
			_targetHealth = root.AddChild<Panel>( "building-hammer-health" );
			_targetHealth.Style.Set( "position: absolute; left: 50%; top: 50%; margin-left: -64px; margin-top: 26px; " +
				"width: 128px; padding: 4px 8px 6px 8px; gap: 4px; flex-direction: column; align-items: center; " +
				"background-color: #13181bf5; border: 1px solid #ffffff30; border-radius: 4px; pointer-events: none;" );
			_targetHealthLabel = MakeLabel( _targetHealth, "", "font-size: 14px; font-weight: 800; color: #fff6e8;" );
			var track = _targetHealth.AddChild<Panel>();
			track.Style.Set( "width: 100%; height: 4px; background-color: #ffffff30; border-radius: 2px; overflow: hidden; pointer-events: none;" );
			_targetHealthFill = track.AddChild<Panel>();
			_targetHealthFill.Style.Set( "height: 100%; border-radius: 2px; pointer-events: none;" );
		}
		_displayedHealthPayload = _healthPayload;
		int percent = (int)Math.Round( Math.Clamp( (float)value / maximum, 0f, 1f ) * 100f );
		_targetHealthLabel.Text = $"{value} / {maximum} {Local( "HP", "PV" )}";
		_targetHealthFill.Style.Set( "width", $"{percent}%" );
		_targetHealthFill.Style.Set( "background-color", percent <= 25 ? "#ef8b73" : percent <= 60 ? "#f0c476" : "#bdde94" );
	}

	void HideTargetHealth()
	{
		if ( _targetHealth != null && _targetHealth.IsValid ) _targetHealth.Delete( true );
		_targetHealth = null;
		_displayedHealthPayload = null;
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
		_gestureSequence++;
		Send( item == "Building Hammer" ? $"/buildinghammer menu {_gestureSequence}" : $"/buildingplanhold {_gestureSequence}" );
	}

	void CancelGesture()
	{
		if ( _overlay != null )
		{
			Close();
			return;
		}
		if ( _gestureAction != null )
			Send( _gestureItem == "Building Hammer" ? $"/buildinghammer close {_gestureSequence}" : "/buildingplanclose" );
		ClearGesture();
	}

	void ClearGesture()
	{
		_gestureAction = null;
		_gestureItem = null;
	}

	void Show( string payload )
	{
		var data = Json.Deserialize<PluginHudBlock>( payload );
		if ( data == null || data.Text == null || data.Rows == null ) return;
		var header = data.Text.Split( '|' );
		if ( header.Length < 3 || header.Length > 7 ) return;
		bool hammer = header[0] == "hammer" && (header.Length == 4 || header.Length == 5);
		if ( !hammer && header[0] != "plan" ) return;
		int gestureIndex = hammer ? 4 : 5;
		int gesture = 0;
		if ( header.Length > gestureIndex ) int.TryParse( header[gestureIndex], out gesture );
		if ( gesture > 0 && (_gestureAction == null || gesture != _gestureSequence
			|| hammer != (_gestureItem == "Building Hammer")) )
		{
			if ( hammer ) Send( $"/buildinghammer close {gesture}" );
			else if ( _gestureAction == null ) Send( "/buildingplanclose" );
			return;
		}
		_hammer = hammer;
		_wheelGesture = gesture;
		_centerCursor = gesture == 0 || gesture != _centeredGesture;
		_twig = !_hammer && header.Length >= 5 && header[4] == "twig";
		_tier = _hammer ? header[2] : null;
		_health = _hammer ? header[3] : null;
		_actionWheelGeometry = Game.Scripting.Globals.Get<object>( "rustlegacy.actionwheel.geometry-v1", null );
		if ( _actionWheelGeometry == null ) return;
		_pointer = _actionWheelGeometry.CreatePointer();
		_centerCursor = true;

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
			_options.Add( new ConstructionOption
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
		_rememberedIndex = -1;
		if ( _twig && header.Length == 7 && int.TryParse( header[6], out var remembered ) )
			_rememberedIndex = _options.FindIndex( option => option.Number == remembered );
		SetHighlight( _rememberedIndex );
	}

	string Local( string english, string portuguese ) =>
		Lang.Code?.StartsWith( "pt", StringComparison.OrdinalIgnoreCase ) == true ? portuguese : english;

	void AddSectors( ConstructionOption option, int index )
	{
		int sections = (8 + _options.Count - 1) / _options.Count;
		List<string> polygons = _actionWheelGeometry.SectorPolygons( Radius, RingRadius, InnerRadius, index, _options.Count, sections );
		foreach ( var polygon in polygons )
		{
			var sector = _wheel.AddChild<Panel>();
			sector.Style.Set( $"position: absolute; left: 0; top: 0; width: {Radius * 2}px; height: {Radius * 2}px; " +
				$"border-shape: {polygon}; background-size: cover; pointer-events: none;" );
			if ( _wheelGrain != null && !_wheelGrain.IsError ) sector.Style.SetBackgroundImage( _wheelGrain );
			option.Sectors.Add( sector );
		}
	}

	string IconPath( string icon ) => $"ui/icons/{IconDirectory}{icon}.png";

	void AddPieceIcon( ConstructionOption option, int index )
	{
		Texture texture = null;
		bool repair = _hammer && option.Mode == "repair";
		bool remove = _hammer && option.Mode == "remove";
		bool rotate = _hammer && option.Mode == "rotate";
		if ( repair ) texture = Texture.Load( IconPath( "repair_wrench" ) );
		if ( _twig )
		{
			var icons = Game.Scripting.Globals.Get<Dictionary<int, Texture>>( "rustlegacy.buildingtools.twig-icons", null );
			if ( icons != null ) icons.TryGetValue( option.Number, out texture );
		}
		if ( texture == null && option.Number >= 17 )
		{
			string shape = option.Number == 17 || option.Number == 19 ? "foundation" : "roof";
			string model = option.Number >= 19 ? "metal_" + shape : shape;
			texture = Texture.Load( IconPath( "triangle_" + model ) );
		}
		else if ( texture == null && !string.IsNullOrEmpty( option.Item ) )
		{
			var iconPath = ItemDatabase.Find( option.Item )?.IconPath;
			if ( !string.IsNullOrEmpty( iconPath ) ) texture = Texture.Load( iconPath );
		}
		double angle = _actionWheelGeometry.SectorAngle( index, _options.Count );
		int left = Radius + (int)Math.Round( Math.Sin( angle ) * IconRadius ) - IconSize / 2;
		int top = Radius - (int)Math.Round( Math.Cos( angle ) * IconRadius ) - IconSize / 2;
		if ( remove || rotate )
		{
			var icon = _wheel.AddChild<IconPanel>();
			icon.Text = remove ? "delete" : option.Label.Contains( "120" ) ? "rotate_right" : "rotate_90_degrees_ccw";
			icon.Style.Set( $"position: absolute; left: {left}px; top: {top - (remove ? 8 : 0)}px; width: {IconSize}px; height: {IconSize}px; " +
				"align-items: center; justify-content: center; font-size: 32px; color: #fff3db; pointer-events: none;" );
		}
		if ( repair || remove )
			MakeLabel( _wheel, option.Label, $"position: absolute; left: {left - 21}px; top: {top + IconSize - 5}px; width: {IconSize + 42}px; " +
				"justify-content: center; text-align: center; font-size: 15px; font-weight: 800; color: #fff3db; text-shadow: 0px 1px 3px #171511;" );
		if ( texture == null || !texture.IsValid() || texture.IsError ) return;
		var image = _wheel.AddChild<Panel>();
		image.Style.Set( $"position: absolute; left: {left}px; top: {top - (repair ? 8 : 0)}px; width: {IconSize}px; height: {IconSize}px; " +
			"background-size: contain; background-repeat: no-repeat; background-position: center; pointer-events: none; " +
			"filter: brightness(155%) border-wrap(1.5px, #f7e1bc);" );
		image.Style.SetBackgroundImage( texture );
		if ( !option.Enabled ) image.Style.Opacity = _hammer ? 0.82f : 0.6f;
	}

	Label MakeLabel( Panel parent, string text, string style )
	{
		var label = parent.AddChild<Label>();
		label.Text = text;
		label.Style.Set( style + "pointer-events: none;" );
		return label;
	}

	int HoverIndex( bool ringOnly = false, bool release = false )
	{
		if ( _options.Count == 0 || _wheel == null || _pointer == null ) return -1;
		var box = _wheel.Box.Rect;
		int outer = (ringOnly || _wheelGesture == 0) ? RingRadius : 0;
		return release ? _pointer.Release( box.Center, box.Width, Radius, _options.Count, InnerRadius, outer )
			: _pointer.Point( box.Center, box.Width, Radius, _options.Count, InnerRadius, outer );
	}

	void SetSectorColor( int index, bool active )
	{
		var option = _options[index];
		string background = index % 2 == 0 ? "#151b24" : "#252e39";
		if ( active ) background = option.Enabled ? (option.Mode == "remove" ? "#843d32" : "#825325") : "#38383a";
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
			_title.Text = _hammer ? _tier : Local( "Twig", "Gravetos" );
			_detail.Text = _hammer ? _health : _options.Count == 0 ? Local( "No learned blueprints", "Nenhuma planta aprendida" ) : "";
		}
		_hover = index;
	}

	void Confirm( bool release )
	{
		int index = HoverIndex( false, release );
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
		if ( !_hammer ) Send( $"/buildingplanpick {option.Number}" );
		else
		{
			if ( option.Mode == "repair" ) SwingHammer( RustPlayer.Local );
			if ( gesture == 0 ) { Send( $"/buildinghammer {option.Mode}" ); return; }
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
		Send( !_hammer ? "/buildingplanclose" : gesture == 0 ? "/buildinghammer close" : $"/buildinghammer close {gesture}" );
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
		_commands.Clear();
		ClearGesture();
		Hide();
		HideTargetHealth();
		UpdateFoundationSnapHint( false );
		ClearPlacementFocus();
		RestoreCraftingPanels();
	}

	void Send( string command )
	{
		var player = RustPlayer.Local;
		if ( player == null ) return;
		_commands.Enqueue( command );
		SendNext( player );
	}

	void SendNext( RustPlayer player )
	{
		double now = RealTime.NowDouble;
		if ( _commands.Count == 0 || now < _nextCommandAt ) return;
		_nextCommandAt = now + CommandInterval;
		player.RequestPluginCommand( _commands.Dequeue() );
	}

	void Hide()
	{
		if ( _pointer != null ) _pointer.Cancel();
		_pointer = null;
		if ( _overlay != null ) _overlay.Delete( true );
		_overlay = null;
		_wheel = null;
		_wheelGesture = 0;
		_centerCursor = false;
		_hover = -1;
		_rememberedIndex = -1;
		_options.Clear();
	}
}
