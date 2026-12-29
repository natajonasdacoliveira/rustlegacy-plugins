// Requires the native PlaceBuilding, UpgradeBuilding and CanPlace APIs.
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

// A transient server-side placement candidate. The game owns all built pieces.
public class TriangleBuildingCandidate
{
	public GameObject Near { get; set; }
	public bool Square { get; set; }
	public bool TriangleTraversal { get; set; }
	public Vector3 Position { get; set; }
	public float Yaw { get; set; }
	public bool BlockedPreview { get; set; }
}

public class TriangleBuildingWallSnap
{
	public float Score { get; set; }
	public TriangleBuildingCandidate Piece { get; set; }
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
	// Native foundations are positioned at the base. Snap candidates use the walkable deck.
	const float TriangleDeckHeight = 157.48f;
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

	readonly Dictionary<string, TriangleBuildingSelection> _placing = new Dictionary<string, TriangleBuildingSelection>();
	readonly Dictionary<string, TriangleBuildingPreview> _previews = new Dictionary<string, TriangleBuildingPreview>();
	TriangleBuildingConfig _config;
	bool _assetsReady;

	readonly Dictionary<int, int> _kinds = new();
	readonly HashSet<int> _twigs = new();
	readonly HashSet<int> _traversals = new();
	RustPlayer _builder;
	string _buildingItem;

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
		AddCommand( "triangles", OpenMenu, "Mostra as peças triangulares" );
		AddCommand( "triangleplace", BeginPlacement, "Posiciona uma fundação ou um teto triangular", false, "<1|2|3|4>" );
		AddCommand( "trianglecancel", CancelCommand, "Cancela a construção triangular" );

		_assetsReady = HasModel( FoundationModel, true ) && HasModel( RoofModel, true ) && HasModel( CursorModel, false );
		if ( _assetsReady && Math.Abs( Model.Load( FoundationModel ).PhysicsBounds.Maxs.z - TriangleDeckHeight ) > 0.1f )
		{
			_assetsReady = false;
			Puts( "TriangleBuilding requires the addon with a 157.48 unit foundation deck." );
			return;
		}
		if ( !_assetsReady )
		{
			Puts( "Monte o addon TriangleBuilding Assets com os modelos triangulares e recarregue o plugin." );
			return;
		}

		for ( int kind = 1; kind <= 4; kind++ )
		{
			var id = TriangleItemPrefix + kind;
			Register( id, Icon( kind ), CraftTitle( kind ), ModelPath( kind ), kind );
			DefineRecipe( new PluginRecipe
			{
				Result = TriangleItemPrefix + kind, KnownByDefault = true, Duration = 3f,
				Ingredients = { [IsMetal( kind ) ? LowQualityMetal : Planks] = Price( kind ) }
			} );
		}

