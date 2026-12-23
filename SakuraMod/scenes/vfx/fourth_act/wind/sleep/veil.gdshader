shader_type canvas_item;
render_mode unshaded;

// Sleep's powder, for wind/brush.gd: a night veil with a moonlit edge and small stars in its
// folds, whose trailing side and tail fall apart into grains.
// UV.x runs tail to head, UV.y across.

uniform float flow = 0.0;
uniform float seed = 0.0;
uniform float tail_fray = 0.5;
uniform float side_fray = 0.0;
uniform float leading = 0.0;
uniform float alpha = 1.0;
// Length and width in grains.
uniform vec2 grains = vec2(80.0, 13.0);
uniform vec3 moonlit : source_color = vec3(1.0, 0.97, 0.80);
uniform vec3 lilac : source_color = vec3(0.86, 0.80, 1.0);
uniform vec3 violet : source_color = vec3(0.58, 0.50, 0.95);
uniform vec3 night : source_color = vec3(0.27, 0.24, 0.64);

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7)) + seed * 41.0) * 43758.5453);
}

void fragment() {
	float w = mix(UV.y, 1.0 - UV.y, leading);
	float aa = max(fwidth(w), 0.0001);
	float left = clamp(UV.x / max(tail_fray, 0.001), 0.0, 1.0);
	float wave = 0.06 * sin(UV.x * 9.0 - flow * 5.0 + seed * 6.3);
	// How far the cloth still holds together here; past it only grains are left.
	float hold = min(0.66 + wave, left * 1.15 - 0.10) - 0.4 * side_fray * (1.0 - UV.x);
	float cloth = clamp((hold - w) / aa + 0.5, 0.0, 1.0);

	vec2 cell = vec2(UV.x * grains.x - flow * 4.0, w * grains.y);
	vec2 id = floor(cell);
	vec2 off = fract(cell) - 0.5 - 0.22 * (vec2(hash(id + 3.0), hash(id + 7.0)) - 0.5);
	float size = 0.46 * hash(id) * (1.0 - smoothstep(0.0, 0.42, w - hold));
	float grain = (1.0 - smoothstep(size - 0.08, size + 0.08, length(off))) * step(0.14, size);

	float band = w + wave;
	vec3 colour = mix(moonlit, lilac, smoothstep(0.10 - aa, 0.10 + aa, band));
	colour = mix(colour, violet, smoothstep(0.30 - aa, 0.30 + aa, band));
	colour = mix(colour, night, smoothstep(0.52 - aa, 0.52 + aa, band));
	float body = mix(0.96, 0.72, smoothstep(0.30, 0.31, band));

	vec2 sky = vec2(UV.x * grains.x, w * grains.y) / 5.0;
	vec2 star = abs(fract(sky) - 0.5);
	float lit = step(0.62, hash(floor(sky) + 11.0)) * (0.6 + 0.4 * sin(flow * 11.0 + hash(floor(sky)) * 20.0));
	float twinkle = 1.0 - smoothstep(0.30 * lit, 0.30 * lit + 0.05, sqrt(star.x) * sqrt(star.y) * 2.0 + 0.55 * (star.x + star.y));
	colour = mix(colour, moonlit, twinkle * lit * step(0.14, band));

	vec3 powder = mix(lilac, moonlit, step(0.6, hash(id + 5.0)));
	float cover = max(cloth * body, grain * 0.95);
	COLOR = vec4(mix(powder, colour, cloth), cover * alpha * COLOR.a * smoothstep(0.0, aa * 1.5, min(w, 1.0 - w)));
}
