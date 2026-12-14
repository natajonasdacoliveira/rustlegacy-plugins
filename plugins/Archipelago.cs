// Archipelago: this world plays one slot of an Archipelago multiworld (archipelago.gg), alone or as a group. The recipes are taken
// back and shared out among everyone's games; the island earns dollars for a common pot, the pot buys checks, checks send items.
//   /ap                        the window: Shop, Deliveries, Log, Connection
//   /ap buy <number>           buy a check with the common pot: the next one of a path, once its condition is met
//   /ap hud                    show or hide the pot on your screen
//   /ap take <number>          take a delivery that waits for anyone
//   /ap <text>                 talk in the room;   /ap hint <item>   ask where an item is
//   /ap <address:port> <slot>  admins: join a room; with a password, in the window
//   /ap connect force          admins: use this world although it is not a new one
//   /ap continue               admins: after a wipe, go on with the seed in the new world
//   /ap disconnect             admins: this world leaves the seed
// The seed needs the Rust Legacy world of Archipelago (rustlegacy.apworld). A seed keeps its state in
// plugins/data/Archipelago/<seed>-<slot>.json, and worlds.json says which save plays which seed.
// Only the host talks to the room. Install: copy this file into the server's data folder, plugins/Archipelago.cs.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

/// <summary>A pack of items or dollars of the seed.</summary>
public class ApGrant
{
	public string name { get; set; } = "";
	public Dictionary<string, int> give { get; set; } = new Dictionary<string, int>();
	public long dollars { get; set; }
}

/// <summary>A check of the shop.</summary>
public class ApSlot
{
	public long id { get; set; }
	public int segment { get; set; } = 1;
	public long price { get; set; }
	/// <summary>The counter it looks at: "gather:Wood", "kill:zombie", "build:Wood Pillar", "open:crate", "visit:radtown".</summary>
	public string key { get; set; } = "";
	public long amount { get; set; }
}

public class ApPath
{
	public string name { get; set; } = "";
	public List<ApSlot> slots { get; set; } = new List<ApSlot>();
}

/// <summary>Dollars for the pot.</summary>
public class ApIncome
{
	public long gather_per_100 { get; set; }
	public long animal { get; set; }
	public long zombie { get; set; }
	public long mutant { get; set; }
	/// <summary>An AI survivor.</summary>
	public long bot { get; set; }
	/// <summary>For each player online, every payday_minutes.</summary>
	public long payday { get; set; }
	/// <summary>For each stack of loot the seed has not unlocked.</summary>
	public long locked_loot { get; set; }
	public float payday_minutes { get; set; } = 10f;
}

/// <summary>What the Archipelago world decided for this seed (slot_data), under the same names.</summary>
public class ApSeed
{
	public int format { get; set; }
	/// <summary>Item id → the recipe it teaches.</summary>
	public Dictionary<string, string> recipes { get; set; } = new Dictionary<string, string>();
	/// <summary>Recipes nobody starts with.</summary>
	public List<string> locked { get; set; } = new List<string>();
	/// <summary>Item id → what it gives.</summary>
	public Dictionary<string, ApGrant> grants { get; set; } = new Dictionary<string, ApGrant>();
	/// <summary>One list a segment: every group needs one of its entries received, and "A+B" is both.</summary>
	public List<List<List<string>>> gates { get; set; } = new List<List<List<string>>>();
	public List<ApPath> paths { get; set; } = new List<ApPath>();
	public ApIncome income { get; set; } = new ApIncome();
	/// <summary>Explosive Charges that open the vault, the goal.</summary>
	public int vault_charges { get; set; }
	/// <summary>Every recipe an Explosive Charge takes: the vault stays sealed until the last one is received.</summary>
	public List<string> vault_needs { get; set; } = new List<string>();
}

/// <summary>A pack that waits for someone to take it.</summary>
public class ApDelivery
{
	/// <summary>Its place in the list of items received: never twice in a seed.</summary>
	public long Id { get; set; }
	public string Name { get; set; } = "";
	public string From { get; set; } = "";
	public Dictionary<string, int> Items { get; set; } = new Dictionary<string, int>();
}

/// <summary>A seed as this world plays it.</summary>
public class ApState
{
	/// <summary>The world it is played in (WorldSave.LastWipe).</summary>
	public long World { get; set; } = -1;
	/// <summary>How many items of the list were given: the room sends the whole list at each connection.</summary>
	public int ItemIndex { get; set; }
	public long Bank { get; set; }
	/// <summary>"gather:Wood", "kill:zombie"... since the beginning of the seed, everyone together.</summary>
	public Dictionary<string, long> Counters { get; set; } = new Dictionary<string, long>();
	/// <summary>Checks done here, or that the room already had.</summary>
	public List<long> Bought { get; set; } = new List<long>();
	/// <summary>Checks the room has not confirmed.</summary>
	public List<long> Unsent { get; set; } = new List<long>();
	public List<string> Recipes { get; set; } = new List<string>();
	public List<ApDelivery> Deliveries { get; set; } = new List<ApDelivery>();
	/// <summary>SteamIDs already taken back to the starting recipes.</summary>
	public List<string> Reset { get; set; } = new List<string>();
	/// <summary>Radiation towns someone went to.</summary>
	public List<string> Visited { get; set; } = new List<string>();
	/// <summary>Charges the vault took.</summary>
	public int VaultHits { get; set; }
	/// <summary>Charges lit on it that have not blown up yet.</summary>
	public int Burning { get; set; }
	/// <summary>The goal is reached; told to the room at every connection.</summary>
	public bool Won { get; set; }
	/// <summary>SteamIDs who hid the pot.</summary>
	public List<string> NoHud { get; set; } = new List<string>();
	/// <summary>Last one the room sent, to play on while it is away.</summary>
	public ApSeed Seed { get; set; } = new ApSeed();
}

/// <summary>How a world reaches its room.</summary>
public class ApWorld
{
	public string Address { get; set; } = "";
	public string Slot { get; set; } = "";
	public string Password { get; set; } = "";
	/// <summary>Its seed's data file; "" until the room let us in once.</summary>
	public string File { get; set; } = "";
	/// <summary>False after /ap disconnect.</summary>
	public bool On { get; set; } = true;
}

public class ApWorlds
{
	/// <summary>WorldSave.LastWipe → its room.</summary>
	public Dictionary<string, ApWorld> Worlds { get; set; } = new Dictionary<string, ApWorld>();
	/// <summary>The last world that played a seed.</summary>
	public string Last { get; set; } = "";
}

/// <summary>plugins/config/Archipelago.json.</summary>
public class ArchipelagoConfig
{
	/// <summary>Where the vault stands and where it looks (degrees), on open ground away from the radiation.</summary>
	public float VaultX { get; set; } = 36500f;
	public float VaultY { get; set; } = -12000f;
	public float VaultZ { get; set; } = 5522f;
	public float VaultYaw { get; set; }
}

