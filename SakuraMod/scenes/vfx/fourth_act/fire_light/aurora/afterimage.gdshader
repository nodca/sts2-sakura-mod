shader_type canvas_item;

// The sun still in the eye after the flash: a blot of light without an edge, which folds up into
// a card of light.
uniform float fold : hint_range(0.0, 1.0) = 0.0;
uniform float power : hint_range(0.0, 1.0) = 1.0;

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	vec2 half_ = mix(vec2(0.46), vec2(0.36, 0.50), fold);
	float round_ = mix(0.46, 0.06, fold);
	vec2 q = abs(p) - half_ + round_;
	float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - round_;
	float soft = mix(0.30, 0.03, fold);
	float body = 1.0 - smoothstep(-soft, soft * 0.6, d);
	float rim = exp(-pow(d / 0.045, 2.0)) * fold;
	float glow = exp(-max(d, 0.0) * mix(7.0, 11.0, fold)) * 0.35;
	vec3 color = mix(vec3(1.0, 0.80, 0.42), vec3(1.0, 0.98, 0.88), body * (1.0 - rim));
	float edge = 1.0 - smoothstep(0.80, 1.0, length(p));
	COLOR = vec4(color, clamp(max(body * mix(0.80, 0.90, fold), rim) + glow * (1.0 - body), 0.0, 1.0) * power * edge);
}
