using System;
using RustLegacy;
using Sandbox;
using Sandbox.UI;

if ( Game.ActiveScene != null )
{
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "fps-counter-local" ) )
		existing.Destroy();

	var fpsObject = Game.ActiveScene.CreateObject();
	fpsObject.Name = "FPS Counter";
	fpsObject.Tags.Add( "fps-counter-local" );
	fpsObject.Flags = GameObjectFlags.DontDestroyOnLoad | GameObjectFlags.NotSaved;
	fpsObject.NetworkMode = NetworkMode.Never;

	var fpsScreen = fpsObject.Components.Create<ScreenPanel>();
	fpsScreen.ZIndex = 130;
	var fpsCounter = new LegacyFpsCounter();
	fpsCounter.Attach( fpsScreen );
}

public class LegacyFpsCounter
{
	const double SampleSeconds = 0.5d;
	ScreenPanel _screen;
	Label _label;
	double _sampleStart = -1d;
	int _frames;
	int _lastFps = -1;

	public void Attach( ScreenPanel screen )
	{
		_screen = screen;
		screen.OnComponentUpdate = Update;
		screen.OnComponentDestroy = Hide;
	}

	void Update()
	{
		if ( RustPlayer.Local == null || Game.IsPaused || Game.IsMainMenuVisible )
		{
			if ( _label != null ) Hide();
			return;
		}

		double now = RealTime.NowDouble;
		if ( _label == null || !_label.IsValid )
		{
			var root = _screen.GetPanel();
			if ( root == null ) return;
			_label = root.AddChild<Label>();
			_label.Text = "— FPS";
			_label.Style.Set( "position: absolute; top: 14px; right: 16px; padding: 4px 9px; " +
				"border-radius: 4px; background-color: #161a20d9; color: #edf2f6; " +
				"font-family: monospace; font-size: 15px; pointer-events: none;" );
			_sampleStart = now;
			_frames = 0;
			_lastFps = -1;
			return;
		}

		_frames++;
		double elapsed = now - _sampleStart;
		if ( elapsed < SampleSeconds ) return;

		int fps = (int)Math.Round( _frames / elapsed );
		if ( fps != _lastFps )
		{
			_label.Text = $"{fps} FPS";
			_lastFps = fps;
		}
		_sampleStart = now;
		_frames = 0;
	}

	void Hide()
	{
		if ( _label != null && _label.IsValid ) _label.Delete( true );
		_label = null;
	}
}
