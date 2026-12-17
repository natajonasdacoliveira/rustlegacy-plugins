// BaseWorkbench. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using System;
using System.Collections.Generic;
using System.Linq;
using RustLegacy;
using Sandbox;

public class BaseWorkbench : RustPlugin
{
	bool _reportedLayoutError;
	readonly HashSet<int> _benchRecipes = new HashSet<int>();
	readonly HashSet<string> _coverageHud = new HashSet<string>();
	readonly Dictionary<string, ItemDefinition> _structureModels = new Dictionary<string, ItemDefinition>( StringComparer.OrdinalIgnoreCase );

	public override string Description => "Bancadas atendem cômodos ligados por portas e fundações em áreas abertas.";

	public override void OnLoaded()
	{
		AddTranslations( "pt", new Dictionary<string, string> { ["WORKBENCH"] = "BANCADA" } );
		foreach ( var blueprint in ItemDatabase.Blueprints.ToArray() )
		{
			if ( blueprint.Result == null || !blueprint.RequireWorkbench ) continue;
			var recipe = RecipeOf( blueprint.Result.Title );
			if ( recipe == null ) continue;
			_benchRecipes.Add( blueprint.Result.ItemId );
			recipe.Workbench = false;
			DefineRecipe( recipe );
		}

		foreach ( var grade in new[] { "Wood", "Metal" } )
		foreach ( var kind in new[] { "Foundation", "Ceiling", "Wall", "Doorway", "Window" } )
		{
			var item = ItemDatabase.Find( $"{grade} {kind}" );
			if ( item?.PlaceModel != null ) _structureModels[item.PlaceModel.Name] = item;
		}
		Every( 0.75f, UpdateCoverageHud );
	}

	public override bool? CanCraft( RustPlayer player, ItemDefinition item, int amount )
	{
		if ( item == null || !_benchRecipes.Contains( item.ItemId ) ) return null;
		if ( player?.Crafting == null ) return false;
		if ( player.Crafting.NearWorkbench() ) return null;
		return HasExtendedAccess( player ) ? null : false;
	}

	bool HasExtendedAccess( RustPlayer player )
	{
		try
		{
			return HasBaseWorkbench( player );
		}
		catch ( Exception error )
		{
			if ( !_reportedLayoutError )
			{
				_reportedLayoutError = true;
				Puts( $"Falha ao verificar o alcance da bancada: {error.Message}" );
			}
		}
		return false;
	}

	void UpdateCoverageHud()
	{
		foreach ( var player in Players )
		{
			bool extended = player.Crafting != null && !player.IsDead && !player.Crafting.NearWorkbench() && HasExtendedAccess( player );
			if ( !extended )
			{
				if ( _coverageHud.Remove( player.SteamId ) ) RemoveHud( player, "coverage" );
				continue;
			}
			if ( !_coverageHud.Add( player.SteamId ) ) continue;
			SetHud( player, "coverage", new PluginHudBlock { Css = "display: none", Text = T( player, "WORKBENCH" ) } );
		}
	}

	public override void OnPlayerDisconnected( RustPlayer player ) => _coverageHud.Remove( player.SteamId );

	public override void OnUnloaded()
	{
		foreach ( var player in Players ) RemoveHud( player, "coverage" );
	}

