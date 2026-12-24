#version 450
layout(std430,set=2,binding=2) readonly buffer _Transit { vec4 info[]; };
layout(set=2,binding=0) uniform MaterialUniforms { vec4 _RFETransitTick; } clockData;
#include "RFE_Transit.glsl"
#include "RFE_ChuteMotion.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=3) in vec4 inUv0; // @vertex TexCoord0 required
layout(location=0) out vec2 uv;
layout(location=1) flat out vec4 tint;

void main() {
    TransitInstance d = instanceData();
    int mode = int(d.origin.w);
    // A completed arm return must stay complete across clock wraps.
    float elapsed = (clockData._RFETransitTick.y-d.motion.w)*10000.+
                    (clockData._RFETransitTick.x-d.motion.x);
    bool belt = mode==1 || mode==2 || mode==3 || mode==7 || mode==8;
    float t = belt ? cargoTravel(d.motion,d.glide,elapsed) :
        clamp(d.motion.y+d.motion.z*max(0.,elapsed),0.,1.);
    vec2 point = d.origin.xy;
    vec2 dimensions = d.shape.xy;
    float angle = d.shape.z;
    vec2 tex = inUv0.xy;
    if (mode == 15) { // taken from a belt by a machine
        point += d.path.xy*t;
        dimensions *= 1.-smoothstep(.2,1.,t);
    } else if (mode == 3) { // table disc
        angle += d.path.x+d.path.y*smoothstep(0.,.32,t);
    } else if ((mode >= 4 && mode <= 6) || mode >= 9) {
        // Both fingers, the links and the transported item use the same clock.
        bool carrying = d.shape.w > .5;
        bool elbow = d.path.z > .5;
        float f = carrying ? smoothstep(.16,.92,t) : smoothstep(0.,1.,t);
        float closeGrip = carrying ? smoothstep(.05,.16,t)*(1.-smoothstep(.92,1.,t)) : 0.;
        float arm = d.path.x+d.path.y*f;
        vec2 axis = vec2(sin(quarter*arm),cos(quarter*arm));
        vec2 right = vec2(axis.y,-axis.x);
        float radius = 1.-(abs(d.path.y)>1.5 ? .245 : .115)*sin(2.*quarter*f);
        float stroke = carrying ? smoothstep(0.,.08,t) : f;
        if (mode!=4) radius *= mix(elbow ? .79 : .8,1.,stroke);
        float extension = radius-(elbow ? 24. : 32.)/112.;
        vec2 wrist = extension*axis;
        if (mode==14) { // Platform and hub rotate about the cell centre.
            angle = arm;
        } else if (mode==4) {
            point += radius*axis;
            // Blend between the ground footprint and the carried footprint.
            float held = smoothstep(0.,.15,t)*(1.-smoothstep(.85,1.,t));
            dimensions *= mix(1.7,1.,held);
            if (d.path.w > .5) {
                // Emerge through the tray into the closing claw. The cargo
                // remains a single sprite for the entire transfer.
                float lift = smoothstep(0.,.33,t);
                point.y += .18*sin(2.*quarter*lift)-.12*(1.-lift);
                dimensions *= smoothstep(0.,.18,t);
            }
        } else if (mode==5) {
            point += .5*wrist;
            dimensions.y = extension;
            angle = arm;
        } else if (mode==6 || mode==12) {
            point += wrist;
            angle = arm;
        } else if (mode==13) {
            float side = d.shape.z;
            point += wrist + side*right*(elbow ? 0. : 14./112.);
            angle = arm+side*(elbow ? .32 : .235)*(1.-closeGrip);
        } else {
            const float link = 76./112.;
            float halfSpan = .5*extension;
            vec2 pin = .5*wrist+right*sqrt(max(0.,link*link-halfSpan*halfSpan));
            float bend = acos(clamp(halfSpan/link,0.,1.))/quarter;
            if (mode==9) {
                point += .5*pin;
                angle = arm+bend;
            } else if (mode==10) {
                point += .5*(pin+wrist);
                angle = arm-bend;
            } else {
                point += pin;
            }
        }
    } else if (mode != 0) {
        // A stack gets smaller while it falls from the belt into a crate.
        if (d.shape.w > 1.5) dimensions *= 1.-.45*smoothstep(.35,1.,t);
        point += cargoPosition(d.path,d.next.xy,d.glide.w,mode==2,t);
        float slot = t<.5 ? d.next.z : d.next.w;
        if (d.shape.w < 0.) {
            float code = -d.shape.w-1.;
            float age = floor(code*.25)+elapsed;
            if (age < 10.) {
                float a = mod(code,4.)*quarter;
                vec2 dir = vec2(sin(a),cos(a));
                vec2 start = d.origin.xy-dir+tiltPan(vec2(0.,.045),dir,age);
                float f = smoothstep(1.,10.,age);
                point = mix(start,point,f);
                angle += .14*dir.x*sin(2.*quarter*f);
            }
        }
        if (slot==3. || (mode==7 && t>.24)) dimensions = vec2(0.);
        if (slot==1. || slot==2.) {
            bool horizontal = (slot==1.) != (mod(angle,2.)==1.);
            vec2 mask = horizontal ? vec2(1.,.26) : vec2(.26,1.);
            dimensions *= mask;
            tex = .5+(tex-.5)*mask;
        }
    }
    float r = angle*quarter;
    float c = cos(r), s = sin(r);
    point += mat2(c,-s,s,c)*(inPosition.xz*dimensions);
    gl_Position = camera.ViewProj*vec4(point.x,d.origin.z,point.y,1.);
    uv = vec2(tex.x,1.-tex.y);
    tint = d.tint;
}
