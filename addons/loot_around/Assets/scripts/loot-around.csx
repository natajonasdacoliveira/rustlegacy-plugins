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
	Panel _list;
	string _lastItems;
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
			.OrderBy( bag => (bag.WorldPosition - eye).LengthSquared ).Take( 12 ).ToArray();
		if ( nearby.Length == 0 ) { Hide(); return; }
		string fingerprint = string.Join( ";", nearby.Select( bag => $"{bag.GameObject.Id}:{bag.Components.Get<ItemContainer>().Revision}" ) );
		if ( _list != null && _list.IsValid && _list.Parent == _inventory.Panel && _lastItems == fingerprint ) return;
		Hide();
		_lastItems = fingerprint;
		_list = _inventory.Panel.AddChild<Panel>( "loot-around" );
		_list.Style.Set( "position: absolute; right: 18px; top: 22%; width: 226px; max-height: 52%; overflow: scroll; " +
			"padding: 8px; flex-direction: column; gap: 4px; background-color: #181b1ff5; border: 1px solid #bba88955; pointer-events: all;" );
		var title = _list.AddChild<Label>();
		title.Text = Lang.Code?.StartsWith( "pt" ) == true ? "Itens por perto" : "Nearby items";
		title.Style.Set( "color: #fff0d8; font-size: 15px; font-weight: 750; padding: 3px 5px; pointer-events: none;" );
		foreach ( var bag in nearby ) AddItem( player, bag );
	}

	void AddItem( RustPlayer player, LootSack bag )
	{
		var stack = bag.Components.Get<ItemContainer>().Get( 0 );
		if ( stack.IsEmpty || stack.Definition == null ) return;
		var row = _list.AddChild<Panel>();
		row.Style.Set( "min-height: 41px; padding: 4px 5px; align-items: center; gap: 6px; background-color: #31363e; pointer-events: all;" );
		var icon = row.AddChild<ItemIcon>();
		icon.Stack = stack;
		icon.Style.Set( "width: 34px; height: 34px; flex-shrink: 0; pointer-events: none;" );
		var label = row.AddChild<Label>();
		label.Text = stack.Definition.DisplayTitle;
		label.Style.Set( "color: #fff7ea; font-size: 14px; pointer-events: none;" );
		var id = bag.GameObject.Id;
		row.AddEventListener( "onclick", e =>
		{
			e.StopPropagation();
			if ( RealTime.NowDouble < _nextClick ) return;
			_nextClick = RealTime.NowDouble + 0.17d;
			player.RequestPluginCommand( $"/lootaround {id}" );
		} );
	}

	void Hide()
	{
		if ( _list != null && _list.IsValid ) _list.Delete( true );
		_list = null;
		_lastItems = null;
	}

	protected override void OnDestroy() => Hide();
}
