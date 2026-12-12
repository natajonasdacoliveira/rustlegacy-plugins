// Parkour: jump courses that an admin draws by walking. Stand on the start, the clock starts when you leave it; touch the checkpoints in
// order (a number in the light over each one), the last one stops the clock. /parkour back, or its button in the inventory (plugin key 4, N),
// puts you back on your last checkpoint, and the clock goes on. Back on the start, it starts again. The five best times are on a board there.
// Dying, flying, getting in a vehicle, joining a mini-game or going too far ends the run.
// Admins: /parkour new <name> on the start, looking where the course goes, /parkour point on each checkpoint, /parkour finish on the last one;
// /parkour undo takes the last point away. /parkour reset <name> clears the times of a course, /parkour delete <name> the course.
// Plain /parkour lists the courses, with the same buttons for admins.
// Install: copy this file into the server's data folder, plugins/Parkour.cs. No settings; the courses are in plugins/data/Parkour.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class ParkourCourse
{
	public string Name { get; set; } = "";
	/// <summary>Where the admin's feet were: the start, the checkpoints in order, then the finish once it is open.</summary>
	public List<Vector3> Points { get; set; } = new List<Vector3>();
	/// <summary>The way the admin looked on the start.</summary>
	public float Yaw { get; set; }
	/// <summary>Its finish is set: players can run it. One course at most is still being drawn.</summary>
	public bool Open { get; set; }
	/// <summary>SteamID → best time in seconds.</summary>
	public Dictionary<string, float> Best { get; set; } = new Dictionary<string, float>();
}

public class ParkourData
{
	public List<ParkourCourse> Courses { get; set; } = new List<ParkourCourse>();
	/// <summary>SteamID → name, of who has a time.</summary>
	public Dictionary<string, string> Names { get; set; } = new Dictionary<string, string>();
}

public class ParkourRun
{
	public ParkourCourse Course { get; set; }
	/// <summary>The point they go to, by its place in the course.</summary>
	public int Next { get; set; } = 1;
	/// <summary>When they were last on the start. A double: a float loses the tenths after some days of uptime.</summary>
	public double From { get; set; }
	/// <summary>What their screen says: sent again only when it changes.</summary>
	public string Shown { get; set; } = "";
}

public class Parkour : RustPlugin
{
	const string Accent = "#ccff00";
	const float M = 39.37f;
	const int MostCourses = 20;
	const int MostPoints = 40;       // checkpoints, the start and the finish not counted
	const int LongestName = 24;
	const float Reach = 1.4f;        // meters from a point that still touch it, and above or below
	const float ReachUp = 1f;
	const float Apart = 3f;          // two points in a row cannot be touched at once
	const int Astray = 20;           // meters further than the next point: /parkour back is not a way home

	public override string Description => "Jump courses against the clock, drawn by an admin who walks them. /parkour";

	ParkourData _data;
	readonly Dictionary<string, ParkourRun> _runs = new Dictionary<string, ParkourRun>();
	/// <summary>Course → its signs and lights, the board first.</summary>
	readonly Dictionary<ParkourCourse, List<GameObject>> _props = new Dictionary<ParkourCourse, List<GameObject>>();

	public override void OnLoaded()
	{
		_data = LoadData<ParkourData>();
		AddCommand( "parkour", OnCommand, "Jump courses and their best times", false, "back" );
		AddTile( new PluginTile { Label = "Parkour", Command = "/parkour", Icon = "directions_run", Category = "Play", Description = "Jump courses and their best times" } );
		Translate();
		foreach ( var course in _data.Courses ) Build( course );
		Every( 0.1f, Tick );
	}

