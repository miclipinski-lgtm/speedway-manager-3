shader_type spatial;
render_mode cull_disabled, unshaded, shadows_disabled;
void fragment() {
    vec2 p=vec2(33.0*UV.x+17.0*UV.y,33.0*UV.x-17.0*UV.y);
    vec2 w=max(fwidth(p),vec2(.001));
    vec2 line=1.0-smoothstep(vec2(.0),w*.56+vec2(.04),abs(fract(p)-.5));
    ALBEDO=vec3(.045,.054,.06);
    ALPHA=.37*max(line.x,line.y)*(1.0-smoothstep(.18,.92,max(w.x,w.y)));
}