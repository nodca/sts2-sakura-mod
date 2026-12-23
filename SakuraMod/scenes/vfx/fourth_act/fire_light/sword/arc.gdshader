shader_type canvas_item;
render_mode unshaded;

// The way the Sword's edge took. UV.x runs from the tail (0) to the blade (1), UV.y from the middle
// of the blade (0) to its point (1). Drawn in flat bands that tear into brush strokes at the tail.
uniform vec3 white = vec3(1.0);
uniform vec3 light = vec3(0.8, 0.87, 1.0);
uniform vec3 middle = vec3(0.4, 0.48, 0.86);
uniform vec3 dark = vec3(0.13, 0.12, 0.34);
// 0 whole, 1 gone.
uniform float spent = 0.0;
uniform float seed = 0.0;

float hash(float n) {
	return fract(sin(n * 127.1 + seed * 31.7) * 43758.5453);
}

float strand(float v, float count) {
	float x = v * count;
	float f = fract(x);
	return mix(hash(floor(x)), hash(floor(x) + 1.0), f * f * (3.0 - 2.0 * f));
}

void fragment() {
	float u = UV.x;
	float v = UV.y;
	float px = max(fwidth(v), 0.0005);
	float torn = 0.60 * strand(v, 9.0) + 0.28 * strand(v, 27.0);
	// The point is drawn all the way; the inside only close behind the blade.
	float from = 0.42 * torn * mix(1.0, 0.2, v * v) + (1.0 - v) * 0.16 + spent * 1.1;
	float body = smoothstep(-0.012, 0.012, u - from);
	float rim = smoothstep(0.0, px * 1.5, 1.0 - v) * smoothstep(0.0, px * 2.0, v);
	float edge = 1.0 - 0.10 * u - 0.03;
	vec3 color = mix(middle, light, smoothstep(-px, px, v - 0.60 - 0.16 * strand(u + 3.0, 6.0) + 0.14 * u));
	color = mix(color, white, smoothstep(-px, px, v - edge + 0.07));
	color = mix(dark, color, smoothstep(0.0, 0.05, u - from + 0.02));
	float veil = mix(0.45, 0.97, smoothstep(0.05, 0.45, v));
	COLOR = vec4(color, body * rim * veil);
}
