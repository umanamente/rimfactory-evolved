#version 450
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    // Artwork scale, inverse canvas width, vertical lid offset, capacity.
    vec4 _Panel; // @default = vec4(1.0,0.003333333,0.0,5.0)
    // Opening and closing times for the current approach.
    vec4 _Approach; // @default = vec4(-2.0,-2.0,0.0,0.0)
    float _GameTime;
} u;
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _Module;
layout(set=2,binding=3) uniform sampler2D _Dock;

float box(vec2 p,vec2 halfSize,float r) {
    vec2 d=abs(p)-halfSize+r;
    return length(max(d,0.))+min(max(d.x,d.y),0.)-r;
}

vec4 platform(vec2 p,float open) {
    vec2 d=vec2(abs(p.x),abs(p.y+6.));
    vec3 col=vec3(.055,.084,.101);
    if(d.x<34. && d.y<84.)col=vec3(.145,.195,.215);
    if(abs(d.x-32.)<2.)col=vec3(.42,.50,.52);
    if(abs(d.x-39.)<2.5 && abs(d.y-45.)<17.)col=vec3(.22,.82,.91);
    if(abs(d.y-50.)<5. && abs(d.x-7.)<4.)col=vec3(.74,.62,.30);
    if(d.x<17. && d.y<17. && mod(d.y+2.,10.)<4.)col=vec3(.33,.39,.41);
    return vec4(col*(.46+.54*open),1.);
}

// Both original textures run top to bottom. The map plane's V coordinate
// was already flipped when converting to south-positive artwork coordinates.
vec2 shutterUV(vec2 p) {
    return vec2(.5)+(p+vec2(0.,u._Panel.z))*u._Panel.y;
}

// The flight ends at the building center. Fold immediately while
// aligning with the hatch (offset on the sun lamp model).
vec4 incoming(vec2 p,float age,float pixel) {
    float extend=1.-smoothstep(0.,.105,age);
    float offset=(u._Panel.z/u._Panel.x)*smoothstep(0.,.10,age);
    float height=mix(-9.66,-4.,1.-extend)+12.*smoothstep(.102,.16,age);
    vec2 q=p-vec2(0.,offset+height);
    if(any(greaterThan(abs(q),vec2(119.))))return vec4(0.);
    float shell=max(max(abs(q.x)-34.5,abs(q.y)-88.),dot(abs(q),vec2(.842,.54))-52.);
    if(shell>0.) {
        if(extend<.02)return vec4(0.);
        q.x/=mix(.12,1.,extend);
        q.y/=mix(.75,1.,extend);
        if(any(greaterThan(abs(q),vec2(119.))))return vec4(0.);
    }
    vec4 body=textureLod(_Module,(q+150.5)/300.,max(0.,log2(pixel)));
    body.rgb*=1.-.6*smoothstep(.10,.18,age);
    body.a*=1.-smoothstep(.14,.185,age);
    return body;
}

void main() {
    vec2 p=(vUv-.5)*vec2(1200.,-1200.);
    float pixel=max(.001,length(dFdx(p)));
    float now=u._GameTime;
    vec4 h=texelFetch(_Dock,ivec2(0),0);
    int count=clamp(int(h.x+.5),0,5);
    bool moving=now<h.z+.135 || now<u._Approach.y+.135;
    vec2 lid=p*u._Panel.x-vec2(0.,u._Panel.z);
    bool engraved=u._Panel.w==5.;
    if(!moving) {
        if(engraved) {
            if(lid.x<40. || lid.x>84. || lid.y< -56. || lid.y>3.)discard;
        } else if(lid.x<66. || lid.x>116. || lid.y<109. || lid.y>135.)discard;
    }

    float open=smoothstep(h.y,h.y+.1,now)*(1.-smoothstep(h.z,h.z+.135,now));
    // The approach pulse expires on its own if the return is interrupted.
    // Actual arrivals and launches keep the door open without a second cycle.
    float early=smoothstep(u._Approach.x,u._Approach.x+.1,now)*
                (1.-smoothstep(u._Approach.y,u._Approach.y+.135,now));
    open=max(open,early);
    float dx=45.*open;
    float x=abs(lid.x);
    vec4 col=vec4(0.);
    float hatch=box(lid+vec2(0.,6.),vec2(125.,94.),33.);
    bool tray=x<dx && hatch<=0.;
    vec2 shifted=lid-vec2(sign(lid.x)*dx,0.);
    if(open>.001 && hatch<=0.) {
        col=tray?platform(lid,open):textureLod(_MainTex,shutterUV(shifted),max(0.,log2(pixel*u._Panel.x)));
        if(abs(x-dx)<2.5)col.rgb*=1.-.55*open;
    }
    int parked=count;
    vec4 above=vec4(0.);
    if(moving) {
        for(int i=0;i<count;i++) {
            vec4 ticket=texelFetch(_Dock,ivec2(i+1,0),0);
            float age=now-ticket.x;
            if(age>=.185)continue;
            parked--;
            if(age>.104 && !tray)continue;
            vec4 drone=incoming(p,age,pixel);
            above=vec4(drone.rgb*drone.a,drone.a)+above*(1.-drone.a);
        }
    }
    // Five engraved marks on the right shutter count fully seated drones.
    if(engraved && parked>0 && shifted.x>40. && shifted.x<84. && lid.y<3. && lid.y> -56.) {
        float row=clamp(round((-lid.y-3.5)/11.75),0.,float(parked-1));
        float line=box(shifted-vec2(61.8,-3.5-11.75*row),vec2(16.,2.85),2.8);
        float aa=max(.55,pixel*.55);
        float cover=(1.-smoothstep(-aa,aa,line))*min(1.,5.7/pixel);
        col=mix(col,vec4(.01,.82,.99,1.),cover);
    } else if(!engraved && lid.y>109. && lid.y<135. && lid.x>66. && lid.x<116.) {
        // The earlier models have a fixed green status strip below the lid.
        float slot=u._Panel.w==1. ? 0. : step(90.,lid.x);
        vec2 light=u._Panel.w==1. ? vec2(90.,126.) : vec2(79.+22.*slot,119.);
        float d=box(lid-light,vec2(8.,4.5),4.);
        float aa=max(.55,pixel*.55*u._Panel.x);
        vec3 color=slot<float(parked)?vec3(.19,.95,.21):vec3(.1,.13,.11);
        col=vec4(color,(1.-smoothstep(-aa,aa,d))*min(1.,9./pixel));
    }
    col=above+col*(1.-above.a);
    if(col.a<.003)discard;
    outColor=vec4(col.rgb/col.a,col.a);
}
