shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;
#include "res://SakuraMod/shaders/fourth_act/corona.gdshaderinc"

// The moon's shadow on somebody. Whoever stands in it is only silver lines on the night; its rim is
// an eclipse. Lengths are measured in radii.
uniform sampler2D screen_texture : hint_screen_texture, filter_linear;
uniform float reach = 2.6;
uniform float clock = 0.0;
uniform float power : hint_range(0.0, 1.0) = 1.0;
uniform float open : hint_range(0.0, 1.5) = 0.0;
// At the blow the night turns over for an instant: dark lines on silver.
uniform float burn : hint_range(0.0, 1.0) = 0.0;
// How far the shadow has slid off, and the side the light comes back from.
uniform float slip : hint_range(0.0, 2.1) = 0.0;
uniform float bead : hint_range(0.0, 1.0) = 0.0;
uniform vec2 bead_at = vec2(0.76, -0.65);
uniform vec3 pale : source_color = vec3(0.94, 0.94, 1.0);
uniform vec3 silver : source_color = vec3(0.80, 0.79, 0.97);
uniform vec3 violet : source_color = vec3(0.45, 0.33, 0.86);
uniform vec3 dark : source_color = vec3(0.022, 0.014, 0.060);
uniform vec3 warm : source_color = vec3(1.0, 0.93, 0.74);

float brightness(vec2 uv) {
	return dot(texture(screen_texture, uv).rgb, vec3(0.299, 0.587, 0.114));
}

void fragment() {
	// A quad mesh has its V upside down in 2D.
	vec2 p = (UV - 0.5) * vec2(2.0, -2.0) * reach;
	float r = length(p);
	float turn = atan(p.y, p.x) / TAU + 0.5;
	float soft = max(fwidth(r), 0.003);
	vec2 way = normalize(bead_at);

	float luma = brightness(SCREEN_UV);
	vec2 px = SCREEN_PIXEL_SIZE * 2.0;
	float l = brightness(SCREEN_UV - vec2(px.x, 0.0));
	float e = brightness(SCREEN_UV + vec2(px.x, 0.0));
	float u = brightness(SCREEN_UV - vec2(0.0, px.y));
	float d = brightness(SCREEN_UV + vec2(0.0, px.y));
	// The lines she was drawn with, and where her light parts meet the dark ones.
	float inked = smoothstep(0.05, 0.16, max(min(l, e), min(u, d)) - luma);
	float edge = smoothstep(0.10, 0.34, length(vec2(e - l, d - u)));
	float drawn = max(inked, 0.85 * edge);
	vec3 night = dark + violet * 0.20 * smoothstep(0.25, 0.95, luma);
	vec3 seen = mix(mix(night, pale, drawn), mix(silver, dark, drawn), burn);

	float inside = 1.0 - smoothstep(1.0 - soft, 1.0 + soft, r);
	float shade = inside * (1.0 - smoothstep(1.0 - soft, 1.0 + soft, length(p + way * slip)));
	float cover = shade * power;

	vec2 light = corona(r, turn, open, clock) * smoothstep(0.985, 1.005, r);
	vec3 tint = mix(violet, pale, clamp(exp(-max(r - 1.0, 0.0) * 3.2) + 0.5 * light.y, 0.0, 1.0));
	vec3 glow = tint * min(light.x, 1.0);
	// A drawn rim: thin, and brightest on the side the light is on.
	float lit = 0.45 + 0.55 * smoothstep(-0.6, 1.0, dot(p / max(r, 0.001), way));
	glow += pale * exp(-pow((r - 1.0) / 0.010, 2.0)) * lit;
	// The edge of the shadow as it slides away.
	float leaving = length(p + way * slip);
	glow += pale * exp(-pow((leaving - 1.0) / 0.012, 2.0)) * inside * smoothstep(0.0, 0.12, slip) * 0.8;
	vec2 off = p - way;
	float along = dot(off, way.yx * vec2(-1.0, 1.0));
	float across = dot(off, way);
	float gem = exp(-dot(off, off) / 0.004) + 0.5 * exp(-dot(off, off) / 0.045);
	gem += exp(-abs(across) / 0.007 - abs(along) / 0.34) + exp(-abs(along) / 0.007 - abs(across) / 0.55);
	glow += mix(warm, vec3(1.0), exp(-dot(off, off) / 0.012)) * min(gem, 1.0) * bead;
	COLOR = vec4(seen * cover + glow * power, cover);
}
