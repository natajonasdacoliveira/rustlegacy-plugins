// ActionWheel. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System.Collections.Generic;
using RustLegacy;

public class ActionWheel : RustPlugin
{
	public override string Description => "Use your native hold-to-interact actions from a radial menu.";

	public override void OnLoaded()
	{
		AddTranslations( "pt", new Dictionary<string, string>
		{
			[Description] = "Use as ações nativas de interação em uma roda."
		} );
		foreach ( var player in Players ) OnPlayerConnected( player );
	}

	public override void OnPlayerConnected( RustPlayer player )
	{
		SetHud( player, "enabled", new PluginHudBlock { Text = "1", Css = "display: none" } );
	}

	public override void OnUnloaded()
	{
		foreach ( var player in Players ) RemoveHud( player, "enabled" );
	}
}
