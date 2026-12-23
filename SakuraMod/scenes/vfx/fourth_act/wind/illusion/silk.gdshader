shader_type canvas_item;
render_mode unshaded;

// A ribbon of Illusion's gauze, for wind/brush.gd: gold selvedges, violet weave between them,
// thinning into loose threads at the tail. UV.x runs tail to head, UV.y across.

uniform float flow = 0.0;
uniform float seed = 0.0;
uniform float tail_fray = 0.5;
uniform float side_fray = 0.0;
uniform float leading = 0.0;
uniform float alpha = 1.0;
uniform vec3 gold : source_color = vec3(1.0, 0.80, 0.36);
uniform vec3 ivory : source_color = vec3(1.0, 0.96, 0.84);
uniform vec3 violet : source_color = vec3(0.60, 0.40, 0.88);
uniform vec3 plum : source_color = vec3(0.40, 0.23, 0.66);

void fragment() {
	float w = mix(UV.y, 1.0 - UV.y, leading);
	float threads = 4.0;
	float thread = abs(fract(w * threads) - 0.5) * 2.0;
	// Towards the tail only the middle of each thread is left.
	float left = clamp(UV.x / max(tail_fray, 0.001), 0.0, 1.0);
	float ends = fract(sin(floor(w * threads) * 12.9 + seed * 78.2) * 437.5);
	float keep = left * 1.5 - thread - ends * 0.45 * (1.0 - left);
	float cover = clamp(keep / max(fwidth(keep), 0.0001) + 0.5, 0.0, 1.0);
	float aa = max(fwidth(w), 0.0001);
	// The cloth turns as it runs: its lit face and its shaded face alternate.
	float turn = smoothstep(-0.03, 0.03, sin(UV.x * 5.5 - flow * 7.0 + seed * 6.0) + 0.25);
	vec3 colour = mix(plum, violet, turn);
	colour = mix(colour, colour * 1.35 + 0.05, step(0.62, thread) * 0.6);
	float hem = min(w, 1.0 - w);
	colour = mix(mix(gold, ivory, turn * step(w, 0.5)), colour, smoothstep(0.17 - aa, 0.17 + aa, hem));
	cover *= clamp(hem / aa, 0.0, 1.0);
	COLOR = vec4(colour, cover * alpha * COLOR.a);
}
