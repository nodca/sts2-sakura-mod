shader_type canvas_item;
render_mode unshaded;

// The hole a lying mirror leaves: a gold lip, then storeys of violet facets going down.
// The mouth is the unit circle; its node lays it down on the floor.

uniform float sink = 0.0;
varying vec2 at;

void vertex() {
	at = VERTEX;
}

void fragment() {
	float r = length(at);
	float aa = max(fwidth(r), 0.0001);
	// The near wall is hidden by the lip; the far wall shows its storeys.
	float depth = clamp((at.y + sqrt(max(0.0, 1.0 - at.x * at.x))) * 0.62, 0.0, 1.0);
	float storey = depth * 5.0 - sink;
	float facet = step(0.5, fract(atan(at.y - 1.0, at.x) * 5.0 + floor(storey) * 0.5));
	vec3 wall = mix(vec3(0.33, 0.17, 0.60), vec3(0.48, 0.30, 0.78), facet);
	wall = mix(wall, vec3(1.0, 0.78, 0.34), step(fract(storey), 0.09));
	vec3 colour = mix(wall, vec3(0.045, 0.015, 0.12), smoothstep(0.10, 0.62, floor(depth * 9.0) / 9.0));
	colour = mix(colour, vec3(1.0, 0.80, 0.36), smoothstep(0.93 - aa, 0.93 + aa, r));
	colour = mix(colour, vec3(0.20, 0.08, 0.16), smoothstep(0.975 - aa, 0.975 + aa, r));
	COLOR = vec4(colour, COLOR.a * (1.0 - smoothstep(1.0 - aa, 1.0, r)));
}
