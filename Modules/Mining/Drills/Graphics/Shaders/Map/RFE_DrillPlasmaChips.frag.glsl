#version 450
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(set=2, binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;

layout(location=0) in vec2 v;
layout(location=1) in vec4 state;
layout(location=0) out vec4 outColor;
void main(){
    if(u._GameTime<0.)discard;
    float opacity=state.x;
    vec3 color;
    if(state.y>.5){
        vec2 p=v+vec2(state.w-.5)*.19;
        float edge=max(max(dot(p,vec2(-.88,.47)),dot(p,vec2(.22,.96))+.14),max(dot(p,vec2(.86,.28)),max(dot(p,vec2(-.59,-.85))-.04,dot(p,vec2(.66,-.8))+.1)));
        float aa=clamp(fwidth(edge)*.53,.02,.28);
        float side=p.y<-.13-.35*p.x?1.4:(p.x>.17?.6:.96);
        vec3 stone=vec3(.36,.38,.43)*side;
        float hot=(1.-state.z)*smoothstep(.075,.49,edge);
        color=mix(stone,vec3(.27,1.,.99),hot);
        color=mix(color,vec3(.055,.05,.08),smoothstep(.53-aa*.7,.6+aa*.4,edge));
        opacity*=1.-smoothstep(.72-aa,.72+aa,edge);
    }else{
        float d=dot(v,v);
        color=mix(vec3(.99,1.,1.),vec3(.04,.87,1.),smoothstep(.01,.39,d));
        opacity*=1.-smoothstep(.035,.75,d);
    }
    if(opacity<.01)discard;
    outColor=vec4(color,opacity);
}
