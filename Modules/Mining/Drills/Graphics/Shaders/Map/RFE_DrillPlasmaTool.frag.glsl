#version 450
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(set=2, binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;

layout(location=0) in vec2 p;
layout(location=1) in vec4 guide;
layout(location=2) in vec4 pulse;
layout(location=0) out vec4 outColor;
float glow(vec2 d,vec2 radii){
    vec2 s=d/radii;
    return exp2(-dot(s,s)*1.85);
}
void main(){
    float power=guide.x;
    float y=p.y/244.;
    float spread=fwidth(p.x);
    // Front edge of the rock lip, including the offset of the emitter.
    float lip=254.-.00128*p.x*p.x-.008*p.x;
    if(u._GameTime<0. || p.y>lip)discard;
    float pump=guide.y;
    float envelope=clamp(4.*y*(1.-y),0.,1.);
    float twist=sin(9.4*y-guide.z);
    float wave=sin(21.*y-guide.w);
    float axis=pulse.x*y+envelope*(2.3*twist+.82*wave);
    float x=p.x-axis;
    float path=smoothstep(-5.,4.,p.y)*(1.-smoothstep(240.,252.,p.y));
    float width=(4.+3.15*pump)*(.45+.55*power)*(1.+.13*wave);
    float ray=1.-smoothstep(max(0.,width-spread*.65),width+spread*.72,abs(x));
    float flare=exp2(-abs(x)/16.);
    float wire=abs(x-envelope*(21.*twist+4.8*wave));
    float thread=(1.-smoothstep(.5,2.9+spread*.47,wire))*envelope;
    float knot=glow(vec2(x,p.y-244.*pulse.y),vec2(13.,33.));
    float end=smoothstep(.4,.92,power);
    vec2 ground=vec2(p.x-pulse.x,p.y-244.);
    float tip=glow(p,vec2(40.,25.));
    float salt=glow(ground,vec2(63.,26.));
    float pool=glow(ground,vec2(158.,95.));
    float contact=glow(ground,vec2(24.+15.*pulse.w,13.+10.*pump));
    float haze=.68*tip+end*(.66*pool+.7*salt)+path*(.25*glow(vec2(x,0.),vec2(73.,1.))+.84*flare+.27*thread+.39*knot);
    float fire=path*ray+glow(p,vec2(18.,11.))+.90*contact*end;
    float fade=(1.-smoothstep(lip-6.,lip,p.y))*(1.-smoothstep(196.,221.,abs(p.x)))*smoothstep(-46.,-32.,p.y);
    float weight=clamp((.72+.29*pump)*haze+fire,0.,1.)*fade*power;
    if(weight<.006)discard;
    vec3 edge=mix(vec3(.004,.53,.73),vec3(.035,.98,1.),smoothstep(.16,1.,haze+.36*thread));
    outColor=vec4(mix(edge,vec3(.97,1.,1.),clamp(fire+.26*knot*path+.16*thread,0.,1.)),weight);
}
