#version 450
layout(location = 0) in vec3 inPosition; // @vertex Position required
layout(location = 2) in vec4 inColor; // @vertex Color required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location = 3) in vec4 floorHeight; // @vertex TexCoord0 required
layout(location = 0) out vec4 tint;
layout(location = 1) out vec3 surface;
void main(){
    vec3 world=(push.modelMatrix*vec4(inPosition,1.)).xyz;
    surface=world-push.modelMatrix[3].xyz;
    tint=inColor;
    float height=world.y-floorHeight.x;
    world.z+=height*.33;
    world.y=floorHeight.x+.034+.039*height-.006*surface.z;
    gl_Position=camera.ViewProj*vec4(world,1.);
}
