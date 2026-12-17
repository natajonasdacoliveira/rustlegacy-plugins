// BuildingTools. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System;
using System.Collections.Generic;
using RustLegacy;
using Sandbox;

public class BuildingToolsConfig
{
	public int TwigWoodPercent { get; set; } = 25;
	public int TwigHealth { get; set; } = 25;
	public bool BlockStructureCrafting { get; set; } = true;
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
	const float HammerReach = 5f;
	const float UnitsPerMeter = 39.3701f;
	const int RemovalSeconds = 300;
	readonly Dictionary<string, BuildingHammerMenu> _hammerMenus = new Dictionary<string, BuildingHammerMenu>();
	BuildingToolsConfig _config;
	int _hammerRevision;

	public override string Description => "Building tools for twig placement, repair and upgrades.";

	public override void OnLoaded()
	{
		AddTranslations( "pt", new Dictionary<string, string>
		{
			["Building tools for twig placement, repair and upgrades."] = "Ferramentas para construir em gravetos, reparar e melhorar.",
			["Repair, upgrade or remove a piece"] = "Repara, melhora ou remove uma peça",
			["Hammer"] = "Martelo",
			["Timber"] = "Madeira",
			["Metal"] = "Metal",
			["Twig"] = "Gravetos",
			["Repair"] = "Reparar",
			["Full health"] = "Vida cheia",
			["Wait after taking damage"] = "Aguarde após sofrer dano",
			["Repair unavailable"] = "Reparo indisponível",
			["Upgrade to {0}"] = "Melhorar para {0}",
			["Rotate 90°"] = "Girar 90°",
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
			Icon = "https://files.facepunch.com/rust/item/building.planner_512.png",
			Description = "Equip to build. Hold right mouse or your construction bind."
		} );
		DefineItem( new PluginItem
		{
			Id = HammerId, Base = "Paper", Title = Hammer, Description = "Hold right mouse to repair, upgrade, or remove recently placed pieces.",
			Tint = "#e5cba4",
			Icon = "https://cdn.sbox.game/org/rust/w_hammer/thumb/af935a60b7301211c4138294dcbd4df925b8e5d99f8d43514c6f0387db420869-rgba.png",
			ViewModel = "rust.v_hammer", WorldModel = "rust.w_hammer",
			Sequences = { ["deploy"] = "deploy", ["idle"] = "idle" }
		} );
		DefineRecipe( new PluginRecipe { Result = PlanId, KnownByDefault = true, Ingredients = { ["Wood"] = 10 } } );
		DefineRecipe( new PluginRecipe { Result = HammerId, KnownByDefault = true, Ingredients = { ["Wood"] = 30, ["Stones"] = 10 } } );
		AddCommand( "buildinghammer", HammerCommand, "Repair, upgrade or remove a piece", false, "[menu|repair|upgrade|upgrade-metal|rotate|remove] [auto|recipe]" );
		foreach ( var player in Players ) RemoveHud( player, "hammer" );
		Every( 0.1f, CheckHammerMenus );
	}

	public override void OnUnloaded()
	{
		foreach ( var player in Players )
			if ( _hammerMenus.ContainsKey( player.SteamId ) ) CloseHammer( player );
	}

	public override void OnPlayerDisconnected( RustPlayer player ) => _hammerMenus.Remove( player.SteamId );

	void CheckHammerMenus()
	{
		if ( _hammerMenus.Count == 0 ) return;
		long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		foreach ( var player in Players )
			if ( _hammerMenus.TryGetValue( player.SteamId, out var menu )
				&& (!InHammerReach( player, menu ) || (menu.RemovalDeadline > 0 && now >= menu.RemovalDeadline)) )
				CloseHammer( player );
	}

	long RemovalDeadline( long placedAt )
	{
		long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		return placedAt > 0 && placedAt <= now && now - placedAt < RemovalSeconds ? placedAt + RemovalSeconds : 0;
	}

