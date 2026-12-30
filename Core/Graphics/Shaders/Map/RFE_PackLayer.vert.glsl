#version 450
#include "RFE_PackLayer.glsl"
// One layer of a retexture pack: a picture, a rectangle or a text. SkinLayers.cs fills the uniforms.
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=3) in vec4 inUv0; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;

layout(location=0) out vec2 at;
layout(location=1) flat out vec4 window;
layout(location=2) flat out vec4 shade;
layout(location=3) flat out vec4 numbers;

// The number without its point, and the count of its digits before the point.
vec2 number(vec4 n, float share, float seconds) {
    if (n.w < 0.) return vec2(0.);
    float value = floor(max(n.x+n.y*share+n.z*seconds*(1.-share),0.)*pow(10.,n.w)+.001);
    float count = 1.;
    for (float rest = floor(value/pow(10.,n.w)+.0001); rest >= 10. && count < 7.; rest = floor(rest/10.)) count++;
    return vec2(value,count);
}

vec4 follow(vec4 kind, vec3 run) {
    return mix(mix(vec4(run.x),vec4(run.y),step(.5,kind)),vec4(run.z),step(1.5,kind));
}

void main() {
    // A moving machine brings its values. In the map mesh the four corners hold the work, the speed and the start tick,
    // so the processor has nothing to do while the job runs. A paused job holds its elapsed ticks as -1-ticks.
    bool direct = u._Frame.w > .5;
    vec2 corner = direct ? sign(inPosition.xz) : sign(inUv0.xy);
    float share = u._Job.x, seconds = u._Job.y;
    if (!direct) {
        float ticks = abs(inUv0.x)/abs(inUv0.y);
        float elapsed = inUv0.z < 0. ? -1.-inUv0.z : u._GameTime*60.-inUv0.z;
        share = clamp(elapsed/ticks,0.,1.);
        seconds = ticks/60.;
    }

    // The job done, a turn in each second of work and a swing in each two seconds, all from 0 to 1.
    float done = share*seconds;
    vec3 run = vec3(share,fract(done),.5-.5*cos(6.2831853*fract(.5*done)));
    vec4 area = (u._Area+u._AreaLive*follow(u._AreaOf,run))*.01*u._Frame.xyxy;
    vec4 look = u._Look+u._LookLive*follow(u._LookOf,run);
    vec4 view = (u._Visible+u._VisibleLive*follow(u._VisibleOf,run))*.01;
    window = vec4(view.xy,view.xy+view.zw);

    vec2 half_ = corner*vec2(1.,-1.)*.5;
    at = half_+.5;
    vec2 fit = vec2(1.);
    if (u._Fit.y > .5) {
        float aspect = area.z/max(area.w,.0001)/u._Fit.x;
        fit = vec2(max(aspect,1.),max(1./max(aspect,.0001),1.));
    }
    shade = vec4(clamp(look.y*.01,0.,1.),clamp(look.z*.01,0.,1.),fit);

    vec2 first = number(u._Number0,share,seconds), second = number(u._Number1,share,seconds);
    numbers = vec4(first,second);
    if (u._Frame.z > .5) {
        float length = u._Words.x+u._Words.y+u._Words.z+numberWidth(first.y,u._Number0.w)+numberWidth(second.y,u._Number1.w);
        float cells = min(area.w/u._Strip.y,area.z/max(u._Fit.x,1.));
        at = vec2(at.x*area.z/cells-(area.z/cells-length)*u._Fit.z,(at.y-.5)*area.w/cells+.5*u._Strip.y);
    }

    float turn = radians(look.x), c = cos(turn), s = sin(turn);
    vec2 offset = half_*area.zw;
    offset = vec2(c*offset.x-s*offset.y,s*offset.x+c*offset.y)+area.xy+.5*area.zw-.5*u._Frame.xy;
    offset.y = -offset.y;
    vec3 position = inPosition;
    position.xz = direct ? offset/u._Frame.xy : inPosition.xz-.5*corner*u._Frame.xy+offset;
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(position,1.);
}
