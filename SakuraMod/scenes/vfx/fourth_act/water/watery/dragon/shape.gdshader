shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_opaque, shadows_disabled;

// Lays the straight mesh along a spine and writes what water.gdshader needs to paint it:
// the normal in red and green, foam in blue.

const int KNOTS = 48;
uniform vec3 spine[KNOTS];
uniform vec3 crown[KNOTS];
uniform float span = 1500.0;
uniform float girth = 46.0;
uniform float gape = 0.5;
uniform float age = 0.0;
// 1: it still pours out of the pool, so its tail is a thick stream.
uniform float rooted = 0.0;
// After the bite only its body is left, pouring in behind.
uniform bool headless = false;
// Two crowns of water: where each stands, and its age from 0 to 1 (outside: none).
uniform mat4 crowns[2];
uniform vec2 crown_life;
// Two pools: centre and radius.
uniform vec4 pools[2];
// A stream is a body without head or crest, round at its front.
uniform bool plain = false;
// The whirlpool: the middle of its foot; then radius, height, how far it has climbed, how far it has wound.
uniform vec3 eye;
uniform vec4 whirl = vec4(0.0);
// The share of the shards that ride the stream.
uniform float broken = 0.0;
// Two waves rolling along the floor: where the front is, height, heading (-1 or 1), length behind it.
uniform vec4 rolls[2];
// How far each has worn away, 0 to 1.
uniform vec2 worn;
// The floor they roll on: height, and how far it reaches towards and away from the viewer.
uniform vec2 ground;
// The curtain around her: middle, height, radius, how far it has worn away.
uniform vec4 veil = vec4(0.0);
// Depth to height on screen: the floor is seen from a little above.
const float SLANT = 0.24;
// A breaking wave from its foot up the face, over the lip and down its back, in wave heights.
const float WAVE_X[13] = {0.0, 0.42, 0.66, 0.52, 0.16, -0.26, -0.12, 0.40, 1.05, 1.9, 3.0, 4.6, 6.4};
const float WAVE_Y[13] = {0.0, 0.05, 0.38, 0.78, 0.86, 0.62, 1.04, 1.20, 1.02, 0.66, 0.36, 0.16, 0.06};

varying vec3 stream; // along the body in girths, then a unit circle around it
varying vec2 trait; // closeness to a tip, foam of its own
varying float kind;
varying float face;
varying float hollow;
varying float spent;

void along(float s, out vec3 at, out vec3 on, out vec3 up, out vec3 side) {
	float f = clamp(s, 0.0, 1.0) * float(KNOTS - 1);
	int i = int(clamp(floor(f + 0.5), 1.0, float(KNOTS - 2)));
	float t = clamp(f - float(i) + 0.5, 0.0, 1.0);
	vec3 w = vec3(0.5 * (1.0 - t) * (1.0 - t), 0.5 + t - t * t, 0.5 * t * t);
	at = spine[i - 1] * w.x + spine[i] * w.y + spine[i + 1] * w.z;
	on = normalize(mix(spine[i] - spine[i - 1], spine[i + 1] - spine[i], t));
	up = crown[i - 1] * w.x + crown[i] * w.y + crown[i + 1] * w.z;
	up = normalize(up - on * dot(up, on));
	side = cross(on, up);
	at += on * (s - clamp(s, 0.0, 1.0)) * span;
}

// Half width: a thin stream at the tail, fullest behind the neck.
float width(float s) {
	return girth * max(rooted * 0.62, 0.05 + 0.95 * pow(smoothstep(-0.02, 0.62, s), 0.9)) * (1.0 - 0.26 * smoothstep(0.80, 1.0, s))
		* (plain ? sqrt(clamp((1.0 - s) * 9.0, 0.0, 1.0)) : 1.0);
}

