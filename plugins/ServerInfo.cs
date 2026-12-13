// ServerInfo: the server's own menu. /info (and an "Info" button in the inventory screen) opens a large window: a home page
// with the banner and buttons to the plugins that run on the server, then your own pages (rules, wipes, Discord...) as tabs.
// New players see it once, and the logo can stay in a corner of the HUD.
// Everything is in plugins/config/ServerInfo.json: the texts (rich text), the pages and the buttons. A button with a
// "Plugin" only shows while that plugin runs, so the default list fits any server.
// Images come from a web address (https) on an image host players' games accept: i.imgur.com, cdn.discordapp.com,
// media.discordapp.net, raw.githubusercontent.com, avatars / user-images.githubusercontent.com, rustlegacy.io. Upload your
// logo to Imgur or Discord and paste its address.
// Install: copy this file into the server's data folder, plugins/ServerInfo.cs.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class ServerInfoLink
{
	public string Label { get; set; } = "";
	/// <summary>Shown when the mouse is over it.</summary>
	public string Text { get; set; } = "";
	/// <summary>Chat command the button runs, e.g. "/arena menu".</summary>
	public string Command { get; set; } = "";
	/// <summary>Only shown while this plugin runs; empty: always.</summary>
	public string Plugin { get; set; } = "";
	/// <summary>Icon: an image address, an item name, or a Material icon ("home").</summary>
	public string Image { get; set; } = "";
	public string Item { get; set; } = "";
	public string Icon { get; set; } = "";
}

public class ServerInfoPage
{
	public string Tab { get; set; } = "";
	/// <summary>A Material icon (fonts.google.com/icons).</summary>
	public string Icon { get; set; } = "article";
	/// <summary>Rich text; each line of the list is a line of the page.</summary>
	public List<string> Lines { get; set; } = new List<string>();
}

public class ServerInfoConfig
{
	public string Title { get; set; } = "Welcome";
	/// <summary>Colour of the window: "#rrggbb".</summary>
	public string Color { get; set; } = "#ccff00";
	/// <summary>Banner at the top of the home page (https, see the allowed hosts above).</summary>
	public string Banner { get; set; } = "https://rustlegacy.io/logo.png";
	public string Text { get; set; } = "Good to see you, <b>{player}</b>. Have fun, and be nice in the chat.";
	/// <summary>Logo in the top left corner of the HUD (empty: none).</summary>
	public string HudLogo { get; set; } = "";
	/// <summary>Open the window the first time a player joins.</summary>
	public bool ShowOnFirstJoin { get; set; } = true;
	/// <summary>/help opens the window too, in place of the game's list of commands.</summary>
	public bool HelpOpensInfo { get; set; } = false;
	public List<ServerInfoPage> Pages { get; set; } = new List<ServerInfoPage>
	{
		new ServerInfoPage { Tab = "Rules", Icon = "gavel", Lines = new List<string>
		{
			"<b>1.</b>  No cheating, no scripts, no exploits.", "<b>2.</b>  No racism or hate in the chat.", "<b>3.</b>  Saw a cheater? <b>/report</b> goes to the admins.",
		} },
	};
	public List<ServerInfoLink> Links { get; set; } = new List<ServerInfoLink>
	{
		L( "Kits", "Claim your kit", "/kit", "Kits", "backpack" ), L( "Shop", "Buy and sell", "/shop", "Economy", "storefront" ),
		L( "Daily reward", "One more each day", "/quests daily", "Quests", "redeem" ), L( "Quests", "Work for a prize", "/quests", "Quests", "assignment" ),
		L( "Skills", "Your level and perks", "/skills", "Levels", "trending_up" ), L( "Clan", "Play together", "/clan", "Clans", "group" ),
		L( "Arena", "Fight, lose nothing", "/arena menu", "Arena", "my_location" ), L( "Duel", "One against one", "/duel", "Duel", "sports_mma" ),
		L( "Battle royale", "Last one standing", "/br", "BattleRoyale", "emoji_events" ), L( "Horde", "Hold against zombies", "/horde", "Horde", "coronavirus" ), L( "Prop hunt", "Hide as a barrel", "/prophunt", "PropHunt", "inventory_2" ),
		L( "Capture the flag", "Red against Blue", "/ctf", "CaptureTheFlag", "flag" ), L( "Race", "Best lap wins", "/race", "Race", "sports_score" ),
		L( "Cases", "Open one", "/case", "Cases", "inventory_2" ), L( "Casino", "Slots, wheel, cards", "/casino", "Casino", "casino" ),
		L( "Bounties", "A price on a head", "/bounty", "Bounty", "person_search" ), L( "Karma", "Hero or bandit", "/karma", "Karma", "balance" ),
		L( "Kill stats", "Top killers", "/killfeed", "KillFeed", "leaderboard" ), L( "Vote", "Day, weather, players", "/vote", "Votes", "how_to_vote" ),
		L( "Locked weapons", "What opens when", "/wipeblock", "WipeBlock", "lock_clock" ), L( "Next wipe", "How long is left", "/wipe", "WipeTimer", "event" ),
		L( "Survival", "Level and health", "/survival", "Survival", "favorite" ), L( "Base lights", "Light your walls", "/light", "BaseLights", "lightbulb" ),
		L( "Auto doors", "They close behind you", "/autodoor", "AutoDoors", "door_front" ), L( "Chat games", "Best players", "/game", "ChatGames", "forum" ),
		L( "Airdrops", "What you see of them", "/airdrop settings", "Airdrop", "flight" ),
	};

