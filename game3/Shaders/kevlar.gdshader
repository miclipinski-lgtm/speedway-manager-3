shader_type spatial;
render_mode cull_disabled;
uniform vec4 primary : source_color=vec4(.27,.12,.52,1);
uniform vec4 secondary : source_color=vec4(.9,.73,.2,1);
uniform bool has_back_print=false;
uniform sampler2D back_print : source_color, filter_linear;
float band(float v,float halfwidth,float aa) { return 1.0-smoothstep(halfwidth,halfwidth+aa,abs(v)); }
void fragment(){
    float u=UV.x, v=UV.y;
    float aa=max(.002,fwidth(v)*1.2);
    float side=abs(cos(u*6.283185));
    vec3 graphite=vec3(.021,.026,.036);
    vec3 cloth=mix(primary.rgb*.85,graphite,smoothstep(.62,.96,side)*.83);
    float yoke=.70+.13*side;
    cloth=mix(cloth,secondary.rgb,smoothstep(yoke-aa,yoke+aa,v)*.92);
    cloth=mix(cloth,vec3(.84,.86,.81),band(v-yoke+.035,.006,aa)*.90);
    cloth=mix(cloth,secondary.rgb,band(v-.17-side*.16,.022,aa)*.88);
    float seams=band(side-.73,.014,max(fwidth(side),.006));
    cloth=mix(cloth,graphite,seams*.72);
    float detail=1.0-smoothstep(.0007,.006,max(length(dFdx(UV)),length(dFdy(UV))));
    float weave=sin(u*640.0+v*310.0)*sin(v*800.0)*detail;
    float folds=sin(v*103.0+sin(u*9.0)*1.3)*(1.0-smoothstep(.09,.31,abs(v-.17)))*.025;
    ALBEDO=cloth*(.97+.035*weave+folds);
    vec2 lettering=vec2((.40-u)/.30,(.90-v)/.66);
    if(has_back_print && all(greaterThanEqual(lettering,vec2(0))) && all(lessThanEqual(lettering,vec2(1)))){
        vec4 ink=texture(back_print,lettering);
        ALBEDO=mix(ALBEDO,ink.rgb,ink.a);
    }
    ROUGHNESS=.74+weave*.055+seams*.08;
    SPECULAR=.27;
    NORMAL_MAP=vec3(.5+.027*weave,.5+folds,1);
}
