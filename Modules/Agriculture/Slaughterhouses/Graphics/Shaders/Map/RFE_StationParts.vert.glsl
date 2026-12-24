#version 450
#include "RFE_StationParts.glsl"
#include "RFE_Grip.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 uv;
layout(location=1) flat out int part;

float kick(float t) {
    return t <= 0. ? 0. : sin(42.*t)*exp(-5.7*t);
}

void main() {
    part = int(inPosition.y);
    vec2 corner = inPosition.xz;
    float side = sign(inPosition.y);
    float time = station._Pose.x;
    float p = station._Pose.y/120.;
    float unit = station._Pose.z;
    float effect = station._Pose.w;
    vec2 pos;
    float height = 0.;
    uv = vec2(.5+corner.x,.5-corner.y);
    bool finger = part == 6;
    if (abs(part) == 2 || finger) {
        // The jaws and the middle finger hang from the same wrist. Mirror only the left texture.
        vec2 socket, wrist;
        float size;
        gripAt(station._Target,time,socket,wrist,size);
        float grip = smoothstep(9.,12.,time)*(1.-smoothstep(26.,28.,time));
        if (finger) {
            // It swings away from the viewer, so only its visible length changes.
            pos = wrist+(vec2(0.,-48.)+corner*128.)*vec2(1.,mix(.72,1.,grip))*size;
        } else {
            float angle = -side*radians(23.)*(1.-grip);
            float c = cos(angle), s = sin(angle);
            pos = wrist+mat2(c,-s,s,c)*((vec2(side,-1.)*48.+corner*128.)*size);
            if (side < 0.) uv.x = 1.-uv.x;
        }
    } else {
        float opening = smoothstep(12.,20.,time)*(1.-smoothstep(30.,36.,time));
        if (effect >= 0.) {
            // Armored doors, four lock bars and a 40-frame window sheet.
            pos = corner*vec2(190.,162.)*unit;
            if (part != 0) {
                if (abs(part) == 1) {
                    float width = 95.*unit*cos(opening*1.52);
                    pos.x = side*(95.*unit-width*.5)+corner.x*width;
                    height = .012;
                } else if (part == 5) {
                    int frame = clamp(int(floor(station._Pose.y/3.)),0,39);
                    uv = (vec2(frame%8,frame/8)+uv)/vec2(8.,5.);
                    pos = corner*vec2(128.,80.)*unit;
                    height = .026;
                } else {
                    float travel = clamp(min(p,1.-p)*8.,0.,1.);
                    float w = (8.+23.*travel)*unit;
                    pos = vec2(side*(96.*unit-w*.5)+corner.x*w,
                               ((abs(part)==3 ? 39. : -39.)+corner.y*20.)*unit);
                    height = .024;
                }
                float t = p*2.-.35;
                float hit = effect==1. ? kick(t)+.7*kick(t-.19) :
                            effect==2. ? 0. : .5*(kick(t)+kick(t-.76));
                pos += hit*vec2(.022,.025);
            }
        } else {
            pos = corner*vec2(168.,128.)*unit;
            if (part != 0) {
                float width = 84.*unit*cos(opening*1.51);
                pos.x = side*(84.*unit-width*.5)+corner.x*width;
                height = .012;
                // Only the wooden panels shudder during processing.
                float t = p*3.14159265359;
                float pulse = sin(2.*t);
                pulse *= pulse;
                pos += pulse*pulse*vec2(.022,.012)*sin(vec2(32.,24.)*t);
            }
        }
    }
    if (abs(part) != 2 && !finger) height += station._DoorHeight;
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(pos.x,height,pos.y,1.);
}