		foreach ( string part in new[] { "Foundation", "Pillar", "Wall", "Window", "Doorway", "Ceiling", "Stairs", "Ramp" } )
		{
			string title = "Wood " + part;
			var wood = ItemDatabase.Find( title );
			if ( wood?.PlaceModel == null ) continue;
			Register( TwigId( title ), title, title, "", 0, true );
			if ( !IsTraversal( wood.StructureType ) ) continue;
			foreach ( string grade in new[] { "Wood ", "Metal " } )
			{
				var item = ItemDatabase.Find( grade + part );
				if ( item == null ) continue;
				string model = TriangleTraversalModel( item.StructureType );
				if ( !HasModel( model, true ) ) continue;
				Register( TraversalId( item.Title ), item.Title, "Triangle " + item.Title, model, 0 );
			}
		}
		Every( 0.12f, RefreshPlacements );
	}

	string TwigId( string id ) => "trianglebuilding_twig_" + id.Replace( " ", "_" ).ToLowerInvariant();
	string TraversalId( string title ) => "trianglebuilding_" + title.Replace( " ", "_" ).ToLowerInvariant();

	void Register( string id, string basis, string title, string model, int kind, bool twig = false )
	{
		var item = new PluginItem
		{
			Id = id, Base = basis, Title = twig ? title + " · Twig" : title, Model = model,
			Tint = twig ? "#937654" : basis.StartsWith( "Metal " ) ? "#a3adb6" : "#b99a72"
		};
		int variant = ItemVariants.IdOf( id );
		if ( kind > 0 ) _kinds[variant] = kind;
		if ( model == TriangleStairsModel || model == TriangleRampModel ) _traversals.Add( variant );
		if ( twig )
		{
			_twigs.Add( variant );
			item.Stats["MaxHealth"] = int.TryParse( CallPlugin( "BuildingTools", "twig-health" ), out var hp ) && hp > 0 ? hp : 25;
		}
		else if ( kind == 1 || kind == 2 ) item.Stats["MaxHealth"] = kind == 1 ? 350f : 250f;
		DefineItem( item );
		if ( !twig && basis.StartsWith( "Wood " ) ) Register( TwigId( id ), basis, title, model, kind, true );
	}

	bool Custom( int variant ) => _kinds.ContainsKey( variant ) || _twigs.Contains( variant ) || _traversals.Contains( variant );
	bool Triangular( StructurePiece piece ) => piece?.Definition != null && _kinds.ContainsKey( piece.Definition.VariantId );

	bool HasPieceCapacity( Scene scene )
	{
		if ( _config.MaxManagedPieces <= 0 ) return true;
		int count = 0;
		foreach ( var piece in scene.GetAllComponents<StructurePiece>() )
			if ( piece.Definition != null && Custom( piece.Definition.VariantId ) && ++count >= _config.MaxManagedPieces ) return false;
		return true;
	}

	bool HasModel( string path, bool solid )
	{
		var model = Model.Load( path );
		return model != null && !model.IsError && (!solid || model.PhysicsBounds.Size.z > 1f);
	}

	bool AvailableTo( RustPlayer player )
	{
		return _assetsReady && player.IsValid() && !player.IsDead && !player.Seated && !player.Watching && !player.IsInjured
			&& !player.Parachuting && player.Controller != null && player.Inventory != null
			&& player.Crafting != null && Playing( player ) == "" && BodyOf( player ) == "";
	}

	bool Knows( RustPlayer player, int kind )
	{
		return Knows( player, Icon( kind ) );
	}

	bool Knows( RustPlayer player, string item )
	{
		foreach ( var recipe in ItemDatabase.Blueprints )
			if ( recipe.Result?.VariantId == 0 && recipe.Result.Title == item && player.Crafting.IsKnown( recipe ) ) return true;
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
		if ( item == null || !_kinds.TryGetValue( item.VariantId, out var kind ) ) return null;
		return !IsItem( item, TriangleItemPrefix + kind ) || !AvailableTo( player ) || StockBlocked() || !Knows( player, kind ) ? false : (bool?)null;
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
			return int.TryParse( price, out var amount ) && amount > 0 ? new TriangleBuildingPayment { Item = "Wood", Amount = amount } : null;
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
		return IsItem( stack, cost.Item ) && stack.Amount >= cost.Amount;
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
			if ( item.VariantId != 0 || !Supported( item.StructureType ) ) return null;
			if ( !ToolsActive() || !HoldsPlan( builder ) || item.StructureMaterial == StructureMaterial.Metal ) return null;
			string paymentMode = args.Length == 3 ? args[2] : "auto";
			if ( !IsPayment( paymentMode ) ) return null;
			var selection = new TriangleBuildingSelection { HeldItem = item, Plan = true, Payment = paymentMode };
			if ( !CanPlaceHeldPiece( builder, selection ) ) return null;
			string title = T( builder, item.DisplayTitle );
			Select( builder, selection, T( builder, "{0} · Twig", title ) );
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
		RefreshPreview( player, selection );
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
		if ( _builder != null ) return;
		if ( !AvailableTo( player ) || !CanContinue( player, selection ) || player.PlacingTool?.Contains( CursorModel ) != true )
		{
			Cancel( player );
			return;
		}
		foreach ( var block in player.PluginBlocks )
			if ( block.StartsWith( "BuildingTools.plan\t" ) ) return;
		var item = selection.HeldItem ?? ItemDatabase.Find( Icon( selection.Kind ) );
		if ( item == null || !Knows( player, item.Title ) || (!selection.Plan && StockBlocked()) ) return;
		// Ignore the client transform. Resolve the current server aim again at commit time.
		var piece = ResolvePlacement( player, selection, false );
		if ( !Allowed( player, piece, item ) ) return;
		string id = BuildingId( selection, piece );
		if ( id != item.Title && !IsItem( ItemVariants.Find( id ), id ) ) return;
		if ( id != item.Title && !HasPieceCapacity( player.Scene ) )
		{
			ClearGhost( player.SteamId );
			Notify( player, new PluginNotice { Text = T( player, "Building limit reached ({0} pieces)", _config.MaxManagedPieces ), Seconds = 2f } );
			return;
		}

		_builder = player;
		_buildingItem = id;
		string payment = null;
		GameObject placed = null;
		try
		{
			payment = Charge( player, selection );
			if ( string.IsNullOrEmpty( payment ) ) return;
			placed = PlaceBuilding( player, id, Origin( piece, item ), piece.Yaw, piece.Near );
		}
		finally
		{
			_builder = null;
			_buildingItem = null;
			if ( !placed.IsValid() && !string.IsNullOrEmpty( payment ) ) Refund( player, payment.Split( '\n' ) );
		}
		if ( !placed.IsValid() ) return;
		ClearGhost( player.SteamId );
		SaveWorldSoon();
		if ( selection.Plan ) PlaySound( "plugin_wood_hit", piece.Position, 12f );
		ShowPlacementCost( player, payment );
		if ( selection.BeltSlot >= 0 && player.Inventory.Get( selection.BeltSlot ).IsEmpty ) Cancel( player );
	}

	string BuildingId( TriangleBuildingSelection selection, TriangleBuildingCandidate piece )
	{
		string id = selection.Kind > 0 ? TriangleItemPrefix + selection.Kind
			: piece.TriangleTraversal ? TraversalId( selection.HeldItem.Title ) : selection.HeldItem.Title;
		return selection.Plan ? TwigId( id ) : id;
	}

	TriangleBuildingPayment TriangleCost( RustPlayer player, TriangleBuildingSelection selection ) =>
		selection.BeltSlot >= 0
			? new TriangleBuildingPayment { Item = TriangleItemPrefix + selection.Kind, Amount = 1 }
			: GetTrianglePayment( player, selection.Kind );

	bool CanPlaceHeldPiece( RustPlayer player, TriangleBuildingSelection selection )
	{
		if ( selection.BeltSlot >= 0 ) return player.Inventory.Get( selection.BeltSlot ).Definition == selection.HeldItem;
		return CallPlugin( "BuildingTools", "placement-available", player.SteamId, selection.HeldItem.Title, selection.Payment ) == "1";
	}

	string Charge( RustPlayer player, TriangleBuildingSelection selection )
	{
		if ( selection.HeldItem != null )
		{
			if ( !CanPlaceHeldPiece( player, selection ) ) return null;
			string title = selection.HeldItem.Title;
			if ( selection.BeltSlot < 0 ) return CallPlugin( "BuildingTools", "placement-pay", player.SteamId, title, selection.Payment );
			return player.Inventory.TakeFromSlot( selection.BeltSlot, 1 ) ? $"{title}|1" : null;
		}
		var cost = TriangleCost( player, selection );
		if ( !CanPayTriangle( player, cost, selection.BeltSlot ) ) return null;
		bool paid = selection.BeltSlot >= 0 ? player.Inventory.TakeFromSlot( selection.BeltSlot, 1 ) : TakeItem( player, cost.Item, cost.Amount );
		return paid ? $"{cost.Item}|{cost.Amount}" : null;
	}

	void ShowPlacementCost( RustPlayer player, string payment )
	{
		foreach ( var line in payment.Split( '\n' ) )
		{
			var fields = line.Split( '|' );
			if ( fields.Length != 2 || !int.TryParse( fields[1], out var amount ) || amount <= 0 ) continue;
			Notify( player, new PluginNotice
			{
				Style = "gain", Icon = fields[0], Text = $"−{amount} {T( player, ItemVariants.Find( fields[0] )?.DisplayTitle ?? fields[0] )}", Seconds = 2.5f
			} );
		}
	}

	Vector3 Origin( TriangleBuildingCandidate piece, ItemDefinition item ) =>
		item.StructureType == StructureType.Foundation
			? piece.Position - Vector3.Up * (piece.Square ? SquareDeckHeight( item ) : TriangleDeckHeight) : piece.Position;

	bool Allowed( RustPlayer player, TriangleBuildingCandidate piece, ItemDefinition item )
	{
		if ( piece == null || piece.BlockedPreview || (piece.Position - player.WorldPosition).Length > 290f ) return false;
		if ( piece.Near == null ? item.StructureType != StructureType.Foundation
			: !piece.Near.IsValid() || Rooms.Apart( player.GameObject, piece.Near ) || !MayUseBuilding( player, OwnerOf( piece.Near ) ) ) return false;
		return !NoPlacementZone.Blocks( player.Scene, item, Origin( piece, item ), Rotation.FromYaw( piece.Yaw ) );
	}

	// Guard both hooks. Some snap plugins consult CanBuild before trying stock placement.
	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( item == null || !Custom( item.VariantId ) ) return null;
		return _builder == player && IsItem( item, _buildingItem ) ? (bool?)null : false;
	}

	public override bool? CanPlace( RustPlayer player, BuildSpot spot )
	{
		var item = spot.Item;
		if ( !_assetsReady || item == null ) return null;
		if ( CanBuild( player, item, spot.Position ) == false ) return false;
		if ( item.StructureType != StructureType.Foundation || item.PlaceModel == null ) return null;

		// The engine can move the requested transform slightly when it snaps onto a grid.
		bool triangle = _kinds.ContainsKey( item.VariantId );
		var center = spot.Position + Vector3.Up * (triangle ? TriangleDeckHeight : SquareDeckHeight( item ));
		var footprint = triangle ? Corners( center, spot.Rotation.Yaw() ) : SquareCorners( center, spot.Rotation );
		return ClearOfFoundations( player, center, footprint, 0f, !triangle ) ? (bool?)null : false;
	}

	TriangleBuildingCandidate ResolvePlacement( RustPlayer player, TriangleBuildingSelection selection, bool preview )
	{
		var item = selection.HeldItem;
		if ( item == null ) return Resolve( player, selection.Kind, preview );
		var aim = Aim( player, Reach );
		var type = item.StructureType;
		if ( type == StructureType.Foundation && aim != null )
		{
			var square = new TriangleBuildingCandidate { Square = true };
			if ( PlaceFoundation( player, square, aim, FreeFoundationGap( player ).HasValue ) ) return square;
			if ( Triangular( NativeFoundation( aim.Target ) ) || FreeFoundationGap( player ).HasValue ) return null;
		}
		if ( IsTraversal( type ) ) return ResolveTraversal( player, aim, item );
		if ( UsesWalls() )
		{
			if ( IsWallType( type ) ) return ResolvePillarlessWall( player, aim, item, preview );
			if ( type == StructureType.Ceiling && ResolveRoofAtWall( player, aim, new TriangleBuildingCandidate { Square = true },
				item.PlaceModel, out var roof, preview ) ) return roof;
		}
		if ( aim != null && Triangular( NativeFoundation( aim.Target ) ) )
			return type == StructureType.Pillar || IsWallType( type ) ? ResolveAttachment( player, aim, item ) : null;

		var spot = AimBuilding( player, item.Title );
		if ( spot?.Valid != true ) return null;
		var pos = spot.Position;
		if ( type == StructureType.Foundation )
		{
			pos += Vector3.Up * SquareDeckHeight( item );
			if ( !ClearOfFoundations( player, pos, SquareCorners( pos, Rotation.FromYaw( spot.Yaw ) ), 0f, false ) ) return null;
		}
		return new TriangleBuildingCandidate { Near = spot.Building, Position = pos, Yaw = spot.Yaw, Square = true };
	}

	TriangleBuildingCandidate Resolve( RustPlayer player, int kind, bool showBlocked = false )
	{
		var aim = Aim( player, Reach );
		if ( aim == null ) return null;

		var piece = new TriangleBuildingCandidate();
		if ( IsFoundation( kind ) )
		{
			if ( !PlaceFoundation( player, piece, aim ) )
				return showBlocked ? BlockedAtAim( player, aim, piece, true ) : null;
			return piece;
		}

		bool walls = UsesWalls();
		var model = Model.Load( RoofModel );
		if ( walls && ResolveRoofAtWall( player, aim, piece, model, out var attached, showBlocked ) ) return attached;
		var support = FoundationTarget( player, aim );
		if ( !Triangular( support ) ) return showBlocked ? BlockedAtAim( player, aim, piece ) : null;
		piece.Near = support.GameObject;
		piece.Position = Deck( support );
		piece.Yaw = support.WorldRotation.Yaw();
		var corners = Footprint( support );
		StructureMaterial? material = ToolsActive() ? null : ItemDatabase.Find( Icon( kind ) ).StructureMaterial;
		if ( support.Master == null || !MayUseBuilding( player, OwnerOf( piece.Near ) )
			|| !RoofSupported( support.Master, corners, walls, material )
			|| !RoofFits( player, piece.Position, corners, model ) ) return Blocked( piece, showBlocked );
		return piece;
	}

	bool RoofSupported( StructureMaster master, List<Vector3> corners, bool walls, StructureMaterial? material )
	{
		for ( int i = 0; i < corners.Count; i++ )
		{
			if ( walls )
			{
				var middle = (corners[i] + corners[(i + 1) % corners.Count]) * 0.5f;
				foreach ( var wall in master.Pieces )
					if ( IsWallType( wall.Type ) && SameAnchor( wall.WorldPosition, middle ) ) return true;
			}
			else if ( !HasPillar( master, corners[i], material ) ) return false;
		}
		return !walls;
	}

	TriangleBuildingCandidate Blocked( TriangleBuildingCandidate piece, bool showBlocked )
	{
		if ( !showBlocked ) return null;
		piece.BlockedPreview = true;
		return piece;
	}

	TriangleBuildingCandidate BlockedAtAim( RustPlayer player, PluginAim aim, TriangleBuildingCandidate piece, bool foundation = false )
	{
		if ( aim == null ) return null;
		PositionAtAim( player, piece, aim.Point, foundation );
		return Blocked( piece, true );
	}

	bool ResolveRoofAtWall( RustPlayer player, PluginAim aim, TriangleBuildingCandidate candidate, Model model, out TriangleBuildingCandidate roof, bool showBlocked = false )
	{
		roof = null;
		if ( aim?.Target == null ) return false;
		var native = aim.Target.Components.GetInAncestorsOrSelf<StructurePiece>();
		if ( native == null ) return false;
		candidate.Near = native.GameObject;
		if ( native.Type == StructureType.Ceiling )
		{
			candidate.Position = native.WorldPosition;
			candidate.Yaw = native.WorldRotation.Yaw();
			roof = Blocked( candidate, showBlocked );
			return true;
		}
		if ( !IsWallType( native.Type ) ) return false;
		var midpoint = native.WorldPosition;
		float yaw = native.WorldRotation.Yaw();
		string owner = OwnerOf( native.GameObject );
		float wallHeight = native.Definition.PlaceModel.Bounds.Maxs.z;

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
				&& RoofFits( player, candidate.Position, Footprint( candidate ), model ) )
			{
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

	bool RoofFits( RustPlayer player, Vector3 center, List<Vector3> footprint, Model model )
	{
		var slab = RoofSlab( center, model );
		foreach ( var piece in NearbyPieces( player, center, new Vector3( 150f, 150f, 320f ) ) )
			if ( piece.Type == StructureType.Ceiling
				&& (piece.WorldPosition - center).WithZ( 0f ).LengthSquared < 280f * 280f
				&& SlabsIntersect( slab, RoofSlab( piece.WorldPosition, Triangular( piece ) ? Model.Load( RoofModel ) : piece.Definition.PlaceModel ) )
				&& Overlaps( footprint, Footprint( piece ) ) ) return false;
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
		var native = NativeFoundation( aim.Target );
		var footprint = native == null ? null : Footprint( native );
		if ( footprint == null ) return false;
		// Only an intentional edge aim can snap off the top of an occupied foundation.
		float edgeBand = FreeFoundationGap( player ).HasValue ? PreferFreeSnapRange() : EdgeAimDistance;
		return EdgeDistance( aim.Point, footprint, out _, out _ ) > edgeBand;
	}

	bool PlaceFoundation( RustPlayer player, TriangleBuildingCandidate piece, PluginAim aim, bool allowGround = true )
	{
		if ( AimingInsideFoundation( player, aim ) ) return false;
		var gap = FreeFoundationGap( player );
		if ( allowGround && gap.HasValue && PlaceGroundFoundation( player, piece, aim, gap.Value ) ) return true;
		float assistRange = gap.HasValue ? PreferFreeSnapRange() : float.MaxValue;
		var margin = FoundationGroundMargin();
		if ( margin.HasValue && (!piece.Square || gap.HasValue || !allowGround)
			&& SnapFoundationFromGround( player, piece, aim, margin.Value, aimRadius: assistRange ) ) return true;

		var support = FoundationTarget( player, aim );
		if ( support != null && MayUseBuilding( player, OwnerOf( support.GameObject ) ) )
		{
			piece.Near = support.GameObject;
			return SnapToFreeEdge( player, piece, Deck( support ), Footprint( support ), aim.Point, piece.Square ? HalfEdge : InnerRadius, assistRange );
		}
		if ( !piece.Square && !margin.HasValue && SnapFoundationFromGround( player, piece, aim, 0f, true ) ) return true;
		return allowGround && !gap.HasValue && PlaceGroundFoundation( player, piece, aim, 0f );
	}

	bool PlaceGroundFoundation( RustPlayer player, TriangleBuildingCandidate piece, PluginAim aim, float gap )
	{
		if ( aim.Kind != "world" || aim.Normal.z < 0.85f ) return false;
		PositionAtAim( player, piece, aim.Point, true );
		var footprint = Footprint( piece );
		if ( !ClearOfFoundations( player, piece.Position, footprint, gap, false ) ) return false;
		var lift = GroundLift( player, piece.Position, footprint, true, piece.Square );
		if ( !lift.HasValue ) return false;
		piece.Position += Vector3.Up * lift.Value;
		return (piece.Position - player.WorldPosition).Length <= 290f;
	}

	void PositionAtAim( RustPlayer player, TriangleBuildingCandidate piece, Vector3 point, bool foundation )
	{
		piece.Position = point + Vector3.Up * (foundation ? 12f : 0f);
		var facing = point - player.WorldPosition;
		double degrees = Math.Atan2( facing.y, facing.x ) * 180d / Math.PI;
		piece.Yaw = (float)Math.Round( degrees / 15d ) * 15f;
	}

	float? FoundationGroundMargin() =>
		float.TryParse( CallPlugin( "SnapAssist", "foundation-ground-margin" ), out var margin ) ? margin : (float?)null;

	bool SnapFoundationFromGround( RustPlayer player, TriangleBuildingCandidate piece, PluginAim aim, float margin, bool squaresOnly = false, float aimRadius = 0f )
	{
		if ( aim?.Kind != "world" || aim.Normal.z < 0.85f ) return false;

		var hit = aim.Point;
		float reach = squaresOnly ? HalfEdge + InnerRadius * 3f : HalfEdge * 4f + margin;
		float best = float.MaxValue;
		var candidate = new TriangleBuildingCandidate { Square = piece.Square };
		var radius = new Vector3( reach, reach, 45f );
		var seen = new HashSet<StructurePiece>();
		foreach ( var nearby in player.Scene.FindInPhysics( new BBox( hit - radius, hit + radius ) ) )
		{
			var foundation = NativeFoundation( nearby );
			if ( foundation == null || !seen.Add( foundation ) || Rooms.Apart( player.GameObject, foundation.GameObject )
				|| !MayUseBuilding( player, OwnerOf( foundation.GameObject ) ) ) continue;
			if ( squaresOnly && Triangular( foundation ) ) continue;
			candidate.Near = foundation.GameObject;
			var center = Deck( foundation );
			if ( Math.Abs( center.z - hit.z ) > 45f || (squaresOnly && (center - hit).WithZ( 0f ).LengthSquared > reach * reach) ) continue;
			ScoreGroundEdges( player, piece, candidate, hit, center, Footprint( foundation ), margin, aimRadius, ref best );
		}
		return best < float.MaxValue;
	}

	void ScoreGroundEdges( RustPlayer player, TriangleBuildingCandidate piece, TriangleBuildingCandidate candidate, Vector3 hit,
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
			piece.Near = candidate.Near;
			piece.Position = candidate.Position;
			piece.Yaw = candidate.Yaw;
		}
	}

	TriangleBuildingCandidate ResolveAttachment( RustPlayer player, PluginAim aim, ItemDefinition item )
	{
		var support = NativeFoundation( aim.Target );
		if ( support?.Master == null || !MayUseBuilding( player, OwnerOf( support.GameObject ) ) ) return null;
		var corners = Footprint( support );
		var piece = new TriangleBuildingCandidate
		{
			Near = support.GameObject,
			Yaw = support.WorldRotation.Yaw()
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
			if ( !found || HasPillar( support.Master, piece.Position, null ) ) return null;
		}
		else
		{
			if ( !ResolveWallSpan( player, support.Master, corners, aim.Point, ToolsActive() ? null : item.StructureMaterial, piece ) ) return null;
		}
		return (piece.Position - player.WorldPosition).Length <= 290f ? piece : null;
	}

	bool ResolveWallSpan( RustPlayer player, StructureMaster master, List<Vector3> corners, Vector3 hit, StructureMaterial? material, TriangleBuildingCandidate piece )
	{
		float nearest = EdgeAimDistance * EdgeAimDistance;
		bool found = false;
		for ( int i = 0; i < corners.Count; i++ )
		{
			var start = corners[i];
			var end = corners[(i + 1) % corners.Count];
			float distance = DistanceToEdgeSquared( hit, start, end );
			if ( distance >= nearest || !HasPillar( master, start, material ) || !HasPillar( master, end, material ) ) continue;
			var midpoint = (start + end) * 0.5f;
			if ( WallAt( player, midpoint ) ) continue;
			nearest = distance;
			piece.Position = midpoint;
			var edge = end - start;
			piece.Yaw = (float)(Math.Atan2( edge.y, edge.x ) * 180d / Math.PI);
			found = true;
		}
		return found;
	}

	TriangleBuildingCandidate ResolvePillarlessWall( RustPlayer player, PluginAim aim, ItemDefinition item, bool showBlocked = false )
	{
		var targeted = NativeFoundation( aim?.Target );
		var nativeWall = aim?.Target?.Components.GetInAncestorsOrSelf<StructurePiece>();
		if ( nativeWall != null && IsWallType( nativeWall.Type ) )
			return Blocked( new TriangleBuildingCandidate { Position = nativeWall.WorldPosition, Yaw = nativeWall.WorldRotation.Yaw(), Square = true }, showBlocked );
		// For a ray above the deck, target the future wall face without looking through existing solids.
		var eye = player.Controller.EyePosition;
		var forward = player.Controller.EyeAngles.Forward;
		var ray = player.Scene.Trace.Ray( eye, eye + forward * (Reach * 39.3701f) )
			.IgnoreGameObjectHierarchy( player.GameObject ).RunIn( player.GameObject );
		float rayLength = ray.Hit ? (ray.EndPosition - eye).Length : Reach * 39.3701f;
		float wallHeight = item.PlaceModel.Bounds.Maxs.z;

		var choices = new List<TriangleBuildingWallSnap>();
		var amount = new Vector3( 290f + HalfEdge, 290f + HalfEdge, 290f );
		var origin = player.WorldPosition;
		var seen = new HashSet<StructurePiece>();
		foreach ( var nearby in player.Scene.FindInPhysics( new BBox( origin - amount, origin + amount ) ) )
		{
			var foundation = NativeFoundation( nearby );
			if ( foundation == null || !seen.Add( foundation ) || Rooms.Apart( player.GameObject, foundation.GameObject )
				|| !MayUseBuilding( player, OwnerOf( foundation.GameObject ) ) ) continue;
			var center = Deck( foundation );
			if ( !NearWallPlayer( player, center, wallHeight ) ) continue;
			var sample = new TriangleBuildingCandidate { Near = foundation.GameObject, Square = !Triangular( foundation ) };
			ScoreWallEdges( choices, Footprint( foundation ), sample, player,
				aim != null ? aim.Point : (Vector3?)null, targeted == foundation, rayLength, wallHeight );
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
		bool occupied = WallAt( player, best.Piece.Position );
		if ( !occupied && previous != null && previous.Score <= best.Score + WallSnapHysteresis && !WallAt( player, previous.Piece.Position ) )
		{
			best = previous;
			best.Piece.Yaw = preview.Yaw;
		}
		var piece = best.Piece;
		return occupied ? Blocked( piece, showBlocked ) : piece;
	}

	bool NearWallPlayer( RustPlayer player, Vector3 center, float wallHeight )
	{
		var offset = center - player.WorldPosition;
		float reach = 290f + HalfEdge;
		return offset.z >= -wallHeight - WallSnapDeckHeight && offset.z <= 290f && offset.WithZ( 0f ).LengthSquared <= reach * reach;
	}

	void ScoreWallEdges( List<TriangleBuildingWallSnap> choices, List<Vector3> corners, TriangleBuildingCandidate anchor,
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
				Piece = new TriangleBuildingCandidate
				{
					Near = anchor.Near,
					Square = anchor.Square,
					Position = position,
					Yaw = (float)(Math.Atan2( edge.y, edge.x ) * 180d / Math.PI)
				}
			} );
		}
	}

	IEnumerable<StructurePiece> NearbyPieces( RustPlayer player, Vector3 center, Vector3 radius )
	{
		foreach ( var obj in player.Scene.FindInPhysics( new BBox( center - radius, center + radius ) ) )
		{
			var piece = obj.Components.GetInAncestorsOrSelf<StructurePiece>();
			if ( piece != null && !Rooms.Apart( player.GameObject, piece.GameObject ) ) yield return piece;
		}
	}

	bool WallAt( RustPlayer player, Vector3 position )
	{
		foreach ( var existing in NearbyPieces( player, position, new Vector3( 32f, 32f, 180f ) ) )
			if ( existing.IsValid() && IsWallType( existing.Type ) && SameAnchor( existing.WorldPosition, position ) ) return true;
		return false;
	}

	bool HasPillar( StructureMaster master, Vector3 position, StructureMaterial? material )
	{
		foreach ( var piece in master.Pieces )
			if ( piece.IsValid() && piece.Type == StructureType.Pillar && SameAnchor( piece.WorldPosition, position )
				&& (!material.HasValue || material.Value == piece.Definition.StructureMaterial) ) return true;
		return false;
	}

	bool SameAnchor( Vector3 first, Vector3 second ) => (first - second).LengthSquared < 64f;

	bool IsWallType( StructureType? type ) => type == StructureType.Wall || type == StructureType.Doorway || type == StructureType.WindowWall;

	bool SnapsToTriangle( StructureType type ) => type == StructureType.Foundation || type == StructureType.Pillar || IsWallType( type );

	bool IsTraversal( StructureType type ) => type == StructureType.Stairs || type == StructureType.Ramp;
	string TriangleTraversalModel( StructureType type ) => type == StructureType.Stairs ? TriangleStairsModel : TriangleRampModel;

	bool Supported( StructureType type ) => SnapsToTriangle( type ) || type == StructureType.Ceiling || IsTraversal( type );

	bool ClearOfFoundations( RustPlayer player, Vector3 center, List<Vector3> footprint, float gap, bool trianglesOnly )
	{
		// 2.5 metres in Source units, measured between the actual edges.
		const float foreignGap = 98.4252f;
		float extent = 145f + Math.Max( gap, foreignGap );
		var radius = new Vector3( extent, extent, 80f );
		foreach ( var nearby in player.Scene.FindInPhysics( new BBox( center - radius, center + radius ) ) )
		{
			var existing = NativeFoundation( nearby );
			if ( existing == null || Rooms.Apart( player.GameObject, existing.GameObject ) || (trianglesOnly && !Triangular( existing )) ) continue;
			float separation = MayUseBuilding( player, OwnerOf( existing.GameObject ) ) ? gap : Math.Max( gap, foreignGap );
			if ( FoundationsConflict( footprint, Footprint( existing ), separation ) ) return false;
		}
		return true;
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
			if ( candidate == null || Rooms.Apart( player.GameObject, candidate.GameObject ) || !MayUseBuilding( player, OwnerOf( candidate.GameObject ) ) ) continue;
			var center = Deck( candidate );
			if ( Math.Abs( center.z - point.z ) > 45f ) continue;
			float distance = EdgeDistance( point, Footprint( candidate ), out _, out _ );
			if ( distance >= nearest ) continue;
			nearest = distance;
			best = candidate;
		}
		return best;
	}

	Vector3 Deck( StructurePiece piece ) =>
		piece.Type == StructureType.Foundation
			? piece.WorldPosition + Vector3.Up * (Triangular( piece ) ? TriangleDeckHeight : SquareDeckHeight( piece.Definition ))
			: piece.WorldPosition;

	List<Vector3> Footprint( StructurePiece piece ) => Triangular( piece )
		? Corners( Deck( piece ), piece.WorldRotation.Yaw() )
		: SquareCorners( Deck( piece ), piece.WorldRotation );

	List<Vector3> Footprint( TriangleBuildingCandidate foundation ) => foundation.Square
		? SquareCorners( foundation.Position, Rotation.FromYaw( foundation.Yaw ) )
		: Corners( foundation.Position, foundation.Yaw );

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
			RefreshPreview( player, selection );
		}
	}

	void RefreshPreview( RustPlayer player, TriangleBuildingSelection selection )
	{
		var piece = ResolvePlacement( player, selection, true );
		if ( piece == null )
		{
			ClearGhost( player.SteamId );
			return;
		}
		var item = selection.HeldItem ?? ItemDatabase.Find( Icon( selection.Kind ) );
		string model = selection.Kind > 0 ? ModelPath( selection.Kind )
			: piece.TriangleTraversal ? TriangleTraversalModel( item.StructureType ) : item.PlaceModel.Name;
		bool canPay = selection.Kind > 0 ? CanPayTriangle( player, TriangleCost( player, selection ), selection.BeltSlot )
			: CanPlaceHeldPiece( player, selection );
		piece.BlockedPreview = !canPay || !Allowed( player, piece, item );
		piece.Position = Origin( piece, item );
		UpdateGhost( player, model, piece, item.StructureType == StructureType.Foundation );
	}

	void TrySnapHeldPiece( RustPlayer player )
	{
		if ( !string.IsNullOrEmpty( player.PlacingTool ) || !AvailableTo( player ) ) return;
		var item = player.Inventory.ActiveStack.Definition;
		if ( item == null || !Supported( item.StructureType ) || StockBlocked() ) return;
		if ( _kinds.TryGetValue( item.VariantId, out var kind ) )
		{
			if ( IsItem( item, TriangleItemPrefix + kind ) ) SelectTriangle( player, kind, "recipe", player.Inventory.ActiveSlotIndex );
			return;
		}
		if ( item.VariantId != 0 || item.PlaceModel == null ) return;
		var aim = Aim( player, Reach );
		if ( aim == null ) return;
		var support = aim.Target?.Components.GetInAncestorsOrSelf<StructurePiece>();
		if ( item.StructureType == StructureType.Foundation ) support = FoundationTarget( player, aim );
		bool free = item.StructureType == StructureType.Foundation && FreeFoundationGap( player ).HasValue;
		if ( (!free && !Triangular( support )) || !Knows( player, item.Title ) ) return;
		var selection = new TriangleBuildingSelection { HeldItem = item, BeltSlot = player.Inventory.ActiveSlotIndex };
		if ( free || ResolvePlacement( player, selection, false ) != null ) Select( player, selection, item.DisplayTitle );
	}

	void UpdateGhost( RustPlayer player, string model, TriangleBuildingCandidate piece, bool lockToSocket = false )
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

	float FoundationSupportDepth( bool square ) => square ? 32f : TriangleDeckHeight - Model.Load( FoundationModel ).PhysicsBounds.Mins.z - 4f;

	float? GroundLift( RustPlayer player, Vector3 center, List<Vector3> footprint, bool allowLift, bool square )
	{
		const float clearance = 2f;
		float depth = FoundationSupportDepth( square );
		if ( !TryGroundHeight( player, center, out float lowest, depth ) ) return null;
		float highest = lowest;
		foreach ( var corner in footprint )
		{
			var sample = center + (corner - center) * 0.88f;
			if ( !TryGroundHeight( player, sample, out float height, depth ) ) return null;
			lowest = Math.Min( lowest, height );
			highest = Math.Max( highest, height );
		}
		float deck = allowLift ? Math.Max( center.z, highest + clearance ) : center.z;
		return deck >= highest + clearance && deck <= lowest + depth ? deck - center.z : null;
	}

	bool TryGroundHeight( RustPlayer player, Vector3 point, out float height, float depth )
	{
		height = 0f;
		var trace = player.Scene.Trace.Ray( point + Vector3.Up * 24f, point - Vector3.Up * depth )
			.IgnoreGameObjectHierarchy( player.GameObject );
		var hit = trace.RunIn( player.GameObject );
		// Footprint overlap has already been checked. Ignore neighboring foundation trim when sampling the terrain.
		HashSet<GameObject> ignored = null;
		while ( hit.Hit && hit.GameObject != null )
		{
			var foundation = NativeFoundation( hit.GameObject )?.GameObject;
			if ( foundation == null ) break;
			ignored ??= new HashSet<GameObject>();
			if ( !ignored.Add( foundation ) ) return false;
			trace = trace.IgnoreGameObjectHierarchy( foundation );
			hit = trace.RunIn( player.GameObject );
		}
		if ( !hit.Hit || hit.Normal.z < 0.85f ) return false;
		if ( hit.GameObject != null && PlacedItem( hit.GameObject ) != null ) return false;
		height = hit.EndPosition.z;
		return true;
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

	bool SnapToFreeEdge( RustPlayer player, TriangleBuildingCandidate piece, Vector3 center, List<Vector3> corners, Vector3 hit, float inset, float aimRadius = 0f )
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

	bool TryFoundationEdge( RustPlayer player, TriangleBuildingCandidate piece, Vector3 center, List<Vector3> corners, int index, float inset )
	{
		var midpoint = (corners[index] + corners[(index + 1) % corners.Count]) * 0.5f;
		Vector3 outward = (midpoint - center).Normal;
		piece.Position = midpoint + outward * inset;
		piece.Yaw = (float)(Math.Atan2( -outward.x, outward.y ) * 180d / Math.PI);
		var footprint = Footprint( piece );
		return (piece.Position - player.WorldPosition).Length <= 290f
			&& ClearOfFoundations( player, piece.Position, footprint, 0f, false )
			&& GroundLift( player, piece.Position, footprint, false, piece.Square ).HasValue;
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

	TriangleBuildingCandidate ResolveTraversal( RustPlayer player, PluginAim aim, ItemDefinition item )
	{
		if ( aim?.Target == null ) return null;
		var native = aim.Target.Components.GetInAncestorsOrSelf<StructurePiece>();
		if ( native?.Definition?.PlaceModel == null || !MayUseBuilding( player, OwnerOf( native.GameObject ) ) ) return null;
		bool triangle = Triangular( native );
		if ( native.Type != StructureType.Foundation && native.Type != StructureType.Ceiling ) return null;
		var center = Deck( native );
		if ( native.Type == StructureType.Ceiling )
		{
			var model = triangle ? Model.Load( RoofModel ) : native.Definition.PlaceModel;
			center += Vector3.Up * model.PhysicsBounds.Maxs.z;
		}
		float yaw = native.WorldRotation.Yaw();
		float distance = (center - player.WorldPosition).LengthSquared;
		if ( !float.IsFinite( distance ) || distance > 290f * 290f ) return null;
		if ( triangle && !HasModel( TriangleTraversalModel( item.StructureType ), true ) ) return null;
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
		return new TriangleBuildingCandidate
		{
			Near = native.GameObject, Square = !triangle, TriangleTraversal = triangle, Position = center, Yaw = facing
		};
	}

	string Hammer( string method, string[] args )
	{
		var player = FindPlayer( args[0] );
		if ( player == null ) return null;
		GameObject obj;
		if ( args.Length == 3 )
		{
			if ( !Guid.TryParse( args[2], out var id ) ) return null;
			obj = player.Scene.Directory.FindByGuid( id );
		}
		else obj = Aim( player, 5f )?.Target;
		var target = obj?.Components.GetInAncestorsOrSelf<StructurePiece>();
		if ( target?.Definition == null || !Custom( target.Definition.VariantId ) ) return null;
		// BuildingTools otherwise retries failed upgrades through its stock square path.
		bool action = method == "hammer-upgrade" || method == "hammer-upgrade-metal" || method == "hammer-repair";
		string result = AvailableTo( player ) ? HammerPiece( player, target, method, args ) : null;
		return action ? "1" : result;
	}

	string HammerPiece( RustPlayer player, StructurePiece target, string method, string[] args )
	{
		var item = target.Definition;
		float maxHealth = item.MaxHealth;
		if ( method == "hammer-health" ) return $"{(int)Math.Ceiling( target.Health )}|{(int)Math.Ceiling( maxHealth )}";
		if ( Rooms.Apart( player.GameObject, target.GameObject ) || !MayUseBuilding( player, OwnerOf( target.GameObject ) )
			|| (target.WorldPosition - player.WorldPosition).Length > 340f ) return null;
		if ( method == "hammer-removal-deadline" && target.PlacedBy == player.SteamId )
			return CallPlugin( "BuildingTools", "removal-deadline", target.PlacedAt.ToString() );
		// Native removal is handled by BuildingTools, including its owner and time checks.
		bool twig = _twigs.Contains( item.VariantId );
		bool metal = item.StructureMaterial == StructureMaterial.Metal;
		if ( method == "hammer-status" )
		{
			string tier = twig ? "Twig" : metal ? "Metal" : "Timber";
			return $"{tier}|{T( player, "{0}/{1} HP", Math.Ceiling( target.Health ), Math.Ceiling( maxHealth ) )}";
		}
		if ( method == "hammer-next-tier" ) return twig ? "Timber" : metal ? null : "Metal";
		if ( args.Length < 2 || args.Length > 3 ) return null;

		string payment = args[1];
		if ( !IsPayment( payment ) ) return null;
		bool repair = method == "hammer-repair" || method == "hammer-repair-quote";
		bool toMetal = method == "hammer-metal-quote" || method == "hammer-upgrade-metal";
		if ( !repair && !toMetal && method != "hammer-quote" && method != "hammer-upgrade" ) return null;
		if ( !repair && metal ) return null;
		Dictionary<string, int> cost;
		string nextId = null;
		float repairedHealth = 0f;
		if ( repair )
		{
			if ( target.Health >= maxHealth ) return null;
			if ( !float.TryParse( CallPlugin( "BuildingTools", "repair-cap", maxHealth.ToString() ), out var cap ) || cap <= 0f ) return null;
			repairedHealth = Math.Min( maxHealth, target.Health + cap );
			var repairItem = twig ? "Wood" : metal ? LowQualityMetal : Planks;
			cost = new Dictionary<string, int> { [repairItem] = Math.Max( 1, (int)Math.Ceiling( (repairedHealth - target.Health) / maxHealth * 4f ) ) };
		}
		else
		{
			bool toWood = twig && !toMetal;
			string nextTitle = toWood ? item.Title : item.Title.Replace( "Wood ", "Metal " );
			if ( ItemDatabase.Find( nextTitle ) == null || !Knows( player, nextTitle ) ) return null;
			if ( _kinds.TryGetValue( item.VariantId, out var current ) )
			{
				int kind = (toWood ? 1 : 3) + (IsFoundation( current ) ? 0 : 1);
				nextId = TriangleItemPrefix + kind;
				var quote = GetTierPayment( kind );
				cost = new Dictionary<string, int> { [quote.Item] = quote.Amount };
			}
			else
			{
				nextId = _traversals.Contains( item.VariantId ) ? TraversalId( nextTitle ) : nextTitle;
				if ( nextId != nextTitle && !_traversals.Contains( ItemVariants.IdOf( nextId ) ) ) return null;
				cost = ReadLedger( CallPlugin( "BuildingTools", "upgrade-quote", player.SteamId, nextTitle, payment ) );
			}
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

		bool changed = false;
		try
		{
			if ( repair )
			{
				float before = target.Health;
				SetPlacedHealth( target.GameObject, repairedHealth );
				changed = target.Health > before;
			}
			else changed = UpgradeBuilding( target.GameObject, nextId );
		}
		finally
		{
			if ( !changed ) Refund( player, debits );
		}
		if ( !changed ) return null;
		SaveWorldSoon();
		PlaySound( repair ? (metal ? "plugin_metal_hit" : "plugin_wood_hit") : (toMetal || !twig ? "plugin_metal_sheet" : "plugin_wood_hit"), target.WorldPosition, 12f );
		ShowPlacementCost( player, string.Join( "\n", debits ) );
		return "1";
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
			if ( fields.Length != 2 || !int.TryParse( fields[1], out var amount ) || amount <= 0 ) continue;
			int left = Give( player, fields[0], amount );
			if ( left > 0 ) Give( SpawnLootBag( player.WorldPosition ), fields[0], left );
		}
	}

	public override void OnWipe( bool full ) => ClearPlacements();
	public override void OnUnloaded() => ClearPlacements();

	void ClearPlacements()
	{
		foreach ( var player in Players )
			if ( _placing.ContainsKey( player.SteamId ) ) Cancel( player );
		foreach ( var preview in _previews.Values ) RemoveProp( preview.Prop );
		_previews.Clear();
		_placing.Clear();
	}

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
			&& selection.HeldItem?.StructureType == StructureType.Foundation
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
