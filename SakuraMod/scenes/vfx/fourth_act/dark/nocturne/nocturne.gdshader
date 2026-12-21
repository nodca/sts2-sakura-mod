shader_type spatial;
render_mode unshaded, fog_disabled;
#include "night.gdshaderinc"

uniform sampler2D portrait : source_color, filter_linear, repeat_disable;
uniform sampler2D open_arms : source_color, filter_linear, repeat_disable;
uniform sampler2D pigments : source_color, filter_linear, repeat_disable;
uniform float brushwork = 1.0;
uniform float blink = 0.0;
uniform float gleam = 0.0;
uniform float eclipse = 0.0;
uniform float penumbra = 1.0;

vec3 lashes(vec3 colour, vec2 p, bool far_eye) {
    vec2 d = p - (far_eye ? vec2(576.7,393.3) : vec2(632.,388.));
    float x = d.x / (far_eye ? 16.0 : 23.8);
    float y = d.y + d.x * (far_eye ? -.107 : .232);
    float sq = x*x;
    float mask = clamp(5.06-5.1*sq,0.0,1.0);
    mask *= clamp(.68*y+(far_eye ? 6.12 : 6.93),0.,1.);
    mask *= clamp((far_eye ? 8.9 : 9.72)-6.*sq-y,0.,1.) * clamp(blink*6.,0.,1.);
    float dist = y - mix(far_eye ? -4.9 : -5.35,
        far_eye ? 4.17-4.46*sq : 5.4-5.45*sq,blink);
    mask *= max(clamp(blink*9.3-7.9,0.,1.),clamp(1.46-.58*dist,0.,1.));
    float width = (far_eye ? 1.77 : 2.10)-1.65*sq;
    float line = clamp((width-abs(dist))*.962+.54,0.,1.);
    vec3 skin = mix(paint(vec3(248.,223.,221.)),paint(vec3(215.,164.,171.)),clamp(1.1-.129*abs(dist),0.,1.));
    return mix(colour,mix(skin,paint(vec3(33.,20.,38.)),line),mask);
}

void fragment() {
    float night = distance_to_night(UV2);
    if (night < -.111) discard;
    float row = UV.x*32.0;
    int id = int(row);
    float bias = (fract(row)-.50)/.42;
    float light = dot(normalize(NORMAL),normalize(vec3(-.54,.84,.63)));
    float x = clamp((light+bias)*.38+.5,0.,1.);
    vec2 swatch = vec2(255.0*x+.5,floor(row)+.5);
    vec3 c = texture(pigments,swatch/vec2(textureSize(pigments,0))).rgb;
    vec4 detail = texture(portrait,UV2);
    if (id==22) {
        // Lift the waist embroidery out of the second painting. The occluded
        // skin and satin have their own base colours, never a frozen arm.
        vec4 lining = texture(open_arms,UV2);
        detail = vec4(mix(lining.rgb,detail.rgb,clamp(29.69-(1.-UV2.y)*59.55,0.,1.)),lining.a);
    }
    c = mix(c,detail.rgb,(1.-UV.y)*detail.a*brushwork);
    if (blink>0. && (id==1 || (id>=26 && id<=30))) {
        vec2 p = UV2 * vec2(1536.,2048.);
        c = lashes(lashes(c,p,false),p,true);
    }
    if (id==31) {
        // Soft contact on the lower silver inlay as the wrists cross.
        float shade = clamp(13.97-24.*(1.-UV2.y),0.,1.) * penumbra;
        c = mix(c,paint(vec3(42.,33.,68.)),shade);
    }
    bool metal = id==9 || id==10 || id==11 || id==16 || id==24 || id==31;
    bool gems = id==12 || id==13;
    bool moon = id==14 || id==15;
    bool satin = (id>=3 && id<=8) || id==20 || id==22 || id==23;
    float glint = moon ? .62 : (gems ? .28 : (metal ? .39 : (satin ? .035 : 0.0)));
    float band = clamp(1. - 8.7*abs(UV2.x+.74*(1.-UV2.y)-2.2*eclipse+.24),0.,1.);
    c = mix(c,paint(vec3(228.,229.,255.)),glint*gleam*(.056+.74*band));
    float veil_weight = (moon || gems) ? .25 : ((id<3 || (id>=26 && id<=30)) ? .012 : .048);
    ALBEDO = light_edge(c,night,veil_weight);
}
