using System;
using System.Collections.Generic;
using System.Linq;
using RustLegacy;
using Sandbox;
using Sandbox.UI;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var old in Game.ActiveScene.FindAllWithTag( "drop-item-key-local" ) ) old.Destroy();
	var gameObject = Game.ActiveScene.CreateObject();
	gameObject.Name = "Drop Item Key";
	gameObject.Flags = GameObjectFlags.NotSaved;
	gameObject.NetworkMode = NetworkMode.Never;
	gameObject.Tags.Add( "drop-item-key-local" );
	gameObject.Components.Create<DropItemKey>();
}

public class DropItemKey : Component
{
	const string DefaultKey = "Q";
	const string Disabled = "OFF";
	const string PluginKey = "PluginKey";
	InventoryScreen _inventory;
	PauseMenu _pause;
	Panel _controls;
	Button _bind;
	Button _disable;
	readonly Dictionary<string, Button> _nativeKeys = new Dictionary<string, Button>();
	string _file;
	string _key;
	bool _capturing;
	bool _waitForRelease;
	bool _keyWasDown;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || Game.IsMainMenuVisible )
		{
			HideControls();
			return;
		}

		string file = $"legacy-drop-item-key-{player.SteamId}.txt";
		if ( _file != file )
		{
			HideControls();
			_file = file;
			_key = FileSystem.Data.FileExists( file ) ? FileSystem.Data.ReadAllText( file ).Trim() : DefaultKey;
			if ( string.IsNullOrEmpty( _key ) ) _key = DefaultKey;
		}
		if ( PauseMenu.IsPaused )
		{
			UpdateSettings();
			return;
		}
		HideControls();
		if ( player.IsDead || player.Watching || Game.IsPaused ) return;

		if ( _inventory == null || !_inventory.IsValid() ) _inventory = Scene.GetAllComponents<InventoryScreen>().FirstOrDefault();
		bool inInventory = _inventory?.Open == true && _inventory.Panel != null && Mouse.Visible;

		if ( _key == Disabled ) return;
		bool native = _key.StartsWith( PluginKey, StringComparison.Ordinal );
		bool down = native ? Input.Down( _key ) : Input.Keyboard.Down( _key );
		bool pressed = (native ? Input.Pressed( _key ) : Input.Keyboard.Pressed( _key )) && !_keyWasDown;
		_keyWasDown = down;
		if ( _waitForRelease )
		{
			if ( !down ) _waitForRelease = false;
			return;
		}
		if ( !pressed || _capturing ) return;

		var inventory = player.Inventory;
		if ( inventory == null ) return;
		int slot;
		if ( inInventory )
		{
			var hovered = HoveredCell();
			if ( hovered == null || hovered.Stack.IsEmpty ) return;
			if ( hovered.Ref.Box == InventoryScreen.Box.Loot )
			{
				player.Components.Get<PlayerLooting>()?.RequestItemAction( hovered.Ref.Slot, "drop" );
				return;
			}
			slot = hovered.Ref.Slot;
		}
		else
		{
			if ( player.UiOpen || Mouse.Visible || !string.IsNullOrEmpty( player.PlacingTool )
				|| inventory.ActiveBeltSlot < 0 || inventory.ActiveBeltSlot >= PlayerInventory.BeltSlots ) return;
			slot = inventory.ActiveSlotIndex;
		}
		if ( slot < 0 || slot >= inventory.SlotCount ) return;
		var stack = inventory.Get( slot );
		if ( stack.IsEmpty ) return;
		inventory.RequestDrop( slot, stack.Amount );
	}

	RposCell HoveredCell()
	{
		var children = _inventory.Panel.Descendants;
		if ( children.OfType<TextEntry>().Any( entry => entry.HasFocus ) ) return null;
		var cells = children.OfType<RposCell>();
		if ( cells.Any( cell => cell.Dragging ) ) return null;
		return cells.FirstOrDefault( cell => cell.Owner == _inventory && cell.IsVisible && cell.Box.Rect.IsInside( Mouse.Position ) );
	}

	void UpdateSettings()
	{
		if ( _pause == null || !_pause.IsValid() ) _pause = Scene.GetAllComponents<PauseMenu>().FirstOrDefault();
		var options = _pause?.Panel?.Descendants.FirstOrDefault( panel => panel.HasClass( "options" ) && panel.IsVisible );
		var tab = options?.Children.FirstOrDefault( panel => panel.HasClass( "tabs" ) )?.Children.FirstOrDefault( panel => panel.HasClass( "on" ) );
		bool inputTab = tab?.Children.OfType<IconPanel>().Any( icon => icon.Text == "mouse" ) == true;
		var column = inputTab ? options.Children.FirstOrDefault( panel => panel.HasClass( "columns" ) )?.Children.FirstOrDefault() : null;
		if ( _controls?.IsValid == true && _controls.Parent == column ) return;
		HideControls();
		if ( column == null ) return;

		_controls = column.AddChild<Panel>( "drop-item-key-settings" );
		_controls.Style.Set( "flex-direction: column; gap: 10px;" );
		var row = AddRow( Local( "Drop stack", "Largar pilha" ) );
		_bind = AddButton( row, "drop-item-bind", BeginCapture );
		_disable = AddButton( row, "drop-item-disable", () => SaveKey( Disabled ) );
		var native = AddRow( Local( "Server plugin key", "Tecla de plugin do servidor" ) );
		for ( int index = 1; index <= 4; index++ )
		{
			string action = PluginKey + index;
			var button = AddButton( native, $"drop-item-plugin-key-{index}", () => SaveKey( action ) );
			string key = Input.GetButtonOrigin( action, true );
			button.Text = string.IsNullOrEmpty( key ) ? index.ToString() : $"{index} · {key}";
			_nativeKeys.Add( action, button );
		}
		UpdateButtons();
	}

	Panel AddRow( string title )
	{
		var row = _controls.AddChild<Panel>( "row" );
		row.Style.Set( "flex-direction: row; align-items: center; gap: 6px; min-height: 32px;" );
		var label = row.AddChild<Label>( "label name" );
		label.Text = title;
		label.Style.Set( "width: 167px; flex-shrink: 0;" );
		return row;
	}

	Button AddButton( Panel row, string name, Action click )
	{
		var button = row.AddChild<Button>( name );
		button.FocusOnClick = false;
		button.Style.Set( "position: relative; flex-shrink: 0; height: 26px; padding: 0px 8px; background-color: #403c38; color: #eee8dd; " +
			"align-items: center; border-radius: 2px; font-size: 14px; pointer-events: all; cursor: pointer;" );
		button.AddEventListener( "onclick", e => { e.StopPropagation(); click(); } );
		return button;
	}

	void BeginCapture()
	{
		if ( _capturing ) { CancelCapture(); UpdateButtons(); return; }
		_capturing = true;
		_bind.Text = Local( "Press a key…", "Pressione uma tecla…" );
		Input.Keyboard.Capture( OnCaptured );
	}

	void OnCaptured( IReadOnlyList<string> keys )
	{
		if ( !_capturing ) return;
		_capturing = false;
		UpdateButtons();
		if ( keys == null || keys.Count == 0 ) return;
		string key = keys[0].Trim().ToUpperInvariant();
		if ( keys.Count != 1 || key == "ESCAPE" || key == "ESC" || key == "`" || key == "~" || key.StartsWith( "MOUSE" )
			|| key.Contains( "CTRL" ) || key.Contains( "CONTROL" ) || key.Contains( "SHIFT" ) || key.Contains( "ALT" ) )
		{
			_bind.Text = Local( "Choose one key", "Escolha uma tecla" );
			return;
		}
		if ( Input.Keyboard.GetBoundActions( keys ).Any( action => action.Name != "Menu" ) )
		{
			_bind.Text = Local( "Key already in use", "Tecla já em uso" );
			return;
		}
		SaveKey( key );
	}

	void SaveKey( string key )
	{
		CancelCapture();
		_key = key;
		_waitForRelease = key != Disabled;
		FileSystem.Data.WriteAllText( _file, key );
		UpdateButtons();
	}

	void UpdateButtons()
	{
		if ( _bind?.IsValid != true ) return;
		_bind.Text = _nativeKeys.TryGetValue( _key, out var native )
			? Local( "Custom key…", "Tecla personalizada…" ) : _key == Disabled ? Local( "Choose a key…", "Escolher tecla…" ) : _key;
		_disable.Text = Local( "Disable", "Desligar" );
		_disable.Style.Display = _key == Disabled ? DisplayMode.None : DisplayMode.Flex;
		foreach ( var choice in _nativeKeys )
			choice.Value.Style.Set( choice.Key == _key ? "background-color: #408b4d; color: white;" : "background-color: #403c38; color: #eee8dd;" );
	}

	void CancelCapture()
	{
		if ( !_capturing ) return;
		_capturing = false;
		Input.Keyboard.CancelCapture();
	}

	void HideControls()
	{
		CancelCapture();
		if ( _controls?.IsValid == true ) _controls.Delete( true );
		_controls = null;
		_nativeKeys.Clear();
	}

	string Local( string english, string portuguese ) => Lang.Code?.StartsWith( "pt", StringComparison.OrdinalIgnoreCase ) == true ? portuguese : english;
	protected override void OnDestroy() => HideControls();
}
