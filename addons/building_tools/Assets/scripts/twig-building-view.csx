using System;
using System.Collections.Generic;
using System.Linq;
using RustLegacy;
using Sandbox;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "twig-building-view-local" ) )
		existing.Destroy();
	foreach ( var existing in Game.ActiveScene.FindAllWithTag( "twig-building-local-render" ) )
	{
		var stock = existing.Parent?.Components.Get<ModelRenderer>();
		if ( stock != null )
		{
			stock.Enabled = true;
			stock.RenderType = ModelRenderer.ShadowRenderType.On;
		}
		existing.Destroy();
	}

	var twigViewObject = Game.ActiveScene.CreateObject();
	twigViewObject.Name = "Twig Building View";
	twigViewObject.Tags.Add( "twig-building-view-local" );
	twigViewObject.NetworkMode = NetworkMode.Never;
	twigViewObject.Flags = GameObjectFlags.NotSaved;
	twigViewObject.Components.Create<TwigBuildingView>();
}

public class TwigBuildingVisual
{
	public PluginProp Piece { get; set; }
	public ModelRenderer Stock { get; set; }
	public ModelRenderer.ShadowRenderType StockShadows { get; set; }
	public GameObject Branches { get; set; }
}

public class TwigBuildingView : Component
{
	const float HalfEdge = 98.425f;
	const float InnerRadius = 56.8257f;
	readonly List<TwigBuildingVisual> _visuals = new List<TwigBuildingVisual>();
	readonly Dictionary<string, Model> _models = new Dictionary<string, Model>();
	readonly Dictionary<int, Texture> _thumbnails = new Dictionary<int, Texture>();
	readonly List<string> _thumbnailAssets = new List<string>
	{
		"Wood Foundation", "Wood Wall", "Wood Doorway", "Wood Window", "Wood Pillar", "Wood Ceiling", "Wood Stairs", "Wood Ramp",
		"models/triangular_building/foundation.vmdl", "models/triangular_building/roof.vmdl"
	};
	int _thumbnailIndex;
	Material _legacyWood;
	double _nextUpdate;

	protected override void OnUpdate()
	{
		if ( RealTime.NowDouble < _nextUpdate ) return;
		_nextUpdate = RealTime.NowDouble + 0.16d;
		if ( _legacyWood == null )
		{
			var material = Material.Load( "models/legacy/_shared/materials/wood_planks_02.vmat" );
			if ( material == null || material.IsError ) return;
			_legacyWood = material;
			Game.Scripting.Globals.Set<Dictionary<int, Texture>>( "rustlegacy.buildingtools.twig-icons", _thumbnails );
		}
		WarmThumbnail();

		for ( int i = _visuals.Count - 1; i >= 0; i-- )
		{
			var visual = _visuals[i];
			if ( IsTwig( visual.Piece ) && visual.Branches.IsValid() && visual.Stock.IsValid() )
			{
				if ( visual.Stock.RenderType != ModelRenderer.ShadowRenderType.ShadowsOnly )
					visual.Stock.RenderType = ModelRenderer.ShadowRenderType.ShadowsOnly;
				continue;
			}
			Restore( visual );
			_visuals.RemoveAt( i );
		}

		foreach ( var prop in Scene.GetAllComponents<PluginProp>() )
		{
			if ( !IsTwig( prop ) || _visuals.Exists( visual => visual.Piece == prop ) ) continue;
			var stock = prop.Components.Get<ModelRenderer>();
			if ( stock == null || stock.Model == null || stock.Model.IsError || !stock.Enabled ) continue;
			var replacement = GetModel( prop.Asset );

			var branches = Scene.CreateObject();
			branches.Name = "Twig " + prop.Asset;
			branches.NetworkMode = NetworkMode.Never;
			branches.Tags.Add( "twig-building-local-render" );
			branches.Flags = GameObjectFlags.NotSaved;
			branches.SetParent( prop.GameObject, false );
			branches.LocalTransform = new Transform( Vector3.Zero, Rotation.Identity, Vector3.One );
			var renderer = branches.Components.Create<ModelRenderer>();
			renderer.Model = replacement ?? stock.Model;
			if ( replacement == null ) renderer.MaterialOverride = _legacyWood;
			renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
			_visuals.Add( new TwigBuildingVisual { Piece = prop, Stock = stock, Branches = branches, StockShadows = stock.RenderType } );
			stock.RenderType = ModelRenderer.ShadowRenderType.ShadowsOnly;
		}
	}

