#version 450
#include "RFE_Chute.glsl"
#include "RFE_ChuteMotion.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 uv;
layout(location=1) flat out int part;

void main() {
    vec4 stroke = u._ChuteStroke;
    float age = stroke.z > 0. ? (u._RFETransitTick.y-stroke.w)*10000.+
                                (u._RFETransitTick.x-stroke.x) : 16.;
    float angle = stroke.y*1.570796327;
    vec2 outDir = vec2(sin(angle),cos(angle));
    vec2 p = inPosition.xz;
    part = int(inPosition.y);
    uv = vec2(.5+p.x,.5-p.y);
    if (part==1) {
        // The strut extends between the stationary chassis and the moving tray.
        vec2 pin = abs(outDir.x)>.5 ? vec2(-.31*outDir.x,-.23) : vec2(-.29,-.26*outDir.y);
        vec2 tip = tiltPan(pin,outDir,age);
        vec2 along = tip-pin;
        vec2 across = vec2(along.y,-along.x)/max(.001,length(along));
        p = mix(pin,tip,p.y+.5)+across*p.x*.115;
    } else if (part==3) {
        // The next waiting stack becomes visible as the empty tray returns.
        float a = 1.570796327*u._ChuteShape.z;
        p = mat2(cos(a),-sin(a),sin(a),cos(a))*(p*u._ChuteShape.xy);
        p += tiltPan(vec2(0.,.045),outDir,age);
        if (age<10. || u._ChuteShape.w<.5) p = vec2(0.);
    } else {
        float col = part==0 ? 0. : part==2 ? 1. : part==4 ? 2. : 3.;
        uv = (vec2(col,stroke.y)+uv)*.25;
        if (part==2 || part==4) p = tiltPan(p,outDir,age);
    }
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(p.x,float(part)*.001,p.y,1.);
}
