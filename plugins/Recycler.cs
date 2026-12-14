// Recycler: a machine that takes things apart. It gives back half of what an item costs to craft, a quarter when the item is worn (under
// half its condition) or partly used. E on the machine, or /recycle next to it. A weapon can be paid in Paper instead.
// Admins: look at the ground and type /recycler add; /recycler remove takes away the nearest one (10 m).
// The returns come from the game's own recipes, so a plugin that changes a recipe changes what it returns.
// It does not take ammo, but gives back what is loaded in a weapon. The mods on it are lost: "All" never touches a weapon with mods.
// It shows props of the plugin API: SpawnProp, SetPropUse, SetPropSign, RecipeOf.
// Install: copy this file into the server's data folder, plugins/Recycler.cs. Settings: plugins/config/Recycler.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class RecyclerConfig
{
	/// <summary>Share of the craft cost given back, 0 to 1. Above 0.5 crafting and recycling in a loop costs little.</summary>
	public float Share { get; set; } = 0.5f;
	/// <summary>What a worn item gives, compared with a good one.</summary>
	public float WornShare { get; set; } = 0.5f;
	/// <summary>Weapon → Paper it is worth, offered beside its materials (a worn one: times WornShare). Empty: no Paper.
	/// Half the wood and metal of its recipe, rounded down. 1 Paper: 10 Wood (its own recipe) or 1 Low Quality Metal, as a wall costs
	/// 4 planks of 10 Wood or 4 of that metal, or 15 Metal Fragments, which make 1 of it. Leather and cloth do not count.</summary>
	public Dictionary<string, int> Paper { get; set; } = new Dictionary<string, int>
	{
		["M4"] = 15, ["Bolt Action Rifle"] = 17, ["MP5A4"] = 10, ["P250"] = 6, ["Shotgun"] = 6, ["9mm Pistol"] = 5,
		["Revolver"] = 5, ["Pipe Shotgun"] = 3, ["Hunting Bow"] = 1, ["HandCannon"] = 1,
	};
	/// <summary>Items the machine refuses, by their name.</summary>
	public List<string> Refused { get; set; } = new List<string>();
	/// <summary>How close to the machine, in meters.</summary>
	public float Reach { get; set; } = 4f;
	public string Model { get; set; } = "models/legacy/repairbench/repairbench.vmdl";
	public string Tint { get; set; } = "#9be15d";
}

public class RecyclerPlace
{
	public Vector3 Position { get; set; }
	public float Yaw { get; set; }
}

public class RecyclerData
{
	public List<RecyclerPlace> Places { get; set; } = new List<RecyclerPlace>();
}

public class RecyclerReturn
{
	public string Item = "";
	public int Amount;
}

public class Recycler : RustPlugin
{
	const float Meter = 39.37f;

	public override string Description => "A machine that gives back half of what your items cost to craft. Weapons also for Paper. E on it, or /recycle beside it.";

	RecyclerConfig _config;
	RecyclerData _data;
	/// <summary>The machines, in the order of the saved places.</summary>
	readonly List<GameObject> _machines = new List<GameObject>();

	public override void OnLoaded()
	{
		_config = LoadConfig<RecyclerConfig>();
		_config.Share = Math.Clamp( _config.Share, 0f, 1f );
		_config.WornShare = Math.Clamp( _config.WornShare, 0f, 1f );
		_data = LoadData<RecyclerData>();
		foreach ( var place in _data.Places ) Build( place );
		AddCommand( "recycle", OnRecycle, "Take items apart, next to a recycler" );
		AddTile( new PluginTile { Label = "Recycler", Command = "/recycle", Icon = "recycling", Category = "Money", Description = "Take items apart, next to a recycler" } );
		AddCommand( "recycler", OnRecycler, "Place or remove a recycler where you look", true, "add | remove" );
	}

	void Build( RecyclerPlace place )
	{
		var machine = SpawnProp( _config.Model, place.Position, place.Yaw );
		SetPropSound( machine, "plugin_machine_loop", 8f );
		SetPropLook( machine, _config.Tint );
		SetPropUse( machine, "Recycle" );
		SetPropSign( machine, new PluginSign { Text = "Recycler", Icon = "recycling", Color = _config.Tint } );
		_machines.Add( machine );
	}

	// ------------------------------------------------------------------ admins

	void OnRecycler( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( cmd.Arg( 0 ) == "add" )
		{
			var aim = Aim( p, 8f );
			if ( aim == null || (aim.Kind != "world" && aim.Kind != "building") || aim.Normal.z < 0.7f ) { Reply( p, "Look at the ground or a floor, within 8 m." ); return; }
			var place = new RecyclerPlace { Position = aim.Point, Yaw = p.Controller.EyeAngles.yaw + 90f };   // the bench faces its side
			_data.Places.Add( place );
			SaveData( _data );
			Build( place );
			Reply( p, $"Recycler placed in {MapCell( place.Position )}." );
		}
		else if ( cmd.Arg( 0 ) == "remove" )
		{
			var i = Nearest( p.WorldPosition, 10f );
			if ( i < 0 ) { Reply( p, "No recycler within 10 m." ); return; }
			RemoveProp( _machines[i] );
			_machines.RemoveAt( i );
			_data.Places.RemoveAt( i );
			SaveData( _data );
			Reply( p, "Recycler removed." );
		}
		else Reply( p, $"/recycler add | remove. {_data.Places.Count} on the island." );
	}

