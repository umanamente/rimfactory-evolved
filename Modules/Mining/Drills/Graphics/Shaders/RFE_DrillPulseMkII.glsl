// A two-stroke cycle driven by the same per-instance clock for all passes.
const float period=1./.94;
const float second=.238;
float clockTime(float seed){return epochAge-.536+.30*(seed-.5);}
float hitAge(float seed){return mod(clockTime(seed),period);}
float strike(float t){
    // The first blow lifts almost clear; the second drives deeper.
    float lift=1.-smoothstep(.018,.143,t);
    float down=smoothstep(.151,.238,t);
    float back=1.-smoothstep(.286,.733,t);
    float slam=smoothstep(period-.149,period,t);
    return .85*(lift+slam)+down*back-.062*smoothstep(.24,.289,t)*(1.-smoothstep(.289,.349,t));
}
float travel(float seed,float feed){
    return 22.*feed+154.*smoothstep(.20,.93,feed)*lampLevel(17)*strike(hitAge(seed));
}
float impact(float age){
    return level(edgeAge-age)?smoothstep(.38,.90,depthAt(age)):0.;
}
float burst(float seed){
    float t=hitAge(seed);
    float dt=t>=second?t-second:t;
    return (t>=second?1.:.84)*exp(-10.*dt)*impact(dt);
}
float charge(float seed,float lead){
    float t=mod(hitAge(seed)+lead,period);
    return smoothstep(.625,.96,t)*(1.-smoothstep(.96,period,t))
        +.72*smoothstep(.060,.182,t)*(1.-smoothstep(.182,second,t));
}
float bankPower(float seed,int patchId){
    float lead=patchId<2?.086:(patchId<4?.044:0.);
    return lampLevel(10)*(.56+.44*charge(seed,lead));
}
float wellPower(float seed){
    return .18*smoothstep(.15,.87,depthAt(0.))*lampLevel(18)+.82*burst(seed);
}
