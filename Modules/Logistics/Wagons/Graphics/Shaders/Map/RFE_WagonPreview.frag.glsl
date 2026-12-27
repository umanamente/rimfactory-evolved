#version 450
layout(location = 0) in vec4 tint;
layout(location = 1) in vec3 surface;
layout(location = 0) out vec4 outColor;
// The direction to the camera of the wagon window. See WagonTurntable.cs.
const vec3 eye=vec3(0.,.6594,-.7518);
void main(){
    vec3 n=normalize(cross(dFdx(surface),dFdy(surface)));
    if(dot(n,eye)<0.)n=-n;
    float key=max(0.,dot(n,normalize(vec3(-.6,1.,-.35))));
    float rim=pow(1.-max(0.,dot(n,eye)),3.)*max(0.,n.x*.6+n.z*.8);
    vec3 color=tint.rgb*mix(.5+.17*n.y+.5*key,1.25,tint.a)+vec3(.25,.75,.72)*rim*.35+.05*smoothstep(.85,1.,key);
    outColor=vec4(color,1.);
}
