shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform sampler2D ink : source_color, filter_linear, repeat_disable;
uniform float pooled;
uniform float drain;

varying vec4 fallen;
varying vec2 position;

void vertex() {
	fallen = CUSTOM0;
	position = VERTEX.xy;
}

void fragment() {
	// The dark figure drains from the hood down; the empty lining stays opaque.
	if (fallen.a > 0.5 && drain > 0.0) {
		float wave = sin(position.x * 14.0 + position.y * 2.0)
			+ 0.45 * sin(position.x * 37.0 - position.y * 4.0);
		if (position.y + 0.38 * wave > mix(11.0, -1.0, drain)) {
			discard;
		}
	}
	vec4 wash = texture(ink, UV);
	vec4 folds = texture(ink, UV2);
	vec3 silk = mix(COLOR.rgb, wash.rgb, wash.a);
	vec3 cloth = mix(fallen.rgb, folds.rgb, folds.a);
	vec3 c = mix(silk, cloth, pooled);
	if (OUTPUT_IS_SRGB) {
		c = mix(12.92 * c, 1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, step(vec3(0.0031308), c));
	}
	ALBEDO = c;
}
