using System;
using System.Collections.Generic;
using RustLegacy;

public class SnapAssistConfig
{
	public float CaptureRangeMeters { get; set; } = 1.1f;
	public float AlternateEdgeRangeMeters { get; set; } = 0.45f;
}

public class SnapAssist : RustPlugin
{
	SnapAssistConfig _config;
	public override string Description => "Help the construction plan find a free nearby foundation edge.";

	public override void OnLoaded()
	{
		_config = LoadConfig<SnapAssistConfig>() ?? new SnapAssistConfig();
		AddTranslations( "pt", new Dictionary<string, string> { [Description] = "Ajuda o plano a achar uma borda livre da fundação." } );
	}

	public override string OnPluginCall( string method, string[] args )
	{
		if ( method != "foundation-edges" || args.Length < 3 || args.Length > 4 ) return null;
		float capture = Math.Clamp( _config.CaptureRangeMeters, 0.25f, 2f ) * 39.3701f;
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
