// _Guide contains the contact, tool age at last contact and ticks since loss
// (-1 while connected). _Head carries the two seed fields and retraction time.
bool harvest(bool milk, out vec2 b, out vec2 c, out vec2 tip, out vec2 aim, out float phase) {
    int seed = int(arm._Head.x);
    float t = arm._Guide.z-float((seed>>2)&7);
    float detached = arm._Guide.w;
    float scale = 1.-smoothstep(0.,arm._Head.z,detached);
    float start = milk ? 58. : 88.;
    float stop = milk ? 178. : 160.;
    float u = smoothstep(0.,start,t)*(1.-smoothstep(stop,222.,t));
    if (u*scale < .001) return false;

    phase = (t-start)/(stop-start);
    vec2 target = arm._Guide.xy;
    float d = length(target);
    vec2 along = d > .001 ? target/d : vec2(1.,0.);
    vec2 side = vec2(-along.y,along.x);
    float width = min(d,4.8)*(.85+.3*float((seed>>5)&255)/255.);
    float sweep = milk ? 0. : sin(smoothstep(0.,1.,phase)*6.283185307);
    float reach = min(milk ? .175 : .23,d*.36);
    vec2 endPoint = target+side*(sweep*min(.13,d*.25))-along*reach;
    int route = seed&3;
    if (route == 0) {
        vec2 p = endPoint*.36+side*(.28*width);
        vec2 q = endPoint*.65-side*(.39*width);
        b = u*p;
        c = u*(2.*(1.-u)*b+u*q);
        tip = 3.*u*(1.-u)*mix(p,q,u)+u*u*u*endPoint;
    } else if (route == 3) {
        tip = endPoint*u;
        b = tip/3.;
        c = 2.*b;
    } else {
        float bend = (route == 1 ? .34 : -.32)*width;
        float skew = route == 1 ? 1.3-.6*u : .55+.9*u;
        tip = endPoint*u+side*(bend*4.*u*(1.-u)*skew);
        b = endPoint*(u*(.28+.16*u))+side*(bend*u*.46);
        c = tip-endPoint*(u*.32)+side*(bend*u*(1.72*u-.8));
    }
    vec2 tangent = tip-c;
    float run = length(tangent);
    aim = run > .001 ? tangent/run : along;
    float settle = smoothstep(.72,1.,u);
    aim = normalize(mix(aim,along,.46*settle));
    tip = (tip+(along-aim)*(reach*settle))*scale;
    b *= scale;
    c = tip-aim*(run*scale);
    if (detached >= 0.) phase = -1.;
    return true;
}
