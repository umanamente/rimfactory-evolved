// A hinge along the leading edge. Project the raised end toward screen north.
vec2 tiltPan(vec2 p, vec2 outDir, float age) {
    float angle = .49*smoothstep(0.,6.,age)*(1.-smoothstep(8.,16.,age));
    float lever = .31-dot(p,outDir);
    return p+lever*((1.-cos(angle))*outDir+vec2(0.,.62*sin(angle)));
}