public class Archipelago : RustPlugin
{
	const int Format = 1;
	/// <summary>Lines of the room in the chat every 5 seconds.</summary>
	const int ChatLines = 6;
	const string Lime = "#ccff00";
	/// <summary>Archipelago's own, by Krista Corkos and Christopher Wilson: CC BY-NC 4.0.</summary>
	const string Logo = "ui/archipelago.png";
	const string NotNew = "Start a new world for this seed: someone already built or learned something here.";

	public override string Description => "Play this world as one slot of an Archipelago multiworld: recipes come from other games, checks go out to them. /ap";

	ArchipelagoConfig _config;
	/// <summary>The vault; null: no seed, or it is open.</summary>
	GameObject _vault;
	/// <summary>Around it, clockwise from its left: seen from above, they draw the logo.</summary>
	List<GameObject> _orbs = new List<GameObject>();
	string[] _orbColors = new string[] { "#c97682", "#75c275", "#c994c2", "#d9a07d", "#767ebd", "#eee391" };
	/// <summary>Its light in the sky, to find it from far away; null while nobody can open it.</summary>
	GameObject _beam;
	/// <summary>The light of the lamps over the sign, on the door.</summary>
	GameObject _lamp;
	ApWorlds _worlds;
	/// <summary>The world open now; -1 before it is loaded.</summary>
	long _world = -1;
	/// <summary>The room of this world, or the one being tried; null: this world has nothing to do with Archipelago.</summary>
	ApWorld _room;
	/// <summary>The seed played now; null: the usual game.</summary>
	ApState _state;
	/// <summary>Why the room, or this plugin, said no.</summary>
	string _refusal = "";
	List<string> _log = new List<string>();
	/// <summary>Lines in the chat since the last tick, and those that were one too many.</summary>
	int _told;
	/// <summary>SteamID of who is connecting this world, until it is.</summary>
	string _joining = "";
	/// <summary>SteamIDs already asked for the room of this world.</summary>
	List<string> _asked = new List<string>();
	/// <summary>The window being written is an update: it opens nothing.</summary>
	bool _refreshing;
	/// <summary>Counters and dollars go to the disk every 5 seconds, purchases and items at once.</summary>
	bool _dirty;
	/// <summary>Resources gathered since the last dollar.</summary>
	long _gathered;
	float _nextPayday;
	/// <summary>Crates and airdrops already counted. In memory: a restart brings new ones.</summary>
	List<Guid> _opened = new List<Guid>();
	/// <summary>SteamID → the tab they opened last, refreshed when something happens.</summary>
	Dictionary<string, string> _tabs = new Dictionary<string, string>();
	/// <summary>SteamID → when they last wrote to the room (RealTime.Now).</summary>
	Dictionary<string, float> _saidAt = new Dictionary<string, float>();
	/// <summary>Starting recipes taken back, to give back when the seed is left.</summary>
	List<string> _taken = new List<string>();
	/// <summary>Server settings as they were before the seed.</summary>
	Dictionary<string, float> _settings = new Dictionary<string, float>();

	public override string TileNote( RustPlayer player ) => _state == null ? "" : Money( _state.Bank );

	public override void OnLoaded()
	{
		_config = LoadConfig<ArchipelagoConfig>();
		_worlds = LoadDataFile<ApWorlds>( "worlds" );
		if ( _worlds == null ) _worlds = new ApWorlds();
		AddCommand( "ap", OnAp, "Archipelago: shop, deliveries, log, connection", false, "[text | hint <item> | hud | address:port slot]" );
		AddTile( new PluginTile { Label = "Archipelago", Command = "/ap", Icon = Logo, Category = "Archipelago", Description = "Multiworld randomizer" } );
		Tick();
		Every( 5f, Tick );
	}

	public override void OnUnloaded() => Save();

	public override void OnPlayerConnected( RustPlayer player )
	{
		if ( _state != null ) Welcome( player );
	}

	// ------------------------------------------------------------------ worlds and seeds

	void Tick()
	{
		long world = -1;
		foreach ( var save in Scene.GetAllComponents<WorldSave>() ) if ( save.IsLoaded ) world = save.LastWipe;
		if ( world < 0 ) return;
		if ( _told > ChatLines ) Broadcast( $"{_told - ChatLines} more lines: /ap log" );
		_told = 0;
		if ( world != _world )
		{
			// another save, or a wipe
			if ( _room != null ) Leave();
			_world = world;
			_log.Clear();
			_asked.Clear();
			_refusal = "";
			var room = RoomOf( world );
			if ( room != null && room.On )
			{
				_room = room;
				Enter( room.File );
				ApConnect( room.Address, room.Slot, room.Password );
			}
		}
		if ( _state == null ) { AskForRoom(); return; }
		KeepSettings();
		if ( RealTime.Now >= _nextPayday )
		{
			SetPayday();
			foreach ( var p in Players ) Earn( _state.Seed.income.payday );
		}
		if ( !_dirty ) return;
		Save();
		Hud();
	}

	/// <summary>A world that never had a room: its host is asked for one, once. The plugin is on, so they want to play.</summary>
	void AskForRoom()
	{
		if ( _room != null || RoomOf( _world ) != null ) return;
		foreach ( var p in Players )
		{
			if ( !IsAdmin( p ) || _asked.Contains( p.SteamId ) ) continue;
			_asked.Add( p.SteamId );
			Reply( p, "Which Archipelago room does this world play? Fill in the window, or type <b>/ap archipelago.gg:12345 YourSlot</b>" );
			Connection( p );
		}
	}

	void SetPayday() => _nextPayday = RealTime.Now + Math.Max( 1f, _state.Seed.income.payday_minutes ) * 60f;

	ApWorld RoomOf( long world ) => _worlds.Worlds.ContainsKey( $"{world}" ) ? _worlds.Worlds[$"{world}"] : null;

	/// <summary>The world the seed was last played in, when this one could take over; null: nothing to continue.</summary>
	ApWorld Previous() => _room == null && RoomOf( _world ) == null && _worlds.Worlds.ContainsKey( _worlds.Last ) ? _worlds.Worlds[_worlds.Last] : null;

	/// <summary>This world plays the seed of this file from now on.</summary>
	void Enter( string file )
	{
		_state = LoadDataFile<ApState>( file );
		if ( _state == null ) _state = new ApState();
		_room.File = file;
		_room.On = true;
		if ( _state.World != _world )
		{
			// new, or moved from another world, which lets go of it; everyone starts over here with the recipes received
			_state.World = _world;
			_state.Reset.Clear();
			_state.Burning = 0;
			var others = new List<string>();
			foreach ( var w in _worlds.Worlds ) if ( w.Value.File == file ) others.Add( w.Key );
			foreach ( var key in others ) _worlds.Worlds.Remove( key );
		}
		// another address typed for the same seed is only kept once it answers (OnApConnected)
		var known = RoomOf( _world );
		if ( known == null || known.File != file ) _worlds.Worlds[$"{_world}"] = _room;
		else known.On = true;
		_worlds.Last = $"{_world}";
		SaveDataFile( "worlds", _worlds );
		_gathered = 0;
		_opened.Clear();
		SetPayday();
		// lit before the plugins restarted: they blew up meanwhile, or are about to
		for ( var i = 0; i < _state.Burning; i++ ) Light();
		// 60 m around the middle of their buildings: there, no doubt, and less than half of the radiation's reach
		foreach ( var name in PlaceNames )
		{
			var place = FindPlace( name );
			if ( place != null ) AddZone( name, place.Value, 60f );
		}
		Apply();
	}

