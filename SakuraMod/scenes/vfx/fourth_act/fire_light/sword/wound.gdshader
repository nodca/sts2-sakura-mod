shader_type canvas_item;
render_mode unshaded;

// What the Sword cut through: a straight gash full of the light of her steel, and the picture on
// both sides of it slipped along the cut. Lengths are in pixels; the cut runs along x.
uniform sampler2D screen_texture : hint_screen_texture, filter_linear, repeat_disable;
uniform float half_size = 340.0;
uniform float angle = 2.4;
uniform float long_ = 260.0;
uniform float bow = 0.0;
uniform float wide = 16.0;
uniform float run : hint_range(0.0, 1.0) = 1.0;
uniform float gape : hint_range(0.0, 1.0) = 0.0;
uniform float slip = 0.0;
// The burning seam left when the gash has closed.
uniform float seam : hint_range(0.0, 1.0) = 0.0;
// Nothing at or below this height is moved: the health bars are there.
uniform float floor_y = 200.0;
uniform vec3 white = vec3(1.0);
uniform vec3 light = vec3(0.8, 0.87, 1.0);
uniform vec3 middle = vec3(0.4, 0.48, 0.86);
uniform vec3 dark = vec3(0.13, 0.12, 0.34);

float hash(float n) {
	return fract(sin(n * 127.1) * 43758.5453);
}

void fragment() {
	// A quad mesh has its V upside down in 2D.
	vec2 p = (UV - 0.5) * vec2(2.0, -2.0) * half_size;
	vec2 way = vec2(cos(angle), sin(angle));
	vec2 q = vec2(dot(p, way), dot(p, vec2(-way.y, way.x)));
	float u = q.x / long_;
	float tip = max(1.0 - u * u, 0.0);
	float off = q.y + bow * tip;
	float drawn = step(u, run * 2.0 - 1.0) * step(abs(u), 1.0);

	// Straight-edged, like a crack in glass: its width changes in facets.
	float x = u * 7.0 + 0.5 * sign(off);
	float rough = mix(hash(floor(x)), hash(floor(x) + 1.0), fract(x));
	float width = wide * gape * pow(tip, 1.8) * (0.62 + 0.62 * rough);
	float inside = smoothstep(width + 0.8, width - 0.8, abs(off)) * step(0.5, width);

	float near = exp(-dot(p, p) / (170.0 * 170.0)) * smoothstep(floor_y, floor_y - 60.0, p.y);
	vec2 moved = way * sign(off) * slip * near;
	vec2 per_pixel = vec2(dFdx(p.x), dFdy(p.y));
	vec3 seen = texture(screen_texture, SCREEN_UV - moved / per_pixel * SCREEN_PIXEL_SIZE).rgb;

	float deep = abs(off) / max(width, 0.01);
	vec3 gash = mix(white, light, smoothstep(0.42, 0.46, deep));
	gash = mix(gash, middle, smoothstep(0.76, 0.80, deep));
	float hair = smoothstep(2.6 * sqrt(tip) + 0.8, 2.6 * sqrt(tip) - 0.8, abs(off)) * smoothstep(0.0, 0.06, tip) * seam;
	float ink = smoothstep(width + 2.4, width + 1.2, abs(off)) * step(0.5, width);
	vec3 color = mix(seen, dark, ink * drawn);
	color = mix(color, gash, inside * drawn);
	color = mix(color, mix(light, white, step(abs(off), 1.2)), hair * drawn * (1.0 - inside));
	float moving = smoothstep(0.2, 1.0, abs(slip) * near);
	COLOR = vec4(color, max(max(max(inside, ink), hair) * drawn, moving));
}
