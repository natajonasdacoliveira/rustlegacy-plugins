// TriangleBuilding. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System;
using System.Collections.Generic;
using RustLegacy;
using Sandbox;

public class TriangleBuildingConfig
{
	public int FoundationPlanks { get; set; } = 8;
	public int RoofPlanks { get; set; } = 6;
	public int MetalFoundationLqm { get; set; } = 8;
	public int MetalRoofLqm { get; set; } = 6;
	public int MaxManagedPieces { get; set; } = 0;
}

public class TriangleBuildingPiece
{
	public int Id { get; set; }
	public int FoundationId { get; set; }
	public string Attachment { get; set; } = "";
	public bool RequiresPillars { get; set; }
	public bool Pillarless { get; set; }
	public bool WallSupported { get; set; }
	public bool Twig { get; set; }
	public bool ToolBuilt { get; set; }
	public bool Square { get; set; }
	public Vector3? NativeAnchor { get; set; }
	public string NativeAnchorOwner { get; set; }
	public bool NativeCeilingAnchor { get; set; }
	public bool TriangleTraversal { get; set; }
	public bool Metal { get; set; }
	public string Owner { get; set; }
	public long PlacedAt { get; set; }
	public Vector3 Position { get; set; }
	public float Yaw { get; set; }
	public float Health { get; set; }
	public Vector3? DoorPosition { get; set; }
	public long DoorPlacedAt { get; set; }
	[System.Text.Json.Serialization.JsonIgnore]
	public bool BlockedPreview { get; set; }
	public string DoorOwner { get; set; }
}

public class TriangleBuildingWallEnd
{
	public TriangleBuildingPiece Wall { get; set; }
	public Vector3 Position { get; set; }
	public int Grade { get; set; }
	public GameObject Prop { get; set; }
}

public class TriangleBuildingWallSnap
{
	public float Score { get; set; }
	public TriangleBuildingPiece Piece { get; set; }
}

public class TriangleBuildingSupports
{
	public Dictionary<int, TriangleBuildingPiece> Pieces { get; set; } = new Dictionary<int, TriangleBuildingPiece>();
	public List<TriangleBuildingPiece> Walls { get; set; } = new List<TriangleBuildingPiece>();
	public List<TriangleBuildingPiece> Pillars { get; set; } = new List<TriangleBuildingPiece>();
	public List<StructurePiece> Native { get; set; } = new List<StructurePiece>();
}

public class TriangleBuildingData
{
	public int NextId { get; set; } = 1;
	public List<TriangleBuildingPiece> Pieces { get; set; } = new List<TriangleBuildingPiece>();
}

public class TriangleBuildingPreview
{
	public string Model { get; set; }
	public GameObject Prop { get; set; }
	public Vector3 Position { get; set; }
	public float Yaw { get; set; }
	public bool Blocked { get; set; }
}

public class TriangleBuildingSelection
{
	public int Kind { get; set; }
	public int BeltSlot { get; set; } = -1;
	public bool Plan { get; set; }
	public ItemDefinition HeldItem { get; set; }
	public string Payment { get; set; } = "auto";
}

public class TriangleBuildingPayment
{
	public string Item { get; set; }
	public int Amount { get; set; }
}

public class TriangleBuilding : RustPlugin
{
	const string FoundationModel = "models/triangular_building/foundation.vmdl";
	const string CursorModel = "models/triangular_building/cursor.vmdl";
	const string RoofModel = "models/triangular_building/roof.vmdl";
	const string TriangleStairsModel = "models/triangular_building/triangle_stairs.vmdl";
	const string TriangleRampModel = "models/triangular_building/triangle_ramp.vmdl";
	const string GhostMaterial = "materials/ghost/ghost_deployable.vmat";
	const string Planks = "Wood Planks";
	const string LowQualityMetal = "Low Quality Metal";
	const float HalfEdge = 98.425f;
	const float InnerRadius = 56.8257f;
	const float EdgeAimDistance = 46f;
	const float WallSnapDistance = 79f;
	const float WallSnapDeckHeight = 55f;
	const float WallSnapHysteresis = 7f;
	const float Reach = 8f;
	const string TriangleItemPrefix = "trianglebuilding_piece_";

	bool ToolsActive() => CallPlugin( "BuildingTools", "active" ) == "1";
	bool UsesWalls() => CallPlugin( "NoPillars", "wall-support" ) == "1";
	bool StockBlocked() => CallPlugin( "BuildingTools", "blocks-stock" ) == "1";
	bool HoldsPlan( RustPlayer player ) => CallPlugin( "BuildingTools", "holds-plan", player.SteamId ) == "1";
	float? FreeFoundationGap( RustPlayer player ) =>
		float.TryParse( CallPlugin( "SnapAssist", "foundation-free-gap", player.SteamId ), out var gap ) ? gap : (float?)null;
	float? FoundationCaptureRange() => float.TryParse( CallPlugin( "SnapAssist", "foundation-capture-range" ), out var range ) ? range : (float?)null;
	float PreferFreeSnapRange() => float.TryParse( CallPlugin( "SnapAssist", "prefer-free-snap-range" ), out var range ) ? range : 22f;
	bool HasPieceCapacity() => _config.MaxManagedPieces <= 0 || _props.Count < _config.MaxManagedPieces;
	bool CanContinue( RustPlayer player, TriangleBuildingSelection selection ) =>
		selection.Plan ? HoldsPlan( player ) : player.Inventory.ActiveStack.IsEmpty;

	bool MayUseBuilding( RustPlayer player, string owner )
	{
		if ( string.IsNullOrEmpty( owner ) ) return false;
		if ( owner == player.SteamId ) return true;
		if ( !ServerConfig.TeamsOn ) return false;
		var access = CallPlugin( "BuildingTools", "building-access", player.SteamId, owner );
		return access == null ? TeamOf( owner ).Contains( player.SteamId ) : access == "1";
	}

	readonly Dictionary<int, GameObject> _props = new Dictionary<int, GameObject>();
	readonly List<TriangleBuildingWallEnd> _wallEnds = new List<TriangleBuildingWallEnd>();
	HashSet<Vector3> _nativeWallEndPillars = new HashSet<Vector3>();
	readonly Dictionary<string, TriangleBuildingSelection> _placing = new Dictionary<string, TriangleBuildingSelection>();
	readonly Dictionary<string, TriangleBuildingPreview> _previews = new Dictionary<string, TriangleBuildingPreview>();
	RustPlayer _checkedFoundationPlayer;
	ItemDefinition _checkedFoundationItem;
	Vector3 _checkedFoundationPosition;
	TriangleBuildingConfig _config;
	TriangleBuildingData _data;
	Material _timber;
	Material _sheetMetal;
	Surface _woodSurface;
	Surface _metalSurface;
	bool _assetsReady;
	string _worldFile;

	public override string Description => "Triangular foundations and flat roofs. /triangles";

	public override void OnLoaded()
	{
		AddTranslations( "pt", new Dictionary<string, string>
		{
			["Triangular foundations and flat roofs. /triangles"] = "Fundações triangulares e tetos planos. /triangles",
			["Triangular foundation"] = "Fundação triangular",
			["Flat triangular roof"] = "Teto triangular plano",
			["Metal triangular foundation"] = "Fundação triangular de metal",
			["Flat metal triangular roof"] = "Teto triangular plano de metal",
			["Triangular pieces"] = "Peças triangulares",
			["Pieces appear once you learn their blueprints."] = "As peças aparecem quando você conhece a planta correspondente.",
			["Aim at an edge to snap. On the ground, turn to orient the foundation."] = "Mire na borda para encaixar. No terreno, gire a câmera para orientar a fundação.",
			["Payment unavailable"] = "Pagamento indisponível",
			["Building limit reached ({0} pieces)"] = "Limite de construção atingido ({0} peças)",
			["Twig"] = "Gravetos",
			["{0} · Twig"] = "{0} · Gravetos",
			["Wood Foundation"] = "Fundação de madeira",
			["Wood Wall"] = "Parede de madeira",
			["Wood Doorway"] = "Vão de porta de madeira",
			["Wood Window"] = "Vão de janela de madeira",
			["Wood Pillar"] = "Pilar de madeira",
			["Wood Ceiling"] = "Teto de madeira",
			["Wood Stairs"] = "Escada de madeira",
			["Wood Ramp"] = "Rampa de madeira",
			["{0}/{1} HP"] = "{0}/{1} PV",
			["Wood"] = "Madeira bruta",
			["Wood Planks"] = "Tábuas de madeira",
			["Low Quality Metal"] = "Metal de baixa qualidade",
		} );
		_config = LoadConfig<TriangleBuildingConfig>() ?? new TriangleBuildingConfig();
		_worldFile = ServerSession.LobbySlot > 0 ? $"lobby-{ServerSession.LobbySlot}" : "dedicated";
		_data = LoadDataFile<TriangleBuildingData>( _worldFile ) ?? new TriangleBuildingData();
		_timber = Material.Load( "models/legacy/_shared/materials/wood_planks_02.vmat" );
		_sheetMetal = Material.Load( "models/legacy/_shared/materials/metal_plain_colour.vmat" );
		_woodSurface = Surface.FindByName( "wood" );
		_metalSurface = Surface.FindByName( "metal" );
		AddCommand( "triangles", OpenMenu, "Mostra as peças triangulares" );
		AddCommand( "triangleplace", BeginPlacement, "Posiciona uma fundação ou um teto triangular", false, "<1|2>" );
		AddCommand( "trianglecancel", CancelCommand, "Cancela a construção triangular" );

		_assetsReady = HasModel( FoundationModel, true ) && HasModel( RoofModel, true ) && HasModel( CursorModel, false );
		if ( !_assetsReady )
		{
			Puts( "Monte o addon TriangleBuilding Assets com os modelos triangulares e recarregue o plugin." );
			return;
		}

		for ( int kind = 1; kind <= 4; kind++ )
		{
			DefineItem( new PluginItem
			{
				Id = TriangleItemPrefix + kind, Base = "Paper", Title = CraftTitle( kind ),
				Tint = IsMetal( kind ) ? "#a3adb6" : "#b99a72"
			} );
			DefineRecipe( new PluginRecipe
			{
				Result = TriangleItemPrefix + kind, KnownByDefault = true, Duration = 3f,
				Ingredients = { [IsMetal( kind ) ? LowQualityMetal : Planks] = Price( kind ) }
			} );
		}

		foreach ( var piece in _data.Pieces )
			if ( piece.FoundationId == 0 ) RestoreProp( piece );
		foreach ( var piece in _data.Pieces )
			if ( piece.FoundationId != 0 && _props.ContainsKey( piece.FoundationId ) ) RestoreProp( piece );
		SyncWallEnds();
		Every( 0.12f, RefreshPlacements );
		Every( 1f, PruneUnsupportedPieces );
	}

	bool HasModel( string path, bool solid )
	{
		var model = Model.Load( path );
		return model != null && !model.IsError && (!solid || model.PhysicsBounds.Size.z > 1f);
	}

	bool AvailableTo( RustPlayer player )
	{
		return _assetsReady && player != null && !player.IsDead && player.Inventory != null
			&& player.Crafting != null && Playing( player ) == "" && BodyOf( player ) == "";
	}

	bool Knows( RustPlayer player, int kind )
	{
		return Knows( player, Icon( kind ) );
	}

	bool Knows( RustPlayer player, string item )
	{
		foreach ( var recipe in ItemDatabase.Blueprints )
			if ( recipe.Result != null && recipe.Result.Title == item && player.Crafting.IsKnown( recipe ) ) return true;
		return false;
	}

