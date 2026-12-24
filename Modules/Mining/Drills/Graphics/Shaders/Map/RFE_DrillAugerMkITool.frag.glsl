#version 450
layout(std430, set = 2, binding = 2) readonly buffer _DrillData
{
    vec4 data[];
};
layout(set = 2, binding = 0) uniform MaterialUniforms
{
    float _GameTime;
} u;
layout(location = 0) in vec2 uv;
layout(location = 1) in vec3 normalWorld;
layout(location = 2) in vec3 info;
layout(location = 3) in vec2 blade;
layout(location = 0) out vec4 outColor;
float fall(float x){return exp(-x*x);}
vec3 steel(float value){return vec3(.99,1.,1.05)*value;}
// Opaque near edge sampled from the rock profile in the original clean plate.
float rockEdge(float x){
  if(x<.387)return mix(.896,.887,smoothstep(.372,.387,x));
  if(x<.402)return mix(.887,.894,(x-.387)/.015);
  if(x<.419)return mix(.894,.920,(x-.402)/.017);
  if(x<.465)return mix(.920,.932,(x-.419)/.046);
  if(x<.515)return mix(.932,.935,(x-.465)/.050);
  if(x<.531)return mix(.935,.925,(x-.515)/.016);
  if(x<.586)return mix(.925,.906,(x-.531)/.055);
  if(x<.602)return .906;
  return .906-.53*(x-.602);
}

void main(){ if(u._GameTime<0.)discard;
    // Preserve the front rim and the stationary gearbox as occluders.
    float x=uv.x-.50;
    float gap=min(rockEdge(uv.x)-uv.y,uv.y-(.527-.011*min(1.,x*x/.0025)));
    if(gap<=0.)discard;
    int id=int(info.x+.5);
    bool flight=id==10;
    vec3 n=normalWorld;
    vec3 eye=vec3(0.,-sqrt(1.-.405*.405),.405);
    if(id==9){
        // The observed profile of a turned part determines its normal across the span.
        float z=normalWorld.z;
        float r=z<-.031?.046:z<-.012?.054:z<.315?.041:.044;
        r*=1.-smoothstep(.326,.379,z);
        if(abs(x)>=r)discard;
        float nx=x/r;
        float ny=-sqrt(max(0.,1.-nx*nx));
        n=vec3(nx,ny,0.);
        id=z<-.031?6:z<-.028?2:z<-.012?5:z<.315?0:z<.326?3:7;
        if(id==7)n=vec3(nx*.8,ny*.8,-.6);
    }else{
        n=normalize(n);
        if(id==10){
            if(x*x+blade.x*blade.x<.041*.041)discard;
            if(dot(eye,n)<0.){n=-n;id=4;}else{id=1;}
        }
    }
    vec3 key=normalize(vec3(-.63,-.68,1.));
    float nl=max(dot(n,key),0.);
    float facing=max(dot(eye,n),0.);
    float edge=1.-smoothstep(.026,.19,facing);
    vec3 halfVector=normalize(eye+key);
    float spec=pow(max(0.,dot(n,halfVector)),22.);
    float base=float[9](.43,.78,1.06,.46,.33,.27,.68,.62,.48)[id];
    float value=base*(.46+.57*nl)+.18*spec;
    if(id==0||id==3||id==5||id==6||id==7)
      value+=.115*fall((n.x+.38)/.16)+.052*fall((n.x-.7)/.12);
    if(id==1 || id==2) {
      value+=.16*fall((n.x+.208)/.12);
      value*=.68+.32*smoothstep(.04,.107,abs(x)+.027);
    }
    if(flight){
        value=max(value,id==4?.36:.62)+.26*smoothstep(.78,.91,blade.y);
    }else value=mix(value,.075,.74*edge);
    value*=.56+.44*smoothstep(.508,.550,uv.y);
    vec3 color=steel(value)*(1.-info.y*smoothstep(.684,.94,uv.y)*.60);
    float bounce=info.z*smoothstep(.691,.916,uv.y);
    color+=bounce*vec3(.53,.21,.044)*(.36+.64*max(-n.z,abs(n.x)));
    outColor=vec4(color,1.);

}