	/// <summary>The seed's rules, over the game's.</summary>
	void Apply()
	{
		TakeRecipes();
		KeepSettings();
		if ( _vault == null && !_state.Won && _state.Seed.vault_charges > 0 ) SpawnVault();
		foreach ( var p in Players ) Welcome( p );
		Save();
	}

	/// <summary>Back to the usual game; the seed keeps its file.</summary>
	void Leave()
	{
		ApDisconnect();
		if ( _state != null ) _state.Burning = 0;
		Save();
		_room = null;
		if ( _state == null ) return;
		_state = null;
		RemoveVault();
		foreach ( var p in Players ) RemoveHud( p, "pot" );
		foreach ( var title in _taken )
		{
			var recipe = RecipeOf( title );
			if ( recipe == null ) continue;
			recipe.KnownByDefault = true;
			DefineRecipe( recipe );
		}
		_taken.Clear();
		foreach ( var s in _settings ) SetSetting( s.Key, s.Value );
		_settings.Clear();
	}

	void Save()
	{
		_dirty = false;
		if ( _state != null ) SaveDataFile( _room.File, _state );
	}

	void TakeRecipes()
	{
		foreach ( var title in _state.Seed.locked )
		{
			var recipe = RecipeOf( title );
			if ( recipe == null || !recipe.KnownByDefault ) continue;
			recipe.KnownByDefault = false;
			DefineRecipe( recipe );
			_taken.Add( title );
		}
	}

	/// <summary>What the conditions of the shop need from the server: a path is bought in order, so one that cannot be met would close it.</summary>
	void KeepSettings()
	{
		Force( "rl_zombies", 1f );
		if ( GetSetting( "rl_map" ) == 0f ) Force( "rl_map", 1f );   // the vault is on it
		if ( GetSetting( "rl_mob_scale" ) < 0.34f ) Force( "rl_mob_scale", 0.34f );
		// archipelago/rustlegacy/shop.py counts on one every 15 minutes
		Force( "rl_airdrops", 1f );
		var airdrops = GetSetting( "rl_airdrop_interval" );
		if ( airdrops <= 0f || airdrops > 15f ) Force( "rl_airdrop_interval", 15f );
		Force( "rl_airdrop_min_players", 1f );
	}

	void Force( string setting, float value )
	{
		var now = GetSetting( setting );
		if ( now == value ) return;
		if ( !_settings.ContainsKey( setting ) ) _settings[setting] = now;
		SetSetting( setting, value );
	}

	/// <summary>A player of this seed: once back to the starting recipes, then everything the seed received.</summary>
	void Welcome( RustPlayer p )
	{
		if ( !_state.Reset.Contains( p.SteamId ) && _state.Seed.locked.Count > 0 )
		{
			ResetBlueprints( p.SteamId );
			_state.Reset.Add( p.SteamId );
			Save();
			Reply( p, "This world plays <b>Archipelago</b>: most recipes are hidden in other games. Earn dollars together, buy checks in the shop with <b>/ap</b>, and blow up the vault on your map (G) once its beam lights the sky." );
		}
		foreach ( var title in _state.Recipes ) Teach( p, title );
		Hud( p );
		MarkVault( p );
	}

	/// <summary>Nobody built anything or learned a recipe here.</summary>
	bool IsNew()
	{
		foreach ( var d in Scene.GetAllComponents<DeployableObject>() ) if ( IsPerson( d.OwnerSteamId ) ) return false;
		foreach ( var s in Scene.GetAllComponents<StructurePiece>() ) if ( IsPerson( s.PlacedBy ) ) return false;
		foreach ( var p in Players )
			foreach ( var bp in ItemDatabase.Blueprints )
				if ( !bp.KnownByDefault && p.Crafting.Known.Contains( bp.BlueprintId ) ) return false;
		return true;
	}

	/// <summary>Not "bot:3", nor a plugin's building.</summary>
	static bool IsPerson( string id ) => id != null && id.StartsWith( "7656" );

	void Connect( RustPlayer p, ApWorld room, bool force )
	{
		if ( ServerConfig.LegacyDetails ) { Refuse( p, "Archipelago needs the Legacy+ preset: Vanilla has no zombies and hardly any airdrop. Change it in the server settings." ); return; }
		var known = RoomOf( _world );
		var played = known != null && known.File != "";
		if ( _room != null ) Leave();
		_room = room;
		_joining = p.SteamId;
		if ( played ) room.File = known.File;   // same seed, its room moved to another port: play on while it answers
		if ( !force && !played && !IsNew() )
		{
			Refuse( p, NotNew );
			return;
		}
		_refusal = "";
		if ( room.File != "" ) Enter( room.File );
		ApConnect( room.Address, room.Slot, room.Password );
		Connection( p );
	}

	void Refuse( RustPlayer p, string why )
	{
		_refusal = why;
		Reply( p, why );
		Connection( p );
	}

	public override void OnApConnected( ApRoom room )
	{
		var seed = ApSlotData<ApSeed>();
		if ( seed == null || seed.format != Format ) { Reject( "This seed was made for another version of the Archipelago plugin." ); return; }
		var file = FileOf( room.Seed, room.Slot );
		var known = RoomOf( _world );
		if ( known != null && known.File != "" && known.File != file ) { Reject( "This world already plays another seed. Start a new world for this one." ); return; }
		_refusal = "";
		var isNew = _state == null || _room.File != file;
		if ( isNew ) Enter( file );
		_worlds.Worlds[$"{_world}"] = _room;
		SaveDataFile( "worlds", _worlds );
		_state.Seed = seed;
		if ( isNew ) SetPayday();   // a room that comes and goes does not push it back
		// a room that lost its last minute, or was made again from the same seed, is told everything it misses
		foreach ( var id in _state.Bought ) if ( !room.Checked.Contains( id ) && !_state.Unsent.Contains( id ) ) _state.Unsent.Add( id );
		Confirm( room.Checked );
		Apply();
		ApCheck( _state.Unsent );
		if ( _state.Won ) ApGoal();
		Say( $"Connected to the room as <b>{Plain( room.Slot )}</b>." );
		foreach ( var p in Players ) if ( p.SteamId == _joining ) Shop( p );   // what comes next
		_joining = "";
		Refresh();
	}

	/// <summary>The room is fine, not for this world. A seed already played here goes on, offline.</summary>
	void Reject( string why )
	{
		if ( _state == null ) Leave();
		else ApDisconnect();
		OnApRefused( why );
	}

	public override void OnApRefused( string reason )
	{
		_refusal = reason;
		Log( Plain( reason ) );
		foreach ( var p in Players ) if ( IsAdmin( p ) ) Reply( p, $"Archipelago: {Plain( reason )}" );
		var known = RoomOf( _world );
		if ( _state != null && known != null && known != _room )
		{
			// a mistyped address: back to the room this world plays
			_room = known;
			_joining = "";
			ApConnect( known.Address, known.Slot, known.Password );
		}
		Refresh();
	}

