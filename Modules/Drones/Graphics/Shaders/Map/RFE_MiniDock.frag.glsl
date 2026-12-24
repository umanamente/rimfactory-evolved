#version 450
#include "RFE_MiniFlight.glsl"
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    // Canvas units per flight unit, canvas size, south offset, DroneDockKind.
    vec4 _Panel; // @default = vec4(1.0,300.0,0.0,1.0)
    vec4 _Status; // @default = vec4(1.0,0.0,0.0,0.0)
    vec4 _Tint; // @default = vec4(1.0,1.0,1.0,1.0)
    float _GameTime;
} u;
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _Module;
layout(set=2,binding=3) uniform sampler2D _Dock;
layout(set=2,binding=4) uniform sampler2D _MaskTex; // @default = black

float box(vec2 p,vec2 extent,float r) {
    vec2 d=abs(p)-extent+r;
    return length(max(d,0.))+min(max(d.x,d.y),0.)-r;
}

float aa(float d,float pixel) {
    return 1.-smoothstep(-.55*pixel,.55*pixel,d);
}

// The pawn has reached the station. Move straight into the opening as the
// doors part, folding the column drone's guards during that same motion.
vec4 landing(vec2 p,vec4 ticket,bool column,float pixel) {
    float age=u._GameTime-ticket.y;
    float approach=smoothstep(ticket.x,ticket.y,u._GameTime);
    float fold=column?approach:0.;
    float sink=smoothstep(0.,.176,age);
    vec2 opening=miniOpening(column);
    float lip=opening.x+opening.y;
    vec2 center=mix(ticket.zw+vec2(0.,-9.66),vec2(0.,lip+mix(-127.,121.,sink)),approach);
    vec2 q=p-center;
    if((sink>0. && p.y>lip) || any(greaterThan(abs(q),vec2(121.))))return vec4(0.);
    float rim=guardFrame(q,1.-fold);
    float shell=droneHull(q);
    vec3 skin=textureLod(_Module,(q+150.5)/300.,max(0.,log2(pixel))).rgb;
    vec3 color=mix(vec3(.024,.031,.033),skin,aa(shell,pixel));
    return vec4(color*(1.-.36*sink),aa(min(rim,shell),pixel));
}

vec3 cradle(vec2 q,vec3 accent,float px) {
    vec2 a=abs(q);
    vec3 rgb=vec3(.09,.14,.16);
    if(a.y>39.)rgb=vec3(.17,.21,.23);
    if(abs(a.y-45.)<2.)rgb=vec3(.45,.5,.52);
    float r=length(q);
    float marks=min(max(abs(a.x-115.)-2.,a.y-22.),min(abs(r-28.)-1.6,r-4.));
    float stripe=abs(mod(q.y+7.5-abs(a.x-80.)*.61,15.)-7.5)-1.6;
    marks=min(marks,max(stripe,max(abs(a.x-80.)-10.,a.y-36.)));
    return mix(rgb,accent,aa(marks,px)*min(1.,4./px));
}

vec4 door(vec2 a,float open,bool column,int parked,float power,float time,float px,vec3 accent,int kind) {
    vec2 center=column?vec2(128.,106.7):vec2(150.,87.5);
    vec2 q=a-center;
    float d=box(q,column?vec2(32.,15.3):vec2(122.,59.5),column?1.8:5.);
    if(d>0.)return vec4(0.);
    float dx=open*(column?40.:149.);
    float seam=(column?7.:25.)*clamp((q.y-(column?.3:0.))/(column?3.:12.5),-1.,1.);
    vec2 shifted=a-vec2(sign(q.x-seam)*dx,0.);
    if(abs(q.x-seam)<dx)
        return vec4(cradle(q*(column?3.85:1.),accent,px*(column?3.85:1.))*(.6+.4*open),1.);
    vec2 uv=shifted/u._Panel.y;
    float lod=max(0.,log2(px));
    vec3 col=textureLod(_MainTex,uv,lod).rgb;
    if(column) {
        float mask=textureLod(_MaskTex,uv,lod).r;
        col*=mix(vec3(1.),u._Tint.rgb,mask);
        int slot=shifted.x<128.?0:1;
        vec2 emblem=shifted-vec2(slot==0?108.:148.,107.);
        float ring=abs(length(abs(emblem)-5.5)-4.6)-.86;
        float mark=min(ring,box(emblem,vec2(1.,3.),.8));
        if(max(abs(emblem.x),abs(emblem.y))<11.)
            col=mix(col,slot<parked && power>.5?vec3(.62,1.,.28):vec3(.25,.30,.30),aa(mark,px));
    } else if(kind<=2 && shifted.y>=113. && shifted.y<=130. &&
              ((shifted.x>=33. && shifted.x<124.+(shifted.y-113.)*1.18) ||
               (shifted.x>=192.+(shifted.y-113.)*1.18 && shifted.x<=264.))) {
        if(kind==2) {
            float wave=shifted.y-120.-4.3*sin(.083*shifted.x-4.19*time);
            vec3 sea=mix(vec3(.1,.73,.74),vec3(.36,.91,.89),smoothstep(-px,px,wave));
            col=mix(vec3(.2,.59,.61),mix(sea,vec3(.76,1.,1.),aa(abs(wave)-1.,px)),power*(1.-u._Status.y));
        } else col+=vec3(.23,.32,.08)*open*power;
    }
    return vec4(col,1.);
}

