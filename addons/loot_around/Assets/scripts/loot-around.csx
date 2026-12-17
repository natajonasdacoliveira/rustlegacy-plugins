using System;
using System.Collections.Generic;
using System.Globalization;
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
	const string NearbyKey = "LootAround.nearby\t";
	const double CommandInterval = 0.17d;
	InventoryScreen _inventory;
	Panel _shelf;
	Panel _grid;
	Panel _cellRoot;
	RposCell _firstCell;
	RposCell _secondCell;
	readonly Dictionary<int, ItemIcon> _icons = new Dictionary<int, ItemIcon>();
	readonly Queue<int> _takes = new Queue<int>();
	List<string> _rows;
	string _payload;
	string _session;
	string _shelfLayout;
	string _gridLayout;
	int _tileWidth;
	int _tileHeight;
	double _nextLayout;
	double _nextCommand;
	double _nextWatch;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( _inventory == null || !_inventory.IsValid() ) _inventory = Scene.GetAllComponents<InventoryScreen>().FirstOrDefault();
		if ( player == null || player.IsDead || PauseMenu.IsPaused || _inventory?.Open != true || _inventory.Panel == null )
		{
			Close();
			return;
		}
		bool enabled = false;
		string payload = null;
		foreach ( var line in player.PluginBlocks )
		{
			if ( line.StartsWith( RangeKey ) ) enabled = true;
			else if ( line.StartsWith( NearbyKey ) ) payload = line;
		}
		if ( !enabled ) { Close(); return; }
		_session ??= Guid.NewGuid().ToString( "N" );
		double now = RealTime.NowDouble;
		SendRequest( player, now );
		bool changed = payload != _payload;
		if ( changed )
		{
			_payload = payload;
			var block = payload == null ? null : Json.Deserialize<PluginHudBlock>( payload.Substring( NearbyKey.Length ) );
			_rows = block?.Text == _session ? block.Rows : null;
		}
		if ( _rows == null || _rows.Count == 0 ) { HideShelf(); return; }
		if ( !changed && now < _nextLayout ) return;
		_nextLayout = now + 0.20d;

		var root = _inventory.Panel;
		if ( _cellRoot != root || _firstCell == null || !_firstCell.IsValid || !_firstCell.IsVisible )
		{
			_cellRoot = root;
			var cells = root.Descendants.OfType<RposCell>()
				.Where( cell => cell.Owner == _inventory && cell.Ref.Box == InventoryScreen.Box.Inv && cell.IsVisible )
				.OrderBy( cell => cell.Ref.Slot ).Take( 2 ).ToArray();
			_firstCell = cells.FirstOrDefault();
			_secondCell = cells.Skip( 1 ).FirstOrDefault();
		}
		if ( _firstCell == null || _firstCell.Box.Rect.Width < 1f ) { HideShelf(); return; }
		var firstCell = _firstCell.Box.Rect;
		var inventoryBody = _firstCell.Parent.Children.FirstOrDefault( panel => panel.HasClass( "body" ) ) ?? _firstCell.Parent;
		var body = inventoryBody.Box.Rect;
		float scale = root.ScaleFromScreen;
		int tileWidth = (int)Math.Round( firstCell.Width * scale );
		int tileHeight = (int)Math.Round( firstCell.Height * scale );
		bool create = _shelf == null || !_shelf.IsValid || _shelf.Parent != root;
		if ( create ) CreateShelf( root );
		bool resized = _tileWidth != tileWidth || _tileHeight != tileHeight;
		_tileWidth = tileWidth;
		_tileHeight = tileHeight;
		if ( changed || create ) UpdateItems();
		if ( resized )
		{
			foreach ( var icon in _icons.Values ) SizeCell( icon.Parent );
		}

		int gap = _secondCell?.IsValid == true ? Math.Max( 0, (int)Math.Round( (_secondCell.Box.Rect.Left - firstCell.Right) * scale ) ) : 10;
		Dock( root.Box.Rect, body, firstCell, scale, gap, _icons.Count );
	}

	void SendRequest( RustPlayer player, double now )
	{
		if ( now < _nextCommand ) return;
		while ( _takes.Count > 0 )
		{
			int token = _takes.Dequeue();
			if ( !_icons.ContainsKey( token ) ) continue;
			_nextCommand = now + CommandInterval;
			player.RequestPluginCommand( $"/lootaroundtake {_session} {token}" );
			return;
		}
		if ( now >= _nextWatch )
		{
			_nextWatch = now + (_rows == null ? 0.60d : 2d);
			_nextCommand = now + CommandInterval;
			player.RequestPluginCommand( $"/lootaroundview {_session}" );
		}
	}

	void CreateShelf( Panel root )
	{
		HideShelf();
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
		if ( itemCount == 0 || _tileWidth <= 0 ) { HideShelf(); return; }
		int width = (int)Math.Round( body.Width * scale );
		int left = (int)Math.Round( (body.Left - viewport.Left) * scale );
		int padding = Math.Max( 6, (int)Math.Round( (firstCell.Left - body.Left) * scale ) );
		int topOfInventory = (int)Math.Round( (body.Top - viewport.Top) * scale );
		int columns = Math.Max( 1, (width - 2 * padding + gap) / (_tileWidth + gap) );
		int rows = Math.Min( 2, (itemCount + columns - 1) / columns );
		int gridHeight = Math.Min( rows * _tileHeight + (rows - 1) * gap, topOfInventory - 52 );
		if ( gridHeight <= 0 ) { HideShelf(); return; }
		string grid = $"height: {gridHeight}px; gap: {gap}px;";
		string shelf = $"left: {left}px; top: {topOfInventory - gridHeight - 52}px; width: {width}px; padding: 10px {padding}px;";
		if ( _gridLayout != grid ) _grid.Style.Set( _gridLayout = grid );
		if ( _shelfLayout != shelf ) _shelf.Style.Set( _shelfLayout = shelf );
	}

	void UpdateItems()
	{
		var seen = new HashSet<int>();
		foreach ( var row in _rows )
		{
			var fields = row.Split( '|' );
			if ( fields.Length != 9 || !int.TryParse( fields[0], out int token ) || !int.TryParse( fields[1], out int amount )
				|| !int.TryParse( fields[2], out int item ) || !int.TryParse( fields[3], out int data ) || !int.TryParse( fields[4], out int variant )
				|| !float.TryParse( fields[5], NumberStyles.Float, CultureInfo.InvariantCulture, out float wear )
				|| !float.TryParse( fields[6], NumberStyles.Float, CultureInfo.InvariantCulture, out float maxWear )
				|| !int.TryParse( fields[7], out int mods ) || !int.TryParse( fields[8], out int modSlotRoll ) ) continue;
			var stack = new ItemStack( item, amount, data ) { Variant = variant, Wear = wear, MaxWear = maxWear, Mods = (WeaponModFlags)mods, ModSlotRoll = modSlotRoll };
			if ( stack.IsEmpty || stack.Definition == null ) continue;
			seen.Add( token );
			if ( !_icons.TryGetValue( token, out var icon ) ) _icons[token] = icon = AddItem( token );
			if ( !icon.Stack.Equals( stack ) ) icon.Stack = stack;
		}
		foreach ( int token in _icons.Keys.Where( token => !seen.Contains( token ) ).ToArray() )
		{
			_icons[token].Parent.Delete( true );
			_icons.Remove( token );
		}
	}

	ItemIcon AddItem( int token )
	{
		var cell = _grid.AddChild<Panel>( "loot-around-slot" );
		cell.Style.Set( "flex-shrink: 0; background-color: #1e1e1e; cursor: pointer;" );
		SizeCell( cell );
		var icon = cell.AddChild<ItemIcon>();
		icon.Style.Set( "width: 100%; height: 100%; pointer-events: none;" );
		cell.AddEventListener( "onclick", e =>
		{
			e.StopPropagation();
			if ( !_takes.Contains( token ) ) _takes.Enqueue( token );
		} );
		return icon;
	}

	void SizeCell( Panel cell ) => cell.Style.Set( $"width: {_tileWidth}px; height: {_tileHeight}px;" );

	void HideShelf()
	{
		if ( _shelf != null && _shelf.IsValid ) _shelf.Delete( true );
		_shelf = null;
		_grid = null;
		_shelfLayout = null;
		_gridLayout = null;
		_icons.Clear();
	}

	void Close()
	{
		if ( _session == null ) return;
		_session = null;
		_payload = null;
		_rows = null;
		_cellRoot = null;
		_firstCell = null;
		_secondCell = null;
		_takes.Clear();
		_nextWatch = 0;
		_nextLayout = 0;
		HideShelf();
	}

	protected override void OnDestroy() => Close();
}
