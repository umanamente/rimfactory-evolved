#version 450
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _MainTex_ST; // @default = vec4(0.0, 0.0, 1.0, 1.0)
    float _GameTime;
} lights;

// Mirror a traveling highlight over the two rails, in the artwork's design units.
void main() {
    vec2 p=vec2(abs(vUv.x-.5)*278.,(.5-vUv.y)*139.);
    vec2 delta=p-vec2(119.,21.-30.*cos(3.01593*lights._GameTime));
    float shine=exp(-dot(delta,delta)/113.);
    outColor=vec4(mix(vec3(.26,.97,.93),vec3(.91,1.,1.),shine),shine*.86);
}
