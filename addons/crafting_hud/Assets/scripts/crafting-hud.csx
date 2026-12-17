using System;
using System.Collections.Generic;
using System.Linq;
using RustLegacy;
using Sandbox;
using Sandbox.UI;

if ( Game.ActiveScene != null && !Networking.IsDedicatedServer )
{
	foreach ( var old in Game.ActiveScene.FindAllWithTag( "crafting-hud-local" ) ) old.Destroy();
	var gameObject = Game.ActiveScene.CreateObject();
	gameObject.Name = "Crafting HUD";
	gameObject.Tags.Add( "crafting-hud-local" );
	gameObject.Flags = GameObjectFlags.NotSaved;
	gameObject.NetworkMode = NetworkMode.Never;
	gameObject.Components.Create<ScreenPanel>().ZIndex = 95;
	gameObject.Components.Create<CraftingHudControls>();
}

public class CraftingHudPreferences
{
	public List<string> Favorites { get; set; } = new List<string>();
	public string PinnedRecipe { get; set; }
}

public class CraftingHudControls : Component
{
	const string Text = "color: #f4f2ed; font-size: 15px; font-weight: 700; white-space: nowrap;";
	const string Selected = "background-color: #41472a; color: #e6f19e;";
	const string Normal = "background-color: #383737; color: #f4f2ed;";
	const string Disabled = "background-color: #272727; color: #a09d95;";
	const string HiddenRow = "crafting-hud-filtered";
	readonly HashSet<string> _favorites = new HashSet<string>( StringComparer.Ordinal );
	readonly HashSet<Panel> _hidden = new HashSet<Panel>();
	readonly List<IngredientLine> _ingredients = new List<IngredientLine>();
	InventoryScreen _inventory;
	ScreenPanel _screen;
	Panel _toolbar;
	StyleSheet _filterStyle;
	Label _filter;
	Label _favorite;
	Label _pin;
	Label _empty;
	Panel _card;
	Label _status;
	BlueprintDefinition _cardRecipe;
	string _cardLanguage;
	string _file;
	string _pinnedRecipe;
	string _dock;
	bool _favoritesOnly;
	double _nextUpdate;

	class IngredientLine
	{
		public ItemDefinition Item;
		public int Needed;
		public Label Count;
	}

	protected override void OnStart() => _screen = Components.Get<ScreenPanel>();

	protected override void OnUpdate()
	{
		var player = RustPlayer.Local;
		if ( player == null || player.IsDead || player.Watching || PauseMenu.IsPaused || Game.IsMainMenuVisible )
		{
			CloseToolbar();
			HideCard();
			return;
		}
		if ( _inventory == null || !_inventory.IsValid() ) _inventory = Scene.GetAllComponents<InventoryScreen>().FirstOrDefault();
		bool inventoryOpen = _inventory?.Open == true;
		bool craftingOpen = inventoryOpen && InventoryScreen.ShowCrafting && player.Components.Get<PlayerLooting>()?.Target.IsValid() != true;
		if ( !craftingOpen ) CloseToolbar();
		if ( inventoryOpen || player.UiOpen ) HideCard();
		if ( RealTime.NowDouble < _nextUpdate ) return;
		_nextUpdate = RealTime.NowDouble + 0.15d;

		LoadPreferences( player );
		if ( craftingOpen ) UpdateToolbar( player );
		else if ( !inventoryOpen && !player.UiOpen && _pinnedRecipe != null ) UpdateCard( player );
	}

