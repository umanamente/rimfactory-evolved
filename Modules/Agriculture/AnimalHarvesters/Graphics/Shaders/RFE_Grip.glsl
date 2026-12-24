// Ground-plane coordinates relative to the station. The native pawn is
// drawn at the supplied point during carry. The sign selects the side, magnitude 2 the fixed socket.
void gripAt(vec4 target, float time, out vec2 socket, out vec2 wrist, out float size) {
    float side = target.w;
    socket = abs(side) > 1. ? vec2(-124.,-45.) : vec2(side*98.,-33.);
    socket *= 3.15/292.;
    side = target.w < 0. ? -1. : 1.;
    float extend = smoothstep(0.,9.,time);
    float retract = smoothstep(27.,34.,time);
    float reach = extend*(1.-retract);
    float body = clamp(sqrt(max(0.,target.z)),.63,1.45);
    // The wrist stays above the animal, so the jaws come down on it.
    wrist = mix(socket,target.xy+vec2(0.,.55*body),reach);
    wrist += vec2(side*.5*sin(extend*3.14159265),.32*sin(retract*3.14159265));
    size = body*smoothstep(0.,1.,reach*1.6)/112.;
}
