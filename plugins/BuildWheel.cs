// BuildWheel. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System;
using System.Collections.Generic;
using RustLegacy;
using Sandbox;

public class BuildWheelConfig
{
	public int BindSlot { get; set; } = 2;
	public bool UseRadialAddon { get; set; } = false;
	public bool EnableExchange { get; set; } = true;
	public int WoodRecipePercent { get; set; } = 100;
	public int MetalRecipePercent { get; set; } = 100;
}

public class BuildWheelOffer
{
	public int Number { get; set; }
	public string Label { get; set; }
	public string Item { get; set; }
	public string Note { get; set; }
	public string Mode { get; set; }
	public bool Enabled { get; set; }
}

public class BuildWheelQuote
{
	public Dictionary<string, int> Cost { get; set; } = new Dictionary<string, int>();
}

public class BuildWheelSelection
{
	public ItemDefinition Item { get; set; }
	public string Payment { get; set; }
}

public class BuildWheel : RustPlugin
{
	const string RadialBlockKey = "BuildWheel.radial\t";
	readonly List<string> _parts = new List<string>
	{
		"Foundation", "Wall", "Doorway", "Window", "Pillar", "Ceiling", "Stairs", "Ramp"
	};
	readonly List<string> _labels = new List<string>
	{
		"Foundation", "Wall", "Doorway", "Window", "Pillar", "Ceiling / floor", "Stairs", "Ramp"
	};
	readonly Dictionary<string, BuildWheelSelection> _nativeSelections = new Dictionary<string, BuildWheelSelection>();
	readonly Dictionary<string, string> _paymentChoices = new Dictionary<string, string>();
	BuildWheelConfig _config;
	int _radialRevision;

	public override string Description => "Selects pieces with learned blueprints. /buildwheel";

	public override void OnLoaded()
	{
		AddTranslations( "pt", new Dictionary<string, string>
		{
			["Foundation"] = "Fundação",
			["Wall"] = "Parede",
			["Doorway"] = "Vão de porta",
			["Window"] = "Vão de janela",
			["Pillar"] = "Pilar",
			["Ceiling / floor"] = "Teto / piso",
			["Stairs"] = "Escada",
			["Ramp"] = "Rampa",
			["Twig"] = "Gravetos",
			["Construction"] = "Construção",
			["Timber"] = "Madeira",
			["Metal"] = "Metal",
			["Planks"] = "Tábuas",
			["No learned blueprints for this material."] = "Nenhuma planta aprendida neste material.",
			["Choose a piece to build."] = "Escolha uma peça para construir.",
			["Left click to place. Esc to cancel."] = "Posicione com o clique esquerdo. Cancele com Esc.",
			["Left click to place. Right click to cancel."] = "Posicione com o clique esquerdo. Cancele com o botão direito.",
			["Craft it first"] = "Fabrique a peça primeiro",
			["Payment unavailable"] = "Pagamento indisponível",
			["In inventory · ×{0}"] = "No inventário · ×{0}",
			["Selects pieces with learned blueprints. /buildwheel"] = "Seleciona peças com planta aprendida. /buildwheel",
			["Open the construction selector"] = "Abre a seleção de construção",
			["Open the wheel while the key is held"] = "Abre a roda enquanto o atalho está pressionado",
			["Select a piece to build"] = "Seleciona uma peça para construir",
			["Close the construction wheel"] = "Fecha a roda de construção",
			["Wood"] = "Madeira bruta",
			["Wood Planks"] = "Tábuas de madeira",
			["Low Quality Metal"] = "Metal de baixa qualidade",
		} );
		_config = LoadConfig<BuildWheelConfig>() ?? new BuildWheelConfig();
		AddCommand( "buildwheel", OpenCommand, "Open the construction selector", false, "[radial|list] [wood|metal] [auto|recipe]" );
		AddCommand( "buildwheelhold", OpenHold, "Open the wheel while the key is held", false, "<sessão> [wood|metal] [auto|recipe]" );
		AddCommand( "buildwheelpick", SelectPiece, "Select a piece to build", false, "<número> [auto|recipe]" );
		AddCommand( "buildwheelclose", CloseRadialCommand, "Close the construction wheel" );
		foreach ( var player in Players ) OnPlayerConnected( player );
		Puts( "BuildWheel carregado. Use /buildwheel." );
	}

	public override void OnPlayerConnected( RustPlayer player )
	{
		int slot = Math.Clamp( _config.BindSlot, 0, 4 );
		SetHud( player, "crafting", new PluginHudBlock { Text = "1", Css = "display: none" } );
		if ( _config.UseRadialAddon )
			SetHud( player, "bind", new PluginHudBlock { Text = slot.ToString(), Css = "display: none" } );
		else SetButton( player, "buildwheel", T( player, "Construction" ), "/buildwheel", slot );
	}