	Model GetModel( string asset )
	{
		if ( !_models.TryGetValue( asset, out var model ) )
		{
			model = MakeModel( asset );
			_models[asset] = model;
		}
		return model;
	}

	void WarmThumbnail()
	{
		if ( _thumbnailIndex >= _thumbnailAssets.Count ) return;
		int index = _thumbnailIndex++;
		var entry = _thumbnailAssets[index];
		string asset = entry.StartsWith( "models/" ) ? entry : ItemDatabase.Find( entry )?.PlaceModel?.Name;
		if ( string.IsNullOrEmpty( asset ) ) return;
		var model = GetModel( asset );
		if ( model == null || model.IsError ) return;
		var image = model.RenderThumbnail( new Resource.ThumbnailOptions { Width = 160, Height = 160 } );
		if ( image == null ) return;
		// Procedural thumbnail rendering can return a fully transparent bitmap.
		// Leave those entries empty so the wheel uses the piece's stock icon.
		foreach ( var pixel in image.GetPixels32() )
		{
			if ( pixel.a < 32 ) continue;
			_thumbnails[index < 8 ? index + 1 : index + 9] = image.ToTexture( true );
			break;
		}
		image.Dispose();
	}

	bool IsTwig( PluginProp prop ) =>
		prop != null && prop.IsValid() && prop.Plugin == "TriangleBuilding" && prop.Solid && !string.IsNullOrEmpty( prop.Asset )
			&& string.Equals( prop.Tint, "#ae9167", StringComparison.OrdinalIgnoreCase );

	void Restore( TwigBuildingVisual visual )
	{
		if ( visual.Stock.IsValid() ) visual.Stock.RenderType = visual.StockShadows;
		if ( visual.Branches.IsValid() ) visual.Branches.Destroy();
	}

	protected override void OnDestroy()
	{
		foreach ( var visual in _visuals ) Restore( visual );
		_visuals.Clear();
		Game.Scripting.Globals.Set<Dictionary<int, Texture>>( "rustlegacy.buildingtools.twig-icons", null );
	}

	Model MakeModel( string asset )
	{
		var geometry = new TwigMesh();
		if ( asset.EndsWith( "/wood_wall.vmdl" ) )
			WallPanel( geometry, -88f, 88f, 0f, 155f );
		else if ( asset.EndsWith( "/wood_doorway.vmdl" ) )
		{
			WallPanel( geometry, -91f, -39f, 0f, 155f );
			WallPanel( geometry, 39f, 91f, 0f, 155f );
			WallPanel( geometry, -39f, 39f, 118f, 155f );
		}
		else if ( asset.EndsWith( "/wood_window.vmdl" ) )
		{
			WallPanel( geometry, -88f, 88f, 0f, 63f );
			WallPanel( geometry, -88f, 88f, 120f, 155f );
			WallPanel( geometry, -88f, -54f, 63f, 120f );
			WallPanel( geometry, 54f, 88f, 63f, 120f );
		}
		else if ( asset.EndsWith( "/wood_pillar.vmdl" ) )
		{
			geometry.Branch( new Vector3( -4f, -3f, 0f ), new Vector3( -3f, -5f, 154f ), 4.8f );
			geometry.Branch( new Vector3( 5f, -3f, -2f ), new Vector3( 3f, -1f, 152f ), 5f );
			geometry.Branch( new Vector3( -3f, 5f, 0f ), new Vector3( -5f, 4f, 153f ), 5.1f );
			geometry.Branch( new Vector3( 5f, 5f, 0f ), new Vector3( 4f, 4f, 155f ), 4.8f );
		}
		else if ( asset.EndsWith( "/wood_foundation.vmdl" ) || asset.EndsWith( "/wood_ceiling.vmdl" ) )
			Deck( geometry, 154f, false, asset.EndsWith( "/wood_foundation.vmdl" ) );
		else if ( asset.EndsWith( "/wood_ramp.vmdl" ) )
			Ramp( geometry );
		else if ( asset.EndsWith( "/wood_stairs.vmdl" ) )
			Stairs( geometry );
		else if ( asset == "models/triangular_building/triangle_ramp.vmdl" || asset == "models/triangular_building/triangle_stairs.vmdl" )
			TriangleFlight( geometry, asset.EndsWith( "/triangle_stairs.vmdl" ) );
		else if ( asset == "models/triangular_building/foundation.vmdl" || asset == "models/triangular_building/roof.vmdl" )
		{
			bool foundation = asset.EndsWith( "/foundation.vmdl" );
			Deck( geometry, foundation ? -3f : 154f, true, foundation );
		}
		return geometry.Build( _legacyWood );
	}

