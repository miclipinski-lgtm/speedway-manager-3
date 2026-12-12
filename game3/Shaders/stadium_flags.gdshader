shader_type spatial;
render_mode cull_disabled;
uniform vec3 base : source_color;
uniform vec3 stripe : source_color;
uniform float phase;
void vertex() {
    float wave = TIME*3.1+phase-UV.x*6.8+UV.y*.42;
    VERTEX.z += UV.x*(.34*sin(wave)+.08*sin(wave*2.7));
    VERTEX.y += UV.x*(.09*cos(wave*1.4)-.19);
    VERTEX.x -= UV.x*.12*(1.0-cos(wave));
}
void fragment() {
    ALBEDO=mix(base,stripe,step(.31,UV.y)*step(UV.y,.65));
    ROUGHNESS=.89;
}