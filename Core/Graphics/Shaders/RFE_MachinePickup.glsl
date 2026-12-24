layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _RFETransitTick;
    vec4 _DropStart; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _DropSize;  // @default = vec4(1.0,1.0,0.0,0.0)
    vec4 _DropTint;  // @default = vec4(1.0,1.0,1.0,1.0)
} u;