	void TriangleFlight( TwigMesh geometry, bool stairs )
	{
		const float start = -55f;
		const float end = 77f;
		const float rise = 156f;
		int treads = stairs ? 12 : 19;
		for ( int i = 0; i < treads; i++ )
		{
			float fraction = (i + 0.5f) / treads;
			float y = start + (end - start) * fraction;
			float half = (113.6514f - y) * 0.53f;
			float z = (stairs ? (i + 1f) / treads : fraction) * rise - 3.5f;
			geometry.Branch( new Vector3( -half, y, z ), new Vector3( half, y, z ), 3.7f );
			if ( stairs ) geometry.Branch( new Vector3( -half, y + 4f, z ), new Vector3( half, y + 4f, z ), 3.6f );
		}
		foreach ( float side in new[] { -1f, 1f } )
		{
			var low = new Vector3( 84f * side, start + 2f, 0f );
			var high = new Vector3( 16f * side, end - 2f, rise - 5f );
			geometry.Branch( low, high, 4.5f );
			geometry.Branch( high.WithZ( 0f ), high, 4.4f );
			geometry.Branch( low, high.WithZ( 0f ), 3.5f );
		}
	}

	void Stairs( TwigMesh geometry )
	{
		// The stock stairs turn on a half-height landing between two opposite flights.
		StairFlight( geometry, new Vector3( -65f, -48f, 3f ), new Vector3( 37f, -48f, 80f ) );
		StairFlight( geometry, new Vector3( 37f, 42f, 80f ), new Vector3( -55f, 42f, 157f ) );
		for ( float x = 37f; x <= 94f; x += 7f )
			geometry.Branch( new Vector3( x, -94f, 77f ), new Vector3( x, 78f, 77f ), 3.9f );
		for ( float x = -94f; x <= -55f; x += 7f )
			geometry.Branch( new Vector3( x, 0f, 157f ), new Vector3( x, 89f, 157f ), 3.9f );
		geometry.Branch( new Vector3( 90f, -88f, 0f ), new Vector3( 90f, -88f, 77f ), 5f );
		geometry.Branch( new Vector3( 90f, 73f, 0f ), new Vector3( 90f, 73f, 77f ), 5f );
		geometry.Branch( new Vector3( 89f, -88f, 8f ), new Vector3( 89f, 73f, 74f ), 4f );
	}

	void StairFlight( TwigMesh geometry, Vector3 bottom, Vector3 top )
	{
		var below = Vector3.Up * 7f;
		foreach ( float side in new[] { -40f, 40f } )
			geometry.Branch( bottom + Vector3.Left * side - below, top + Vector3.Left * side - below, 5f );
		for ( int i = 0; i < 9; i++ )
		{
			var step = bottom + (top - bottom) * (i / 8f);
			var across = Vector3.Left * 45f;
			geometry.Branch( step - across, step + across, 3.8f );
			step += Vector3.Forward * (top.x > bottom.x ? 5f : -5f);
			geometry.Branch( step - across, step + across, 3.5f );
		}
	}

	void Ramp( TwigMesh geometry )
	{
		var upper = new Vector3( 0f, -108f, 151f );
		var lower = new Vector3( 0f, 109f, 3f );
		for ( int i = 0; i < 15; i++ )
		{
			float fraction = i / 14f;
			var tread = upper + (lower - upper) * fraction;
			float bend = 2f * (float)Math.Sin( i * 2.6f );
			geometry.Branch( tread + new Vector3( -88f - bend, bend, -bend ),
				tread + new Vector3( 89f + bend, -bend, bend ), 5f + bend * 0.3f );
		}
		foreach ( float side in new[] { -81f, 81f } )
		{
			var top = upper + new Vector3( side, 0f, -7f );
			var baseOfRamp = lower + new Vector3( side, 0f, -3f );
			var upright = top.WithZ( -2f );
			geometry.Branch( top, baseOfRamp, 6f );
			geometry.Branch( upright, top, 5f );
			geometry.Branch( upright, baseOfRamp, 4.5f );
			geometry.Branch( upright, (top + baseOfRamp) * 0.5f, 4.5f );
		}
	}

