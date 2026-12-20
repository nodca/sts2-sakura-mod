shader_type canvas_item;
render_mode unshaded;

uniform float frame;
uniform float reach;

// One period per eight-frame wing beat. Bend the outer tongues more than the core.
void fragment() {
	float t = UV.x * (reach + 96.0) / reach;
	float head = clamp((frame - 8.25) / 7.75, 0.0, 1.0);
	float tail = smoothstep(24.0, 32.0, frame);
	float phase = (frame - 16.0) * TAU / 8.0;
	float a = t * 14.0 - phase;
	float width = 3.0 + 34.0 * t * (1.0 + 0.21 * cos(a) + 0.12 * cos(2.8 * a + 0.8 * phase));
	float y = (UV.y - 0.5) * 256.0 - sin(PI * t) * 9.0 - t * (7.0 * sin(a) + 4.0 * cos(21.0 * t + phase));
	float q = y / width;
	float eddy = sin(2.3 * a + 0.3 * phase + 5.7 * q) * cos(5.0 * q - a);
	eddy += 0.48 * cos(t * 65.0 - 3.0 * phase - 8.0 * q + 2.0 * eddy);
	float side = abs(q) - 0.26 * eddy - 0.16 * sin(9.0 * q + a);
	float cap = max(t - head, tail - t) * reach / width;
	float d = length(vec2(max(0.0, cap), max(0.0, side))) + 0.12 * cap / (1.0 + abs(cap));
	float hot = 1.0 - smoothstep(0.12, 0.97, d);
	vec3 fire = mix(vec3(1.0, 0.21, 0.035), vec3(1.0, 0.67, 0.09), smoothstep(0.02, 0.37, hot));
	fire = mix(fire, vec3(1.0, 0.98, 0.74), smoothstep(0.51, 0.84, hot));
	float alpha = 0.84 * (1.0 - smoothstep(0.89, 1.04, d)) + 0.35 * exp(-0.5 * (q*q + max(cap, 0.0) * max(cap, 0.0)));
	COLOR = vec4(fire, min(1.0, alpha) * smoothstep(8.3, 10.4, frame) * (1.0 - smoothstep(26.0, 32.0, frame)));
}
