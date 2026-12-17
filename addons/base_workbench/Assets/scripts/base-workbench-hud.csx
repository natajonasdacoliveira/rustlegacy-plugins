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
	Hud _hud;
	Panel _plaque;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || player.IsDead || PauseMenu.IsPaused ) { Hide(); return; }
		string coverage = null;
		foreach ( var block in player.PluginBlocks )
			if ( block.StartsWith( CoverageKey ) ) { coverage = block.Substring( CoverageKey.Length ); break; }
		if ( coverage == null || player.Crafting.NearWorkbenchForHud() ) { Hide(); return; }
		if ( _plaque != null && _plaque.IsValid && _plaque.Parent != null && _plaque.Parent.IsValid ) return;

		if ( _hud == null || !_hud.IsValid() )
			foreach ( var hud in Scene.GetAllComponents<Hud>() ) { _hud = hud; break; }
		if ( _hud?.Panel == null ) return;
		foreach ( var group in _hud.Panel.Children )
		{
			if ( !group.HasClass( "plaques" ) ) continue;
			var block = Json.Deserialize<PluginHudBlock>( coverage );
			_plaque = group.AddChild<Panel>( "plaque" );
			var icon = _plaque.AddChild<Panel>( "icon" );
			icon.Style.SetBackgroundImage( Texture.Load( "ui/legacy/gears.png" ) );
			var label = _plaque.AddChild<Label>();
			label.Text = block.Text;
			label.Style.Set( "color: #52ff24;" );
			break;
		}
	}

	void Hide()
	{
		if ( _plaque != null && _plaque.IsValid ) _plaque.Delete( true );
		_plaque = null;
	}

	protected override void OnDestroy() => Hide();
}
