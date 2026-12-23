shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

// Light so strong that whatever stands in it is only its drawn lines on pale gold. UV.x runs from -1
// to 1 across a shaft and UV.y down it; the vertex alpha is its power.
uniform sampler2D screen_texture : hint_screen_texture, filter_linear;
uniform vec3 pale : source_color = vec3(1.0, 0.98, 0.86);
uniform vec3 gold : source_color = vec3(1.0, 0.84, 0.44);
uniform vec3 line : source_color = vec3(0.50, 0.20, 0.13);
varying float power;

float brightness(vec2 uv) {
	return dot(texture(screen_texture, uv).rgb, vec3(0.299, 0.587, 0.114));
}

void vertex() {
	power = COLOR.a;
}

float strand(float x) {
	float i = floor(x);
	float f = x - i;
	return mix(fract(sin(i * 127.1) * 43758.5453), fract(sin((i + 1.0) * 127.1) * 43758.5453), f * f * (3.0 - 2.0 * f));
}

void fragment() {
	float luma = brightness(SCREEN_UV);
	// A drawn line is darker than what lies on either side of it; the night behind is not.
	vec2 px = SCREEN_PIXEL_SIZE * 3.0;
	float beside = max(min(brightness(SCREEN_UV + vec2(px.x, 0.0)), brightness(SCREEN_UV - vec2(px.x, 0.0))),
			min(brightness(SCREEN_UV + vec2(0.0, px.y)), brightness(SCREEN_UV - vec2(0.0, px.y))));
	// Not so close to the sun, where only its own spokes are drawn.
	float drawn = smoothstep(0.05, 0.16, beside - luma) * smoothstep(0.14, 0.24, UV.y);
	float across = abs(UV.x);
	// Brightest in the middle, and grained along its length like the corona it comes from.
	float core = 1.0 - smoothstep(0.30, 0.72, across);
	float body = 1.0 - smoothstep(0.62, 1.0, across);
	float grain = mix(strand(UV.x * 13.0 + 40.0), strand(UV.x * 31.0 + 90.0), 0.45);
	vec3 lit = mix(gold, pale, smoothstep(0.25, 0.75, luma + 0.34 * core * power));
	lit = mix(lit, line, drawn);
	// It comes out of the sun without a seam.
	float cover = power * (0.56 * body + 0.36 * core) * mix(0.80, 1.06, grain) * smoothstep(0.0, 0.09, UV.y);
	// Nor does it stop dead on the floor.
	cover = min(cover, 0.94) * (1.0 - smoothstep(0.88, 1.0, UV.y));
	// Thin light still warms the night instead of greying it. Shafts lie over one another and over the
	// light on the floor, so each lays down only its own; premultiplied, or the red would clip and leave them green.
	COLOR = vec4((lit + gold * vec3(1.0, 0.8, 0.3) * (1.0 - cover) * 0.55) * cover, cover);
}
