// ChatPoll: example of a chat line to click. An admin types /poll Shall we wipe on Friday?: everyone gets the question in the chat with a
// Yes and a No button. Enter opens the chat, a click votes. A minute later the result comes the same way.
// Install: copy this file into the server's data folder, plugins/ChatPoll.cs. It does not come with the game.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class ChatPoll : RustPlugin
{
	public override string Description => "Example: a question in the chat, with buttons to answer. /poll <question> (admins)";

	const float Seconds = 60f;

	string _question = "";
	/// <summary>SteamID, then what they chose: the last click counts.</summary>
	Dictionary<string, string> _votes = new Dictionary<string, string>();

	public override void OnLoaded()
	{
		AddCommand( "poll", OnPoll, "Ask everyone a question", true, "<question>" );
		AddCommand( "answer", OnAnswer, "Answer the question in the chat", false, "yes | no" );
	}

	void OnPoll( ChatCommand cmd )
	{
		if ( _question != "" || cmd.Args.Length == 0 ) { Reply( cmd.Player, _question != "" ? "Wait for the end of this one." : "Usage: /poll <question>" ); return; }
		_question = string.Join( " ", cmd.Args );
		_votes.Clear();
		// what an admin types is plain text here: only Button and Link make something to click
		Broadcast( new PluginChat().Icon( "how_to_vote", "#ffcc00" ).Text( " " + _question + " ", "#ffffff", true )
			.Button( "Yes", "/answer yes", "thumb_up" ).Button( "No", "/answer no", "thumb_down", "", "#ff5a3c" ) );
		After( Seconds, Finish );
	}

	/// <summary>A click runs it, but anyone can type it too: checked like any command.</summary>
	void OnAnswer( ChatCommand cmd )
	{
		var answer = cmd.Arg( 0 );
		if ( _question == "" || (answer != "yes" && answer != "no") ) { Reply( cmd.Player, "There is no question to answer." ); return; }
		_votes[cmd.Player.SteamId] = answer;
		Reply( cmd.Player, new PluginChat().Text( $"You said {answer}. " ).Link( "Change", answer == "yes" ? "/answer no" : "/answer yes" ) );
	}

	void Finish()
	{
		var yes = 0;
		foreach ( var answer in _votes.Values ) if ( answer == "yes" ) yes++;
		Broadcast( new PluginChat().Text( _question + " " ).Text( $"{yes} yes", "#ccff00", true ).Text( ", " ).Text( $"{_votes.Count - yes} no", "#ff5a3c", true ) );
		_question = "";
	}
}
