#version 450
layout(location=0) in vec2 uv;
layout(location=1) in float density;
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(location=0) out vec4 outColor;

void main(){
    // Feather the silhouette more at the top than at the foot of the sculpture.
    float d=.014-.011*uv.y;
    vec2 x=vec2(d,0.),y=vec2(0.,d);
    float cover=texture(_MainTex,uv).a*4.;
    cover+=2.*(texture(_MainTex,uv+x).a+texture(_MainTex,uv-x).a+
               texture(_MainTex,uv+y).a+texture(_MainTex,uv-y).a);
    cover+=texture(_MainTex,uv+x+y).a+texture(_MainTex,uv-x-y).a+
           texture(_MainTex,uv+x-y).a+texture(_MainTex,uv-x+y).a;
    float shade=density*(cover/16.);
    // Empty parts of the artwork must leave the shared shadow stencil untouched.
    if(shade<.002)discard;
    outColor=vec4(vec3(1.-shade),1.);
}
