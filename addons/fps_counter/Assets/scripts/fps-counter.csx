using System;
using System.Linq;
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
	const string DefaultPosition = "top-right";
	ScreenPanel _screen;
	PauseMenu _pause;
	Label _counter;
	Panel _settings;
	Popup _picker;
	string _preferenceFile;
	string _display;
	string _position;
	double _sampleStart;
	int _frames;
	int _fps;

	protected override void OnStart()
	{
		_screen = Components.Get<ScreenPanel>();
	}

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || Game.IsMainMenuVisible )
		{
			HideSettings();
			HideCounter();
			return;
		}

		string preference = $"legacy-performance-counter-{player.SteamId}.txt";
		if ( _preferenceFile != preference )
		{
			HideSettings();
			_preferenceFile = preference;
			string[] saved = FileSystem.Data.FileExists( preference ) ? FileSystem.Data.ReadAllText( preference ).Trim().Split( '|' ) : new[] { "fps" };
			_display = saved[0] == "ping" || saved[0] == "both" || saved[0] == "off" ? saved[0] : "fps";
			_position = saved.Length == 2 && (saved[1] == "top-left" || saved[1] == "bottom-left" || saved[1] == "bottom-right") ? saved[1] : DefaultPosition;
		}
		if ( PauseMenu.IsPaused )
		{
			UpdateSettings();
			HideCounter();
			return;
		}
		HideSettings();
		if ( _display == "off" || Game.IsPaused )
		{
			HideCounter();
			return;
		}

		double now = RealTime.NowDouble;
		if ( _counter == null || !_counter.IsValid )
		{
			var root = _screen.GetPanel();
			if ( root == null ) return;
			_counter = root.AddChild<Label>( "legacy-performance-readout" );
			_counter.Style.Set( "position: absolute; padding: 4px 9px; " +
				"border-radius: 4px; background-color: #161a20d9; color: #edf2f6; " +
				"font-family: monospace; font-size: 15px; pointer-events: none;" );
			bool left = _position.EndsWith( "left" );
			bool top = _position.StartsWith( "top" );
			_counter.Style.Set( (left ? "left: 16px;" : "right: 16px;") + (top ? "top: 14px;" : "bottom: 110px;") );
			_sampleStart = now;
			_frames = 0;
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

	void UpdateSettings()
	{
		if ( _pause == null || !_pause.IsValid() ) _pause = Scene.GetAllComponents<PauseMenu>().FirstOrDefault();
		var scale = _pause?.Panel?.Descendants.FirstOrDefault( panel => panel.HasClass( "pv-uiscale" ) && panel.IsVisible );
		var column = scale?.Parent;
		if ( _settings?.IsValid == true && _settings.Parent == column ) return;
		HideSettings();
		if ( column == null ) return;

		_settings = column.AddChild<Panel>( "row legacy-performance-settings" );
		_settings.Style.Set( "flex-direction: row; align-items: center; gap: 6px; min-height: 32px;" );
		var label = _settings.AddChild<Label>( "label name" );
		label.Text = Local( "Performance HUD", "Medidor de desempenho" );
		label.Style.Set( "width: 153px; flex-shrink: 0; font-size: 16px;" );
		AddSelector( "performance-mode", 86, _display, value => _display = value,
			new[] { "fps", "ping", "both", "off" }, new[] { "FPS", "Ping", Local( "Both", "Ambos" ), Local( "Off", "Oculto" ) } );
		AddSelector( "performance-position", 153, _position, value => _position = value,
			new[] { "top-left", "top-right", "bottom-left", "bottom-right" }, new[] {
				Local( "Top left", "Superior esquerdo" ), Local( "Top right", "Superior direito" ),
				Local( "Bottom left", "Inferior esquerdo" ), Local( "Bottom right", "Inferior direito" ) } );
	}

	void AddSelector( string css, int width, string current, Action<string> select, string[] values, string[] titles )
	{
		var selector = _settings.AddChild<Button>( css );
		selector.FocusOnClick = false;
		selector.Text = titles[Array.IndexOf( values, current )] + " ▾";
		selector.Style.Set( $"position: relative; width: {width}px; height: 28px; padding: 0px 8px; align-items: center; " +
			"background-color: #292726; color: white; border: 1px solid #12100f; font-size: 15px; pointer-events: all; cursor: pointer;" );
		selector.AddEventListener( "onclick", e =>
		{
			e.StopPropagation();
			ClosePicker();
			_picker = new Popup( selector, Popup.PositionMode.BelowStretch, 3f );
			_picker.CloseWhenParentIsHidden = true;
			for ( int i = 0; i < values.Length; i++ )
			{
				string value = values[i];
				string title = titles[i];
				var item = _picker.AddOption( title, () =>
				{
					select( value );
					selector.Text = title + " ▾";
					FileSystem.Data.WriteAllText( _preferenceFile, $"{_display}|{_position}" );
				} );
				item.AddClass( $"{css}-{value}" );
			}
		} );
	}

	void ClosePicker()
	{
		if ( _picker?.IsValid == true ) _picker.Delete( true );
		_picker = null;
	}

	void UpdateText()
	{
		string fps = _fps > 0 ? $"{_fps} FPS" : "— FPS";
		float? latency = Networking.IsHost ? 0f : Connection.Host?.Ping;
		string ping = latency.HasValue ? $"{Math.Max( 0, (int)Math.Round( latency.Value ) )} ms" : "— ms";
		string text = _display == "ping" ? ping : _display == "both" ? $"{fps} · {ping}" : fps;
		if ( _counter.Text != text ) _counter.Text = text;
	}

	string Local( string english, string portuguese ) => Lang.Code?.StartsWith( "pt", StringComparison.OrdinalIgnoreCase ) == true ? portuguese : english;

	protected override void OnDestroy()
	{
		HideSettings();
		HideCounter();
	}

	void HideSettings()
	{
		ClosePicker();
		if ( _settings?.IsValid == true ) _settings.Delete( true );
		_settings = null;
	}

	void HideCounter()
	{
		if ( _counter != null && _counter.IsValid ) _counter.Delete( true );
		_counter = null;
	}
}
