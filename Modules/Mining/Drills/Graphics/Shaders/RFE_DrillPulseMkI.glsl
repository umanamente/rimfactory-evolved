// Impact time is shared by piston, emission and light. The clock includes the
// individual speed, phase and starting delay, even across an interrupted lift.
const float period=1./1.24;
float hitAge(float seed){
    return fract((epochAge+.22*(seed-.5))/period)*period;
}
float strike(float t){
    float release=1.-smoothstep(.069,.587,t);
    float recoil=.125*smoothstep(.007,.055,t)*(1.-smoothstep(.055,.116,t));
    float x=clamp((t-.639)/(period-.639),0.,1.);
    float slam=smoothstep(0.,1.,x*x);
    return release-recoil+slam;
}
float travel(float seed,float feed){
    float force=smoothstep(.26,.88,feed)*lampLevel(16);
    return 29.*feed+117.*force*strike(hitAge(seed));
}
float impact(float age){
    return level(edgeAge-age)?smoothstep(.69,.94,depthAt(age)):0.;
}
float bankPower(float seed){
    float t=hitAge(seed);
    return lampLevel(7)*(.69+.23*smoothstep(.18,.62,t)+.10*exp(-14.*t));
}
float wellPower(float seed){
    float t=hitAge(seed);
    return .30*smoothstep(.32,.96,depthAt(0.))*lampLevel(22)+.69*exp(-8.3*t)*impact(t);
}
