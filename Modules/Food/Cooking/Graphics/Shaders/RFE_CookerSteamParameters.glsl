// Position pairs in source pixels. Plume = height, radius, drift and opacity.
// Flow = particle lifetime, puff frequency, time shift and the device seed.
layout(set=2,binding=0) uniform MaterialUniforms
{
    vec4 _Ports;    // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Plume;    // @default = vec4(350.0,108.0,50.0,0.32)
    vec4 _Flow;     // @default = vec4(1.1,0.6,0.0,0.0)
    float _Elapsed; // @default = 0.0
    float _Duration; // @default = 0.0
    float _Smoke; // @default = 0.0
} fx;
float elapsed(){return fx._Elapsed;}
