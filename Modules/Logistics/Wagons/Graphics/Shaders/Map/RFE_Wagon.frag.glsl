#version 450
layout(location = 0) in vec4 tint;
layout(location = 1) in vec3 surface;
layout(location = 0) out vec4 outColor;
void main(){
    vec3 n=normalize(cross(dFdx(surface),dFdy(surface)));
    if(dot(n,vec3(0.,1.,-.33))<0.)n=-n;
    float light=max(0.,dot(n,normalize(vec3(-.53,1.,.56))));
    float value=.62+.22*max(0.,n.y)+.24*light;
    float edge=smoothstep(.16,.49,n.y)*(1.-smoothstep(.78,1.,n.y));
    vec3 color=tint.rgb*mix(value,1.22,tint.a)+.115*edge*light;
    outColor=vec4(color,1.);
}