// Three currents twisted into one body, with swells running down them.
vec3 flank(float s, float a) {
	vec3 at, on, up, side;
	along(s, at, on, up, side);
	float x = s * span / girth;
	float rope = 0.13 * abs(cos(1.5 * (a + x * 0.42 - age * 1.6))) + 0.05 * cos(5.0 * a - x * 0.9 + age * 4.0);
	float swell = 0.07 * sin(x * 1.25 + age * 9.0) + 0.04 * sin(x * 2.9 + age * 13.0 + a);
	float r = width(s) * (0.90 + (rope + swell) * smoothstep(1.0, 0.9, s));
	return at + (up * cos(a) + side * sin(a)) * r;
}

float breaker(float x) {
	// Rises slowly towards the tail and drops where it breaks.
	float w = fract(x);
	return smoothstep(0.0, 0.72, w) * (1.0 - smoothstep(0.80, 1.0, w));
}

// `u` runs up a band, `v` across it.
vec3 band(float arm, float u, float v) {
	float a = (arm + u * 1.25) * TAU - whirl.w;
	float loose = 0.06 * sin(a * 2.0 + age * 5.0) + 0.05 * sin(u * 17.0 - age * 13.0);
	float r = whirl.x * (0.80 + 0.42 * pow(u, 1.4) + loose + 0.13 * (1.0 - 4.0 * (v - 0.5) * (v - 0.5)));
	float broad = whirl.y * 0.17 * (0.3 + 0.7 * whirl.z) * sin(PI * clamp(u * 1.05 + 0.04, 0.0, 1.0)) * (0.8 + 0.25 * sin(u * 9.0 + arm * 20.0 + age * 6.0));
	return eye + vec3(cos(a) * r, u * whirl.y * whirl.z + (v - 0.35) * broad + sin(a) * r * 0.22, -sin(a) * r);
}

// `u` runs from the foot of the wave to the end of the water behind it, `v` across the floor.
vec3 roller(int which, float u, float v) {
	vec4 roll = rolls[which];
	float across = v * 2.0 - 1.0;
	float edge = sqrt(max(0.0, 1.0 - across * across));
	float tall = roll.y * (0.02 + 0.98 * smoothstep(0.05, 0.85, edge)) * (1.0 + 0.16 * sin(across * 6.0 + age * 3.0) + 0.09 * sin(across * 15.0 - age * 5.0) + 0.07 * sin(across * 31.0 + age * 9.0));
	float f = clamp(u, 0.0, 1.0) * 12.0;
	int i = int(clamp(floor(f + 0.5), 1.0, 11.0));
	float t = clamp(f - float(i) + 0.5, 0.0, 1.0);
	vec3 w = vec3(0.5 * (1.0 - t) * (1.0 - t), 0.5 + t - t * t, 0.5 * t * t);
	float x = dot(w, vec3(WAVE_X[i - 1], WAVE_X[i], WAVE_X[i + 1])) * tall;
	float y = dot(w, vec3(WAVE_Y[i - 1], WAVE_Y[i], WAVE_Y[i + 1])) * tall;
	// Behind the wave the water still runs back to where it came from.
	x = mix(x, max(roll.w, x), smoothstep(0.80, 1.0, u));
	float lag = (1.0 - edge) * 150.0 + 22.0 * sin(across * 5.0 + age * 2.2) + 10.0 * sin(across * 13.0 - age * 3.4);
	float z = across * ground.y * mix(1.0, 0.62, smoothstep(0.75, 1.0, u));
	return vec3(roll.x - roll.z * (x + lag * (1.0 - smoothstep(0.80, 1.0, u))), ground.x + y - z * SLANT, z);
}

// How high the curtain stands at `u`: tongues of water that lean and sway, down to nothing at its ends.
float tongue(float u) {
	float side = pow(max(0.0, cos((u - 0.5) * PI)), 0.55);
	float sway = u + 0.012 * sin(age * 3.1 + u * 9.0);
	// Round valleys and narrow tips, as in any splash.
	float peaks = 0.62 * pow(0.5 + 0.5 * sin(sway * 25.0 + 0.9 + age * 0.5), 2.6) + 0.38 * pow(0.5 + 0.5 * sin(sway * 44.0 - age * 1.3), 2.2);
	return side * (0.40 + 0.72 * peaks);
}

