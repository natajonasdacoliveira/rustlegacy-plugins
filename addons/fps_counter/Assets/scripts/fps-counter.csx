using System;
using RustLegacy;
using Sandbox;
using Sandbox.UI;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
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
	fpsObject.Components.Create<LegacyFpsCounter>();
}

public class LegacyFpsCounter : Component
{
	const double SampleSeconds = 0.5d;
	ScreenPanel _screen;
	InventoryScreen _inventory;
	Button _counter;
	string _preferenceFile;
	string _display;
	double _sampleStart;
	int _frames;
	int _fps;
	bool _canChange;

	protected override void OnStart()
	{
		_screen = Components.Get<ScreenPanel>();
	}

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || PauseMenu.IsPaused || Game.IsPaused || Game.IsMainMenuVisible )
		{
			if ( _counter != null ) Hide();
			return;
		}

		double now = RealTime.NowDouble;
		if ( _counter == null || !_counter.IsValid )
		{
			var root = _screen.GetPanel();
			if ( root == null ) return;
			string preference = $"legacy-performance-counter-{player.SteamId}.txt";
			if ( _preferenceFile != preference )
			{
				_preferenceFile = preference;
				_display = FileSystem.Data.FileExists( preference ) ? FileSystem.Data.ReadAllText( preference ) : "fps";
			}
			_counter = root.AddChild<Button>();
			_counter.FocusOnClick = false;
			_counter.Style.Set( "position: absolute; top: 14px; right: 16px; padding: 4px 9px; " +
				"border-radius: 4px; background-color: #161a20d9; color: #edf2f6; " +
				"font-family: monospace; font-size: 15px; pointer-events: none;" );
			_counter.AddEventListener( "onclick", e =>
			{
				if ( !_canChange ) return;
				e.StopPropagation();
				CycleDisplay();
			} );
			_sampleStart = now;
			_frames = 0;
			_fps = 0;
			_canChange = false;
			UpdateText();
		}

		if ( _inventory == null || !_inventory.IsValid() )
			foreach ( var inventory in Scene.GetAllComponents<InventoryScreen>() )
			{
				_inventory = inventory;
				break;
			}
		bool canChange = _inventory != null && _inventory.IsValid() && _inventory.Open && Mouse.Visible;
		if ( canChange != _canChange )
		{
			_canChange = canChange;
			_counter.Style.Set( _canChange ? "pointer-events: all; cursor: pointer;" : "pointer-events: none;" );
			UpdateText();
		}

		_frames++;
		double elapsed = now - _sampleStart;
		if ( elapsed < SampleSeconds ) return;

		_fps = (int)Math.Round( _frames / elapsed );
		_sampleStart = now;
		_frames = 0;
		UpdateText();
	}

	void CycleDisplay()
	{
		_display = _display == "fps" ? "ping" : _display == "ping" ? "both" : "fps";
		FileSystem.Data.WriteAllText( _preferenceFile, _display );
		UpdateText();
	}

	void UpdateText()
	{
		string fps = _fps > 0 ? $"{_fps} FPS" : "— FPS";
		float? latency = Networking.IsHost ? 0f : Connection.Host?.Ping;
		string ping = latency.HasValue ? $"{Math.Max( 0, (int)Math.Round( latency.Value ) )} ms" : "— ms";
		string text = _display == "ping" ? ping : _display == "both" ? $"{fps} · {ping}" : fps;
		if ( _canChange ) text += " ▾";
		if ( _counter.Text != text ) _counter.Text = text;
	}

	protected override void OnDestroy() => Hide();

	void Hide()
	{
		if ( _counter != null && _counter.IsValid ) _counter.Delete( true );
		_counter = null;
	}
}