	void UpdateToolbar( RustPlayer player )
	{
		var root = _inventory.Panel;
		var window = root?.Children.FirstOrDefault( child => child.HasClass( "crafting" ) && child.IsVisible );
		if ( window == null || window.Box.Rect.Width < 1f ) { CloseToolbar(); return; }
		if ( _toolbar == null || !_toolbar.IsValid || _toolbar.Parent != root )
		{
			CloseToolbar();
			_filterStyle ??= StyleSheet.FromInline(
				content: $".crafting-hud-mounted .window.crafting .scroll .list > .plaque.{HiddenRow}, " +
				$".crafting-hud-mounted .window.crafting .scroll .list > .category.{HiddenRow} {{ display: none; }}",
				key: "RustLegacy.CraftingHud" );
			root.SetClass( "crafting-hud-mounted", true );
			root.StyleSheet.Add( _filterStyle );
			_toolbar = root.AddChild<Panel>( "crafting-hud-toolbar" );
			_toolbar.Style.Set( "position: absolute; flex-direction: row; gap: 4px; padding: 4px; height: 34px; " +
				"background-color: #252424; border-radius: 3px; z-index: 4; pointer-events: all;" );
			_filter = AddControl( "crafting-hud-favorites", () => _favoritesOnly = !_favoritesOnly );
			_favorite = AddControl( "crafting-hud-star", ToggleFavorite );
			_pin = AddControl( "crafting-hud-pin", TogglePin );
		}

		float scale = root.ScaleFromScreen;
		var rect = window.Box.Rect;
		var viewport = root.Box.Rect;
		int width = Math.Min( (int)Math.Round( rect.Width * scale ), (int)Math.Round( viewport.Width * scale ) );
		int left = Math.Clamp( (int)Math.Round( (rect.Left - viewport.Left) * scale ), 0, (int)Math.Round( viewport.Width * scale ) - width );
		int top = Math.Max( 0, (int)Math.Round( (rect.Top - viewport.Top) * scale ) - 37 );
		string dock = $"left: {left}px; top: {top}px; width: {width}px;";
		if ( _dock != dock ) _toolbar.Style.Set( _dock = dock );

		var recipe = SelectedRecipe( player );
		bool starred = recipe != null && _favorites.Contains( recipe.Title );
		bool pinned = recipe != null && _pinnedRecipe == recipe.Title;
		UpdateControl( _filter, Local( "Favorites", "Favoritos" ), true, _favoritesOnly );
		UpdateControl( _favorite, starred ? Local( "★ Favorited", "★ Favorito" ) : Local( "☆ Favorite", "☆ Favoritar" ), recipe != null, starred );
		UpdateControl( _pin, pinned ? Local( "Unpin", "Desafixar" ) : Local( "Pin", "Fixar" ), recipe != null, pinned );
		FilterList( window );
	}

	Label AddControl( string name, Action action )
	{
		var button = _toolbar.AddChild<Panel>( name );
		button.Style.Set( "flex: 1 1 auto; min-width: 0; justify-content: center; align-items: center; border-radius: 2px; cursor: pointer;" );
		var label = button.AddChild<Label>();
		label.Style.Set( Text + "pointer-events: none;" );
		button.AddEventListener( "onclick", e =>
		{
			e.StopPropagation();
			action();
			_nextUpdate = 0d;
		} );
		return label;
	}

	void UpdateControl( Label label, string caption, bool ready, bool selected )
	{
		if ( label.Text != caption ) label.Text = caption;
		var button = label.Parent;
		if ( button.HasClass( "active" ) == selected && button.HasClass( "enabled" ) == ready && button.HasClass( "initialized" ) ) return;
		button.SetClass( "initialized", true );
		button.SetClass( "enabled", ready );
		button.SetClass( "active", selected );
		button.Style.Set( (ready ? selected ? Selected : Normal : Disabled) + (ready ? "pointer-events: all;" : "pointer-events: none;") );
		label.Style.Set( ready ? selected ? "color: #e6f19e;" : "color: #f4f2ed;" : "color: #a09d95;" );
	}

	BlueprintDefinition SelectedRecipe( RustPlayer player )
	{
		var recipe = _inventory?.SelectedBlueprint;
		return recipe?.Result != null && !string.IsNullOrEmpty( recipe.Title ) && player?.Crafting?.IsKnown( recipe ) == true ? recipe : null;
	}

	void ToggleFavorite()
	{
		var recipe = SelectedRecipe( RustPlayer.Local );
		if ( recipe == null ) return;
		if ( !_favorites.Add( recipe.Title ) ) _favorites.Remove( recipe.Title );
		SavePreferences();
	}

	void TogglePin()
	{
		var recipe = SelectedRecipe( RustPlayer.Local );
		if ( recipe == null ) return;
		_pinnedRecipe = _pinnedRecipe == recipe.Title ? null : recipe.Title;
		SavePreferences();
	}