// `u` runs around her, `v` up. It winds as it rises.
vec3 drape(float u, float v) {
	float a = PI * mix(0.02, 1.40, u) - 0.30 * v;
	float r = veil.z * (1.0 - 0.16 * v + 0.40 * v * v * v) + 8.0 * sin(u * 23.0 + v * 6.0 - age * 3.6) + 4.0 * sin(u * 57.0 + v * 11.0 - age * 6.0);
	float z = sin(a) * r;
	return vec3(veil.x + cos(a) * r, ground.x - z * SLANT + veil.y * tongue(u) * v, z);
}

vec3 fin(float s, float v) {
	vec3 at, on, up, side;
	along(s, at, on, up, side);
	float x = s * span / girth;
	float tall = breaker(-x * 0.62 - age * 2.2) * (0.75 + 0.35 * sin(x * 1.7));
	float high = width(s) * (0.22 + 0.95 * tall) * smoothstep(1.0, 0.93, s) * smoothstep(0.02, 0.2, s);
	float curl = v * v;
	return at + up * (width(s) * 0.84 + high * (v - 0.25 * curl * tall)) - on * high * (0.25 * v + 0.95 * curl)
		+ side * high * 0.28 * sin(x * 1.1 + v * 2.0 + age * 5.0) * v;
}

