using System;
using System.Linq;
using RustLegacy;
using Sandbox;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var old in Game.ActiveScene.FindAllWithTag( "true-black-night-local" ) ) old.Destroy();
	var lighting = Game.ActiveScene.CreateObject();
	lighting.Name = "True Black Night";
	lighting.Flags = GameObjectFlags.NotSaved;
	lighting.NetworkMode = NetworkMode.Never;
	lighting.Tags.Add( "true-black-night-local" );
	lighting.Components.Create<TrueBlackNightLighting>();
}

public class TrueBlackNightLighting : Component
{
	const string EnabledKey = "TrueBlackNight.enabled\t";
	TimeOfDay _sky;
	float _nightAmbient;
	float _moonlight;
	float _skyExposure;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || !player.PluginBlocks.Any( block => block.StartsWith( EnabledKey ) ) )
		{
			Restore();
			return;
		}
		if ( _sky == null || !_sky.IsValid() )
		{
			_sky = Scene.GetAllComponents<TimeOfDay>().FirstOrDefault();
			if ( _sky == null ) return;
			_nightAmbient = _sky.NightAmbientIntensity;
			_moonlight = _sky.NightMoonLightIntensity;
			_skyExposure = _sky.SkyExposure;
		}
		_sky.NightAmbientIntensity = 0f;
		// The game stores a full moon near zero and a new moon at either end of the phase cycle.
		bool newMoon = _sky.IsNight && Math.Abs( _sky.MoonPhase ) >= 0.95f;
		_sky.NightMoonLightIntensity = newMoon ? 0f : _moonlight;
		_sky.SkyExposure = newMoon ? _skyExposure * Math.Clamp( Lightning.Flash * 6f, 0f, 1f ) : _skyExposure;
	}

	protected override void OnDestroy() => Restore();

	void Restore()
	{
		if ( _sky != null && _sky.IsValid() )
		{
			_sky.NightAmbientIntensity = _nightAmbient;
			_sky.NightMoonLightIntensity = _moonlight;
			_sky.SkyExposure = _skyExposure;
		}
		_sky = null;
	}
}
