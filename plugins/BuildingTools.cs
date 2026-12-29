// BuildingTools requires the Rust Legacy UpgradeBuilding API.
using System;
using System.Collections.Generic;
using RustLegacy;
using Sandbox;

public class BuildingToolsConfig
{
	public int TwigWoodPercent { get; set; } = 25;
	public int TwigHealth { get; set; } = 25;
	public int BindSlot { get; set; } = 2;
	public bool UseRadialAddon { get; set; } = true;
	public int WoodRecipePercent { get; set; } = 100;
	public int MetalRecipePercent { get; set; } = 100;
	public int PlacementEditSeconds { get; set; } = 300;
	public bool ShareBuildingWithTeam { get; set; } = true;
	public bool BlockStructureCrafting { get; set; } = false;
	public bool HideInteractionRepair { get; set; } = true;
	public int RepairPercentPerHit { get; set; } = 15;
	public int MinimumRepairHp { get; set; } = 2;
	public float RepairReachMeters { get; set; } = 2f;
}

public class BuildingPlanOption
{
	public int Number { get; set; }
	public string Label { get; set; }
	public string Item { get; set; }
	public string Note { get; set; }
	public bool Enabled { get; set; }
}

public class BuildingMaterialQuote
{
	public Dictionary<string, int> Cost { get; set; } = new Dictionary<string, int>();
}

public class BuildingHammerMenu
{
	public GameObject Target { get; set; }
	public Vector3 Point { get; set; }
	public int Gesture { get; set; }
	public long RemovalDeadline { get; set; }
	public bool CanRepair { get; set; }
}

public class BuildingTools : RustPlugin
{
	const string PlanId = "buildingtools_plan";
	const string HammerId = "buildingtools_hammer";
	const string Plan = "Building Plan";
	const string Hammer = "Building Hammer";
	const int DamageLockSeconds = 300;
	readonly Dictionary<int, string> _twigs = new Dictionary<int, string>();
	readonly Dictionary<string, string> _placing = new Dictionary<string, string>();
	RustPlayer _builder;
	string _buildingItem;
	ItemDefinition _nativeHammer;
	const float HammerReach = 5f;
	const float HammerSwingSeconds = 0.75f;
	const float HammerImpactSeconds = 0.2f;
	const float UnitsPerMeter = 39.3701f;
	readonly Dictionary<string, BuildingHammerMenu> _hammerMenus = new Dictionary<string, BuildingHammerMenu>();
	readonly Dictionary<string, RealTimeUntil> _hammerSwings = new Dictionary<string, RealTimeUntil>();
	readonly Dictionary<string, int> _pendingRepairs = new Dictionary<string, int>();
	int _nextRepair;
	readonly Dictionary<string, string> _hammerHealth = new Dictionary<string, string>();
	readonly Dictionary<string, TimeSince> _planEquips = new Dictionary<string, TimeSince>();
	BuildingToolsConfig _config;
	int _hammerRevision;
	int _planRevision;
	const string PlanSelectionsFile = "last-plan-pieces";
	Dictionary<string, int> _lastPlanPieces;
	readonly List<string> _parts = new List<string>
	{
		"Foundation", "Wall", "Doorway", "Window", "Pillar", "Ceiling", "Stairs", "Ramp"
	};
	readonly List<string> _labels = new List<string>
	{
		"Foundation", "Wall", "Doorway", "Window", "Pillar", "Ceiling / floor", "Stairs", "Ramp"
	};

	public override string Description => "Building plan and hammer for construction, repairs, and upgrades.";

	public override void OnLoaded()
	{
		AddTranslations( "pt", new Dictionary<string, string>
		{
			["Building plan and hammer for construction, repairs, and upgrades."] = "Ferramentas para construir em gravetos, reparar e melhorar.",
			["Repair, upgrade or remove a piece"] = "Repara, melhora ou remove uma peça",
			["Hammer"] = "Martelo",
			["Timber"] = "Madeira",
			["Metal"] = "Metal",
			["Foundation"] = "Fundação",
			["Wall"] = "Parede",
			["Doorway"] = "Vão de porta",
			["Window"] = "Vão de janela",
			["Pillar"] = "Pilar",
			["Ceiling / floor"] = "Teto / piso",
			["Stairs"] = "Escada",
			["Ramp"] = "Rampa",
			["Construction"] = "Construção",
			["No learned blueprints for this material."] = "Nenhuma planta aprendida neste material.",
			["Choose a piece to build."] = "Escolha uma peça para construir.",
			["Left click to place. Esc to cancel."] = "Posicione com o clique esquerdo. Cancele com Esc.",
			["Payment unavailable"] = "Pagamento indisponível",
			["Twig"] = "Gravetos",
			["Repair"] = "Reparar",
			["Full health"] = "Vida cheia",
			["Wait five minutes after damage to upgrade or remove this piece."] = "Aguarde cinco minutos após o dano para melhorar ou remover esta peça.",
			["Wait after taking damage"] = "Aguarde após sofrer dano",
			["Repair unavailable"] = "Reparo indisponível",
			["Upgrade to {0}"] = "Melhorar para {0}",
			["Rotate 90°"] = "Girar 90°",
			["Rotate 120°"] = "Girar 120°",
			["Remove"] = "Remover",
			["Recently placed piece"] = "Peça recém-colocada",
			["{0}/{1} HP"] = "{0}/{1} PV",
			["Wood"] = "Madeira bruta",
			["Wood Planks"] = "Tábuas de madeira",
			["Low Quality Metal"] = "Metal de baixa qualidade",
		} );
		_config = LoadConfig<BuildingToolsConfig>() ?? new BuildingToolsConfig();
		DefineItem( new PluginItem
		{
			Id = PlanId, Base = "Paper", Title = Plan, Tint = "#4f9dff",
			Description = "Equip and use Construction or /buildingplan. With the addon, hold right mouse."
		} );
		DefineItem( new PluginItem
		{
			Id = HammerId, Base = "Paper", Title = Hammer, Description = "Strike to repair. Hold right mouse to upgrade or edit a piece.",
			// Keep existing custom stacks usable after the switch to the regular Hammer.
			Tint = "#e5cba4", Icon = "ui/icons/hammer_icon.png",
			ViewModel = "models/legacy/vm_hammer/vm_hammer.vmdl", ViewOffset = "-3.94,-0.98,-1.97",
			WorldModel = "models/legacy/held_hammer/held_hammer.vmdl",
			Sequences = { ["deploy"] = "deploy", ["fire"] = "fire_1" }
		} );
		DefineRecipe( new PluginRecipe { Result = PlanId, KnownByDefault = true, Ingredients = { ["Wood"] = 10 } } );
		_nativeHammer = ItemDatabase.Find( "Hammer" );
		if ( _nativeHammer?.Title != "Hammer" ) _nativeHammer = null;
		if ( _nativeHammer == null )
			DefineRecipe( new PluginRecipe { Result = HammerId, KnownByDefault = true, Ingredients = { ["Wood"] = 30, ["Stones"] = 10 } } );
		RegisterTwigs();
		AddCommand( "buildinghammer", HammerCommand, "Repair, upgrade or remove a piece", false, "[menu|repair|upgrade|upgrade-metal|rotate|remove] [auto|recipe]" );
		LoadPlan();
		foreach ( var player in Players ) OnPlayerConnected( player );
		Every( 0.1f, UpdateHeldTools );
	}

