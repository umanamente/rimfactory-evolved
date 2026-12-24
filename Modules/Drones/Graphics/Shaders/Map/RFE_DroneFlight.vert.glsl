#version 450
#include "RFE_DroneFlight.glsl"
#include "RFE_MiniFlight.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=3) in vec4 inUv0; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;

layout(location=0) out vec2 ground;
layout(location=1) out vec2 plane;
layout(location=2) out vec2 heightOffset;
layout(location=3) out float light;
layout(location=4) out vec2 itemUV;
layout(location=5) out vec4 cable;
layout(location=6) out float shadowDepth;
layout(location=7) out vec3 takeoff;
#include "RFE_DroneSling.glsl"

// Map north points up. The model uses the original 300 px artwork axes.
vec2 direction(vec2 stepXZ) {
    return stepXZ*vec2(1.,-1.)*inversesqrt(max(1.,dot(stepXZ,stepXZ)));
}

float pulse(float t) {
    float p=clamp(t,0.,1.);
    float bell=4.*p*(1.-p);
    return bell*bell;
}

// Transient pitch, bank and yaw for one change of velocity. Overlap the
// last two changes so a one-cell diagonal does not snap back to level.
vec3 response(vec2 before, vec2 after, float age) {
    vec2 delta=after-before;
    float turn=before.x*after.y-before.y*after.x;
    bool braking=dot(after,after)<.5;
    float impulse=pulse(age/(braking?14.:12.));
    vec2 accel=delta*inversesqrt(max(.6,dot(delta,delta)));
    vec2 lean=accel*(braking?17.:14.)*impulse;
    lean-=delta*4.*(1.-smoothstep(0.,6.,age));
    if(braking) lean+=before*2.5*pulse((age-13.)/8.);
    float yaw=turn*10.+delta.x*2.5;
    return vec3(lean,yaw*impulse);
}

