shader_type canvas_item;

// A small bright cloud, lit from where the sun stands, that parts to let shafts through.
// The quad is twice as wide as it is high.
uniform float grown : hint_range(0.0, 1.0) = 1.0;
uniform float part : hint_range(0.0, 1.0) = 0.0;
uniform float clock = 0.0;
uniform float seed = 0.0;
uniform vec2 sunward = vec2(0.45, -0.89);
uniform vec3 bright : source_color = vec3(1.0, 0.985, 0.94);
uniform vec3 shade : source_color = vec3(0.72, 0.73, 0.86);
uniform vec3 gold : source_color = vec3(1.0, 0.80, 0.42);

float hash(vec2 p) {
	// Not the usual sine: rounding makes its cells miss each other, which shows as square steps.
	vec3 q = fract(vec3(p.xyx) * 0.1031);
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}

float billow(vec2 p) {
	float sum = 0.0;
	float weight = 0.55;
	for (int i = 0; i < 4; i++) {
		sum += weight * noise(p);
		p = p * 2.07 + vec2(3.1, 1.7);
		weight *= 0.5;
	}
	return sum;
}

float puff(vec2 p, vec2 at, float size) {
	vec2 d = (p - at) / size;
	return exp(-dot(d, d));
}

// How open the cloud is at `x`: three slits of unlike width.
float slit(float x) {
	float open = exp(-pow((x + 0.52) / 0.10, 2.0)) + exp(-pow((x - 0.02) / 0.17, 2.0)) + exp(-pow((x - 0.60) / 0.08, 2.0));
	return min(open, 1.0) * part;
}

float heap(vec2 p) {
	float sum = puff(p, vec2(-1.02, 0.22), 0.36) + puff(p, vec2(-0.50, -0.04), 0.47) + puff(p, vec2(0.14, -0.26), 0.52)
			+ puff(p, vec2(0.70, 0.04), 0.42) + puff(p, vec2(1.16, 0.24), 0.32);
	// Heaped on top, level underneath.
	return sum * (1.0 - smoothstep(0.20, 0.62, p.y));
}

void fragment() {
	// A QuadMesh is upside down in 2D.
	vec2 p = (UV - 0.5) * vec2(4.0, -2.0);
	vec2 drift = vec2(seed + clock * 0.10, seed * 1.7 - clock * 0.05);
	float rough = billow(p * 2.3 + drift);
	// The slits open from below; the crest stays whole.
	float open = slit(p.x + 0.16 * (noise(p * 3.0 + drift) - 0.5)) * smoothstep(-0.30, 0.45, p.y);
	float here = heap(p) * (0.35 + 1.30 * rough) - mix(1.15, 0.42, grown) - 0.8 * open;
	float cover = smoothstep(0.0, 0.24, here);
	// Billows round off towards the sun and darken underneath; the light on them is broad and soft.
	vec2 aside = normalize(sunward) * 0.22;
	float round_ = heap(p) - heap(p + aside);
	float curl = billow(p * 2.3 + drift) - billow((p + aside * 0.7) * 2.3 + drift);
	float light = clamp(0.66 + 0.55 * round_ + 1.10 * curl - 0.42 * smoothstep(-0.15, 0.5, p.y), 0.0, 1.0);
	vec3 color = mix(shade, bright, smoothstep(0.05, 0.95, light));
	// The sun behind shows gold through whatever is thin, most of all at the lips of the slits.
	float thin = 1.0 - smoothstep(0.05, 0.42, here);
	color = mix(color, gold, thin * (0.22 + 0.7 * part * smoothstep(-0.3, 0.3, p.y)));
	COLOR = vec4(color, cover * smoothstep(0.0, 0.25, grown)) * COLOR;
}
