#version 450
layout(location = 0) in vec3 inPosition; // @vertex Position required
layout(location = 2) in vec4 inColor; // @vertex Color required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location = 0) out vec4 tint;
layout(location = 1) out vec3 surface;
void main(){
    vec4 world=push.modelMatrix*vec4(inPosition,1.);
    surface=world.xyz;
    tint=inColor;
    gl_Position=camera.ViewProj*world;
}