	public override void OnApDisconnected()
	{
		var asleep = _room != null && _room.Address.Contains( "archipelago.gg" ) ? " Open the room's page on archipelago.gg to wake it." : "";
		Say( (_state == null ? "The room does not answer. Trying again." : "The room does not answer. Play on: what you buy is sent when it is back.") + asleep );
		Refresh();
	}

	public override void OnApChecked( List<long> locations )
	{
		if ( _state == null ) return;
		Confirm( locations );
		Save();
		Refresh();
	}

	/// <summary>The room has these checks; one it got another way (!collect, another computer) is done without paying.</summary>
	void Confirm( List<long> locations )
	{
		foreach ( var id in locations )
		{
			_state.Unsent.Remove( id );
			if ( !_state.Bought.Contains( id ) ) _state.Bought.Add( id );
		}
	}

	public override void OnApMessage( string text ) => Say( text );

	/// <summary>"&lt;seed&gt;-&lt;slot&gt;", with a number after a slot name that a file name cannot have.</summary>
	static string FileOf( string seed, string slot )
	{
		var name = $"{seed}-{slot}";
		var clean = PluginForm.Clean( name );
		if ( clean == name && name.Length <= 64 ) return name;
		uint hash = 2166136261;
		foreach ( var c in name ) hash = (hash ^ c) * 16777619;
		return $"{(clean.Length > 50 ? clean.Substring( 0, 50 ) : clean)} {hash}";
	}

	// ------------------------------------------------------------------ items

	public override void OnApItems( int index, List<ApItem> items )
	{
		if ( _state == null ) return;
		var given = _state.ItemIndex;
		var ready = VaultReady();
		var news = new List<string>();
		var learned = new List<string>();
		for ( var i = 0; i < items.Count; i++ )
		{
			var item = items[i];
			var isNew = index + i >= given;
			var id = $"{item.Id}";
			var name = item.Name;   // a number until the room has sent the names
			if ( _state.Seed.recipes.ContainsKey( id ) )
			{
				var title = _state.Seed.recipes[id];
				name = title;
				if ( !_state.Recipes.Contains( title ) )
				{
					_state.Recipes.Add( title );
					learned.Add( title );
				}
			}
			else if ( isNew && _state.Seed.grants.ContainsKey( id ) )
			{
				var grant = _state.Seed.grants[id];
				name = grant.name;
				_state.Bank += grant.dollars;
				if ( grant.give.Count > 0 ) _state.Deliveries.Add( new ApDelivery { Id = index + i, Name = grant.name, From = item.From, Items = new Dictionary<string, int>( grant.give ) } );
			}
			if ( isNew ) news.Add( $"{Plain( name )} from {Plain( item.From )}" );
		}
		_state.ItemIndex = Math.Max( given, index + items.Count );
		Save();   // before anyone hears of it: a crash here must not give twice
		// the others were taught when they were received, or when the player came
		foreach ( var p in Players ) foreach ( var title in learned ) Teach( p, title );
		Hud();
		if ( !ready && VaultReady() && _vault != null )
		{
			DressVault();
			// not through Say: many items at once fill the chat, and this line must not be the one too many
			var line = $"<b>The vault can be opened!</b> You have every recipe of the Explosive Charge: follow the beam, {Charges( _state.Seed.vault_charges )} will do it.";
			Log( line );
			Broadcast( line );
		}
		else if ( news.Count + learned.Count > 0 && _vault != null ) DressVault();   // one recipe less on its sign
		if ( news.Count == 0 ) return;
		// what came while the room was away has no line of its own from the room; a lone item is the very first one, live
		if ( index == 0 && items.Count > 1 ) foreach ( var line in news ) Say( line );
		var text = news.Count <= 3 ? string.Join( "\n", news ) : $"{news.Count} items. /ap for the list";
		foreach ( var p in Players ) Notify( p, new PluginNotice { Id = "ap", Title = "Received", Text = text, Icon = Logo, Color = Lime, Seconds = 6f } );
		Refresh();
	}

	void Take( RustPlayer p, string number )
	{
		if ( _state == null ) return;
		if ( p.IsDead ) { Reply( p, "Respawn first." ); return; }
		if ( Playing( p ) != "" ) { Reply( p, "Not during a game." ); return; }
		ApDelivery pack = null;
		foreach ( var d in _state.Deliveries ) if ( $"{d.Id}" == number ) pack = d;
		if ( pack == null ) { Deliveries( p ); return; }
		var left = new Dictionary<string, int>();
		foreach ( var item in pack.Items )
		{
			var rest = Give( p, item.Key, item.Value );
			if ( rest > 0 ) left[item.Key] = rest;
		}
		pack.Items = left;
		if ( left.Count == 0 ) _state.Deliveries.Remove( pack );
		else Reply( p, "Your inventory is full: the rest waits here." );
		Save();
		Deliveries( p );
		Refresh();
	}

	// ------------------------------------------------------------------ what everyone does: counters and dollars

	/// <summary>Not during a mini-game: what is done there is not done on the island.</summary>
	bool Plays( RustPlayer p ) => _state != null && p != null && Playing( p ) == "";

	void Count( string key, long n )
	{
		_state.Counters[key] = Counter( key ) + n;
		_dirty = true;
	}

	long Counter( string key ) => _state.Counters.ContainsKey( key ) ? _state.Counters[key] : 0;

	void Earn( long dollars )
	{
		if ( dollars <= 0 ) return;
		_state.Bank += dollars;
		_dirty = true;
	}

	public override int? OnGather( RustPlayer player, ItemDefinition item, int amount )
	{
		if ( !Plays( player ) || amount <= 0 ) return null;
		Count( $"gather:{item.Title}", amount );
		var rate = _state.Seed.income.gather_per_100;
		if ( rate <= 0 ) return null;
		_gathered += amount * rate;
		Earn( _gathered / 100 );
		_gathered = _gathered % 100;
		return null;
	}

	public override void OnAnimalKilled( string kind, string species, Vector3 position, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		if ( !Plays( killer ) ) return;
		Count( $"kill:{kind}", 1 );
		var income = _state.Seed.income;
		if ( kind == "animal" ) Earn( income.animal );
		else if ( kind == "zombie" ) Earn( income.zombie );
		else if ( kind == "mutant" ) Earn( income.mutant );
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		if ( Plays( killer ) ) Earn( _state.Seed.income.bot );
	}

	public override void OnBuilt( RustPlayer player, GameObject placed )
	{
		if ( !Plays( player ) ) return;
		var item = PlacedItem( placed );
		if ( item == null ) return;
		Count( $"build:{item.Title}", 1 );
		if ( item.Title == Charge && _vault != null && _vault.GetBounds().Grow( 12f ).Contains( placed.WorldPosition ) )
		{
			_state.Burning++;
			Save();   // the plugins can restart before it blows
			Light();
		}
	}

	/// <summary>A charge on the vault blows up by itself after 5 s; the prop takes no damage from it.</summary>
	void Light()
	{
		var seed = _state;
		After( 5.2f, () => HitVault( seed ) );
	}

