using System.Collections.Generic;
using RustLegacy;

public class TrueBlackNight : RustPlugin
{
	public override string Description => "Remove nighttime ambient light and keep moonlight, lightning, and player lights.";

	public override void OnLoaded()
	{
		AddTranslations( "pt", new Dictionary<string, string> { [Description] = "Zere a luz ambiente à noite e mantenha lua, relâmpagos e luzes dos jogadores." } );
		// Older builds expose the dark-night mode under a different setting.
		if ( !SetSetting( "rl_dark_nights", 1f ) ) SetSetting( "rl_moonlit_nights", 1f );
		foreach ( var player in Players ) OnPlayerConnected( player );
	}

	public override void OnPlayerConnected( RustPlayer player ) =>
		SetHud( player, "enabled", new PluginHudBlock { Text = "1", Css = "display: none" } );

	public override void OnUnloaded()
	{
		foreach ( var player in Players ) RemoveHud( player, "enabled" );
	}
}
