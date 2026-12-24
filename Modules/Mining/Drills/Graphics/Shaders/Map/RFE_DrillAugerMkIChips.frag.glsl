#version 450
layout(std430, set = 2, binding = 2) readonly buffer _DrillData
{
    vec4 data[];
};
layout(set = 2, binding = 0) uniform MaterialUniforms
{
    float _GameTime;
} u;
layout(location = 0) in vec2 v;
layout(location = 1) in vec4 params;
layout(location = 2) in vec2 uv;
layout(location = 0) out vec4 outColor;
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
 float alpha=params.x;
 vec3 rgb;
 if(params.y<.5){
   if(uv.y>rockEdge(uv.x))discard;
   float d=length(v)+.055*sin(v.x*9.+params.z)*cos(v.y*8.);
   rgb=vec3(.84,.738,.606);alpha*=1.-smoothstep(.17,.95,d);
 }else if(params.y<1.5){
   rgb=vec3(.022,.016,.021);alpha*=1.-smoothstep(.38,.97,length(v));
 }else{
   vec2 p=v+vec2(params.w-.5)*.11;
   float d=max(max(dot(p,vec2(.88,.47)),dot(p,vec2(-.14,1.))+.03),
          max(dot(p,vec2(-.94,.21)),max(dot(p,vec2(-.52,-.82))-.06,dot(p,vec2(.56,-.77))+.04)));
   float a=clamp(fwidth(d)*.51,.012,.28);
   float facet=p.y<-.17-.36*p.x?1.46:p.x>p.y*.35+.16?.61:1.02;
   vec3 mineral=vec3(.59,.515,.455)*(facet+.26*params.w+.14*cos(params.z))+.055;
   rgb=mix(mineral,vec3(.059,.050,.071),smoothstep(.48-a*.6,.58+a*.5,d));
   alpha*=1.-smoothstep(.72-a,.72+a,d);
 }
 if(alpha<.001)discard;
 outColor=vec4(rgb,alpha);
}
