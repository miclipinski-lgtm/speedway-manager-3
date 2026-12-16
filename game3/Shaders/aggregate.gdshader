shader_type spatial;
render_mode cull_disabled;
uniform sampler2D aggregate_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D aggregate_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D aggregate_roughness : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D live_soil : filter_linear, repeat_disable;
uniform bool live_enabled = false;
uniform float circuit_length = 360.0;
varying vec2 ground;
uniform sampler2D tyre_passes : filter_linear, repeat_enable;
varying vec2 trail;
void vertex() {
    ground=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;
    trail=vec2(UV.x/circuit_length,clamp(UV2.y,.005,.995));
    float bed=textureLod(tyre_passes,trail,0.).r;
    float lip=textureLod(tyre_passes,trail+vec2(0.,-.011),0.).r;
    VERTEX.y+=.006*lip-.014*bed;
}
float hash21(vec2 p) { return fract(sin(dot(p,vec2(41.3,127.1)))*43758.5453); }
float noise2(vec2 p) {
    vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f);
    return mix(mix(hash21(i),hash21(i+vec2(1,0)),f.x),mix(hash21(i+vec2(0,1)),hash21(i+vec2(1)),f.x),f.y);
}
void fragment() {
    vec4 soil=COLOR;
    if(live_enabled) {
        vec2 dims=vec2(textureSize(live_soil,0));
        vec2 sample_at=vec2((fract(UV.x/circuit_length)*(dims.x-1.0)+.5)/dims.x,
                            (clamp(UV2.y,0.0,1.0)*(dims.y-1.0)+.5)/dims.y);
        soil=texture(live_soil,sample_at);
    }
    vec2 rot=vec2(.798*ground.x+.603*ground.y,-.603*ground.x+.798*ground.y);
    float wave=noise2(rot*.103)-.5;
    float mottling=noise2(ground*.63+wave*1.6)-.5;
    float fleck=noise2(rot*3.7)-.5;
    float wet=smoothstep(.22,.68,soil.r+.16*wave+.105*mottling+.042*fleck);
    float loose=smoothstep(.065,.43,soil.g+.10*mottling+.048*fleck);
    float hard=smoothstep(.46,.93,soil.b);
    float outer=smoothstep(.69,.96,UV2.y+.055*wave);
    float a=6.283185*UV.x/circuit_length;
    float lane=UV2.y+.044*sin(a*4.)+.022*wave;
    float line=exp(-pow(abs(lane-.26)*5.5,2.))+.55*exp(-pow(abs(lane-.59)*7.,2.));
    float swath=UV.y+.25*sin(4.*a+UV.y*.18)+.1*sin(11.*a-UV.y*.3)+.09*wave+.092*mottling;
    float fade=1.-smoothstep(.012,.10,fwidth(swath));
    float furrows=sin(swath*28.+sin(swath*7.7+wave*3.)+mottling*.43);
    float cuts=pow(max(0.,furrows),4.)*fade*smoothstep(-.32,.42,mottling+wave);
    float scoring=sin(swath*109.+fleck*.55+wave*2.)*fade*fade;
    float track=texture(tyre_passes,trail).r;
    float rut=track*(1.-smoothstep(.003,.035,fwidth(trail.y)));
    float lip=texture(tyre_passes,trail-vec2(0.,.010)).r*(1.-rut)*fade;
    float polish=clamp(.24*hard+.36*line+.54*rut+.19*mottling+.08*wave,0.,1.);
    vec2 uv=ground*.86;
    vec3 scan=texture(aggregate_albedo,uv).rgb;
    float detail=dot(scan,vec3(.30,.59,.11));
    float stone=texture(aggregate_albedo,rot*.32).r;
    float streak=noise2(vec2(UV.x*.38,swath*6.5));
    float gravel=clamp(.49+detail*1.9+stone*.72,.52,1.87);
    vec3 clay=mix(vec3(.124,.077,.052),vec3(.236,.157,.102),clamp(.25+.52*loose+.31*outer+.25*wave+.23*mottling,0.,1.));
    clay=mix(clay,vec3(.056,.042,.034),clamp(.50*polish+.39*wet+.19*rut,0.,1.));
    ALBEDO=clay*gravel*(.918+.164*streak+.26*mottling+.12*fleck-.13*cuts+.062*scoring+.17*lip-.19*rut);
    ROUGHNESS=clamp(.68+.24*texture(aggregate_roughness,uv).r-wet*(.23+.46*polish)+.09*loose+.15*fleck,.21,.99);
    SPECULAR=.24+.23*wet;
    vec3 grain=texture(aggregate_normal,uv).rgb;
    float slope=(texture(tyre_passes,trail+vec2(0.,.003)).r-texture(tyre_passes,trail-vec2(0.,.003)).r);
    grain.y+=fade*(.135*slope+.019*cos(swath*28.+sin(swath*7.7+wave*3.))+.024*scoring);
    NORMAL_MAP=grain;
    NORMAL_MAP_DEPTH=(.84+.55*loose)*(1.-.41*polish);
    AO=clamp(.91+.14*fleck-.14*cuts-.11*rut,.55,1.);
}