	string CraftTitle( int kind ) => (IsMetal( kind ) ? "Metal" : "Wood") + (IsFoundation( kind ) ? " Triangle Foundation" : " Triangle Roof");
	int CraftKind( string title )
	{
		for ( int kind = 1; kind <= 4; kind++ )
			if ( CraftTitle( kind ) == title ) return kind;
		return 0;
	}

	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount )
	{
		int kind = CraftKind( item?.DisplayTitle );
		return kind > 0 && (!_assetsReady || StockBlocked() || !Knows( player, kind )) ? false : (bool?)null;
	}

	bool IsMetal( int kind ) => kind >= 3;
	bool IsFoundation( int kind ) => kind == 1 || kind == 3;
	string Label( RustPlayer player, int kind ) => IsMetal( kind )
		? T( player, IsFoundation( kind ) ? "Metal triangular foundation" : "Flat metal triangular roof" )
		: T( player, IsFoundation( kind ) ? "Triangular foundation" : "Flat triangular roof" );
	string Icon( int kind ) => (IsMetal( kind ) ? "Metal " : "Wood ") + (IsFoundation( kind ) ? "Foundation" : "Ceiling");
	string ModelPath( int kind ) => IsFoundation( kind ) ? FoundationModel : RoofModel;
	int Price( int kind )
	{
		int units = IsMetal( kind ) ? (IsFoundation( kind ) ? _config.MetalFoundationLqm : _config.MetalRoofLqm)
			: (IsFoundation( kind ) ? _config.FoundationPlanks : _config.RoofPlanks);
		return Math.Clamp( units, 1, 1000 );
	}

	TriangleBuildingPayment GetTrianglePayment( RustPlayer player, int kind )
	{
		if ( ToolsActive() && HoldsPlan( player ) && !IsMetal( kind ) )
		{
			var price = CallPlugin( "BuildingTools", "triangle-twig-quote", player.SteamId, Price( kind ).ToString() );
			return int.TryParse( price, out var amount ) ? new TriangleBuildingPayment { Item = "Wood", Amount = amount } : null;
		}
		return GetTierPayment( kind );
	}

	TriangleBuildingPayment GetTierPayment( int kind ) =>
		new TriangleBuildingPayment { Item = IsMetal( kind ) ? LowQualityMetal : Planks, Amount = Price( kind ) };

	bool IsPayment( string payment ) => payment == "auto" || payment == "recipe";

	bool CanPayTriangle( RustPlayer player, TriangleBuildingPayment cost, int beltSlot = -1 )
	{
		if ( cost == null ) return false;
		if ( beltSlot < 0 ) return CountItem( player, cost.Item ) >= cost.Amount;
		var stack = player.Inventory.Get( beltSlot );
		return stack.Definition?.DisplayTitle == cost.Item && stack.Amount >= cost.Amount;
	}

	// BuildingTools queries the available offers. This plugin validates placement.
	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "is-craft-piece" && args.Length == 1 ) return CraftKind( args[0] ) != 0 ? "1" : null;
		if ( method.StartsWith( "hammer-" ) && args.Length > 0 ) return Hammer( method, args );
		if ( method == "available" ) return _assetsReady ? "1" : null;
		if ( method == "select-triangle" && args.Length == 3 && int.TryParse( args[1], out var kindNumber ) )
			return SelectTriangle( FindPlayer( args[0] ), kindNumber, args[2] ) ? "1" : null;
		if ( method == "select-piece" && args.Length >= 2 && args.Length <= 3 )
		{
			var builder = FindPlayer( args[0] );
			var item = ItemDatabase.Find( args[1] );
			if ( !AvailableTo( builder ) || item?.PlaceModel == null || !Knows( builder, item.Title ) ) return null;
			bool plan = ToolsActive();
			if ( plan && (!HoldsPlan( builder ) || item.StructureMaterial == StructureMaterial.Metal) ) return null;
			string paymentMode = args.Length == 3 ? args[2] : "auto";
			if ( !IsPayment( paymentMode ) ) return null;
			var selection = new TriangleBuildingSelection { HeldItem = item, Plan = plan, Payment = paymentMode };
			if ( !CanPlaceHeldPiece( builder, selection ) ) return null;
			string title = T( builder, item.DisplayTitle );
			Select( builder, selection, plan ? T( builder, "{0} · Twig", title ) : title );
			return "1";
		}
		if ( method != "offers" || args.Length < 1 || args.Length > 3 ) return null;

		var player = FindPlayer( args[0] );
		if ( !AvailableTo( player ) || (ToolsActive() && !HoldsPlan( player )) ) return null;

		var rows = new List<string>();
		if ( args.Length >= 2 && !IsPayment( args[1] ) ) return null;
		int first = args.Length == 3 && args[2] == "metal" ? 3 : 1;
		for ( int kind = first; kind < first + 2; kind++ )
		{
			if ( !Knows( player, kind ) ) continue;
			var cost = GetTrianglePayment( player, kind );
			string note = cost == null ? T( player, "Payment unavailable" ) : $"{cost.Amount} {T( player, cost.Item )}";
			rows.Add( $"{kind}|{Label( player, kind )}|{Icon( kind )}|{note}|{(CanPayTriangle( player, cost ) ? 1 : 0)}" );
		}
		return string.Join( "\n", rows );
	}

	void OpenMenu( ChatCommand cmd )
	{
		var player = cmd.Player;
		if ( player == null ) return;
		if ( !_assetsReady )
		{
			return;
		}
		if ( !AvailableTo( player ) || ToolsActive() ) return;

		var menu = new PluginMenu
		{
			Title = T( player, "Triangular pieces" ),
			Text = T( player, "Pieces appear once you learn their blueprints." ),
			Footer = T( player, "Aim at an edge to snap. On the ground, turn to orient the foundation." ),
			Icon = "change_history",
			Grid = true,
			KeepOpen = true
		};
		for ( int kind = 1; kind <= 4; kind++ )
		{
			if ( !Knows( player, kind ) ) continue;
			var cost = GetTrianglePayment( player, kind );
			if ( cost == null ) continue;
			menu.Buttons.Add( new PluginMenuButton
			{
				Label = Label( player, kind ),
				Item = Icon( kind ),
				Note = $"{cost.Amount} {T( player, cost.Item )}",
				Disabled = !CanPayTriangle( player, cost ),
				Command = $"/triangleplace {kind}"
			} );
		}
		ShowMenu( player, menu );
	}

	void BeginPlacement( ChatCommand cmd )
	{
		if ( int.TryParse( cmd.Arg( 0 ), out var kind ) ) SelectTriangle( cmd.Player, kind, "recipe" );
	}

	bool SelectTriangle( RustPlayer player, int kind, string payment, int beltSlot = -1 )
	{
		if ( kind < 1 || kind > 4 || !AvailableTo( player ) || !Knows( player, kind ) ) return false;
		if ( !IsPayment( payment ) ) return false;
		bool plan = beltSlot < 0 && ToolsActive();
		if ( plan && (!HoldsPlan( player ) || IsMetal( kind )) ) return false;
		var selection = new TriangleBuildingSelection { Kind = kind, Plan = plan, BeltSlot = beltSlot };
		if ( !CanPayTriangle( player, TriangleCost( player, selection ), beltSlot ) ) return false;
		Select( player, selection, plan ? T( player, "{0} · Twig", Label( player, kind ) ) : Label( player, kind ) );
		RefreshTrianglePreview( player, selection );
		return true;
	}

	void Select( RustPlayer player, TriangleBuildingSelection selection, string label )
	{
		Cancel( player );
		_placing[player.SteamId] = selection;
		CloseMenu( player );
		if ( !selection.Plan ) HoldSlot( player, 0 );
		StartPlacing( player, new PluginPlacing
		{
			Model = CursorModel,
			Label = label,
			Color = "#d4cec5",
			Reach = Reach,
			Grid = 0.25f,
			Upright = true
		} );
	}

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		if ( !_placing.ContainsKey( player.SteamId ) ) return;
		var selection = _placing[player.SteamId];
		if ( !AvailableTo( player ) || !CanContinue( player, selection ) )
		{
			Cancel( player );
			return;
		}
		foreach ( var block in player.PluginBlocks )
			if ( block.StartsWith( "BuildingTools.plan\t" ) ) return;
		if ( selection.HeldItem != null )
		{
			if ( selection.HeldItem.DeployableType == DeployableType.Door )
			{
				PlaceDoor( player, selection );
				return;
			}
			if ( ManagedSquareOrAttachment( player, selection, out var managed ) )
			{
				if ( managed != null ) PlaceManaged( player, selection, managed );
				else if ( selection.Plan ) RefreshHeldPiece( player, selection );
				return;
			}
			if ( selection.HeldItem.StructureType == StructureType.Foundation ) PlaceSquare( player, selection );
			else PlaceAttachment( player, selection );
			return;
		}
		int kind = selection.Kind;
		if ( !Knows( player, kind ) )
		{
			Cancel( player );
			return;
		}
		var cost = TriangleCost( player, selection );
		if ( !CanPayTriangle( player, cost, selection.BeltSlot ) ) return;

		var piece = Resolve( player, kind );
		if ( piece == null ) return;
		if ( selection.Plan ) SetTwig( piece );
		piece.Id = _data.NextId;
		var baseItem = ItemDatabase.Find( Icon( kind ) );
		if ( baseItem == null || !AllowsPlacement( player, baseItem, piece.Position, Rotation.FromYaw( piece.Yaw ) ) ) return;
		CommitPiece( player, piece, ModelPath( kind ), cost, selection );
	}

	TriangleBuildingPayment TriangleCost( RustPlayer player, TriangleBuildingSelection selection ) =>
		selection.BeltSlot >= 0
			? new TriangleBuildingPayment { Item = CraftTitle( selection.Kind ), Amount = 1 }
			: GetTrianglePayment( player, selection.Kind );

	void CommitPiece( RustPlayer player, TriangleBuildingPiece piece, string model, TriangleBuildingPayment cost, TriangleBuildingSelection selection )
	{
		if ( !HasPieceCapacity() )
		{
			ClearGhost( player.SteamId );
			Notify( player, new PluginNotice { Text = T( player, "Building limit reached ({0} pieces)", _config.MaxManagedPieces ), Seconds = 2f } );
			return;
		}

		var prop = SpawnProp( model, RenderOrigin( piece ), piece.Yaw, true );
		if ( prop == null || !prop.IsValid() )
		{
			Puts( $"Modelo de construção indisponível: {model}" );
			return;
		}
		string payment;
		if ( cost == null ) payment = ChargeHeldPiece( player, selection );
		else if ( selection.BeltSlot >= 0 )
		{
			var held = player.Inventory.Get( selection.BeltSlot );
			payment = held.Definition?.DisplayTitle == cost.Item && player.Inventory.TakeFromSlot( selection.BeltSlot, cost.Amount )
				? $"{cost.Item}|{cost.Amount}" : null;
		}
		else payment = TakeItem( player, cost.Item, cost.Amount ) ? $"{cost.Item}|{cost.Amount}" : null;
		if ( string.IsNullOrEmpty( payment ) )
		{
			RemoveProp( prop );
			return;
		}
		_data.NextId++;
		piece.PlacedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		_data.Pieces.Add( piece );
		TrackProp( piece, prop );
		if ( !Persist() )
		{
			_props.Remove( piece.Id );
			_data.Pieces.Remove( piece );
			RemoveProp( prop );
			foreach ( var line in payment.Split( '\n' ) )
			{
				var fields = line.Split( '|' );
				if ( fields.Length == 2 && int.TryParse( fields[1], out var amount ) ) Give( player, fields[0], amount );
			}
			Puts( "Não foi possível salvar a peça. O custo foi devolvido." );
		}
		else
		{
			ClearGhost( player.SteamId );
			SyncWallEnds();
			SaveWorldSoon();
			if ( piece.Twig ) PlaySound( "plugin_wood_hit", piece.Position, 12f );
			ShowPlacementCost( player, payment );
		}
	}

	void ShowPlacementCost( RustPlayer player, string payment )
	{
		foreach ( var line in payment.Split( '\n' ) )
		{
			var fields = line.Split( '|' );
			if ( fields.Length != 2 || !int.TryParse( fields[1], out var amount ) || amount <= 0 ) continue;
			Notify( player, new PluginNotice
			{
				Style = "gain", Icon = fields[0], Text = $"−{amount} {T( player, fields[0] )}", Seconds = 2.5f
			} );
		}
	}

	void PlaceAttachment( RustPlayer player, TriangleBuildingSelection selection )
	{
		var item = selection.HeldItem;
		if ( !Knows( player, item.Title ) || !CanPlaceHeldPiece( player, selection ) ) return;

		var piece = ResolveAttachment( player, Aim( player, Reach ), item );
		if ( piece == null ) return;
		var rotation = Rotation.FromYaw( piece.Yaw );
		if ( NoPlacementZone.Blocks( player.Scene, item, piece.Position, rotation ) || !PluginHost.CanBuild( player, item, piece.Position ) ) return;
		piece.Id = _data.NextId;
		CommitPiece( player, piece, item.PlaceModel.Name, null, selection );
	}

	void PlaceSquare( RustPlayer player, TriangleBuildingSelection selection )
	{
		var item = selection.HeldItem;
		if ( !Knows( player, item.Title ) || !CanPlaceHeldPiece( player, selection ) ) return;

		var aim = Aim( player, Reach );
		var candidate = ResolveSquare( player, aim );
		if ( candidate == null ) return;
		var origin = candidate.Position - Vector3.Up * SquareDeckHeight( item );
		var rotation = Rotation.FromYaw( candidate.Yaw );
		if ( !AllowsPlacement( player, item, origin, rotation ) ) return;

		var master = StructureMaster.Create( player.Scene, origin, candidate.Yaw );
		if ( master == null || !master.IsValid() ) return;
		master.OwnerSteamId = player.SteamId;
		var refusal = master.Validate( StructureType.Foundation, item.StructureMaterial, 0, 0, 0, null, 0 );
		var built = string.IsNullOrEmpty( refusal ) ? master.Spawn( item, 0, 0, 0, 0 ) : null;
		string payment = built != null && built.IsValid() ? ChargeHeldPiece( player, selection ) : null;
		if ( string.IsNullOrEmpty( payment ) )
		{
			master.GameObject.Destroy();
			return;
		}
		built.PlacedBy = player.SteamId;
		built.PlacedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		PluginHost.Built( player, built.GameObject );
		ClearGhost( player.SteamId );
		SaveWorldSoon();
		ShowPlacementCost( player, payment );
	}

	BuildingPlacer.Placement NativePlacement( RustPlayer player, ItemDefinition item )
	{
		var placer = player.Components.Get<BuildingPlacer>();
		if ( placer == null ) return default;
		var place = placer.Compute( item );
		if ( place.Valid && item.StructureType == StructureType.Foundation && OverlapsTriangle( place.Position, SquareCorners( place.Position, place.Rotation ) ) )
			place.Valid = false;
		return place;
	}

	int HeldPieceSlot( PlayerInventory inventory, string item, int beltSlot )
	{
		if ( beltSlot >= 0 && inventory.Get( beltSlot ).Definition?.Title == item ) return beltSlot;
		for ( int slot = 0; slot < PlayerInventory.MainSlots + PlayerInventory.BeltSlots; slot++ )
			if ( inventory.Get( slot ).Definition?.Title == item ) return slot;
		return -1;
	}

	bool CanPlaceHeldPiece( RustPlayer player, TriangleBuildingSelection selection )
	{
		string item = selection.HeldItem.Title;
		return (!selection.Plan && selection.Payment == "auto" && HeldPieceSlot( player.Inventory, item, selection.BeltSlot ) >= 0)
			|| CallPlugin( "BuildingTools", "placement-available", player.SteamId, item, selection.Payment ) == "1";
	}

	string ChargeHeldPiece( RustPlayer player, TriangleBuildingSelection selection )
	{
		string item = selection.HeldItem.Title;
		int slot = !selection.Plan && selection.Payment == "auto" ? HeldPieceSlot( player.Inventory, item, selection.BeltSlot ) : -1;
		if ( slot >= 0 ) return player.Inventory.TakeFromSlot( slot, 1 ) ? $"{item}|1" : null;
		return CallPlugin( "BuildingTools", "placement-pay", player.SteamId, item, selection.Payment );
	}

	TriangleBuildingPiece Resolve( RustPlayer player, int kind, bool showBlocked = false )
	{
		var aim = Aim( player, Reach );
		if ( aim == null ) return null;

		var support = AimedFoundation( player, aim );
		var piece = new TriangleBuildingPiece
		{
			Owner = player.SteamId,
			Metal = IsMetal( kind ),
			Health = IsFoundation( kind ) ? 350f : 250f
		};
		if ( piece.Metal ) piece.Health = ItemDatabase.Find( Icon( kind ) )?.MaxHealth ?? piece.Health;
		if ( !IsFoundation( kind ) )
		{
			bool walls = UsesWalls();
			piece.WallSupported = walls;
			piece.RequiresPillars = !walls;
			if ( walls && ResolveRoofAtWall( player, aim, piece, out var attached, showBlocked ) ) return attached;
			if ( support != null && !support.Square && MayUseBuilding( player, support.Owner ) && !HasRoof( support.Id )
				&& (walls ? HasWallSupport( player.Scene, Footprint( support ) ) : HasRoofSupports( player.Scene, support, piece.Metal, ToolsActive() ))
				&& RoofFits( player.Scene, support.Position, Footprint( support ), Model.Load( RoofModel ) ) )
			{
				piece.FoundationId = support.Id;
				piece.Position = support.Position;
				piece.Yaw = support.Yaw;
			}
			else if ( showBlocked && support != null && !support.Square )
			{
				piece.Position = support.Position;
				piece.Yaw = support.Yaw;
				return Blocked( piece, true );
			}
			else return showBlocked ? BlockedAtAim( player, aim, piece ) : null;
		}
		else if ( !PlaceFoundation( player, piece, aim, support ) )
			return showBlocked ? BlockedAtAim( player, aim, piece, true ) : null;

		if ( (piece.Position - player.WorldPosition).Length > 290f ) return Blocked( piece, showBlocked );
		return piece;
	}

	TriangleBuildingPiece Blocked( TriangleBuildingPiece piece, bool showBlocked )
	{
		if ( !showBlocked ) return null;
		piece.BlockedPreview = true;
		return piece;
	}

	TriangleBuildingPiece BlockedAtAim( RustPlayer player, PluginAim aim, TriangleBuildingPiece piece, bool foundation = false )
	{
		if ( aim == null ) return null;
		PositionAtAim( player, piece, aim.Point, foundation );
		return Blocked( piece, true );
	}

	bool ResolveRoofAtWall( RustPlayer player, PluginAim aim, TriangleBuildingPiece candidate, out TriangleBuildingPiece roof, bool showBlocked = false )
	{
		roof = null;
		if ( aim?.Target == null ) return false;
		var managed = FindPiece( aim.Target );
		var native = managed == null ? aim.Target.Components.GetInAncestorsOrSelf<StructurePiece>() : null;
		if ( (managed != null && PieceItem( managed )?.StructureType == StructureType.Ceiling) || native?.Type == StructureType.Ceiling )
		{
			candidate.Position = managed?.Position ?? native.WorldPosition;
			candidate.Yaw = managed?.Yaw ?? native.WorldRotation.Yaw();
			roof = Blocked( candidate, showBlocked );
			return true;
		}
		Vector3 midpoint;
		float yaw;
		float wallHeight;
		string owner;
		if ( managed != null && IsWall( managed ) )
		{
			midpoint = managed.Position;
			yaw = managed.Yaw;
			owner = managed.Owner;
			wallHeight = PieceItem( managed ).PlaceModel.Bounds.Maxs.z;
		}
		else if ( native != null && IsWallType( native.Type ) )
		{
			midpoint = native.WorldPosition;
			yaw = native.WorldRotation.Yaw();
			owner = OwnerOf( native.GameObject );
			wallHeight = native.Definition.PlaceModel.Bounds.Maxs.z;
		}
		else return false;

		var normal = Rotation.FromYaw( yaw ) * Vector3.Left;
		bool opposite = Vector3.Dot( player.Controller.EyePosition - midpoint, normal ) < 0f;
		if ( aim.Point.z - midpoint.z >= wallHeight * 0.75f ) opposite = !opposite;
		if ( opposite )
		{
			normal = -normal;
			yaw += 180f;
		}
		var preferredSide = normal;
		float preferredYaw = yaw;
		bool mayUse = MayUseBuilding( player, owner );
		for ( int side = 0; side < 2; side++ )
		{
			candidate.Position = midpoint + normal * (candidate.Square ? HalfEdge : InnerRadius);
			candidate.Yaw = yaw;
			if ( mayUse && (candidate.Position - player.WorldPosition).LengthSquared <= 290f * 290f
				&& RoofFits( player.Scene, candidate.Position, Footprint( candidate ), Model.Load( PlacedModel( candidate ) ) ) )
			{
				candidate.WallSupported = true;
				roof = candidate;
				return true;
			}
			normal = -normal;
			yaw += 180f;
		}
		candidate.Position = midpoint + preferredSide * (candidate.Square ? HalfEdge : InnerRadius);
		candidate.Yaw = preferredYaw;
		roof = Blocked( candidate, showBlocked );
		return true;
	}

	bool RoofFits( Scene scene, Vector3 center, List<Vector3> footprint, Model model )
	{
		var slab = RoofSlab( center, model );
		foreach ( var piece in _data.Pieces )
			if ( _props.ContainsKey( piece.Id )
				&& (piece.Position - center).WithZ( 0f ).LengthSquared < 280f * 280f
				&& PieceItem( piece )?.StructureType == StructureType.Ceiling
				&& SlabsIntersect( slab, RoofSlab( piece.Position, Model.Load( PlacedModel( piece ) ) ) )
				&& Overlaps( footprint, Footprint( piece ) ) ) return false;
		foreach ( var piece in scene.GetAllComponents<StructurePiece>() )
			if ( piece.Type == StructureType.Ceiling
				&& (piece.WorldPosition - center).WithZ( 0f ).LengthSquared < 280f * 280f
				&& SlabsIntersect( slab, RoofSlab( piece.WorldPosition, piece.Definition.PlaceModel ) )
				&& Overlaps( footprint, SquareCorners( piece.WorldPosition, piece.WorldRotation ) ) ) return false;
		return true;
	}

	Vector2 RoofSlab( Vector3 origin, Model model )
	{
		var bounds = model.PhysicsBounds.Size.z > 0f ? model.PhysicsBounds : model.Bounds;
		return new Vector2( origin.z + bounds.Mins.z, origin.z + bounds.Maxs.z );
	}

	bool SlabsIntersect( Vector2 first, Vector2 second ) => first.x < second.y - 0.25f && second.x < first.y - 0.25f;

	bool AimingInsideFoundation( RustPlayer player, PluginAim aim )
	{
		if ( aim?.Target == null || aim.Normal.z < 0.85f ) return false;
		var managed = FindPiece( aim.Target );
		var native = NativeFoundation( aim.Target );
		var footprint = managed != null && IsManagedFoundation( managed ) ? Footprint( managed )
			: native != null ? SquareCorners( SquareTop( native ), native.WorldRotation ) : null;
		if ( footprint == null ) return false;
		// Only an intentional edge aim can snap off the top of an occupied foundation.
		float edgeBand = FreeFoundationGap( player ).HasValue ? PreferFreeSnapRange() : EdgeAimDistance;
		return EdgeDistance( aim.Point, footprint, out _, out _ ) > edgeBand;
	}

	bool PlaceFoundation( RustPlayer player, TriangleBuildingPiece piece, PluginAim aim, TriangleBuildingPiece support, bool allowGround = true )
	{
		if ( AimingInsideFoundation( player, aim ) ) return false;
		var gap = FreeFoundationGap( player );
		if ( gap.HasValue && PlaceGroundFoundation( player, piece, aim, gap.Value ) ) return true;
		float assistRange = gap.HasValue ? PreferFreeSnapRange() : float.MaxValue;
		var margin = FoundationGroundMargin();
		if ( margin.HasValue && (!piece.Square || gap.HasValue || !allowGround)
			&& SnapFoundationFromGround( player, piece, aim, margin.Value, aimRadius: assistRange ) ) return true;

		var square = FoundationTarget( player, aim );
		float inset = piece.Square ? HalfEdge : InnerRadius;
		if ( support != null && support.FoundationId == 0 && MayUseBuilding( player, support.Owner ) )
			return SnapToFreeEdge( player, piece, support.Position, Footprint( support ), aim.Point, inset, assistRange );
		else if ( square != null && MayUseBuilding( player, OwnerOf( square.GameObject ) ) )
		{
			var center = SquareTop( square );
			return SnapToFreeEdge( player, piece, center, SquareCorners( center, square.WorldRotation ), aim.Point, inset, assistRange );
		}
		if ( !piece.Square && !margin.HasValue && SnapFoundationFromGround( player, piece, aim, 0f, true ) ) return true;
		return allowGround && !gap.HasValue && PlaceGroundFoundation( player, piece, aim, 0f );
	}

	bool PlaceGroundFoundation( RustPlayer player, TriangleBuildingPiece piece, PluginAim aim, float gap )
	{
		if ( aim.Kind != "world" || aim.Normal.z < 0.85f ) return false;
		PositionAtAim( player, piece, aim.Point, true );
		return (piece.Position - player.WorldPosition).Length <= 290f && FoundationFits( player, piece.Position, Footprint( piece ), gap );
	}

	void PositionAtAim( RustPlayer player, TriangleBuildingPiece piece, Vector3 point, bool foundation )
	{
		piece.Position = point + Vector3.Up * (foundation ? 12f : 0f);
		var facing = point - player.WorldPosition;
		double degrees = Math.Atan2( facing.y, facing.x ) * 180d / Math.PI;
		piece.Yaw = (float)Math.Round( degrees / 15d ) * 15f;
	}

	float? FoundationGroundMargin() =>
		float.TryParse( CallPlugin( "SnapAssist", "foundation-ground-margin" ), out var margin ) ? margin : (float?)null;

	bool SnapFoundationFromGround( RustPlayer player, TriangleBuildingPiece piece, PluginAim aim )
	{
		var margin = FoundationGroundMargin();
		return margin.HasValue && SnapFoundationFromGround( player, piece, aim, margin.Value );
	}

	bool SnapFoundationFromGround( RustPlayer player, TriangleBuildingPiece piece, PluginAim aim, float margin, bool squaresOnly = false, float aimRadius = 0f )
	{
		if ( aim?.Kind != "world" || aim.Normal.z < 0.85f ) return false;

		var hit = aim.Point;
		float reach = squaresOnly ? HalfEdge + InnerRadius * 3f : HalfEdge * 4f + margin;
		float best = float.MaxValue;
		var candidate = new TriangleBuildingPiece { Square = piece.Square };
		foreach ( var foundation in _data.Pieces )
		{
			var offset = foundation.Position - hit;
			if ( Math.Abs( offset.z ) > 45f || offset.WithZ( 0f ).LengthSquared > reach * reach
				|| (squaresOnly && !foundation.Square) || !IsManagedFoundation( foundation ) || !_props.ContainsKey( foundation.Id )
				|| !MayUseBuilding( player, foundation.Owner ) ) continue;
			ScoreGroundEdges( player, piece, candidate, hit, foundation.Position, Footprint( foundation ), margin, aimRadius, ref best );
		}

		var radius = new Vector3( reach, reach, 45f );
		var squares = new HashSet<StructurePiece>();
		foreach ( var nearby in player.Scene.FindInPhysics( new BBox( hit - radius, hit + radius ) ) )
		{
			var foundation = NativeFoundation( nearby );
			if ( foundation == null || !squares.Add( foundation ) || !MayUseBuilding( player, OwnerOf( foundation.GameObject ) ) ) continue;
			var center = SquareTop( foundation );
			if ( Math.Abs( center.z - hit.z ) > 45f || (squaresOnly && (center - hit).WithZ( 0f ).LengthSquared > reach * reach) ) continue;
			ScoreGroundEdges( player, piece, candidate, hit, center, SquareCorners( center, foundation.WorldRotation ), margin, aimRadius, ref best );
		}
		return best < float.MaxValue;
	}

	void ScoreGroundEdges( RustPlayer player, TriangleBuildingPiece piece, TriangleBuildingPiece candidate, Vector3 hit,
		Vector3 center, List<Vector3> corners, float margin, float aimRadius, ref float best )
	{
		float inset = piece.Square ? HalfEdge : InnerRadius;
		float depthLimit = piece.Square ? HalfEdge * 2f : InnerRadius * 3f;
		for ( int i = 0; i < corners.Count; i++ )
		{
			var start = corners[i];
			var end = corners[(i + 1) % corners.Count];
			var midpoint = (start + end) * 0.5f;
			var outward = (midpoint - center).Normal;
			var offset = (hit - midpoint).WithZ( 0f );
			float depth = Vector3.Dot( offset, outward );
			if ( depth < 0f || depth > depthLimit + margin ) continue;
			float across = Math.Abs( Vector3.Dot( offset, (end - start).Normal ) );
			float halfWidth = piece.Square ? HalfEdge : HalfEdge * Math.Max( 0f, 1f - depth / depthLimit );
			if ( across > halfWidth + margin ) continue;

			// Favor the footprint under the cursor over a neighboring edge reached by the margin.
			float score = (offset - outward * inset).LengthSquared;
			if ( aimRadius > 0f && score > aimRadius * aimRadius ) continue;
			if ( depth > depthLimit || across > halfWidth ) score += HalfEdge * HalfEdge * 4f;
			if ( score >= best || !TryFoundationEdge( player, candidate, center, corners, i, inset ) ) continue;
			best = score;
			piece.Position = candidate.Position;
			piece.Yaw = candidate.Yaw;
		}
	}

	TriangleBuildingPiece ResolveSquare( RustPlayer player, PluginAim aim )
	{
		if ( aim == null ) return null;
		var candidate = new TriangleBuildingPiece { Square = true };
		var support = AimedFoundation( player, aim );
		if ( FoundationGroundMargin().HasValue )
			return PlaceFoundation( player, candidate, aim, support, false ) ? candidate : null;
		if ( support == null || support.FoundationId != 0 || !MayUseBuilding( player, support.Owner ) ) return null;

		return SnapToFreeEdge( player, candidate, support.Position, Footprint( support ), aim.Point, HalfEdge ) ? candidate : null;
	}

	TriangleBuildingPiece ResolveAttachment( RustPlayer player, PluginAim aim, ItemDefinition item )
	{
		var support = AimedFoundation( player, aim );
		if ( support == null || !MayUseBuilding( player, support.Owner ) ) return null;
		var corners = Footprint( support );
		var piece = new TriangleBuildingPiece
		{
			FoundationId = support.Id,
			Attachment = item.Title,
			Pillarless = UsesWalls(),
			Owner = player.SteamId,
			Health = item.MaxHealth,
			Yaw = support.Yaw
		};

		if ( item.StructureType == StructureType.Pillar )
		{
			float nearest = EdgeAimDistance;
			bool found = false;
			foreach ( var corner in corners )
			{
				float distance = (aim.Point - corner).WithZ( 0f ).Length;
				if ( distance >= nearest ) continue;
				nearest = distance;
				piece.Position = corner;
				found = true;
			}
			if ( !found || HasPillar( player.Scene, piece.Position, null ) ) return null;
		}
		else
		{
			if ( !ResolveWallSpan( player.Scene, corners, aim.Point, ToolsActive() ? null : item.StructureMaterial, piece ) ) return null;
		}
		return (piece.Position - player.WorldPosition).Length <= 290f ? piece : null;
	}

	bool ResolveWallSpan( Scene scene, List<Vector3> corners, Vector3 hit, StructureMaterial? material, TriangleBuildingPiece piece )
	{
		float nearest = EdgeAimDistance * EdgeAimDistance;
		bool found = false;
		for ( int i = 0; i < corners.Count; i++ )
		{
			var start = corners[i];
			var end = corners[(i + 1) % corners.Count];
			float distance = DistanceToEdgeSquared( hit, start, end );
			if ( distance >= nearest || (!piece.Pillarless && (!HasPillar( scene, start, material ) || !HasPillar( scene, end, material ))) ) continue;
			var midpoint = (start + end) * 0.5f;
			if ( WallAt( scene, midpoint ) ) continue;
			nearest = distance;
			piece.Position = midpoint;
			var edge = end - start;
			piece.Yaw = (float)(Math.Atan2( edge.y, edge.x ) * 180d / Math.PI);
			found = true;
		}
		return found;
	}

	TriangleBuildingPiece ResolvePillarlessWall( RustPlayer player, PluginAim aim, ItemDefinition item, bool showBlocked = false )
	{
		var targeted = FindPiece( aim?.Target );
		var targetedSquare = NativeFoundation( aim?.Target );
		if ( targeted != null && IsWall( targeted ) )
			return Blocked( new TriangleBuildingPiece { Position = targeted.Position, Yaw = targeted.Yaw, Attachment = item.Title, Square = targeted.Square }, showBlocked );
		var nativeWall = aim?.Target?.Components.GetInAncestorsOrSelf<StructurePiece>();
		if ( nativeWall != null && IsWallType( nativeWall.Type ) )
			return Blocked( new TriangleBuildingPiece { Position = nativeWall.WorldPosition, Yaw = nativeWall.WorldRotation.Yaw(), Attachment = item.Title, Square = true }, showBlocked );
		// For a ray above the deck, target the future wall face without looking through existing solids.
		var eye = player.Controller.EyePosition;
		var forward = player.Controller.EyeAngles.Forward;
		var ray = player.Scene.Trace.Ray( eye, eye + forward * (Reach * 39.3701f) )
			.IgnoreGameObjectHierarchy( player.GameObject ).Run();
		float rayLength = ray.Hit ? (ray.EndPosition - eye).Length : Reach * 39.3701f;
		float wallHeight = item.PlaceModel.Bounds.Maxs.z;
		bool deckAim = aim != null && !AimedTooHigh( aim, targeted );

		var choices = new List<TriangleBuildingWallSnap>();
		foreach ( var foundation in _data.Pieces )
		{
			if ( !IsManagedFoundation( foundation ) || !MayUseBuilding( player, foundation.Owner )
				|| !_props.ContainsKey( foundation.Id ) || !NearWallPlayer( player, foundation.Position, wallHeight ) ) continue;
			var sample = new TriangleBuildingPiece { FoundationId = foundation.Id, Square = foundation.Square };
			ScoreWallEdges( choices, Footprint( foundation ), sample, player, deckAim ? aim.Point : (Vector3?)null,
				targeted == foundation, rayLength, wallHeight );
		}

		var amount = new Vector3( 290f + HalfEdge, 290f + HalfEdge, 290f );
		var origin = player.WorldPosition;
		var squares = new HashSet<StructurePiece>();
		foreach ( var nearby in player.Scene.FindInPhysics( new BBox( origin - amount, origin + amount ) ) )
		{
			var foundation = NativeFoundation( nearby );
			if ( foundation == null || !squares.Add( foundation ) || !MayUseBuilding( player, OwnerOf( foundation.GameObject ) ) ) continue;
			var center = SquareTop( foundation );
			if ( !NearWallPlayer( player, center, wallHeight ) ) continue;
			var sample = new TriangleBuildingPiece { NativeAnchor = foundation.WorldPosition, NativeAnchorOwner = OwnerOf( foundation.GameObject ), Square = true };
			ScoreWallEdges( choices, SquareCorners( center, foundation.WorldRotation ), sample, player,
				deckAim ? aim.Point : (Vector3?)null, targetedSquare == foundation, rayLength, wallHeight );
		}

		TriangleBuildingWallSnap best = null;
		TriangleBuildingWallSnap previous = null;
		_previews.TryGetValue( player.SteamId, out var preview );
		foreach ( var option in choices )
		{
			if ( best == null || option.Score < best.Score ) best = option;
			if ( preview != null && !preview.Blocked && preview.Model == item.PlaceModel.Name && SameAnchor( option.Piece.Position, preview.Position )
				&& (previous == null || option.Score < previous.Score) ) previous = option;
		}
		if ( best == null ) return null;
		bool occupied = WallAt( player.Scene, best.Piece.Position );
		if ( !occupied && previous != null && previous.Score <= best.Score + WallSnapHysteresis && !WallAt( player.Scene, previous.Piece.Position ) )
		{
			best = previous;
			best.Piece.Yaw = preview.Yaw;
		}
		var piece = best.Piece;
		piece.Pillarless = true;
		piece.Owner = player.SteamId;
		piece.Attachment = item.Title;
		piece.Metal = item.StructureMaterial == StructureMaterial.Metal;
		piece.Health = item.MaxHealth;
		return occupied ? Blocked( piece, showBlocked ) : piece;
	}

	bool AimedTooHigh( PluginAim aim, TriangleBuildingPiece target )
	{
		if ( target != null && IsWall( target ) ) return aim.Point.z - target.Position.z > WallSnapDeckHeight;
		var native = aim.Target?.Components.GetInAncestorsOrSelf<StructurePiece>();
		return native != null && IsWallType( native.Type ) && aim.Point.z - native.WorldPosition.z > WallSnapDeckHeight;
	}

	bool NearWallPlayer( RustPlayer player, Vector3 center, float wallHeight )
	{
		var offset = center - player.WorldPosition;
		float reach = 290f + HalfEdge;
		return offset.z >= -wallHeight - WallSnapDeckHeight && offset.z <= 290f && offset.WithZ( 0f ).LengthSquared <= reach * reach;
	}

	void ScoreWallEdges( List<TriangleBuildingWallSnap> choices, List<Vector3> corners, TriangleBuildingPiece anchor,
		RustPlayer player, Vector3? hit, bool targeted, float rayLength, float wallHeight )
	{
		var eye = player.Controller.EyePosition;
		var forward = player.Controller.EyeAngles.Forward;
		var direction = forward.WithZ( 0f ).Normal;
		// Aimed down, the deck guides placement. Around eye level, aim across the foundations.
		bool preferFar = forward.z >= -0.02f;
		float sideMargin = preferFar ? 35f : 14f;
		for ( int i = 0; i < corners.Count; i++ )
		{
			var start = corners[i];
			var end = corners[(i + 1) % corners.Count];
			var position = (start + end) * 0.5f;
			if ( (position - player.WorldPosition).LengthSquared > 290f * 290f ) continue;
			var edge = end - start;
			var tangent = edge.Normal;
			float score = float.MaxValue;
			if ( hit.HasValue && Math.Abs( hit.Value.z - start.z ) <= WallSnapDeckHeight )
			{
				float distance = (float)Math.Sqrt( DistanceToEdgeSquared( hit.Value, start, end ) );
				if ( distance <= WallSnapDistance )
				{
					float offset = Vector3.Dot( (hit.Value - start).WithZ( 0f ), tangent );
					float cornerDistance = Math.Min( offset, edge.Length - offset );
					float cornerWeight = Math.Clamp( (24f - cornerDistance) / 24f, 0f, 1f );
					score = distance + cornerWeight * (6f + 5f * Math.Abs( Vector3.Dot( tangent, direction ) ));
				}
			}

			var normal = new Vector3( -tangent.y, tangent.x, 0f );
			float facing = Vector3.Dot( forward, normal );
			if ( Math.Abs( facing ) >= 0.08f )
			{
				float travel = Vector3.Dot( start - eye, normal ) / facing;
				var projected = eye + forward * travel - start;
				float offset = Vector3.Dot( projected, tangent );
				if ( travel >= 0f && travel <= rayLength + 4f && projected.z >= 4f
					&& projected.z <= wallHeight + (preferFar ? 16f : 0f) && offset >= -sideMargin && offset <= edge.Length + sideMargin )
				{
					float overhang = Math.Max( 0f, Math.Max( -offset, offset - edge.Length ) );
					float faceScore = preferFar
						? overhang * 0.55f - travel * 0.12f + (1f - Math.Abs( facing )) * 30f
							+ Math.Max( 0f, projected.z - wallHeight ) * 0.65f
						: overhang * 2f + travel * 0.06f;
					score = Math.Min( score, faceScore - 20f );
				}
			}
			if ( score == float.MaxValue ) continue;
			if ( targeted ) score -= 4f;
			choices.Add( new TriangleBuildingWallSnap
			{
				Score = score,
				Piece = new TriangleBuildingPiece
				{
					FoundationId = anchor.FoundationId,
					NativeAnchor = anchor.NativeAnchor,
					NativeAnchorOwner = anchor.NativeAnchorOwner,
					Square = anchor.Square,
					Position = position,
					Yaw = (float)(Math.Atan2( edge.y, edge.x ) * 180d / Math.PI)
				}
			} );
		}
	}


	bool WallAt( Scene scene, Vector3 position, TriangleBuildingSupports supports = null )
	{
		foreach ( var existing in supports?.Walls ?? _data.Pieces )
			if ( SameAnchor( existing.Position, position ) && _props.ContainsKey( existing.Id ) && (supports != null || IsWall( existing )) ) return true;
		foreach ( var existing in supports?.Native ?? scene.GetAllComponents<StructurePiece>() )
			if ( existing.IsValid() && IsWallType( existing.Type ) && SameAnchor( existing.WorldPosition, position ) ) return true;
		return false;
	}

	TriangleBuildingPiece AimedFoundation( RustPlayer player, PluginAim aim )
	{
		if ( aim == null ) return null;
		var target = FindPiece( aim?.Target );
		if ( target != null )
		{
			if ( target.NativeAnchor.HasValue ) return null;
			if ( IsManagedFoundation( target ) ) return target;
			if ( string.IsNullOrEmpty( target.Attachment ) ) return null;
			return _data.Pieces.Find( piece => piece.Id == target.FoundationId );
		}
		if ( aim.Kind != "world" ) return null;

		TriangleBuildingPiece nearest = null;
		float distanceLimit = 28f;
		foreach ( var piece in _data.Pieces )
		{
			if ( !IsManagedFoundation( piece ) || !MayUseBuilding( player, piece.Owner ) || !_props.ContainsKey( piece.Id ) ) continue;
			var offset = aim.Point - piece.Position;
			if ( Math.Abs( offset.z ) > 45f || offset.WithZ( 0f ).LengthSquared > 150f * 150f ) continue;
			float distance = EdgeDistance( aim.Point, Footprint( piece ), out _, out _ );
			if ( distance >= distanceLimit ) continue;
			nearest = piece;
			distanceLimit = distance;
		}
		return nearest;
	}

	bool HasPillar( Scene scene, Vector3 position, StructureMaterial? material, TriangleBuildingSupports supports = null )
	{
		foreach ( var piece in supports?.Pillars ?? _data.Pieces )
		{
			if ( string.IsNullOrEmpty( piece.Attachment ) || !SameAnchor( piece.Position, position ) || !_props.ContainsKey( piece.Id ) ) continue;
			var item = ItemDatabase.Find( piece.Attachment );
			if ( item != null && item.StructureType == StructureType.Pillar && (!material.HasValue || material.Value == item.StructureMaterial) ) return true;
		}
		foreach ( var piece in supports?.Native ?? scene.GetAllComponents<StructurePiece>() )
			if ( piece.IsValid() && piece.Type == StructureType.Pillar && SameAnchor( piece.WorldPosition, position )
				&& (!material.HasValue || material.Value == piece.Definition.StructureMaterial) ) return true;
		return false;
	}

	bool SameAnchor( Vector3 first, Vector3 second ) => (first - second).LengthSquared < 64f;

	bool IsWall( TriangleBuildingPiece piece )
	{
		return !string.IsNullOrEmpty( piece.Attachment ) && IsWallType( ItemDatabase.Find( piece.Attachment )?.StructureType );
	}

	bool IsWallType( StructureType? type ) => type == StructureType.Wall || type == StructureType.Doorway || type == StructureType.WindowWall;

	bool SnapsToTriangle( StructureType type ) => type == StructureType.Foundation || type == StructureType.Pillar || IsWallType( type );

	bool FoundationFits( RustPlayer player, Vector3 center, List<Vector3> footprint, float gap = 0f )
	{
		if ( OverlapsTriangle( center, footprint, gap ) ) return false;

		float extent = 145f + gap;
		var area = new BBox( center - new Vector3( extent, extent, 48f ), center + new Vector3( extent, extent, 24f ) );
		foreach ( var nearby in player.Scene.FindInPhysics( area ) )
		{
			var existing = NativeFoundation( nearby );
			if ( existing != null && FoundationsConflict( footprint, SquareCorners( SquareTop( existing ), existing.WorldRotation ), gap ) )
				return false;
		}
		return GroundSupports( player, center, footprint );
	}

	bool OverlapsTriangle( Vector3 center, List<Vector3> footprint, float gap = 0f )
	{
		float search = 290f + gap;
		foreach ( var other in _data.Pieces )
		{
			if ( !IsManagedFoundation( other ) || !_props.ContainsKey( other.Id ) ) continue;
			if ( (other.Position - center).WithZ( 0f ).LengthSquared > search * search ) continue;
			if ( FoundationsConflict( footprint, Footprint( other ), gap ) ) return true;
		}
		return false;
	}

	bool FoundationsConflict( List<Vector3> first, List<Vector3> second, float gap )
	{
		if ( Overlaps( first, second ) ) return true;
		if ( gap <= 0f ) return false;
		foreach ( var point in first )
			if ( EdgeDistance( point, second, out _, out _ ) < gap ) return true;
		foreach ( var point in second )
			if ( EdgeDistance( point, first, out _, out _ ) < gap ) return true;
		return false;
	}

	StructurePiece NativeFoundation( GameObject obj )
	{
		if ( obj == null ) return null;
		var piece = obj.Components.GetInAncestorsOrSelf<StructurePiece>();
		if ( piece == null || piece.Type != StructureType.Foundation || piece.Definition?.PlaceModel == null ) return null;
		return piece;
	}

	StructurePiece FoundationTarget( RustPlayer player, PluginAim aim )
	{
		var direct = NativeFoundation( aim.Target );
		if ( direct != null || aim.Kind != "world" ) return direct;
		StructurePiece best = null;
		float nearest = FoundationCaptureRange() ?? 28f;
		var point = aim.Point;
		float extent = nearest + 12f;
		var area = new BBox( point - new Vector3( extent, extent, 12f ), point + new Vector3( extent, extent, 45f ) );
		foreach ( var nearby in player.Scene.FindInPhysics( area ) )
		{
			var candidate = NativeFoundation( nearby );
			if ( candidate == null || !MayUseBuilding( player, OwnerOf( candidate.GameObject ) ) ) continue;
			var center = SquareTop( candidate );
			if ( Math.Abs( center.z - point.z ) > 45f ) continue;
			float distance = EdgeDistance( point, SquareCorners( center, candidate.WorldRotation ), out _, out _ );
			if ( distance >= nearest ) continue;
			nearest = distance;
			best = candidate;
		}
		return best;
	}

	Vector3 SquareTop( StructurePiece square )
	{
		return square.WorldPosition + Vector3.Up * SquareDeckHeight( square.Definition );
	}

	float SquareDeckHeight( ItemDefinition item )
	{
		// The wood model's trim extends four units above the walkable deck.
		return item.PlaceModel.Bounds.Maxs.z - (item.Title == "Wood Foundation" ? 4f : 0f);
	}

	List<Vector3> SquareCorners( Vector3 center, Rotation rotation )
	{
		return new List<Vector3>
		{
			center + rotation * new Vector3( -HalfEdge, -HalfEdge, 0f ),
			center + rotation * new Vector3( HalfEdge, -HalfEdge, 0f ),
			center + rotation * new Vector3( HalfEdge, HalfEdge, 0f ),
			center + rotation * new Vector3( -HalfEdge, HalfEdge, 0f )
		};
	}

	void RefreshPlacements()
	{
		foreach ( var player in Players )
		{
			if ( !_placing.ContainsKey( player.SteamId ) )
			{
				TrySnapHeldPiece( player );
				continue;
			}
			var selection = _placing[player.SteamId];
			if ( !AvailableTo( player ) || !CanContinue( player, selection ) || string.IsNullOrEmpty( player.PlacingTool )
				|| !player.PlacingTool.Contains( CursorModel ) )
			{
				Cancel( player );
				continue;
			}
			if ( selection.HeldItem != null )
			{
				RefreshHeldPiece( player, selection );
				continue;
			}
			RefreshTrianglePreview( player, selection );
		}
	}

	void RefreshTrianglePreview( RustPlayer player, TriangleBuildingSelection selection )
	{
		int kind = selection.Kind;
		var piece = Resolve( player, kind, true );
		ShowPlacementPreview( player, ModelPath( kind ), ItemDatabase.Find( Icon( kind ) ), piece,
			HasPieceCapacity() && CanPayTriangle( player, TriangleCost( player, selection ), selection.BeltSlot ) );
	}

	void TrySnapHeldPiece( RustPlayer player )
	{
		if ( !string.IsNullOrEmpty( player.PlacingTool ) || !AvailableTo( player ) ) return;
		var item = player.Inventory.ActiveStack.Definition;
		if ( item?.DeployableType == DeployableType.Door && item.PlaceModel != null )
		{
			if ( item.Title != "Wood Gate" && AimedDoorway( player ) != null )
				Select( player, new TriangleBuildingSelection { HeldItem = item, BeltSlot = player.Inventory.ActiveSlotIndex }, item.DisplayTitle );
			return;
		}
		if ( item?.StructureType == StructureType.Foundation && item.PlaceModel != null && FoundationGroundMargin().HasValue )
		{
			if ( CallPlugin( "SnapAssist", "native-held-snap", player.SteamId, item.Title ) == "1" ) return;
			if ( (FreeFoundationGap( player ).HasValue || ResolveSquare( player, Aim( player, Reach ) ) != null) && Knows( player, item.Title ) )
				Select( player, new TriangleBuildingSelection { HeldItem = item, BeltSlot = player.Inventory.ActiveSlotIndex }, item.DisplayTitle );
			return;
		}
		if ( StockBlocked() ) return;
		int kind = CraftKind( item?.DisplayTitle );
		if ( kind > 0 )
		{
			SelectTriangle( player, kind, "recipe", player.Inventory.ActiveSlotIndex );
			return;
		}
		if ( item?.PlaceModel == null ) return;
		var type = item.StructureType;
		if ( type == StructureType.Foundation && FreeFoundationGap( player ).HasValue )
		{
			if ( Knows( player, item.Title ) )
				Select( player, new TriangleBuildingSelection { HeldItem = item, BeltSlot = player.Inventory.ActiveSlotIndex }, item.DisplayTitle );
			return;
		}
		if ( type == StructureType.Foundation && ResolveSquare( player, Aim( player, Reach ) ) != null )
		{
			if ( Knows( player, item.Title ) )
				Select( player, new TriangleBuildingSelection { HeldItem = item, BeltSlot = player.Inventory.ActiveSlotIndex }, item.DisplayTitle );
			return;
		}
		if ( IsTraversal( type ) )
		{
			var travel = ResolveTraversal( player, Aim( player, Reach ), item );
			if ( travel?.TriangleTraversal == true && Knows( player, item.Title ) )
				Select( player, new TriangleBuildingSelection { HeldItem = item, BeltSlot = player.Inventory.ActiveSlotIndex }, item.DisplayTitle );
			return;
		}
		bool pillarless = UsesWalls() && (IsWallType( type ) || type == StructureType.Ceiling);
		if ( !SnapsToTriangle( type ) && !pillarless ) return;
		var aim = Aim( player, Reach );
		var support = AimedFoundation( player, aim );
		if ( pillarless && IsWallType( type ) )
		{
			if ( !Knows( player, item.Title ) || ResolvePillarlessWall( player, aim, item ) == null ) return;
			Select( player, new TriangleBuildingSelection { HeldItem = item, BeltSlot = player.Inventory.ActiveSlotIndex }, item.DisplayTitle );
			return;
		}
		if ( type == StructureType.Ceiling && pillarless
			&& ResolveRoofAtWall( player, aim, NewSquareAttachment( player, item ), out var attached ) )
		{
			if ( attached != null && Knows( player, item.Title ) )
				Select( player, new TriangleBuildingSelection { HeldItem = item, BeltSlot = player.Inventory.ActiveSlotIndex }, item.DisplayTitle );
			return;
		}
		var square = pillarless ? NativeFoundation( aim?.Target ) : null;
		bool managedFoundation = support != null && support.FoundationId == 0 && MayUseBuilding( player, support.Owner ) &&
			(type != StructureType.Ceiling || support.Square);
		bool ownedSquare = square != null && MayUseBuilding( player, OwnerOf( square.GameObject ) );
		if ( (!managedFoundation && !ownedSquare) || !Knows( player, item.Title ) ) return;

		string hint = "Mire numa borda livre";
		if ( item.StructureType == StructureType.Pillar ) hint = "Mire num vértice livre";
		if ( IsWallType( item.StructureType ) && !UsesWalls() ) hint = "Encaixe entre dois pilares do mesmo material";
		Select( player, new TriangleBuildingSelection { HeldItem = item, BeltSlot = player.Inventory.ActiveSlotIndex }, $"{item.DisplayTitle} · {hint}" );
	}

	void RefreshHeldPiece( RustPlayer player, TriangleBuildingSelection selection )
	{
		if ( selection.HeldItem.DeployableType == DeployableType.Door )
		{
			var doorway = AimedDoorway( player );
			if ( doorway == null || player.Inventory.Get( selection.BeltSlot ).Definition != selection.HeldItem ) Cancel( player );
			else
			{
				var doorItem = selection.HeldItem;
				var mount = BuildingPlacer.SocketTransform( doorItem, _props[doorway.Id], 0 );
				// The socket is the hinge. A closed door's mesh is centered half a leaf away.
				var leaf = mount.Item1 + mount.Item2.Forward * (doorItem.PlaceModel.Bounds.Size.x * 0.5f);
				UpdateGhost( player, doorItem.PlaceModel.Name, new TriangleBuildingPiece { Position = leaf, Yaw = mount.Item2.Yaw() }, true );
			}
			return;
		}
		var item = selection.HeldItem;
		bool square = item.StructureType == StructureType.Foundation;
		if ( ManagedSquareOrAttachment( player, selection, out var managed, true ) )
		{
			if ( managed == null )
				managed = BlockedAtAim( player, Aim( player, Reach ), NewSquareAttachment( player, item ), square );
			ShowPlacementPreview( player, managed == null ? item.PlaceModel.Name : PlacedModel( managed ), item, managed,
				HasPieceCapacity() && CanPlaceHeldPiece( player, selection ) && Knows( player, item.Title ) );
			return;
		}
		var aim = Aim( player, Reach );
		if ( square )
		{
			var foundation = ResolveSquare( player, aim );
			if ( foundation != null || FreeFoundationGap( player ).HasValue )
			{
				if ( foundation == null ) foundation = BlockedAtAim( player, aim, NewSquareAttachment( player, item ), true );
				if ( foundation != null ) foundation.Attachment = item.Title;
				ShowPlacementPreview( player, item.PlaceModel.Name, item, foundation, CanPlaceHeldPiece( player, selection ) );
				return;
			}
		}
		var support = AimedFoundation( player, aim );
		var stack = player.Inventory.Get( selection.BeltSlot );
		if ( support == null || support.FoundationId != 0 || !MayUseBuilding( player, support.Owner ) )
		{
			if ( !stack.IsEmpty && stack.Definition == selection.HeldItem )
			{
				Cancel( player );
				if ( !square ) HoldSlot( player, selection.BeltSlot - PlayerInventory.BeltStart + 1 );
			}
			else ClearGhost( player.SteamId );
			return;
		}

		var candidate = !square ? ResolveAttachment( player, aim, item ) : null;
		ShowPlacementPreview( player, item.PlaceModel.Name, item, candidate, HasPieceCapacity() && CanPlaceHeldPiece( player, selection ) );
	}

	void ShowPlacementPreview( RustPlayer player, string model, ItemDefinition item, TriangleBuildingPiece candidate, bool canPay )
	{
		if ( candidate == null || string.IsNullOrEmpty( model ) )
		{
			ClearGhost( player.SteamId );
			return;
		}
		var origin = RenderOrigin( candidate );
		bool blocked = candidate.BlockedPreview || !canPay || item == null || !AllowsPlacement( player, item, origin, Rotation.FromYaw( candidate.Yaw ) );
		UpdateGhost( player, model, new TriangleBuildingPiece { Position = origin, Yaw = candidate.Yaw, BlockedPreview = blocked },
			item?.StructureType == StructureType.Foundation );
	}

	void UpdateGhost( RustPlayer player, string model, TriangleBuildingPiece piece, bool lockToSocket = false )
	{
		if ( piece == null )
		{
			ClearGhost( player.SteamId );
			return;
		}
		if ( _previews.TryGetValue( player.SteamId, out var previous ) && (previous.Model != model || !previous.Prop.IsValid()) )
			ClearGhost( player.SteamId );
		if ( !_previews.ContainsKey( player.SteamId ) )
		{
			var prop = SpawnProp( model, piece.Position, piece.Yaw, false );
			if ( prop == null || !prop.IsValid() ) return;
			SetPropFor( prop, player );
			var renderer = prop.Components.Get<ModelRenderer>();
			if ( renderer != null ) renderer.MaterialOverride = Material.Load( GhostMaterial );
			SetGhostLook( prop, piece.BlockedPreview );
			_previews[player.SteamId] = new TriangleBuildingPreview
			{
				Prop = prop, Position = piece.Position, Yaw = piece.Yaw, Model = model, Blocked = piece.BlockedPreview
			};
			return;
		}
		var preview = _previews[player.SteamId];
		bool colorChanged = preview.Blocked != piece.BlockedPreview;
		if ( colorChanged )
		{
			SetGhostLook( preview.Prop, piece.BlockedPreview );
			preview.Blocked = piece.BlockedPreview;
		}
		if ( (preview.Position - piece.Position).Length < 1f && Math.Abs( preview.Yaw - piece.Yaw ) < 0.5f ) return;
		MoveProp( preview.Prop, piece.Position, piece.Yaw, lockToSocket || colorChanged ? 0f : 0.08f );
		preview.Position = piece.Position;
		preview.Yaw = piece.Yaw;
	}

	void SetGhostLook( GameObject prop, bool blocked )
	{
		string tint = blocked ? "#ef5c556e" : "#76ce906b";
		SetPropLook( prop, tint );
		var sceneObject = prop.Components.Get<ModelRenderer>()?.SceneObject;
		if ( sceneObject.IsValid() && Color.TryParse( tint, out var color ) )
			sceneObject.Attributes.Set( "GhostColor", new Vector4( color.r, color.g, color.b, color.a ) );
	}

	void ClearGhost( string owner )
	{
		if ( !_previews.ContainsKey( owner ) ) return;
		RemoveProp( _previews[owner].Prop );
		_previews.Remove( owner );
	}

	bool GroundSupports( RustPlayer player, Vector3 center, List<Vector3> footprint )
	{
		if ( !GroundBelow( player, center ) ) return false;
		foreach ( var corner in footprint )
		{
			var sample = center + (corner - center) * 0.88f;
			if ( !GroundBelow( player, sample ) ) return false;
		}
		return true;
	}

	bool GroundBelow( RustPlayer player, Vector3 point )
	{
		var trace = player.Scene.Trace.Ray( point + Vector3.Up * 24f, point - Vector3.Up * 32f )
			.IgnoreGameObjectHierarchy( player.GameObject );
		var hit = trace.Run();
		// Footprint overlap has already been checked. Ignore neighboring foundation trim when sampling the terrain.
		HashSet<GameObject> ignored = null;
		while ( hit.Hit && hit.GameObject != null )
		{
			var foundation = NativeFoundation( hit.GameObject )?.GameObject;
			if ( foundation == null )
			{
				var piece = FindPiece( hit.GameObject );
				if ( piece == null || !IsManagedFoundation( piece ) ) break;
				foundation = hit.GameObject;
			}
			ignored ??= new HashSet<GameObject>();
			if ( !ignored.Add( foundation ) ) return false;
			trace = trace.IgnoreGameObjectHierarchy( foundation );
			hit = trace.Run();
		}
		if ( !hit.Hit || hit.Normal.z < 0.85f ) return false;
		if ( hit.EndPosition.z > point.z - 2f ) return false;
		return hit.GameObject == null || (PlacedItem( hit.GameObject ) == null && FindPiece( hit.GameObject ) == null);
	}

	List<Vector3> Corners( Vector3 center, float yaw )
	{
		var rotation = Rotation.FromYaw( yaw );
		return new List<Vector3>
		{
			center + rotation * new Vector3( -HalfEdge, -InnerRadius, 0f ),
			center + rotation * new Vector3( HalfEdge, -InnerRadius, 0f ),
			center + rotation * new Vector3( 0f, InnerRadius * 2f, 0f )
		};
	}

	bool SnapToFreeEdge( RustPlayer player, TriangleBuildingPiece piece, Vector3 center, List<Vector3> corners, Vector3 hit, float inset, float aimRadius = 0f )
	{
		if ( aimRadius <= 0f ) aimRadius = float.MaxValue;
		var distances = new string[corners.Count];
		int nearest = 0;
		float best = float.MaxValue;
		for ( int edge = 0; edge < corners.Count; edge++ )
		{
			float distance = (float)Math.Sqrt( DistanceToEdgeSquared( hit, corners[edge], corners[(edge + 1) % corners.Count] ) );
			distances[edge] = (distance <= aimRadius ? distance : float.MaxValue).ToString();
			if ( distance >= best ) continue;
			best = distance;
			nearest = edge;
		}
		var choices = CallPlugin( "SnapAssist", "foundation-edges", distances );
		if ( choices == null )
			return best <= Math.Min( EdgeAimDistance, aimRadius ) && TryFoundationEdge( player, piece, center, corners, nearest, inset );
		foreach ( var edge in choices.Split( ',' ) )
			if ( int.TryParse( edge, out var index ) && index >= 0 && index < corners.Count
				&& TryFoundationEdge( player, piece, center, corners, index, inset ) ) return true;
		return false;
	}

	bool TryFoundationEdge( RustPlayer player, TriangleBuildingPiece piece, Vector3 center, List<Vector3> corners, int index, float inset )
	{
		var midpoint = (corners[index] + corners[(index + 1) % corners.Count]) * 0.5f;
		Vector3 outward = (midpoint - center).Normal;
		piece.Position = midpoint + outward * inset;
		piece.Yaw = (float)(Math.Atan2( -outward.x, outward.y ) * 180d / Math.PI);
		return (piece.Position - player.WorldPosition).Length <= 290f && FoundationFits( player, piece.Position, Footprint( piece ) );
	}

	float EdgeDistance( Vector3 point, List<Vector3> corners, out Vector3 from, out Vector3 to )
	{
		from = Vector3.Zero;
		to = Vector3.Zero;
		float bestDistance = float.MaxValue;
		for ( int i = 0; i < corners.Count; i++ )
		{
			var start = corners[i];
			var end = corners[(i + 1) % corners.Count];
			float distance = DistanceToEdgeSquared( point, start, end );
			if ( distance >= bestDistance ) continue;
			from = start;
			to = end;
			bestDistance = distance;
		}
		return (float)Math.Sqrt( bestDistance );
	}

	float DistanceToEdgeSquared( Vector3 point, Vector3 start, Vector3 end )
	{
		var edge = end - start;
		var offset = (point - start).WithZ( 0f );
		float fraction = Math.Clamp( Vector3.Dot( offset, edge ) / edge.LengthSquared, 0f, 1f );
		return (offset - edge * fraction).LengthSquared;
	}

	bool AllowsPlacement( RustPlayer player, ItemDefinition item, Vector3 position, Rotation rotation )
	{
		if ( NoPlacementZone.Blocks( player.Scene, item, position, rotation ) ) return false;
		if ( item.StructureType != StructureType.Foundation ) return PluginHost.CanBuild( player, item, position );

		// The placement resolver already checked this foundation's exact footprint.
		var previousPlayer = _checkedFoundationPlayer;
		var previousItem = _checkedFoundationItem;
		var previousPosition = _checkedFoundationPosition;
		_checkedFoundationPlayer = player;
		_checkedFoundationItem = item;
		_checkedFoundationPosition = position;
		try { return PluginHost.CanBuild( player, item, position ); }
		finally
		{
			_checkedFoundationPlayer = previousPlayer;
			_checkedFoundationItem = previousItem;
			_checkedFoundationPosition = previousPosition;
		}
	}

	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( item.StructureType != StructureType.Foundation ) return null;
		if ( _checkedFoundationPlayer == player && _checkedFoundationItem == item && _checkedFoundationPosition == position ) return null;
		var placer = player.Components.Get<BuildingPlacer>();
		if ( placer != null )
		{
			var candidate = placer.Current;
			if ( candidate.Valid && (candidate.Position - position).LengthSquared <= 1f )
				return OverlapsTriangle( position, SquareCorners( position, candidate.Rotation ) ) ? false : (bool?)null;
		}

		foreach ( var piece in _data.Pieces )
		{
			if ( !IsManagedFoundation( piece ) || !_props.ContainsKey( piece.Id ) ) continue;
			var offset = position - piece.Position;
			if ( offset.WithZ( 0f ).Length > 220f ) continue;
			var corners = Footprint( piece );
			if ( EdgeDistance( position, corners, out _, out _ ) >= HalfEdge - 0.25f ) continue;
			return false;
		}
		return null;
	}

	bool Overlaps( List<Vector3> first, List<Vector3> second )
	{
		return !Separated( first, second ) && !Separated( second, first );
	}

	bool Separated( List<Vector3> first, List<Vector3> second )
	{
		for ( int i = 0; i < first.Count; i++ )
		{
			var edge = first[(i + 1) % first.Count] - first[i];
			var axis = new Vector3( -edge.y, edge.x, 0f ).Normal;
			float minA = float.MaxValue;
			float maxA = float.MinValue;
			float minB = float.MaxValue;
			float maxB = float.MinValue;
			foreach ( var point in first )
			{
				float value = Vector3.Dot( point - first[0], axis );
				minA = Math.Min( minA, value );
				maxA = Math.Max( maxA, value );
			}
			foreach ( var point in second )
			{
				float value = Vector3.Dot( point - first[0], axis );
				minB = Math.Min( minB, value );
				maxB = Math.Max( maxB, value );
			}
			// Shared edges are allowed. The tolerance covers floating-point roundoff in Source units.
			if ( maxA <= minB + 0.25f || maxB <= minA + 0.25f ) return true;
		}
		return false;
	}

	TriangleBuildingPiece FindPiece( GameObject target )
	{
		return target == null ? null : FindPiece( target.Id );
	}

	TriangleBuildingPiece FindPiece( Guid id )
	{
		foreach ( var piece in _data.Pieces )
			if ( _props.TryGetValue( piece.Id, out var prop ) && prop.IsValid() && prop.Id == id ) return piece;
		foreach ( var end in _wallEnds )
			if ( end.Prop.IsValid() && end.Prop.Id == id ) return end.Wall;
		return null;
	}

	bool HasRoof( int id )
	{
		foreach ( var piece in _data.Pieces )
			if ( piece.FoundationId == id && string.IsNullOrEmpty( piece.Attachment ) ) return true;
		return false;
	}

	void RestoreProp( TriangleBuildingPiece piece )
	{
		string model = PlacedModel( piece );
		if ( string.IsNullOrEmpty( model ) ) return;
		var prop = SpawnProp( model, RenderOrigin( piece ), piece.Yaw, true );
		if ( prop != null && prop.IsValid() ) TrackProp( piece, prop );
	}

	void TrackProp( TriangleBuildingPiece piece, GameObject prop )
	{
		_props[piece.Id] = prop;
		SetPropUse( prop, ToolsActive() ? "" : "Remover peça" );
		if ( (string.IsNullOrEmpty( piece.Attachment ) && !piece.Square) || piece.TriangleTraversal )
		{
			var material = piece.Metal ? _sheetMetal : _timber;
			var surface = piece.Metal ? _metalSurface : _woodSurface;
			var renderer = prop.Components.Get<ModelRenderer>();
			if ( renderer != null && material != null && !material.IsError ) renderer.MaterialOverride = material;
			var collider = prop.Components.Get<Collider>();
			if ( collider != null && surface != null ) collider.Surface = surface;
		}
		if ( piece.Twig ) SetPropLook( prop, "#ae9167" );
		if ( piece.Square || !string.IsNullOrEmpty( piece.Attachment ) )
		{
			var collider = prop.Components.Get<Collider>();
			if ( collider != null ) collider.Surface = (PieceItem( piece )?.StructureMaterial == StructureMaterial.Metal ? _metalSurface : _woodSurface) ?? collider.Surface;
		}
		SetPropHealth( prop, Math.Max( 1f, piece.Health ) );
		var door = InstalledDoor( prop.Scene, piece );
		if ( door != null ) door.Socket = prop;
	}

	DeployableObject InstalledDoor( Scene scene, TriangleBuildingPiece piece )
	{
		if ( !piece.DoorPosition.HasValue ) return null;
		foreach ( var door in scene.GetAllComponents<DeployableObject>() )
			if ( door.Type == DeployableType.Door && door.OwnerSteamId == (piece.DoorOwner ?? piece.Owner) && door.PlacedAt == piece.DoorPlacedAt
				&& (door.WorldPosition - piece.DoorPosition.Value).LengthSquared < 1f ) return door;
		return null;
	}

	TriangleBuildingPiece AimedDoorway( RustPlayer player )
	{
		var eye = player.Controller.EyePosition;
		var direction = player.Controller.EyeAngles.Forward;
		TriangleBuildingPiece closest = null;
		float nearest = 170f;
		foreach ( var piece in _data.Pieces )
		{
			if ( (piece.Position - eye).LengthSquared > 240f * 240f || !MayUseBuilding( player, piece.Owner )
				|| string.IsNullOrEmpty( piece.Attachment ) || PieceItem( piece )?.StructureType != StructureType.Doorway
				|| !_props.TryGetValue( piece.Id, out var frame ) || Rooms.Apart( player.GameObject, frame ) ) continue;
			var rotation = Rotation.FromYaw( piece.Yaw );
			var normal = rotation * Vector3.Left;
			float angle = Vector3.Dot( direction, normal );
			if ( Math.Abs( angle ) < 0.05f ) continue;
			float distance = Vector3.Dot( piece.Position - eye, normal ) / angle;
			if ( distance < 0f || distance >= nearest ) continue;
			var point = eye + direction * distance;
			var offset = point - piece.Position;
			if ( offset.z < -6f || offset.z > 154f || Math.Abs( Vector3.Dot( offset, rotation.Forward ) ) > HalfEdge ) continue;
			var hit = player.Scene.Trace.Ray( eye, point ).IgnoreGameObjectHierarchy( player.GameObject ).Run();
			if ( hit.Hit && hit.GameObject != frame && (hit.EndPosition - point).LengthSquared > 64f ) continue;
			if ( InstalledDoor( player.Scene, piece ) != null ) continue;
			closest = piece;
			nearest = distance;
		}
		return closest;
	}

	void PlaceDoor( RustPlayer player, TriangleBuildingSelection selection )
	{
		var frame = AimedDoorway( player );
		if ( frame == null ) return;
		var item = selection.HeldItem;
		if ( item == null || player.Inventory.Get( selection.BeltSlot ).Definition != item ) return;
		var socket = _props[frame.Id];
		var mount = BuildingPlacer.SocketTransform( item, socket, 0 );
		var position = mount.Item1;
		var rotation = mount.Item2;
		if ( NoPlacementZone.Blocks( player.Scene, item, position, rotation ) || !PluginHost.CanBuild( player, item, position ) ) return;
		var door = DeployableObject.Spawn( player.Scene, item, position, rotation, player.SteamId, socket );
		if ( door == null || !door.IsValid() ) return;
		if ( player.Inventory.Get( selection.BeltSlot ).Definition != item || !player.Inventory.TakeFromSlot( selection.BeltSlot, 1 ) )
		{
			door.GameObject.Destroy();
			return;
		}
		var oldPosition = frame.DoorPosition;
		var oldTime = frame.DoorPlacedAt;
		var oldOwner = frame.DoorOwner;
		door.PlacedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		frame.DoorPosition = position;
		frame.DoorPlacedAt = door.PlacedAt;
		frame.DoorOwner = door.OwnerSteamId;
		if ( !Persist() )
		{
			frame.DoorPosition = oldPosition;
			frame.DoorPlacedAt = oldTime;
			frame.DoorOwner = oldOwner;
			door.GameObject.Destroy();
			Give( player, item.Title, 1 );
			return;
		}
		PluginHost.Built( player, door.GameObject );
		SaveWorldSoon();
		Cancel( player );
	}

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		if ( ToolsActive() ) return;
		var piece = FindPiece( prop );
		if ( piece != null && piece.Owner == player.SteamId ) RemovePiece( piece, false );
	}

	public override void OnPropDamaged( GameObject prop, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		var piece = FindPiece( prop );
		if ( piece == null ) return;
		piece.Health = PropHealth( prop );
		bool hitWall = _props[piece.Id] == prop;
		if ( piece.Health <= 0f )
		{
			if ( !hitWall ) _wallEnds.RemoveAll( end => end.Prop == prop );
			RemovePiece( piece, hitWall );
		}
		else
		{
			if ( !hitWall ) SetPropHealth( _props[piece.Id], piece.Health );
			SyncWallEndHealth( piece );
			Persist();
		}
	}

	bool RemovePiece( TriangleBuildingPiece target, bool destroyed, bool requireSave = false, Dictionary<int, TriangleBuildingPiece> supportPieces = null )
	{
		var previous = _data.Pieces;
		var remaining = new List<TriangleBuildingPiece>();
		var removed = new List<TriangleBuildingPiece>();
		foreach ( var piece in previous )
		{
			if ( piece.Id == target.Id || piece.FoundationId == target.Id ) removed.Add( piece );
			else remaining.Add( piece );
		}
		if ( removed.Count == 0 ) return false;
		_data.Pieces = remaining;
		if ( !Persist() && requireSave )
		{
			_data.Pieces = previous;
			return false;
		}
		foreach ( var piece in removed )
		{
			supportPieces?.Remove( piece.Id );
			if ( _props.ContainsKey( piece.Id ) )
			{
				var door = InstalledDoor( _props[piece.Id].Scene, piece );
				if ( door != null )
				{
					door.GameObject.Destroy();
					SaveWorldSoon();
				}
				if ( !destroyed || piece.Id != target.Id ) RemoveProp( _props[piece.Id] );
				_props.Remove( piece.Id );
			}
		}
		var material = PieceItem( target )?.StructureMaterial;
		PlaySound( target.Twig ? "plugin_wood_hit" : material == StructureMaterial.Metal ? "plugin_metal_sheet" : "plugin_wood_break", target.Position, 12f );
		SyncWallEnds();
		return true;
	}

	HashSet<Vector3> NativePillarPositions( Scene scene )
	{
		var positions = new HashSet<Vector3>();
		if ( scene == null ) return positions;
		foreach ( var native in scene.GetAllComponents<StructurePiece>() )
			if ( native.Type == StructureType.Pillar ) positions.Add( native.WorldPosition );
		return positions;
	}

	void SyncWallEnds( HashSet<Vector3> nativePillars = null )
	{
		if ( _props.Count == 0 && _wallEnds.Count == 0 ) return;
		Scene scene = null;
		var desired = new List<TriangleBuildingWallEnd>();
		var realPillars = new List<Vector3>();
		foreach ( var piece in _data.Pieces )
		{
			if ( !_props.TryGetValue( piece.Id, out var prop ) || !prop.IsValid() ) continue;
			scene = prop.Scene;
			if ( !string.IsNullOrEmpty( piece.Attachment ) && PieceItem( piece )?.StructureType == StructureType.Pillar )
				realPillars.Add( piece.Position );
			if ( !piece.Pillarless || !IsWall( piece ) ) continue;
			var direction = Rotation.FromYaw( piece.Yaw ) * Vector3.Forward * HalfEdge;
			AddWallEnd( desired, piece, piece.Position - direction );
			AddWallEnd( desired, piece, piece.Position + direction );
		}
		_nativeWallEndPillars = nativePillars ?? NativePillarPositions( scene );
		realPillars.AddRange( _nativeWallEndPillars );

		for ( int i = _wallEnds.Count - 1; i >= 0; i-- )
		{
			var existing = _wallEnds[i];
			var next = desired.Find( end => SameAnchor( end.Position, existing.Position ) );
			if ( next != null && existing.Prop.IsValid() && existing.Grade == next.Grade
				&& !realPillars.Exists( position => SameAnchor( next.Position, position ) ) )
			{
				if ( existing.Wall.Id != next.Wall.Id )
				{
					existing.Wall = next.Wall;
					SetPropHealth( existing.Prop, existing.Wall.Health );
				}
				desired.Remove( next );
				continue;
			}
			if ( existing.Prop.IsValid() ) RemoveProp( existing.Prop );
			_wallEnds.RemoveAt( i );
		}
		foreach ( var end in desired )
		{
			if ( realPillars.Exists( position => SameAnchor( end.Position, position ) ) ) continue;
			string material = end.Grade == 2 ? "Metal" : "Wood";
			string model = ItemDatabase.Find( material + " Pillar" )?.PlaceModel?.Name;
			if ( string.IsNullOrEmpty( model ) ) continue;
			// Sink the widened post into the foundation so its top stays below the roof.
			end.Prop = SpawnProp( model, end.Position - Vector3.Up * 25f, end.Wall.Yaw, true );
			if ( end.Prop == null || !end.Prop.IsValid() ) continue;
			SetPropLook( end.Prop, end.Grade == 0 ? "#ae9167" : "#ffffff", 1.17f );
			SetPropHealth( end.Prop, end.Wall.Health );
			_wallEnds.Add( end );
		}
	}

	void AddWallEnd( List<TriangleBuildingWallEnd> desired, TriangleBuildingPiece wall, Vector3 position )
	{
		int grade = wall.Twig ? 0 : PieceItem( wall )?.StructureMaterial == StructureMaterial.Metal ? 2 : 1;
		var end = desired.Find( current => SameAnchor( current.Position, position ) );
		if ( end == null )
		{
			desired.Add( new TriangleBuildingWallEnd { Position = position, Wall = wall, Grade = grade } );
			return;
		}
		if ( grade > end.Grade || (grade == end.Grade && wall.Id < end.Wall.Id) )
		{
			end.Wall = wall;
			end.Grade = grade;
		}
	}

	void SyncWallEndHealth( TriangleBuildingPiece wall )
	{
		foreach ( var end in _wallEnds )
			if ( end.Wall.Id == wall.Id && end.Prop.IsValid() ) SetPropHealth( end.Prop, wall.Health );
	}

	bool HasRoofSupports( Scene scene, TriangleBuildingPiece foundation, bool metal, bool mixed = false, TriangleBuildingSupports supports = null )
	{
		StructureMaterial? material = mixed ? null : metal ? StructureMaterial.Metal : StructureMaterial.Wood;
		foreach ( var vertex in Footprint( foundation ) )
			if ( !HasPillar( scene, vertex, material, supports ) ) return false;
		return true;
	}

	bool HasWallSupport( Scene scene, List<Vector3> corners, TriangleBuildingSupports supports = null )
	{
		for ( int i = 0; i < corners.Count; i++ )
			if ( WallAt( scene, (corners[i] + corners[(i + 1) % corners.Count]) * 0.5f, supports ) ) return true;
		return false;
	}

	void PruneUnsupportedPieces()
	{
		var snapshot = _data.Pieces.ToArray();
		var supports = new TriangleBuildingSupports();
		Scene scene = null;
		foreach ( var piece in snapshot )
		{
			supports.Pieces.TryAdd( piece.Id, piece );
			if ( !_props.TryGetValue( piece.Id, out var prop ) ) continue;
			scene = prop.Scene;
			if ( string.IsNullOrEmpty( piece.Attachment ) ) continue;
			var type = ItemDatabase.Find( piece.Attachment )?.StructureType;
			if ( IsWallType( type ) ) supports.Walls.Add( piece );
			else if ( type == StructureType.Pillar ) supports.Pillars.Add( piece );
		}
		if ( scene == null ) { SyncWallEnds(); return; }
		supports.Native.AddRange( scene.GetAllComponents<StructurePiece>() );

		foreach ( var piece in snapshot )
		{
			if ( !_props.ContainsKey( piece.Id ) ) continue;
			supports.Pieces.TryGetValue( piece.FoundationId, out var foundation );
			var native = piece.NativeAnchor.HasValue ? FindNativeAnchor( scene, piece.NativeAnchor.Value, piece.NativeAnchorOwner ?? piece.Owner, piece.NativeCeilingAnchor, supports ) : null;
			if ( (piece.NativeAnchor.HasValue && native == null) || (piece.FoundationId != 0 && foundation == null) )
			{
				RemovePiece( piece, false, false, supports.Pieces );
				continue;
			}
			if ( piece.WallSupported )
			{
				var corners = native != null ? SquareCorners( SquareTop( native ), native.WorldRotation ) : Footprint( foundation ?? piece );
				if ( !HasWallSupport( scene, corners, supports ) ) RemovePiece( piece, false, false, supports.Pieces );
			}
			else if ( IsWall( piece ) && !piece.Pillarless )
			{
				var direction = Rotation.FromYaw( piece.Yaw ) * Vector3.Forward * HalfEdge;
				StructureMaterial? material = piece.Square || piece.ToolBuilt ? null : PieceItem( piece ).StructureMaterial;
				if ( !HasPillar( scene, piece.Position - direction, material, supports ) || !HasPillar( scene, piece.Position + direction, material, supports ) )
					RemovePiece( piece, false, false, supports.Pieces );
			}
			else if ( piece.RequiresPillars )
			{
				if ( native != null )
				{
					var center = SquareTop( native );
					foreach ( var vertex in SquareCorners( center, native.WorldRotation ) )
						if ( !HasPillar( scene, vertex, null, supports ) ) { RemovePiece( piece, false, false, supports.Pieces ); break; }
				}
				else if ( foundation == null || !HasRoofSupports( scene, foundation, piece.Metal, piece.Square || piece.Twig || piece.ToolBuilt, supports ) )
					RemovePiece( piece, false, false, supports.Pieces );
			}
		}
		var nativePillars = NativePillarPositions( scene );
		if ( !_nativeWallEndPillars.SetEquals( nativePillars ) || _wallEnds.Exists( end => !end.Prop.IsValid() ) )
			SyncWallEnds( nativePillars );
	}

	List<Vector3> Footprint( TriangleBuildingPiece foundation ) => foundation.Square
		? SquareCorners( foundation.Position, Rotation.FromYaw( foundation.Yaw ) )
		: Corners( foundation.Position, foundation.Yaw );

	bool IsManagedFoundation( TriangleBuildingPiece piece ) => piece.FoundationId == 0 && !piece.NativeAnchor.HasValue
		&& !piece.WallSupported && (string.IsNullOrEmpty( piece.Attachment ) || PieceItem( piece )?.StructureType == StructureType.Foundation);

	bool IsTriangleRoof( TriangleBuildingPiece piece ) => !piece.Square && string.IsNullOrEmpty( piece.Attachment )
		&& (piece.FoundationId != 0 || piece.WallSupported);

	ItemDefinition PieceItem( TriangleBuildingPiece piece )
	{
		string title = piece.Attachment;
		if ( string.IsNullOrEmpty( title ) )
			title = (piece.Metal ? "Metal " : "Wood ") + (IsTriangleRoof( piece ) ? "Ceiling" : "Foundation");
		return ItemDatabase.Find( title );
	}

	string PlacedModel( TriangleBuildingPiece piece )
	{
		var item = PieceItem( piece );
		if ( piece.TriangleTraversal ) return item == null ? null : TriangleTraversalModel( item.StructureType );
		if ( piece.Square || !string.IsNullOrEmpty( piece.Attachment ) ) return item?.PlaceModel?.Name;
		return IsTriangleRoof( piece ) ? RoofModel : FoundationModel;
	}

	bool IsTraversal( StructureType type ) => type == StructureType.Stairs || type == StructureType.Ramp;
	string TriangleTraversalModel( StructureType type ) => type == StructureType.Stairs ? TriangleStairsModel : TriangleRampModel;

	Vector3 RenderOrigin( TriangleBuildingPiece piece ) =>
		piece.Square && PieceItem( piece )?.StructureType == StructureType.Foundation
			? piece.Position - Vector3.Up * SquareDeckHeight( PieceItem( piece ) )
			: piece.Position;

	StructurePiece FindNativeAnchor( Scene scene, Vector3 position, string owner, bool ceiling = false, TriangleBuildingSupports supports = null )
	{
		var type = ceiling ? StructureType.Ceiling : StructureType.Foundation;
		foreach ( var square in supports?.Native ?? scene.GetAllComponents<StructurePiece>() )
			if ( square.IsValid() && square.Type == type && SameAnchor( square.WorldPosition, position ) && OwnerOf( square.GameObject ) == owner )
				return square;
		return null;
	}

	StructurePiece AimedWallFoundation( RustPlayer player, StructurePiece wall )
	{
		StructurePiece closest = null;
		float best = HalfEdge * HalfEdge + 64f;
		foreach ( var square in wall.Master.Pieces )
		{
			if ( square.Type != StructureType.Foundation || !MayUseBuilding( player, OwnerOf( square.GameObject ) ) ) continue;
			var offset = SquareTop( square ) - wall.WorldPosition;
			float distance = offset.WithZ( 0f ).LengthSquared;
			if ( Math.Abs( offset.z ) >= 8f || distance >= best ) continue;
			closest = square;
			best = distance;
		}
		return closest;
	}

	void SetTwig( TriangleBuildingPiece piece )
	{
		piece.ToolBuilt = true;
		piece.Twig = true;
		piece.Health = int.TryParse( CallPlugin( "BuildingTools", "twig-health" ), out var health ) ? health : 25f;
	}

	TriangleBuildingPiece NewSquareAttachment( RustPlayer player, ItemDefinition item ) => new TriangleBuildingPiece
	{
		Attachment = item.Title,
		Square = true,
		Metal = item.StructureMaterial == StructureMaterial.Metal,
		Owner = player.SteamId,
		Health = item.MaxHealth
	};

	bool ManagedSquareOrAttachment( RustPlayer player, TriangleBuildingSelection selection, out TriangleBuildingPiece piece, bool showBlocked = false )
	{
		piece = null;
		var item = selection.HeldItem;
		var type = item.StructureType;
		if ( IsTraversal( type ) )
		{
			piece = ResolveTraversal( player, Aim( player, Reach ), item );
			return true;
		}
		bool walls = UsesWalls();
		if ( !selection.Plan && !walls ) return false;
		var aim = Aim( player, Reach );
		if ( walls && IsWallType( type ) )
		{
			piece = ResolvePillarlessWall( player, aim, item, showBlocked );
			return true;
		}
		if ( aim == null ) return selection.Plan;

		var support = AimedFoundation( player, aim );
		if ( type == StructureType.Foundation )
		{
			if ( !selection.Plan ) return false;
			var foundation = new TriangleBuildingPiece { Square = true, Attachment = item.Title, Owner = player.SteamId };
			if ( AimingInsideFoundation( player, aim ) ) return true;
			var gap = FreeFoundationGap( player );
			if ( gap.HasValue )
			{
				if ( PlaceFoundation( player, foundation, aim, support ) ) piece = foundation;
				return true;
			}
			if ( SnapFoundationFromGround( player, foundation, aim ) )
			{
				piece = foundation;
				return true;
			}
			// Use the native ground placer for slope, collider and terrain rules.
			if ( support == null && FoundationTarget( player, aim ) == null )
			{
				var native = NativePlacement( player, item );
				if ( !native.Valid ) return true;
				foundation.Position = native.Position + Vector3.Up * SquareDeckHeight( item );
				foundation.Yaw = native.Rotation.Yaw();
			}
			else if ( !PlaceFoundation( player, foundation, aim, support ) ) return true;
			piece = foundation;
			return true;
		}

		var candidate = NewSquareAttachment( player, item );
		if ( type == StructureType.Ceiling && walls && ResolveRoofAtWall( player, aim, candidate, out piece, showBlocked ) ) return true;
		if ( support != null && !support.Square )
		{
			if ( type == StructureType.Pillar || IsWallType( type ) )
			{
				if ( selection.Plan ) piece = ResolveAttachment( player, aim, item );
				return selection.Plan;
			}
			// A triangular roof is selected from its own wheel sector.
			return selection.Plan;
		}
		if ( !selection.Plan && !IsWallType( type ) && type != StructureType.Ceiling ) return false;

		var square = support == null ? NativeFoundation( aim.Target ) : null;
		var aimed = FindPiece( aim.Target );
		if ( square == null && aimed?.NativeAnchor != null )
			square = FindNativeAnchor( player.Scene, aimed.NativeAnchor.Value, aimed.NativeAnchorOwner ?? aimed.Owner, aimed.NativeCeilingAnchor );
		if ( square == null && support == null )
		{
			var nativeWall = aim.Target?.Components.GetInAncestorsOrSelf<StructurePiece>();
			if ( nativeWall != null && IsWallType( nativeWall.Type ) )
				square = AimedWallFoundation( player, nativeWall );
		}
		if ( square == null && support == null ) return selection.Plan;
		if ( square != null && !MayUseBuilding( player, OwnerOf( square.GameObject ) ) ) return true;
		if ( support != null && !MayUseBuilding( player, support.Owner ) ) return true;

		var center = square != null ? SquareTop( square ) : support.Position;
		var rotation = square != null ? square.WorldRotation : Rotation.FromYaw( support.Yaw );
		var corners = SquareCorners( center, rotation );
		candidate.FoundationId = support?.Id ?? 0;
		candidate.NativeAnchor = square?.WorldPosition;
		candidate.NativeAnchorOwner = square != null ? OwnerOf( square.GameObject ) : null;
		candidate.Position = center;
		candidate.Yaw = rotation.Yaw();

		if ( IsWallType( type ) )
		{
			if ( !ResolveWallSpan( player.Scene, corners, aim.Point, null, candidate ) ) return true;
		}
		else if ( type == StructureType.Ceiling )
		{
			candidate.WallSupported = walls;
			candidate.RequiresPillars = !walls;
			if ( !RoofFits( player.Scene, center, corners, item.PlaceModel )
				|| !(walls ? HasWallSupport( player.Scene, corners ) : HasRoofSupports( player.Scene, candidate, candidate.Metal, true )) )
			{
				piece = Blocked( candidate, showBlocked );
				return true;
			}
		}
		else if ( type == StructureType.Pillar )
		{
			float nearest = EdgeAimDistance * EdgeAimDistance;
			bool found = false;
			foreach ( var corner in corners )
			{
				float distance = (corner - aim.Point).WithZ( 0f ).LengthSquared;
				if ( distance >= nearest ) continue;
				nearest = distance;
				candidate.Position = corner;
				found = true;
			}
			if ( !found || HasPillar( player.Scene, candidate.Position, null ) ) return true;
		}
		else return true;

		if ( !IsWallType( type ) )
			foreach ( var existing in _data.Pieces )
				if ( SameAnchor( existing.Position, candidate.Position ) && _props.ContainsKey( existing.Id )
					&& PieceItem( existing )?.StructureType == type )
					return true;

		if ( (candidate.Position - player.WorldPosition).Length <= 290f ) piece = candidate;
		return true;
	}

	TriangleBuildingPiece ResolveTraversal( RustPlayer player, PluginAim aim, ItemDefinition item )
	{
		if ( aim?.Target == null ) return null;
		var floor = FindPiece( aim.Target );
		var native = floor == null ? aim.Target.Components.GetInAncestorsOrSelf<StructurePiece>() : null;
		Vector3 center;
		float yaw;
		bool triangle = false;
		bool nativeCeiling = native?.Type == StructureType.Ceiling;
		if ( floor != null )
		{
			if ( !MayUseBuilding( player, floor.Owner ) ) return null;
			bool roof = PieceItem( floor )?.StructureType == StructureType.Ceiling;
			if ( !roof && !IsManagedFoundation( floor ) ) return null;
			triangle = !floor.Square;
			center = floor.Position;
			if ( roof )
			{
				var model = _props[floor.Id].Components.Get<ModelRenderer>()?.Model;
				float top = model?.PhysicsBounds.Maxs.z ?? 157f;
				if ( !float.IsFinite( top ) || Math.Abs( top ) > 320f ) return null;
				center += Vector3.Up * top;
			}
			yaw = floor.Yaw;
		}
		else if ( native?.Definition?.PlaceModel != null && (native.Type == StructureType.Foundation || nativeCeiling) && MayUseBuilding( player, OwnerOf( native.GameObject ) ) )
		{
			center = nativeCeiling ? native.WorldPosition + Vector3.Up * native.Definition.PlaceModel.PhysicsBounds.Maxs.z : SquareTop( native );
			yaw = native.WorldRotation.Yaw();
		}
		else return null;
		float distance = (center - player.WorldPosition).LengthSquared;
		if ( !float.IsFinite( distance ) || distance > 290f * 290f ) return null;
		if ( triangle && !HasModel( TriangleTraversalModel( item.StructureType ), true ) ) return null;
		foreach ( var existing in _data.Pieces )
		{
			var type = PieceItem( existing )?.StructureType;
			if ( type.HasValue && IsTraversal( type.Value ) && _props.ContainsKey( existing.Id ) && SameAnchor( existing.Position, center ) ) return null;
		}
		if ( native?.Master != null )
			foreach ( var existing in native.Master.Pieces )
				if ( IsTraversal( existing.Type ) && SameAnchor( existing.WorldPosition, center ) ) return null;

		// Preserve the floor's axes and put the low end nearest the player.
		var low = triangle ? Vector3.Right : item.StructureType == StructureType.Stairs ? new Vector3( -1f, -0.5f, 0f ) : Vector3.Left;
		var toward = (player.Controller.EyePosition - center).WithZ( 0f );
		int sides = triangle ? 3 : 4;
		float best = float.MinValue;
		float facing = yaw;
		for ( int side = 0; side < sides; side++ )
		{
			float angle = yaw + side * (360f / sides);
			float score = Vector3.Dot( Rotation.FromYaw( angle ) * low, toward );
			if ( score <= best ) continue;
			best = score;
			facing = angle;
		}
		return new TriangleBuildingPiece
		{
			Owner = player.SteamId, Square = !triangle, TriangleTraversal = triangle, Position = center, Yaw = facing,
			FoundationId = floor?.Id ?? 0, NativeAnchor = native?.WorldPosition, NativeCeilingAnchor = nativeCeiling,
			NativeAnchorOwner = native != null ? OwnerOf( native.GameObject ) : null,
			Attachment = item.Title, Health = item.MaxHealth, Metal = item.StructureMaterial == StructureMaterial.Metal
		};
	}

	void PlaceManaged( RustPlayer player, TriangleBuildingSelection selection, TriangleBuildingPiece piece )
	{
		var item = selection.HeldItem;
		var origin = RenderOrigin( piece );
		if ( !Knows( player, item.Title ) || !CanPlaceHeldPiece( player, selection ) || !AllowsPlacement( player, item, origin, Rotation.FromYaw( piece.Yaw ) ) )
		{
			if ( selection.Plan ) RefreshHeldPiece( player, selection );
			return;
		}
		piece.Id = _data.NextId;
		if ( selection.Plan ) SetTwig( piece );
		CommitPiece( player, piece, PlacedModel( piece ), null, selection );
	}

	string Hammer( string method, string[] args )
	{
		var player = FindPlayer( args[0] );
		if ( !AvailableTo( player ) ) return null;
		TriangleBuildingPiece target;
		if ( args.Length == 3 )
		{
			if ( !Guid.TryParse( args[2], out var id ) ) return null;
			target = FindPiece( id );
		}
		else target = FindPiece( Aim( player, 5f )?.Target );
		if ( target == null ) return null;
		if ( method == "hammer-health" )
		{
			var definition = PieceItem( target );
			return definition == null ? null : $"{(int)Math.Ceiling( target.Health )}|{(int)Math.Ceiling( PieceMaxHealth( target, definition ) )}";
		}
		bool owner = target.Owner == player.SteamId;
		if ( !MayUseBuilding( player, target.Owner ) ) return null;
		if ( method == "hammer-removal-deadline" || method == "hammer-remove" )
		{
			if ( !owner ) return null;
			string deadline = CallPlugin( "BuildingTools", "removal-deadline", target.PlacedAt.ToString() );
			if ( method == "hammer-removal-deadline" || deadline == null ) return deadline;
			if ( !RemovePiece( target, false, true ) ) return null;
			SaveWorldSoon();
			return "1";
		}
		var item = PieceItem( target );
		if ( item == null ) return null;

		bool metal = target.Metal || item.StructureMaterial == StructureMaterial.Metal;
		float maxHealth = PieceMaxHealth( target, item );
		if ( method == "hammer-status" )
		{
			string tier = target.Twig ? "Twig" : metal ? "Metal" : "Timber";
			return $"{tier}|{T( player, "{0}/{1} HP", Math.Ceiling( target.Health ), Math.Ceiling( maxHealth ) )}";
		}
		bool rotatable = IsTraversal( item.StructureType );
		if ( method == "hammer-rotation-angle" ) return rotatable ? (target.TriangleTraversal ? "120" : "90") : null;
		if ( method == "hammer-rotatable" || method == "hammer-rotate" || method == "hammer-rotation-deadline" )
		{
			string deadline = rotatable ? CallPlugin( "BuildingTools", "removal-deadline", target.PlacedAt.ToString() ) : null;
			if ( deadline == null ) return null;
			if ( method == "hammer-rotation-deadline" ) return deadline;
			if ( method == "hammer-rotatable" ) return "1";
		}
		if ( method == "hammer-next-tier" ) return target.Twig ? "Timber" : target.Metal || item.StructureMaterial == StructureMaterial.Metal ? null : "Metal";
		if ( args.Length < 2 || args.Length > 3 ) return null;

		string payment = args[1];
		if ( !IsPayment( payment ) ) return null;
		if ( method == "hammer-rotate" )
		{
			var oldYaw = target.Yaw;
			float yaw = (oldYaw + (target.TriangleTraversal ? 120f : 90f)) % 360f;
			if ( NoPlacementZone.Blocks( player.Scene, item, RenderOrigin( target ), Rotation.FromYaw( yaw ) ) ) return null;
			target.Yaw = yaw;
			if ( !Persist() ) { target.Yaw = oldYaw; return null; }
			MoveProp( _props[target.Id], RenderOrigin( target ), yaw, 0f );
			return "1";
		}

		bool repair = method == "hammer-repair" || method == "hammer-repair-quote";
		bool toMetal = method == "hammer-metal-quote" || method == "hammer-upgrade-metal";
		if ( !repair && !toMetal && method != "hammer-quote" && method != "hammer-upgrade" ) return null;
		if ( !repair && metal ) return null;
		Dictionary<string, int> cost;
		ItemDefinition next = item;
		float repairedHealth = 0f;
		if ( repair )
		{
			if ( target.Health >= maxHealth ) return null;
			if ( !float.TryParse( CallPlugin( "BuildingTools", "repair-cap", maxHealth.ToString() ), out var cap ) || cap <= 0f ) return null;
			repairedHealth = Math.Min( maxHealth, target.Health + cap );
			var repairItem = target.Twig ? "Wood" : metal ? LowQualityMetal : Planks;
			cost = new Dictionary<string, int> { [repairItem] = Math.Max( 1, (int)Math.Ceiling( (repairedHealth - target.Health) / maxHealth * 4f ) ) };
		}
		else
		{
			bool toWood = target.Twig && !toMetal;
			string nextTitle = toWood ? item.Title : item.Title.Replace( "Wood ", "Metal " );
			next = ItemDatabase.Find( nextTitle );
			if ( next == null || (next == item && !target.Twig) || !Knows( player, nextTitle ) ) return null;
			bool triangle = !target.Square && string.IsNullOrEmpty( target.Attachment );
			if ( triangle )
			{
				int kind = (toWood ? 1 : 3) + (IsTriangleRoof( target ) ? 1 : 0);
				var quote = GetTierPayment( kind );
				cost = new Dictionary<string, int> { [quote.Item] = quote.Amount };
			}
			else cost = ReadLedger( CallPlugin( "BuildingTools", "upgrade-quote", player.SteamId, nextTitle, payment ) );
		}
		if ( cost == null || cost.Count == 0 ) return null;
		if ( method == "hammer-quote" || method == "hammer-metal-quote" || method == "hammer-repair-quote" )
		{
			var labels = new List<string>();
			bool affordable = true;
			foreach ( var part in cost )
			{
				labels.Add( $"{part.Value} {T( player, part.Key )}" );
				if ( CountItem( player, part.Key ) < part.Value ) affordable = false;
			}
			return $"{string.Join( " + ", labels )}|{(affordable ? 1 : 0)}";
		}

		foreach ( var part in cost )
			if ( CountItem( player, part.Key ) < part.Value ) return null;
		var debits = new List<string>();
		foreach ( var part in cost )
		{
			if ( !TakeItem( player, part.Key, part.Value ) )
			{
				Refund( player, debits );
				return null;
			}
			debits.Add( $"{part.Key}|{part.Value}" );
		}

		var oldProp = _props[target.Id];
		bool oldTwig = target.Twig;
		bool oldMetal = target.Metal;
		string oldAttachment = target.Attachment;
		float oldHealth = target.Health;
		long oldPlacedAt = target.PlacedAt;
		var replacement = oldProp;
		if ( !repair )
		{
			target.Twig = false;
			target.Metal = next.StructureMaterial == StructureMaterial.Metal;
			target.PlacedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			if ( !string.IsNullOrEmpty( target.Attachment ) ) target.Attachment = next.Title;
			replacement = SpawnProp( PlacedModel( target ), RenderOrigin( target ), target.Yaw, true );
		}
		target.Health = repair ? repairedHealth : PieceMaxHealth( target, next );
		if ( replacement == null || !replacement.IsValid() || !Persist() )
		{
			if ( replacement != null && replacement.IsValid() && replacement != oldProp ) RemoveProp( replacement );
			target.Twig = oldTwig;
			target.Metal = oldMetal;
			target.Attachment = oldAttachment;
			target.Health = oldHealth;
			target.PlacedAt = oldPlacedAt;
			Refund( player, debits );
			return null;
		}
		if ( replacement != oldProp ) RemoveProp( oldProp );
		TrackProp( target, replacement );
		if ( !repair ) SyncWallEnds();
		SyncWallEndHealth( target );
		SaveWorldSoon();
		string sound = (repair ? metal : target.Metal) ? (repair ? "plugin_metal_hit" : "plugin_metal_sheet") : "plugin_wood_hit";
		if ( repair )
		{
			var position = target.Position;
			After( 0.12f, () => PlaySound( sound, position, 12f ) );
		}
		else PlaySound( sound, target.Position, 12f );
		ShowPlacementCost( player, string.Join( "\n", debits ) );
		return "1";
	}

	float PieceMaxHealth( TriangleBuildingPiece piece, ItemDefinition item )
	{
		if ( piece.Twig )
			return int.TryParse( CallPlugin( "BuildingTools", "twig-health" ), out var health ) ? health : 25f;
		if ( piece.Square || piece.Metal || !string.IsNullOrEmpty( piece.Attachment ) ) return item.MaxHealth;
		return IsTriangleRoof( piece ) ? 250f : 350f;
	}

	Dictionary<string, int> ReadLedger( string ledger )
	{
		if ( string.IsNullOrEmpty( ledger ) ) return null;
		var result = new Dictionary<string, int>();
		foreach ( var line in ledger.Split( '\n' ) )
		{
			var fields = line.Split( '|' );
			if ( fields.Length != 2 || !int.TryParse( fields[1], out var amount ) || amount < 1 ) return null;
			result[fields[0]] = amount;
		}
		return result;
	}

	void Refund( RustPlayer player, IEnumerable<string> debits )
	{
		foreach ( var debit in debits )
		{
			var fields = debit.Split( '|' );
			Give( player, fields[0], int.Parse( fields[1] ) );
		}
	}

	bool Persist() => SaveDataFile( _worldFile, _data );

	void CancelCommand( ChatCommand cmd )
	{
		if ( cmd.Player != null ) Cancel( cmd.Player );
	}

	void Cancel( RustPlayer player )
	{
		ClearGhost( player.SteamId );
		if ( !_placing.TryGetValue( player.SteamId, out var selection ) ) return;
		_placing.Remove( player.SteamId );
		StopPlacing( player );
		if ( !selection.Plan && selection.BeltSlot >= 0
			&& (selection.HeldItem?.DeployableType == DeployableType.Door || selection.HeldItem?.StructureType == StructureType.Foundation)
			&& !player.IsDead && player.Inventory.ActiveBeltSlot < 0 && player.Inventory.Get( selection.BeltSlot ).Definition == selection.HeldItem )
			HoldSlot( player, selection.BeltSlot - PlayerInventory.BeltStart + 1 );
	}

	public override void OnPlacingKey( RustPlayer player, string key )
	{
		if ( key != "remove" && key != "menu" ) return;
		if ( key == "remove" && _placing.TryGetValue( player.SteamId, out var selection ) && selection.Plan
			&& HoldsPlan( player ) && CallPlugin( "BuildingTools", "radial-enabled" ) == "1" ) return;
		Cancel( player );
	}

	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info ) => Cancel( player );

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		ClearGhost( player.SteamId );
		_placing.Remove( player.SteamId );
	}
}
