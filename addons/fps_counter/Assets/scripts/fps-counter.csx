using System;
using System.Collections.Generic;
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
	ScreenPanel _screen;
	InventoryScreen _inventory;
	Label _counter;
	Panel _settings;
	Panel _inventoryRoot;
	readonly Dictionary<string, Button> _modes = new Dictionary<string, Button>();
	string _preferenceFile;
	string _display;
	double _sampleStart;
	int _frames;
	int _fps;
	bool _inventoryPosition;

	protected override void OnStart()
	{
		_screen = Components.Get<ScreenPanel>();
	}

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || PauseMenu.IsPaused || Game.IsPaused || Game.IsMainMenuVisible )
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
			string saved = FileSystem.Data.FileExists( preference ) ? FileSystem.Data.ReadAllText( preference ).Trim() : "fps";
			_display = saved == "ping" || saved == "both" || saved == "off" ? saved : "fps";
		}
		if ( _inventory == null || !_inventory.IsValid() ) _inventory = Scene.GetAllComponents<InventoryScreen>().FirstOrDefault();
		bool inventoryOpen = _inventory?.Open == true && _inventory.Panel != null;
		if ( inventoryOpen ) EnsureSettings( _inventory.Panel );
		else HideSettings();
		if ( _display == "off" )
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
			_counter.Style.Set( "position: absolute; top: 14px; right: 16px; padding: 4px 9px; " +
				"border-radius: 4px; background-color: #161a20d9; color: #edf2f6; " +
				"font-family: monospace; font-size: 15px; pointer-events: none;" );
			_sampleStart = now;
			_frames = 0;
			_inventoryPosition = false;
			UpdateText();
		}
		if ( inventoryOpen != _inventoryPosition )
		{
			_inventoryPosition = inventoryOpen;
			_counter.Style.Set( inventoryOpen ? "top: 42px;" : "top: 14px;" );
		}

		_frames++;
		double elapsed = now - _sampleStart;
		if ( elapsed < SampleSeconds ) return;

		_fps = (int)Math.Round( _frames / elapsed );
		_sampleStart = now;
		_frames = 0;
		UpdateText();
	}

	void EnsureSettings( Panel root )
	{
		if ( _settings?.IsValid == true && _inventoryRoot == root ) return;
		HideSettings();
		var slot = root.Descendants.OfType<RposCell>().FirstOrDefault( cell => cell.Owner == _inventory && cell.Ref.Box == InventoryScreen.Box.Inv && cell.Ref.Slot == 0 );
		if ( slot == null ) return;
		var bar = slot.Parent.Children.FirstOrDefault( panel => panel.HasClass( "client-inventory-tools" ) );
		if ( bar == null )
		{
			bar = slot.Parent.AddChild<Panel>( "client-inventory-tools" );
			bar.Style.Set( "position: absolute; right: 19px; top: 12px; height: 28px; flex-direction: row; gap: 10px; pointer-events: none;" );
		}
		_inventoryRoot = root;
		_settings = bar.AddChild<Panel>( "legacy-performance-settings" );
		_settings.Style.Set( "flex-direction: row; flex-shrink: 0; align-items: center; gap: 2px; pointer-events: none;" );
		var label = _settings.AddChild<Label>();
		label.Text = "HUD";
		label.Style.Set( "padding: 0px 5px; font-size: 14px; color: #eee8dd;" );
		AddMode( "fps", "FPS" );
		AddMode( "ping", "Ping" );
		AddMode( "both", Local( "Both", "Ambos" ) );
		AddMode( "off", Local( "Off", "Oculto" ) );
		PaintModes();
	}

	void AddMode( string mode, string text )
	{
		var button = _settings.AddChild<Button>( "performance-mode-" + mode );
		button.Text = text;
		button.FocusOnClick = false;
		button.Style.Set( "position: relative; flex-shrink: 0; height: 26px; padding: 0px 8px; align-items: center; border-radius: 2px; " +
			"font-size: 14px; pointer-events: all; cursor: pointer;" );
		button.AddEventListener( "onclick", e =>
		{
			e.StopPropagation();
			if ( _display == mode ) return;
			_display = mode;
			FileSystem.Data.WriteAllText( _preferenceFile, mode );
			PaintModes();
			if ( mode == "off" ) HideCounter();
			else if ( _counter?.IsValid == true ) UpdateText();
		} );
		_modes.Add( mode, button );
	}

	void PaintModes()
	{
		foreach ( var mode in _modes )
			mode.Value.Style.Set( mode.Key == _display ? "background-color: #c5ce9f; color: #201f19;" : "background-color: #403c38; color: #eee8dd;" );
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
		if ( _settings?.IsValid == true )
		{
			var bar = _settings.Parent;
			_settings.Delete( true );
			if ( bar?.IsValid == true && bar.ChildrenCount == 0 ) bar.Delete( true );
		}
		_settings = null;
		_inventoryRoot = null;
		_modes.Clear();
	}

	void HideCounter()
	{
		if ( _counter != null && _counter.IsValid ) _counter.Delete( true );
		_counter = null;
	}
}
