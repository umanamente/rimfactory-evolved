// In map space one cell spans 300 units, with positive Y pointing south.
// The station lids use a 300 px canvas. The column uses 256 px over 1.5
// cells, with its graphic displaced north by 0.2 cells.
vec2 miniOpening(bool column) {
    return column ? vec2(-60.+(106.7-128.)*(450./256.),15.3*(450./256.))
                  : vec2(-62.5,59.5);
}

// The pair of guards on each side hinges about the corresponding hull edge.
// Keep the cross-section of the tubular rim even when seen edge-on.
float guardFrame(vec2 pos,float extension) {
    vec2 p=abs(pos)-vec2(57.65);
    float ring=abs(length(p)-51.1)-5.75;
    vec2 arm=vec2(35.,22.);
    if(extension<1.) {
        float c=cos(1.467*(1.-extension));
        p.x+=25.65*(1.-c);
        arm.x-=25.65*(1.-c);
        vec2 v=p/vec2(c,1.);
        // Normalized distance to the ellipse. Bound the outer edge even at the tips.
        ring=max(abs(length(v)-51.1)*length(v)/max(.001,length(v/vec2(c,1.))),
                 max(abs(p.x)-51.1*c,abs(p.y)-51.1))-5.75;
    }
    float spoke=length(p-arm*clamp(dot(p,arm)/dot(arm,arm),-1.,0.))-8.7;
    return min(ring,spoke);
}

float droneHull(vec2 p) {
    p=abs(p);
    return max(max(p.x-34.5,p.y-88.),dot(p,vec2(.842,.54))-52.);
}
