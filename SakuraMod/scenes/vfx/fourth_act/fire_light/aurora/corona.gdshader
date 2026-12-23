shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

#include "res://SakuraMod/shaders/fourth_act/corona.gdshaderinc"

// The corona of a sun. Lengths are measured in radii of the disc.
uniform float reach = 4.0;
uniform float open : hint_range(0.0, 1.2) = 1.0;
uniform float power = 1.0;
uniform float clock = 0.0;
// 0 adds its light to a dark sky; 1 lays it over a bright one, where added light would not show.
uniform float cover : hint_range(0.0, 1.0) = 0.0;
// Where it begins inside the disc: just under the rim of a sun, far in for one lying on the floor.
uniform float inside : hint_range(0.0, 0.97) = 0.97;
uniform vec3 pale : source_color = vec3(1.0, 0.95, 0.80);
uniform vec3 gold : source_color = vec3(1.0, 0.72, 0.32);

void fragment() {
	vec2 p = (UV - 0.5) * 2.0 * reach;
	float r = length(p);
	float turn = atan(p.y, p.x) / TAU + 0.5;
	float out_ = max(r - 1.0, 0.0);
	float edge = smoothstep(inside, 1.01, r);

	vec2 light = corona(r, turn, open, clock);
	float sum = light.x * edge * power;
	vec3 tint = mix(gold, pale, clamp(exp(-out_ * 1.5) + 0.35 * light.y, 0.0, 1.0));
	sum = min(sum, 1.0);
	COLOR = vec4(tint * sum, sum * cover);
}
