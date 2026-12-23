shader_type canvas_item;
render_mode unshaded;

// The wall of her sphere gone out over the room (void.gd's drain): inside it the picture has
// lost its colour, its front bends what it passes over, and broken ink crests follow it.
uniform float radius_px = 200.0;
uniform float half_px = 300.0;
uniform float flow = 0.0;
uniform float strength : hint_range(0.0, 1.0) = 1.0;
uniform float flare : hint_range(0.0, 1.0) = 0.0;
// Tears the edge as it closes.
uniform float torn : hint_range(0.0, 1.0) = 0.0;
uniform vec3 edge_color : source_color = vec3(0.72, 0.95, 1.0);
uniform vec3 corona_color : source_color = vec3(0.16, 0.42, 0.95);
uniform sampler2D screen_texture : hint_screen_texture, filter_linear;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
	vec2 p = (UV - 0.5) * 2.0 * half_px;
	float r = length(p);
	vec2 around = p / max(r, 0.001);
	float size = radius_px * (1.0 + torn * 0.5 * (noise(around * 3.0 + 5.0) - 0.5) + torn * 0.12 * (noise(around * 10.0 + flow) - 0.5));
	float behind = size - r;
	float inside = smoothstep(-1.2, 1.2, behind);

	float bend = clamp(size / 500.0, 0.25, 1.0);
	float swell = sin(behind * 0.075) * exp(-max(behind, 0.0) / 46.0) * inside;
	vec3 seen = texture(screen_texture, SCREEN_UV + around * swell * 9.0 * bend * SCREEN_PIXEL_SIZE).rgb;
	float luma = dot(seen, vec3(0.299, 0.587, 0.114));
	vec3 bare = mix(vec3(0.05, 0.065, 0.11), vec3(0.76, 0.83, 0.95), smoothstep(0.0, 1.0, luma));
	vec3 rgb = mix(seen, bare, strength);

	// Crests behind the front, each broken by hand, darker and lighter by turns.
	float reach = clamp(size / 190.0, 0.35, 1.0);
	for (int i = 0; i < 4; i++) {
		float at = (16.0 + 27.0 * float(i) + 5.0 * float(i * i)) * reach;
		float wide = 2.3 - 0.4 * float(i);
		float line = 1.0 - smoothstep(wide * 0.5, wide * 0.5 + 1.3, abs(behind - at));
		float brush = smoothstep(0.46, 0.54, noise(around * (4.0 + float(i)) + float(i) * 11.0 + flow * 0.25));
		float ink = line * brush * (1.0 - 0.2 * float(i)) * strength;
		rgb = mix(rgb, i % 2 == 0 ? vec3(0.02, 0.03, 0.06) : vec3(0.93, 0.98, 1.0), ink);
	}

	float width = 24.0 * (1.0 + 0.8 * flare) * reach;
	float out_d = max(-behind, 0.0) / width;
	float glow = exp(-out_d * out_d * 1.6);
	float rim = exp(-pow(out_d / 0.22, 2.0));
	float spill = exp(-max(behind, 0.0) / (width * 0.55));
	vec3 light = mix(corona_color, edge_color, clamp(rim + 0.35 * glow + 0.4 * flare, 0.0, 1.0));
	rgb = mix(rgb, edge_color, spill * (0.5 + 0.4 * flare) * max(strength, flare));
	COLOR = vec4(mix(light, rgb, inside), mix(glow * 0.9 * max(strength, flare), 1.0, inside) * COLOR.a);
}