	void FilterList( Panel window )
	{
		if ( !_favoritesOnly ) { RestoreList(); return; }
		var list = window.Children.FirstOrDefault( child => child.HasClass( "scroll" ) )?.Children
			.FirstOrDefault( child => child.HasClass( "list" ) );
		if ( list == null ) { RestoreList(); return; }

		foreach ( var stale in _hidden.Where( row => !row.IsValid || row.Parent != list ).ToArray() ) SetHidden( stale, false );
		var names = new HashSet<string>( StringComparer.Ordinal );
		foreach ( var blueprint in ItemDatabase.Blueprints )
		{
			if ( blueprint.Result == null || !_favorites.Contains( blueprint.Title ) ) continue;
			names.Add( blueprint.Result.LocalTitle );
			names.Add( blueprint.Result.DisplayTitle );
		}

		Panel category = null;
		bool showCategory = false;
		bool any = false;
		foreach ( var row in list.Children )
		{
			if ( row.HasClass( "category" ) )
			{
				if ( category != null ) SetHidden( category, !showCategory );
				category = row;
				showCategory = false;
			}
			else if ( row.HasClass( "plaque" ) )
			{
				bool favorite = row.Style.Display != DisplayMode.None && row.Children.OfType<Label>().Any( label => names.Contains( label.Text ) );
				SetHidden( row, !favorite );
				showCategory |= favorite;
				any |= favorite;
			}
		}
		if ( category != null ) SetHidden( category, !showCategory );
		if ( any ) { DeleteEmpty(); return; }
		if ( _empty == null || !_empty.IsValid || _empty.Parent != list )
		{
			DeleteEmpty();
			_empty = list.AddChild<Label>( "crafting-hud-empty" );
			_empty.Style.Set( "padding: 8px; color: #c4c0b7; font-size: 15px; pointer-events: none;" );
		}
		_empty.Text = _favorites.Count == 0 ? Local( "No favorites yet", "Nenhum favorito ainda" ) : Local( "No matching favorites", "Nenhum favorito encontrado" );
	}

	void SetHidden( Panel row, bool hidden )
	{
		if ( hidden )
		{
			if ( _hidden.Add( row ) ) row.SetClass( HiddenRow, true );
		}
		else if ( _hidden.Remove( row ) && row.IsValid ) row.SetClass( HiddenRow, false );
	}

	void RestoreList()
	{
		foreach ( var row in _hidden )
			if ( row.IsValid ) row.SetClass( HiddenRow, false );
		_hidden.Clear();
		DeleteEmpty();
	}

	void DeleteEmpty()
	{
		if ( _empty?.IsValid == true ) _empty.Delete( true );
		_empty = null;
	}

	void CloseToolbar()
	{
		RestoreList();
		if ( _toolbar?.IsValid == true )
		{
			var root = _toolbar.Parent;
			root?.SetClass( "crafting-hud-mounted", false );
			root?.StyleSheet.Remove( _filterStyle );
			_toolbar.Delete( true );
		}
		_toolbar = null;
		_dock = null;
	}

	void UpdateCard( RustPlayer player )
	{
		var recipe = ItemDatabase.Blueprints.FirstOrDefault( blueprint => blueprint.Title == _pinnedRecipe && blueprint.Result != null );
		if ( recipe == null || player.Crafting == null || player.Inventory == null ) { HideCard(); return; }
		if ( _card?.IsValid != true || _cardRecipe != recipe || _cardLanguage != Lang.Code ) CreateCard( recipe );
		if ( _card == null ) return;
		foreach ( var ingredient in _ingredients )
		{
			int have = player.Inventory.Count( ingredient.Item.ItemId );
			string count = $"{have} / {ingredient.Needed}";
			if ( ingredient.Count.Text == count ) continue;
			ingredient.Count.Text = count;
			ingredient.Count.Style.Set( have < ingredient.Needed ? "color: #ffc1a7;" : "color: #e6f19e;" );
		}
		bool needsBench = recipe.RequireWorkbench && !player.Crafting.InstantCraft && !player.Crafting.NearWorkbenchForHud();
		_status.Text = !player.Crafting.IsKnown( recipe ) ? Local( "Blueprint required", "Planta necessária" )
			: needsBench ? Local( "Workbench required", "Bancada necessária" )
			: player.Crafting.HasIngredients( recipe, 1 ) || player.Crafting.InstantCraft ? Local( "Materials available", "Materiais disponíveis" )
			: Local( "Missing materials", "Faltam materiais" );
	}

