#version 450
#include "RFE_Shearing.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(location=0) in vec4 paint;
layout(location=1) flat in float phase;
layout(location=0) out vec4 outColor;

// Four separated pulses. Phase runs from zero at contact to one at release.
// The last portion clears the socket before the hose retracts.
float liquidAt(float distanceAlong, float edge){
    float x=(phase-.025)*3.6-distanceAlong;
    float k=clamp(floor((x-.18)/.672+.5),0.,3.);
    float d=abs(x-.672*k-.18)-.18+.04*edge*edge;
    float feather=clamp(fwidth(x)*.65,.006,.06);
    return 1.-smoothstep(-feather,feather,d);
}

void main(){
    vec3 fluid=arm._Cycle.xyz;
    if(paint.w>.5){
        vec4 cup=texture(_MainTex,paint.xy);
        vec2 sight=abs(paint.xy-vec2(.5586,.5));
        float window=1.-smoothstep(-.009,.009,max(sight.x-.044,sight.y-.092));
        cup.rgb=mix(cup.rgb,fluid,window*liquidAt(0.,0.)*paint.z);
        outColor=cup;
        return;
    }

    float x=paint.x,y=paint.y,e=abs(y);
    float aa=clamp(fwidth(y)*.5,.02,.15);
    float rim=1.-smoothstep(.87-aa,.87+aa,e);
    float glass=1.-smoothstep(.62-aa,.62+aa,e);
    vec3 steel=mix(vec3(.22,.29,.30),vec3(.67,.76,.77),1.-e);
    float fill=liquidAt(paint.z,e);
    vec3 channel=mix(vec3(.16,.22,.23),fluid,fill);
    channel*=1.-.19*e*e;
    vec3 body=mix(steel,channel,glass);
    body+=vec3(.23,.24,.23)*exp(-130.*(y-.42)*(y-.42));
    // Thin retaining collars leave the moving fluid visible between them.
    float seam=abs(fract((x-.25)/.43+.5)-.5)*.43;
    float width=clamp(fwidth(x)*.5,.002,.024);
    float ring=1.-smoothstep(.029-width,.029+width,seam);
    vec3 metal=vec3(.46,.49,.49)+vec3(.39,.37,.31)*exp(-5.*(y-.33)*(y-.33));
    vec3 dark=vec3(.115,.11,.10);
    body=mix(body,mix(metal,dark,smoothstep(.015-width,.015+width,seam)),ring);
    outColor=vec4(mix(dark,body,rim),1.-smoothstep(1.-aa,1.,e));
}
