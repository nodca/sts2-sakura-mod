shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;
#include "res://SakuraMod/shaders/fourth_act/corona.gdshaderinc"

// The black moon Dark holds up in Eternal Night. Lengths are measured in radii of its disc.
uniform float reach = 4.0;
uniform float clock = 0.0;
uniform float open : hint_range(0.0, 1.5) = 0.0;
uniform vec3 pale : source_color = vec3(0.93, 0.93, 1.0);
uniform vec3 violet : source_color = vec3(0.45, 0.33, 0.86);
uniform vec3 dark : source_color = vec3(0.030, 0.020, 0.075);

void fragment() {
	// A quad mesh has its V upside down in 2D.
	vec2 p = (UV - 0.5) * vec2(2.0, -2.0) * reach;
	float r = length(p);
	float turn = atan(p.y, p.x) / TAU + 0.5;
	float soft = max(fwidth(r), 0.004);
	float cover = 0.94 * (1.0 - smoothstep(1.0 - soft, 1.0 + soft, r));
	// Its night side keeps a breath of violet towards the edge.
	vec3 night = dark + violet * 0.16 * smoothstep(0.55, 1.0, r);

	vec2 light = corona(r, turn, open, clock) * smoothstep(0.985, 1.01, r);
	vec3 tint = mix(violet, pale, clamp(exp(-max(r - 1.0, 0.0) * 2.4) + 0.5 * light.y, 0.0, 1.0));
	vec3 glow = tint * min(light.x, 1.0) + pale * exp(-pow((r - 1.0) / 0.022, 2.0));
	COLOR = vec4(night * cover + glow, cover);
}