	void CreateCard( BlueprintDefinition recipe )
	{
		HideCard();
		var root = _screen?.GetPanel();
		if ( root == null ) return;
		_cardRecipe = recipe;
		_cardLanguage = Lang.Code;
		_card = root.AddChild<Panel>( "crafting-hud-pinned" );
		_card.Style.Set( "position: absolute; right: 20px; top: 27%; width: 250px; padding: 8px; gap: 4px; flex-direction: column; " +
			"border-left: 2px solid #b4be70; border-radius: 3px; background-color: #252424ec; pointer-events: none;" );
		var header = _card.AddChild<Panel>();
		header.Style.Set( "align-items: center; gap: 6px;" );
		AddIcon( header, recipe.Result, 30 );
		var title = header.AddChild<Label>();
		title.Text = recipe.Result.LocalTitle;
		title.Style.Set( Text + "text-overflow: ellipsis; flex-shrink: 1;" );
		_status = _card.AddChild<Label>( "crafting-hud-status" );
		_status.Style.Set( "color: #d1cfc7; font-size: 14px;" );

		var requirements = new Dictionary<ItemDefinition, int>();
		foreach ( var ingredient in recipe.Ingredients )
		{
			if ( ingredient.Item == null || ingredient.Amount <= 0 ) continue;
			requirements[ingredient.Item] = requirements.GetValueOrDefault( ingredient.Item ) + ingredient.Amount;
		}
		foreach ( var requirement in requirements )
		{
			var row = _card.AddChild<Panel>( "crafting-hud-ingredient" );
			row.Style.Set( "align-items: center; gap: 5px; min-height: 22px;" );
			AddIcon( row, requirement.Key, 22 );
			var name = row.AddChild<Label>();
			name.Text = requirement.Key.LocalTitle;
			name.Style.Set( "flex: 1 1 0px; min-width: 0; white-space: nowrap; text-overflow: ellipsis; color: #f4f2ed; font-size: 14px;" );
			var count = row.AddChild<Label>( "crafting-hud-stock" );
			count.Style.Set( "font-size: 14px; font-weight: 700; white-space: nowrap; flex-shrink: 0;" );
			_ingredients.Add( new IngredientLine { Item = requirement.Key, Needed = requirement.Value, Count = count } );
		}
	}

	void AddIcon( Panel parent, ItemDefinition item, int size )
	{
		var icon = parent.AddChild<ItemIcon>();
		icon.Stack = new ItemStack( item.ItemId, 1 ) { Variant = item.VariantId };
		icon.Style.Set( $"width: {size}px; height: {size}px; flex-shrink: 0; pointer-events: none;" );
	}

	void HideCard()
	{
		if ( _card?.IsValid == true ) _card.Delete( true );
		_card = null;
		_cardRecipe = null;
		_ingredients.Clear();
	}

	void LoadPreferences( RustPlayer player )
	{
		string file = $"crafting-hud-{player.SteamId}.json";
		if ( file == _file ) return;
		_file = file;
		_favorites.Clear();
		_pinnedRecipe = null;
		_favoritesOnly = false;
		if ( !FileSystem.Data.FileExists( file ) ) return;
		try
		{
			var saved = Json.Deserialize<CraftingHudPreferences>( FileSystem.Data.ReadAllText( file ) );
			if ( saved?.Favorites != null ) _favorites.UnionWith( saved.Favorites.Where( recipe => !string.IsNullOrEmpty( recipe ) ) );
			_pinnedRecipe = saved?.PinnedRecipe;
		}
		catch ( Exception error ) { Log.Warning( $"Crafting HUD preferences could not be loaded. {error.Message}" ); }
	}

	void SavePreferences()
	{
		if ( _file == null ) return;
		try
		{
			var saved = new CraftingHudPreferences { Favorites = _favorites.OrderBy( recipe => recipe, StringComparer.Ordinal ).ToList(), PinnedRecipe = _pinnedRecipe };
			FileSystem.Data.WriteAllText( _file, Json.Serialize( saved ) );
		}
		catch ( Exception error ) { Log.Warning( $"Crafting HUD preferences could not be saved. {error.Message}" ); }
	}

	string Local( string english, string portuguese ) => Lang.Code?.StartsWith( "pt", StringComparison.OrdinalIgnoreCase ) == true ? portuguese : english;

	protected override void OnDestroy()
	{
		CloseToolbar();
		HideCard();
	}
}
