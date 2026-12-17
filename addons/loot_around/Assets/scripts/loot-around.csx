using System;
using System.Collections.Generic;
using System.Linq;
using RustLegacy;
using Sandbox;
using Sandbox.UI;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var old in Game.ActiveScene.FindAllWithTag( "loot-around-local" ) ) old.Destroy();
	var gameObject = Game.ActiveScene.CreateObject();
	gameObject.Name = "Loot Around";
	gameObject.Flags = GameObjectFlags.NotSaved;
	gameObject.NetworkMode = NetworkMode.Never;
	gameObject.Tags.Add( "loot-around-local" );
	gameObject.Components.Create<LootAroundInventory>();
}

public class LootAroundInventory : Component
{
	const string RangeKey = "LootAround.range\t";
	InventoryScreen _inventory;
	Panel _shelf;
	Panel _grid;
	List<LootAroundTile> _items;
	int _tileWidth;
	int _tileHeight;
	double _nextRefresh;
	double _nextClick;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( _inventory == null || !_inventory.IsValid() ) _inventory = Scene.GetAllComponents<InventoryScreen>().FirstOrDefault();
		if ( player == null || player.IsDead || PauseMenu.IsPaused || _inventory?.Open != true || _inventory.Panel == null )
		{
			Hide();
			return;
		}
		if ( RealTime.NowDouble < _nextRefresh ) return;
		_nextRefresh = RealTime.NowDouble + 0.20d;
		var rangeBlock = player.PluginBlocks.FirstOrDefault( block => block.StartsWith( RangeKey ) );
		if ( rangeBlock == null ) { Hide(); return; }
		var config = Json.Deserialize<PluginHudBlock>( rangeBlock.Substring( RangeKey.Length ) );
		if ( config == null || !int.TryParse( config.Text, out var range ) ) { Hide(); return; }
		var eye = player.Controller.EyePosition;
		var nearby = Scene.GetAllComponents<LootSack>()
			.Where( bag => bag.IsDropBag && bag.Components.Get<ItemContainer>()?.IsEmpty == false && !Rooms.Apart( player.GameObject, bag.GameObject ) )
			.Where( bag => (bag.WorldPosition + Vector3.Up * 6f - eye).LengthSquared <= range * range )
			.Where( bag => !Scene.Trace.Ray( eye, bag.WorldPosition + Vector3.Up * 6f ).IgnoreGameObjectHierarchy( player.GameObject ).IgnoreGameObjectHierarchy( bag.GameObject ).Run().Hit )
			.OrderBy( bag => (bag.WorldPosition - eye).LengthSquared ).ToArray();
		if ( nearby.Length == 0 ) { Hide(); return; }

		var root = _inventory.Panel;
		var cells = root.Descendants.OfType<RposCell>()
			.Where( cell => cell.Owner == _inventory && cell.Ref.Box == InventoryScreen.Box.Inv && cell.IsVisible )
			.OrderBy( cell => cell.Ref.Slot ).Take( 2 ).ToArray();
		if ( cells.Length == 0 || cells[0].Box.Rect.Width < 1f ) { Hide(); return; }
		var firstCell = cells[0].Box.Rect;
		var inventoryBody = cells[0].Parent.Children.FirstOrDefault( panel => panel.HasClass( "body" ) ) ?? cells[0].Parent;
		var body = inventoryBody.Box.Rect;
		float scale = root.ScaleFromScreen;
		int tileWidth = (int)Math.Round( firstCell.Width * scale );
		int tileHeight = (int)Math.Round( firstCell.Height * scale );
		var items = GroupItems( player.Inventory, nearby );
		if ( items.Count == 0 ) { Hide(); return; }
		if ( _shelf == null || !_shelf.IsValid || _shelf.Parent != root ) CreateShelf( root );
		if ( ItemsChanged( items ) || _tileWidth != tileWidth || _tileHeight != tileHeight )
		{
			_items = items;
			_tileWidth = tileWidth;
			_tileHeight = tileHeight;
			_grid.DeleteChildren( true );
			foreach ( var tile in items ) AddItem( player, tile );
		}

