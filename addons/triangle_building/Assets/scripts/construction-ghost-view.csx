using RustLegacy;
using Sandbox;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "construction-ghost-view-local" ) ) existing.Destroy();
	var ghostView = Game.ActiveScene.CreateObject();
	ghostView.Name = "Construction Ghost View";
	ghostView.Tags.Add( "construction-ghost-view-local" );
	ghostView.NetworkMode = NetworkMode.Never;
	ghostView.Flags = GameObjectFlags.NotSaved;
	ghostView.Components.Create<ConstructionGhostView>();
}

public class ConstructionGhostView : Component
{
	const string GhostMaterial = "materials/ghost/ghost_deployable.vmat";
	double _nextUpdate;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || string.IsNullOrEmpty( player.PlacingTool ) || RealTime.NowDouble < _nextUpdate ) return;
		_nextUpdate = RealTime.NowDouble + 0.08d;

		foreach ( var ghost in Scene.GetAllComponents<PluginProp>() )
		{
			if ( ghost.Solid || (ghost.Plugin != "TriangleBuilding" && ghost.Plugin != "SnapAssist") || !Color.TryParse( ghost.Tint, out var tint ) ) continue;
			var renderer = ghost.Components.Get<ModelRenderer>();
			if ( renderer == null ) continue;
			if ( renderer.MaterialOverride?.Name != GhostMaterial ) renderer.MaterialOverride = Material.Load( GhostMaterial );
			var sceneObject = renderer.SceneObject;
			if ( sceneObject.IsValid() )
				sceneObject.Attributes.Set( "GhostColor", new Vector4( tint.r, tint.g, tint.b, tint.a ) );
		}
	}
}
