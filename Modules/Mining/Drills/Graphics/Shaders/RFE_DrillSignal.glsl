// See DrillInstance for the three vec4 records per machine.
const float tailSpeed=.74;
const float middle=stroke-accel-decel;
const float peak=2./(accel+middle*(1.+tailSpeed)+decel*tailSpeed);
uvec4 signalBits;
uint tailBits;
float stepTime, epochAge, edgeAge;
bool live;
void readSignal(int idx){
    uvec4 meta=floatBitsToUint(data[idx+1]);
    signalBits=floatBitsToUint(data[idx+2]);
    tailBits=meta.w;
    vec2 settings=unpackHalf2x16(meta.z);
    live=(meta.x>>31)!=0u;
    stepTime=settings.x/60.;
    edgeAge=(u._GameTime-float(meta.x&0x7fffffffu)/60.)*settings.x;
    epochAge=(u._GameTime-float(meta.y)/60.-settings.y)*settings.x;
}
uint wordAt(int i){return i==4?tailBits:signalBits[i&3];}
bool level(float age){
    if(age>=0.)return live;
    int j=clamp(int(ceil(-age/stepTime))-1,0,159);
    return (wordAt(j>>5)&(1u<<(j&31)))!=0u;
}
// Integral of a piecewise linear velocity profile. Every edge contributes a
// continuous change with zero endpoint velocities and strictly finite support.
float remaining(float a){
    a=clamp(a,0.,stroke);
    float b=stroke-a;
    if(a<accel)return 1.-.5*peak*a*a/accel;
    if(b<decel)return .5*peak*tailSpeed*b*b/decel;
    float m=b-decel;
    return peak*(tailSpeed*(m+.5*decel)+.5*(1.-tailSpeed)*m*m/middle);
}
float depthAt(float lag){
    float age=edgeAge-lag, since=epochAge-lag;
    if(since<=0.)return 0.;
    // The cold-start delay can outlast the oldest retained bit. Use the
    // delayed step as the baseline and subtract it from each edge weight.
    float baseline=remaining(since);
    float x=live?1.-baseline:0.;
    if(age>=stroke)return x;
    uint recent=live?1u:0u;
    for(int i=0;i<5;i++){
        float first=age+float(32*i)*stepTime;
        if(first>=stroke)break;
        uint w=wordAt(i);
        uint edges=w^((w<<1)|recent);
        while(edges!=0u){
            int b=findLSB(edges);
            float t=first+float(b)*stepTime;
            if(t>=stroke)return clamp(x,0.,1.);
            float delta=((w>>b)&1u)!=0u?1.:-1.;
            x+=delta*(remaining(min(t,since))-baseline);
            edges&=edges-1u;
        }
        recent=w>>31;
    }
    return clamp(x,0.,1.);
}
// Mean input over a short window in game ticks. The history is already
// available to both vertex shaders, including when a start interrupts a stop.
float lampLevel(int ticks){
    float a=clamp(edgeAge/stepTime,0.,float(ticks));
    float left=float(ticks)-a;
    int n=int(left);
    uint w=signalBits.x;
    float old=float(bitCount(w&((1u<<n)-1u)))+fract(left)*float((w>>n)&1u);
    return smoothstep(0.,1.,(old+(live?a:0.))/float(ticks));
}
