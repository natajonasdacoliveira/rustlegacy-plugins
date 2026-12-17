using System;
using System.Collections.Generic;
using RustLegacy;
using Sandbox;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "building-plan-view-local" ) )
		if ( existing.Name == "Building Plan View" ) existing.Destroy();

	var planViewObject = Game.ActiveScene.CreateObject();
	planViewObject.Name = "Building Plan View";
	planViewObject.Tags.Add( "building-plan-view-local" );
	planViewObject.NetworkMode = NetworkMode.Never;
	planViewObject.Flags = GameObjectFlags.NotSaved;
	planViewObject.Components.Create<BuildingPlanView>();
}

public class BuildingPlanView : Component
{
	const float LeafWidth = 8.75f;
	const float SheetHeight = 10f;
	// The published view model provides the hands and idle pose.
	readonly StringToken _propBone = new StringToken( "hammer_handle" );
	SkinnedModelRenderer _hands;
	GameObject _firstLeaf;
	GameObject _secondLeaf;
	bool _held;

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		bool equipped = player != null && !player.IsDead && player.Inventory?.ActiveStack.Definition?.DisplayTitle == "Building Plan";
		if ( !equipped ) _held = false;

		var camera = Scene.Camera;
		if ( !equipped || PauseMenu.IsPaused || Game.IsPaused || Game.IsMainMenuVisible || camera == null
			|| (player.Controller.EyePosition - camera.WorldPosition).LengthSquared >= 576f )
		{
			SetVisible( false );
			return;
		}

		if ( _hands == null && !CreateView() ) return;
		_hands.GameObject.WorldPosition = camera.WorldPosition;
		_hands.GameObject.WorldRotation = camera.WorldRotation;
		SetVisible( true );
		if ( !_held )
		{
			_held = true;
			Play( "idle", true );
		}

		var rotation = camera.WorldRotation * Rotation.From( new Angles( 11f, 14f, 8f ) );
		var grip = camera.WorldPosition + camera.WorldRotation * new Vector3( 32f, -15f, -12f );
		if ( _hands.TryGetBoneTransformAnimation( _propBone, out var bone ) )
		{
			grip = bone.Position;
			var stowed = new Transform( camera.WorldPosition - camera.WorldRotation.Forward * 200f, bone.Rotation, Vector3.One * 0.001f );
			_hands.TrySetBoneTransform( _propBone, stowed );
		}
		_firstLeaf.WorldPosition = grip + rotation * new Vector3( 0.2f, -0.8f, -0.5f );
		_firstLeaf.WorldRotation = rotation;
		_secondLeaf.WorldPosition = _firstLeaf.WorldPosition + rotation * new Vector3( 0f, LeafWidth, 0f );
		_secondLeaf.WorldRotation = rotation;
	}

	void SetVisible( bool enabled )
	{
		if ( _hands == null || _hands.Enabled == enabled ) return;
		_hands.Enabled = enabled;
		_firstLeaf.Enabled = enabled;
		_secondLeaf.Enabled = enabled;
	}

	void Play( string name, bool loop )
	{
		var sequence = _hands.Sequence;
		sequence.Name = name;
		sequence.Looping = loop;
		sequence.Time = 0f;
	}

	bool CreateView()
	{
		var hammer = ItemVariants.Find( "buildingtools_hammer" );
		if ( hammer == null ) return false;
		var model = hammer.HeldViewModel;
		if ( model == null || model.IsError )
		{
			ItemVariants.LoadModels( hammer, false );
			model = hammer.HeldViewModel;
			if ( model == null || model.IsError ) return false;
		}
		string path = "ui/icons/legacy_construction/plan_sheet.png";
		if ( !FileSystem.Mounted.FileExists( path ) ) return false;
		var texture = Texture.Load( path );
		if ( texture == null || texture.IsError ) return false;
		var paper = Material.Load( "materials/default/white.vmat" ).CreateCopy( "building_plan_paper" );
		paper.Set( "g_tColor", texture );

		var arms = CreatePart( "Building Plan Hands" );
		_hands = arms.Components.Create<SkinnedModelRenderer>();
		_hands.UseAnimGraph = false;
		_hands.Model = model;
		_hands.RenderType = ModelRenderer.ShadowRenderType.Off;
		_firstLeaf = CreateLeaf( paper, "Building Plan Page", true );
		_secondLeaf = CreateLeaf( paper, "Building Plan Fold", false );
		return true;
	}

	GameObject CreatePart( string name )
	{
		var part = Scene.CreateObject();
		part.Name = name;
		part.SetParent( GameObject, false );
		part.NetworkMode = NetworkMode.Never;
		part.Flags = GameObjectFlags.NotSaved;
		return part;
	}

	GameObject CreateLeaf( Material paper, string name, bool nearHand )
	{
		float u0 = nearHand ? 1f : 0.5f;
		float u1 = nearHand ? 0.5f : 0f;
		var a = new Vector3( 0f, 0f, 0f );
		var b = new Vector3( 0f, LeafWidth, 0f );
		var c = new Vector3( 0f, LeafWidth, SheetHeight );
		var d = new Vector3( 0f, 0f, SheetHeight );
		var front = -Vector3.Forward;
		var back = Vector3.Forward;
		var tangent = Vector3.Left;
		var uvA = new Vector4( u0, 1f, 0f, 0f );
		var uvB = new Vector4( u1, 1f, 0f, 0f );
		var uvC = new Vector4( u1, 0f, 0f, 0f );
		var uvD = new Vector4( u0, 0f, 0f, 0f );
		var vertices = new List<Vertex>
		{
			new Vertex( a, front, tangent, uvA ), new Vertex( b, front, tangent, uvB ),
			new Vertex( c, front, tangent, uvC ), new Vertex( d, front, tangent, uvD ),
			new Vertex( a, back, tangent, uvA ), new Vertex( b, back, tangent, uvB ),
			new Vertex( c, back, tangent, uvC ), new Vertex( d, back, tangent, uvD )
		};
		var indices = new List<int> { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7 };
		var mesh = new Mesh( paper );
		mesh.CreateVertexBuffer( vertices.Count, Vertex.Layout, vertices );
		mesh.CreateIndexBuffer( indices.Count, indices );

		var part = CreatePart( name );
		var renderer = part.Components.Create<ModelRenderer>();
		renderer.Model = Model.Builder.AddMesh( mesh ).Create();
		renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		return part;
	}
}
