shader_type canvas_item;
render_mode unshaded;

// Illusion's mirrors: a gold-framed copy of its own crest standing in front of the target, or a
// round one lying under its feet. UV is a point's place in the whole mirror, in pixels; VERTEX is where
// its shard has got to. The glass keeps showing what stood at UV, folded like a kaleidoscope.

uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear;
uniform bool lying = false;
uniform float turn = 0.0;
uniform float flash = 0.0;
// Lying and broken: pieces are seen only through the mouth they fall into.
uniform bool falling = false;
// Half size standing; radius and foreshortening lying.
uniform vec2 extent = vec2(128.0, 262.0);

const vec3 INK = vec3(0.20, 0.08, 0.16);
const vec3 IVORY = vec3(1.0, 0.96, 0.84);
const vec3 GOLD = vec3(1.0, 0.76, 0.27);
const vec3 AMBER = vec3(0.86, 0.50, 0.14);
const vec3 VIOLET = vec3(0.56, 0.38, 0.86);
const vec3 PLUM = vec3(0.22, 0.10, 0.42);
const vec3 RUBY = vec3(0.90, 0.16, 0.34);

varying vec2 at;

void vertex() {
	at = VERTEX;
}

float line(float d, float half_width) {
	float aa = max(fwidth(d), 0.0001);
	return 1.0 - smoothstep(half_width - aa * 0.5, half_width + aa * 0.5, abs(d));
}

float below(float d, float edge) {
	float aa = max(fwidth(d), 0.0001);
	return 1.0 - smoothstep(edge - aa * 0.5, edge + aa * 0.5, d);
}

// Distance outside the crest: flared corners, hollow head and foot, a notch in either flank.
float crest(vec2 p) {
	vec2 q = abs(p);
	float wide = extent.x * (0.86 + 0.14 * smoothstep(0.66, 1.0, q.y / extent.y));
	float tall = extent.y * (0.90 + 0.10 * pow(min(q.x / extent.x, 1.0), 2.0));
	float d = max(q.x - wide, q.y - tall);
	return max(d, 21.0 - length(vec2(q.x - extent.x * 0.95, q.y)));
}

void fragment() {
	vec2 p = UV;
	float d = lying ? length(p) - extent.x : crest(p);
	// Screen pixels per mirror pixel; the mirror is never rotated as a whole.
	vec2 span = vec2(1.0 / dFdx(at.x), sign(SCREEN_PIXEL_SIZE.y) / max(abs(dFdy(at.y)), 0.00001));

	vec2 c = lying ? p : p - vec2(0.0, -26.0);
	float r = length(c);
	float sector = lying ? PI / 6.0 : PI / 3.0;
	float a = atan(c.y, c.x) + turn;
	float k = floor(a / sector);
	float odd = mod(k, 2.0);
	float within = a - k * sector;
	float fold = odd > 0.5 ? sector - within : within;
	vec2 source;
	if (lying) {
		// What stands above, upside down, broken by the facets.
		source = vec2(p.x + (odd - 0.5) * 26.0, -abs(p.y) * 1.15 - 20.0);
	} else {
		source = vec2(0.0, -62.0) + r * 0.92 * vec2(sin(fold - sector * 0.5), -cos(fold - sector * 0.5));
	}
	vec3 seen = textureLod(screen_texture, SCREEN_UV + (source - at) * span * SCREEN_PIXEL_SIZE, 0.0).rgb;

	float facet = fract(sin(k * 7.3 + floor(r / 58.0) * 3.1) * 91.7);
	vec3 glass = mix(PLUM, VIOLET, step(0.45, facet) * 0.75 + 0.12);
	float show = lying ? 0.42 : 0.84;
	vec3 colour = mix(glass, seen * mix(vec3(0.86, 0.76, 1.12), vec3(1.10, 0.98, 0.84), odd) + 0.05, show);
	// Hard glints that slip over the facets as they turn.
	float glint = fract((c.x * 0.8 + c.y) / 170.0 + turn * 0.7 + odd * 0.18);
	colour = mix(colour, IVORY, 0.34 * step(glint, 0.10) + 0.22 * step(abs(glint - 0.16), 0.014));

	float spoke = r * sin(min(within, sector - within));
	colour = mix(colour, INK, line(spoke, 2.6));
	colour = mix(colour, GOLD, line(spoke, 1.3));
	// A six-pointed star of leading, as on the card.
	float hex = r * cos(fold - sector * (lying ? 0.0 : 1.0)) - (lying ? extent.x * 0.50 : 62.0);
	colour = mix(colour, INK, line(hex, 3.0));
	colour = mix(colour, IVORY, line(hex, 1.6));
	vec2 gem = vec2(abs(c.x), c.y);
	float ruby = max(gem.x * 0.866 + gem.y * 0.5, -gem.y) - (lying ? 26.0 : 13.0);
	colour = mix(colour, INK, below(ruby, 3.5));
	colour = mix(colour, mix(RUBY, vec3(1.0, 0.62, 0.70), step(c.y + c.x * 0.6, -2.0)), below(ruby, 0.0));

	// Frame, outside in: ink, gold with an ivory bead, ink.
	float lit = step(0.0, sin(atan(p.y, p.x) * 3.0 + 0.8));
	vec3 frame = mix(AMBER, GOLD, lit);
	frame = mix(frame, IVORY, line(d + 9.0, 2.0));
	frame = mix(INK, frame, below(d, -2.5));
	frame = mix(INK, frame, 1.0 - below(d, -15.5));
	colour = mix(frame, colour, below(d, -18.0));
	colour = mix(colour, vec3(1.0, 0.97, 0.90), flash);
	float cover = below(d, 0.0);
	if (falling) {
		cover *= below(length(vec2(at.x, at.y / extent.y)) - extent.x, 0.0);
	}
	COLOR = vec4(mix(colour, COLOR.rgb * colour, 0.5), COLOR.a * cover);
}