	static ServerInfoLink L( string label, string text, string command, string plugin, string icon ) =>
		new ServerInfoLink { Label = label, Text = text, Command = command, Plugin = plugin, Icon = icon };
}

public class ServerInfoData
{
	/// <summary>SteamIDs of the players who already saw the window.</summary>
	public List<string> Seen { get; set; } = new List<string>();
}

public class ServerInfo : RustPlugin
{
	public override string Description => "The server's own menu: banner, rules and pages, buttons to every plugin that runs. /info";

	ServerInfoConfig _config;
	ServerInfoData _data;

	public override void OnLoaded()
	{
		_config = LoadConfig<ServerInfoConfig>();
		_data = LoadData<ServerInfoData>();
		AddCommand( "info", OnInfo, "About this server", false, "[page]" );
		AddTile( new PluginTile { Label = "Server info", Command = "/info", Icon = "public", Category = "Server", Description = "About this server" } );
		if ( _config.HelpOpensInfo ) AddCommand( "help", cmd => Show( cmd.Player, -1 ), "About this server" );
		foreach ( var p in Players ) Decorate( p );
	}

	public override void OnPlayerConnected( RustPlayer player )
	{
		Decorate( player );
	}

	/// <summary>Their loading screen just went.</summary>
	public override void OnPlayerReady( RustPlayer player )
	{
		if ( !_config.ShowOnFirstJoin || _data.Seen.Contains( player.SteamId ) ) return;
		_data.Seen.Add( player.SteamId );
		SaveData( _data );
		Show( player, -1 );
	}

	void Decorate( RustPlayer p )
	{
		SetButton( p, "info", "Info", "/info" );
		if ( _config.HudLogo != "" ) SetHudText( p, "logo", "", "topleft", _config.HudLogo );
	}

	void OnInfo( ChatCommand cmd )
	{
		int page = 0;
		Show( cmd.Player, int.TryParse( cmd.Arg( 0 ), out page ) ? page - 1 : -1 );
	}

	/// <summary>The home page (-1) or one of the config's pages.</summary>
	void Show( RustPlayer p, int page )
	{
		if ( p == null || !p.IsValid ) return;
		if ( page >= _config.Pages.Count ) page = -1;
		var menu = new PluginMenu { Title = _config.Title, Icon = "public", Color = _config.Color, Wide = true, Grid = page < 0, KeepOpen = true };
		menu.Tabs.Add( new PluginMenuButton { Label = "Home", Icon = "home", Command = "/info", Selected = page < 0 } );
		for ( var i = 0; i < _config.Pages.Count; i++ )
			menu.Tabs.Add( new PluginMenuButton { Label = _config.Pages[i].Tab, Icon = _config.Pages[i].Icon, Command = $"/info {i + 1}", Selected = page == i } );
		if ( page >= 0 )
		{
			menu.Text = string.Join( "\n", _config.Pages[page].Lines );
			ShowMenu( p, menu );
			return;
		}
		menu.Image = _config.Banner;
		menu.Text = _config.Text.Replace( "{player}", p.DisplayName );
		menu.Stats.Add( new PluginMenuStat { Label = "Players online", Value = $"{PlayerCount} / {MaxPlayers}", Icon = "group", Color = _config.Color } );
		menu.Stats.Add( new PluginMenuStat { Label = "You are here", Value = MapCell( p.WorldPosition ), Icon = "place" } );
		if ( HasPlugin( "Economy" ) )
			menu.Stats.Add( new PluginMenuStat { Label = "Balance", Value = CallPlugin( "Economy", "format", CallPlugin( "Economy", "balance", p.SteamId ) ), Icon = "payments", Color = _config.Color } );
		foreach ( var link in _config.Links )
			if ( link.Plugin == "" || HasPlugin( link.Plugin ) )
				menu.Buttons.Add( new PluginMenuButton { Label = link.Label, Tooltip = link.Text, Command = link.Command, Image = link.Image, Item = link.Item, Icon = link.Icon } );
		ShowMenu( p, menu );
	}
}
