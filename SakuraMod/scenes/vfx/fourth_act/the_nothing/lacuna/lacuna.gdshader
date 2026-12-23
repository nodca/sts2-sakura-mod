shader_type spatial;
render_mode unshaded, fog_disabled;

// Packed pigment rows match the material slots of Lacuna, before the contour pass.
uniform sampler2D pigments : source_color, filter_linear, repeat_disable;
uniform sampler2D vellum : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D portrait : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D masks : filter_linear_mipmap, repeat_disable;
uniform float blink;
uniform float lustre;

// Each mask channel describes only one surface, including the overlapping
// layers of the dress and the curls crossing the temples. -1 = pure cel ramp.
const int STENCIL[32] = int[32](
    2,1,-1,-1,7,3,6,-1,6,-1,-1,0,0,0,0,0,0,0,-1,5,5,-1,-1,-1,4,8,9,10,11,-1,-1,-1
);

void fragment() {
    float row = UV.x * 32.;
    int id = int(row);
    float bias = (fract(row) - .50) / .42;
    float key = dot(normalize(NORMAL),normalize(vec3(-.52,.64,.74)));
    float ramp = clamp(.5 + .38*(key+bias),0.,1.);
    vec2 coord = vec2(.5 + 255. * ramp, floor(row)+.5) / vec2(257.,32.);
    vec3 cel = texture(pigments,coord).rgb;
    vec3 ink = mix(cel,COLOR.rgb,id >= 30 ? .85 : .29);
    float facing = clamp(1.-UV.y,0.,1.);
    int field = STENCIL[id];
    if (field >= 0) {
        // UV2 was written in bind pose. Never reproject when the character moves.
        vec2 offset = vec2(float((field/3)%2), float(field/6));
        float isolation = texture(masks,(UV2+offset)*.5)[field%3];
        vec4 paint = texture(portrait,UV2);
        if ((field>=2 && field<=8 && field!=5) || id==19) {
            float lightness = dot(paint.rgb,vec3(.213,.715,.072));
            isolation *= 1.-clamp(1.95-4.1*lightness,0.,1.);
        }
        vec3 moving_light = vec3(1.) + .51 * (cel-COLOR.rgb);
        ink = mix(ink, paint.rgb*moving_light, isolation * paint.a * facing);
    }
    if (id == 1) {
        vec2 p = (UV2 * vec2(1290.,1775.) - vec2(480.,210.)) / 220.;
        float cell = round(blink*15.);
        vec2 tile = vec2(mod(cell,4.),floor(cell*.25));
        vec4 lid = texture(vellum,(tile+p)*.25);
        ink = mix(ink,lid.rgb,lid.a*facing);
    }
    if (id >= 19 && id <= 23 && id != 21) {
        ink += vec3(.24,.77,1.) * lustre * (id == 20 ? .62 : .30);
    }
    ALBEDO = ink;
}