void main() {
    // Raise the airframe by the full sling clearance. Blend the empty
    // drone back onto the renderer's spring only after releasing its load.
    vec2 mapPos=push.modelMatrix[3].xz;
    float lift=0., attached=1., departure=1.;
    if(u._Lift.x!=0.) {
        float age=(u._GameTime-(abs(u._Lift.x)-1.)/60.)*60.;
        float progress=clamp(u._Lift.y,0.,1.);
        vec2 carrier=mix(u._Carrier.xy,u._Carrier.zw,progress)+.5;
        const float departureEnd=20.;
        if(u._Lift.x>0. && u._Handoff.x>=0. && age<departureEnd) {
            // A pawn can pick up from an adjacent cell. Fly over the resting
            // item first, lower the cable vertically, then join the route.
            // Even a one-step haul must finish pickup before delivery.
            if(all(equal(u._Carrier.xy,u._Handoff.zw)))
                age=departureEnd;
            else if(all(equal(u._Carrier.zw,u._Handoff.zw)))
                age=max(age,departureEnd*progress);
            mapPos=mix(mapPos,u._Handoff.xy+.5,smoothstep(0.,8.,age));
            attached=smoothstep(8.,10.,age);
            departure=smoothstep(10.,departureEnd,age);
        } else {
            departure=u._Lift.x>0.?smoothstep(0.,10.,age):1.-smoothstep(3.,17.,age);
            attached=departure;
        }
        mapPos=mix(mapPos,carrier,departure);
        float rise=u._Lift.x>0.?smoothstep(0.,10.,age):departure;
        lift=300.*(hookHeight+lineLength+.255*u._Lift.z)*rise;
    }
    if(u._ReturnProgress>=0.) {
        // Follow each walkable segment, including turns at walls, all the
        // way to the center of the station. Pawn smoothing can lag by a cell.
        mapPos=mix(u._Carrier.xy,u._Carrier.zw,clamp(u._ReturnProgress,0.,1.))+.5;
    }
    vec3 vertex=inPosition;
    if(vertex.z>0.) vertex.z+=lift/300.;
    // The pawn renderer already assigns each pawn a seeded altitude offset.
    float phase=fract(push.modelMatrix[3].y*12.)*6.283185;
    float bob=3.25*sin(u._GameTime*2.69+phase)+1.05*sin(u._GameTime*4.04+.5+phase);
    takeoff=vec3(1.,200.,1.);
    // Negative launch width selects the cultivator's sliding doors.
    bool cultivator=u._Launch.w<0.;
    if(cultivator) {
        float age=u._GameTime-(u._Launch.z-1.)/60.;
        float open=smoothstep(0.,.10,age);
        float depart=smoothstep(.10,.21,age);
        // The sun lamp occupies the lower 50 units of a 350-unit canvas.
        float scale=u._Launch.w < -1. ? -u._Launch.w*300./350. : 1.;
        float north=u._Launch.w < -1. ? 25.*scale : 0.;
        mapPos=mix(u._Launch.xy+vec2(0.,north/300.),mapPos,depart);
        bob=mix(-8.*(1.-open),bob,depart);
        takeoff=vec3(smoothstep(.10,.18,age),open<1.?45.*scale*open:200.,depart);
    } else if(u._Launch.z>0.) {
        float age=u._GameTime-(u._Launch.z-1.)/60.;
        bool column=u._Launch.w>1.5;
        float exitTime=column?.31:.235;
        float depart=smoothstep(exitTime,exitTime+.18,age);
        if(depart<1.) {
            vec2 opening=miniOpening(column);
            float rise=smoothstep(.09,.22,age);
            float center=opening.x+opening.y+mix(121.,-127.,rise);
            mapPos=mix(u._Launch.xy-vec2(0.,center/300.),mapPos,depart);
            bob*=depart;
            takeoff=vec3(column?smoothstep(.222,.31,age):1.,
                         rise<1.?opening.x+opening.y-center:200.,depart);
        }
    }
    itemUV=vec2(0.);
    cable=vec4(0.);
    if(u._Load.x>0.) hang(vertex,(lift+bob)/300.,phase,mapPos,attached,departure);
    vec4 world=push.modelMatrix*vec4(vertex,1.);
    world.xz+=mapPos-push.modelMatrix[3].xz;
    gl_Position=camera.ViewProj*world;
    vec4 shadowClip=camera.ViewProj*vec4(world.x,u._ShadowAltitude,world.z,1.);
    shadowDepth=shadowClip.z/shadowClip.w;
    if(u._FlightHistory.z<0.) {
        plane=inUv0.xy;
        ground=heightOffset=vec2(0.);
        light=1.;
        return;
    }

    vec3 tilt;
    if(cultivator) {
        // The dock replaces the step vector. History carries the first heading.
        tilt=vec3(direction(u._FlightHistory.xy)*4.,0.);
    } else {
        vec2 current=direction(u._FlightSteps.xy);
        vec2 previous=direction(u._FlightSteps.zw);
        vec2 earlier=direction(u._FlightHistory.xy);
        vec2 age=max(vec2(0.),(u._GameTime-u._FlightHistory.zw/60.)*60.);
        tilt=vec3(current*4.,0.);
        if(age.x<21.) tilt+=response(previous,current,age.x);
        if(age.y<21.) tilt+=response(earlier,previous,age.y);
    }
    tilt*=takeoff.z;
    float degrees=length(tilt.xy);
    vec2 n=tilt.xy/max(.0001,degrees);
    float angle=radians(min(18.,degrees));
    float c=cos(angle), s=sin(angle);
    float yaw=radians(tilt.z);
    mat2 rotate=mat2(cos(yaw),sin(yaw),-sin(yaw),cos(yaw));

    // Orthographic projection of a rigid frame, viewed slightly from the
    // south. Invert the two projected axes once per vertex. A height slice
    // then only needs a multiply-add to intersect the same viewing ray.
    const vec2 view=vec2(0.,.46);
    mat2 axes=rotate+outerProduct((c-1.)*(rotate*n)+s*view,n);
    mat2 unproject=inverse(axes);
    vec2 up=rotate*n*s;
    heightOffset=unproject*(view*c-up);
    ground=vertex.xz*vec2(300.,-300.);
    plane=unproject*(ground+vec2(0.,bob+lift));
    light=1.+dot(up,vec2(-.18,-.14))+.25*(c-1.);
}