	bool HasBaseWorkbench( RustPlayer player )
	{
		if ( player.IsDead || Playing( player ) != "" ) return false;
		var benches = new List<Vector3>();
		var doors = new BaseWorkbenchSpatial();
		foreach ( var deployable in player.Scene.GetAllComponents<DeployableObject>() )
		{
			if ( !deployable.IsValid() || Rooms.Apart( player.GameObject, deployable.GameObject ) ) continue;
			if ( deployable.Type == DeployableType.Workbench ) benches.Add( deployable.WorldPosition );
			if ( deployable.Type == DeployableType.Door ) doors.Add( deployable.WorldPosition, deployable );
		}
		if ( benches.Count == 0 ) return false;

		var layout = new BaseWorkbenchLayout();
		foreach ( var piece in player.Scene.GetAllComponents<StructurePiece>() )
		{
			if ( piece.IsValid() && piece.Definition != null && !Rooms.Apart( player.GameObject, piece.GameObject ) )
				layout.AddStructure( piece.Definition, piece.WorldPosition, piece.WorldRotation, piece.GameObject );
		}

		// Construction plugins expose their placed pieces as solid networked props.
		foreach ( var prop in player.Scene.GetAllComponents<PluginProp>() )
		{
			if ( !prop.IsValid() || !prop.Solid || (prop.Plugin != "TriangleBuilding" && prop.Plugin != "NoPillars") ) continue;
			if ( Rooms.Apart( player.GameObject, prop.GameObject ) ) continue;

			switch ( prop.Asset )
			{
				case "models/triangular_building/foundation.vmdl":
					layout.AddFloor( prop.WorldPosition, prop.WorldRotation, true, false );
					break;
				case "models/triangular_building/roof.vmdl":
					layout.AddFloor( prop.WorldPosition, prop.WorldRotation, true, true );
					break;
				default:
					if ( prop.Asset != null && _structureModels.TryGetValue( prop.Asset, out var definition ) )
						layout.AddStructure( definition, prop.WorldPosition, prop.WorldRotation, prop.GameObject );
					break;
			}
		}

		return layout.IsServed( player.WorldPosition, benches, doors );
	}

}

sealed class BaseWorkbenchLayout
{
	readonly List<BaseWorkbenchCell> _cells = new List<BaseWorkbenchCell>();
	readonly BaseWorkbenchSpatial _roofs = new BaseWorkbenchSpatial();
	readonly BaseWorkbenchSpatial _edges = new BaseWorkbenchSpatial();
	readonly BaseWorkbenchSpatial _walls = new BaseWorkbenchSpatial();

	public void AddStructure( ItemDefinition definition, Vector3 anchor, Rotation rotation, GameObject source )
	{
		switch ( definition.StructureType )
		{
			case StructureType.Foundation:
				float trim = definition.Title == "Wood Foundation" ? 4f : 0f;
				AddFloor( anchor + Vector3.Up * (definition.PlaceModel.Bounds.Maxs.z - trim), rotation, false, false );
				break;
			case StructureType.Ceiling:
				AddFloor( anchor, rotation, false, true );
				break;
			case StructureType.Wall:
			case StructureType.WindowWall:
			case StructureType.Doorway:
				_walls.Add( anchor, new BaseWorkbenchWall( anchor, rotation.Forward, definition.StructureType == StructureType.Doorway, source ) );
				break;
		}
	}

	public void AddFloor( Vector3 anchor, Rotation rotation, bool triangle, bool roof )
	{
		if ( roof ) _roofs.Add( anchor, new BaseWorkbenchCell( anchor, rotation, triangle, false ) );
		var floor = new BaseWorkbenchCell( roof ? anchor + Vector3.Up * BaseWorkbenchGeometry.StoryHeight : anchor, rotation, triangle, !roof );
		_cells.Add( floor );
		foreach ( var edge in floor.Edges ) _edges.Add( edge.Center, edge );
	}

	public bool IsServed( Vector3 feet, List<Vector3> benches, BaseWorkbenchSpatial doors )
	{
		var start = FindCell( feet );
		if ( start == null ) return false;
		var benchCells = new HashSet<BaseWorkbenchCell>();
		foreach ( var bench in benches )
		{
			var cell = FindCell( bench );
			if ( cell != null ) benchCells.Add( cell );
		}
		if ( benchCells.Count == 0 ) return false;

		var checkedCells = new HashSet<BaseWorkbenchCell>();
		var linkedRooms = new Queue<BaseWorkbenchCell>();
		linkedRooms.Enqueue( start );
		while ( linkedRooms.Count > 0 )
		{
			var first = linkedRooms.Dequeue();
			if ( !checkedCells.Add( first ) ) continue;

			bool enclosed = true;
			bool hasBench = false;
			var room = new Queue<BaseWorkbenchCell>();
			var portals = new HashSet<BaseWorkbenchCell>();
			room.Enqueue( first );

			while ( room.Count > 0 )
			{
				var cell = room.Dequeue();
				hasBench |= benchCells.Contains( cell );
				enclosed &= HasRoof( cell );
				foreach ( var edge in cell.Edges )
				{
					var neighbor = Neighbor( edge );
					var wall = WallAt( edge );
					if ( wall != null && !wall.Doorway ) continue;
					if ( wall != null && HasDoor( wall, doors ) )
					{
						if ( neighbor != null ) portals.Add( neighbor );
						continue;
					}

					if ( neighbor == null ) enclosed = false;
					else if ( checkedCells.Add( neighbor ) ) room.Enqueue( neighbor );
				}
			}

			if ( !enclosed )
			{
				if ( first == start ) return HasExposedWorkbench( start, benchCells, doors );
				continue;
			}
			if ( hasBench ) return true;
			foreach ( var portal in portals ) linkedRooms.Enqueue( portal );
		}
		return false;
	}

