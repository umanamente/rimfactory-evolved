const float quarter = 1.570796326795;

vec2 pathPoint(vec2 incoming, vec2 outgoing, float t, float side) {
    if (all(equal(incoming,outgoing)))
        return incoming*(t-.5) + vec2(-incoming.y,incoming.x)*side;
    float angle = t*quarter;
    vec2 sc = vec2(sin(angle),cos(angle));
    vec2 tangent = incoming*sc.y+outgoing*sc.x;
    vec2 corner = .5*((sc.x-1.)*incoming+(1.-sc.y)*outgoing);
    return corner + vec2(-tangent.y,tangent.x)*side;
}

// Matches CargoMotion in TransitMotion.cs. motion: start tick, position, speed at the handoff, epoch.
// glide: initial speed, length in ticks, place of rest, arrival heading in quarter turns.
float cargoTravel(vec4 motion, vec4 glide, float elapsed) {
    const float roll = .1;
    if (elapsed <= 0.) return motion.y+glide.x*max(elapsed,-1.);
    float u = min(elapsed/glide.y,1.);
    float way = glide.z-motion.y;
    float ease = u*u*(3.-2.*u);
    float back = 1.-u;
    if (motion.z == 0. && glide.x > 0. && way < .15)
        return motion.y+roll*(1.-exp(-glide.x*elapsed/roll))+(way-roll)*ease;
    // A late handoff slows the stack down gently instead of stopping it.
    return motion.y+way*ease+glide.y*u*back*(glide.x*back-motion.z*u)
        +roll*(1.-exp(-motion.z*max(0.,elapsed-glide.y)/roll));
}

// t becomes the distance along the exit.
vec2 cargoPosition(vec4 path, vec2 nextDir, float arrival, bool table, inout float t) {
    vec2 exitDir = path.zw;
    vec2 incoming = path.xy;
    vec2 from = vec2(sin(arrival*quarter),cos(arrival*quarter));
    vec2 offset = vec2(0.);
    if (table) {
        if (path.y != 0. && t > 0.) {
            float rest = max(0.,1.-t/.4);
            float u = max(0.,(t-.1)/.9);
            offset = from*t*rest*rest;
            if (t < 1.) t = u*u*(3.-2.*u)+.9*u*u*(u-1.);
        }
        incoming = exitDir;
    }
    if (t < 0. && all(equal(incoming,exitDir))) return from*t;
    return offset+(t<.5 ? pathPoint(incoming,exitDir,t+.5,0.)
                        : exitDir+pathPoint(exitDir,nextDir,t-.5,0.));
}
