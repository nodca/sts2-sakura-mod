shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform float sweep;
uniform float pulse;
uniform float haze;
varying vec3 pos;

void vertex() {
	pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 col = COLOR.rgb;
	float t = abs(pos.y + pos.x * 0.72 - sweep);
	float band = 0.33 * (1.0 - smoothstep(0.26, 0.32, t))
		+ 0.18 * (1.0 - smoothstep(1.15, 1.23, t))
		+ 0.24 * (1.0 - smoothstep(0.06, 0.1, abs(t - 1.52)));
	col += (1.0 - col) * band * vec3(1.0, 0.93, 0.68) * smoothstep(0.20, 0.78, col.r);
	float ruby = smoothstep(0.02, 0.13, col.b - col.g);
	col += ruby * pulse * vec3(0.5, 0.26, 0.32);
	col = mix(col, vec3(0.56, 0.94, 1.0), haze);
	if (OUTPUT_IS_SRGB) {
		col = mix(12.92 * col, 1.055 * pow(col, vec3(1.0 / 2.4)) - 0.055, step(vec3(0.0031308), col));
	}
	ALBEDO = col;
}
