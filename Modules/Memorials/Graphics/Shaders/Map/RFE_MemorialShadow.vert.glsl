#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=2) in vec4 inColor; // @vertex Color required
layout(location=3) in vec4 inUv0; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Color; // @color
} u;
layout(set=0,binding=1) uniform FragmentUniforms {
    vec4 SunDir;
    mat4 WorldToCamera;
    mat4 ViewProj;
} sky;
layout(location=0) out vec2 uv;
layout(location=1) out float density;

void main(){
    uv=inUv0.xy;
    // All eight sprites meet the ground near the bottom tenth of the image.
    // The vertex alpha scales their height in RimWorld's shadow coordinates.
    float height=(.90-uv.y)*inColor.a;
    vec4 pos=push.modelMatrix*vec4(inPosition,1.);
    pos.xyz+=height*sky.SunDir.xyz;
    gl_Position=camera.ViewProj*pos;
    density=(.135+.155*uv.y)*clamp(sky.SunDir.w,.8,1.);
}
