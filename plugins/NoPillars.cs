// NoPillars. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System;
using System.Collections.Generic;
using System.Linq;
using RustLegacy;
using Sandbox;

public class NoPillarsPiece
{
	public string Item { get; set; }
	public string Owner { get; set; }
	public string MasterOwner { get; set; }
	public Vector3 MasterPosition { get; set; }
	public Vector3 Position { get; set; }
	public float Yaw { get; set; }
	public int X { get; set; }
	public int Level { get; set; }
	public int Y { get; set; }
	public float Health { get; set; }
	public Vector3? DoorPosition { get; set; }
	public string DoorOwner { get; set; }
	public long DoorPlacedAt { get; set; }
}

public class NoPillarsPlacement
{
	public ItemDefinition Item { get; set; }
	public int Slot { get; set; }
	public GameObject Preview { get; set; }
	public Vector3 Position { get; set; }
	public float Yaw { get; set; }
}

public class NoPillars : RustPlugin
{
	const string GhostMaterial = "materials/ghost/ghost_deployable.vmat";
	readonly Dictionary<NoPillarsPiece, GameObject> _placed = new Dictionary<NoPillarsPiece, GameObject>();
	readonly Dictionary<string, NoPillarsPlacement> _placing = new Dictionary<string, NoPillarsPlacement>();
	List<NoPillarsPiece> _pieces;
	string _worldFile;

	public override string Description => "Support walls and roofs without pillars, including stock Rust Legacy building pieces.";

