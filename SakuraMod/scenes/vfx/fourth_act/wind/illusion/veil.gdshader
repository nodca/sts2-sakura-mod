shader_type canvas_item;
render_mode unshaded;

// Local coordinates keep the swap opaque, even with camera shake and UI scaling.
uniform vec2 span;
varying vec2 point;

void vertex() {
	point = VERTEX;
}

void fragment() {
	vec2 p = point / span;
	float phase = COLOR.a;
	float weave = (1.0 - phase) * 3.14159;
	float y = point.y + 16.0 * sin(p.x * 11.0 + weave);
	float v = sin(p.x * 9.0 + weave) * 144.0;
	float a = abs(y - v);
	float b = abs(y + v);
	float feather = smoothstep(0.0, 0.09, min(p.x, 1.0 - p.x))
		* (1.0 - smoothstep(span.y * 0.37, span.y * 0.5, abs(y)));
	float strands = pow(0.5 + 0.5 * cos(a * 0.25 + weave * 5.0), 9.0);
	vec3 mist = mix(vec3(0.12, 0.055, 0.25), vec3(0.39, 0.20, 0.54),
		0.5 + 0.5 * cos(y * 0.038 + p.x * 10.0 - weave));
	mist += vec3(0.34, 0.60, 0.88) * (0.24 + 0.76 * strands) * exp(-a * 0.018);
	mist += vec3(0.97, 0.77, 0.44) * (exp(-b * 0.045) + exp(-a * 0.32));
	COLOR = vec4(mist, phase * feather);
}
