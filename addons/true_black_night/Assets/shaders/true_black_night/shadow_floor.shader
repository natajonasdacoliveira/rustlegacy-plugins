import sbox.post.v1;

public struct ShadowFloor : IPostProcess
{
	float BlackPoint = 0.012;

	public float4 Shade( PostInput input )
	{
		float4 scene = input.Scene( input.Uv );
		float peak = max( scene.r, max( scene.g, scene.b ) );
		// Pixels in deep shadow reach the output as exact black. Preserve the color of lit pixels.
		float visibility = smoothstep( BlackPoint, BlackPoint * 2.0, peak );
		return float4( scene.rgb * visibility, scene.a );
	}
}
