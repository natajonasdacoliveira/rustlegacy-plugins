// Chat: a tag before the name of admins and VIPs in the public chat, a word filter and a mute, after Legacy's EasyChat
// and BlockedSystem. A player gets the tag of the first group of the list they are in (admins: the "admin" tag).
// Admins: /mute <player> [minutes] (60 by default), /unmute <player>. A muted player's lines do not go out, they are
// told for how long.
// The server's own emojis: put pictures in plugins/emojis/ (png, jpg, webp, gif), "pepe.png" is :pepe: in the chat, in its
// suggestions and in its emoji list. As many as you want: each one is only sent to who sees it. 64 KB and 256 pixels a side at
// most, 64 x 64 is enough. The folder is read again every 10 seconds, no restart needed.
// Install: copy this file into the server's data folder, plugins/Chat.cs. Settings: plugins/config/Chat.json (Tags:
// group, text, colour, icon and its tooltip, in order: Icon is a Material icon name, "star", or an https image from Imgur, Discord or
// GitHub; admins without one get the game's shield. BannedWords: replaced by stars, whatever their case).
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class ChatTag
{
	public string Group { get; set; } = "";
	public string Text { get; set; } = "";
	public string Color { get; set; } = "#ffffff";
	public string Icon { get; set; } = "";
	/// <summary>The icon's tooltip; empty: the text.</summary>
	public string Tooltip { get; set; } = "";
}

public class ChatConfig
{
	public List<ChatTag> Tags { get; set; } = new List<ChatTag>
	{
		new ChatTag { Group = "admin", Text = "[Admin]", Color = "#ff5a3c" },
		new ChatTag { Group = "vip", Text = "[VIP]", Color = "#ffd200", Icon = "star" },
	};
	public List<string> BannedWords { get; set; } = new List<string>();
}

public class ChatData
{
	/// <summary>SteamID → end of the mute, in unix seconds.</summary>
	public Dictionary<string, long> Muted { get; set; } = new Dictionary<string, long>();
}

public class Chat : RustPlugin
{
	ChatConfig _config;
	ChatData _data;

	public override void OnLoaded()
	{
		_config = LoadConfig<ChatConfig>();
		_data = LoadData<ChatData>();
		AddCommand( "mute", OnMute, "Mute a player in the public chat", true, "<player> [minutes]" );
		AddCommand( "unmute", OnUnmute, "Let a muted player talk again", true, "<player>" );
		foreach ( var p in Players ) Tag( p );
		Every( 30f, () => { foreach ( var p in Players ) Tag( p ); } );   // a player put in a group gets their tag
		AddEmojis( "emojis" );
		Every( 10f, () => AddEmojis( "emojis" ) );
	}

	public override void OnPlayerConnected( RustPlayer player ) => Tag( player );

	long Now() => DateTime.UtcNow.Ticks / 10_000_000;

	void Tag( RustPlayer p )
	{
		foreach ( var tag in _config.Tags )
		{
			if ( (tag.Group == "admin" && IsAdmin( p )) || InGroup( p.SteamId, tag.Group ) )
			{
				SetChatTag( p, tag.Text, tag.Color, tag.Icon, tag.Tooltip );
				return;
			}
		}
		SetChatTag( p, "" );
	}

	public override string OnPlayerChat( RustPlayer player, string message )
	{
		long until = 0;
		if ( _data.Muted.TryGetValue( player.SteamId, out until ) && until > Now() )
		{
			Reply( player, $"You are muted for {(until - Now() + 59) / 60} more min." );
			return "";
		}
		return Filter( message );
	}

	/// <summary>A muted player writes nowhere, and the words are filtered in the Team, Room and plugins' tabs too.</summary>
	public override string OnChannelChat( RustPlayer player, string channel, string message ) => OnPlayerChat( player, message );

	string Filter( string message )
	{
		foreach ( var word in _config.BannedWords )
		{
			if ( string.IsNullOrWhiteSpace( word ) ) continue;
			var at = message.IndexOf( word, StringComparison.OrdinalIgnoreCase );
			while ( at >= 0 )
			{
				message = message.Substring( 0, at ) + new string( '*', word.Length ) + message.Substring( at + word.Length );
				at = message.IndexOf( word, at + word.Length, StringComparison.OrdinalIgnoreCase );
			}
		}
		return message;
	}

	void OnMute( ChatCommand cmd )
	{
		// "/mute John Smith 30": a number at the end is the minutes, the rest the name
		int minutes = 60;
		var words = new List<string>( cmd.Args );
		string last = words.Count > 1 ? words[words.Count - 1] : "";
		if ( int.TryParse( last, out minutes ) ) words.RemoveAt( words.Count - 1 );
		else minutes = 60;
		if ( words.Count == 0 ) { Reply( cmd.Player, "Usage: /mute <player> [minutes]" ); return; }
		var target = FindPlayer( string.Join( " ", words ) );
		if ( target == null ) { Reply( cmd.Player, "No such player online: their name or SteamID." ); return; }
		_data.Muted[target.SteamId] = Now() + Math.Max( 1, minutes ) * 60L;
		SaveData( _data );
		Reply( cmd.Player, $"{target.DisplayName} is muted for {Math.Max( 1, minutes )} min." );
		Reply( target, $"An admin muted you for {Math.Max( 1, minutes )} min." );
	}

	void OnUnmute( ChatCommand cmd )
	{
		var who = string.Join( " ", cmd.Args );
		var target = who != "" ? FindPlayer( who ) : null;
		if ( !_data.Muted.Remove( target != null ? target.SteamId : who ) ) { Reply( cmd.Player, $"Usage: /unmute <player or SteamID>. {StillMuted()}" ); return; }
		SaveData( _data );
		Reply( cmd.Player, $"{(target != null ? target.DisplayName : who)} can talk again." );
		if ( target != null ) Reply( target, "You can talk again." );
	}

	/// <summary>A muted player who left has only their SteamID.</summary>
	string StillMuted()
	{
		var names = new List<string>();
		foreach ( var id in _data.Muted.Keys )
		{
			if ( _data.Muted[id] <= Now() ) continue;
			var online = FindPlayer( id );
			names.Add( online != null ? online.DisplayName : id );
		}
		return names.Count == 0 ? "Nobody is muted." : $"Muted: {string.Join( ", ", names )}.";
	}
}
