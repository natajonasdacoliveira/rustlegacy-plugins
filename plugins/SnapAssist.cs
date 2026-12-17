// SnapAssist. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System;
using System.Collections.Generic;
using RustLegacy;
using Sandbox;

public class SnapAssistConfig
{
	public float CaptureRangeMeters { get; set; } = 2.5f;
	public float FoundationGroundMarginMeters { get; set; } = 0.6f;
	public float AlternateEdgeRangeMeters { get; set; } = 0.45f;
	public float MinimumFreePlacementGapMeters { get; set; } = 0f;
	public float PreferFreeSnapRangeMeters { get; set; } = 0.55f;
	public bool DefaultSnapEnabled { get; set; } = true;
	public int ToggleBindSlot { get; set; } = 3;
}

public class SnapAssist : RustPlugin
{
	sealed class HeldFoundation
	{
		public ItemDefinition Item;
		public int Slot;
		public string Tool;
		public GameObject Preview;
		public bool PreviewValid;
		public bool PlacedThisPress;
		public RealTimeUntil NextPlacement;
	}

	readonly Dictionary<string, HeldFoundation> _held = new Dictionary<string, HeldFoundation>();
	SnapAssistConfig _config;
	Dictionary<string, bool> _preferences;
	const string PreferencesFile = "foundation-snap";
	public override string Description => "Toggle foundation snapping and find free nearby edges.";

	public override void OnLoaded()
	{
		_config = LoadConfig<SnapAssistConfig>() ?? new SnapAssistConfig();
		_preferences = LoadDataFile<Dictionary<string, bool>>( PreferencesFile ) ?? new Dictionary<string, bool>();
		AddTranslations( "pt", new Dictionary<string, string>
		{
			[Description] = "Alterna o encaixe de fundações e procura bordas livres próximas.",
			["Prefer foundation snap"] = "Priorizar encaixe de fundações",
			["Prefer free placement"] = "Priorizar colocação livre",
			["Could not save your foundation snap setting."] = "Não foi possível salvar seu ajuste de encaixe."
		} );
		AddCommand( "snap", Toggle, Description, false, "[on|off]" );
		foreach ( var player in Players ) OnPlayerConnected( player );
		Every( 0.12f, RefreshHeldFoundations );
	}

	public override void OnPlayerConnected( RustPlayer player )
	{
		bool planControls = CallPlugin( "BuildingTools", "radial-enabled" ) == "1";
		int slot = Math.Clamp( _config.ToggleBindSlot, 0, 4 );
		string status = Status( player );
		SetButton( player, "foundation-snap", status, "/snap", planControls ? 0 : slot );
		if ( planControls )
			SetHud( player, "foundation-snap", new PluginHudBlock { Text = $"{slot}|{status}", Css = "display: none" } );
		else RemoveHud( player, "foundation-snap" );
	}

	public override void OnUnloaded()
	{
		foreach ( var player in Players )
		{
			EndHeldFoundation( player );
			RemoveButton( player, "foundation-snap" );
			RemoveHud( player, "foundation-snap" );
		}
	}

	bool Enabled( string steamId ) => _preferences.TryGetValue( steamId, out var enabled ) ? enabled : _config.DefaultSnapEnabled;
	string Status( RustPlayer player ) => T( player, Enabled( player.SteamId ) ? "Prefer foundation snap" : "Prefer free placement" );
	float CaptureRange() => Math.Clamp( _config.CaptureRangeMeters, 0.25f, 3f ) * 39.3701f;
	float GroundMargin() => Math.Clamp( _config.FoundationGroundMarginMeters, 0f, 1.5f ) * 39.3701f;
	float PreferFreeSnapRange() => Math.Clamp( _config.PreferFreeSnapRangeMeters, 0.1f, 1.5f ) * 39.3701f;

	public override void OnPlayerDisconnected( RustPlayer player ) => EndHeldFoundation( player );

