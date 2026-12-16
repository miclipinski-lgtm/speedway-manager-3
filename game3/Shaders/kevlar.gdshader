shader_type spatial;
render_mode cull_disabled;
uniform vec4 primary : source_color=vec4(.27,.12,.52,1);
uniform vec4 secondary : source_color=vec4(.9,.73,.2,1);
uniform bool has_back_print=false;
uniform sampler2D back_print : source_color, filter_linear;
float band(float v,float halfwidth,float aa) { return 1.0-smoothstep(halfwidth,halfwidth+aa,abs(v)); }
void vertex(){
    float waist=1.-smoothstep(.0,.21,abs(UV.y-.30));
    float phase=UV.y*125.+sin(UV.x*15.)*2.7;
    VERTEX+=NORMAL*.0033*waist*sin(phase);
    NORMAL=normalize(NORMAL-vec3(0.,.17*waist*cos(phase),0.));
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
void fragment(){
    float u=UV.x, v=UV.y;
    float aa=max(.002,fwidth(v)*1.2);
    float side=abs(cos(u*6.283185));
    vec3 graphite=vec3(.021,.026,.036);
    vec3 cloth=mix(primary.rgb*.85,graphite,smoothstep(.62,.96,side)*.83);
    float yoke=.82+.095*side;
    cloth=mix(cloth,secondary.rgb,smoothstep(yoke-aa,yoke+aa,v)*.92);
    cloth=mix(cloth,vec3(.84,.86,.81),band(v-yoke+.035,.006,aa)*.90);
    cloth=mix(cloth,secondary.rgb,band(v-.17-side*.16,.022,aa)*.88);
    cloth=mix(cloth,graphite,1.-smoothstep(.15,.23,v));
    cloth=mix(cloth,vec3(.86),band(v-.235-.18*side,.012,aa));
    cloth=mix(cloth,graphite,band(v-.17,.048,aa));
    float seams=band(side-.73,.014,max(fwidth(side),.006));
    cloth=mix(cloth,graphite,seams*.72);
    float detail=1.0-smoothstep(.0007,.006,max(length(dFdx(UV)),length(dFdy(UV))));
    float weave=sin(u*640.0+v*310.0)*sin(v*800.0)*detail;
    float folds=sin(v*103.0+sin(u*9.0)*1.3)*(1.0-smoothstep(.09,.31,abs(v-.17)))*.025;
    ALBEDO=cloth*(.97+.035*weave+folds);
    vec2 lettering=vec2((.423-u)/.346,(.96-v)/.71);
    if(has_back_print && all(greaterThanEqual(lettering,vec2(0))) && all(lessThanEqual(lettering,vec2(1)))){
        vec4 ink=texture(back_print,lettering);
        ALBEDO=mix(ALBEDO,ink.rgb,ink.a);
    }
    ROUGHNESS=.54+weave*.055+seams*.08;
    SPECULAR=.27;
    NORMAL_MAP=vec3(.5+.027*weave,.5+folds,1);
    if(mud_load>.001){
        float m=sqrt(mud_load);
        vec2 st=UV*vec2(47.,39.);
        float coat=max(spat(st,m),spat(st*3.1,m*.93))+.15*m;
        ALBEDO=mix(ALBEDO,vec3(.085,.051,.029)*(.61+grit(floor(st*5.))),min(.95,coat));
        ROUGHNESS=mix(ROUGHNESS,.40,min(1.,coat));
    }
}
