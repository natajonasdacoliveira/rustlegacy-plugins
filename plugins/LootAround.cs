// LootAround. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System;
using System.Collections.Generic;
using System.Linq;
using RustLegacy;
using Sandbox;

public class LootAroundConfig
{
	public float RadiusMeters { get; set; } = 3f;
}

public class LootAround : RustPlugin
{
	float _range;
	public override string Description => "Pick up nearby dropped items from the inventory.";

	public override void OnLoaded()
	{
		var config = LoadConfig<LootAroundConfig>() ?? new LootAroundConfig();
		_range = Math.Clamp( config.RadiusMeters, 1f, 5f ) * 39.3701f;
		AddTranslations( "pt", new Dictionary<string, string> { [Description] = "Recolha itens caídos por perto pelo inventário." } );
		AddCommand( "lootaround", Take, Description, false, "<bag> [slot item variant]" );
		foreach ( var player in Players ) OnPlayerConnected( player );
	}

	public override void OnPlayerConnected( RustPlayer player ) =>
		SetHud( player, "range", new PluginHudBlock { Text = ((int)_range).ToString(), Css = "display: none" } );

	public override void OnUnloaded()
	{
		foreach ( var player in Players ) RemoveHud( player, "range" );
	}

	void Take( ChatCommand command )
	{
		var player = command.Player;
		if ( player == null || player.IsDead || player.Inventory == null || Playing( player ) != "" || BodyOf( player ) != ""
			|| !Guid.TryParse( command.Arg( 0 ), out var id ) ) return;
		var bags = player.Scene.GetAllComponents<LootSack>().Where( bag => bag.IsDropBag ).ToArray();
		var bag = bags.FirstOrDefault( candidate => candidate.GameObject.Id == id );
		var contents = ReachableContents( player, bag );
		if ( contents == null ) return;

		string slotArg = command.Arg( 1 );
		bool collected;
		if ( string.IsNullOrEmpty( slotArg ) ) collected = bag.Take( player.Inventory );
		else
		{
			if ( !int.TryParse( slotArg, out var slot ) || slot < 0 || slot >= contents.SlotCount
				|| !int.TryParse( command.Arg( 2 ), out var itemId ) || !int.TryParse( command.Arg( 3 ), out var variant ) ) return;
			var stack = contents.Get( slot );
			if ( stack.IsEmpty || stack.Definition == null || stack.ItemId != itemId || stack.Variant != variant ) return;
			collected = TransferSlot( contents, slot, player.Inventory, stack );
			if ( player.Inventory.StackLimit( stack.Definition ) > 1 )
			{
				var item = stack.WithAmount( 1 );
				var point = player.Controller.EyePosition - Vector3.Up * 6f;
				var nearbyBags = bags.Where( other => other.IsValid() && (other.WorldPosition - point).LengthSquared <= _range * _range );
				foreach ( var candidate in nearbyBags.OrderBy( other => (other.WorldPosition - point).LengthSquared ) )
				{
					var source = candidate == bag && contents.IsValid() ? contents : ReachableContents( player, candidate );
					if ( source == null ) continue;
					for ( int index = 0; source.IsValid() && index < source.SlotCount; index++ )
					{
						if ( candidate == bag && index == slot ) continue;
						var nearby = source.Get( index );
						if ( nearby.WithAmount( 1 ).Equals( item ) )
							collected |= TransferSlot( source, index, player.Inventory, nearby );
					}
				}
			}
		}

		if ( !collected ) Notify( player, new PluginNotice { Text = T( player, "Inventory full" ), Seconds = 1.5f } );
	}

	ItemContainer ReachableContents( RustPlayer player, LootSack bag )
	{
		if ( bag == null || !bag.IsValid() ) return null;
		var target = bag.GameObject;
		if ( Rooms.Apart( player.GameObject, target ) ) return null;
		var point = target.WorldPosition + Vector3.Up * 6f;
		var eye = player.Controller.EyePosition;
		if ( (point - eye).LengthSquared > _range * _range ) return null;
		var contents = target.Components.Get<ItemContainer>();
		if ( contents == null || contents.IsEmpty ) return null;
		var hit = player.Scene.Trace.Ray( eye, point ).IgnoreGameObjectHierarchy( player.GameObject ).IgnoreGameObjectHierarchy( target ).Run();
		return hit.Hit || !PluginHost.CanLoot( player, target ) ? null : contents;
	}

	bool TransferSlot( ItemContainer source, int slot, ItemContainer destination, ItemStack stack )
	{
		ItemContainer.Transfer( source, slot, destination, -1, stack.Amount );
		return !source.IsValid() || source.Get( slot ).Amount < stack.Amount;
	}
}