	/// <summary>The place in the list of the nearest machine, -1 when none is that close.</summary>
	int Nearest( Vector3 from, float meters )
	{
		var best = -1;
		var distance = meters * Meter;
		for ( var i = 0; i < _data.Places.Count; i++ )
		{
			var d = _data.Places[i].Position.Distance( from );
			if ( d > distance ) continue;
			best = i;
			distance = d;
		}
		return best;
	}

	// ------------------------------------------------------------------ recycling

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		if ( !_machines.Contains( prop ) ) return;
		if ( Playing( player ) != "" ) { Notify( player, "Not during a game" ); return; }
		Window( player );
	}

	void OnRecycle( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( p.IsDead ) return;
		if ( Playing( p ) != "" ) { Notify( p, "Not during a game" ); return; }
		if ( RoomOf( p ) != null || Nearest( p.WorldPosition, _config.Reach ) < 0 ) { CloseMenu( p ); Reply( p, Where( p ) ); return; }
		if ( cmd.Args.Length >= 2 )
		{
			var slot = -1;
			var itemId = 0;
			if ( cmd.Arg( 2 ) == "ask" && int.TryParse( cmd.Args[0], out slot ) && Ask( p, slot, cmd.Args[1] ) ) return;
			if ( cmd.Arg( 2 ) != "ask" && int.TryParse( cmd.Args[0], out slot ) && int.TryParse( cmd.Args[1], out itemId ) ) Recycle( p, slot, itemId, cmd.Arg( 2 ) == "all", cmd.Arg( 2 ) == "paper" );
		}
		Window( p );
	}

	/// <summary>For who is not next to one.</summary>
	string Where( RustPlayer p )
	{
		var near = Nearest( p.WorldPosition, 100000f );
		if ( near < 0 ) return "No recycler on the island yet." + (IsAdmin( p ) ? " <b>/recycler add</b> puts one on the ground you look at." : "");
		var at = _data.Places[near].Position;
		return $"Stand next to a recycler. The nearest is {Meters( p.WorldPosition, at ):#,0} m {Compass( p.WorldPosition, at )}, map {MapCell( at )}.";
	}

	/// <summary>Under half its condition, or partly used (a kit with several uses).</summary>
	bool Worn( ItemStack stack )
	{
		var def = stack.Definition;
		return (def.LosesCondition && stack.Condition < 0.5f) || (def.MaxUses > 0 && stack.Data > 0 && stack.Data < def.MaxUses);
	}

	/// <summary>What one item of this stack gives back; empty: the machine does not take it.</summary>
	List<RecyclerReturn> Returns( ItemStack stack )
	{
		var list = new List<RecyclerReturn>();
		// a plugin's custom item is not worth its base item
		if ( stack.IsEmpty || stack.Variant != 0 || stack.Definition == null || _config.Refused.Contains( stack.Definition.Title ) ) return list;
		// the Outpost sells 30 rounds of 556 for 50 Metal Fragments: taken apart they gave 30 back and 60 Gunpowder, without end
		if ( stack.Definition.Kind == ItemKind.Ammo ) return list;
		var recipe = RecipeOf( stack.Definition.Title );
		if ( recipe == null ) return list;
		var share = _config.Share * (Worn( stack ) ? _config.WornShare : 1f) / Math.Max( 1, recipe.Amount );
		foreach ( var name in new List<string>( recipe.Ingredients.Keys ) )
		{
			var amount = (int)(recipe.Ingredients[name] * share + 0.001f);
			if ( amount > 0 ) list.Add( new RecyclerReturn { Item = name, Amount = amount } );
		}
		return list;
	}

	/// <summary>What one weapon of this stack is worth in Paper; empty: it is not paid in Paper.</summary>
	List<RecyclerReturn> Paper( ItemStack stack )
	{
		var list = new List<RecyclerReturn>();
		if ( stack.IsEmpty || stack.Variant != 0 || stack.Definition == null || _config.Refused.Contains( stack.Definition.Title ) || !_config.Paper.ContainsKey( stack.Definition.Title ) ) return list;
		var amount = (int)(_config.Paper[stack.Definition.Title] * (Worn( stack ) ? _config.WornShare : 1f) + 0.001f);
		if ( amount > 0 ) list.Add( new RecyclerReturn { Item = "Paper", Amount = amount } );
		return list;
	}

	string Text( List<RecyclerReturn> returns )
	{
		var text = "";
		foreach ( var r in returns ) text += (text == "" ? "" : ", ") + $"{r.Amount:#,0} x {r.Item}";
		return text;
	}

	/// <summary>A weapon, a tool or armor goes after a second click: one slip would cost the best thing they carry.</summary>
	bool Ask( RustPlayer p, int slot, string itemId )
	{
		if ( slot < 0 || slot >= PlayerInventory.ArmorStart ) return false;
		var stack = p.Inventory.Get( slot );
		var returns = Returns( stack );
		var paper = Paper( stack );
		if ( (returns.Count == 0 && paper.Count == 0) || stack.ItemId.ToString() != itemId ) return false;
		var menu = new PluginMenu { Title = $"Recycle {stack.Definition.Title}?", Icon = "recycling", Color = _config.Tint, KeepOpen = true, Text = stack.UsedModSlots > 0 ? "Its mods are lost." : "" };
		menu.Buttons.Add( new PluginMenuButton { Label = "Keep it", Icon = "arrow_back", Command = "/recycle" } );
		if ( returns.Count > 0 ) menu.Buttons.Add( new PluginMenuButton { Label = "Recycle", Description = $"You get {Text( returns )}", Icon = "recycling", Color = "#ff5a4d", Command = $"/recycle {slot} {itemId}" } );
		if ( paper.Count > 0 ) menu.Buttons.Add( new PluginMenuButton { Label = "Recycle for Paper", Description = $"You get {Text( paper )}", Item = "Paper", Color = "#ff5a4d", Command = $"/recycle {slot} {itemId} paper" } );
		ShowMenu( p, menu );
		return true;
	}

	void Recycle( RustPlayer p, int slot, int itemId, bool all, bool paper )
	{
		// worn armor is not in the window, and a slot may hold something else since it was drawn
		if ( slot < 0 || slot >= PlayerInventory.ArmorStart ) return;
		var stack = p.Inventory.Get( slot );
		if ( stack.ItemId != itemId ) return;
		var returns = paper ? Paper( stack ) : Returns( stack );
		if ( returns.Count == 0 ) return;
		var count = all && stack.UsedModSlots == 0 ? stack.Amount : 1;
		if ( stack.Definition.IsFirearm && stack.Data > 0 && stack.Definition.AmmoItem != null )
			returns.Add( new RecyclerReturn { Item = stack.Definition.AmmoItem.Title, Amount = stack.Data } );
		if ( !p.Inventory.TakeFromSlot( slot, count ) ) return;

		ItemContainer bag = null;
		foreach ( var r in returns )
		{
			var left = Give( p, r.Item, r.Amount * count );
			if ( left < r.Amount * count ) Notify( p, new PluginNotice { Style = "gain", Text = $"{r.Amount * count - left} x {r.Item}" } );
			if ( left == 0 ) continue;
			if ( bag == null ) bag = SpawnLootBag( p.WorldPosition + Vector3.Up * 20f, "Recycled", "", 600f, 40 );
			Give( bag, r.Item, left );
		}
		PlaySound( "plugin_hammer", p.WorldPosition );
		if ( bag != null ) Notify( p, "Your inventory is full: the rest is in a bag at your feet" );
	}

	// ------------------------------------------------------------------ window

	void Window( RustPlayer p )
	{
		if ( p.IsDead ) return;
		var menu = new PluginMenu { Title = "Recycler", Icon = "recycling", Color = _config.Tint, KeepOpen = true, Footer = $"Gives back {_config.Share * 100f:0} % of the craft cost, {_config.Share * _config.WornShare * 100f:0} % for a worn item." };
		for ( var i = 0; i < PlayerInventory.ArmorStart; i++ )
		{
			var stack = p.Inventory.Get( i );
			var returns = Returns( stack );
			var paper = Paper( stack );
			if ( returns.Count == 0 && paper.Count == 0 ) continue;
			var title = stack.Definition.Title;
			var text = Text( returns ) + (returns.Count > 0 && paper.Count > 0 ? ", or " : "") + Text( paper );
			if ( stack.UsedModSlots > 0 ) text += "  <color=#ff8a2a>its mods are lost</color>";
			menu.Buttons.Add( new PluginMenuButton
			{
				Label = stack.Amount > 1 ? $"{title}  <color=#a8a8a8>x{stack.Amount}</color>" : title, Description = text, Item = title,
				Note = Worn( stack ) ? "<color=#ff8a2a>Worn</color>" : "Recycle", Command = $"/recycle {i} {stack.ItemId}" + (stack.Definition.MaxStack <= 1 || paper.Count > 0 ? " ask" : ""),
			} );
			if ( stack.Amount > 1 && returns.Count > 0 ) menu.Buttons.Add( new PluginMenuButton { Label = $"All {stack.Amount}", Icon = "done_all", Command = $"/recycle {i} {stack.ItemId} all", Tooltip = $"Recycle the whole stack of {title}" } );
		}
		menu.Text = menu.Buttons.Count == 0 ? "You carry nothing it can take apart." : "Click an item to recycle one.";
		ShowMenu( p, menu );
	}
}
