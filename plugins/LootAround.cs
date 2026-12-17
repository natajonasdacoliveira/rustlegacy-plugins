// LootAround. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RustLegacy;
using Sandbox;

public class LootAroundConfig
{
	public float RadiusMeters { get; set; } = 3f;
}

public class LootAround : RustPlugin
{
	// Native dropped-item bounds extend less than this from the bag origin.
	const float DropBoundsPadding = 32f;
	readonly HashSet<LootSack> _drops = new HashSet<LootSack>();
	readonly Dictionary<string, NearbyView> _viewers = new Dictionary<string, NearbyView>();
	float _range;
	int _nextToken;
	double _nextPrune;

	class NearbyView
	{
		public RustPlayer Player;
		public Guid Session;
		public double ExpiresAt;
		public List<string> Rows;
		public Dictionary<int, Selection> Selections = new Dictionary<int, Selection>();
		public Dictionary<string, int> Tokens = new Dictionary<string, int>();
	}

	class Selection
	{
		public string Key;
		public string Signature;
		public Guid Bag;
		public int Slot;
		public ItemStack Item;
		public int Amount;
	}

	public override string Description => "Pick up nearby dropped items from the inventory.";

	public override void OnLoaded()
	{
		var config = LoadConfig<LootAroundConfig>() ?? new LootAroundConfig();
		_range = Math.Clamp( config.RadiusMeters, 1f, 5f ) * 39.3701f;
		AddTranslations( "pt", new Dictionary<string, string> { [Description] = "Recolha itens caídos por perto pelo inventário." } );
		AddCommand( "lootaround", Take, Description, false, "<bag> [slot item variant]" );
		AddCommand( "lootaroundview", Watch, "Show reachable dropped items.", false, "<session>" );
		AddCommand( "lootaroundtake", TakeSelection, Description, false, "<session> <selection>" );
		if ( Game.ActiveScene != null )
			foreach ( var bag in Game.ActiveScene.GetAllComponents<LootSack>() ) OnLootBagSpawned( bag );
		foreach ( var player in Players ) OnPlayerConnected( player );
		Every( 0.20f, RefreshViews );
	}

	public override void OnPlayerConnected( RustPlayer player ) =>
		SetHud( player, "range", new PluginHudBlock { Text = ((int)_range).ToString(), Css = "display: none" } );

	public override void OnUnloaded()
	{
		foreach ( var player in Players )
		{
			RemoveHud( player, "range" );
			RemoveHud( player, "nearby" );
		}
	}

	public override void OnPlayerDisconnected( RustPlayer player ) => _viewers.Remove( player.SteamId );

	public override void OnLootBagSpawned( LootSack bag )
	{
		if ( bag.IsDropBag ) _drops.Add( bag );
	}

	bool CanCollect( RustPlayer player ) => player != null && player.IsValid() && !player.IsDead
		&& player.Inventory != null && Playing( player ) == "" && BodyOf( player ) == "";

	void Watch( ChatCommand command )
	{
		var player = command.Player;
		if ( !CanCollect( player ) || !Guid.TryParse( command.Arg( 0 ), out var session ) ) return;
		double expiresAt = RealTime.NowDouble + 5d;
		if ( _viewers.TryGetValue( player.SteamId, out var existing ) && existing.Session == session )
		{
			existing.ExpiresAt = expiresAt;
			return;
		}
		var view = new NearbyView { Player = player, Session = session, ExpiresAt = expiresAt };
		_viewers[player.SteamId] = view;
		RefreshView( view );
	}

	void RefreshViews()
	{
		double now = RealTime.NowDouble;
		if ( now >= _nextPrune )
		{
			_nextPrune = now + 4d;
			_drops.RemoveWhere( bag => !bag.IsValid() );
		}
		foreach ( var entry in _viewers.ToArray() )
		{
			var view = entry.Value;
			if ( now < view.ExpiresAt && CanCollect( view.Player ) ) RefreshView( view );
			else
			{
				if ( view.Player.IsValid() ) RemoveHud( view.Player, "nearby" );
				_viewers.Remove( entry.Key );
			}
		}
	}