void vertex() {
	kind = UV2.x;
	hollow = UV2.y;
	spent = 0.0;
	face = kind < 0.5 ? clamp(VERTEX.x / 60.0, 0.0, 1.0) : 0.0;
	trait = vec2(COLOR.r, COLOR.b);
	vec3 at, on, up, side;
	float s = UV.x;
	float a = UV.y * TAU;
	if (kind < 0.5) {
		float scale = girth / 23.0;
		vec3 p = VERTEX;
		vec3 n = NORMAL;
		if (COLOR.g > 0.5) {
			float c = cos(-gape), z = sin(-gape);
			vec2 q = p.xy - vec2(6.0, -6.0);
			p.xy = vec2(6.0, -6.0) + vec2(c * q.x - z * q.y, z * q.x + c * q.y);
			n.xy = vec2(c * n.x - z * n.y, z * n.x + c * n.y);
		}
		float loose = trait.x * trait.x * (1.0 - trait.y);
		p.y += loose * (6.0 * sin(age * 9.0 + p.x * 0.06 + UV.y * 9.0));
		p.z += loose * (5.0 * cos(age * 7.0 + p.x * 0.05 + UV.y * 13.0));
		float ripple = 0.9 * sin(p.x * 0.22 + age * 11.0 + p.y * 0.12) * (1.0 - trait.y);
		p += n * ripple;
		n.x -= 0.20 * cos(p.x * 0.22 + age * 11.0 + p.y * 0.12) * (1.0 - trait.y);
		along(1.0 + p.x * scale / span, at, on, up, side);
		VERTEX = at + (up * p.y + side * p.z) * scale;
		NORMAL = normalize(on * n.x + up * n.y + side * n.z);
		stream = vec3((span + p.x * scale) / girth, normalize(vec2(p.y - 4.0, p.z) + 0.001));
	} else if (kind < 1.5) {
		s *= plain ? 0.9995 : 1.0 - 34.0 * girth / 23.0 / span;
		VERTEX = flank(s, a);
		vec3 ds = flank(s + 0.002, a) - flank(s - 0.002, a);
		vec3 da = flank(s, a + 0.05) - flank(s, a - 0.05);
		NORMAL = normalize(cross(da, ds));
		along(s, at, on, up, side);
		NORMAL *= sign(dot(NORMAL, VERTEX - at) + 1e-5);
		stream = vec3(s * span / girth, cos(a), sin(a));
	} else if (kind < 2.5) {
		s *= 1.0 - 34.0 * girth / 23.0 / span;
		VERTEX = fin(s, UV.y);
		NORMAL = normalize(cross(fin(s + 0.002, UV.y) - fin(s - 0.002, UV.y), fin(s, UV.y + 0.06) - fin(s, UV.y - 0.06)));
		stream = vec3(s * span / girth, UV.y, 0.0);
	} else if (kind > 11.5) {
		VERTEX = veil.y > 1.0 ? drape(s, UV.y) : vec3(0.0, 0.0, 9000.0);
		NORMAL = normalize(cross(drape(s + 0.004, UV.y) - drape(s - 0.004, UV.y), drape(s, UV.y + 0.02) - drape(s, UV.y - 0.02)));
		stream = vec3(s, UV.y, 0.0);
		spent = veil.w;
		trait = vec2(0.0);
	} else if (kind > 9.5) {
		int which = int(kind + 0.5) - 10;
		VERTEX = rolls[which].y > 1.0 ? roller(which, s, UV.y) : vec3(0.0, 0.0, 9000.0);
		NORMAL = normalize(cross(roller(which, s + 0.004, UV.y) - roller(which, s - 0.004, UV.y), roller(which, s, UV.y + 0.02) - roller(which, s, UV.y - 0.02)) + vec3(0.0, 1e-4, 0.0));
		stream = vec3((VERTEX.x - rolls[which].x) * 0.01, UV.y * 2.0 - 1.0, s);
		spent = worn[which];
		trait = vec2(0.0);
	} else if (kind > 8.5) {
		// Shards ride with the water, tumbling.
		float seed = UV.y;
		along(0.10 + 0.82 * UV.x, at, on, up, side);
		float turn = seed * TAU * 5.0 + age * 3.0;
		vec3 centre = at + (up * cos(turn) + side * sin(turn)) * width(0.10 + 0.82 * UV.x) * (0.9 + 0.9 * fract(seed * 7.0));
		float spin = age * (5.0 + 6.0 * fract(seed * 3.0)) + seed * 40.0;
		vec3 across = vec3(cos(spin), sin(spin) * 0.6, sin(spin) * 0.8);
		vec3 tall = normalize(vec3(-sin(spin * 0.7), cos(spin * 0.7), 0.35));
		vec2 corner = COLOR.rg * 2.0 - 1.0;
		VERTEX = seed < broken ? centre + (across * corner.x + tall * corner.y) * (24.0 + 22.0 * fract(seed * 13.0)) : vec3(0.0, 0.0, 9000.0);
		NORMAL = normalize(cross(across, tall));
		stream = vec3(corner, seed);
		trait = vec2(0.0);
	} else if (kind > 7.5) {
		float arm = COLOR.r;
		VERTEX = whirl.z > 0.001 ? band(arm, s, UV.y) : vec3(0.0, 0.0, 9000.0);
		vec3 out_way = VERTEX - eye;
		out_way.y = 0.0;
		// Domed across, so that the light runs along its middle.
		NORMAL = normalize(normalize(out_way + 0.001) + vec3(0.0, 1.9 * (UV.y - 0.45), 0.0));
		stream = vec3(s, UV.y, arm);
		spent = smoothstep(0.05, -0.15, out_way.z / whirl.x) * smoothstep(1.02, 0.62, abs(out_way.x) / whirl.x);
		trait = vec2(0.0);
	} else if (kind > 5.5) {
		vec4 pool = pools[int(kind + 0.5) - 6];
		float reach = pool.w * (1.0 + 0.05 * sin(3.0 * a + age * 2.0) + 0.035 * sin(7.0 * a - age * 3.1));
		float swell = s * 21.0 - age * 9.0;
		VERTEX = pool.xyz + vec3(cos(a) * s, sin(a) * s * 0.24, -sin(a) * s) * reach + vec3(0.0, sin(swell) * 4.0 * (1.0 - s), 0.0);
		NORMAL = normalize(vec3(-cos(a) * cos(swell) * 0.45 * (1.0 - 0.6 * s), 0.62, 0.78 + sin(a) * cos(swell) * 0.45));
		stream = vec3(s, cos(a) * s, sin(a) * s);
	} else if (kind > 3.5) {
		int which = int(kind + 0.5) - 4;
		float life = crown_life[which];
		float grown = 1.0 - pow(1.0 - clamp(life, 0.0, 1.0), 3.0);
		vec3 p = VERTEX;
		// Thrown out fast, then the tips sail on while the rest sinks back.
		p.xz *= 0.50 + 0.80 * grown + 0.35 * trait.x * life;
		p.y *= 0.40 + 1.00 * sin(PI * min(pow(clamp(life, 0.0, 1.0), 0.55) * 0.93, 1.0));
		p.y -= 60.0 * life * life * trait.x;
		p += NORMAL * (1.4 * sin(p.x * 0.13 + age * 12.0) * cos(p.z * 0.11 - age * 9.0) - 7.0 * life * life);
		VERTEX = life <= 0.0 || life >= 1.0 ? vec3(0.0, 0.0, 9000.0) : (crowns[which] * vec4(p, 1.0)).xyz;
		NORMAL = normalize(mat3(crowns[which]) * NORMAL);
		spent = smoothstep(0.45, 1.0, life);
		stream = vec3(length(p.xz) * 0.03 + p.y * 0.022, normalize(p.xz + 0.001) * 1.6);
	} else {
		// Drops shaken off, left behind and shrinking.
		float life = fract(UV.x * 7.31 + age * 0.9);
		s = fract(UV.x + UV.y * 0.37);
		along(s, at, on, up, side);
		float turn = UV.y * TAU * 5.0;
		vec3 out_way = up * (cos(turn) + 0.35) + side * sin(turn);
		vec3 centre = at + out_way * width(s) * (1.0 + 1.2 * life) - on * girth * 1.6 * life - vec3(0.0, girth * 1.1 * life * life, 0.0);
		vec3 local = COLOR.rgb * 2.0 - 1.0;
		float size = girth * (0.05 + 0.13 * fract(UV.y * 17.0)) * sin(PI * min(life * 1.2 + 0.1, 1.0));
		VERTEX = centre + (on * local.x * 1.5 + up * local.y + side * local.z) * size;
		NORMAL = normalize(on * local.x + up * local.y + side * local.z);
		trait = vec2(0.0);
		stream = vec3(0.0);
	}
}

