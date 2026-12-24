layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _PortTint; // @color @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _PortShape; // @default = vec4(0.0,0.0,0.5,1.0)
    vec4 _PortClip; // @default = vec4(0.0,1.0,0.0,0.0)
    vec4 _PortSprite; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
