#version 450
layout(location = 0) in vec3 inPosition; // @vertex Position required
layout(location = 3) in vec4 inUv; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location = 0) out vec2 place;
void main(){
    place=inUv.xy;
    gl_Position=camera.ViewProj*(push.modelMatrix*vec4(inPosition,1.));
}
