shader_type canvas_item;
render_mode unshaded;

// A strip torn off the wall of her sphere (void.gd's strip, painted by wind/brush.gd): dark
// glass between a lit outer edge that keeps its corona and a ragged inner one.
// UV.x runs tail to head, UV.y across from the outer edge. Vertex alpha hides what goes
// behind the figure it winds round.
uniform float flow = 0.0;
uniform float seed = 0.0;
uniform float tail_fray = 0.1;
uniform float leading = 0.0;
uniform float alpha = 1.0;
uniform vec3 edge : source_color = vec3(0.95, 0.99, 1.0);
uniform vec3 ice : source_color = vec3(0.66, 0.92, 1.0);
uniform vec3 cyan : source_color = vec3(0.25, 0.55, 0.98);
uniform vec3 deep : source_color = vec3(0.06, 0.12, 0.32);

// Shares of the width: the corona's, and where the glass ends on the torn side.
const float LIT = 0.34;
const float TORN = 0.86;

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
	float rag = noise(vec2(UV.x * 34.0, seed * 19.0)) * 0.6 + noise(vec2(UV.x * 90.0, seed * 7.0)) * 0.4;
	float torn = TORN - 0.26 * rag;
	float aa = max(fwidth(w), 0.0001);
	float glass = smoothstep(LIT - aa, LIT + aa, w) * (1.0 - smoothstep(torn - aa, torn + aa, w));
	// The ends come apart into threads.
	float ends = min(UV.x, 1.0 - UV.x) / max(tail_fray, 0.001);
	float whole = smoothstep(0.0, 0.12, ends - noise(vec2(UV.x * 9.0, w * 16.0 + seed * 5.0)) * 0.9);

	float across = clamp((w - LIT) / (TORN - LIT), 0.0, 1.0);
	vec3 rgb = mix(cyan, deep, smoothstep(0.0, 0.45, across));
	// Light slides along it as along the sphere.
	float sheen = smoothstep(0.62, 0.8, noise(vec2(UV.x * 5.0 - flow * 1.6, across * 1.2 + seed)));
	rgb = mix(rgb, ice, sheen * 0.45);
	float rim = exp(-pow((w - LIT) / 0.085, 2.0));
	float ragged = exp(-pow((w - torn) / 0.05, 2.0)) * 0.38;
	rgb = mix(rgb, edge, clamp(rim + ragged, 0.0, 1.0));

	float corona = smoothstep(0.0, LIT, w) * (1.0 - glass) * step(w, LIT + aa);
	corona *= corona;
	float body = glass * mix(0.92, 0.72, across);
	float a = max(max(body, ragged * step(w, torn + 0.1)), max(corona * 0.8, rim));
	rgb = mix(rgb, mix(cyan, ice, corona), corona * (1.0 - glass) * (1.0 - rim));
	COLOR = vec4(rgb, a * whole * alpha * COLOR.a);
}