float hash(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

float noise(vec3 p) {
	vec3 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}

void fragment() {
	vec3 n = normalize(NORMAL);
	n *= n.z < 0.0 ? -1.0 : 1.0;
	float foam;
	if (kind > 11.5) {
		// It streams upwards in threads, and tears along its lip.
		float wind = stream.x + stream.y * 0.16;
		float thread = noise(vec3(wind * 34.0, stream.y * 2.4 - age * 3.2, 2.0));
		float broad = noise(vec3(wind * 13.0, stream.y * 1.6 - age * 2.2, 9.0));
		float torn = noise(vec3(stream.x * 26.0, age * 3.0, stream.y * 3.0));
		if (stream.y > 0.84 + 0.30 * torn || noise(vec3(stream.x * 16.0, stream.y * 5.0, 5.0)) < spent * 1.1) discard;
		foam = 0.08 + 0.36 * broad + 0.44 * thread + 0.26 * smoothstep(0.84, 1.06, stream.y + 0.30 * (torn - 0.5));
	} else if (kind > 9.5) {
		float run = noise(vec3(stream.x * 2.6, stream.y * 9.0, age * 1.4));
		float lace = noise(vec3(stream.x * 6.0 + age, stream.y * 19.0, age * 2.0));
		float back = smoothstep(0.66, 1.0, stream.z);
		// The water behind the wave thins into lace; its edges are ragged.
		if (lace * 0.6 + run * 0.4 < 0.34 * back + 0.5 * smoothstep(0.86, 1.0, stream.z) + spent * 0.95) discard;
		if (abs(stream.y) > 0.93 + 0.14 * (lace - 0.5)) discard;
		float lip = smoothstep(0.30, 0.38, stream.z) * (1.0 - smoothstep(0.46, 0.60, stream.z + 0.22 * (lace - 0.5)));
		float foot = 1.0 - smoothstep(0.02, 0.09, stream.z);
		foam = 0.13 + 0.36 * run + 0.28 * lace + 0.24 * max(lip, foot);
	} else if (kind > 8.5) {
		// A white plate with a pale bevel, so that it stands out from the water.
		foam = stream.x + stream.y * 0.6 > 0.25 ? 0.64 : 0.95;
	} else if (kind > 7.5) {
		// Behind whoever it holds, it narrows to a point and does not show.
		float run = noise(vec3(stream.x * 9.0 + whirl.w * 1.6, stream.y * 5.0, stream.z * 30.0));
		float lip = abs(stream.y - 0.5) * 2.0;
		if (lip > (0.80 + 0.35 * run) * (1.0 - spent) || spent > 0.97) discard;
		foam = 0.30 + 0.34 * run + 0.42 * smoothstep(0.62, 0.95, lip + 0.25 * (run - 0.5));
	} else if (kind > 5.5) {
		float ring = sin(stream.x * 21.0 - age * 9.0 + 2.2 * noise(vec3(stream.yz * 5.0, age)));
		foam = 0.30 + 0.34 * smoothstep(0.55, 0.95, ring) * stream.x + 0.12 * noise(vec3(stream.yz * 9.0, age * 2.0));
	} else if (kind > 3.5) {
		float lace = noise(vec3(stream.x * 2.2 - age * 5.0, stream.yz * 2.6 + kind));
		foam = 0.62 * lace + 0.20 + 0.30 * smoothstep(0.55, 1.0, trait.x);
		// It comes apart in holes, not by fading.
		if (noise(vec3(stream.x * 3.0, stream.yz * 4.0 + kind)) < spent) discard;
	} else if (kind > 2.5) {
		foam = 0.35;
	} else if (kind > 1.5) {
		// The crest: clear at its root, white and torn at its lip.
		float torn = noise(vec3(stream.x * 3.2 + age * 7.0, stream.y * 2.0, 3.0));
		if (stream.y > 0.80 + 0.35 * torn) discard;
		foam = 0.15 + 0.85 * smoothstep(0.35, 0.95, stream.y + 0.30 * (torn - 0.5));
	} else {
		// Currents drawn out along the body, wound around it.
		float wind = stream.x * 0.42 - age * 1.6;
		vec2 ring = mat2(vec2(cos(wind), sin(wind)), vec2(-sin(wind), cos(wind))) * stream.yz;
		float broad = noise(vec3(stream.x * 0.55 + age * 3.2, ring * 2.6 + 7.0));
		float fine = noise(vec3(stream.x * 1.3 + age * 5.5, ring * 6.0 + 21.0));
		foam = 0.62 * broad + 0.38 * fine;
		foam = mix(foam, 0.42 + 0.5 * foam, smoothstep(0.25, 1.0, trait.x));
		// The face stays calm enough to read.
		foam -= 0.13 * smoothstep(0.0, 0.4, face) * (1.0 - trait.x);
	}
	if (kind < 0.5 && (headless || plain) || plain && kind > 1.5 && kind < 2.5) discard;
	// Kept above nothing, so that nothing can mean a hollow.
	foam = mix(max(foam, 0.12), 1.0, step(0.5, trait.y));
	foam = kind < 0.5 && hollow > 0.5 ? 0.0 : foam;
	vec3 packed = vec3(n.xy * 0.5 + 0.5, foam);
	// The viewport encodes sRGB on the way out.
	ALBEDO = mix(pow((packed + 0.055) / 1.055, vec3(2.4)), packed / 12.92, lessThan(packed, vec3(0.04045)));
}