	public override void OnLoaded()
	{
		AddTranslations( "pt", new Dictionary<string, string>
		{
			[Description] = "Sustente paredes e tetos sem pilares, inclusive nas construções nativas do Rust Legacy."
		} );
		_worldFile = ServerSession.LobbySlot > 0 ? $"lobby-{ServerSession.LobbySlot}" : "dedicated";
		_pieces = LoadDataFile<List<NoPillarsPiece>>( _worldFile ) ?? new List<NoPillarsPiece>();
		foreach ( var piece in _pieces ) Restore( piece );
		Every( 0.12f, Refresh );
		Every( 1f, Prune );
	}

	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "wall-support" ) return "1";
		if ( method != "hammer-health" || args.Length != 1 || !Guid.TryParse( args[0], out var id ) ) return null;
		foreach ( var pair in _placed )
		{
			if ( !pair.Value.IsValid() || pair.Value.Id != id ) continue;
			var item = ItemDatabase.Find( pair.Key.Item );
			return item == null ? null : $"{(int)Math.Ceiling( pair.Key.Health )}|{(int)Math.Ceiling( item.MaxHealth )}";
		}
		return null;
	}

	void Refresh()
	{
		foreach ( var player in Players )
		{
			if ( player.IsDead || Playing( player ) != "" || player.Inventory == null ) { Cancel( player ); continue; }
			_placing.TryGetValue( player.SteamId, out var selection );
			if ( selection != null && (!HasPlacementItem( player, selection ) || string.IsNullOrEmpty( player.PlacingTool )) )
			{
				Cancel( player );
				continue;
			}
			if ( selection == null && !string.IsNullOrEmpty( player.PlacingTool ) ) continue;
			var item = selection?.Item ?? player.Inventory.ActiveStack.Definition;
			if ( item?.PlaceModel == null ) continue;

			Vector3 position;
			Rotation rotation;
			if ( IsDoor( item ) )
			{
				var frame = AimedFrame( player );
				if ( frame == null ) { Cancel( player ); continue; }
				var mount = BuildingPlacer.SocketTransform( item, _placed[frame], 0 );
				// The installed door rotates around the socket and renders its leaf at the center.
				position = mount.Item1 + mount.Item2.Forward * (item.PlaceModel.Bounds.Size.x * 0.5f);
				rotation = mount.Item2;
			}
			else
			{
				// TriangleBuilding already handles held pieces when both plugins are enabled.
				if ( CallPlugin( "TriangleBuilding", "available" ) == "1" ) { Cancel( player ); continue; }
				var piece = Candidate( player, item );
				if ( piece == null ) { Cancel( player ); continue; }
				position = piece.Position;
				rotation = Rotation.FromYaw( piece.Yaw );
			}
			if ( selection == null )
			{
				selection = new NoPillarsPlacement { Item = item, Slot = player.Inventory.ActiveSlotIndex };
				_placing.Add( player.SteamId, selection );
				if ( IsDoor( item ) ) HoldSlot( player, 0 );
				StartPlacing( player, new PluginPlacing { Model = item.PlaceModel.Name, Label = item.DisplayTitle, Reach = 6f, Color = "#ffffff00", Upright = true } );
			}
			if ( selection.Preview == null )
			{
				selection.Preview = SpawnProp( item.PlaceModel.Name, position, rotation.Yaw(), false );
				if ( selection.Preview == null ) continue;
				SetPropFor( selection.Preview, player );
				SetPropLook( selection.Preview, "#76ce906b" );
				var renderer = selection.Preview.Components.Get<ModelRenderer>();
				if ( renderer != null ) renderer.MaterialOverride = Material.Load( GhostMaterial );
			}
			else if ( selection.Position != position || selection.Yaw != rotation.Yaw() ) MoveProp( selection.Preview, position, rotation.Yaw(), IsDoor( item ) ? 0f : 0.08f );
			selection.Position = position;
			selection.Yaw = rotation.Yaw();
		}
	}

	NoPillarsPiece Candidate( RustPlayer player, ItemDefinition item )
	{
		if ( item.StructureType != StructureType.Ceiling && !IsWall( item.StructureType ) ) return null;
		var placer = player.Components.Get<BuildingPlacer>();
		if ( placer == null ) return null;
		var native = placer.Compute( item );
		if ( native.Valid || native.Master == null || !MayUseBuilding( player, native.Master.OwnerSteamId )
			|| (native.Reason != "A wall goes between two pillars" && native.Reason != "A ceiling needs 4 pillars") ) return null;
		var piece = new NoPillarsPiece
		{
			Item = item.Title, Owner = player.SteamId, MasterOwner = native.Master.OwnerSteamId, MasterPosition = native.Master.WorldPosition,
			Position = native.Position, Yaw = native.Rotation.Yaw(), Health = item.MaxHealth,
			X = native.X, Level = native.Level, Y = native.Y
		};
		if ( _pieces.Exists( placed => _placed.ContainsKey( placed ) && IsOnMaster( placed, native.Master )
			&& placed.Level == piece.Level && placed.X == piece.X && placed.Y == piece.Y ) ) return null;
		if ( !Supported( native.Master, piece ) || NoPlacementZone.Blocks( player.Scene, item, piece.Position, native.Rotation ) ) return null;
		return piece;
	}

	bool MayUseBuilding( RustPlayer player, string owner )
	{
		if ( string.IsNullOrEmpty( owner ) ) return false;
		if ( owner == player.SteamId ) return true;
		if ( !ServerConfig.TeamsOn ) return false;
		var access = CallPlugin( "BuildingTools", "building-access", player.SteamId, owner );
		return access == null ? TeamOf( owner ).Contains( player.SteamId ) : access == "1";
	}

	bool IsOnMaster( NoPillarsPiece piece, StructureMaster master ) => (piece.MasterOwner ?? piece.Owner) == master.OwnerSteamId
		&& (piece.MasterPosition - master.WorldPosition).LengthSquared < 1f;

	bool Supported( StructureMaster master, NoPillarsPiece piece )
	{
		if ( piece.Level < 1 ) return false;
		if ( ItemDatabase.Find( piece.Item )?.StructureType == StructureType.Ceiling )
		{
			for ( int side = 0; side < 4; side++ )
			{
				int x = piece.X + (side == 0 ? -1 : side == 1 ? 1 : 0);
				int y = piece.Y + (side == 2 ? -1 : side == 3 ? 1 : 0);
				if ( IsWall( master.Get( x, piece.Level, y )?.Type ) || _pieces.Exists( wall => _placed.ContainsKey( wall ) && IsOnMaster( wall, master )
					&& wall.X == x && wall.Y == y && wall.Level == piece.Level && IsWall( ItemDatabase.Find( wall.Item )?.StructureType ) ) ) return true;
			}
			return false;
		}
		int dx = (piece.X % 2) != 0 ? 1 : 0;
		int dy = (piece.Y % 2) != 0 ? 1 : 0;
		return HasFloor( master, piece.X - dx, piece.Level - 1, piece.Y - dy )
			|| HasFloor( master, piece.X + dx, piece.Level - 1, piece.Y + dy );
	}

	bool HasFloor( StructureMaster master, int x, int level, int y ) => level == 0
		? master.Get( x, level, y )?.Type == StructureType.Foundation
		: master.Get( x, level, y )?.Type == StructureType.Ceiling || _pieces.Exists( floor => _placed.ContainsKey( floor ) && IsOnMaster( floor, master )
			&& floor.X == x && floor.Y == y && floor.Level == level && ItemDatabase.Find( floor.Item )?.StructureType == StructureType.Ceiling );

	bool IsWall( StructureType? type ) => type == StructureType.Wall || type == StructureType.Doorway || type == StructureType.WindowWall;
	bool IsDoor( ItemDefinition item ) => item.DeployableType == DeployableType.Door && item.Title != "Wood Gate";
	bool HasPlacementItem( RustPlayer player, NoPillarsPlacement selection ) => IsDoor( selection.Item )
		? player.Inventory.ActiveStack.IsEmpty && player.Inventory.Get( selection.Slot ).Definition == selection.Item
		: player.Inventory.ActiveSlotIndex == selection.Slot && player.Inventory.ActiveStack.Definition == selection.Item;

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		if ( !_placing.TryGetValue( player.SteamId, out var selection ) || player.IsDead || !HasPlacementItem( player, selection ) ) return;
		if ( IsDoor( selection.Item ) ) { PlaceDoor( player, selection ); return; }
		var piece = Candidate( player, selection.Item );
		if ( piece == null || !PluginHost.CanBuild( player, selection.Item, piece.Position ) || !Restore( piece ) ) return;
		if ( !player.Inventory.TakeFromSlot( selection.Slot, 1 ) )
		{
			RemoveProp( _placed[piece] );
			_placed.Remove( piece );
			return;
		}
		_pieces.Add( piece );
		if ( !SaveDataFile( _worldFile, _pieces ) )
		{
			_pieces.Remove( piece );
			RemoveProp( _placed[piece] );
			_placed.Remove( piece );
			Give( player, selection.Item.Title, 1 );
			return;
		}
		PluginHost.Built( player, _placed[piece] );
		PlaySound( selection.Item.StructureMaterial == StructureMaterial.Metal ? "plugin_metal_hit" : "plugin_wood_hit", piece.Position, 12f );
		Cancel( player );
	}

	bool Restore( NoPillarsPiece piece )
	{
		var item = ItemDatabase.Find( piece.Item );
		if ( item?.PlaceModel == null ) return false;
		var prop = SpawnProp( item.PlaceModel.Name, piece.Position, piece.Yaw, true );
		if ( prop == null || !prop.IsValid() ) return false;
		SetPropHealth( prop, Math.Max( 1f, piece.Health ) );
		_placed[piece] = prop;
		var door = InstalledDoor( prop.Scene, piece );
		if ( door != null ) door.Socket = prop;
		return true;
	}

	DeployableObject InstalledDoor( Scene scene, NoPillarsPiece frame )
	{
		if ( !frame.DoorPosition.HasValue ) return null;
		foreach ( var door in scene.GetAllComponents<DeployableObject>() )
			if ( door.Type == DeployableType.Door && door.OwnerSteamId == (frame.DoorOwner ?? frame.Owner) && door.PlacedAt == frame.DoorPlacedAt
				&& (door.WorldPosition - frame.DoorPosition.Value).LengthSquared < 1f ) return door;
		return null;
	}

	NoPillarsPiece AimedFrame( RustPlayer player )
	{
		var eye = player.Controller.EyePosition;
		var direction = player.Controller.EyeAngles.Forward;
		float nearest = 170f;
		NoPillarsPiece closest = null;
		foreach ( var pair in _placed )
		{
			var frame = pair.Key;
			if ( (frame.Position - eye).LengthSquared > 240f * 240f || !MayUseBuilding( player, frame.Owner )
				|| ItemDatabase.Find( frame.Item )?.StructureType != StructureType.Doorway || Rooms.Apart( player.GameObject, pair.Value ) ) continue;
			var rotation = Rotation.FromYaw( frame.Yaw );
			var normal = rotation * Vector3.Left;
			float angle = Vector3.Dot( direction, normal );
			if ( Math.Abs( angle ) < 0.05f ) continue;
			float distance = Vector3.Dot( frame.Position - eye, normal ) / angle;
			if ( distance < 0f || distance >= nearest ) continue;
			var point = eye + direction * distance;
			var offset = point - frame.Position;
			if ( offset.z < -6f || offset.z > 154f || Math.Abs( Vector3.Dot( offset, rotation.Forward ) ) > 98.425f ) continue;
			var hit = player.Scene.Trace.Ray( eye, point ).IgnoreGameObjectHierarchy( player.GameObject ).Run();
			if ( hit.Hit && hit.GameObject != pair.Value && (hit.EndPosition - point).LengthSquared > 64f ) continue;
			if ( InstalledDoor( player.Scene, frame ) != null ) continue;
			closest = frame;
			nearest = distance;
		}
		return closest;
	}

	void PlaceDoor( RustPlayer player, NoPillarsPlacement selection )
	{
		var frame = AimedFrame( player );
		if ( frame == null ) return;
		var socket = _placed[frame];
		var item = selection.Item;
		var mount = BuildingPlacer.SocketTransform( item, socket, 0 );
		var position = mount.Item1;
		var rotation = mount.Item2;
		if ( NoPlacementZone.Blocks( player.Scene, item, position, rotation ) || !PluginHost.CanBuild( player, item, position ) ) return;
		var door = DeployableObject.Spawn( player.Scene, item, position, rotation, player.SteamId, socket );
		if ( door == null || !door.IsValid() ) return;
		if ( !player.Inventory.TakeFromSlot( selection.Slot, 1 ) ) { door.GameObject.Destroy(); return; }
		var oldPosition = frame.DoorPosition;
		var oldOwner = frame.DoorOwner;
		var oldTime = frame.DoorPlacedAt;
		door.PlacedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		frame.DoorPosition = position;
		frame.DoorOwner = door.OwnerSteamId;
		frame.DoorPlacedAt = door.PlacedAt;
		if ( !SaveDataFile( _worldFile, _pieces ) )
		{
			frame.DoorPosition = oldPosition;
			frame.DoorOwner = oldOwner;
			frame.DoorPlacedAt = oldTime;
			door.GameObject.Destroy();
			Give( player, item.Title, 1 );
			return;
		}
		PluginHost.Built( player, door.GameObject );
		SaveWorldSoon();
		Cancel( player );
	}

	public override void OnPropDamaged( GameObject prop, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		foreach ( var pair in _placed )
		{
			if ( pair.Value != prop ) continue;
			pair.Key.Health = PropHealth( prop );
			if ( pair.Key.Health <= 0f ) Remove( pair.Key, true );
			else SaveDataFile( _worldFile, _pieces );
			return;
		}
	}

	void Prune()
	{
		var unsupported = new List<NoPillarsPiece>();
		foreach ( var pair in _placed )
		{
			StructureMaster anchor = null;
			foreach ( var master in pair.Value.Scene.GetAllComponents<StructureMaster>() )
				if ( IsOnMaster( pair.Key, master ) ) { anchor = master; break; }
			if ( anchor == null || !Supported( anchor, pair.Key ) ) unsupported.Add( pair.Key );
			else
			{
				var door = InstalledDoor( pair.Value.Scene, pair.Key );
				if ( door != null && door.Socket != pair.Value ) door.Socket = pair.Value;
			}
		}
		foreach ( var piece in unsupported ) Remove( piece, false );
	}

	void Remove( NoPillarsPiece piece, bool destroyed )
	{
		var prop = _placed[piece];
		_pieces.Remove( piece );
		_placed.Remove( piece );
		var door = InstalledDoor( prop.Scene, piece );
		if ( door != null ) door.GameObject.Destroy();
		if ( !destroyed ) RemoveProp( prop );
		SaveDataFile( _worldFile, _pieces );
		var item = ItemDatabase.Find( piece.Item );
		PlaySound( item?.StructureMaterial == StructureMaterial.Metal ? "plugin_metal_sheet" : "plugin_wood_break", piece.Position, 12f );
		if ( door != null ) SaveWorldSoon();
	}

	public override void OnPlacingKey( RustPlayer player, string key )
	{
		if ( key == "remove" || key == "menu" ) Cancel( player );
	}

	public override void OnPlayerDisconnected( RustPlayer player ) => Cancel( player );
	public override void OnUnloaded() { foreach ( var player in Players ) Cancel( player ); }

	void Cancel( RustPlayer player )
	{
		if ( !_placing.TryGetValue( player.SteamId, out var selection ) ) return;
		if ( selection.Preview != null ) RemoveProp( selection.Preview );
		_placing.Remove( player.SteamId );
		StopPlacing( player );
		if ( IsDoor( selection.Item ) && !player.IsDead && HasPlacementItem( player, selection ) )
			HoldSlot( player, selection.Slot - PlayerInventory.BeltStart + 1 );
	}
}
