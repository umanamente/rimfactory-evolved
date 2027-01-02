#version 450
#include "RFE_Industry.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 sampleUv;
layout(location=1) out vec2 vUv;

// All atlases use top-down row order, including the padded tiles.
vec2 tile(int frame, int columns, int rows, vec2 pad) {
    vec2 index = vec2(frame%columns,frame/columns);
    return (index+pad+vUv*(1.-2.*pad))/vec2(columns,rows);
}

int breakerSpark(int tick, int id, int blade) {
    const int delay[16] = int[16](0,4,1,5,2,0,5,3,6,3,7,0,5,1,7,4);
    int period = blade == 0 ? 17 : 19;
    int slot = tick/period;
    int variant = (blade == 0 ? slot+id : 5*slot+3*id+1)&7;
    int age = tick%period-delay[blade*8+variant];
    return age >= 0 && age < 12 ? variant*12+age : -1;
}

void main() {
    vec2 pos = inPosition.xz;
    vUv = vec2(pos.x,-pos.y)+.5;
    vec4 state = data._Surface;
    int mode = int(state.w);
    sampleUv = data._Region.xy+vUv*data._Region.zw;
    if (mode == 2 || mode == 3) {
        int frame = int(state.x*96.);
        sampleUv = mode == 2 ? tile(frame,6,4,vec2(0.)) : tile(frame,8,12,vec2(0.));
    } else if (mode == 5) {
        sampleUv = tile(int(state.x*96.),12,8,vec2(6./216.,6./208.));
    } else if (mode == 6) {
        float a = state.x*1.570796327;
        pos = mat2(cos(a),-sin(a),sin(a),cos(a))*pos;
    } else if (mode == 10 || mode == 12) {
        int step = int(state.x);
        int frame = state.y > 0. ? 17+step : step < 15 ? (state.y < 0. ? step : 17+(15-step)*20/15) :
                    state.z == 0. || step%5 < 3 ? 15 : 16;
        // Mode 12 is the sheet of the vertical breaker.
        sampleUv = tile(frame,8,5,mode == 10 ? vec2(11./256.,11./152.) : vec2(11./152.,11./256.));
    } else if (mode == 11) {
        int frame = breakerSpark(int(state.x),int(state.y),int(state.z));
        if (frame < 0) {
            gl_Position = vec4(2.,2.,2.,1.);
            return;
        }
        sampleUv = tile(frame,12,8,vec2(8./128.,8./112.));
    }
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(pos.x,inPosition.y,pos.y,1.);
}