	void RefreshHeldFoundations()
	{
		bool triangleBuilding = CallPlugin( "TriangleBuilding", "available" ) == "1";
		foreach ( var player in Players )
		{
			_held.TryGetValue( player.SteamId, out var held );
			if ( (triangleBuilding && !Enabled( player.SteamId )) || player.IsDead || player.Inventory == null || player.UiOpen || Playing( player ) != ""
				|| (held == null ? !string.IsNullOrEmpty( player.PlacingTool ) : !StillHolding( player, held )) )
			{
				EndHeldFoundation( player );
				continue;
			}
			var item = held?.Item ?? player.Inventory.ActiveStack.Definition;
			if ( item?.StructureType != StructureType.Foundation || item.PlaceModel == null ) continue;
			if ( held != null && PlacementStillPressed( player, held ) ) continue;
			var placement = FindNativeSnap( player, item );
			if ( placement.Valid && !PluginHost.CanBuild( player, item, placement.Position ) )
			{
				placement.Valid = false;
				placement.Reason = "Cannot build here";
			}
			if ( !placement.Valid && string.IsNullOrEmpty( placement.Reason ) )
			{
				EndHeldFoundation( player );
				continue;
			}
			if ( held == null )
			{
				held = new HeldFoundation { Item = item, Slot = player.Inventory.ActiveSlotIndex };
				UpdatePreview( player, held, placement );
				if ( !held.Preview.IsValid() ) continue;
				_held.Add( player.SteamId, held );
				HoldSlot( player, 0 );
			}
			else if ( held.Tool == null )
			{
				StartPlacing( player, new PluginPlacing { Model = item.PlaceModel.Name, Label = item.DisplayTitle, Color = "#ffffff00", Reach = 8f, Upright = true } );
				held.Tool = player.PlacingTool;
			}
			else UpdatePreview( player, held, placement );
		}
	}

	void UpdatePreview( RustPlayer player, HeldFoundation held, BuildingPlacer.Placement placement )
	{
		if ( !held.Preview.IsValid() )
		{
			var preview = SpawnProp( held.Item.PlaceModel.Name, placement.Position, placement.Rotation.Yaw(), false );
			if ( !preview.IsValid() ) return;
			SetPropFor( preview, player );
			var renderer = preview.Components.Get<ModelRenderer>();
			if ( renderer != null ) renderer.MaterialOverride = Material.Load( "materials/ghost/ghost_deployable.vmat" );
			SetGhostLook( preview, placement.Valid );
			held.Preview = preview;
			held.PreviewValid = placement.Valid;
		}
		else
		{
			if ( held.PreviewValid != placement.Valid )
			{
				SetGhostLook( held.Preview, placement.Valid );
				held.PreviewValid = placement.Valid;
			}
			if ( (held.Preview.WorldPosition - placement.Position).LengthSquared > 1f
			|| Math.Abs( held.Preview.WorldRotation.Yaw() - placement.Rotation.Yaw() ) > 1f )
				MoveProp( held.Preview, placement.Position, placement.Rotation.Yaw(), 0f );
		}
	}

	void SetGhostLook( GameObject prop, bool valid )
	{
		string tint = valid ? "#76ce906b" : "#ef5c556e";
		SetPropLook( prop, tint );
		var sceneObject = prop.Components.Get<ModelRenderer>()?.SceneObject;
		if ( sceneObject.IsValid() && Color.TryParse( tint, out var color ) )
			sceneObject.Attributes.Set( "GhostColor", new Vector4( color.r, color.g, color.b, color.a ) );
	}

	bool PlacementStillPressed( RustPlayer player, HeldFoundation held )
	{
		if ( !held.PlacedThisPress ) return false;
		var input = player.GameObject.Network.Owner ?? (player == RustPlayer.Local ? Connection.Local : null);
		if ( !held.NextPlacement || input?.Down( "Attack1" ) == true ) return true;
		held.PlacedThisPress = false;
		return false;
	}