	public override void OnUnloaded()
	{
		foreach ( var player in Players )
		{
			if ( _hammerMenus.ContainsKey( player.SteamId ) ) CloseHammer( player );
			RemoveHud( player, "plan" );
			CancelPlacement( player );
			RemoveButton( player, "buildingplan" );
			RemoveHud( player, "bind" );
			RemoveHud( player, "crafting" );
			RemoveHud( player, "hide-interaction-repair" );
			RemoveHud( player, "hammer-health" );
			SendToClient( player, "hammer", null );
		}
		_pendingRepairs.Clear();
	}

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		_hammerMenus.Remove( player.SteamId );
		_hammerSwings.Remove( player.SteamId );
		_pendingRepairs.Remove( player.SteamId );
		_hammerHealth.Remove( player.SteamId );
		_planEquips.Remove( player.SteamId );
		_placing.Remove( player.SteamId );
	}

	void UpdateHeldTools()
	{
		long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		foreach ( var player in Players )
		{
			ResumePlanOnEquip( player );
			if ( _hammerMenus.TryGetValue( player.SteamId, out var menu )
				&& (!InHammerReach( player, menu ) || (menu.RemovalDeadline > 0 && now >= menu.RemovalDeadline)) )
				CloseHammer( player );

			string health = Holds( player, HammerId ) ? TargetHealth( player, Aim( player, HammerReach )?.Target ) : null;
			if ( health == null )
			{
				if ( _hammerHealth.Remove( player.SteamId ) ) RemoveHud( player, "hammer-health" );
			}
			else if ( !_hammerHealth.TryGetValue( player.SteamId, out var previous ) || previous != health )
			{
				_hammerHealth[player.SteamId] = health;
				SetHud( player, "hammer-health", new PluginHudBlock { Text = health, Css = "display: none" } );
			}
		}
	}

	string TargetHealth( RustPlayer player, GameObject target )
	{
		if ( target == null || !target.IsValid() || Rooms.Apart( player.GameObject, target ) ) return null;
		var structure = target.Components.GetInAncestorsOrSelf<StructurePiece>();
		if ( structure?.Definition != null ) return HealthValues( structure.Health, structure.Definition.MaxHealth );
		var deployable = target.Components.GetInAncestorsOrSelf<DeployableObject>();
		if ( deployable?.Definition != null ) return HealthValues( deployable.Health, deployable.Definition.MaxHealth );
		var prop = target.Components.GetInAncestorsOrSelf<PluginProp>();
		if ( prop == null || !prop.Solid ) return null;
		string id = prop.GameObject.Id.ToString();
		if ( prop.Plugin == "TriangleBuilding" ) return CallPlugin( prop.Plugin, "hammer-health", player.SteamId, "auto", id );
		return prop.Plugin == "NoPillars" ? CallPlugin( prop.Plugin, "hammer-health", id ) : null;
	}

	string HealthValues( float health, float maximum ) => maximum > 0f ? $"{(int)Math.Ceiling( health )}|{(int)Math.Ceiling( maximum )}" : null;

	long RemovalDeadline( long placedAt )
	{
		long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		return placedAt > 0 && placedAt <= now && now - placedAt < _config.PlacementEditSeconds ? placedAt + _config.PlacementEditSeconds : 0;
	}

	float RepairReach() => Math.Clamp( _config.RepairReachMeters, 0.5f, HammerReach );

	bool InHammerReach( RustPlayer player, BuildingHammerMenu menu, float reachMeters = HammerReach )
	{
		if ( !Holds( player, HammerId ) || menu.Target == null || !menu.Target.IsValid() ) return false;
		var offset = player.Controller.EyePosition - menu.Point;
		float reach = reachMeters * UnitsPerMeter;
		return offset.LengthSquared <= reach * reach;
	}

	void CloseHammer( RustPlayer player )
	{
		if ( _hammerMenus.TryGetValue( player.SteamId, out var menu ) && menu.Gesture == 0 ) CloseMenu( player );
		_hammerMenus.Remove( player.SteamId );
		RemoveHud( player, "hammer" );
	}

	bool Holds( RustPlayer player, string id ) =>
		player != null && !player.IsDead && player.Inventory != null && (IsItem( player.Inventory.ActiveStack, id )
				|| (id == HammerId && _nativeHammer != null && player.Inventory.ActiveStack.Definition == _nativeHammer))
			&& Playing( player ) == "" && BodyOf( player ) == "";

	bool TrianglesAvailable() => CallPlugin( "TriangleBuilding", "available" ) == "1";
	bool Ready() => _twigs.Count == _parts.Count || TrianglesAvailable();

	bool IsConstruction( ItemDefinition item ) =>
		item != null && (item.StructureType != StructureType.None ||
			CallPlugin( "TriangleBuilding", "is-craft-piece", item.DisplayTitle ) == "1");

	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) =>
		_config.BlockStructureCrafting && Ready() && IsConstruction( item ) ? false : (bool?)null;

	public override bool? CanHoldItem( RustPlayer player, ItemDefinition item ) =>
		_config.BlockStructureCrafting && Ready() && IsConstruction( item )
		&& !(item.StructureType == StructureType.Foundation && CallPlugin( "SnapAssist", "equipped-foundations" ) == "1") ? false : (bool?)null;

	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "active" ) return Ready() ? "1" : null;
		if ( method == "blocks-stock" ) return _config.BlockStructureCrafting && Ready() ? "1" : null;
		if ( method == "twig-health" ) return System.Math.Clamp( _config.TwigHealth, 1, 100 ).ToString();
		if ( method == "twig-percent" ) return System.Math.Clamp( _config.TwigWoodPercent, 1, 99 ).ToString();
		if ( method == "repair-cap" && args.Length == 1 && float.TryParse( args[0], out var maximum ) && maximum > 0f )
			return RepairCap( maximum ).ToString();
		if ( method == "holds-plan" && args.Length == 1 ) return Holds( FindPlayer( args[0] ), PlanId ) ? "1" : null;
		if ( method == "building-access" && args.Length == 2 ) return CanEditBuilding( FindPlayer( args[0] ), args[1] ) ? "1" : "0";
		if ( method == "removal-deadline" && args.Length == 1 && long.TryParse( args[0], out var placedAt ) )
		{
			long deadline = RemovalDeadline( placedAt );
			return deadline > 0 ? deadline.ToString() : null;
		}
		return PlanCall( method, args );
	}

	void HammerCommand( ChatCommand cmd )
	{
		var player = cmd.Player;
		if ( player == null ) return;
		string action = cmd.Arg( 0 );
		if ( action == "close" )
		{
			if ( string.IsNullOrEmpty( cmd.Arg( 1 ) ) || (int.TryParse( cmd.Arg( 1 ), out var closeGesture )
				&& _hammerMenus.TryGetValue( player.SteamId, out var menu ) && menu.Gesture == closeGesture) )
				CloseHammer( player );
			return;
		}
		if ( !Holds( player, HammerId ) ) return;
		if ( action == "hit" )
		{
			if ( !_hammerMenus.ContainsKey( player.SteamId ) ) StartHammerSwing( player, null );
			return;
		}
		if ( string.IsNullOrEmpty( action ) || action == "menu" )
		{
			if ( !int.TryParse( cmd.Arg( 1 ), out var gesture ) ) gesture = 0;
			OpenHammer( player, System.Math.Max( 0, gesture ) );
			return;
		}
		if ( action != "repair" && action != "upgrade" && action != "upgrade-metal" && action != "rotate" && action != "remove" ) return;
		string payment = cmd.Arg( 1 );
		if ( string.IsNullOrEmpty( payment ) ) payment = "auto";
		if ( payment != "auto" && payment != "recipe" ) return;
		_hammerMenus.TryGetValue( player.SteamId, out var session );
		string token = cmd.Arg( 2 );
		if ( !string.IsNullOrEmpty( token ) && (!int.TryParse( token, out var selectedGesture )
			|| selectedGesture <= 0 || session == null || selectedGesture != session.Gesture) ) return;
		if ( string.IsNullOrEmpty( token ) && session != null && session.Gesture > 0 ) return;
		CloseHammer( player );
		if ( session != null && !InHammerReach( player, session ) ) return;
		if ( action == "repair" && session != null && !session.CanRepair ) return;
		if ( action == "repair" )
		{
			StartHammerSwing( player, session );
			return;
		}
		// An explicit edit supersedes a repair that has not landed yet.
		_pendingRepairs.Remove( player.SteamId );
		var target = session == null ? Aim( player, HammerReach )?.Target : session.Target;
		if ( target == null || !target.IsValid() ) return;
		// Recheck on the server even for direct commands and menus opened before the last hit.
		var native = EditableNative( player, target );
		if ( native == null ) return;
		if ( DamageLocked( native ) )
		{
			Reply( player, T( player, "Wait five minutes after damage to upgrade or remove this piece." ) );
			return;
		}
		if ( CallPlugin( "TriangleBuilding", "hammer-" + action, player.SteamId, payment, target.Id.ToString() ) == "1" ) return;
		if ( action == "remove" )
		{
			if ( RemovalAllowedUntil( native, player.SteamId ) == 0 ) return;
			PlayStructureBreak( native );
			Demolish( native.GameObject );
			SaveWorldSoon();
		}
		else if ( action == "upgrade" || action == "upgrade-metal" ) UpgradeNative( player, native, payment, action == "upgrade-metal" );
	}

	void StartHammerSwing( RustPlayer player, BuildingHammerMenu menu )
	{
		string id = player.SteamId;
		if ( _hammerSwings.TryGetValue( id, out var ready ) && !ready ) return;
		_hammerSwings[id] = HammerSwingSeconds;
		var equippedAt = player.Inventory.SinceActiveSlotChanged;
		int swing = ++_nextRepair;
		_pendingRepairs[id] = swing;
		After( HammerImpactSeconds, () =>
		{
			if ( !_pendingRepairs.TryGetValue( id, out var current ) || current != swing ) return;
			_pendingRepairs.Remove( id );
			if ( !player.IsValid() || player.Inventory == null || !player.Inventory.SinceActiveSlotChanged.Equals( equippedAt ) ) return;
			HammerImpact( player, menu );
		} );
	}

	void HammerImpact( RustPlayer player, BuildingHammerMenu menu )
	{
		if ( !player.IsValid() || !Holds( player, HammerId ) ) return;
		if ( menu != null )
		{
			if ( !InHammerReach( player, menu, RepairReach() ) ) return;
			PlaySound( "plugin_hammer", menu.Point, 12f );
			RepairTarget( player, menu.Target );
			return;
		}
		var struck = Aim( player, RepairReach() );
		if ( struck?.Target == null || !struck.Target.IsValid() ) return;
		PlaySound( "plugin_hammer", struck.Point, 12f );
		RepairTarget( player, struck.Target );
	}

	void RepairTarget( RustPlayer player, GameObject target )
	{
		var piece = target.Components.GetInAncestorsOrSelf<StructurePiece>();
		if ( piece != null && SecondsSinceDamage( piece ) < 5 ) return;
		if ( CallPlugin( "TriangleBuilding", "hammer-repair", player.SteamId, "auto", target.Id.ToString() ) == "1" ) return;
		var native = EditableNative( player, target );
		if ( native != null ) RepairNative( player, native );
		else RepairObject( player, target );
	}

	bool CanEditBuilding( RustPlayer player, string owner ) => player != null && !string.IsNullOrEmpty( owner )
		&& (owner == player.SteamId || (_config.ShareBuildingWithTeam && ServerConfig.TeamsOn && TeamOf( owner ).Contains( player.SteamId )));

	StructurePiece EditableNative( RustPlayer player, GameObject target )
	{
		var native = target?.Components.GetInAncestorsOrSelf<StructurePiece>();
		return native?.Definition != null && !Rooms.Apart( player.GameObject, native.GameObject ) && CanEditBuilding( player, OwnerOf( native.GameObject ) ) ? native : null;
	}

	bool DamageLocked( StructurePiece piece ) =>
		piece.HurtAt > 0 && SecondsSinceDamage( piece ) < DamageLockSeconds;

	long RemovalAllowedUntil( StructurePiece piece, string steamId ) =>
		piece != null && piece.PlacedBy == steamId && !DamageLocked( piece ) ? RemovalDeadline( piece.PlacedAt ) : 0;

	bool IsTwig( StructurePiece piece ) => piece != null && _twigs.ContainsKey( piece.Variant );

	ItemDefinition NativeUpgrade( StructurePiece native, bool toMetal = false )
	{
		var current = native?.Definition;
		if ( current == null || current.StructureMaterial != StructureMaterial.Wood || DamageLocked( native ) ) return null;
		// Never turn an unknown variant (for example an unloaded triangle) into a square.
		if ( !_twigs.TryGetValue( native.Variant, out var wood ) )
		{
			if ( native.Variant != 0 ) return null;
			wood = current.Title;
			toMetal = true;
		}
		if ( !wood.StartsWith( "Wood " ) ) return null;
		var next = ItemDatabase.Find( toMetal ? "Metal " + wood.Substring( 5 ) : wood );
		return next != null && next.StructureType == native.Type && next.PlaceModel != null ? next : null;
	}

	void UpgradeNative( RustPlayer player, StructurePiece native, string payment, bool toMetal )
	{
		var next = NativeUpgrade( native, toMetal );
		if ( next == null || native.Master == null ) return;
		string ledger = UpgradePayment( player, next.Title, payment, "upgrade-pay" );
		if ( string.IsNullOrEmpty( ledger ) ) return;

		// The game updates the building in place, preserving attachments, ownership and health fraction.
		bool changed = false;
		try
		{
			changed = UpgradeBuilding( native.GameObject, next.Title );
		}
		finally
		{
			if ( !changed ) Refund( player, ledger );
		}
		if ( !changed ) return;
		SaveWorldSoon();
		PlaySound( next.StructureMaterial == StructureMaterial.Metal ? "plugin_metal_sheet" : "plugin_wood_hit", native.WorldPosition, 12f );
		foreach ( var line in ledger.Split( '\n' ) )
		{
			var fields = line.Split( '|' );
			if ( fields.Length == 2 ) Notify( player, new PluginNotice { Style = "gain", Icon = fields[0], Text = $"−{fields[1]} {T( player, fields[0] )}", Seconds = 2.5f } );
		}
	}

	void Refund( RustPlayer player, string ledger )
	{
		foreach ( var line in ledger.Split( '\n' ) )
		{
			var fields = line.Split( '|' );
			if ( fields.Length == 2 && int.TryParse( fields[1], out var amount ) ) Give( player, fields[0], amount );
		}
	}

	void OpenHammer( RustPlayer player, int gesture )
	{
		_pendingRepairs.Remove( player.SteamId );
		CloseHammer( player );
		var aim = Aim( player, HammerReach );
		if ( aim?.Target == null ) return;
		string targetId = aim.Target.Id.ToString();
		string status = CallPlugin( "TriangleBuilding", "hammer-status", player.SteamId, "auto", targetId );
		var native = status == null ? EditableNative( player, aim.Target ) : null;
		var repairable = status == null && native == null ? RepairableObject( player, aim.Target ) : null;
		if ( native != null )
		{
			string grade = IsTwig( native ) ? "Twig" : native.Definition.StructureMaterial == StructureMaterial.Metal ? "Metal" : "Timber";
			status = $"{grade}|{T( player, "{0}/{1} HP", Math.Ceiling( native.Health ), Math.Ceiling( native.Definition.MaxHealth ) )}";
		}
		if ( repairable != null ) status = $"{aim.Target.Name}|{Math.Ceiling( repairable.HealthFraction * 100f )}%";
		if ( status == null ) return;
		var fields = status.Split( '|' );
		if ( fields.Length != 2 ) return;
		var piece = EditableNative( player, aim.Target );
		bool locked = piece != null && DamageLocked( piece );
		long removalDeadline = RemovalAllowedUntil( piece, player.SteamId );
		long.TryParse( CallPlugin( "TriangleBuilding", "hammer-rotation-deadline", player.SteamId, "auto", targetId ), out var rotationDeadline );
		var gradeLabel = T( player, fields[0] );
		var menu = new PluginMenu { Title = T( player, "Hammer" ), Icon = "handyman", Text = $"{gradeLabel} · {fields[1]}" };
		var wheel = new PluginHudBlock { Css = "display: none", Text = $"hammer|{++_hammerRevision}|{gradeLabel}|{fields[1]}|{gesture}", Rows = new List<string>() };
		string repairItem = fields[0] == "Twig" ? "Wood" : fields[0] == "Metal" ? "Low Quality Metal" : "Wood Planks";
		string repair = null;
		if ( aim.Meters <= RepairReach() && (native != null || piece == null || SecondsSinceDamage( piece ) >= 5) )
			repair = native != null ? NativeRepairQuote( native, player )
				: repairable != null ? ObjectRepairQuote( player, repairable ) : CallPlugin( "TriangleBuilding", "hammer-repair-quote", player.SteamId, "auto", targetId );
		_hammerMenus[player.SteamId] = new BuildingHammerMenu
		{
			Target = aim.Target, Point = aim.Point, Gesture = gesture, RemovalDeadline = Math.Max( removalDeadline, rotationDeadline ),
			CanRepair = repair?.EndsWith( "|1" ) == true
		};
		if ( repair != null ) AddHammerOption( menu, wheel, T( player, "Repair" ), "repair", repair, repairItem );

		var nativeUpgrade = NativeUpgrade( native );
		string targetTier = native == null ? CallPlugin( "TriangleBuilding", "hammer-next-tier", player.SteamId, "auto", targetId )
			: nativeUpgrade == null ? null : IsTwig( native ) ? "Timber" : "Metal";
		if ( !locked && targetTier != null )
			AddUpgradeOptions( player, menu, wheel, targetId, nativeUpgrade, targetTier, false );
		if ( !locked && targetTier == "Timber" )
		{
			var metal = NativeUpgrade( native, true );
			if ( native == null || metal != null ) AddUpgradeOptions( player, menu, wheel, targetId, metal, "Metal", true );
		}
		if ( !locked && rotationDeadline > 0 )
		{
			var angle = CallPlugin( "TriangleBuilding", "hammer-rotation-angle", player.SteamId, "auto", targetId );
			AddHammerOption( menu, wheel, T( player, angle == "120" ? "Rotate 120°" : "Rotate 90°" ), "rotate", " |1", "" );
		}
		if ( removalDeadline > 0 )
			AddHammerOption( menu, wheel, T( player, "Remove" ), "remove", T( player, "Recently placed piece" ) + "|1", "" );
		if ( wheel.Rows.Count == 0 )
		{
			if ( locked ) Reply( player, T( player, "Wait five minutes after damage to upgrade or remove this piece." ) );
			CloseHammer( player );
			return;
		}

		if ( gesture > 0 && _config.UseRadialAddon )
		{
			CloseMenu( player );
			SetHud( player, "hammer", wheel );
		}
		else ShowMenu( player, menu );
	}

	void AddUpgradeOptions( RustPlayer player, PluginMenu menu, PluginHudBlock wheel, string targetId, ItemDefinition native, string tier, bool skipWood )
	{
		bool metal = tier == "Metal";
		string label = T( player, "Upgrade to {0}", T( player, tier ) );
		string action = skipWood ? "upgrade-metal" : "upgrade";
		string method = skipWood ? "hammer-metal-quote" : "hammer-quote";
		var processed = native == null ? CallPlugin( "TriangleBuilding", method, player.SteamId, "recipe", targetId )
			: UpgradePayment( player, native.Title, "recipe", "upgrade-menu" );
		if ( processed != null ) AddHammerOption( menu, wheel, label, action + " recipe", processed, metal ? "Low Quality Metal" : "Wood Planks" );
	}

	string NativeRepairMaterial( StructurePiece native ) =>
		IsTwig( native ) ? "Wood" : native.Definition.StructureMaterial == StructureMaterial.Metal ? "Low Quality Metal" : "Wood Planks";

	int NativeRepairAmount( StructurePiece native, string material )
	{
		if ( IsTwig( native ) ) return 4;
		var definition = native.Definition;
		if ( definition.RepairAmount < 1 || definition.RepairItem == null ) return 0;
		if ( definition.RepairItem.Title == material ) return definition.RepairAmount;
		foreach ( var recipe in ItemDatabase.Blueprints )
		{
			if ( recipe.Result?.Title != material || recipe.ResultAmount < 1 || recipe.Ingredients.Count != 1 ) continue;
			var ingredient = recipe.Ingredients[0];
			if ( ingredient.Item != definition.RepairItem || ingredient.Amount < 1 ) continue;
			return (int)Math.Ceiling( definition.RepairAmount * (double)recipe.ResultAmount / ingredient.Amount );
		}
		return 0;
	}

	long SecondsSinceDamage( StructurePiece native ) => DateTimeOffset.UtcNow.ToUnixTimeSeconds() - native.HurtAt;

	string NativeRepairQuote( StructurePiece native, RustPlayer player )
	{
		if ( !native.NeedsRepair ) return null;
		if ( SecondsSinceDamage( native ) < 5 ) return T( player, "Wait after taking damage" ) + "|0";
		string material = NativeRepairMaterial( native );
		int fullCost = NativeRepairAmount( native, material );
		if ( fullCost < 1 ) return T( player, "Repair unavailable" ) + "|0";
		int cost = NativeRepairCost( native, fullCost );
		if ( cost < 1 ) return T( player, "Repair unavailable" ) + "|0";
		return $"{cost} {T( player, material )}|{(CountItem( player, material ) >= cost ? 1 : 0)}";
	}

	float RepairCap( float maximum ) => Math.Max( Math.Clamp( _config.MinimumRepairHp, 1, 100 ), maximum * Math.Clamp( _config.RepairPercentPerHit, 1, 99 ) / 100f );

	int RepairCost( float health, float maximum, int fullCost ) =>
		BuildingRules.RepairUnits( maximum, Math.Max( health, maximum - RepairCap( maximum ) ), fullCost, int.MaxValue, int.MaxValue );

	int NativeRepairCost( StructurePiece native, int fullCost ) => RepairCost( native.Health, native.Definition.MaxHealth, fullCost );

	void RepairNative( RustPlayer player, StructurePiece native )
	{
		if ( !native.NeedsRepair || SecondsSinceDamage( native ) < 5 ) return;
		string material = NativeRepairMaterial( native );
		int fullCost = NativeRepairAmount( native, material );
		if ( fullCost < 1 ) return;
		int cost = NativeRepairCost( native, fullCost );
		if ( cost < 1 || CountItem( player, material ) < cost || !TakeItem( player, material, cost ) ) return;
		float maximum = native.Definition.MaxHealth;
		float healed = BuildingRules.RepairHeal( maximum, native.Health, fullCost, cost );
		native.Health = Math.Min( maximum, native.Health + Math.Min( healed, RepairCap( maximum ) ) );
		SaveWorldSoon();
		PlayRepairSound( native.Definition.StructureMaterial == StructureMaterial.Metal, native.WorldPosition );
		Notify( player, new PluginNotice { Style = "gain", Icon = material, Text = $"−{cost} {T( player, material )}", Seconds = 2.5f } );
	}

	void AddHammerOption( PluginMenu menu, PluginHudBlock wheel, string label, string action, string quote, string item )
	{
		var fields = quote.Split( '|' );
		if ( fields.Length != 2 ) return;
		string command = "/buildinghammer " + action;
		bool enabled = fields[1] == "1";
		var button = new PluginMenuButton { Label = label, Note = fields[0], Item = item, Disabled = !enabled, Command = command };
		string row = $"{wheel.Rows.Count + 1}|{label}|{fields[0]}|{action}|{fields[1]}|{item}";
		int firstDisabled = enabled ? menu.Buttons.FindIndex( candidate => candidate.Disabled ) : -1;
		if ( firstDisabled < 0 )
		{
			menu.Buttons.Add( button );
			wheel.Rows.Add( row );
		}
		else
		{
			menu.Buttons.Insert( firstDisabled, button );
			wheel.Rows.Insert( firstDisabled, row );
		}
	}

	IRepairable RepairableObject( RustPlayer player, GameObject target )
	{
		if ( Rooms.Apart( player.GameObject, target ) || player.DrivingVehicle.IsValid() ) return null;
		var repairable = target.Components.GetInAncestorsOrSelf<IRepairable>();
		return repairable is DeployableObject || repairable is Vehicle ? repairable : null;
	}

	int ObjectRepairUnits( IRepairable target )
	{
		if ( target is DeployableObject prop && prop.Definition != null )
			return RepairCost( prop.Health, prop.Definition.MaxHealth, prop.Definition.RepairAmount );
		if ( target is Vehicle car && car.Definition != null )
			return VehicleRepairUnits( car.Health, car.MaxHealth, car.Definition.RepairAmount );
		return 0;
	}

	// Vehicle health is read-only. Only quote whole units that fit under the per-hit cap.
	int VehicleRepairUnits( float health, float maximum, int fullCost )
	{
		if ( fullCost < 1 || health >= maximum ) return 0;
		int units = RepairCost( health, maximum, fullCost );
		if ( units > 0 && BuildingRules.RepairHeal( maximum, health, fullCost, units ) > RepairCap( maximum ) )
			units--;
		return units;
	}

	string ObjectRepairQuote( RustPlayer player, IRepairable target )
	{
		if ( !target.NeedsRepair ) return null;
		var material = target.RepairCost.Item1;
		int cost = ObjectRepairUnits( target );
		return material == null || cost < 1 ? T( player, "Repair unavailable" ) + "|0"
			: $"{cost} {T( player, material.Title )}|{(player.Inventory.Count( material.ItemId ) >= cost ? 1 : 0)}";
	}

	void RepairObject( RustPlayer player, GameObject target )
	{
		var repairable = RepairableObject( player, target );
		if ( repairable == null || !repairable.NeedsRepair ) return;
		var material = repairable.RepairCost.Item1;
		int units = ObjectRepairUnits( repairable );
		if ( material == null || units < 1 || player.Inventory.Count( material.ItemId ) < units ) return;
		float previous = repairable is DeployableObject prop ? prop.Health : ((Vehicle)repairable).Health;
		repairable.Repair( player.Inventory, units );
		if ( repairable is DeployableObject deployable )
		{
			if ( deployable.Health <= previous ) return;
			deployable.Health = Math.Min( deployable.Health, previous + RepairCap( deployable.Definition.MaxHealth ) );
		}
		else if ( repairable is Vehicle vehicle && vehicle.Health <= previous ) return;
		SaveWorldSoon();
		PlayRepairSound( material.Title.Contains( "Metal", StringComparison.OrdinalIgnoreCase ), target.WorldPosition );
	}

	void PlayRepairSound( bool metal, Vector3 position ) =>
		After( 0.12f, () => PlaySound( metal ? "plugin_metal_hit" : "plugin_wood_hit", position, 12f ) );

	public override void OnBuildingDestroyed( GameObject target, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		var native = target?.Components.GetInAncestorsOrSelf<StructurePiece>();
		if ( native != null ) PlayStructureBreak( native );
	}

	void PlayStructureBreak( StructurePiece piece ) => PlaySound( piece.Definition.StructureMaterial == StructureMaterial.Metal
		? "plugin_metal_sheet" : "plugin_wood_break", piece.WorldPosition, 12f );

	void LoadPlan()
	{
		_lastPlanPieces = LoadDataFile<Dictionary<string, int>>( PlanSelectionsFile ) ?? new Dictionary<string, int>();
		AddCommand( "buildingplan", OpenPlan, "Open the construction selector", false, "[radial|list]" );
		AddCommand( "buildingplanhold", OpenPlanHold, "Open the plan while holding its bind", false, "<gesture>" );
		AddCommand( "buildingplanpick", PickPlanPiece, "Select a construction piece", false, "<piece>" );
		AddCommand( "buildingplancancel", CancelPlan, "Cancel construction placement" );
		AddCommand( "buildingplanclose", ClosePlan, "Close the construction selector" );
	}

	void ResumePlanOnEquip( RustPlayer player )
	{
		if ( !Holds( player, PlanId ) )
		{
			CancelPlacement( player );
			_planEquips.Remove( player.SteamId );
			return;
		}

		var equippedAt = player.Inventory.SinceActiveSlotChanged;
		if ( _planEquips.TryGetValue( player.SteamId, out var previous ) && previous.Equals( equippedAt ) ) return;
		if ( !Ready() ) return;

		// Restore once per equip so cancelling the preview keeps it closed until the next equip.
		_planEquips[player.SteamId] = equippedAt;
		if ( string.IsNullOrEmpty( player.PlacingTool ) && _lastPlanPieces.TryGetValue( player.SteamId, out var number ) )
			SelectPlanPiece( player, number );
	}

	public override void OnPlayerConnected( RustPlayer player )
	{
		// Only the matching addon should consume the game's primary Hammer action.
		SendToClient( player, "hammer", "repair" );
		if ( _config.BlockStructureCrafting && Ready() ) SetHud( player, "crafting", new PluginHudBlock { Text = "1", Css = "display: none" } );
		if ( _config.HideInteractionRepair ) SetHud( player, "hide-interaction-repair", new PluginHudBlock { Text = "1", Css = "display: none" } );
		int slot = Math.Clamp( _config.BindSlot, 0, 4 );
		if ( _config.UseRadialAddon ) SetHud( player, "bind", new PluginHudBlock { Text = slot.ToString(), Css = "display: none" } );
		SetButton( player, "buildingplan", T( player, "Construction" ), "/buildingplan list", _config.UseRadialAddon ? 0 : slot );
	}

	void OpenPlan( ChatCommand command )
	{
		if ( Holds( command.Player, HammerId ) ) OpenHammer( command.Player, 0 );
		else ShowPlan( command.Player, false, 0 );
	}

	void OpenPlanHold( ChatCommand command )
	{
		if ( _config.UseRadialAddon && int.TryParse( command.Arg( 0 ), out var gesture ) && gesture > 0 ) ShowPlan( command.Player, true, gesture );
	}

	void CancelPlan( ChatCommand command )
	{
		if ( command.Player != null ) CancelPlacement( command.Player );
	}

	void ClosePlan( ChatCommand command ) { if ( command.Player != null ) RemoveHud( command.Player, "plan" ); }

	void ShowPlan( RustPlayer player, bool radial, int gesture )
	{
		if ( !Holds( player, PlanId ) || !Ready() ) return;
		var options = new List<BuildingPlanOption>();
		bool noPillars = CallPlugin( "NoPillars", "wall-support" ) == "1";
		for ( int i = 0; i < _parts.Count; i++ )
		{
			if ( noPillars && _parts[i] == "Pillar" ) continue;
			var recipe = KnownRecipe( player, "Wood " + _parts[i] );
			if ( recipe == null ) continue;
			var price = TwigQuote( recipe );
			options.Add( new BuildingPlanOption
			{
				Number = i + 1, Label = T( player, _labels[i] ), Item = recipe.Result.Title,
				Note = price == null ? T( player, "Payment unavailable" ) : PriceLabel( player, price ),
				Enabled = price != null && CanPay( player, price )
			} );
		}
		var triangles = CallPlugin( "TriangleBuilding", "offers", player.SteamId, "auto", "wood" );
		if ( !string.IsNullOrEmpty( triangles ) )
			foreach ( var row in triangles.Split( '\n' ) )
			{
				var fields = row.Split( '|' );
				if ( fields.Length != 5 || !int.TryParse( fields[0], out var kind ) || kind < 1 || kind > 2 ) continue;
				options.Add( new BuildingPlanOption { Number = _parts.Count * 2 + kind, Label = fields[1], Item = fields[2], Note = fields[3], Enabled = fields[4] == "1" } );
			}

		BuildingPlanOption remembered = null;
		if ( _lastPlanPieces.TryGetValue( player.SteamId, out var last ) )
		{
			remembered = options.Find( option => option.Number == last );
			if ( remembered?.Enabled == true && string.IsNullOrEmpty( player.PlacingTool ) ) SelectPlanPiece( player, remembered.Number );
		}
		if ( radial )
		{
			CloseMenu( player );
			var block = new PluginHudBlock
			{
				Css = "display: none", Text = $"plan|{++_planRevision}|wood|auto,0|twig|{gesture}|{remembered?.Number ?? 0}", Rows = new List<string>()
			};
			foreach ( var option in options )
				block.Rows.Add( $"{option.Number}|{option.Label}|{option.Note}|auto|{(option.Enabled ? 1 : 0)}|{option.Item}" );
			SetHud( player, "plan", block );
			return;
		}
		RemoveHud( player, "plan" );
		var menu = new PluginMenu
		{
			Title = T( player, "Construction" ), Icon = "construction", Grid = true,
			Text = T( player, options.Count == 0 ? "No learned blueprints for this material." : "Choose a piece to build." ),
			Footer = T( player, "Left click to place. Esc to cancel." )
		};
		foreach ( var option in options )
			menu.Buttons.Add( new PluginMenuButton
			{
				Label = option.Label, Item = option.Item, Note = option.Note, Disabled = !option.Enabled,
				Selected = option == remembered, Command = $"/buildingplanpick {option.Number}"
			} );
		ShowMenu( player, menu );
	}

	void PickPlanPiece( ChatCommand command )
	{
		var player = command.Player;
		if ( player != null ) RemoveHud( player, "plan" );
		if ( !Holds( player, PlanId ) || !Ready() || !int.TryParse( command.Arg( 0 ), out var number ) || !SelectPlanPiece( player, number ) ) return;
		if ( _lastPlanPieces.TryGetValue( player.SteamId, out var previous ) && previous == number ) return;
		_lastPlanPieces[player.SteamId] = number;
		SaveDataFile( PlanSelectionsFile, _lastPlanPieces );
	}

	bool SelectPlanPiece( RustPlayer player, int number )
	{
		if ( number >= 1 && number <= _parts.Count )
		{
			string part = _parts[number - 1];
			if ( part == "Pillar" && CallPlugin( "NoPillars", "wall-support" ) == "1" ) return false;
			string title = "Wood " + part;
			if ( !TrianglesAvailable() ) return StartSquare( player, title );
			return CallPlugin( "TriangleBuilding", "select-piece", player.SteamId, title, "auto" ) == "1";
		}
		int triangle = number - _parts.Count * 2;
		return TrianglesAvailable() && triangle >= 1 && triangle <= 2
			&& CallPlugin( "TriangleBuilding", "select-triangle", player.SteamId, triangle.ToString(), "auto" ) == "1";
	}

	string TwigId( string title ) => "buildingtools_twig_" + title.Replace( " ", "_" ).ToLowerInvariant();

	void RegisterTwigs()
	{
		foreach ( var part in _parts )
		{
			string title = "Wood " + part;
			if ( ItemDatabase.Find( title )?.PlaceModel == null ) continue;
			string id = TwigId( title );
			var twig = new PluginItem { Id = id, Base = title, Title = title + " · Twig", Tint = "#937654" };
			twig.Stats["MaxHealth"] = Math.Clamp( _config.TwigHealth, 1, 100 );
			DefineItem( twig );
			if ( IsItem( ItemVariants.Find( id ), id ) ) _twigs[ItemVariants.IdOf( id )] = title;
		}
	}

	bool StartSquare( RustPlayer player, string title )
	{
		if ( !Holds( player, PlanId ) ) return false;
		var recipe = KnownRecipe( player, title );
		var price = TwigQuote( recipe );
		if ( price == null || !CanPay( player, price ) || ItemVariants.Find( TwigId( title ) ) == null ) return false;
		var item = recipe.Result;
		bool foundation = item.StructureType == StructureType.Foundation;
		bool ceiling = item.StructureType == StructureType.Ceiling;
		bool edge = title == "Wood Wall" || title == "Wood Doorway" || title == "Wood Window";
		CloseMenu( player );
		_placing[player.SteamId] = title;
		StartPlacing( player, new PluginPlacing
		{
			Model = item.PlaceModel.Name, Label = T( player, title.Substring( 5 ) ) + " · " + T( player, "Twig" ),
			Piece = edge ? "edge" : item.StructureType == StructureType.Pillar ? "corner" : "center",
			Reach = 8f, Grid = 5f, Sunk = foundation || ceiling ? 4f : 0f, Over = ceiling, Upright = true
		} );
		return true;
	}

	void CancelPlacement( RustPlayer player )
	{
		if ( _placing.Remove( player.SteamId ) ) StopPlacing( player );
	}

	public override void OnPlacingKey( RustPlayer player, string key )
	{
		if ( key == "menu" || key == "undo" || (key == "remove" && !_config.UseRadialAddon) ) CancelPlacement( player );
	}

	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		_pendingRepairs.Remove( player.SteamId );
		CancelPlacement( player );
	}

	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( item == null || !_twigs.ContainsKey( item.VariantId ) ) return null;
		return _builder == player && IsItem( item, _buildingItem ) ? (bool?)null : false;
	}

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		if ( !_placing.TryGetValue( player.SteamId, out var title ) || !Holds( player, PlanId ) || _builder != null ) return;
		if ( title == "Wood Pillar" && CallPlugin( "NoPillars", "wall-support" ) == "1" ) return;
		foreach ( var block in player.PluginBlocks )
			if ( block.StartsWith( "BuildingTools.plan\t" ) ) return;

		// Recompute the snap from the player's eyes. The client supplies only the click.
		var spot = AimBuilding( player, title );
		if ( spot?.Valid != true ) return;
		if ( spot.Building == null ? title != "Wood Foundation"
			: !spot.Building.IsValid() || Rooms.Apart( player.GameObject, spot.Building ) || !CanEditBuilding( player, OwnerOf( spot.Building ) ) ) return;
		var price = TwigQuote( KnownRecipe( player, title ) );
		if ( price == null || !CanPay( player, price ) || !PayQuote( player, price ) ) return;

		GameObject placed = null;
		_builder = player;
		_buildingItem = TwigId( title );
		try
		{
			placed = PlaceBuilding( player, _buildingItem, spot.Position, spot.Yaw, spot.Building );
		}
		finally
		{
			_builder = null;
			_buildingItem = null;
			if ( !placed.IsValid() ) Refund( player, Ledger( price ) );
		}
		if ( !placed.IsValid() ) return;
		SaveWorldSoon();
		PlaySound( "plugin_wood_hit", placed.WorldPosition, 12f );
	}

	string PlanCall( string method, string[] args )
	{
		if ( method == "radial-enabled" ) return _config.UseRadialAddon ? "1" : null;
		if ( args.Length < 2 || args.Length > 3 ) return null;
		var player = FindPlayer( args[0] );
		if ( player == null || player.IsDead || player.Crafting == null || Playing( player ) != "" ) return null;
		string payment = args.Length == 3 ? args[2] : "auto";
		if ( payment != "auto" && payment != "recipe" ) return null;
		if ( method == "upgrade-quote" || method == "upgrade-pay" || method == "upgrade-menu" ) return UpgradePayment( player, args[1], payment, method );
		if ( !Holds( player, PlanId ) ) return null;
		if ( method == "triangle-twig-quote" && int.TryParse( args[1], out var planks ) && planks > 0 ) return TwigQuote( planks ).Cost["Wood"].ToString();
		if ( method != "placement-available" && method != "placement-pay" ) return null;
		var recipe = KnownRecipe( player, args[1] );
		if ( recipe?.Result.StructureMaterial != StructureMaterial.Wood ) return null;
		var price = TwigQuote( recipe );
		if ( price == null || !CanPay( player, price ) ) return null;
		return method == "placement-available" ? "1" : PayQuote( player, price ) ? Ledger( price ) : null;
	}

	string UpgradePayment( RustPlayer player, string title, string payment, string method )
	{
		if ( payment != "auto" && payment != "recipe" ) return null;
		var price = MaterialQuote( KnownRecipe( player, title ) );
		if ( price == null ) return null;
		if ( method == "upgrade-menu" ) return $"{PriceLabel( player, price )}|{(CanPay( player, price ) ? 1 : 0)}";
		return method == "upgrade-pay" && !PayQuote( player, price ) ? null : Ledger( price );
	}

	BuildingMaterialQuote TwigQuote( BlueprintDefinition recipe )
	{
		var wood = MaterialQuote( recipe );
		return wood != null && wood.Cost.TryGetValue( "Wood Planks", out var planks ) ? TwigQuote( planks ) : null;
	}

	BuildingMaterialQuote TwigQuote( int planks )
	{
		double equivalent = planks * WoodPerPlank();
		int percent = Math.Clamp( _config.TwigWoodPercent, 1, 99 );
		var price = new BuildingMaterialQuote();
		price.Cost["Wood"] = Math.Max( 1, Math.Min( (int)Math.Ceiling( equivalent * percent / 100d ), (int)Math.Ceiling( equivalent ) - 1 ) );
		return price;
	}

	BlueprintDefinition KnownRecipe( RustPlayer player, string item )
	{
		if ( player?.Crafting == null ) return null;
		foreach ( var recipe in ItemDatabase.Blueprints )
		{
			if ( recipe.Result?.VariantId == 0 && recipe.Result.Title == item && player.Crafting.IsKnown( recipe ) )
				return recipe;
		}
		return null;
	}

	string Ledger( BuildingMaterialQuote quote )
	{
		var lines = new List<string>();
		foreach ( var part in quote.Cost ) lines.Add( $"{part.Key}|{part.Value}" );
		return string.Join( "\n", lines );
	}

	double WoodPerPlank()
	{
		foreach ( var recipe in ItemDatabase.Blueprints )
		{
			if ( recipe.Result?.Title != "Wood Planks" || recipe.ResultAmount < 1 ) continue;
			if ( recipe.Ingredients.Count != 1 ) continue;
			var ingredient = recipe.Ingredients[0];
			if ( ingredient.Item?.Title == "Wood" && ingredient.Amount > 0 )
				return (double)ingredient.Amount / recipe.ResultAmount;
		}
		return 10d;
	}

	BuildingMaterialQuote MaterialQuote( BlueprintDefinition recipe )
	{
		if ( recipe?.Result == null || recipe.ResultAmount < 1 || recipe.Ingredients.Count == 0 ) return null;
		var grade = recipe.Result.StructureMaterial;
		if ( grade != StructureMaterial.Wood && grade != StructureMaterial.Metal ) return null;
		bool metal = grade == StructureMaterial.Metal;
		string material = metal ? "Low Quality Metal" : "Wood Planks";
		int rate = Math.Clamp( metal ? _config.MetalRecipePercent : _config.WoodRecipePercent, 1, 1000 );
		int units = 0;
		foreach ( var ingredient in recipe.Ingredients )
		{
			if ( ingredient.Item?.Title != material || ingredient.Amount < 1 ) return null;
			units += ingredient.Amount;
		}
		var quote = new BuildingMaterialQuote();
		quote.Cost[material] = (int)Math.Ceiling( units * (double)rate / (100d * recipe.ResultAmount) );
		return quote;
	}

	string PriceLabel( RustPlayer player, BuildingMaterialQuote quote )
	{
		var amounts = new List<string>();
		foreach ( var part in quote.Cost ) amounts.Add( $"{part.Value} {T( player, part.Key )}" );
		return string.Join( " + ", amounts );
	}

	bool CanPay( RustPlayer player, BuildingMaterialQuote quote )
	{
		foreach ( var part in quote.Cost )
			if ( CountItem( player, part.Key ) < part.Value ) return false;
		return true;
	}

	bool PayQuote( RustPlayer player, BuildingMaterialQuote quote )
	{
		var paid = new Dictionary<string, int>();
		foreach ( var part in quote.Cost )
		{
			if ( !TakeItem( player, part.Key, part.Value ) )
			{
				foreach ( var debit in paid ) Give( player, debit.Key, debit.Value );
				return false;
			}
			paid[part.Key] = part.Value;
		}
		return true;
	}
}