	bool HasExposedWorkbench( BaseWorkbenchCell start, HashSet<BaseWorkbenchCell> benches, BaseWorkbenchSpatial doors )
	{
		if ( !start.Foundation ) return false;
		var visited = new HashSet<BaseWorkbenchCell> { start };
		var foundations = new Queue<BaseWorkbenchCell>();
		foundations.Enqueue( start );

		while ( foundations.Count > 0 )
		{
			var cell = foundations.Dequeue();
			if ( benches.Contains( cell ) ) return true;
			foreach ( var edge in cell.Edges )
			{
				var neighbor = Neighbor( edge );
				if ( neighbor == null || !neighbor.Foundation ) continue;
				var wall = WallAt( edge );
				if ( wall != null && (!wall.Doorway || HasDoor( wall, doors )) ) continue;
				if ( visited.Add( neighbor ) ) foundations.Enqueue( neighbor );
			}
		}
		return false;
	}

	BaseWorkbenchCell FindCell( Vector3 position )
	{
		BaseWorkbenchCell best = null;
		foreach ( var cell in _cells )
		{
			if ( best != null && cell.Center.z < best.Center.z ) continue;
			if ( cell.Contains( position ) ) best = cell;
		}
		return best;
	}

	BaseWorkbenchCell Neighbor( BaseWorkbenchEdge edge )
	{
		foreach ( BaseWorkbenchEdge other in _edges.Near( edge.Center ) )
			if ( edge.Faces( other ) ) return other.Cell;
		return null;
	}

	BaseWorkbenchWall WallAt( BaseWorkbenchEdge edge )
	{
		foreach ( BaseWorkbenchWall wall in _walls.Near( edge.Center ) )
			if ( wall.Fits( edge ) ) return wall;
		return null;
	}

	bool HasRoof( BaseWorkbenchCell cell )
	{
		foreach ( BaseWorkbenchCell roof in _roofs.Near( cell.Center ) )
		{
			if ( !BaseWorkbenchGeometry.Near( cell.Center, roof.Center ) || cell.Edges.Length != roof.Edges.Length ) continue;
			int matches = 0;
			foreach ( var edge in cell.Edges )
			{
				foreach ( var roofEdge in roof.Edges )
				{
					if ( !edge.Matches( roofEdge ) ) continue;
					matches++;
					break;
				}
			}
			if ( matches == cell.Edges.Length ) return true;
		}
		return false;
	}

	static bool HasDoor( BaseWorkbenchWall wall, BaseWorkbenchSpatial doors )
	{
		foreach ( DeployableObject door in doors.Near( wall.Position ) )
		{
			if ( door.Socket == wall.Source ) return true;
			if ( door.Socket != null && door.Socket.Parent == wall.Source ) return true;
			if ( door.Socket == null && BaseWorkbenchGeometry.Near( wall.Position, door.WorldPosition ) ) return true;
		}
		return false;
	}
}

sealed class BaseWorkbenchCell
{
	public readonly Vector3 Center;
	public readonly BaseWorkbenchEdge[] Edges;
	public readonly bool Foundation;

