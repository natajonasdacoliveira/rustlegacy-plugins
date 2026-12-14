// Give: an item menu like the admin menu's. /give opens it (also a "Give" button in the inventory screen and Server plugin
// key 2, J by default): items sorted by category, a search box, one click gives a stack. /give <item> [amount] gives directly.
// Admins only by default: set AdminOnly to false in plugins/config/Give.json for a creative server (see also Creative.cs).
// Install: copy this file into the server's data folder, plugins/Give.cs.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class GiveConfig
{
	/// <summary>Only admins (and the host of a lobby) may give themselves items.</summary>
	public bool AdminOnly { get; set; } = true;
	/// <summary>Largest amount one /give can ask for.</summary>
	public int MaxAmount { get; set; } = 1000;
}

public class Give : RustPlugin
{
	GiveConfig _config;

	public override void OnLoaded()
	{
		_config = LoadConfig<GiveConfig>();
		AddCommand( "give", OnGive, "Item menu, or give an item directly", _config.AdminOnly, "[item] [amount]" );
		AddTile( new PluginTile { Label = "Give items", Command = "/give", Icon = "redeem", Category = "World", AdminOnly = _config.AdminOnly } );
		foreach ( var p in Players ) ShowButton( p );
	}

	public override void OnPlayerConnected( RustPlayer player ) => ShowButton( player );

	void ShowButton( RustPlayer p )
	{
		if ( !_config.AdminOnly || IsAdmin( p ) ) SetButton( p, "menu", "Give", "/give", 2 );
	}

	/// <summary>One window per category (and "All"), an icon per item: a click runs "/give Item amount" with the amount of the form.</summary>
	PluginMenu BuildMenu( string shown )
	{
		var menu = new PluginMenu { Title = "Give items", Icon = "redeem", Color = "#ccff00", Wide = true, Grid = true, Search = true, KeepOpen = true };
		menu.Fields.Add( new PluginMenuField { Id = "amount", Label = "Amount", Type = "choice", Value = "Stack", Options = new List<string> { "1", "10", "100", "Stack" } } );
		var items = new List<ItemDefinition>();
		foreach ( var item in ItemDatabase.Items )
			if ( item != null && !string.IsNullOrEmpty( item.Title ) && !item.IsTransient ) items.Add( item );
		// plain loops: sorting with LINQ lambdas is fragile in the script engine
		var categories = new List<string>();
		foreach ( var item in items ) if ( !categories.Contains( item.CategoryName ) ) categories.Add( item.CategoryName );
		categories.Sort();
		menu.Tabs.Add( new PluginMenuButton { Label = "All", Icon = "apps", Command = "/give menu", Selected = shown == "" } );
		foreach ( var category in categories )
		{
			menu.Tabs.Add( new PluginMenuButton { Label = category, Command = $"/give menu {category}", Selected = shown == category.ToLowerInvariant() } );
			if ( shown != "" && shown != category.ToLowerInvariant() ) continue;
			var titles = new List<string>();
			foreach ( var item in items ) if ( item.CategoryName == category ) titles.Add( item.Title );
			titles.Sort();
			foreach ( var title in titles )
			{
				var stack = ItemDatabase.Find( title ).MaxStack;
				menu.Buttons.Add( new PluginMenuButton { Label = title, Note = stack > 1 ? $"x{stack}" : "", Item = title, Group = category, Command = $"/give {title} {{amount}}" } );
			}
		}
		return menu;
	}

	void OnGive( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( cmd.Args.Length == 0 || cmd.Arg( 0 ) == "menu" )
		{
			var shown = new List<string>( cmd.Args );
			if ( shown.Count > 0 ) shown.RemoveAt( 0 );
			ShowMenu( p, BuildMenu( string.Join( " ", shown ).ToLowerInvariant() ) );
			return;
		}
		if ( p.IsDead ) { Reply( p, "Respawn first." ); return; }
		// the last word is the amount when it is a number: item names have spaces ("Large Wood Storage")
		var amount = 1;
		var words = new List<string>( cmd.Args );
		string last = words[words.Count - 1];
		int n = 0;
		var stacked = words.Count > 1 && last == "Stack";
		if ( words.Count > 1 && (stacked || int.TryParse( last, out n )) ) { amount = n; words.RemoveAt( words.Count - 1 ); }
		var name = string.Join( " ", words );
		var item = ItemVariants.Find( name );   // a plugin's item first
		if ( item == null ) item = ItemDatabase.Find( name );
		if ( item != null && item.IsTransient && !IsAdmin( p ) ) item = null;   // the admins' own (Uber, Invisible), which the menu leaves out
		if ( item == null ) { Reply( p, $"No item called <b>{name}</b>. /give opens the list." ); return; }
		if ( stacked ) amount = item.MaxStack;
		amount = Math.Clamp( amount, 1, _config.MaxAmount );
		amount -= Give( p, item.DisplayTitle, amount );
		if ( amount <= 0 ) { Notify( p, "Your inventory is full" ); return; }
		p.NotifyInventoryGain( $"{amount} x {item.DisplayTitle}" );
		Puts( $"{p.DisplayName} ({p.SteamId}) gave themselves {amount} x {item.DisplayTitle}" );
	}
}
