// Local screen axes in cells. Scale path cost by the drone's normal
// speed so cardinal and diagonal steps have the same cruising speed.
vec2 velocity(vec4 leg) {
    return leg.xy*vec2(1.,-1.)*(60./6.6)/max(1.,leg.z);
}

vec2 swing(vec4 newer, vec4 older, float omega, float decay) {
    if(newer.w<0.) return vec2(0.);
    float age=u._GameTime-newer.w/60.;
    if(age<=0. || age>=1.4) return vec2(0.);
    float wave=sin(omega*age)*exp(-decay*age);
    return (velocity(older)-velocity(newer))*wave*(1.-smoothstep(1.,1.4,age));
}

// A velocity step at the pivot excites a damped pendulum. Stack mass
// controls the visual response and damping, not its natural frequency.
vec2 suspension(float phase) {
    float heavy=clamp(u._Load.z/30.,0.,1.);
    float omega=6.283185/.55;
    float decay=mix(3.1,4.2,heavy);
    vec2 v=swing(u._Leg0,u._Leg1,omega,decay)
          +swing(u._Leg1,u._Leg2,omega,decay)
          +swing(u._Leg2,u._Leg3,omega,decay)
          +swing(u._Leg3,u._Leg4,omega,decay)
          +swing(u._Leg4,u._Leg5,omega,decay)
          +swing(u._Leg5,u._Leg6,omega,decay);
    v*=mix(1.52,1.04,heavy);
    v.x+=.037*sin(phase+u._GameTime*3.4);
    return v/max(1.,length(v));
}

const float hookHeight=.185;
const float lineLength=.4;

// Extend the same quad around the rotated load. Nothing about the
// suspension changes the item's real position, hit box or destination.
void hang(inout vec3 vertex, float rise, float phase, vec2 mapPos, float attached, float departure) {
    vec2 anchor=vec2(0.,hookHeight-rise);
    vec2 source=(u._Handoff.xy+.5-mapPos)*vec2(1.,-1.);
    vec2 target=(u._Handoff.zw+.5-mapPos)*vec2(1.,-1.);
    // Settle over the last cell, including a stop after the path is cleared.
    // Waiting elsewhere leaves the pendulum free to swing.
    float remaining=(u._Handoff.z>=0. && attached>=1.)?length(target):2.;
    float release=1.-smoothstep(.11,.36,remaining);
    vec2 v=suspension(phase)*departure*smoothstep(.11,.8,remaining);
    vec2 offset=v*(lineLength*sin(radians(22.)));
    float drop=sqrt(lineLength*lineLength-dot(offset,offset));
    // The resting load sits on the carrier's path. Only the change in
    // projected rope length displaces it vertically as it swings.
    vec2 center=vec2(offset.x,drop-lineLength+offset.y*.60);
    if(u._Handoff.x>=0. && attached<1.)
        center=source;
    center=mix(center,target,release);
    float angle=radians(u._Lift.w-10.*v.x);
    vec2 size=max(u._Load.xy,u._CrateSize.xy);
    float c=cos(angle),s=sin(angle);
    vec2 extent=.5*mat2(abs(c),abs(s),abs(s),abs(c))*size;
    vec2 p=vertex.xz*vec2(1.,-1.);
    p=mix(min(p,center-extent),max(p,center+extent),step(vec2(0.),p));
    vertex.xz=p*vec2(1.,-1.);
    itemUV=mat2(c,-s,s,c)*(p-center)/u._Load.xy+.5;
    cable=vec4(anchor,mix(anchor,center,attached*(1.-release)));
}
