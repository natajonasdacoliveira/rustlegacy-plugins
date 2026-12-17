using System.Linq;
using RustLegacy;
using Sandbox;
using Sandbox.UI;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var old in Game.ActiveScene.FindAllWithTag( "hotbar-swap-local" ) ) old.Destroy();
	var gameObject = Game.ActiveScene.CreateObject();
	gameObject.Name = "Hotbar Swap";
	gameObject.Flags = GameObjectFlags.NotSaved;
	gameObject.NetworkMode = NetworkMode.Never;
	gameObject.Tags.Add( "hotbar-swap-local" );
	gameObject.Components.Create<HotbarSwapKeys>();
}

public class HotbarSwapKeys : Component
{
	InventoryScreen _inventory;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || player.IsDead || PauseMenu.IsPaused || !Mouse.Visible ) return;
		if ( _inventory == null || !_inventory.IsValid() ) _inventory = Scene.GetAllComponents<InventoryScreen>().FirstOrDefault();
		if ( _inventory?.Open != true || _inventory.Panel == null ) return;
		int to = -1;
		for ( int i = 1; i <= PlayerInventory.BeltSlots; i++ )
			if ( Input.Pressed( $"Slot{i}" ) || Input.Keyboard.Pressed( i.ToString() ) ) { to = PlayerInventory.BeltStart + i - 1; break; }
		if ( to < 0 || _inventory.Panel.Descendants.OfType<TextEntry>().Any( entry => entry.HasFocus ) ) return;
		var position = Mouse.Position;
		var cell = _inventory.Panel.Descendants.OfType<RposCell>().FirstOrDefault( slot => slot.IsVisible && slot.Box.Rect.IsInside( position ) );
		if ( cell == null || cell.Dragging || cell.Owner != _inventory ) return;
		var inventory = player.Inventory;
		var slotRef = cell.Ref;
		int from = slotRef.Slot;
		if ( slotRef.Box != InventoryScreen.Box.Inv || from < 0 || from >= inventory.SlotCount || from == to ) return;
		var stack = inventory.Get( from );
		if ( !stack.IsEmpty ) inventory.RequestMove( from, to, stack.Amount );
		else if ( !inventory.Get( to ).IsEmpty ) inventory.RequestMove( to, from, inventory.Get( to ).Amount );
	}
}
