shader_type canvas_item;

// Paints the dragon as flat-cel water over the room: the room bent through it, a few hard
// tones, currents of foam, and a bright skin where it turns away.

uniform sampler2D room : hint_screen_texture, repeat_disable, filter_linear;
uniform vec4 deep : source_color = vec4(0.03, 0.22, 0.66, 1.0);
uniform vec4 main : source_color = vec4(0.08, 0.52, 0.92, 1.0);
uniform vec4 pale : source_color = vec4(0.42, 0.88, 1.0, 1.0);
uniform vec4 foam_tone : source_color = vec4(0.93, 0.995, 1.0, 1.0);
uniform float bend_px = 46.0;
uniform float clarity : hint_range(0.0, 1.0) = 0.56;

float edge(float at, float x) {
	float w = max(fwidth(x), 0.004);
	return smoothstep(at - w, at + w, x);
}

vec4 read(sampler2D shape, vec2 uv) {
	vec4 d = texture(shape, uv);
	d.rgb /= max(d.a, 0.001);
	return d;
}

void fragment() {
	vec4 d = read(TEXTURE, UV);
	if (d.a < 0.02) discard;
	vec3 n = vec3(d.rg * 2.0 - 1.0, 0.0);
	n.z = sqrt(max(0.0, 1.0 - dot(n.xy, n.xy)));
	float foam = d.b;

	// A round column of water shows the room bent, most at its sides.
	vec2 bend = vec2(n.x, -n.y) * (0.25 + 0.75 * (1.0 - n.z)) * bend_px;
	vec3 behind = texture(room, SCREEN_UV + bend * SCREEN_PIXEL_SIZE).rgb;
	vec3 seen = behind * vec3(0.62, 0.98, 1.12) + main.rgb * 0.27;

	float light = dot(n, normalize(vec3(-0.35, 0.78, 0.52)));
	float turn = 1.0 - n.z;
	vec3 body = mix(deep.rgb, main.rgb, edge(0.12, light));
	body = mix(body, pale.rgb, 0.55 * edge(0.80, light));
	float clear = clarity * (1.0 - 0.55 * edge(0.55, turn));
	vec3 c = mix(body, seen, clear);

	// Light gathers low on the far side, as it does in a glass.
	c = mix(c, pale.rgb, 0.50 * edge(0.55, dot(n, normalize(vec3(0.42, -0.72, 0.42)))) * (1.0 - edge(0.80, turn)));
	c = mix(c, pale.rgb, 0.60 * edge(0.58, foam));
	c = mix(c, foam_tone.rgb, 0.95 * edge(0.70, foam));
	c = mix(c, foam_tone.rgb, edge(0.965, dot(n, normalize(vec3(-0.40, 0.62, 0.68)))));

	// Eye sockets, nostrils and the throat.
	c = mix(c, deep.rgb * 0.55, 0.88 * (1.0 - smoothstep(0.03, 0.09, foam)));

	// Skin: a dark line just inside a bright one, also where one coil crosses another.
	vec2 px = TEXTURE_PIXEL_SIZE;
	float open = 0.0;
	float fold = 0.0;
	for (int i = 0; i < 8; i++) {
		vec2 way = vec2(cos(float(i) * TAU / 8.0), sin(float(i) * TAU / 8.0));
		open = max(open, 1.0 - texture(TEXTURE, UV + way * px * 2.6).a);
		vec4 near = read(TEXTURE, UV + way * px * 1.6);
		fold = max(fold, length(near.rg - d.rg) * near.a);
	}
	c = mix(c, deep.rgb, 0.60 * edge(0.80, turn) * (1.0 - edge(0.70, foam)));
	c = mix(c, pale.rgb, 0.75 * smoothstep(0.30, 0.42, fold));
	c = mix(c, foam_tone.rgb, 0.92 * smoothstep(0.35, 0.75, open));
	COLOR = vec4(c, d.a * COLOR.a);
}
