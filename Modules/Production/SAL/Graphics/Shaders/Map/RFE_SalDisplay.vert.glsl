#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=2) in vec4 inColor; // @vertex Color required
layout(location=3) in vec4 inUv0; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    float _GameTime;
} clockData;

layout(location=0) out vec2 local;
layout(location=1) out vec2 upright;
layout(location=2) flat out vec3 status;

void main() {
    gl_Position = camera.ViewProj * push.modelMatrix * vec4(inPosition,1.);
    float symbol = round(inColor.r*255.);
    int side = int(round(inColor.g*255.));
    bool paused = inColor.b > .5;
    bool meter = symbol < 10. || symbol == 17. || paused;
    // During a repair the mesh holds the frozen elapsed ticks instead of the start tick.
    float elapsed = paused ? inUv0.z : clockData._GameTime*60. - inUv0.z;
    float filled = clamp(elapsed*abs(inUv0.y)/abs(inUv0.x),0.,1.);
    status = vec3(symbol, meter ? filled : -1., (side == 1 || side == 2) ? -1. : 1.);

    // Glass follows the chassis. Counter-rotate the pictogram about its own centre.
    local = sign(inUv0.xy)*vec2(90.,-59.);
    vec2 p = local + vec2(0.,meter ? 14. : 0.);
    if (side == 1) p = vec2(-p.y,p.x);
    if (side == 2) p = -p;
    if (side == 3) p = vec2(p.y,-p.x);
    upright = p / (meter ? 74. : 88.);
}
