shader_type spatial;
render_mode unshaded, fog_disabled;

#include "waterline.gdshaderinc"
uniform sampler2D portrait : source_color, filter_linear, repeat_disable;
uniform sampler2D pigments : source_color, filter_linear, repeat_disable;
uniform float blink;
uniform float surge;
uniform float flow;
uniform float glint;

// The two eyes have different projected widths and slopes in the painted three-quarter view.
vec3 eyelid(vec3 base, vec2 pixel, bool near_eye, float amount) {
	vec2 d = pixel - (near_eye ? vec2(633.65, 405.0) : vec2(573.8, 423.0));
	float x = d.x / (near_eye ? 25.0 : 14.4);
	float y = d.y + d.x * (near_eye ? 0.413 : -0.462);
	float bottom = near_eye ? 18.4 - 6.6*x*x : 12.0 - 3.5*x*x;
	float mask = clamp(4.07 - 4.0*x*x, 0.0, 1.0)
		* clamp((y + (near_eye ? 20.1 : 11.9)) * 0.465, 0.0, 1.0)
		* clamp((bottom - y) * 0.71, 0.0, 1.0);
	float edge = mix(near_eye ? -11.21 : -6.9, (near_eye ? 7.7 : 6.55) - 4.7*x*x, amount);
	float dist = abs(y - edge);
	float cover = clamp(max(8.0*amount - 6.9, 1.31 - (y-edge)*0.49), 0.0, 1.0);
	float lash = clamp(((near_eye ? 2.15 : 1.7) - 1.5*x*x - dist)*0.88 + 0.53, 0.0, 1.0);
	vec3 skin = mix(vec3(1.0, 0.83, 0.74), vec3(0.84, 0.53, 0.50), clamp(1.1 - dist*0.12, 0.0, 1.0));
	return mix(base, mix(skin, vec3(0.008, 0.006, 0.022), lash), mask*cover*min(1.0, amount*5.45));
}

void fragment() {
	float delta = waterline(VERTEX.xy);
	if (tide > 0.0 && delta < 0.0) discard;
	float row = UV.x * 32.0;
	int id = int(row);
	float bias = (fract(row) - 0.5) / 0.42;
	float key = dot(normalize(NORMAL), normalize(vec3(-0.61, 0.78, 0.64)));
	float value = clamp((key + bias) * 0.38 + 0.5, 0.0, 1.0);
	vec2 swatch = vec2(value*255.0 + 0.5, floor(row) + 0.5);
	vec3 color = texture(pigments, swatch / vec2(textureSize(pigments, 0))).rgb;
	vec4 detail = texture(portrait, UV2);
	float wash = (1.0 - UV.y) * detail.a;
	color = mix(color, detail.rgb, wash);
	if (id == 1 && blink > 0.0) {
		vec2 p = UV2 * vec2(1536.0, 2048.0);
		color = eyelid(color, p, p.x > 595.0, blink);
	}
	vec2 uv = vec2(UV2.x, 1.0 - UV2.y);
	float phase = TAU * flow;
	if (id == 12 || id == 15 || id == 18) {
		float scale_light = clamp(5.0*cos(dot(uv, vec2(9.52, -29.0)) - phase) - 4.03, 0.0, 1.0);
		float bright = dot(detail.rgb, vec3(0.2126, 0.7152, 0.0722));
		color = mix(color, vec3(0.79, 1.0, 1.0), 0.45*wash*scale_light*clamp(bright*2.45 - 0.93, 0.0, 1.0));
	}
	bool gem = id >= 15 && id <= 19;
	bool fins = id == 6 || id == 12 || id == 13 || id == 26;
	if (id > 1 && id != 20 && id != 21 && id != 23 && id != 25) {
		float wave = max(0.0, 4.0*cos(dot(uv, vec2(6.0,23.0)) - phase) - 3.0);
		float energy = min(1.0, wave*(gem ? 0.44 : (fins ? 0.245 : 0.084))
			+ surge*(gem ? 0.90 : (fins ? 0.54 : 0.17)));
		color *= 1.0 + energy*vec3(0.19, 0.52, 0.34);
		color = mix(color, vec3(0.08,0.96,1.0), energy*0.065);
	}
	color = mix(color, vec3(0.78, 0.97, 1.0), glint*0.42);
	if (tide > 0.0) {
		vec3 foam = mix(vec3(0.0,0.58,1.0), vec3(0.82,1.0,1.0), clamp(3.8-43.0*delta,0.0,1.0));
		color = mix(color, foam, max(0.0, 1.0 - 3.7*delta));
	}
	ALBEDO = color;
}