	void WallPanel( TwigMesh geometry, float left, float right, float bottom, float top )
	{
		int columns = Math.Max( 2, (int)Math.Ceiling( (right - left) / 7f ) );
		float spacing = (right - left) / columns;
		for ( int i = 0; i < columns; i++ )
		{
			var x = left + spacing * (i + 0.5f);
			var bend = (float)Math.Sin( i * 2.7 ) * 2.8f;
			var depth = (float)Math.Sin( i * 4.1 ) * 1.8f;
			geometry.Branch( new Vector3( x - bend, depth, bottom ), new Vector3( x + bend, -depth, top ), spacing * 0.49f );
		}

		geometry.Branch( new Vector3( left, -3f, bottom + 4f ), new Vector3( right, -3f, bottom + 5f ), 3.7f );
		geometry.Branch( new Vector3( left, 3f, top - 5f ), new Vector3( right, 3f, top - 4f ), 3.9f );
		geometry.Branch( new Vector3( left, -4f, bottom + 7f ), new Vector3( right, -5f, top - 7f ), 3.2f );
		if ( right - left > 95f && top - bottom > 80f )
			geometry.Branch( new Vector3( right, 5f, bottom + 8f ), new Vector3( left, 4f, top - 9f ), 3.2f );
	}

	void Deck( TwigMesh geometry, float surface, bool triangle, bool foundation )
	{
		float south = triangle ? -InnerRadius : -HalfEdge;
		float north = triangle ? InnerRadius * 2f : HalfEdge;
		int rows = (int)Math.Ceiling( (north - south) / 8f );
		float spacing = (north - south) / rows;
		for ( int i = 0; i < rows; i++ )
		{
			float y = south + spacing * (i + 0.5f);
			float half = triangle ? HalfEdge * (north - y) / (north - south) : HalfEdge;
			float bend = (float)Math.Sin( i * 1.7 ) * 1.2f;
			geometry.Branch( new Vector3( -half, y, surface + bend ), new Vector3( half, y, surface - bend ), spacing * 0.49f );
		}
		var corners = new List<Vector3>
		{
			new Vector3( -HalfEdge, south, surface - 5f ),
			new Vector3( HalfEdge, south, surface - 5f )
		};
		if ( triangle ) corners.Add( new Vector3( 0f, north, surface - 5f ) );
		else
		{
			corners.Add( new Vector3( HalfEdge, north, surface - 5f ) );
			corners.Add( new Vector3( -HalfEdge, north, surface - 5f ) );
		}
		for ( int i = 0; i < corners.Count; i++ )
		{
			var a = corners[i];
			var b = corners[(i + 1) % corners.Count];
			geometry.Branch( a, b, 4.3f );
			if ( !foundation ) continue;
			float depth = triangle ? 46f : 51f;
			var footA = a - Vector3.Up * depth;
			var footB = b - Vector3.Up * depth;
			geometry.Branch( footA, b, 4.5f );
			geometry.Branch( footB, b, 6.6f );
			geometry.Branch( footA + Vector3.Up * 10f, footB + Vector3.Up * 10f, 4.8f );
		}
	}
}

public class TwigMesh
{
	const int Sides = 6;
	readonly List<Vertex> _vertices = new List<Vertex>();
	readonly List<int> _indices = new List<int>();

	public void Branch( Vector3 start, Vector3 end, float radius )
	{
		var axis = (end - start).Normal;
		if ( radius <= 0f || axis.LengthSquared == 0f ) return;
		var reference = Math.Abs( axis.z ) < 0.95f ? Vector3.Up : Vector3.Forward;
		var left = Vector3.Cross( axis, reference ).Normal;
		var up = Vector3.Cross( axis, left ).Normal;
		float repeat = (end - start).Length / 48f;
		int first = _vertices.Count;
		for ( int i = 0; i <= Sides; i++ )
		{
			double angle = i * 2d * Math.PI / Sides;
			var normal = left * (float)Math.Cos( angle ) + up * (float)Math.Sin( angle );
			float u = (float)i / Sides;
			_vertices.Add( new Vertex( start + normal * radius, normal, axis, new Vector4( u, 0f, 0f, 0f ) ) );
			_vertices.Add( new Vertex( end + normal * (radius * 0.84f), normal, axis, new Vector4( u, repeat, 0f, 0f ) ) );
			if ( i == Sides ) continue;
			int a = first + i * 2;
			_indices.AddRange( new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 } );
		}
	}

	public Model Build( Material material )
	{
		if ( _vertices.Count == 0 ) return null;
		var mesh = new Mesh( material );
		mesh.CreateVertexBuffer( _vertices.Count, Vertex.Layout, _vertices );
		mesh.CreateIndexBuffer( _indices.Count, _indices );
		var bounds = BBox.FromPoints( _vertices.Select( vertex => vertex.Position ) );
		mesh.Bounds = bounds;
		return Model.Builder.AddMesh( mesh ).WithViewBounds( bounds ).Create();
	}
}
