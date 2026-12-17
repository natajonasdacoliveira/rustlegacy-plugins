// SnapAssist. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System;
using System.Collections.Generic;
using RustLegacy;

public class SnapAssistConfig
{
	public float CaptureRangeMeters { get; set; } = 2.5f;
	public float FoundationGroundMarginMeters { get; set; } = 0.6f;
	public float AlternateEdgeRangeMeters { get; set; } = 0.45f;
	public float MinimumFreePlacementGapMeters { get; set; } = 0.25f;
	public bool DefaultSnapEnabled { get; set; } = true;
	public int ToggleBindSlot { get; set; } = 3;
}

public class SnapAssist : RustPlugin
{
	SnapAssistConfig _config;
	Dictionary<string, bool> _preferences;
	const string PreferencesFile = "foundation-snap";
	public override string Description => "Toggle foundation snapping and find free nearby edges.";

	public override void OnLoaded()
	{
		_config = LoadConfig<SnapAssistConfig>() ?? new SnapAssistConfig();
		_preferences = LoadDataFile<Dictionary<string, bool>>( PreferencesFile ) ?? new Dictionary<string, bool>();
		AddTranslations( "pt", new Dictionary<string, string>
		{
			[Description] = "Alterna o encaixe de fundações e procura bordas livres próximas.",
			["Foundation snap on"] = "Encaixe de fundações ligado",
			["Foundation snap off"] = "Encaixe de fundações desligado",
			["Could not save your foundation snap setting."] = "Não foi possível salvar seu ajuste de encaixe."
		} );
		AddCommand( "snap", Toggle, Description, false, "[on|off]" );
		foreach ( var player in Players ) OnPlayerConnected( player );
	}

	public override void OnPlayerConnected( RustPlayer player )
	{
		bool planControls = CallPlugin( "BuildingTools", "radial-enabled" ) == "1";
		int slot = Math.Clamp( _config.ToggleBindSlot, 0, 4 );
		string status = Status( player );
		SetButton( player, "foundation-snap", status, "/snap", planControls ? 0 : slot );
		if ( planControls )
			SetHud( player, "foundation-snap", new PluginHudBlock { Text = $"{slot}|{status}", Css = "display: none" } );
		else RemoveHud( player, "foundation-snap" );
	}

	public override void OnUnloaded()
	{
		foreach ( var player in Players )
		{
			RemoveButton( player, "foundation-snap" );
			RemoveHud( player, "foundation-snap" );
		}
	}

	bool Enabled( string steamId ) => _preferences.TryGetValue( steamId, out var enabled ) ? enabled : _config.DefaultSnapEnabled;
	string Status( RustPlayer player ) => Enabled( player.SteamId ) ? T( player, "Foundation snap on" ) : T( player, "Foundation snap off" );
	float CaptureRange() => Math.Clamp( _config.CaptureRangeMeters, 0.25f, 3f ) * 39.3701f;

	void Toggle( ChatCommand command )
	{
		var player = command.Player;
		if ( player == null ) return;
		var mode = command.Arg( 0 );
		bool fromPlan = mode == "plan";
		if ( fromPlan && CallPlugin( "BuildingTools", "holds-plan", player.SteamId ) != "1" ) return;
		if ( !string.IsNullOrEmpty( mode ) && mode != "on" && mode != "off" && !fromPlan ) return;
		bool previous = Enabled( player.SteamId );
		bool next = string.IsNullOrEmpty( mode ) || fromPlan ? !previous : mode == "on";
		if ( previous != next )
		{
			_preferences[player.SteamId] = next;
			if ( !SaveDataFile( PreferencesFile, _preferences ) )
			{
				_preferences[player.SteamId] = previous;
				Reply( player, T( player, "Could not save your foundation snap setting." ) );
				return;
			}
			OnPlayerConnected( player );
		}
		if ( !fromPlan ) Notify( player, new PluginNotice { Text = Status( player ), Icon = "construction", Seconds = 2f } );
	}

	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "foundation-free-gap" && args.Length == 1 && !Enabled( args[0] ) )
			return (Math.Clamp( _config.MinimumFreePlacementGapMeters, 0f, 2f ) * 39.3701f).ToString();
		if ( method == "foundation-capture-range" ) return CaptureRange().ToString();
		if ( method == "foundation-ground-margin" ) return (Math.Clamp( _config.FoundationGroundMarginMeters, 0f, 1.5f ) * 39.3701f).ToString();
		if ( method != "foundation-edges" || args.Length < 3 || args.Length > 4 ) return null;
		float capture = CaptureRange();
		float tolerance = Math.Clamp( _config.AlternateEdgeRangeMeters, 0f, 1f ) * 39.3701f;
		var ranked = new List<int>();
		var distance = new float[args.Length];
		for ( int i = 0; i < args.Length; i++ )
		{
			if ( !float.TryParse( args[i], out var parsed ) || parsed > capture ) continue;
			distance[i] = parsed;
			int before = ranked.FindIndex( edge => distance[i] < distance[edge] );
			if ( before < 0 ) ranked.Add( i );
			else ranked.Insert( before, i );
		}
		if ( ranked.Count == 0 ) return "";
		float nearest = distance[ranked[0]];
		ranked.RemoveAll( edge => distance[edge] > nearest + tolerance );
		return string.Join( ",", ranked );
	}
}
