using System.Linq;
using RustLegacy;
using Sandbox;
using Sandbox.UI;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "base-workbench-hud-local" ) ) existing.Destroy();
	var workbenchHud = Game.ActiveScene.CreateObject();
	workbenchHud.Name = "BaseWorkbench HUD";
	workbenchHud.Flags = GameObjectFlags.NotSaved;
	workbenchHud.NetworkMode = NetworkMode.Never;
	workbenchHud.Tags.Add( "base-workbench-hud-local" );
	workbenchHud.Components.Create<BaseWorkbenchStatus>();
}

public class BaseWorkbenchStatus : Component
{
	const string CoverageKey = "BaseWorkbench.coverage\t";
	const string BlockedKey = "BaseWorkbench.blocked\t";
	const string PlaqueClass = "base-workbench-coverage";
	Hud _hud;
	Panel _plaque;
	Panel _hiddenNative;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || player.IsDead || PauseMenu.IsPaused ) { Hide(); RestoreNative(); return; }
		string coverage = null;
		bool blocked = false;
		foreach ( var block in player.PluginBlocks )
		{
			if ( block.StartsWith( CoverageKey ) ) coverage = block.Substring( CoverageKey.Length );
			else if ( block.StartsWith( BlockedKey ) ) blocked = true;
		}

		if ( _hud == null || !_hud.IsValid() )
			foreach ( var hud in Scene.GetAllComponents<Hud>() ) { _hud = hud; break; }
		if ( _hud?.Panel == null ) { Hide(); RestoreNative(); return; }
		foreach ( var group in _hud.Panel.Children )
		{
			if ( !group.HasClass( "plaques" ) ) continue;
			var native = NativePlaque( group );
			if ( !blocked || native != _hiddenNative ) RestoreNative();
			if ( blocked )
			{
				Hide();
				if ( native != null && _hiddenNative == null )
				{
					_hiddenNative = native;
					native.Style.Set( "display: none;" );
				}
				return;
			}
			if ( coverage == null || native != null || player.Crafting.NearWorkbenchForHud() ) { Hide(); return; }
			if ( _plaque != null && _plaque.IsValid && _plaque.Parent == group ) return;
			Hide();
			var block = Json.Deserialize<PluginHudBlock>( coverage );
			_plaque = group.AddChild<Panel>( "plaque" );
			_plaque.AddClass( PlaqueClass );
			var icon = _plaque.AddChild<Panel>( "icon" );
			icon.Style.SetBackgroundImage( Texture.Load( "ui/legacy/gears.png" ) );
			var label = _plaque.AddChild<Label>();
			label.Text = block.Text;
			label.Style.Set( "color: #52ff24;" );
			break;
		}
	}

	Panel NativePlaque( Panel group )
	{
		string localized = Lang.Msg( "WORKBENCH" );
		Panel native = null;
		foreach ( var plaque in group.Children.ToArray() )
		{
			if ( plaque.HasClass( PlaqueClass ) )
			{
				if ( plaque != _plaque ) plaque.Delete( true );
				continue;
			}
			if ( native != null || !plaque.HasClass( "plaque" ) ) continue;
			foreach ( var child in plaque.Children )
				if ( child is Label label && (label.Text == localized || label.Text == "WORKBENCH" || label.Text == "BANCADA") )
					native = plaque;
		}
		return native;
	}

	void RestoreNative()
	{
		if ( _hiddenNative != null && _hiddenNative.IsValid ) _hiddenNative.Style.Set( "display: flex;" );
		_hiddenNative = null;
	}

	void Hide()
	{
		if ( _plaque != null && _plaque.IsValid ) _plaque.Delete( true );
		_plaque = null;
	}

	protected override void OnDestroy()
	{
		Hide();
		RestoreNative();
	}
}