vec4 readout(vec2 p,bool column,float power,bool working) {
    vec2 q=column?(p-vec2(86.,59.))/.395:p;
    vec2 delta=q-vec2(60.,193.);
    if(max(abs(delta.x)/34.,abs(delta.y)/15.)<1.) {
        // Stable rows at map scale. Only a machine fault should flash.
        float row=mod(floor(q.y/6.7),7.);
        float bar=mod(q.x+row*17.,13.+mod(row*7.,12.));
        float ink=step(5.,bar)*step(abs(mod(q.y,6.7)-3.35),1.55)*step(abs(delta.x),29.);
        float gain=power*(1.-u._Status.y*.8);
        return vec4(mix(vec3(.13,.12,.11),vec3(1.,.63,.19),gain*(.12+.88*ink)),1.);
    }
    float w=column?25.:19.;
    vec2 top=q-vec2(100.+w*.5,182.5);
    float line=clamp(floor(top.y/11.+.5),0.,2.);
    float d=box(top-vec2(0.,line*11.),vec2(w*.5,3.6),3.);
    if(d>0.)return vec4(0.);
    float lit=u._Status.y>.5?2.:working?1.:0.;
    vec3 light=lit==0.?vec3(.57,1.,.2):lit==1.?vec3(1.,.57,.12):vec3(.29,.76,.84);
    return vec4(line==lit && power>.5?light:vec3(.24,.26,.24),1.);
}

void main() {
    vec2 p=(vUv-.5)*vec2(1200.,-1200.);
    float pixel=max(.001,length(dFdx(p)));
    vec2 a=(p-vec2(0.,u._Panel.z))*u._Panel.x+u._Panel.y*.5;
    float px=pixel*u._Panel.x;
    float t=u._GameTime;
    int kind=int(u._Panel.w);
    bool column=kind==4;
    vec4 h=texelFetch(_Dock,ivec2(0),0);
    bool moving=t<h.z+.135;
    bool working=moving || u._Status.z>.5;
    int count=clamp(int(h.x+.5),0,2),parked=count;
    vec4 above=vec4(0.);
    if(moving) {
        for(int i=0;i<count;i++) {
            vec4 ticket=texelFetch(_Dock,ivec2(i+1,0),0);
            if(t-ticket.y>=.185)continue;
            parked--;
            vec4 body=landing(p,ticket,column,pixel);
            above=vec4(body.rgb*body.a,body.a)+above*(1.-body.a);
        }
    }
    if(above.a<.001 && (column?(a.x<67. || a.x>189. || a.y<29. || a.y>211.):
                              (a.x<20. || a.x>280. || a.y<22. || a.y>274.)))discard;
    float open=smoothstep(h.y,h.y+.1,t)*(1.-smoothstep(h.z,h.z+.135,t));
    float power=u._Status.x;
    vec3 accent=kind==1?vec3(.73,1.,.31):kind==2?vec3(.27,1.,1.):vec3(1.,.77,.2);
    vec4 layer=door(a,open,column,parked,power,t,px,accent,kind);
    if(layer.a==0.)layer=readout(a,column,power,working);
    if(column) {
        vec2 lamp=vec2(a.x-128.,abs(a.y-119.)-63.);
        float d=box(lamp,vec2(42.,5.),1.);
        float strength=power*.93;
        if(d<0.)layer=vec4(mix(vec3(.39,.36,.3),vec3(1.,.97,.78)-vec3(0.,.06,.11)*abs(lamp.y),strength),1.);
        else if(d<18.)layer=vec4(1.,.78,.38,.39*strength*exp(-.17*d));
    } else {
        vec2 strip=a-vec2(233.5,185.7);
        float d=box(strip,vec2(29.5,2.8),2.);
        float energy=power*(1.-u._Status.y)*(working?.80:.48);
        if(d<0.)layer=vec4(mix(vec3(.16,.2,.2),accent,energy),1.);
        else if(d<10.)layer=vec4(accent,.4*energy*exp(-.37*d));
        if(kind==3 && power>.5) {
            vec2 atom=(a-vec2(233.,237.))/1.36;
            if(dot(atom,atom)<760.) {
                float dist=length(atom)-3.;
                for(int i=0;i<3;i++) {
                    float phi=t*1.257+float(i)*2.094+.47;
                    vec2 orbit=vec2(8.*cos(phi),22.*sin(phi));
                    float angle=float(i)*1.0472;
                    float c=cos(angle),s=sin(angle);
                    dist=min(dist,length(atom-mat2(c,s,-s,c)*orbit)-2.8);
                }
                layer=vec4(1.,.81,.24,max(aa(dist,px/1.36),.53*exp(-max(dist,0.)*.48)));
            }
        }
    }
    vec4 result=above+vec4(layer.rgb*layer.a,layer.a)*(1.-above.a);
    if(result.a<.003)discard;
    outColor=vec4(result.rgb/result.a,result.a);
}