	void RefreshView( NearbyView view )
	{
		var player = view.Player;
		var eye = player.Controller.EyePosition;
		var selections = new Dictionary<int, Selection>();
		foreach ( var bag in _drops )
		{
			var source = ReachableContents( player, bag, eye );
			if ( source == null ) continue;
			for ( int slot = 0; slot < source.SlotCount; slot++ )
			{
				var stack = source.Get( slot );
				if ( stack.IsEmpty || stack.Definition == null ) continue;
				string wear = stack.Wear.ToString( "R", CultureInfo.InvariantCulture );
				string maxWear = stack.MaxWear.ToString( "R", CultureInfo.InvariantCulture );
				string signature = $"{stack.ItemId}|{stack.Data}|{stack.Variant}|{wear}|{maxWear}|{(int)stack.Mods}|{stack.ModSlotRoll}";
				Guid bagId = player.Inventory.StackLimit( stack.Definition ) > 1 ? Guid.Empty : bag.GameObject.Id;
				string key = bagId == Guid.Empty ? signature : $"{signature}|{bagId:N}|{slot}";
				if ( !view.Tokens.TryGetValue( key, out int token ) )
				{
					token = ++_nextToken;
					view.Tokens.Add( key, token );
				}
				if ( !selections.TryGetValue( token, out var selection ) )
				{
					selection = new Selection { Key = key, Signature = signature, Bag = bagId, Slot = slot, Item = stack.WithAmount( 1 ) };
					selections.Add( token, selection );
				}
				selection.Amount += stack.Amount;
			}
		}
		if ( view.Selections.Count != 0 )
			foreach ( var old in view.Selections )
				if ( !selections.ContainsKey( old.Key ) ) view.Tokens.Remove( old.Value.Key );
		view.Selections = selections;

		var rows = new List<string>( selections.Count );
		foreach ( var entry in selections.OrderBy( entry => entry.Key ) )
			rows.Add( $"{entry.Key}|{entry.Value.Amount}|{entry.Value.Signature}" );
		if ( view.Rows != null && rows.SequenceEqual( view.Rows ) ) return;
		view.Rows = rows;
		SetHud( player, "nearby", new PluginHudBlock { Text = view.Session.ToString( "N" ), Css = "display: none", Rows = rows } );
	}

	void TakeSelection( ChatCommand command )
	{
		var player = command.Player;
		if ( !CanCollect( player ) || !_viewers.TryGetValue( player.SteamId, out var view ) || RealTime.NowDouble >= view.ExpiresAt
			|| !Guid.TryParse( command.Arg( 0 ), out var session ) || view.Session != session
			|| !int.TryParse( command.Arg( 1 ), out var token ) || !view.Selections.TryGetValue( token, out var wanted ) ) return;

		bool found = false;
		bool collected = false;
		var eye = player.Controller.EyePosition;
		foreach ( var bag in NearbyBags( player, eye ) )
		{
			if ( wanted.Bag != Guid.Empty && wanted.Bag != bag.GameObject.Id ) continue;
			var source = ReachableContents( player, bag, eye );
			if ( source == null ) continue;
			for ( int slot = 0; source.IsValid() && slot < source.SlotCount; slot++ )
			{
				if ( wanted.Bag != Guid.Empty && wanted.Slot != slot ) continue;
				var stack = source.Get( slot );
				if ( stack.IsEmpty || stack.Definition == null || !stack.WithAmount( 1 ).Equals( wanted.Item ) ) continue;
				found = true;
				collected |= TransferSlot( source, slot, player.Inventory, stack );
			}
		}
		if ( found && !collected ) Notify( player, new PluginNotice { Text = T( player, "Inventory full" ), Seconds = 1.5f } );
		RefreshView( view );
	}

	void Take( ChatCommand command )
	{
		var player = command.Player;
		if ( !CanCollect( player ) || !Guid.TryParse( command.Arg( 0 ), out var id ) ) return;
		var eye = player.Controller.EyePosition;
		var bags = NearbyBags( player, eye ).ToArray();
		var bag = bags.FirstOrDefault( candidate => candidate.GameObject.Id == id );
		var contents = ReachableContents( player, bag, eye );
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
				foreach ( var candidate in bags )
				{
					var source = candidate == bag && contents.IsValid() ? contents : ReachableContents( player, candidate, eye );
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

	IEnumerable<LootSack> NearbyBags( RustPlayer player, Vector3 eye ) => _drops
		.Where( bag => InRange( player, bag, eye, out _ ) )
		.OrderBy( bag => (bag.WorldPosition - eye).LengthSquared );

	bool InRange( RustPlayer player, LootSack bag, Vector3 eye, out Vector3 center )
	{
		center = default;
		if ( !bag.IsValid() || bag.Scene != player.Scene ) return false;
		float broadRange = _range + DropBoundsPadding;
		if ( (bag.WorldPosition - eye).LengthSquared > broadRange * broadRange ) return false;
		var bounds = bag.GameObject.GetBounds();
		center = bounds.Center;
		return (bounds.ClosestPoint( eye ) - eye).LengthSquared <= _range * _range;
	}

	ItemContainer ReachableContents( RustPlayer player, LootSack bag, Vector3 eye )
	{
		if ( !InRange( player, bag, eye, out var point ) ) return null;
		var target = bag.GameObject;
		var contents = target.Components.Get<ItemContainer>();
		if ( contents == null || contents.IsEmpty || Rooms.Apart( player.GameObject, target ) ) return null;
		var hit = player.Scene.Trace.Ray( eye, point ).IgnoreGameObjectHierarchy( player.GameObject )
			.IgnoreGameObjectHierarchy( target ).WithoutTags( "dropbag" ).Run();
		return hit.Hit || hit.StartedSolid || !PluginHost.CanLoot( player, target ) ? null : contents;
	}

	bool TransferSlot( ItemContainer source, int slot, ItemContainer destination, ItemStack stack )
	{
		ItemContainer.Transfer( source, slot, destination, -1, stack.Amount );
		return !source.IsValid() || source.Get( slot ).Amount < stack.Amount;
	}
}