	public override void OnPlayerDisconnected( RustPlayer player ) { _runs.Remove( player.SteamId ); }
	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info ) => End( player );   // a plugin may bring them back before the next Tick

	// ------------------------------------------------------------------ the run

	bool CanRun( RustPlayer p ) => !p.IsDead && !p.IsFlying && !p.Ghost && !p.Seated && !p.Watching && RoomOf( p ) == null && Playing( p ) == "";

	bool Touches( Vector3 feet, Vector3 point )
	{
		var off = feet - point;
		return MathF.Abs( off.z ) < ReachUp * M && off.WithZ( 0f ).Length < Reach * M;
	}

	/// <summary>Ten times a second, on the host: nothing a player's machine says is believed, but where they are.</summary>
	void Tick()
	{
		foreach ( var p in new List<RustPlayer>( Players ) )
		{
			var run = _runs.ContainsKey( p.SteamId ) ? _runs[p.SteamId] : null;
			var feet = p.WorldPosition;
			ParkourCourse start = null;
			foreach ( var course in _data.Courses ) if ( course.Open && Touches( feet, course.Points[0] ) ) start = course;
			if ( run == null && start == null ) continue;
			if ( !CanRun( p ) ) { End( p ); continue; }
			// before the start: a course may finish where it begins
			if ( run != null && Touches( feet, run.Course.Points[run.Next] ) )
			{
				run.Next++;
				if ( run.Next == run.Course.Points.Count ) { Finish( p, run ); continue; }
			}
			if ( start != null )
			{
				if ( run == null || run.Course != start )
				{
					run = new ParkourRun { Course = start };
					_runs[p.SteamId] = run;
					SetButton( p, "back", T( p, "Back to the last checkpoint" ), "/parkour back", 4 );
				}
				run.Next = 1;
				run.From = RealTime.NowDouble;
				Show( p, run, T( p, "The clock starts when you leave" ) );
				continue;
			}
			var last = run.Course.Points[run.Next - 1];
			// on the flat: who falls off a tower is still in the run
			if ( Meters( feet, last ) > Meters( last, run.Course.Points[run.Next] ) + Astray )
			{
				End( p );
				Notify( p, T( p, "Too far from the course: the run is over" ) );
				continue;
			}
			var seconds = (int)(RealTime.NowDouble - run.From);
			Show( p, run, $"{seconds / 60}:{seconds % 60:00}   {run.Next - 1} / {run.Course.Points.Count - 1}" );
		}
	}

	void Show( RustPlayer p, ParkourRun run, string text )
	{
		if ( run.Shown == text ) return;
		run.Shown = text;
		SetHud( p, "run", new PluginHudBlock { X = 100, Y = 38, Look = "card", Color = Accent, Icon = "directions_run", IconSize = 26, Row = true, Text = $"<b>{run.Course.Name}</b>\n{text}", Rows = new List<string> { $"{T( p, "Last checkpoint" )}|/parkour back" } } );
	}

	void End( RustPlayer p )
	{
		if ( !_runs.Remove( p.SteamId ) ) return;
		RemoveHud( p, "run" );
		RemoveButton( p, "back" );
	}

	void Finish( RustPlayer p, ParkourRun run )
	{
		End( p );
		var course = run.Course;
		var time = (float)(RealTime.NowDouble - run.From);
		var first = Fastest( course, 1 );
		var record = first.Count == 0 || time < course.Best[first[0]];
		var mine = !course.Best.ContainsKey( p.SteamId ) || time < course.Best[p.SteamId];
		Notify( p, new PluginNotice { Id = "run", Style = "banner", Place = "top", Title = $"{course.Name}: {Clock( time )}", Icon = record ? "emoji_events" : "sports_score", Color = record ? "#ffd200" : Accent, Seconds = 6f, Sound = record ? "plugin_cheer" : "plugin_whistle",
			Text = record ? T( p, "The best time of this course" ) : mine ? T( p, "Your best time" ) : T( p, "Your best time is {0}", Clock( course.Best[p.SteamId] ) ) } );
		if ( !mine ) return;
		course.Best[p.SteamId] = time;
		_data.Names[p.SteamId] = p.DisplayName.Replace( "|", "" );   // it cuts the cells of a board
		SaveData( _data );
		SetBoard( _props[course][0], BoardOf( course ) );
	}

	void Back( RustPlayer p )
	{
		if ( !_runs.ContainsKey( p.SteamId ) || !CanRun( p ) ) { Reply( p, T( p, "Stand on the start of a course first." ) ); return; }
		var run = _runs[p.SteamId];
		var at = run.Course.Points[run.Next - 1];
		var ahead = run.Course.Points[run.Next] - at;
		p.Teleport( at + Vector3.Up * 2f );
		SetLook( p, MathF.Atan2( ahead.y, ahead.x ) * 180f / MathF.PI );
	}

	// ------------------------------------------------------------------ times

	string Clock( float seconds )
	{
		var tenths = (int)(seconds * 10f);
		return $"{tenths / 600}:{tenths / 10 % 60:00}.{tenths % 10}";
	}

	string NameOf( string id ) => _data.Names.ContainsKey( id ) ? _data.Names[id] : "?";

	/// <summary>SteamIDs of the best times, the fastest first.</summary>
	List<string> Fastest( ParkourCourse course, int count )
	{
		var ranked = new List<string>();
		var left = new List<string>( course.Best.Keys );
		while ( ranked.Count < count && left.Count > 0 )
		{
			var best = left[0];
			foreach ( var id in left ) if ( course.Best[id] < course.Best[best] ) best = id;
			left.Remove( best );
			ranked.Add( best );
		}
		return ranked;
	}

	// ------------------------------------------------------------------ in the world

	/// <summary>One board for everybody: no words of ours on it but one the game translates.</summary>
	PluginBoard BoardOf( ParkourCourse course )
	{
		var rows = new List<string>();
		foreach ( var id in Fastest( course, 5 ) ) rows.Add( $"{rows.Count + 1}. {NameOf( id )} | {Clock( course.Best[id] )}" );
		if ( rows.Count == 0 ) rows.Add( Lang.Msg( "Could be you" ) );
		return new PluginBoard { Title = course.Name, Icon = "timer", Color = Accent, Size = 16f, Width = 3.2f, Height = 1.5f, Meters = 40f, Columns = new List<PluginBoardColumn> { new PluginBoardColumn { Rows = rows } } };
	}

	void Clear( ParkourCourse course )
	{
		if ( _props.ContainsKey( course ) ) foreach ( var prop in _props[course] ) RemoveProp( prop );
		_props.Remove( course );
	}

	void Build( ParkourCourse course )
	{
		Clear( course );
		var turn = Rotation.FromYaw( course.Yaw );
		var props = new List<GameObject>();
		_props[course] = props;
		props.Add( SpawnBoard( course.Points[0] + (turn.Forward * 1.5f + turn.Left * 2.5f + Vector3.Up * 0.8f) * M, course.Yaw + 180f, BoardOf( course ) ) );
		for ( var i = 0; i < course.Points.Count; i++ )
		{
			var end = course.Open && i == course.Points.Count - 1;
			var sign = i == 0 ? new PluginSign { Text = course.Name, Icon = "directions_run", Size = 22f, Meters = 60f } : end ? new PluginSign { Text = course.Name, Icon = "sports_score", Size = 22f, Meters = 60f }
				: new PluginSign { Text = $"{i}", Style = "text", Size = 30f, Meters = 40f, Glow = 1f };
			sign.Color = Accent;
			var prop = SpawnSign( course.Points[i] + Vector3.Up * 2.1f * M, sign );
			SetLight( prop, end ? "#ffd200" : Accent, 4f );
			props.Add( prop );
		}
	}

	// ------------------------------------------------------------------ commands

	ParkourCourse Find( string name )
	{
		foreach ( var course in _data.Courses ) if ( string.Equals( course.Name, name, StringComparison.OrdinalIgnoreCase ) ) return course;
		return null;
	}

	/// <summary>The course being drawn, null: none. Saved like the others: a restart does not lose it.</summary>
	ParkourCourse Draft()
	{
		foreach ( var course in _data.Courses ) if ( !course.Open ) return course;
		return null;
	}

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		// the words after the first one; a name goes on boards, in rich text and in the commands of buttons
		var name = "";
		for ( var i = 1; i < cmd.Args.Length; i++ ) name += " " + cmd.Args[i];
		foreach ( var sign in new string[] { "|", "<", ">", "{", "}" } ) name = name.Replace( sign, "" );
		while ( name.Contains( "  " ) ) name = name.Replace( "  ", " " );   // typed again, its words come with one space
		name = name.Trim();
		if ( name.Length > LongestName ) name = name.Substring( 0, LongestName ).Trim();

		if ( what == "back" ) Back( p );
		else if ( what == "" || !IsAdmin( p ) ) Menu( p );
		else if ( what == "new" ) New( p, name );
		else if ( what == "point" || what == "finish" ) Point( p, what == "finish" );
		else if ( what == "undo" ) Undo( p );
		else if ( what == "edit" || what == "reset" || what == "delete" )
		{
			var course = Find( name );
			if ( course == null ) Reply( p, $"No course of that name: /parkour {what} <name>" );
			else if ( what == "edit" ) Edit( p, course );
			else if ( what == "delete" ) Delete( p, course );
			else
			{
				course.Best.Clear();
				SaveData( _data );
				SetBoard( _props[course][0], BoardOf( course ) );
				Reply( p, $"The times of {course.Name} are cleared." );
			}
		}
		else Reply( p, "/parkour new <name>, point, finish, undo, reset <name>, delete <name>" );
	}

	void New( RustPlayer p, string name )
	{
		var draft = Draft();
		if ( draft != null ) { Reply( p, $"{draft.Name} is not finished: /parkour finish, or /parkour delete {draft.Name}" ); return; }
		if ( name == "" ) { Reply( p, "Give it a name: /parkour new <name>" ); return; }
		if ( Find( name ) != null ) { Reply( p, "A course has that name already." ); return; }
		if ( _data.Courses.Count >= MostCourses ) { Reply( p, $"{MostCourses} courses is the most." ); return; }
		if ( RoomOf( p ) != null ) { Reply( p, "Leave the game you are in first." ); return; }
		var course = new ParkourCourse { Name = name, Yaw = p.Controller.EyeAngles.yaw };
		course.Points.Add( p.WorldPosition );
		_data.Courses.Add( course );
		SaveData( _data );
		Build( course );
		Reply( p, $"<color={Accent}>{name}</color> starts here. /parkour point on each checkpoint, /parkour finish on the last one." );
	}

	void Point( RustPlayer p, bool finish )
	{
		var course = Draft();
		if ( course == null ) { Reply( p, "Start with /parkour new <name>" ); return; }
		if ( RoomOf( p ) != null ) { Reply( p, "Leave the game you are in first." ); return; }
		var count = course.Points.Count;
		if ( !finish && count > MostPoints ) { Reply( p, $"{MostPoints} checkpoints is the most: /parkour finish" ); return; }
		if ( course.Points[count - 1].Distance( p.WorldPosition ) < Apart * M ) { Reply( p, $"Too close to the last point: {Apart:0} m at least." ); return; }
		// the clock starts again there: nobody would get past it
		if ( !finish && course.Points[0].Distance( p.WorldPosition ) < Apart * M ) { Reply( p, "Too close to the start: only the finish can be there." ); return; }
		course.Points.Add( p.WorldPosition );
		course.Open = finish;
		SaveData( _data );
		Build( course );
		Reply( p, finish ? $"<color={Accent}>{course.Name}</color> is open: stand on its start to run it." : $"Checkpoint {count} set." );
	}

	void Undo( RustPlayer p )
	{
		var course = Draft();
		if ( course == null ) { Reply( p, "No course is being drawn." ); return; }
		if ( course.Points.Count == 1 ) { Delete( p, course ); return; }
		course.Points.RemoveAt( course.Points.Count - 1 );
		SaveData( _data );
		Build( course );
		Reply( p, $"The last point is gone, {course.Points.Count - 1} left after the start." );
	}

	void Delete( RustPlayer p, ParkourCourse course )
	{
		foreach ( var other in new List<RustPlayer>( Players ) ) if ( _runs.ContainsKey( other.SteamId ) && _runs[other.SteamId].Course == course ) End( other );
		Clear( course );
		_data.Courses.Remove( course );
		SaveData( _data );
		Reply( p, $"{course.Name} is deleted." );
	}

	void Menu( RustPlayer p )
	{
		var admin = IsAdmin( p );
		var menu = new PluginMenu { Title = "Parkour", Icon = "directions_run", Color = Accent, Text = T( p, "Stand on a start: the clock runs from the moment you leave it." ) };
		foreach ( var course in _data.Courses )
		{
			if ( !course.Open && !admin ) continue;
			var first = Fastest( course, 1 );
			var line = !course.Open ? "Not finished" : first.Count == 0 ? T( p, "No time yet" ) : T( p, "Best time: {0} by {1}", Clock( course.Best[first[0]] ), NameOf( first[0] ) );
			menu.Buttons.Add( new PluginMenuButton { Group = T( p, "Courses" ), Label = course.Name, Icon = "timer", Description = $"{line}. {MapCell( course.Points[0] )}, {Meters( p.WorldPosition, course.Points[0] )} m {Compass( p.WorldPosition, course.Points[0] )}",
				Note = course.Best.ContainsKey( p.SteamId ) ? T( p, "You: {0}", Clock( course.Best[p.SteamId] ) ) : "", Command = admin ? $"/parkour edit {course.Name}" : "" } );
		}
		if ( menu.Buttons.Count == 0 ) menu.Text = T( p, "No course yet." );
		if ( admin && Draft() == null )
		{
			menu.Fields.Add( new PluginMenuField { Id = "name", Label = "New course", Hint = "It starts where you stand" } );
			menu.Buttons.Add( new PluginMenuButton { Label = "Start it here", Icon = "add_location", Bottom = true, Command = "/parkour new {name}" } );
		}
		else if ( admin )
		{
			menu.Buttons.Add( new PluginMenuButton { Label = "Checkpoint here", Icon = "add_location", Bottom = true, Command = "/parkour point" } );
			menu.Buttons.Add( new PluginMenuButton { Label = "Finish here", Icon = "sports_score", Bottom = true, Command = "/parkour finish" } );
			menu.Buttons.Add( new PluginMenuButton { Label = "Undo", Icon = "undo", Bottom = true, Command = "/parkour undo" } );
		}
		ShowMenu( p, menu );
	}

	void Edit( RustPlayer p, ParkourCourse course )
	{
		var menu = new PluginMenu { Title = course.Name, Icon = "directions_run", Color = Accent, Text = $"{course.Points.Count} points with its start, {course.Best.Count} players have a time." };
		menu.Buttons.Add( new PluginMenuButton { Label = "Clear its times", Icon = "timer_off", Command = $"/parkour reset {course.Name}" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Delete the course", Icon = "delete", Color = "#ff5a4d", Command = $"/parkour delete {course.Name}" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Back", Icon = "arrow_back", Command = "/parkour" } );
		ShowMenu( p, menu );
	}

	/// <summary>What players read; the words for admins stay in English.</summary>
	void Translate()
	{
		AddTranslations( "fr", new Dictionary<string, string> {
			["Jump courses and their best times"] = "Des parcours de sauts et leurs meilleurs temps",
			["Jump courses against the clock, drawn by an admin who walks them. /parkour"] = "Des parcours de sauts contre la montre, tracés par un admin qui les marche. /parkour",
			["Back to the last checkpoint"] = "Retour au dernier point",
			["Last checkpoint"] = "Dernier point",
			["The clock starts when you leave"] = "Le chrono part quand tu quittes le départ",
			["Too far from the course: the run is over"] = "Trop loin du parcours : la course est finie",
			["The best time of this course"] = "Le meilleur temps de ce parcours",
			["Your best time"] = "Ton meilleur temps",
			["Your best time is {0}"] = "Ton meilleur temps est {0}",
			["Stand on the start of a course first."] = "Place-toi d'abord sur le départ d'un parcours.",
			["Stand on a start: the clock runs from the moment you leave it."] = "Place-toi sur un départ : le chrono part quand tu le quittes.",
			["No time yet"] = "Pas encore de temps",
			["Best time: {0} by {1}"] = "Meilleur temps : {0} par {1}",
			["Courses"] = "Parcours",
			["You: {0}"] = "Toi : {0}",
			["No course yet."] = "Pas encore de parcours.",
		} );
		AddTranslations( "de", new Dictionary<string, string> {
			["Jump courses and their best times"] = "Sprungstrecken und ihre Bestzeiten",
			["Jump courses against the clock, drawn by an admin who walks them. /parkour"] = "Sprungstrecken gegen die Uhr, von einem Admin abgelaufen. /parkour",
			["Back to the last checkpoint"] = "Zurück zum letzten Checkpoint",
			["Last checkpoint"] = "Letzter Checkpoint",
			["The clock starts when you leave"] = "Die Uhr läuft, sobald du den Start verlässt",
			["Too far from the course: the run is over"] = "Zu weit von der Strecke: der Lauf ist vorbei",
			["The best time of this course"] = "Die Bestzeit dieser Strecke",
			["Your best time"] = "Deine Bestzeit",
			["Your best time is {0}"] = "Deine Bestzeit ist {0}",
			["Stand on the start of a course first."] = "Stell dich zuerst auf den Start einer Strecke.",
			["Stand on a start: the clock runs from the moment you leave it."] = "Stell dich auf einen Start: Die Uhr läuft, sobald du ihn verlässt.",
			["No time yet"] = "Noch keine Zeit",
			["Best time: {0} by {1}"] = "Bestzeit: {0} von {1}",
			["Courses"] = "Strecken",
			["You: {0}"] = "Du: {0}",
			["No course yet."] = "Noch keine Strecke.",
		} );
		AddTranslations( "es", new Dictionary<string, string> {
			["Jump courses and their best times"] = "Recorridos de saltos y sus mejores tiempos",
			["Jump courses against the clock, drawn by an admin who walks them. /parkour"] = "Recorridos de saltos contrarreloj, trazados por un admin a pie. /parkour",
			["Back to the last checkpoint"] = "Volver al último punto de control",
			["Last checkpoint"] = "Último punto",
			["The clock starts when you leave"] = "El reloj empieza cuando sales",
			["Too far from the course: the run is over"] = "Demasiado lejos del recorrido: la carrera ha terminado",
			["The best time of this course"] = "El mejor tiempo de este recorrido",
			["Your best time"] = "Tu mejor tiempo",
			["Your best time is {0}"] = "Tu mejor tiempo es {0}",
			["Stand on the start of a course first."] = "Ponte primero en la salida de un recorrido.",
			["Stand on a start: the clock runs from the moment you leave it."] = "Ponte en una salida: el reloj empieza cuando la dejas.",
			["No time yet"] = "Aún sin tiempo",
			["Best time: {0} by {1}"] = "Mejor tiempo: {0} de {1}",
			["Courses"] = "Recorridos",
			["You: {0}"] = "Tú: {0}",
			["No course yet."] = "Aún no hay recorridos.",
		} );
		AddTranslations( "it", new Dictionary<string, string> {
			["Jump courses and their best times"] = "Percorsi di salti e i loro tempi migliori",
			["Jump courses against the clock, drawn by an admin who walks them. /parkour"] = "Percorsi di salti a tempo, tracciati da un admin a piedi. /parkour",
			["Back to the last checkpoint"] = "Torna all'ultimo checkpoint",
			["Last checkpoint"] = "Ultimo checkpoint",
			["The clock starts when you leave"] = "Il tempo parte quando lasci la partenza",
			["Too far from the course: the run is over"] = "Troppo lontano dal percorso: la corsa è finita",
			["The best time of this course"] = "Il miglior tempo di questo percorso",
			["Your best time"] = "Il tuo miglior tempo",
			["Your best time is {0}"] = "Il tuo miglior tempo è {0}",
			["Stand on the start of a course first."] = "Mettiti prima sulla partenza di un percorso.",
			["Stand on a start: the clock runs from the moment you leave it."] = "Mettiti su una partenza: il tempo parte quando la lasci.",
			["No time yet"] = "Ancora nessun tempo",
			["Best time: {0} by {1}"] = "Miglior tempo: {0} di {1}",
			["Courses"] = "Percorsi",
			["You: {0}"] = "Tu: {0}",
			["No course yet."] = "Ancora nessun percorso.",
		} );
		AddTranslations( "pt", new Dictionary<string, string> {
			["Jump courses and their best times"] = "Percursos de saltos e seus melhores tempos",
			["Jump courses against the clock, drawn by an admin who walks them. /parkour"] = "Percursos de saltos contra o relógio, traçados por um admin a pé. /parkour",
			["Back to the last checkpoint"] = "Voltar ao último checkpoint",
			["Last checkpoint"] = "Último checkpoint",
			["The clock starts when you leave"] = "O relógio começa quando você sai",
			["Too far from the course: the run is over"] = "Longe demais do percurso: a corrida acabou",
			["The best time of this course"] = "O melhor tempo deste percurso",
			["Your best time"] = "Seu melhor tempo",
			["Your best time is {0}"] = "Seu melhor tempo é {0}",
			["Stand on the start of a course first."] = "Primeiro fique na largada de um percurso.",
			["Stand on a start: the clock runs from the moment you leave it."] = "Fique em uma largada: o relógio começa quando você sai dela.",
			["No time yet"] = "Nenhum tempo ainda",
			["Best time: {0} by {1}"] = "Melhor tempo: {0} de {1}",
			["Courses"] = "Percursos",
			["You: {0}"] = "Você: {0}",
			["No course yet."] = "Nenhum percurso ainda.",
		} );
		AddTranslations( "ru", new Dictionary<string, string> {
			["Jump courses and their best times"] = "Трассы с прыжками и их лучшие времена",
			["Jump courses against the clock, drawn by an admin who walks them. /parkour"] = "Трассы с прыжками на время, которые админ размечает пешком. /parkour",
			["Back to the last checkpoint"] = "Вернуться к последней точке",
			["Last checkpoint"] = "Последняя точка",
			["The clock starts when you leave"] = "Время пойдёт, когда ты уйдёшь со старта",
			["Too far from the course: the run is over"] = "Слишком далеко от трассы: забег окончен",
			["The best time of this course"] = "Лучшее время этой трассы",
			["Your best time"] = "Твоё лучшее время",
			["Your best time is {0}"] = "Твоё лучшее время: {0}",
			["Stand on the start of a course first."] = "Сначала встань на старт трассы.",
			["Stand on a start: the clock runs from the moment you leave it."] = "Встань на старт: время пойдёт, когда ты его покинешь.",
			["No time yet"] = "Пока нет времени",
			["Best time: {0} by {1}"] = "Лучшее время: {0}, {1}",
			["Courses"] = "Трассы",
			["You: {0}"] = "Ты: {0}",
			["No course yet."] = "Трасс пока нет.",
		} );
	}
}