	bool StillHolding( RustPlayer player, HeldFoundation held ) => player.Inventory.ActiveBeltSlot < 0
		&& player.Inventory.Get( held.Slot ).Definition == held.Item
		&& (held.Tool == null ? string.IsNullOrEmpty( player.PlacingTool ) : player.PlacingTool == held.Tool);

	void EndHeldFoundation( RustPlayer player )
	{
		if ( !_held.Remove( player.SteamId, out var held ) ) return;
		if ( held.Preview.IsValid() ) RemoveProp( held.Preview );
		if ( player.PlacingTool == held.Tool ) StopPlacing( player );
		if ( !player.IsDead && player.Inventory != null && player.Inventory.ActiveBeltSlot < 0 && player.Inventory.Get( held.Slot ).Definition == held.Item )
			HoldSlot( player, held.Slot - PlayerInventory.BeltStart + 1 );
	}

	BuildingPlacer.Placement FindNativeSnap( RustPlayer player, ItemDefinition item )
	{
		var aim = Aim( player, 8f );
		var placer = player.Components.Get<BuildingPlacer>();
		if ( aim == null || placer == null ) return default;

		const float halfEdge = 98.425f;
		bool preferFree = !Enabled( player.SteamId );
		var direct = aim.Target?.Components.GetInAncestorsOrSelf<StructurePiece>();
		bool ground = aim.Kind == "world" && aim.Normal.z >= 0.85f && direct == null;
		float assistRange = PreferFreeSnapRange();
		if ( preferFree && ground )
		{
			var free = NativePlacement( placer, item, false );
			if ( free.Valid && !free.Master.IsValid() ) return free;
		}
		if ( preferFree && direct?.Type == StructureType.Foundation && direct.Master.IsValid() && MaySnapOn( player, direct.Master ) )
		{
			var local = direct.Master.WorldToLocal( aim.Point ) - BuildGrid.ToLocal( direct.GridX, direct.Level, direct.GridY );
			float nearestEdge = Math.Abs( halfEdge - Math.Max( Math.Abs( local.x ), Math.Abs( local.y ) ) );
			if ( nearestEdge <= assistRange )
			{
				var edge = NativePlacement( placer, item, true );
				if ( edge.Valid && edge.Master == direct.Master ) return edge;
			}
		}

		var invalid = preferFree ? new BuildingPlacer.Placement
		{
			Reason = "Cannot build here",
			Position = aim.Point + Vector3.Up * (12f - DeckHeight( item )),
			Rotation = Rotation.FromYaw( player.Controller.EyeAngles.yaw )
		} : default;
		if ( !ground ) return invalid;
		if ( !preferFree )
		{
			var native = placer.Compute( item );
			if ( native.Valid && native.Master != null && MaySnapOn( player, native.Master ) ) return native;
		}

		float reach = halfEdge * 4f + GroundMargin();
		var area = new Vector3( reach, reach, 55f );
		var seen = new HashSet<StructurePiece>();
		var best = default(BuildingPlacer.Placement);
		float nearest = float.MaxValue;
		float margin = GroundMargin();
		foreach ( var obj in player.Scene.FindInPhysics( new BBox( aim.Point - area, aim.Point + area ) ) )
		{
			var anchor = obj.Components.GetInAncestorsOrSelf<StructurePiece>();
			var master = anchor?.Master;
			if ( anchor?.Type != StructureType.Foundation || !master.IsValid() || !seen.Add( anchor ) ) continue;
			if ( !MaySnapOn( player, master ) ) continue;

			var offset = master.WorldToLocal( aim.Point ) - BuildGrid.ToLocal( anchor.GridX, anchor.Level, anchor.GridY );
			if ( Math.Abs( offset.z - DeckHeight( anchor.Definition ) ) > 45f ) continue;
			for ( int side = 0; side < 4; side++ )
			{
				int dx = side == 0 ? 2 : side == 1 ? -2 : 0;
				int dy = side == 2 ? 2 : side == 3 ? -2 : 0;
				float outward = (offset.x * dx + offset.y * dy) * 0.5f;
				float across = Math.Abs( dx != 0 ? offset.y : offset.x );
				if ( outward < halfEdge || outward > halfEdge * 3f + margin || across > halfEdge + margin ) continue;
				int x = anchor.GridX + dx;
				int y = anchor.GridY + dy;
				var position = master.LocalToWorld( BuildGrid.ToLocal( x, anchor.Level, y ) );
				float score = (position - aim.Point).WithZ( 0f ).LengthSquared;
				if ( preferFree && score > assistRange * assistRange ) continue;
				if ( outward > halfEdge * 3f || across > halfEdge ) score += halfEdge * halfEdge * 4f;
				if ( score >= nearest || (position + Vector3.Up * DeckHeight( item ) - player.WorldPosition).LengthSquared > 290f * 290f
					|| !string.IsNullOrEmpty( master.Validate( StructureType.Foundation, item.StructureMaterial, x, anchor.Level, y, null, 0 ) )
					|| !ClearFoundationSite( player, item, position, master.WorldRotation ) ) continue;
				nearest = score;
				best = new BuildingPlacer.Placement { Valid = true, Master = master, Position = position, Rotation = master.WorldRotation, X = x, Y = y, Level = anchor.Level };
			}
		}
		return best.Valid ? best : invalid;
	}

