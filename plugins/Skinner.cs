// Skinner: the weapon or tool in hand in another skin, seen in 3D before it is put on: as you hold it in first person, on you as the
// others see it, or the item alone, turning.
//   /skin    the skins of what you hold (or the Skins tile of the plugin menu, M)
// A skin only changes the look: the numbers, the wear, the rounds loaded, the accessories and the uses stay. Plain gives the item its
// own look back.
// Settings: plugins/config/Skinner.json, one entry per skin: a Material that fits any item ("gold", "silver", "copper", "diamond", "rust",
// "forest", "desert", "snow", "carbon", "damascus", "oil", "frost", "molten", "nightsky", "radioactive", "blueprint"), or a picture painted
// on an item's texture (https://github.com/rustlegacyio/rustlegacy-plugins/tree/main/skins), which fits that item only.
// Permission keeps a skin for some players: "skinner.vip", then rl_perm grant vip skinner.vip.
// Install: copy this file into the server's data folder, plugins/Skinner.cs.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class SkinnerSkin
{
	/// <summary>"Gold": players read M4 (Gold). Renamed, the items that wore it are plain again.</summary>
	public string Name { get; set; } = "";
	/// <summary>The items it fits, by their names in the admin menu.</summary>
	public List<string> Items { get; set; } = new List<string>();
	/// <summary>"gold", "rust", "molten"... (the list is at the top of this file); "": the pictures below.</summary>
	public string Material { get; set; } = "";
	/// <summary>Image addresses, in first person and on the model the others see; several split by spaces: an animation.</summary>
	public string Texture { get; set; } = "";
	public string WorldTexture { get; set; } = "";
	public float Fps { get; set; } = 8f;
	/// <summary>Of its icon and its name, "#rrggbb".</summary>
	public string Color { get; set; } = "";
	/// <summary>Who may put it on: "" everyone, else a permission ("skinner.vip"). The others can still look at it.</summary>
	public string Permission { get; set; } = "";
}

public class SkinnerConfig
{
	/// <summary>Every item of every skin is sent to every player who joins: a hundred in all at most.</summary>
	public List<SkinnerSkin> Skins { get; set; } = new List<SkinnerSkin>
	{
		Made( "Gold", "gold", "#ffc83c" ),
		Made( "Diamond", "diamond", "#9fe8ff" ),
		Made( "Rusted", "rust", "#b5622e" ),
		Made( "Forest Camo", "forest", "#6f8a4a" ),
		Made( "Desert Camo", "desert", "#cfae74" ),
		Made( "Snow Camo", "snow", "#dfe6ea" ),
		Made( "Carbon", "carbon", "#8a929c" ),
		Made( "Damascus", "damascus", "#b9c0c8" ),
		Made( "Blueprint", "blueprint", "#4f9dff" ),
		Made( "Oil Slick", "oil", "#a678e0" ),
		Made( "Frostbitten", "frost", "#a9dcff" ),
		Made( "Night Sky", "nightsky", "#7a6cff" ),
		Made( "Radioactive", "radioactive", "#8dff3a" ),
		Made( "Molten", "molten", "#ff6a1e" ),
		new SkinnerSkin { Name = "Liquid Metal", Texture = Liquid(), WorldTexture = Liquid(), Fps = 6f, Color = "#c8ccd4", Items = new List<string> { "M4" } },
	};

	/// <summary>A material on the weapons and tools people carry most.</summary>
	static SkinnerSkin Made( string name, string material, string color ) => new SkinnerSkin { Name = name, Material = material, Color = color,
		Items = new List<string> { "M4", "MP5A4", "Bolt Action Rifle", "P250", "Hatchet", "Pick Axe" } };

	/// <summary>Nine pictures played back and forth.</summary>
	static string Liquid()
	{
		var frames = "";
		foreach ( var n in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 8, 7, 6, 5, 4, 3, 2 } )
			frames += $"https://raw.githubusercontent.com/rustlegacyio/rustlegacy-plugins/main/skins/examples/liquid_metal/0{n}.jpg ";
		return frames.Trim();
	}
}

