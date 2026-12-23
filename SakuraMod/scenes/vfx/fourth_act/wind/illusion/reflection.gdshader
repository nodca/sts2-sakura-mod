shader_type canvas_item;
render_mode unshaded;

// A body's reflection in flight: its own relief, in three flat lilac tones.

uniform float strength = 1.0;

void fragment() {
	vec4 image = texture(TEXTURE, UV);
	float light = dot(image.rgb, vec3(0.30, 0.45, 0.25));
	vec3 colour = mix(vec3(0.42, 0.24, 0.72), vec3(0.72, 0.54, 0.98), smoothstep(0.50, 0.54, light));
	colour = mix(colour, vec3(1.0, 0.95, 0.88), smoothstep(0.78, 0.82, light));
	COLOR = vec4(colour, image.a * strength);
}
