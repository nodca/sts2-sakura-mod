shader_type canvas_item;
render_mode unshaded;

// A ribbon of Windy's own silk turned to wind, for wind/brush.gd: ivory where it catches the
// light, jade folds, a dark hem, and a tail that parts into long tapering strands.
// UV.x runs tail to head, UV.y across.

uniform float flow = 0.0;
uniform float seed = 0.0;
uniform float tail_fray = 0.5;
uniform float side_fray = 0.0;
uniform float leading = 0.0;
uniform float alpha = 1.0;
uniform vec3 ivory : source_color = vec3(1.0, 1.0, 0.93);
uniform vec3 mint : source_color = vec3(0.74, 0.98, 0.84);
uniform vec3 jade : source_color = vec3(0.36, 0.80, 0.68);
uniform vec3 deep : source_color = vec3(0.10, 0.42, 0.45);

void fragment() {
	float w = mix(UV.y, 1.0 - UV.y, leading);
	float strands = 4.0;
	float id = floor(w * strands);
	float across = abs(fract(w * strands) - 0.5) * 2.0;
	float ends = fract(sin(id * 12.9 + seed * 78.2) * 437.5);
	float left = clamp(UV.x / max(tail_fray, 0.001), 0.0, 1.0);
	float keep = left * 1.7 - across * (1.0 - left * 0.4) - ends * 0.55 * (1.0 - left);
	// The trailing side sheds whole strands, one after another.
	keep = min(keep, 1.0 + (1.0 - w) * 2.0 - side_fray * (1.6 + ends) * (1.0 - UV.x));
	float cover = clamp(keep / max(fwidth(keep), 0.0001) + 0.5, 0.0, 1.0);
	float hem = min(w, 1.0 - w);
	float aa = max(fwidth(w), 0.0001);
	cover *= clamp(hem / aa, 0.0, 1.0);

	// Folds wander across the cloth as it runs.
	float fold = w + 0.09 * sin(UV.x * 7.0 - flow * 9.0 + seed * 6.3);
	vec3 colour = mix(ivory, mint, smoothstep(0.34 - aa, 0.34 + aa, fold));
	colour = mix(colour, jade, smoothstep(0.62 - aa, 0.62 + aa, fold));
	float crease = abs(fold - 0.50 - 0.05 * sin(UV.x * 5.0 + seed * 9.0));
	colour = mix(colour, jade, (1.0 - smoothstep(0.018, 0.018 + aa, crease)) * smoothstep(0.1, 0.3, UV.x));
	colour = mix(colour, deep, smoothstep(0.88 - aa, 0.88 + aa, w));
	COLOR = vec4(colour, cover * alpha * COLOR.a);
}