/// <summary>A skin on one of its items.</summary>
public class SkinnerLook
{
	public string Id { get; set; } = "";
	public string Item { get; set; } = "";
	public SkinnerSkin Skin { get; set; }
}

public class SkinnerData
{
	/// <summary>Every look this server ever had: an item that wears one taken out of the settings can still change.</summary>
	public List<string> Ids { get; set; } = new List<string>();
}

public class Skinner : RustPlugin
{
	const string Accent = "#e0a3ff";
	const string Plain = "plain";

	public override string Description => "Skins for the weapon in your hand: gold, camo, frost, lava or a picture, seen in 3D before you put one on. /skin";

	SkinnerData _data;
	readonly List<SkinnerLook> _looks = new List<SkinnerLook>();

	public override void OnLoaded()
	{
		var config = LoadConfig<SkinnerConfig>();
		_data = LoadData<SkinnerData>();
		var known = _data.Ids.Count;
		foreach ( var skin in config.Skins )
		{
			if ( skin.Name.Trim() == "" ) { Puts( "a skin without a Name is left out" ); continue; }
			if ( skin.Permission != "" ) RegisterPermission( skin.Permission );
			foreach ( var item in skin.Items ) Add( skin, item );
		}
		if ( _data.Ids.Count > known ) SaveData( _data );
		AddCommand( "skin", OnSkin, "Change the look of what you hold" );
		AddTile( new PluginTile { Label = "Skins", Command = "/skin", Icon = "format_paint", Category = "World", Description = "Another look for what you hold" } );
	}

	void Add( SkinnerSkin skin, string item )
	{
		var def = ItemDatabase.Find( item );
		if ( def == null ) { Puts( $"{skin.Name}: no item called '{item}'" ); return; }
		var id = "skinner_" + Word( skin.Name ) + "_" + Word( def.Title );
		DefineItem( new PluginItem { Id = id, Base = def.Title, Title = $"{def.Title} ({skin.Name})", Tint = skin.Color, Material = skin.Material,
			Texture = skin.Texture, WorldTexture = skin.WorldTexture, TextureFps = skin.Fps } );
		_looks.Add( new SkinnerLook { Id = id, Item = def.Title, Skin = skin } );
		if ( !_data.Ids.Contains( id ) ) _data.Ids.Add( id );
	}

	/// <summary>One word of a command: "Pick Axe" is pick_axe.</summary>
	string Word( string name ) => name.Trim().ToLowerInvariant().Replace( ' ', '_' );

	// ------------------------------------------------------------------ the window

	void OnSkin( ChatCommand cmd )
	{
		var view = cmd.Arg( 2 ) == "body" || cmd.Arg( 2 ) == "item" ? cmd.Arg( 2 ) : "eyes";
		if ( cmd.Arg( 0 ) == "wear" ) Wear( cmd.Player, cmd.Arg( 1 ), view );
		else Show( cmd.Player, cmd.Arg( 1 ), view );
	}

	bool Allowed( RustPlayer p, SkinnerLook look ) => look.Skin.Permission == "" || HasPermission( p.SteamId, look.Skin.Permission );

	SkinnerLook Find( string item, string id )
	{
		foreach ( var look in _looks ) if ( look.Item == item && look.Id == id ) return look;
		return null;
	}

	/// <summary>The look of what they hold: its id, plain, or "" for a custom item of another plugin, which a skin would take away.</summary>
	string WornBy( RustPlayer p )
	{
		var held = p.Inventory.ActiveStack;
		if ( held.Variant == 0 ) return Plain;
		foreach ( var id in _data.Ids ) if ( IsItem( held, id ) ) return id;
		return "";
	}