	public BaseWorkbenchCell( Vector3 center, Rotation rotation, bool triangle, bool foundation )
	{
		Center = center;
		Foundation = foundation;
		var corners = triangle
			? new[] { new Vector3( -BaseWorkbenchGeometry.HalfEdge, -BaseWorkbenchGeometry.TriangleInset, 0 ), new Vector3( BaseWorkbenchGeometry.HalfEdge, -BaseWorkbenchGeometry.TriangleInset, 0 ), new Vector3( 0, 2f * BaseWorkbenchGeometry.TriangleInset, 0 ) }
			: new[] { new Vector3( -BaseWorkbenchGeometry.HalfEdge, -BaseWorkbenchGeometry.HalfEdge, 0 ), new Vector3( BaseWorkbenchGeometry.HalfEdge, -BaseWorkbenchGeometry.HalfEdge, 0 ),
				new Vector3( BaseWorkbenchGeometry.HalfEdge, BaseWorkbenchGeometry.HalfEdge, 0 ), new Vector3( -BaseWorkbenchGeometry.HalfEdge, BaseWorkbenchGeometry.HalfEdge, 0 ) };
		for ( int i = 0; i < corners.Length; i++ ) corners[i] = center + rotation * corners[i];
		Edges = new BaseWorkbenchEdge[corners.Length];
		for ( int i = 0; i < corners.Length; i++ ) Edges[i] = new BaseWorkbenchEdge( this, corners[i], corners[(i + 1) % corners.Length] );
	}

	public bool Contains( Vector3 position )
	{
		float height = position.z - Center.z;
		if ( height < -BaseWorkbenchGeometry.JoinTolerance || height >= BaseWorkbenchGeometry.StoryHeight - 2f ) return false;
		foreach ( var edge in Edges )
		{
			var line = edge.End - edge.Start;
			var offset = position - edge.Start;
			if ( line.x * offset.y - line.y * offset.x < 0f ) return false;
		}
		return true;
	}
}

sealed class BaseWorkbenchEdge
{
	public readonly BaseWorkbenchCell Cell;
	public readonly Vector3 Start;
	public readonly Vector3 End;
	public readonly Vector3 Center;

	public BaseWorkbenchEdge( BaseWorkbenchCell cell, Vector3 start, Vector3 end )
	{
		Cell = cell;
		Start = start;
		End = end;
		Center = (start + end) * 0.5f;
	}

	// Shared floor edges have reversed winding.
	public bool Faces( BaseWorkbenchEdge other ) => BaseWorkbenchGeometry.Near( Start, other.End ) && BaseWorkbenchGeometry.Near( End, other.Start );

	public bool Matches( BaseWorkbenchEdge other ) => Faces( other ) || BaseWorkbenchGeometry.Near( Start, other.Start ) && BaseWorkbenchGeometry.Near( End, other.End );
}

sealed class BaseWorkbenchWall
{
	public readonly Vector3 Position;
	public readonly Vector3 Direction;
	public readonly bool Doorway;
	public readonly GameObject Source;

	public BaseWorkbenchWall( Vector3 position, Vector3 direction, bool doorway, GameObject source )
	{
		Position = position;
		Direction = direction;
		Doorway = doorway;
		Source = source;
	}

	public bool Fits( BaseWorkbenchEdge edge ) => BaseWorkbenchGeometry.Near( Position, edge.Center )
		&& MathF.Abs( Direction.Dot( (edge.End - edge.Start).Normal ) ) > 0.95f;
}


static class BaseWorkbenchGeometry
{
	public const float HalfEdge = 98.425f;
	public const float TriangleInset = 56.8257f;
	public const float StoryHeight = 157.48f;
	public const float JoinTolerance = 10f;

	public static bool Near( Vector3 a, Vector3 b ) => (a - b).LengthSquared <= JoinTolerance * JoinTolerance;
}

sealed class BaseWorkbenchSpatial
{
	readonly Dictionary<long, List<object>> _buckets = new Dictionary<long, List<object>>();

	const float BucketSize = 32f;

	static int Bucket( float at ) => (int)MathF.Floor( at / BucketSize );
	static long Key( int x, int y ) => ((long)x << 32) | (uint)y;

	public void Add( Vector3 position, object entry )
	{
		var key = Key( Bucket( position.x ), Bucket( position.y ) );
		if ( !_buckets.TryGetValue( key, out var entries ) ) _buckets[key] = entries = new List<object>();
		entries.Add( entry );
	}

	public List<object> Near( Vector3 position )
	{
		var nearby = new List<object>();
		int x = Bucket( position.x );
		int y = Bucket( position.y );
		for ( int dx = -1; dx <= 1; dx++ )
		for ( int dy = -1; dy <= 1; dy++ )
			if ( _buckets.TryGetValue( Key( x + dx, y + dy ), out var entries ) )
				nearby.AddRange( entries );
		return nearby;
	}
}
