// Headlamp: a leather helmet with a lamp on it. It leaves both hands free, and the flashlight key (F) switches it. Everyone knows how to
// make it. Its beam is weaker than the one of a gun's flashlight, and it gives you away just as much, to players and to bots.
// It shows Light on a piece of head armor.
// Install: copy this file into the server's data folder, plugins/Headlamp.cs. Settings: plugins/config/Headlamp.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class HeadlampConfig
{
	/// <summary>Color of the beam; "#ffb45a" looks like a candle.</summary>
	public string Color { get; set; } = "#fff0d8";
	public Dictionary<string, int> Ingredients { get; set; } = new Dictionary<string, int> { ["Leather"] = 5, ["Metal Fragments"] = 30, ["Low Grade Fuel"] = 5 };
	public float Seconds { get; set; } = 20f;
	public bool Workbench { get; set; }
}

public class Headlamp : RustPlugin
{
	public override string Description => "A helmet with a lamp, both hands free. Everyone can craft it; F switches it.";

	public override void OnLoaded()
	{
		var config = LoadConfig<HeadlampConfig>();
		DefineItem( new PluginItem { Id = "headlamp", Base = "Leather Helmet", Title = "Headlamp", Tint = "#ffd98a", Dye = "#8a6a1c", Light = config.Color,
			Description = "A lamp on a leather helmet: it lights where you look and leaves your hands free. Wear it, then press the flashlight key." } );
		DefineRecipe( new PluginRecipe { Result = "headlamp", Ingredients = config.Ingredients, Duration = config.Seconds, Workbench = config.Workbench, KnownByDefault = true } );
	}
}
