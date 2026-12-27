#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 ground;

void main() {
    vec4 world = push.modelMatrix*vec4(inPosition,1.);
    ground = world.xz;
    gl_Position = camera.ViewProj*world;
}