	public override bool? CanLoot( RustPlayer player, GameObject container )
	{
		if ( !Plays( player ) ) return null;
		// the crates of the island and the airdrops, not a bag on the ground (nor a mob's)
		if ( container.Tags.Has( "lootable" ) && container.Components.Get<LootSack>() == null && !_opened.Contains( container.Id ) )
		{
			_opened.Add( container.Id );
			Count( container.Components.Get<SupplyCrate>() != null ? "open:airdrop" : "open:crate", 1 );
		}
		return SellLocked( player, container ) ? false : null;
	}

	/// <summary>What the seed has not unlocked leaves the container for the pot. Here and not when the loot is drawn: crates filled before
	/// the connection and the survivors' own weapons come this way too. True: nothing is left.</summary>
	bool SellLocked( RustPlayer p, GameObject container )
	{
		var box = container.Components.Get<ItemContainer>();
		if ( box == null ) return false;
		// what players stored is theirs: a world used "anyway" keeps its chests
		var placed = container.Components.Get<DeployableObject>();
		if ( placed != null && IsPerson( placed.OwnerSteamId ) ) return false;
		var sold = new List<string>();
		for ( var i = 0; i < box.Slots.Count; i++ )
		{
			var stack = box.Get( i );
			if ( stack.IsEmpty || !IsLocked( stack.Definition ) ) continue;
			sold.Add( stack.Definition.Title );
			box.SetSlot( i, ItemStack.Empty );   // the last one takes a crate or a bag away by itself
		}
		if ( sold.Count == 0 ) return false;
		var dollars = sold.Count * _state.Seed.income.locked_loot;
		Earn( dollars );
		Notify( p, new PluginNotice { Id = "loot", Title = $"+{Money( dollars )}", Text = $"Not unlocked yet: {string.Join( ", ", sold )}", Icon = "lock", Color = Lime, Seconds = 4f } );
		return box.IsEmpty;
	}

	/// <summary>Weapons, attachments, armor, tools and explosives of the seed, until their recipe comes; blueprints and research kits always.</summary>
	bool IsLocked( ItemDefinition item )
	{
		if ( item == null ) return false;
		if ( item.Kind == ItemKind.Blueprint || item.IsResearchKit ) return true;
		var limited = item.Kind == ItemKind.Weapon || item.Kind == ItemKind.Tool || item.Kind == ItemKind.Armor || item.IsWeaponMod || item.Title == "Explosives" || item.Title == "Explosive Charge";
		return limited && _state.Seed.locked.Contains( item.Title ) && !_state.Recipes.Contains( item.Title );
	}

	// ------------------------------------------------------------------ the vault: the goal

	const string Charge = "Explosive Charge";

	static string Charges( int n ) => n == 1 ? "1 Explosive Charge" : $"{n} Explosive Charges";

	/// <summary>The recipes of the charge the multiworld still keeps.</summary>
	List<string> ToFind()
	{
		var missing = new List<string>();
		foreach ( var title in _state.Seed.vault_needs ) if ( !_state.Recipes.Contains( title ) ) missing.Add( title );
		return missing;
	}

	bool VaultReady() => ToFind().Count == 0;

	/// <summary>"A, B and C".</summary>
	static string Listed( List<string> names ) => names.Count < 2 ? string.Join( "", names ) : $"{string.Join( ", ", names.GetRange( 0, names.Count - 1 ) )} and {names[names.Count - 1]}";