	bool InHammerReach( RustPlayer player, BuildingHammerMenu menu )
	{
		if ( !Holds( player, HammerId ) || menu.Target == null || !menu.Target.IsValid() ) return false;
		var offset = player.Controller.EyePosition - menu.Point;
		float reach = HammerReach * UnitsPerMeter;
		return offset.LengthSquared <= reach * reach;
	}

	void CloseHammer( RustPlayer player )
	{
		if ( _hammerMenus.TryGetValue( player.SteamId, out var menu ) && menu.Gesture == 0
			&& CallPlugin( "BuildWheel", "radial-enabled" ) != "1" ) CloseMenu( player );
		_hammerMenus.Remove( player.SteamId );
		RemoveHud( player, "hammer" );
	}

	bool Holds( RustPlayer player, string id ) =>
		player != null && !player.IsDead && Playing( player ) == "" && BodyOf( player ) == ""
			&& player.Inventory != null && IsItem( player.Inventory.ActiveStack, id );

	bool Ready() => CallPlugin( "TriangleBuilding", "available" ) == "1";

	bool IsConstruction( ItemDefinition item ) =>
		item != null && (item.StructureType != StructureType.None ||
			CallPlugin( "TriangleBuilding", "is-craft-piece", item.DisplayTitle ) == "1");

	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) =>
		_config.BlockStructureCrafting && Ready() && IsConstruction( item ) ? false : (bool?)null;

	public override bool? CanHoldItem( RustPlayer player, ItemDefinition item ) =>
		_config.BlockStructureCrafting && Ready() && IsConstruction( item ) ? false : (bool?)null;

	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "active" ) return Ready() ? "1" : null;
		if ( method == "blocks-stock" ) return _config.BlockStructureCrafting && Ready() ? "1" : null;
		if ( method == "twig-health" ) return System.Math.Clamp( _config.TwigHealth, 1, 100 ).ToString();
		if ( method == "twig-percent" ) return System.Math.Clamp( _config.TwigWoodPercent, 1, 99 ).ToString();
		if ( method == "holds-plan" && args.Length == 1 ) return Holds( FindPlayer( args[0] ), PlanId ) ? "1" : null;
		if ( method == "removal-deadline" && args.Length == 1 && long.TryParse( args[0], out var placedAt ) )
		{
			long deadline = RemovalDeadline( placedAt );
			return deadline > 0 ? deadline.ToString() : null;
		}
		return null;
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
		var target = session == null ? Aim( player, HammerReach )?.Target : session.Target;
		if ( target == null || !target.IsValid() ) return;
		if ( CallPlugin( "TriangleBuilding", "hammer-" + action, player.SteamId, payment, target.Id.ToString() ) == "1" ) return;

		var native = OwnedNative( player, target );
		if ( native == null ) return;
		if ( action == "remove" )
		{
			if ( native.PlacedBy != player.SteamId || RemovalDeadline( native.PlacedAt ) == 0 ) return;
			native.Demolish( false );
			SaveWorldSoon();
		}
		else if ( action == "upgrade" || action == "upgrade-metal" ) UpgradeNative( player, native, payment );
		else if ( action == "repair" ) RepairNative( player, native );
	}

	StructurePiece OwnedNative( RustPlayer player, GameObject target )
	{
		var native = target?.Components.GetInAncestorsOrSelf<StructurePiece>();
		return native != null && OwnerOf( native.GameObject ) == player.SteamId ? native : null;
	}

	ItemDefinition NativeUpgrade( StructurePiece native )
	{
		var current = native?.Definition;
		if ( current == null || current.StructureMaterial != StructureMaterial.Wood || !current.Title.StartsWith( "Wood " ) ) return null;
		var metal = ItemDatabase.Find( "Metal " + current.Title.Substring( 5 ) );
		return metal != null && metal.StructureType == native.Type && metal.PlaceModel != null ? metal : null;
	}

	void UpgradeNative( RustPlayer player, StructurePiece native, string payment )
	{
		var metal = NativeUpgrade( native );
		if ( metal == null || native.Master == null ) return;
		var master = native.Master;
		string ledger = CallPlugin( "BuildWheel", "upgrade-pay", player.SteamId, metal.Title, payment );
		if ( string.IsNullOrEmpty( ledger ) ) return;

		var replacement = master.Spawn( metal, native.GridX, native.Level, native.GridY, native.Rot );
		bool built = replacement != null && replacement.IsValid;
		if ( built )
		{
			replacement.PlacedBy = native.PlacedBy;
			replacement.PlacedAt = native.PlacedAt;
			master.Net.Remove( native.GameObject.Id );
			native.GameObject.Destroy();
			master.InvalidateIndex();
			SaveWorldSoon();
			PlaySound( "plugin_metal_sheet", replacement.WorldPosition, 12f );
		}

		foreach ( var line in ledger.Split( '\n' ) )
		{
			var fields = line.Split( '|' );
			if ( fields.Length != 2 || !int.TryParse( fields[1], out var amount ) ) continue;
			if ( built ) Notify( player, new PluginNotice { Style = "gain", Icon = fields[0], Text = $"−{amount} {T( player, fields[0] )}", Seconds = 2.5f } );
			else Give( player, fields[0], amount );
		}
	}

	void OpenHammer( RustPlayer player, int gesture )
	{
		CloseHammer( player );
		var aim = Aim( player, HammerReach );
		if ( aim?.Target == null ) return;
		string targetId = aim.Target.Id.ToString();
		string status = CallPlugin( "TriangleBuilding", "hammer-status", player.SteamId, "auto", targetId );
		var native = status == null ? OwnedNative( player, aim.Target ) : null;
		if ( native != null )
		{
			string grade = native.Definition.StructureMaterial == StructureMaterial.Metal ? "Metal" : "Timber";
			status = $"{grade}|{T( player, "{0}/{1} HP", Math.Ceiling( native.Health ), Math.Ceiling( native.Definition.MaxHealth ) )}";
		}
		if ( status == null ) return;
		var fields = status.Split( '|' );
		if ( fields.Length != 2 ) return;
		long removalDeadline = 0;
		if ( native == null )
			long.TryParse( CallPlugin( "TriangleBuilding", "hammer-removal-deadline", player.SteamId, "auto", targetId ), out removalDeadline );
		else if ( native.PlacedBy == player.SteamId ) removalDeadline = RemovalDeadline( native.PlacedAt );
		var gradeLabel = T( player, fields[0] );
		var menu = new PluginMenu { Title = T( player, "Hammer" ), Icon = "handyman", Text = $"{gradeLabel} · {fields[1]}" };
		var wheel = new PluginHudBlock { Css = "display: none", Text = $"hammer|{++_hammerRevision}|{gradeLabel}|{fields[1]}|{gesture}", Rows = new List<string>() };
		string repairItem = fields[0] == "Twig" ? "Wood" : fields[0] == "Metal" ? "Low Quality Metal" : "Wood Planks";
		string repair = native == null ? CallPlugin( "TriangleBuilding", "hammer-repair-quote", player.SteamId, "auto", targetId ) : NativeRepairQuote( native, player );
		_hammerMenus[player.SteamId] = new BuildingHammerMenu
		{
			Target = aim.Target, Point = aim.Point, Gesture = gesture, RemovalDeadline = removalDeadline,
			CanRepair = repair?.EndsWith( "|1" ) == true
		};
		AddHammerOption( menu, wheel, T( player, "Repair" ), "repair", repair ?? T( player, "Full health" ) + "|0", repairItem );

		var nativeUpgrade = NativeUpgrade( native );
		string targetTier = native == null ? CallPlugin( "TriangleBuilding", "hammer-next-tier", player.SteamId, "auto", targetId ) : nativeUpgrade == null ? null : "Metal";
		if ( targetTier != null )
			AddUpgradeOptions( player, menu, wheel, targetId, nativeUpgrade, targetTier, false );
		if ( targetTier == "Timber" )
			AddUpgradeOptions( player, menu, wheel, targetId, null, "Metal", true );
		if ( CallPlugin( "TriangleBuilding", "hammer-rotatable", player.SteamId, "auto", targetId ) == "1" )
			AddHammerOption( menu, wheel, T( player, "Rotate 90°" ), "rotate", " |1", "Wood Ramp" );
		if ( removalDeadline > 0 )
			AddHammerOption( menu, wheel, T( player, "Remove" ), "remove", T( player, "Recently placed piece" ) + "|1", "" );

		if ( gesture > 0 || CallPlugin( "BuildWheel", "radial-enabled" ) == "1" )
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
			: CallPlugin( "BuildWheel", "upgrade-menu", player.SteamId, native.Title, "recipe" );
		if ( processed != null ) AddHammerOption( menu, wheel, label, action + " recipe", processed, metal ? "Low Quality Metal" : "Wood Planks" );
	}

	string NativeRepairMaterial( StructurePiece native ) =>
		native.Definition.StructureMaterial == StructureMaterial.Metal ? "Low Quality Metal" : "Wood Planks";

	int NativeRepairAmount( StructurePiece native, string material )
	{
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
		if ( !native.NeedsRepair ) return T( player, "Full health" ) + "|0";
		if ( SecondsSinceDamage( native ) < 5 ) return T( player, "Wait after taking damage" ) + "|0";
		string material = NativeRepairMaterial( native );
		int fullCost = NativeRepairAmount( native, material );
		if ( fullCost < 1 ) return T( player, "Repair unavailable" ) + "|0";
		int cost = NativeRepairCost( native, fullCost );
		if ( cost < 1 ) return T( player, "Repair unavailable" ) + "|0";
		return $"{cost} {T( player, material )}|{(CountItem( player, material ) >= cost ? 1 : 0)}";
	}

	int NativeRepairCost( StructurePiece native, int fullCost ) =>
		BuildingRules.RepairUnits( native.Definition.MaxHealth, native.Health, fullCost, int.MaxValue, int.MaxValue );

	void RepairNative( RustPlayer player, StructurePiece native )
	{
		if ( !native.NeedsRepair || SecondsSinceDamage( native ) < 5 ) return;
		string material = NativeRepairMaterial( native );
		int fullCost = NativeRepairAmount( native, material );
		if ( fullCost < 1 ) return;
		int cost = NativeRepairCost( native, fullCost );
		if ( cost < 1 || CountItem( player, material ) < cost || !TakeItem( player, material, cost ) ) return;
		float healed = BuildingRules.RepairHeal( native.Definition.MaxHealth, native.Health, fullCost, cost );
		native.Health = Math.Min( native.Definition.MaxHealth, native.Health + healed );
		SaveWorldSoon();
		PlaySound( native.Definition.StructureMaterial == StructureMaterial.Metal ? "plugin_metal_hit" : "plugin_wood_hit", native.WorldPosition, 12f );
		Notify( player, new PluginNotice { Style = "gain", Icon = material, Text = $"−{cost} {T( player, material )}", Seconds = 2.5f } );
	}

	void AddHammerOption( PluginMenu menu, PluginHudBlock wheel, string label, string action, string quote, string item )
	{
		var fields = quote.Split( '|' );
		if ( fields.Length != 2 ) return;
		string command = "/buildinghammer " + action;
		bool enabled = fields[1] == "1";
		menu.Buttons.Add( new PluginMenuButton { Label = label, Note = fields[0], Item = item, Disabled = !enabled, Command = command } );
		wheel.Rows.Add( $"{wheel.Rows.Count + 1}|{label}|{fields[0]}|{action}|{fields[1]}|{item}" );
	}

}
