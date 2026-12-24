layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;

layout(set=2,binding=0) uniform MaterialUniforms
{
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    vec4 _Exit;       // @default = vec4(0.0,0.0,0.0,1.0)
    float _Progress;  // @default = 0.0
    float _Backdrop;  // @default = 0.0
    float _Beam;      // @default = 1.0
    float _Numbers;   // @default = 1.0
    float _Tall;      // @default = 0.0
    float _Aspect;    // @default = 1.0
    float _Departed;  // @default = 0.0
    float _Compact;  // @default = 0.0
} screen;
layout(set=2,binding=1) uniform sampler2D _MainTex;

// Explicit gradients keep the same mip at the edge of the moving reveal.
vec2 dx, dy;
vec4 sampleIcon(vec2 at)
{
    vec4 c=textureGrad(_MainTex, clamp(at,0.0,1.0), dx, dy);
    c.a*=float(all(greaterThanEqual(at,vec2(0))) && all(lessThanEqual(at,vec2(1))));
    return c;
}

vec4 signalAt(vec2 at)
{
    vec4 c=sampleIcon(at);
    // Reject hidden RGB in transparent texels. Alpha carries the outside silhouette.
    return vec4(c.rgb*c.a,c.a*0.84);
}
float peak(vec4 c) { return max(max(c.r,c.g),max(c.b,c.a)); }
