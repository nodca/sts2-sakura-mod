shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;
#include "res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/dawn.gdshaderinc"

void vertex() {
    VERTEX += NORMAL * (COLOR.a*.015);
}

void fragment() {
    int id = int(UV.x*32.);
    float dawn = distance_to_dawn(UV2);
    if (dawn < -.111 || COLOR.a < 0.001) discard;
    vec3 c = paint(vec3(134.,69.,74.));
    if (id==0 || id==1) c = paint(vec3(113.,47.,64.));
    if (id==3 || id==4) c = paint(vec3(120.,54.,78.));
    if (id==5 || id==23) c = paint(vec3(90.,42.,70.));
    if (id==6) c = paint(vec3(135.,65.,75.));
    if (id==11 || id==14 || id==15 || id==24) c = paint(vec3(145.,73.,50.));
    if (id==13 || id==18) c = paint(vec3(171.,89.,82.));
    ALBEDO = light_edge(c,dawn,.021);
}
