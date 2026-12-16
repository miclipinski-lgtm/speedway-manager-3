shader_type spatial;
render_mode cull_disabled;
uniform vec3 start;
uniform vec3 joint;
uniform vec3 end_point;
uniform bool leg;
uniform float side;
uniform vec4 base_tone : source_color;
uniform vec4 flash : source_color;
varying float ridge;
varying float facing;

void vertex() {
    float t=UV.y;
    vec3 incoming = joint-start;
    vec3 outgoing = end_point-joint;
    // Rounding only the crease keeps the two ends fixed on the grips and boots.
    float h = clamp((t-.38)/.24,0.,1.);
    float sweep = .24*h*h+max(0.,2.*t-1.24);
    vec3 centre = start+2.*t*incoming+(outgoing-incoming)*sweep;
    vec3 dir = normalize(mix(incoming,outgoing,h));
    vec3 radial = normalize(cross(dir,vec3(0.,0.,1.)));
    vec3 binormal = cross(radial,dir);
    vec3 outward = radial*NORMAL.x+binormal*NORMAL.z;
    facing=outward.x*side;
    float crease=exp(-pow(abs(t-.55)*7.,2.))+.55*exp(-pow(abs(t-.22)*10.,2.));
    float phase=t*105.+2.6*sin(UV.x*12.566+t*8.);
    ridge=crease*(sin(phase)+sin(phase*.56)*.58);
    VERTEX=centre+outward*(length(VERTEX.xz)+.0028*ridge);
    NORMAL=normalize(outward-dir*(.17*crease*cos(phase)));
}
float bar(float p,float w){
    return 1.-smoothstep(w,w+max(fwidth(p),.002),abs(p));
}
uniform float mud_load=0.;
float grit(vec2 p){
    vec3 k=fract(p.xyx*vec3(.1031,.103,.0973));
    k+=dot(k,k.yzx+33.33);
    return fract((k.x+k.y)*k.z);
}
float spat(vec2 p,float m){
    vec2 k=floor(p);
    vec2 r=fract(p)-.2-.60*vec2(grit(k),grit(k+17.));
    float size=clamp((grit(k+37.)+m*.61-1.)*1.15,0.,.39);
    return smoothstep(.0,.08,size)*(1.-smoothstep(size,size+.055,length(r*vec2(1.13,.91))));
}
void fragment() {
    float v=UV.y;
    float x=cos(UV.x*6.283185);
    vec3 carbon=vec3(.012,.017,.024);
    vec3 ivory=vec3(.84,.86,.81);
    float field=smoothstep(-.4,.15,facing);
    float stripe=v+.093*sin(UV.x*6.283185+.4)*side;
    vec3 fabric=mix(carbon,base_tone.rgb,.24+.76*field);
    fabric=mix(fabric,flash.rgb,bar(stripe-(leg?.27:.24),.060));
    fabric=mix(fabric,ivory,bar(stripe-.315,.009));
    fabric=mix(fabric,carbon,bar(v-.51,.072)*.93);
    fabric=mix(fabric,flash.rgb,bar(v-.447,.008));
    fabric=mix(fabric,ivory,bar(stripe-.65,.066)*field);
    fabric=mix(fabric,carbon,smoothstep(.71,.74,v));
    fabric=mix(fabric,flash.rgb,bar(stripe-.79,.017));
    fabric=mix(fabric,ivory,bar(stripe-.83,.007));
    float piping=bar(abs(x)-.69,.019);
    fabric=mix(fabric,carbon,piping*.61);
    float weave=sin(v*702.)*sin(UV.x*431.+v*166.)*(1.-smoothstep(.001,.008,fwidth(v)));
    ALBEDO=fabric*(.96+.08*ridge+.06*weave);
    ROUGHNESS=.53+.10*weave+.17*piping;
    SPECULAR=.34;
    if(mud_load>.001){
        float m=sqrt(mud_load);
        vec2 st=UV*vec2(47.,39.);
        float coat=max(spat(st,m),spat(st*3.1,m*.93))+.15*m;
        ALBEDO=mix(ALBEDO,vec3(.085,.051,.029)*(.61+grit(floor(st*5.))),min(.95,coat));
        ROUGHNESS=mix(ROUGHNESS,.40,min(1.,coat));
    }
}
