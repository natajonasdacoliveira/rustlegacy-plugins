using System.Collections.Generic;
using RustLegacy;
using Sandbox;
using Sandbox.UI;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "triangle-building-icons-local" ) ) existing.Destroy();
	var iconClient = Game.ActiveScene.CreateObject();
	iconClient.Name = "TriangleBuilding Icons";
	iconClient.Tags.Add( "triangle-building-icons-local" );
	iconClient.NetworkMode = NetworkMode.Never;
	iconClient.Flags = GameObjectFlags.NotSaved;
	iconClient.Components.Create<TriangleBuildingIcons>();
}

public class TriangleBuildingIcons : Component
{
	const string Directory = "legacy_construction/";
	readonly Dictionary<string, string> _icons = new Dictionary<string, string>
	{
		["trianglebuilding_piece_1"] = "triangle_foundation",
		["trianglebuilding_piece_2"] = "triangle_roof",
		["trianglebuilding_piece_3"] = "triangle_metal_foundation",
		["trianglebuilding_piece_4"] = "triangle_metal_roof"
	};
	int _revision = -1;

	protected override void OnUpdate()
	{
		if ( _revision == ItemVariants.Revision ) return;
		_revision = ItemVariants.Revision;
		bool changed = false;
		foreach ( var pair in _icons )
		{
			var item = ItemVariants.Find( pair.Key );
			string icon = Directory + pair.Value;
			if ( item == null || item.IconName == icon || !FileSystem.Mounted.FileExists( $"ui/icons/{icon}.png" ) ) continue;
			item.IconName = icon;
			changed = true;
		}
		if ( changed )
			foreach ( var component in Scene.GetAllComponents<PanelComponent>() ) RefreshIcons( component.Panel );
	}

	void RefreshIcons( Panel panel )
	{
		if ( panel == null ) return;
		if ( panel is ItemIcon item && item.Stack.Definition?.IconName?.StartsWith( Directory ) == true ) item.StateHasChanged();
		foreach ( var child in panel.Children ) RefreshIcons( child );
	}
}
