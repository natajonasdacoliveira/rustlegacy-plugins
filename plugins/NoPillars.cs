// NoPillars. Tested with Rust Legacy on s&box, assembly 0.0.101.0.
using RustLegacy;

public class NoPillars : RustPlugin
{
	public override string Description => "Paredes apoiam direto na fundação e sustentam o teto por uma borda.";

	// The placement plugin owns the footprints, support graph and saved pieces.
	public override string OnPluginCall( string method, string[] args ) =>
		method == "wall-support" ? "1" : null;
}
