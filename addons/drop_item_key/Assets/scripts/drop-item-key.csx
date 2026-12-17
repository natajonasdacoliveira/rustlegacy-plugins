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
	InventoryScreen _inventory;
	Panel _inventoryRoot;
	Panel _controls;
	Button _bind;
	Button _disable;
	string _file;
	string _key;
	bool _capturing;
	bool _waitForRelease;
	bool _keyWasDown;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || player.IsDead || PauseMenu.IsPaused || Game.IsPaused || Game.IsMainMenuVisible )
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
		if ( _inventory == null || !_inventory.IsValid() ) _inventory = Scene.GetAllComponents<InventoryScreen>().FirstOrDefault();
		bool inInventory = _inventory?.Open == true && _inventory.Panel != null && player.OnlyInventoryOpen && Mouse.Visible;
		if ( inInventory ) EnsureControls( _inventory.Panel );
		else HideControls();

		if ( _key == Disabled ) return;
		bool down = Input.Keyboard.Down( _key );
		bool pressed = Input.Keyboard.Pressed( _key ) && !_keyWasDown;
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
		if ( inInventory ) slot = HoveredSlot();
		else
		{
			if ( player.UiOpen || Mouse.Visible || !string.IsNullOrEmpty( player.PlacingTool )
				|| inventory.ActiveBeltSlot < 0 || inventory.ActiveBeltSlot >= PlayerInventory.BeltSlots ) return;
			slot = inventory.ActiveSlotIndex;
		}
		if ( slot < 0 || slot >= inventory.SlotCount ) return;
		var stack = inventory.Get( slot );
		if ( stack.IsEmpty ) return;
		bool wholeStack = Input.Keyboard.Down( "CTRL" ) || Input.Keyboard.Down( "RCTRL" );
		inventory.RequestDrop( slot, wholeStack ? stack.Amount : 1 );
	}

	int HoveredSlot()
	{
		var children = _inventory.Panel.Descendants;
		if ( children.OfType<TextEntry>().Any( entry => entry.HasFocus ) ) return -1;
		var cells = children.OfType<RposCell>();
		if ( cells.Any( cell => cell.Dragging ) ) return -1;
		var hovered = cells.FirstOrDefault( cell => cell.Owner == _inventory && cell.IsVisible && cell.Box.Rect.IsInside( Mouse.Position ) );
		return hovered?.Ref.Box == InventoryScreen.Box.Inv ? hovered.Ref.Slot : -1;
	}

	void EnsureControls( Panel root )
	{
		if ( _controls?.IsValid == true && _inventoryRoot == root ) return;
		HideControls();
		var slot = root.Descendants.OfType<RposCell>().FirstOrDefault( cell => cell.Owner == _inventory && cell.Ref.Box == InventoryScreen.Box.Inv && cell.Ref.Slot == 0 );
		if ( slot == null ) return;
		var bar = slot.Parent.Children.FirstOrDefault( panel => panel.HasClass( "client-inventory-tools" ) );
		if ( bar == null )
		{
			bar = slot.Parent.AddChild<Panel>( "client-inventory-tools" );
			bar.Style.Set( "position: absolute; right: 19px; top: 12px; height: 28px; flex-direction: row; gap: 10px; pointer-events: none;" );
		}
		_inventoryRoot = root;
		_controls = bar.AddChild<Panel>( "drop-item-key-settings" );
		_controls.Style.Set( "flex-direction: row; flex-shrink: 0; align-items: center; gap: 2px; pointer-events: none;" );
		_bind = AddButton( "drop-item-bind", BeginCapture );
		_disable = AddButton( "drop-item-disable", () => SaveKey( Disabled ) );
		UpdateButtons();
	}

	Button AddButton( string name, Action click )
	{
		var button = _controls.AddChild<Button>( name );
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
		_bind.Text = Local( "Drop item", "Largar item" ) + "  " + (_key == Disabled ? Local( "Off", "Desligado" ) : _key);
		_disable.Text = Local( "Disable", "Desligar" );
		_disable.Style.Display = _key == Disabled ? DisplayMode.None : DisplayMode.Flex;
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
		if ( _controls?.IsValid == true )
		{
			var bar = _controls.Parent;
			_controls.Delete( true );
			if ( bar?.IsValid == true && bar.ChildrenCount == 0 ) bar.Delete( true );
		}
		_controls = null;
		_inventoryRoot = null;
	}

	string Local( string english, string portuguese ) => Lang.Code?.StartsWith( "pt", StringComparison.OrdinalIgnoreCase ) == true ? portuguese : english;
	protected override void OnDestroy() => HideControls();
}
