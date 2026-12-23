shader_type canvas_item;
render_mode unshaded;

// Where Dark's moon cut: a crescent slit with the night behind it, and on both sides of it the
// picture slipped along the cut. Lengths are in pixels; the cut runs along x.
uniform sampler2D screen_texture : hint_screen_texture, filter_linear, repeat_disable;
uniform float half_size = 300.0;
uniform float angle = -0.7;
uniform float long_ = 270.0;
uniform float bow = 46.0;
uniform float wide = 30.0;
// How much of its length the blade has run, how far it gapes, how far the halves have slipped.
uniform float run : hint_range(0.0, 1.0) = 1.0;
uniform float gape : hint_range(0.0, 1.0) = 1.0;
uniform float slip = 0.0;
// Nothing at or below this height is moved: the health bars are there.
uniform float floor_y = 200.0;
uniform vec3 pale : source_color = vec3(0.94, 0.94, 1.0);
uniform vec3 violet : source_color = vec3(0.45, 0.33, 0.86);
uniform vec3 dark : source_color = vec3(0.022, 0.014, 0.060);

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void fragment() {
	// A quad mesh has its V upside down in 2D.
	vec2 p = (UV - 0.5) * vec2(2.0, -2.0) * half_size;
	vec2 way = vec2(cos(angle), sin(angle));
	vec2 q = vec2(dot(p, way), dot(p, vec2(-way.y, way.x)));
	float u = q.x / long_;
	float tip = max(1.0 - u * u, 0.0);
	float middle = -bow * (1.0 - u * u);
	float off = q.y - middle;
	float width = wide * gape * tip * tip;
	float drawn = step(u, run * 2.0 - 1.0) * step(abs(u), 1.0);

	float near = exp(-dot(p, p) / (150.0 * 150.0)) * smoothstep(floor_y, floor_y - 60.0, p.y);
	vec2 moved = way * sign(off) * slip * near;
	vec2 per_pixel = vec2(dFdx(p.x), dFdy(p.y));
	vec3 seen = texture(screen_texture, SCREEN_UV - moved / per_pixel * SCREEN_PIXEL_SIZE).rgb;

	float inside = smoothstep(width + 0.8, width - 0.8, abs(off)) * step(0.6, width);
	vec2 cell = floor(p / 15.0);
	vec2 at = (cell + 0.25 + 0.5 * vec2(hash(cell), hash(cell + 7.0))) * 15.0;
	float stars = step(0.55, hash(cell + 3.0)) * exp(-dot(p - at, p - at) / (1.0 + 2.6 * hash(cell + 11.0)));
	vec3 night = mix(dark, violet * 0.42, pow(clamp(abs(off) / max(width, 0.01), 0.0, 1.0), 3.0)) + pale * stars;
	// Its back is the blade's edge: broad and bright. The other lip is a hair.
	float lip = exp(-pow((off + width) / (1.0 + 3.4 * tip * gape), 2.0)) + 0.8 * exp(-pow((off - width) / 1.1, 2.0));
	lip *= smoothstep(0.0, 0.10, tip) * smoothstep(0.0, 0.12, gape);
	vec3 color = mix(seen, night, inside * drawn);
	color = mix(color, pale, min(lip, 1.0) * drawn);
	float moving = smoothstep(0.2, 1.0, abs(slip) * near);
	COLOR = vec4(color, max(max(inside, min(lip, 1.0)) * drawn, moving));
}
