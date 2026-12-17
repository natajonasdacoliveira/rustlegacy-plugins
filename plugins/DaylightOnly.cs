// DaylightOnly. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using RustLegacy;
using Sandbox;

public class DaylightOnly : RustPlugin
{
	TimeOfDay _clock;
	float _previousScale;

	public override string Description => "Mantém o lobby ao meio-dia enquanto o plugin estiver ativo.";

	public override void OnLoaded()
	{
		FreezeClock();
		Every( 1f, FreezeClock );
	}

	void FreezeClock()
	{
		if ( _clock != null && _clock.IsValid() ) return;
		var scene = Game.ActiveScene;
		if ( scene == null ) return;
		foreach ( var clock in scene.GetAllComponents<TimeOfDay>() )
		{
			_clock = clock;
			_previousScale = clock.TimeScale;
			SetHour( 12f );
			clock.SetTimeScale( 0f );
			return;
		}
	}

	public override void OnUnloaded()
	{
		if ( _clock != null && _clock.IsValid() && _clock.TimeScale == 0f )
			_clock.SetTimeScale( _previousScale );
	}
}