	/// <summary><paramref name="pick"/>: the look on show, "" for the one they have on.</summary>
	void Show( RustPlayer p, string pick, string view )
	{
		var held = p.Inventory.ActiveStack.Definition;
		var menu = new PluginMenu { Title = "Skins", Icon = "format_paint", Color = Accent, KeepOpen = true };
		var worn = held == null ? "" : WornBy( p );
		var mine = new List<SkinnerLook>();
		if ( held != null && worn != "" ) foreach ( var look in _looks ) if ( look.Item == held.Title ) mine.Add( look );
		if ( mine.Count == 0 )
		{
			menu.Text = held == null ? "Take a weapon or a tool in hand, then come back."
				: worn == "" ? $"<b>{held.DisplayTitle}</b> has a look of its own." : $"No skin for <b>{held.Title}</b>.";
			var told = new List<string>();
			foreach ( var look in _looks )
			{
				if ( told.Contains( look.Item ) ) continue;
				told.Add( look.Item );
				menu.Buttons.Add( new PluginMenuButton { Label = look.Item, Item = look.Item, Group = "Items with skins" } );
			}
			ShowMenu( p, menu );
			return;
		}
		if ( pick != Plain && Find( held.Title, pick ) == null ) pick = Find( held.Title, worn ) == null ? Plain : worn;
		var picked = Find( held.Title, pick );
		var shown = picked == null ? held.Title : pick;

		menu.Text = $"<b>{held.Title}</b>: click a skin to see it, then put it on.";
		menu.Tabs.Add( Tab( "First person", "visibility", pick, "eyes", view ) );
		menu.Tabs.Add( Tab( "On you", "accessibility_new", pick, "body", view ) );
		menu.Tabs.Add( Tab( "Item", "360", pick, "item", view ) );
		menu.Buttons.Add( new PluginMenuButton { Label = "Plain", Item = held.Title, Command = $"/skin see {Plain} {view}", Selected = pick == Plain, Note = worn == Plain ? "On" : "" } );
		foreach ( var look in mine )
			menu.Buttons.Add( new PluginMenuButton { Label = look.Skin.Name, Item = look.Id, Color = look.Skin.Color, Command = $"/skin see {look.Id} {view}", Selected = look.Id == pick,
				Note = look.Id == worn ? "On" : Allowed( p, look ) ? "" : "Locked" } );
		var locked = picked != null && !Allowed( p, picked );
		menu.Buttons.Add( new PluginMenuButton { Label = pick == worn ? "Already on" : locked ? "Not for your group" : "Put it on", Icon = locked ? "lock" : "check", Bottom = true, Color = Accent,
			Disabled = pick == worn || locked, Command = $"/skin wear {pick} {view}" } );

		if ( view == "item" ) menu.Preview = new PluginPreview { Body = "None", Item = new PluginFloat { Item = shown, Size = 100f } };
		else menu.Preview = new PluginPreview { Body = "Survivor", Wears = Clothes( p ), Holds = shown, FirstPerson = view == "eyes" };
		ShowMenu( p, menu );
	}

	PluginMenuButton Tab( string label, string icon, string pick, string view, string open ) =>
		new PluginMenuButton { Label = label, Icon = icon, Command = $"/skin see {pick} {view}", Selected = view == open };

	/// <summary>What they wear, for the person of the window.</summary>
	List<string> Clothes( RustPlayer p )
	{
		var list = new List<string>();
		for ( var i = 0; i < p.Inventory.Slots.Count; i++ )
		{
			if ( i < PlayerInventory.ArmorStart ) continue;
			var worn = p.Inventory.Get( i ).Definition;
			if ( worn != null ) list.Add( worn.DisplayTitle );
		}
		return list;
	}

	// ------------------------------------------------------------------ putting it on

	void Wear( RustPlayer p, string pick, string view )
	{
		var held = p.Inventory.ActiveStack.Definition;
		// what is in hand now decides: the window may be older
		if ( held == null || WornBy( p ) == "" ) { Show( p, "", view ); return; }
		var look = Find( held.Title, pick );
		if ( look == null && pick != Plain ) { Show( p, "", view ); return; }
		if ( look != null && !Allowed( p, look ) ) { Notify( p, "Not for your group" ); return; }
		if ( ChangeHeld( p, look == null ? held.Title : look.Id ) ) PlaySound( p, "plugin_unlock" );
		Show( p, "", view );
	}
}
