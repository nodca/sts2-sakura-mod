shader_type canvas_item;
render_mode unshaded;

// One stroke of Fly's wind, built like a flight feather: a white leading edge, flat cel
// bands behind it, and an end or a trailing side that splits into barbs.
// UV.x runs tail to head, UV.y across. Vertex alpha hides the half of a coil on the other layer.

uniform float flow = 0.0;
uniform float seed = 0.0;
// Share of the length (from the tail) and of the width (from the trailing side) that frays.
uniform float tail_fray = 0.5;
uniform float side_fray = 0.0;
uniform float barbs = 46.0;
// 0 when UV.y = 0 is the leading edge, 1 when UV.y = 1 is.
uniform float leading = 0.0;
uniform float alpha = 1.0;
uniform vec3 edge : source_color = vec3(1.0, 1.0, 1.0);
uniform vec3 ice : source_color = vec3(0.80, 0.95, 1.0);
uniform vec3 cyan : source_color = vec3(0.36, 0.78, 0.96);
uniform vec3 deep : source_color = vec3(0.13, 0.42, 0.80);

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
	float w = mix(UV.y, 1.0 - UV.y, leading);
	float strand = noise(vec2(UV.x * 2.5 - flow * 1.4, w * 7.0 + seed * 17.0));
	float barb = noise(vec2(UV.x * barbs + w * 9.0 + seed * 31.0, w * 0.5 - flow));
	float keep = min(UV.x / max(tail_fray, 0.001) - strand * 0.92,
		(1.0 - w) / max(side_fray, 0.001) - barb * 0.92);
	float cover = clamp(keep / max(fwidth(keep), 0.0001) + 0.5, 0.0, 1.0);
	float rim = min(UV.y, 1.0 - UV.y);
	cover *= clamp(rim / max(fwidth(UV.y), 0.0001), 0.0, 1.0);

	float band = w + (strand - 0.5) * 0.16;
	float aa = max(fwidth(band), 0.0001);
	vec3 colour = mix(edge, ice, smoothstep(0.2 - aa, 0.2 + aa, band));
	colour = mix(colour, cyan, smoothstep(0.52 - aa, 0.52 + aa, band));
	colour = mix(colour, deep, smoothstep(0.8 - aa, 0.8 + aa, band));
	COLOR = vec4(colour, cover * alpha * COLOR.a);
}
