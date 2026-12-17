using System;
using System.Linq;
using RustLegacy;
using Sandbox;
using Sandbox.Rendering;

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
	const string ShadowShader = "shaders/true_black_night/shadow_floor.shader";
	const float MoonlitBlackPoint = 0.003f;
	const float MoonlessBlackPoint = 0.012f;
	TimeOfDay _sky;
	float _nightAmbient;
	float _moonlight;
	float _skyExposure;
	CameraComponent _camera;
	CommandList _shadowPass;
	Material _shadowMaterial;
	float _blackPoint;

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
		bool night = _sky.IsNight;
		float phase = Math.Clamp( Math.Abs( _sky.MoonPhase ), 0f, 1f );
		bool newMoon = night && phase >= 0.95f;
		_sky.NightMoonLightIntensity = newMoon ? 0f : _moonlight;
		float flash = night ? Math.Clamp( Lightning.Flash * 6f, 0f, 1f ) : 0f;
		_sky.SkyExposure = newMoon ? _skyExposure * flash : _skyExposure;
		float blackPoint = (MoonlitBlackPoint + (MoonlessBlackPoint - MoonlitBlackPoint) * phase) * (1f - flash);
		UpdateShadowPass( night ? blackPoint : 0f );
	}

	protected override void OnDestroy() => Restore();

	void UpdateShadowPass( float blackPoint )
	{
		var camera = Scene.Camera;
		if ( camera == null || !camera.IsValid() || blackPoint <= 0f )
		{
			RemoveShadowPass();
			return;
		}
		_shadowMaterial ??= Material.FromShader( ShadowShader );
		if ( _shadowMaterial == null || _shadowMaterial.IsError ) return;
		if ( _camera == camera && _shadowPass != null && Math.Abs( _blackPoint - blackPoint ) < 0.00001f ) return;

		var pass = new CommandList( "True Black Night" );
		pass.Attributes.GrabFrameTexture( "ColorBuffer" );
		pass.Attributes.Set( "BlackPoint", blackPoint );
		pass.Blit( _shadowMaterial );

		RemoveShadowPass();
		_camera = camera;
		_shadowPass = pass;
		_blackPoint = blackPoint;
		camera.AddCommandList( pass, Stage.AfterPostProcess, 200 );
	}

	void RemoveShadowPass()
	{
		if ( _shadowPass != null && _camera != null && _camera.IsValid() )
			_camera.RemoveCommandList( _shadowPass, Stage.AfterPostProcess );
		_camera = null;
		_shadowPass = null;
	}

	void Restore()
	{
		RemoveShadowPass();
		if ( _sky != null && _sky.IsValid() )
		{
			_sky.NightAmbientIntensity = _nightAmbient;
			_sky.NightMoonLightIntensity = _moonlight;
			_sky.SkyExposure = _skyExposure;
		}
		_sky = null;
	}
}