	public override void OnUnloaded()
	{
		foreach ( var player in Players ) RemoveHud( player, "crafting" );
	}

	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount ) =>
		item != null && (item.StructureType != StructureType.None ||
			CallPlugin( "TriangleBuilding", "is-craft-piece", item.DisplayTitle ) == "1") ? false : (bool?)null;

	void OpenCommand( ChatCommand cmd )
	{
		Open( cmd.Player, cmd.Arg( 0 ), cmd.Arg( 1 ), cmd.Arg( 2 ) );
	}

	void OpenHold( ChatCommand cmd )
	{
		if ( _config.UseRadialAddon && int.TryParse( cmd.Arg( 0 ), out var gesture ) && gesture > 0 )
			Open( cmd.Player, "radial", cmd.Arg( 1 ), cmd.Arg( 2 ), gesture );
	}

	void Open( RustPlayer player, string view, string second, string third, int gesture = 0 )
	{
		if ( !CanUseWheel( player ) || !PlanAllowed( player ) ) return;

		bool explicitView = view == "list" || view == "radial";
		string material = (explicitView ? second : view) == "metal" ? "metal" : "wood";
		if ( ToolsActive() ) material = "wood";
		bool radial = view == "radial" || (_config.UseRadialAddon && view != "list");
		if ( radial && string.IsNullOrEmpty( view ) )
		{
			foreach ( var block in player.PluginBlocks )
			{
				if ( !block.StartsWith( RadialBlockKey ) ) continue;
				RemoveHud( player, "radial" );
				return;
			}
		}
		string paymentKey = player.SteamId + ":" + material;
		string requested = explicitView ? third : second;
		if ( _config.EnableExchange && IsPayment( requested ) ) _paymentChoices[paymentKey] = requested;
		string payment = _config.EnableExchange && _paymentChoices.TryGetValue( paymentKey, out var saved ) ? saved : "auto";
		ShowOffers( player, material, payment, radial, gesture );
	}

	bool IsPayment( string mode ) => mode == "auto" || mode == "recipe";

	bool CanUseWheel( RustPlayer player )
	{
		return player != null && !player.IsDead && player.Inventory != null
			&& player.Crafting != null && Playing( player ) == "";
	}

	bool ToolsActive() => CallPlugin( "BuildingTools", "active" ) == "1";

	bool PlanAllowed( RustPlayer player ) =>
		!ToolsActive() || CallPlugin( "BuildingTools", "holds-plan", player.SteamId ) == "1";

	string ItemName( int index )
	{
		string material = index >= _parts.Count ? "Metal" : "Wood";
		return material + " " + _parts[index % _parts.Count];
	}

	BlueprintDefinition KnownRecipe( RustPlayer player, string item )
	{
		foreach ( var recipe in ItemDatabase.Blueprints )
		{
			if ( recipe.Result != null && recipe.Result.Title == item && player.Crafting.IsKnown( recipe ) )
				return recipe;
		}
		return null;
	}

	bool TrianglesAvailable()
	{
		return CallPlugin( "TriangleBuilding", "available" ) == "1";
	}

	List<BuildWheelOffer> TriangleOffers( RustPlayer player, string material, string payment )
	{
		var offers = new List<BuildWheelOffer>();
		string reply = CallPlugin( "TriangleBuilding", "offers", player.SteamId, payment, material );
		if ( string.IsNullOrEmpty( reply ) ) return offers;
		foreach ( var row in reply.Split( '\n' ) )
		{
			var fields = row.Split( '|' );
			int kind = 0;
			if ( fields.Length != 5 || !int.TryParse( fields[0], out kind ) || kind < 1 || kind > 4 ) continue;
			offers.Add( new BuildWheelOffer
			{
				Number = _parts.Count * 2 + kind,
				Label = fields[1],
				Item = fields[2],
				Note = fields[3],
				Mode = payment,
				Enabled = fields[4] == "1"
			} );
		}
		return offers;
	}

	void ShowOffers( RustPlayer player, string material, string payment, bool radial, int gesture )
	{
		var offers = new List<BuildWheelOffer>();
		bool metal = material == "metal";

		int start = metal ? _parts.Count : 0;
		for ( int index = start; index < start + _parts.Count; index++ )
		{
			var recipe = KnownRecipe( player, ItemName( index ) );
			if ( recipe == null ) continue;
			offers.Add( MakeOffer( player, recipe, index, payment ) );
		}
		offers.AddRange( TriangleOffers( player, material, payment ) );

		if ( radial )
		{
			CloseMenu( player );
			ShowRadial( player, offers, material, payment, gesture );
			return;
		}

		RemoveHud( player, "radial" );
		var menu = new PluginMenu
		{
			Title = T( player, ToolsActive() ? "Twig" : "Construction" ),
			Icon = "construction",
			Color = "#d8ad73",
			Text = T( player, offers.Count == 0 ? "No learned blueprints for this material." : "Choose a piece to build." ),
			Footer = T( player, ToolsActive() ? "Left click to place. Esc to cancel." : "Left click to place. Right click to cancel." ),
			Grid = true,
			KeepOpen = true
		};
		bool tools = ToolsActive();
		if ( !tools )
		{
			menu.Tabs.Add( new PluginMenuButton { Label = T( player, "Timber" ), Command = "/buildwheel list wood", Selected = material == "wood" } );
			menu.Tabs.Add( new PluginMenuButton { Label = "Metal", Command = "/buildwheel list metal", Selected = material == "metal" } );
		}
		if ( _config.EnableExchange && !tools )
		{
			menu.Tabs.Add( new PluginMenuButton { Label = "Auto", Command = $"/buildwheel list {material} auto", Selected = payment == "auto" } );
			menu.Tabs.Add( new PluginMenuButton { Label = metal ? "LQM" : T( player, "Planks" ), Command = $"/buildwheel list {material} recipe", Selected = payment == "recipe" } );
		}

		foreach ( var offer in offers )
		{
			menu.Buttons.Add( new PluginMenuButton
			{
				Label = offer.Label,
				Item = offer.Item,
				Note = offer.Note,
				Disabled = !offer.Enabled,
				Command = $"/buildwheelpick {offer.Number} {offer.Mode}"
			} );
		}
		ShowMenu( player, menu );
	}

	BuildWheelOffer MakeOffer( RustPlayer player, BlueprintDefinition recipe, int index, string payment )
	{
		var offer = new BuildWheelOffer
		{
			Number = index + 1,
			Label = T( player, _labels[index % _parts.Count] ),
			Item = recipe.Result.Title,
			Mode = payment,
			Note = T( player, payment == "auto" ? "Craft it first" : "Payment unavailable" )
		};
		if ( ToolsActive() )
		{
			var twig = TwigQuote( recipe );
			offer.Note = twig == null ? T( player, "Payment unavailable" ) : PriceLabel( player, twig );
			offer.Enabled = twig != null && CanPay( player, twig );
			return offer;
		}
		int count = payment == "auto" ? CountItem( player, offer.Item ) : 0;
		if ( count > 0 )
		{
			offer.Note = T( player, "In inventory · ×{0}", count );
			offer.Enabled = true;
		}
		else if ( _config.EnableExchange )
		{
			var quote = MaterialQuote( recipe );
			if ( quote == null ) return offer;

			offer.Note = PriceLabel( player, quote );
			offer.Enabled = CanPay( player, quote );
		}
		return offer;
	}

	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "radial-enabled" ) return _config.UseRadialAddon ? "1" : null;
		if ( args.Length < 2 || args.Length > 3 ) return null;
		var player = FindPlayer( args[0] );
		if ( (method == "upgrade-quote" || method == "upgrade-menu" || method == "upgrade-pay")
			&& args.Length == 3 && CanUseWheel( player ) )
		{
			if ( !IsPayment( args[2] ) ) return null;
			var quote = MaterialQuote( KnownRecipe( player, args[1] ) );
			if ( quote == null ) return null;
			if ( method == "upgrade-menu" ) return $"{PriceLabel( player, quote )}|{(CanPay( player, quote ) ? 1 : 0)}";
			if ( method == "upgrade-pay" && !PayQuote( player, quote ) ) return null;
			return Ledger( quote );
		}
		if ( method == "triangle-twig-quote" && args.Length == 2 )
		{
			if ( !CanUseWheel( player ) || !int.TryParse( args[1], out var planks ) || planks < 1 ) return null;
			return TwigQuote( planks )?.Cost["Wood"].ToString();
		}
		string payment = args.Length == 3 ? args[2] : "auto";
		if ( !IsPayment( payment ) ) return null;
		if ( method == "place-native" )
			return PlaceNative( player, ItemDatabase.Find( args[1] ), payment ) ? "1" : null;
		if ( method == "placement-available" )
			return CanFundPlacement( player, args[1], payment ) ? "1" : null;
		if ( method == "placement-pay" )
		{
			var paid = ChargePlacement( player, args[1], payment );
			if ( paid == null ) return null;
			if ( args.Length == 2 ) return "1";
			return Ledger( paid );
		}
		return null;
	}

	string Ledger( BuildWheelQuote quote )
	{
		var lines = new List<string>();
		foreach ( var part in quote.Cost ) lines.Add( $"{part.Key}|{part.Value}" );
		return string.Join( "\n", lines );
	}

	BuildWheelQuote TwigQuote( BlueprintDefinition recipe )
	{
		var wood = MaterialQuote( recipe );
		return wood != null && wood.Cost.TryGetValue( "Wood Planks", out var planks ) ? TwigQuote( planks ) : null;
	}

	BuildWheelQuote TwigQuote( int planks )
	{
		if ( !int.TryParse( CallPlugin( "BuildingTools", "twig-percent" ), out var percent ) ) return null;
		double equivalent = planks * WoodPerPlank();
		int discounted = (int)Math.Ceiling( equivalent * percent / 100d );
		int belowWoodPrice = (int)Math.Ceiling( equivalent ) - 1;
		var quote = new BuildWheelQuote();
		quote.Cost["Wood"] = Math.Max( 1, Math.Min( discounted, belowWoodPrice ) );
		return quote;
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

	BuildWheelQuote PlacementQuote( RustPlayer player, string title, string payment )
	{
		if ( !CanUseWheel( player ) ) return null;
		var recipe = KnownRecipe( player, title );
		if ( recipe == null ) return null;
		var item = recipe.Result;
		if ( ToolsActive() )
		{
			if ( !PlanAllowed( player ) || item.StructureMaterial == StructureMaterial.Metal ) return null;
			var twig = TwigQuote( recipe );
			return twig != null && CanPay( player, twig ) ? twig : null;
		}
		if ( payment == "auto" && CountItem( player, title ) > 0 )
		{
			var stock = new BuildWheelQuote();
			stock.Cost[title] = 1;
			return stock;
		}
		if ( !_config.EnableExchange ) return null;
		var quote = MaterialQuote( recipe );
		return quote != null && CanPay( player, quote ) ? quote : null;
	}

	bool CanFundPlacement( RustPlayer player, string title, string payment ) => PlacementQuote( player, title, payment ) != null;

	BuildWheelQuote ChargePlacement( RustPlayer player, string title, string payment )
	{
		var quote = PlacementQuote( player, title, payment );
		return quote != null && PayQuote( player, quote ) ? quote : null;
	}

	BuildWheelQuote MaterialQuote( BlueprintDefinition recipe )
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
		var quote = new BuildWheelQuote();
		quote.Cost[material] = (int)Math.Ceiling( units * (double)rate / (100d * recipe.ResultAmount) );
		return quote;
	}

	string PriceLabel( RustPlayer player, BuildWheelQuote quote )
	{
		var amounts = new List<string>();
		foreach ( var part in quote.Cost ) amounts.Add( $"{part.Value} {T( player, part.Key )}" );
		return string.Join( " + ", amounts );
	}

	bool CanPay( RustPlayer player, BuildWheelQuote quote )
	{
		foreach ( var part in quote.Cost )
			if ( CountItem( player, part.Key ) < part.Value ) return false;
		return true;
	}

	void ShowRadial( RustPlayer player, List<BuildWheelOffer> offers, string material, string payment, int gesture )
	{
		// A shared Workshop script reads this per-player HUD block and draws the wheel locally.
		_radialRevision++;
		var data = new PluginHudBlock
		{
			Css = "display: none",
			Text = $"buildwheel|{_radialRevision}|{material}|{payment},{(_config.EnableExchange && !ToolsActive() ? 1 : 0)}|{(ToolsActive() ? "twig" : "")}|{gesture}",
			Rows = new List<string>()
		};
		foreach ( var offer in offers )
			data.Rows.Add( $"{offer.Number}|{offer.Label}|{offer.Note}|{offer.Mode}|{(offer.Enabled ? 1 : 0)}|{offer.Item}" );
		SetHud( player, "radial", data );
	}

	void CloseRadialCommand( ChatCommand cmd )
	{
		if ( cmd.Player != null ) RemoveHud( cmd.Player, "radial" );
	}

	void SelectPiece( ChatCommand cmd )
	{
		var player = cmd.Player;
		if ( player != null ) RemoveHud( player, "radial" );
		if ( !CanUseWheel( player ) || !PlanAllowed( player ) ) return;

		int number = 0;
		if ( cmd.Args.Length < 1 || cmd.Args.Length > 2 || !int.TryParse( cmd.Arg( 0 ), out number ) || number < 1 )
		{
			return;
		}

		if ( number > _parts.Count * 2 )
		{
			int kind = number - _parts.Count * 2;
			string trianglePayment = cmd.Arg( 1 );
			if ( trianglePayment == "triangle" || string.IsNullOrEmpty( trianglePayment ) ) trianglePayment = "recipe";
			if ( kind <= (ToolsActive() ? 2 : 4) && IsPayment( trianglePayment ) )
				CallPlugin( "TriangleBuilding", "select-triangle", player.SteamId, kind.ToString(), trianglePayment );
			return;
		}

		if ( ToolsActive() && number > _parts.Count ) return;
		string item = ItemName( number - 1 );
		string payment = cmd.Arg( 1 );
		if ( payment == "equip" || string.IsNullOrEmpty( payment ) ) payment = "auto";
		if ( !IsPayment( payment ) ) return;
		var recipe = KnownRecipe( player, item );
		if ( recipe == null ) return;
		if ( TrianglesAvailable() )
		{
			CallPlugin( "TriangleBuilding", "select-piece", player.SteamId, item, payment );
			return;
		}

		SelectNative( player, recipe.Result, payment );
	}

	void SelectNative( RustPlayer player, ItemDefinition item, string payment )
	{
		if ( item.PlaceModel == null || !CanFundPlacement( player, item.Title, payment ) ) return;
		var type = item.StructureType;
		bool floor = type == StructureType.Foundation || type == StructureType.Ceiling;
		string snap = type == StructureType.Pillar ? "corner"
			: (type == StructureType.Wall || type == StructureType.Doorway || type == StructureType.WindowWall) ? "edge" : "center";
		_nativeSelections[player.SteamId] = new BuildWheelSelection { Item = item, Payment = payment };
		HoldSlot( player, 0 );
		CloseMenu( player );
		RemoveHud( player, "radial" );
		StartPlacing( player, new PluginPlacing
		{
			Model = item.PlaceModel.Name,
			Label = item.DisplayTitle,
			Reach = 8f,
			Grid = 0.25f,
			Upright = true,
			Piece = snap,
			Sunk = floor ? 4f : 0f,
			Over = type == StructureType.Ceiling
		} );
	}

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		if ( !_nativeSelections.TryGetValue( player.SteamId, out var selection ) ) return;
		foreach ( var block in player.PluginBlocks )
			if ( block.StartsWith( RadialBlockKey ) ) return;
		PlaceNative( player, selection.Item, selection.Payment );
	}

	public override void OnPlacingKey( RustPlayer player, string key )
	{
		if ( (key == "remove" || key == "menu") && _nativeSelections.Remove( player.SteamId ) ) StopPlacing( player );
	}

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		_nativeSelections.Remove( player.SteamId );
		_paymentChoices.Remove( player.SteamId + ":wood" );
		_paymentChoices.Remove( player.SteamId + ":metal" );
	}

	bool PlaceNative( RustPlayer player, ItemDefinition item, string payment )
	{
		if ( ToolsActive() || player == null || item == null || !CanFundPlacement( player, item.Title, payment ) || !player.Inventory.ActiveStack.IsEmpty ) return false;
		var placer = player.Components.Get<BuildingPlacer>();
		if ( placer == null ) return false;
		var place = placer.Compute( item );
		if ( !place.Valid || !PluginHost.CanBuild( player, item, place.Position ) ) return false;
		var master = place.Master;
		bool newMaster = master == null;
		if ( newMaster )
		{
			if ( item.StructureType != StructureType.Foundation ) return false;
			master = StructureMaster.Create( player.Scene, place.Position, place.Rotation.Yaw() );
			if ( master == null || !master.IsValid() ) return false;
			master.OwnerSteamId = player.SteamId;
		}
		var built = master.Spawn( item, place.X, place.Level, place.Y, place.PieceRot );
		var paid = built != null && built.IsValid() ? ChargePlacement( player, item.Title, payment ) : null;
		if ( paid == null )
		{
			if ( newMaster ) master.GameObject.Destroy();
			else if ( built != null && built.IsValid() ) built.Demolish( false );
			return false;
		}
		built.PlacedBy = player.SteamId;
		built.PlacedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		PluginHost.Built( player, built.GameObject );
		SaveWorldSoon();
		foreach ( var part in paid.Cost )
		{
			Notify( player, new PluginNotice
			{
				Style = "gain", Icon = part.Key, Text = $"−{part.Value} {T( player, part.Key )}", Seconds = 2.5f
			} );
		}
		return true;
	}

	bool PayQuote( RustPlayer player, BuildWheelQuote quote )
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