		int gap = cells.Length > 1 ? Math.Max( 0, (int)Math.Round( (cells[1].Box.Rect.Left - firstCell.Right) * scale ) ) : 10;
		Dock( root.Box.Rect, body, firstCell, scale, gap, items.Count );
	}

	bool ItemsChanged( List<LootAroundTile> items )
	{
		if ( _items == null || _items.Count != items.Count ) return true;
		for ( int i = 0; i < items.Count; i++ )
			if ( items[i].Bag != _items[i].Bag || items[i].Slot != _items[i].Slot || !items[i].Stack.Equals( _items[i].Stack ) )
				return true;
		return false;
	}

	void CreateShelf( Panel root )
	{
		Hide();
		_shelf = root.AddChild<Panel>( "loot-around" );
		_shelf.Style.Set( "position: absolute; flex-direction: column; background-color: #2d2b2b; pointer-events: all;" );
		var title = _shelf.AddChild<Label>();
		title.Text = Lang.Code?.StartsWith( "pt" ) == true ? "ITENS POR PERTO" : "NEARBY ITEMS";
		title.Style.Set( "height: 24px; flex-shrink: 0; color: white; font-size: 18px; pointer-events: none;" );
		_grid = _shelf.AddChild<Panel>( "loot-around-grid" );
		_grid.Style.Set( "flex-direction: row; flex-wrap: wrap; align-content: flex-start; overflow-y: scroll; overflow-x: hidden;" );
	}

	void Dock( Rect viewport, Rect body, Rect firstCell, float scale, int gap, int itemCount )
	{
		int width = (int)Math.Round( body.Width * scale );
		int left = (int)Math.Round( (body.Left - viewport.Left) * scale );
		int padding = Math.Max( 6, (int)Math.Round( (firstCell.Left - body.Left) * scale ) );
		int topOfInventory = (int)Math.Round( (body.Top - viewport.Top) * scale );
		int columns = Math.Max( 1, (width - 2 * padding + gap) / (_tileWidth + gap) );
		int rows = Math.Min( 2, (itemCount + columns - 1) / columns );
		int gridHeight = Math.Min( rows * _tileHeight + (rows - 1) * gap, topOfInventory - 52 );
		if ( gridHeight <= 0 ) { Hide(); return; }
		_grid.Style.Set( $"height: {gridHeight}px; gap: {gap}px;" );
		_shelf.Style.Set( $"left: {left}px; top: {topOfInventory - gridHeight - 52}px; width: {width}px; padding: 10px {padding}px;" );
	}

	List<LootAroundTile> GroupItems( PlayerInventory inventory, LootSack[] bags )
	{
		var tiles = new List<LootAroundTile>();
		var grouped = new Dictionary<ItemStack, LootAroundTile>();
		foreach ( var bag in bags )
		{
			var contents = bag.Components.Get<ItemContainer>();
			for ( int slot = 0; slot < contents.SlotCount; slot++ )
			{
				var stack = contents.Get( slot );
				if ( stack.IsEmpty || stack.Definition == null ) continue;
				bool stackable = inventory.StackLimit( stack.Definition ) > 1;
				var item = stack.WithAmount( 1 );
				if ( stackable && grouped.TryGetValue( item, out var existing ) )
				{
					existing.Stack = existing.Stack.WithAmount( existing.Stack.Amount + stack.Amount );
					continue;
				}
				var tile = new LootAroundTile { Stack = stack, Bag = bag.GameObject.Id, Slot = slot };
				tiles.Add( tile );
				if ( stackable ) grouped.Add( item, tile );
			}
		}
		return tiles;
	}

	void AddItem( RustPlayer player, LootAroundTile tile )
	{
		var cell = _grid.AddChild<Panel>( "loot-around-slot" );
		cell.Style.Set( $"width: {_tileWidth}px; height: {_tileHeight}px; flex-shrink: 0; background-color: #1e1e1e; cursor: pointer;" );
		var icon = cell.AddChild<ItemIcon>();
		icon.Stack = tile.Stack;
		icon.Style.Set( "width: 100%; height: 100%; pointer-events: none;" );
		cell.AddEventListener( "onclick", e =>
		{
			e.StopPropagation();
			if ( RealTime.NowDouble < _nextClick ) return;
			_nextClick = RealTime.NowDouble + 0.17d;
			player.RequestPluginCommand( $"/lootaround {tile.Bag} {tile.Slot} {tile.Stack.ItemId} {tile.Stack.Variant}" );
		} );
	}

	void Hide()
	{
		if ( _shelf != null && _shelf.IsValid ) _shelf.Delete( true );
		_shelf = null;
		_grid = null;
		_items = null;
	}

	protected override void OnDestroy() => Hide();
}

public class LootAroundTile
{
	public ItemStack Stack { get; set; }
	public Guid Bag { get; set; }
	public int Slot { get; set; }
}
