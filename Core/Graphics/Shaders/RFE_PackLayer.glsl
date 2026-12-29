layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _MainTex_ST;  // @default = vec4(0.0,0.0,1.0,1.0)
    vec4 _Frame;       // @default = vec4(1.0,1.0,0.0,0.0)
    vec4 _Job;         // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Area;        // @default = vec4(0.0,0.0,100.0,100.0)
    vec4 _AreaLive;    // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _AreaOf;      // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Visible;     // @default = vec4(0.0,0.0,100.0,100.0)
    vec4 _VisibleLive; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _VisibleOf;   // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Look;        // @default = vec4(0.0,100.0,100.0,0.0)
    vec4 _LookLive;    // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _LookOf;      // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Tint;        // @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _Words;       // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Strip;       // @default = vec4(1.0,1.0,0.0,0.0)
    vec4 _Number0;     // @default = vec4(0.0,0.0,0.0,-1.0)
    vec4 _Number1;     // @default = vec4(0.0,0.0,0.0,-1.0)
    vec4 _Fit;         // @default = vec4(1.0,0.0,0.0,0.0)
    float _GameTime;
} u;

float numberWidth(float whole, float decimals) {
    return decimals < 0. ? 0. : whole*u._Words.w + (decimals > 0. ? u._Strip.z+u._Words.w : 0.);
}
