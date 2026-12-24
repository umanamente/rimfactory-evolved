layout(set=2,binding=0) uniform MaterialUniforms
{
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    vec4 _Region;     // @default = vec4(0.0,0.0,1.0,1.0)
    vec4 _Tint;       // @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _Surface;    // @default = vec4(0.0,0.0,0.0,0.0)
} data;