	BuildingPlacer.Placement NativePlacement( BuildingPlacer placer, ItemDefinition item, bool snap )
	{
		bool previous = placer.Snap;
		placer.Snap = snap;
		try { return placer.Compute( item ); }
		finally { placer.Snap = previous; }
	}

	bool MaySnapOn( RustPlayer player, StructureMaster master )
	{
		string owner = master.OwnerSteamId;
		return owner == player.SteamId || (!string.IsNullOrEmpty( owner ) && ServerConfig.TeamsOn
			&& (CallPlugin( "BuildingTools", "building-access", player.SteamId, owner ) ?? (TeamOf( owner ).Contains( player.SteamId ) ? "1" : "0")) == "1");
	}

	float DeckHeight( ItemDefinition item ) => item.PlaceModel.Bounds.Maxs.z - (item.Title == "Wood Foundation" ? 4f : 0f);

	bool ClearFoundationSite( RustPlayer player, ItemDefinition item, Vector3 origin, Rotation rotation )
	{
		if ( NoPlacementZone.Blocks( player.Scene, item, origin, rotation ) ) return false;
		float top = DeckHeight( item );
		float inset = 86f;
		var footprint = new BBox( new Vector3( -inset, -inset, top - 23f ), new Vector3( inset, inset, top - 2f ) );
		var obstacles = player.Scene.Trace.Box( footprint, origin + Vector3.Up, origin ).Rotated( rotation )
			.WithAnyTags( "structure", "deployable" ).IgnoreGameObjectHierarchy( player.GameObject ).Run();
		if ( obstacles.Hit || obstacles.StartedSolid ) return false;

		for ( int i = 0; i < 5; i++ )
		{
			float x = i == 0 ? 0f : (i <= 2 ? inset : -inset);
			float y = i == 0 ? 0f : (i % 2 == 0 ? inset : -inset);
			var point = origin + rotation * new Vector3( x, y, top );
			var ground = player.Scene.Trace.Ray( point + Vector3.Up * 24f, point - Vector3.Up * 32f )
				.IgnoreGameObjectHierarchy( player.GameObject ).Run();
			if ( !ground.Hit || ground.Normal.z < 0.85f || ground.EndPosition.z > point.z - 2f
				|| ground.GameObject?.Components.GetInAncestorsOrSelf<StructurePiece>() != null
				|| ground.GameObject?.Components.GetInAncestorsOrSelf<DeployableObject>() != null ) return false;
		}
		return true;
	}

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		if ( !_held.TryGetValue( player.SteamId, out var held ) || string.IsNullOrEmpty( held.Tool )
			|| !StillHolding( player, held ) || PlacementStillPressed( player, held ) ) return;
		var placement = FindNativeSnap( player, held.Item );
		if ( !placement.Valid || !PluginHost.CanBuild( player, held.Item, placement.Position ) ) return;
		var master = placement.Master;
		bool newGrid = !master.IsValid();
		if ( newGrid )
		{
			master = StructureMaster.Create( player.Scene, placement.Position, placement.Rotation.Yaw() );
			if ( !master.IsValid() ) return;
			master.OwnerSteamId = player.SteamId;
		}
		var built = master.Spawn( held.Item, placement.X, placement.Level, placement.Y, 0 );
		if ( !built.IsValid() || !player.Inventory.TakeFromSlot( held.Slot, 1 ) )
		{
			if ( newGrid ) master.GameObject.Destroy();
			else if ( built.IsValid() ) built.Demolish();
			return;
		}
		held.PlacedThisPress = true;
		held.NextPlacement = 0.15f;
		if ( held.Preview.IsValid() ) RemoveProp( held.Preview );
		held.Preview = null;
		built.PlacedBy = player.SteamId;
		built.PlacedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		PluginHost.Built( player, built.GameObject );
		SaveWorldSoon();
	}

	void Toggle( ChatCommand command )
	{
		var player = command.Player;
		if ( player == null ) return;
		var mode = command.Arg( 0 );
		bool fromPlan = mode == "plan";
		if ( fromPlan && CallPlugin( "BuildingTools", "holds-plan", player.SteamId ) != "1" ) return;
		if ( !string.IsNullOrEmpty( mode ) && mode != "on" && mode != "off" && !fromPlan ) return;
		bool previous = Enabled( player.SteamId );
		bool next = string.IsNullOrEmpty( mode ) || fromPlan ? !previous : mode == "on";
		if ( previous != next )
		{
			_preferences[player.SteamId] = next;
			if ( !SaveDataFile( PreferencesFile, _preferences ) )
			{
				_preferences[player.SteamId] = previous;
				Reply( player, T( player, "Could not save your foundation snap setting." ) );
				return;
			}
			OnPlayerConnected( player );
		}
		if ( !fromPlan ) Notify( player, new PluginNotice { Text = Status( player ), Icon = "construction", Seconds = 2f } );
	}

	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "foundation-free-gap" && args.Length == 1 && !Enabled( args[0] ) )
			return (Math.Clamp( _config.MinimumFreePlacementGapMeters, 0f, 2f ) * 39.3701f).ToString();
		if ( method == "foundation-capture-range" ) return CaptureRange().ToString();
		if ( method == "foundation-ground-margin" ) return GroundMargin().ToString();
		if ( method == "prefer-free-snap-range" ) return PreferFreeSnapRange().ToString();
		if ( method == "equipped-foundations" ) return "1";
		if ( method == "native-held-snap" && args.Length == 2 && Enabled( args[0] ) )
		{
			var player = FindPlayer( args[0] );
			var item = ItemDatabase.Find( args[1] );
			return player != null && item?.StructureType == StructureType.Foundation && FindNativeSnap( player, item ).Valid ? "1" : null;
		}
		if ( method != "foundation-edges" || args.Length < 3 || args.Length > 4 ) return null;
		float capture = CaptureRange();
		float tolerance = Math.Clamp( _config.AlternateEdgeRangeMeters, 0f, 1f ) * 39.3701f;
		var ranked = new List<int>();
		var distance = new float[args.Length];
		for ( int i = 0; i < args.Length; i++ )
		{
			if ( !float.TryParse( args[i], out var parsed ) || parsed > capture ) continue;
			distance[i] = parsed;
			int before = ranked.FindIndex( edge => distance[i] < distance[edge] );
			if ( before < 0 ) ranked.Add( i );
			else ranked.Insert( before, i );
		}
		if ( ranked.Count == 0 ) return "";
		float nearest = distance[ranked[0]];
		ranked.RemoveAll( edge => distance[edge] > nearest + tolerance );
		return string.Join( ",", ranked );
	}
}
