#version 450
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Cycle; // @default = vec4(0.0,0.0,0.0,0.0)
} data;

void main(){
    // Same pulse length, spacing and rounded ends as the milking hose.
    // Stop after two pulses, once the trailing edge has cleared the nozzle.
    float side = 2. * vUv.y - 1.;
    float x = data._Cycle.x * (1. + .36 + .672) - vUv.x - .18;
    float d = min(abs(x), abs(x - .672)) - .18 + .04 * side * side;
    float feather = clamp(fwidth(x) * .65, .006, .06);
    float aa = clamp(fwidth(side) * .5, .02, .15);
    float alpha = (1. - smoothstep(-feather, feather, d)) *
                  (1. - smoothstep(.62 - aa, .62 + aa, abs(side)));
    float glint = exp(-130. * (side + .4) * (side + .4));
    outColor = vec4(vec3(.965, .749, .384) + vec3(.025, .10, .18) * glint, alpha);
}
