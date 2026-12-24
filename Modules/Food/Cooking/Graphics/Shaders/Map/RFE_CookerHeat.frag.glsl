#version 450
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    vec4 _Region; // @default = vec4(0.0,0.0,1254.0,1254.0)
    float _Model; // @default = 0.0
    float _Elapsed; // @default = 0.0
    float _Duration; // @default = 0.0
} fx;
layout(set=2,binding=1) uniform sampler2D _MainTex;
float band(float x){return exp(-x*x);}
float roundRect(vec2 p,vec2 halfSize,float r){
    vec2 q=abs(p)-halfSize+r;
    return min(max(q.x,q.y),0.)+length(max(q,vec2(0)))-r;
}
vec4 gas(vec2 p,vec3 original,float t){
    float on=smoothstep(.28,.54,t)*(1.-smoothstep(fx._Duration-.10,fx._Duration+.18,t));
    // The visible arc follows the burner under the original, stationary pot.
    vec2 v=(p-vec2(1019.,322.))*vec2(.86,1.08);
    float a=atan(v.y,v.x), d=length(v)-119.;
    float arc=smoothstep(.08,.39,a)*(1.-smoothstep(2.75,3.09,a));
    float jet=pow(max(0.,cos(31.*a)),3.);
    float noise=sin(14.*a+t*13.)*.42+sin(26.*a-t*9.)*.26+sin(t*6.)*.32;
    float width=5.8+jet*(7.4+noise*4.);
    float halo=band(d/29.)*(.84+.11*noise);
    float flame=band((d+2.-jet*3.)/width);
    float core=band((d+3.)/3.25);
    float outside=1.-smoothstep(.15,.67,original.r-original.b);
    float brightness=on*arc;
    vec3 blue=vec3(.06,.31,1.)*halo+.76*vec3(.06,.66,1.)*flame+vec3(.54,.98,1.)*core;
    float alpha=brightness*max(halo,flame);
    vec3 lit=mix(original,blue,clamp(halo+flame,0.,1.))*outside+original*(1.-outside);
    lit+=vec3(.14,.42,1.)*band(d/32.)*(.23+.05*noise);
    return vec4(lit,alpha);
}
vec4 oven(vec2 p,vec3 original,float t){
    vec2 v=p-vec2(627.,1067.);
    float d=roundRect(v,vec2(517.,105.),24.);
    float window=1.-smoothstep(-3.,4.,d);
    float heat=smoothstep(.30,1.52,t)*(1.-smoothstep(fx._Duration-.14,fx._Duration+1.00,t));
    float thermal=.72+.11*sin(2.93*t)+.06*sin(t*4.78+.6);
    float temp=heat*thermal;
    float dist=abs(abs(p.y-1050.)-37.);
    float coil=band(dist/5.7);
    float bloom=band(dist/30.);
    float edge=band(max(d,0.)/36.);
    float warm=band(v.x/515.)*(.78+.22*band(v.y/97.));
    // Keep the wire shelves and edge of the stamped metal front visible through the light.
    vec3 tint=vec3(.94,.22,.017)+vec3(.11,.25,.025)*warm;
    vec3 surface=mix(original,tint,.52*window)+original*.22*window;
    vec3 light=vec3(.20,.25,.04)*bloom+vec3(.52,.54,.29)*coil;
    vec3 color=surface+light*window*(.7+.3*warm)+vec3(.22,.105,.02)*edge;
    float alpha=temp*(window*.55+.44*edge);
    return vec4(color,alpha);
}
void main(){
    float t=fx._Elapsed;
    vec2 p=fx._Region.xy+(vUv*fx._MainTex_ST.zw+fx._MainTex_ST.xy)*fx._Region.zw;
    vec3 metal=texture(_MainTex,p/1254.).rgb;
    outColor=fx._Model<1.5?gas(p,metal,t):oven(p,metal,t);
    if(outColor.a<.002) discard;
}