	/// <summary>Nobody walls it in, nor wastes a charge on it.</summary>
	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( _vault == null || Meters( position, _vault.WorldPosition ) > 15 ) return null;
		var charge = item.Title == Charge;
		if ( charge && VaultReady() ) return null;
		Reply( player, charge ? $"The vault is sealed until the multiworld sends {Listed( ToFind() )}." : "Too close to the vault." );
		return false;
	}

	void SpawnVault()
	{
		float x = _config.VaultX, y = _config.VaultY, z = _config.VaultZ, yaw = _config.VaultYaw;
		_vault = SpawnProp( "models/plugins/archipelago_vault.vmdl", new Vector3( x, y, z ), yaw );
		var ahead = yaw * Math.PI / 180.0;
		_lamp = SpawnProp( "", new Vector3( x + (float)Math.Cos( ahead ) * 320f, y + (float)Math.Sin( ahead ) * 320f, z + 100f ), yaw, false );
		SetLight( _lamp, "#d0a26c", 9f );
		for ( var i = 0; i < 6; i++ )
		{
			// on the pylons of the model (tools/blender/archipelago_vault_bpy.py: PYLON, ORB_Z)
			var angle = (90 - 60 * i + yaw) * Math.PI / 180.0;
			_orbs.Add( SpawnProp( "models/plugins/archipelago_orb.vmdl", new Vector3( x + (float)Math.Cos( angle ) * 168f, y + (float)Math.Sin( angle ) * 168f, z + 219f ), yaw, false ) );
		}
		DressVault();
	}

	/// <summary>Sealed: no light, and what it will take. Then the beam, and orbs that go dark as the charges blow.</summary>
	void DressVault()
	{
		int hits = _state.VaultHits, needed = _state.Seed.vault_charges;
		var ready = VaultReady();
		var dark = hits * 6 / needed;
		if ( ready && _beam == null ) _beam = SpawnProp( "models/plugins/archipelago_beam.vmdl", _vault.WorldPosition, _config.VaultYaw, false );
		for ( var i = 0; i < _orbs.Count; i++ )
		{
			SetPropLook( _orbs[i], i < dark ? "#202020" : _orbColors[i] );
			SetLight( _orbs[i], !ready || i < dark ? "" : _orbColors[i], 14f );
		}
		var missing = ToFind().Count;
		SetPropSign( _vault, new PluginSign
		{
			Text = ready ? $"Explosive Charges {hits}/{needed}" : $"Sealed: takes {Charges( needed )}",
			Note = ready ? "Blow it open: the goal of this world" : $"Not yet: {missing} {(missing == 1 ? "recipe" : "recipes")} to find",
			Icon = Logo, Color = ready ? Lime : "#9a9a9a", Size = 40f, Raise = 3.2f, Meters = ready ? 70f : 25f,
		} );
		foreach ( var p in Players ) MarkVault( p );
	}

	void HitVault( ApState seed )
	{
		if ( seed != _state ) return;
		_state.Burning--;
		_dirty = true;
		if ( _vault == null ) return;   // one too many
		_state.VaultHits++;
		_state.Won = _state.VaultHits >= _state.Seed.vault_charges;
		Save();
		if ( _state.Won )
		{
			PlayEffect( new PluginEffect { Name = "Explosion", Scale = 3f }, _vault.GetBounds().Center );
			RemoveVault();
			ApGoal();
			Say( "<b>The vault is open: goal reached!</b> The shop stays open for the other games." );
		}
		else DressVault();
		Refresh();
	}

	void RemoveVault()
	{
		if ( _vault == null ) return;
		RemoveProp( _vault );
		if ( _beam != null ) RemoveProp( _beam );
		_beam = null;
		RemoveProp( _lamp );
		foreach ( var orb in _orbs ) RemoveProp( orb );
		_orbs.Clear();
		_vault = null;
		foreach ( var p in Players ) RemoveMapIcon( p, "vault" );
	}

	void MarkVault( RustPlayer p )
	{
		if ( _vault != null ) SetMapIcon( p, "vault", _vault.WorldPosition, new PluginMapIcon { Icon = Logo, Color = "#ffffff", Size = 28f, Label = VaultReady() ? $"Vault {_state.VaultHits}/{_state.Seed.vault_charges}" : "Vault (sealed)", OnCompass = VaultReady() } );
	}

	public override void OnZoneEnter( RustPlayer player, PluginZone zone )
	{
		if ( !Plays( player ) || _state.Visited.Contains( zone.ZoneId ) ) return;
		_state.Visited.Add( zone.ZoneId );
		Count( "visit:radtown", 1 );
	}

	// ------------------------------------------------------------------ the shop

	ApPath PathOf( long location )
	{
		foreach ( var path in _state.Seed.paths )
			foreach ( var s in path.slots ) if ( s.id == location ) return path;
		return null;
	}

	/// <summary>The first slot of a path nobody bought; null: all done.</summary>
	ApSlot NextOf( ApPath path )
	{
		foreach ( var s in path.slots ) if ( !_state.Bought.Contains( s.id ) ) return s;
		return null;
	}

	/// <summary>Why this slot cannot be bought now; "": it can. The same gates as the logic of the Archipelago world.</summary>
	string WhyNot( ApSlot slot )
	{
		if ( _state.Bought.Contains( slot.id ) ) return "Already bought.";
		if ( NextOf( PathOf( slot.id ) ) != slot ) return "Buy the one before first.";
		var gate = Missing( slot.segment );
		if ( gate != "" ) return $"Needs {gate} from the multiworld.";
		if ( Counter( slot.key ) < slot.amount ) return $"{Asks( slot )} ({Counter( slot.key ):n0}/{slot.amount:n0})";
		if ( _state.Bank < slot.price ) return $"{Money( slot.price - _state.Bank )} more needed.";
		return "";
	}

	/// <summary>Recipes still to receive before a segment opens; "": it is open.</summary>
	string Missing( int segment )
	{
		var missing = new List<string>();
		for ( var i = 0; i < segment && i < _state.Seed.gates.Count; i++ )
			foreach ( var group in _state.Seed.gates[i] )
				if ( !HasOne( group ) ) missing.Add( group.Count == 1 ? group[0].Replace( "+", " and " ) : "a gun with its ammo" );
		return string.Join( " and ", missing );
	}

	bool HasOne( List<string> group )
	{
		foreach ( var entry in group )
		{
			var all = true;
			foreach ( var recipe in entry.Split( '+' ) ) if ( !_state.Recipes.Contains( recipe ) ) all = false;
			if ( all ) return true;
		}
		return false;
	}

	/// <summary>"Gather 300 Wood".</summary>
	static string Asks( ApSlot slot )
	{
		var many = slot.amount > 1 ? "s" : "";
		var what = slot.key.Substring( slot.key.IndexOf( ':' ) + 1 );
		if ( slot.key.StartsWith( "gather:" ) ) return $"Gather {slot.amount:n0} {what}";
		if ( slot.key.StartsWith( "kill:" ) ) return $"Kill {slot.amount} {what}{many}";
		if ( slot.key.StartsWith( "build:" ) ) return $"Build {slot.amount} x {what}";
		if ( slot.key.StartsWith( "open:" ) ) return $"Open {slot.amount} {what}{many}";
		return $"Visit {slot.amount} radiation town{many}";
	}

	static string IconOf( ApSlot slot )
	{
		if ( slot.key.StartsWith( "kill:" ) ) return "my_location";
		if ( slot.key == "open:airdrop" ) return "flight";
		if ( slot.key.StartsWith( "open:" ) ) return "inventory_2";
		return "warning";
	}

	/// <summary>Buys a check for everyone. False: refused, and told why.</summary>
	bool Buy( RustPlayer p, long location )
	{
		var path = _state == null ? null : PathOf( location );
		if ( path == null ) { Reply( p, "No such check." ); return false; }
		ApSlot slot = null;
		foreach ( var s in path.slots ) if ( s.id == location ) slot = s;
		var why = WhyNot( slot );
		if ( why != "" ) { Reply( p, why ); return false; }
		_state.Bank -= slot.price;
		_state.Bought.Add( slot.id );
		_state.Unsent.Add( slot.id );
		Save();   // paid and done on the disk before the room hears of it
		ApCheck( new List<long> { slot.id }, p.DisplayName );
		// online, the room says who got what
		if ( !ApOnline ) Say( $"<b>{Plain( p.DisplayName )}</b> bought {path.name} {path.slots.IndexOf( slot ) + 1}. It is sent when the room is back." );
		return true;
	}

	/// <summary>Checks that only wait for a click.</summary>
	int Ready()
	{
		var ready = 0;
		foreach ( var path in _state.Seed.paths )
		{
			var next = NextOf( path );
			if ( next != null && WhyNot( next ) == "" ) ready++;
		}
		return ready;
	}

	void Hud()
	{
		foreach ( var p in Players ) Hud( p );
	}

	void Hud( RustPlayer p )
	{
		if ( _state.NoHud.Contains( p.SteamId ) ) { RemoveHud( p, "pot" ); return; }
		var ready = Ready();
		SetHud( p, "pot", new PluginHudBlock
		{
			X = 93f, Y = 2f, Look = "card", Row = true, Icon = Logo, IconSize = 44f, Color = Lime,
			Text = $"<b>{Money( _state.Bank )}</b>{(ready > 0 ? $"\n{ready} check{(ready > 1 ? "s" : "")} to buy: /ap" : "")}",
		} );
	}

	void ToggleHud( RustPlayer p )
	{
		if ( _state == null ) return;
		if ( !_state.NoHud.Remove( p.SteamId ) ) _state.NoHud.Add( p.SteamId );
		Save();
		Hud( p );
		Reply( p, _state.NoHud.Contains( p.SteamId ) ? "The pot is hidden: /ap hud shows it again." : "The pot is on your screen." );
	}

	// ------------------------------------------------------------------ recipes come from the room only

	public override bool? CanResearch( RustPlayer player, ItemDefinition item ) => Learns( player );

	public override bool? CanUseItem( RustPlayer player, ItemDefinition item ) => item.Kind == ItemKind.Blueprint ? Learns( player ) : null;

	bool? Learns( RustPlayer p )
	{
		if ( _state == null ) return null;
		Reply( p, "Recipes come from the multiworld." );
		return false;
	}

	// ------------------------------------------------------------------ the window

	void OnAp( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		var rest = cmd.Args.Length > 1 ? string.Join( " ", cmd.Args.Skip( 1 ) ) : "";
		if ( IsAddress( what ) )
		{
			// "/ap archipelago.gg:12345 My Slot"
			if ( !IsAdmin( p ) ) Reply( p, "Only the host and the admins connect this world." );
			else Try( p, cmd.Args[0], rest.Trim(), "" );
		}
		else if ( what == "connect" || what == "continue" || what == "disconnect" )
		{
			if ( !IsAdmin( p ) ) { Reply( p, "Only the host and the admins connect this world." ); return; }
			if ( what == "disconnect" ) Disconnect( p );
			else if ( what == "continue" ) Continue( p );
			else OnConnect( p, cmd );
		}
		else if ( what == "buy" )
		{
			long location = 0;
			long.TryParse( rest, out location );
			if ( Buy( p, location ) ) Refresh();
			if ( _state != null ) Shop( p );
		}
		else if ( what == "hud" ) ToggleHud( p );
		else if ( what == "take" ) Take( p, rest );
		else if ( what == "hint" ) Talk( p, $"!hint {rest}", true );
		else if ( what == "say" ) Talk( p, rest, false );
		else if ( what == "log" ) ShowLog( p );
		else if ( what == "connection" || _state == null ) Connection( p );
		else if ( what == "deliveries" ) Deliveries( p );
		else if ( what == "" || what == "shop" ) Shop( p );
		else Talk( p, string.Join( " ", cmd.Args ), false );
	}

	/// <summary>"archipelago.gg:12345": a colon, then a port to the end.</summary>
	static bool IsAddress( string word )
	{
		var port = 0;
		var colon = word.LastIndexOf( ':' );
		return colon > 0 && int.TryParse( word.Substring( colon + 1 ), out port ) && port > 0;
	}

	void OnConnect( RustPlayer p, ChatCommand cmd )
	{
		if ( cmd.Arg( 1 ) == "force" )
		{
			if ( _room == null || _state != null ) Connection( p );
			else Connect( p, _room, true );
			return;
		}
		Try( p, cmd.Args.Length > 1 ? cmd.Args[1].Trim() : "", cmd.Args.Length > 2 ? cmd.Args[2].Trim() : "", cmd.Args.Length > 3 ? cmd.Args[3] : "" );
	}

	void Try( RustPlayer p, string address, string slot, string password )
	{
		if ( address == "" || slot == "" ) { Reply( p, "The address and the name of your slot: <b>/ap archipelago.gg:12345 YourSlot</b>, or in the window." ); Connection( p, address, slot ); return; }
		var room = new ApWorld { Address = address, Slot = slot, Password = password };
		var known = RoomOf( _world );
		// the window never shows the password back: left empty, it is the one that worked
		if ( room.Password == "" && known != null && known.Address == address && known.Slot == slot ) room.Password = known.Password;
		Connect( p, room, false );
	}

	void Continue( RustPlayer p )
	{
		var before = Previous();
		if ( before == null ) { Connection( p ); return; }
		Connect( p, new ApWorld { Address = before.Address, Slot = before.Slot, Password = before.Password, File = before.File }, false );
	}

	void Disconnect( RustPlayer p )
	{
		var known = RoomOf( _world );
		if ( known != null ) { known.On = false; SaveDataFile( "worlds", _worlds ); }
		if ( _room != null ) Leave();
		_refusal = "";
		Connection( p );
	}

	/// <summary>Lines that start with "!" are commands of the room (!release gives everything away): for the admins, hints aside.</summary>
	void Talk( RustPlayer p, string text, bool hint )
	{
		if ( text.Trim() == "" || text == "!hint " ) { Reply( p, hint ? "/ap hint <item>" : "/ap say <text>" ); return; }
		if ( !ApOnline ) { Reply( p, "The room is not connected." ); return; }
		var command = text.TrimStart().StartsWith( "!" );
		if ( !hint && command && !IsAdmin( p ) ) { Reply( p, "Commands of the room are for the host and the admins." ); return; }
		if ( AdminMutes.Of( p.SteamId, false ) != null ) { Reply( p, "You are muted." ); return; }
		// every player of every game of the room reads it
		if ( _saidAt.ContainsKey( p.SteamId ) && RealTime.Now - _saidAt[p.SteamId] < 2f ) { Reply( p, "Wait 2 seconds between two lines." ); return; }
		_saidAt[p.SteamId] = RealTime.Now;
		// the room only knows the slot, and takes a line that starts with "!" for a command, whatever the player's name
		ApSay( command ? text : $"{p.DisplayName.TrimStart( '!', ' ' )}: {text}" );
	}

	PluginMenu Window( RustPlayer p, string tab, string text )
	{
		_tabs[p.SteamId] = tab;
		var menu = new PluginMenu { Title = "Archipelago", Icon = Logo, Color = Lime, Text = text, Wide = true, KeepOpen = true, Refresh = _refreshing };
		if ( _state != null )
		{
			menu.Stats.Add( new PluginMenuStat { Label = "Pot", Value = Money( _state.Bank ), Icon = "payments", Color = Lime } );
			menu.Stats.Add( new PluginMenuStat { Label = "Recipes", Value = $"{_state.Recipes.Count}/{_state.Seed.recipes.Count}", Icon = "menu_book" } );
			menu.Stats.Add( new PluginMenuStat { Label = "Room", Value = ApOnline ? "Connected" : "Offline", Icon = ApOnline ? "link" : "link_off" } );
			menu.Tabs.Add( Tab( "Shop", "shop", "storefront", tab ) );
			menu.Tabs.Add( Tab( _state.Deliveries.Count > 0 ? $"Deliveries ({_state.Deliveries.Count})" : "Deliveries", "deliveries", "inventory_2", tab ) );
		}
		menu.Tabs.Add( Tab( "Log", "log", "history", tab ) );
		menu.Tabs.Add( Tab( "Connection", "connection", "link", tab ) );
		return menu;
	}

	static PluginMenuButton Tab( string label, string name, string icon, string open ) =>
		new PluginMenuButton { Label = label, Command = $"/ap {name}", Icon = icon, Selected = name == open };

	/// <summary>Each path: the check to buy now; the one after is in its tooltip.</summary>
	void Shop( RustPlayer p )
	{
		var menu = Window( p, "shop", $"{Goal()}\nEvery check sends an item to someone in the multiworld. The pot and the counters are everyone's.{NextGate()}" );
		foreach ( var path in _state.Seed.paths )
		{
			var next = NextOf( path );
			var at = next == null ? path.slots.Count : path.slots.IndexOf( next );
			var group = $"{path.name}  {at}/{path.slots.Count}";
			if ( next == null ) { menu.Buttons.Add( new PluginMenuButton { Label = "All done", Icon = "check", Group = group } ); continue; }
			var why = WhyNot( next );
			var gate = Missing( next.segment );
			var have = Math.Min( Counter( next.key ), next.amount );
			menu.Buttons.Add( new PluginMenuButton
			{
				Label = $"Check {at + 1}",
				Description = gate != "" ? $"Needs {gate}" : $"{Asks( next )} ({have:n0}/{next.amount:n0})",
				Note = Money( next.price ),
				Item = ItemOf( next ),
				Icon = ItemOf( next ) == "" ? IconOf( next ) : "",
				Group = group,
				Command = $"/ap buy {next.id}",
				Disabled = why != "",
				Tooltip = (why == "" ? "Buy it." : why) + (at + 1 < path.slots.Count ? $" Then: {Asks( path.slots[at + 1] )}, {Money( path.slots[at + 1].price )}." : ""),
				Color = why == "" ? Lime : "",
				Bar = next.amount > 0 ? (float)have / next.amount : 1f,
			} );
		}
		ShowMenu( p, menu );
	}

	static string ItemOf( ApSlot slot ) => slot.key.StartsWith( "gather:" ) || slot.key.StartsWith( "build:" ) ? slot.key.Substring( slot.key.IndexOf( ':' ) + 1 ) : "";

	string Goal() => _state.Won ? "<b>Goal reached!</b> The shop stays open for the other games."
		: VaultReady() ? $"Goal: blow up the <b>vault</b> on your map (G) with Explosive Charges ({_state.VaultHits}/{_state.Seed.vault_charges})."
		: $"Goal: blow up the <b>vault</b> on your map (G) with {Charges( _state.Seed.vault_charges )}. Still to find: {Listed( ToFind() )}.";

	/// <summary>The first recipes that hold the paths back; "": none. The gates are the same for the four paths.</summary>
	string NextGate()
	{
		foreach ( var path in _state.Seed.paths )
			foreach ( var s in path.slots )
			{
				var gate = Missing( s.segment );
				if ( gate != "" ) return $"\nFrom check {path.slots.IndexOf( s ) + 1}, every path needs <b>{gate}</b>.";
			}
		return "";
	}

	void Deliveries( RustPlayer p )
	{
		var menu = Window( p, "deliveries", _state.Deliveries.Count == 0 ? "Packs from the multiworld wait here. Anyone can take them, once." : "Anyone can take these, once." );
		foreach ( var d in _state.Deliveries )
		{
			var what = new List<string>();
			var first = "";
			foreach ( var item in d.Items )
			{
				if ( first == "" ) first = item.Key;
				what.Add( $"{item.Value} x {item.Key}" );
			}
			menu.Buttons.Add( new PluginMenuButton { Label = d.Name, Description = string.Join( ", ", what ), Note = $"from {Plain( d.From )}", Item = first, Command = $"/ap take {d.Id}" } );
		}
		ShowMenu( p, menu );
	}

	void ShowLog( RustPlayer p )
	{
		var menu = Window( p, "log", _log.Count == 0 ? "Nothing yet. <b>/ap hello</b> talks in the room, <b>/ap hint Furnace</b> asks where an item is." : string.Join( "\n", _log ) );
		ShowMenu( p, menu );
	}

	void Connection( RustPlayer p ) => Connection( p, "", "" );

	/// <param name="address">What they typed so far; "": the room of this world.</param>
	void Connection( RustPlayer p, string address, string slot )
	{
		var text = _state != null ? $"This world plays the slot <b>{Plain( _room.Slot )}</b>{(IsAdmin( p ) ? $" on {Plain( _room.Address )}" : "")}."
			: "Which room does this world play? Its address is on the room's page, the slot name is the one in your YAML file. The world must be <b>new</b>. First time? The guide is on <b>github.com/rustlegacyio/rustlegacy-archipelago</b>";
		if ( _refusal != "" ) text = _state != null ? $"<b>{Plain( _refusal )}</b>\n{text}" : $"<b>{Plain( _refusal )}</b>";
		else if ( _room != null && !ApOnline ) text = $"<b>Connecting...</b>\n{text}";
		var clash = new List<string>();
		foreach ( var name in new string[] { "Economy", "Kits", "Give", "Cases", "Casino", "Quests", "WipeBlock", "NoMobs", "Creative" } ) if ( HasPlugin( name ) ) clash.Add( name );
		if ( clash.Count > 0 ) text += $"\nThese plugins change what the seed counts on: {string.Join( ", ", clash )}.";
		var menu = Window( p, "connection", text );
		menu.Footer = "Archipelago logo: Krista Corkos and Christopher Wilson, CC BY-NC 4.0";
		if ( !IsAdmin( p ) ) { ShowMenu( p, menu ); return; }
		var before = Previous();
		if ( before != null )
			menu.Buttons.Add( new PluginMenuButton { Label = "Continue this seed in the new world", Description = $"{Plain( before.Slot )}: the pot, the recipes and the checks move here, the old world lets go of them", Icon = "redo", Command = "/ap continue", Color = Lime } );
		if ( _refusal == NotNew && _room != null && _state == null )
			menu.Buttons.Add( new PluginMenuButton { Label = "Use this world anyway", Description = "Everyone loses the recipes they learned; what is built or stored stays", Icon = "warning", Command = "/ap connect force", Color = "#ff8c42" } );
		var room = _room != null ? _room : RoomOf( _world );
		menu.Fields.Add( new PluginMenuField { Id = "address", Label = "Address and port", Type = "free", Placeholder = "archipelago.gg:12345", Value = address != "" ? address : room != null ? room.Address : "" } );
		menu.Fields.Add( new PluginMenuField { Id = "slot", Label = "Slot name", Type = "free", Placeholder = "Island", Value = slot != "" ? slot : room != null ? room.Slot : "" } );
		menu.Fields.Add( new PluginMenuField { Id = "password", Label = "Password", Type = "secret", Hint = "Only if the room has one" } );
		menu.Buttons.Add( new PluginMenuButton { Label = "Connect", Icon = "link", Command = "/ap connect {address} {slot} {password}" } );
		if ( _state != null ) menu.Buttons.Add( new PluginMenuButton { Label = "Disconnect", Description = "This world goes back to the usual game; the seed is kept", Icon = "link_off", Command = "/ap disconnect" } );
		ShowMenu( p, menu );
	}

	/// <summary>Something happened: the pot on the screens, and the windows left open.</summary>
	void Refresh()
	{
		if ( _state != null ) Hud();
		foreach ( var p in Players )
		{
			var tab = _tabs.ContainsKey( p.SteamId ) ? _tabs[p.SteamId] : "";
			_refreshing = true;
			if ( tab == "connection" || tab != "" && tab != "log" && _state == null ) Connection( p );
			else if ( tab == "shop" ) Shop( p );
			else if ( tab == "deliveries" ) Deliveries( p );
			else if ( tab == "log" ) ShowLog( p );
			_refreshing = false;
		}
	}

	/// <summary>In the chat of everyone and in the log. A game that gives all its items away (!release) prints a hundred lines: the chat gets the
	/// first ones.</summary>
	void Say( string line )
	{
		Log( line );
		_told++;
		if ( _told <= ChatLines ) Broadcast( line );
	}

	/// <param name="line">Names of other people in it: through <see cref="Plain"/> first.</param>
	void Log( string line )
	{
		_log.Insert( 0, line );
		if ( _log.Count > 60 ) _log.RemoveAt( 60 );
	}

	/// <summary>Names and lines from the room are other people's: no tag of theirs in our windows.</summary>
	static string Plain( string text ) => (text == null ? "" : text).Replace( '<', '(' ).Replace( '>', ')' );

	static string Money( long amount ) => $"${amount:n0}";
}
