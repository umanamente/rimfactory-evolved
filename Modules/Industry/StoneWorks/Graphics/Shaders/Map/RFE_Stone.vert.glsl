#version 450
#include "RFE_Stone.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 uv;
layout(location=1) flat out int part;

// Each new cut starts on impact. Previously separated pieces stay apart.
float age(int cut, float phase) {
    return cut <= stroke._Cut.y ? 1. : cut > stroke._Cut.z ? -1. : phase-.4;
}

void main() {
    int id = int(inPosition.y);
    vec2 corner = vec2(inPosition.x,-inPosition.z);
    float phase = stroke._Cut.x;
    bool activeCut = phase >= 0.;
    phase = max(0.,phase);
    int stage = int(phase >= .4 ? stroke._Cut.z : stroke._Cut.y);
    float trim = age(1,phase), face = age(2,phase);
    float spread = 9.*smoothstep(0.,.145,age(3,phase));
    float shift = 2.*(smoothstep(.335,.4,phase)-smoothstep(.4,.477,phase));
    float angle = 0.;
    float layer = 1.;
    bool show = activeCut;
    vec4 box = vec4(0.);
    vec4 crop = vec4(0.,0.,1.,1.);
    part = id;
    if (id < 4) {
        // Up to four pieces are visible on the bed.
        part = stage;
        if (stage == 0) box = vec4(46.,81.-150.*(1.-smoothstep(0.,.147,phase)),208.,106.);
        if (stage == 1) box = vec4(77.,81.,146.,106.);
        if (stage == 2) box = vec4(77.,103.,146.,74.);
        if (stage < 3) show = show && id == 0;
        else {
            float x = id%2 == 0 ? 77.-spread : 145.+spread;
            if (stage == 3) {
                show = show && id < 2;
                box = vec4(x,103.,78.,74.);
            } else {
                float gap = 7.*smoothstep(0.,.145,age(4,phase));
                float fall = smoothstep(.815,1.,phase);
                box = vec4(x,(id<2 ? 103.-gap : 135.+gap)+105.*fall*fall,78.,42.);
            }
        }
    } else if (id < 6) {
        show = show && trim >= 0. && trim < .372;
        float t = trim/.372;
        float dx = 9.*smoothstep(0.,.3,t)+18.*t;
        float dy = 134.*t*t-19.*t;
        box = id == 4 ? vec4(46.-dx,100.+dy,41.,77.) : vec4(213.+dx,98.+dy,39.,81.);
        angle = radians((id == 4 ? -51. : 51.)*t);
        layer = 4.;
        part = id+1;
    } else if (id < 8) {
        show = show && face >= 0. && face < .152;
        float d = smoothstep(0.,.152,face);
        box = id == 6 ? vec4(77.,81.-28.*d,146.,32.) : vec4(77.,167.+28.*d,146.,20.);
        layer = 2.;
        part = id+1;
    } else if (id < 15) {
        float line = smoothstep(.297,.4,phase);
        show = show && line > 0. && phase < .4;
        if (id < 10) {
            show = show && stage == 0;
            box = id == 8 ? vec4(80.,105.,4.,67.*line) : vec4(216.,103.,4.,71.*line);
        } else if (id < 12) {
            show = show && stage < 2 && stroke._Cut.z >= 2.;
            box = vec4(82.,id == 10 ? 106. : 170.,136.*line,4.);
        } else if (id == 12) {
            show = show && stage < 3 && stroke._Cut.z >= 3.;
            box = vec4(148.,108.,4.,64.*line);
        } else {
            show = show && stroke._Cut.z == 4.;
            box = vec4(id == 13 ? 82.-spread : 218.+spread-68.*line,138.,68.*line,4.);
        }
        part = 9;
        layer = 2.;
    } else if (id < 17) {
        float contact = smoothstep(.215,.4,phase)-smoothstep(.41,.56,phase);
        float edge = 40.+contact*(16.+30.*smoothstep(.24,.45,trim)-spread);
        float u = (edge-12.)/96.;
        box = vec4(id == 15 ? 12. : 300.-edge,110.,edge-12.,60.);
        crop = id == 15 ? vec4(1.-u,0.,u,1.) : vec4(1.,0.,-u,1.);
        layer = 3.;
        part = 10;
        show = true;
    } else {
        float down = smoothstep(.069,.4,phase)-smoothstep(.423,.718,phase);
        float h = 39.+down*36.;
        box = vec4(24.,42.,252.,h);
        crop = vec4(0.,1.-h/82.,1.,h/82.);
        layer = 5.;
        part = 11;
        show = true;
    }
    if (id < 8) {
        box.y += shift;
        float top = max(42.-box.y,0.);
        float h = min(box.w-top,185.-box.y-top);
        crop = vec4(0.,top/box.w,1.,h/box.w);
        box.y += top;
        box.w = h;
        show = show && h > 0.;
    }
    if (!show) {
        uv = vec2(0.);
        gl_Position = vec4(2.,2.,2.,1.);
        return;
    }
    uv = crop.xy+(corner+.5)*crop.zw;
    vec2 at = corner*box.zw;
    if (angle != 0.) at = mat2(cos(angle),sin(angle),-sin(angle),cos(angle))*at;
    at += box.xy+box.zw*.5-150.;
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(at.x,.006*layer,-at.y,1.);
}
