#version 450
#include "RFE_DroneFlight.glsl"
#include "RFE_MiniFlight.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _ItemTex; // @default = white
layout(set=2,binding=3) uniform sampler2D _ItemMask; // @default = black
layout(set=2,binding=4) uniform sampler2D _CrateTex; // @default = black
layout(location=4) in vec2 itemUV;
layout(location=5) in vec4 cable;
layout(location=6) in float shadowDepth;
layout(location=7) in vec3 takeoff;
layout(location=0) in vec2 ground;
layout(location=1) in vec2 plane;
layout(location=2) in vec2 heightOffset;
layout(location=3) in float light;
layout(location=0) out vec4 outColor;

float coverage(float distancePx, float pixel) {
    return 1.-smoothstep(-.55*pixel,.55*pixel,distancePx);
}

// Return premultiplied colour, with the rope behind the item.
vec4 cargo(vec2 pos) {
    vec2 axis=cable.zw-cable.xy;
    vec2 local=pos-cable.xy;
    float spanSq=dot(axis,axis);
    float t=clamp(dot(local,axis)/max(.001,spanSq),0.,1.);
    float d=length(local-axis*t);
    float px=length(dFdx(pos));
    // A fully retracted cable must not leave a dot at the hook.
    float rope=spanSq>0.?coverage(d-max(.015,.78*px),px):0.;
    vec3 cord=mix(vec3(.055,.064,.065),vec3(.46,.47,.42),coverage(d-.005,px)*.75*smoothstep(.9,3.,.03/px));
    vec4 item=texture(_ItemTex,itemUV);
    if(u._Load.w>0.) {
        vec4 mask=texture(_ItemMask,itemUV);
        vec2 dye=mask.rg*clamp(mask.a*255.,0.,1.);
        item*=mix(vec4(1.),u._ItemColor,dye.x)*mix(vec4(1.),u._ItemColorTwo,dye.y);
    } else {
        item*=u._ItemColor;
    }
    if(any(greaterThan(abs(itemUV-.5),vec2(.5)))) item.a=0.;
    vec4 load=vec4(item.rgb*item.a,item.a)+vec4(cord,1.)*rope*(1.-item.a);
    if(u._CrateSize.x>0.) {
        vec2 uv=(itemUV-.5)*u._Load.xy/u._CrateSize.xy+.5;
        vec4 frame=texture(_CrateTex,uv);
        if(all(lessThan(abs(uv-.5),vec2(.5)))) load=mix(load,vec4(frame.rgb,1.),frame.a);
    }
    return load;
}

void main() {
    if(u._FlightHistory.z<0.) {
        outColor=texture(_MainTex,plane)*u._Color;
        if(outColor.a<.005) discard;
        gl_FragDepth=gl_FragCoord.z;
        return;
    }

    float pixel=max(length(dFdx(plane)),length(dFdy(plane)));
    // The two sliding shutters uncover the hull horizontally. Mini docks
    // use a single horizontal lip that uncovers the drone from the north.
    if(takeoff.y<150. && (u._Launch.w<0. ? abs(ground.x)>=takeoff.y : ground.y>takeoff.y))discard;
    vec2 roof=plane+21.*heightOffset;
    vec2 uv=(roof+vec2(150.5))/300.;
    vec3 skin=texture(_MainTex,uv).rgb;
    float top=coverage(guardFrame(plane+5.*heightOffset,takeoff.x),pixel);
    float side=coverage(guardFrame(plane-5.*heightOffset,takeoff.x),pixel);
    float shell=coverage(droneHull(roof),pixel);
    float wall=coverage(droneHull(plane),pixel);
    float body=max(max(top,side),max(shell,wall));

    // A faint contact patch under the hull. Rotor shadows would stack on approach.
    vec2 q=(ground-vec2(3.,19.))/vec2(64.,86.);
    float falloff=max(0.,1.-dot(q,q));
    float shade=.02*falloff*falloff;
    vec3 rgb=mix(vec3(.14,.15,.16),vec3(.025,.03,.033),top);
    rgb=mix(rgb,vec3(.14,.15,.16),wall);
    rgb=mix(rgb,skin,shell)*light;
    vec4 combined=vec4(rgb*body,body);
    if(u._Load.x>0.) combined+=cargo(ground/300.)*(1.-body);

    // Only the airframe, cable and load occlude later machine displays.
    // The black shadow contributes alpha at the map's shadow depth.
    gl_FragDepth=combined.a>=.5 ? gl_FragCoord.z : shadowDepth;
    combined.a+=shade*(1.-combined.a);
    outColor=vec4(combined.rgb/max(.001,combined.a),combined.a)*u._Color;
    if(outColor.a<.005) discard;
}
