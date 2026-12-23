shader_type spatial;
render_mode unshaded, fog_disabled;

// The painted metal of the Blender project (tools/libra-blender/finish.py), drawn live: flat steps of sky,
// horizon and deck that slide over the gold as it turns and travels. COLOR.r is the baked contact shadow.
uniform sampler2D ramps : source_color, filter_linear, repeat_disable;
// Which palette of ramps.png (tools/libra-blender/export_runtime.py).
uniform float row = 0.0;
// Ink and catchlights are one flat colour instead.
uniform vec4 flat_color : source_color = vec4(0.0);
// Where the part hangs in the picture, in units of 100 px: the reflections belong to the room.
uniform vec3 place;
// The stone of the crest, lit from within.
uniform float burn : hint_range(0.0, 1.0) = 0.0;
// 0 whole, 1 fallen to flakes.
uniform float gone : hint_range(0.0, 1.0) = 0.0;

varying vec3 here;

float hash(vec3 p) {
	return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453);
}

float noise(vec3 p) {
	vec3 i = floor(p);
	vec3 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
			mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}

vec3 ramp(float line, float value) {
	return texture(ramps, vec2((clamp(value, 0.0, 1.0) * 255.0 + 0.5) / 256.0, (line + 0.5) / 9.0)).rgb;
}

vec3 screen(vec3 below, vec3 above, float amount) {
	return mix(below, 1.0 - (1.0 - below) * (1.0 - above), amount);
}

void vertex() {
	here = VERTEX;
}

void fragment() {
	bool jewel = row > 3.5;
	bool amber = row > 2.5 && !jewel;
	vec3 n = normalize(NORMAL);
	vec3 p = here + place;
	float wave = sin(dot(p, vec3(2.9, -2.05, 0.4)));
	float light = dot(n, vec3(-0.41, 0.87, 0.12)) + wave * (amber ? 0.063 : 0.108) + 0.085 * noise(here * 4.3);
	vec3 color = ramp(row, light * 0.485 + 0.47);
	float band = 0.5 + 0.5 * sin(dot(n, vec3(0.58, 0.17, 0.4)) * 3.5 + dot(p, vec3(0.95, -0.62, 0.2)));
	color = screen(color, ramp(7.0, band), jewel ? 0.15 : 0.26);
	color = screen(color, ramp(5.0, n.z), 0.43);
	color = screen(color, ramp(6.0, dot(n, vec3(-0.42, 0.62, 0.59)) + wave * 0.028), jewel ? 0.44 : 0.87);
	color = screen(color, ramp(8.0, dot(n, vec3(0.46, 0.47, 0.753))), 0.96);
	color *= 0.27 + 0.73 * COLOR.r;
	if (jewel) color = mix(color, vec3(1.0, 0.30, 0.10) + color * 0.8, burn);
	color = mix(color, flat_color.rgb, flat_color.a);
	if (gone > 0.0) {
		float left = noise(here * 3.1) * 0.7 + noise(here * 9.0) * 0.3 - gone * 1.15 + 0.1;
		if (left < 0.0) discard;
		color = mix(vec3(1.0, 0.86, 0.45), color, smoothstep(0.03, 0.07, left));
	}
	ALBEDO = OUTPUT_IS_SRGB ? mix(12.92 * color, 1.055 * pow(color, vec3(1.0 / 2.4)) - 0.055, step(vec3(0.0031308), color)) : color;
}
