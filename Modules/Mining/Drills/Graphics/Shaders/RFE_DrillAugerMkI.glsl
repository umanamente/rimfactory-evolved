// Find the first powered instant in one motor period. One smooth revolution
// per occupied period keeps the parked angle exact without accumulating turns.
float firstPowerAge(float boundary){
    float past=boundary-edgeAge;
    if(past>0.){
        int j=clamp(int(ceil(past/stepTime))-1,0,159);
        int i=j>>5;
        uint w=wordAt(i)&(0xffffffffu>>(31-(j&31)));
        while(w==0u && i>0){i--;w=wordAt(i);}
        if(w!=0u)return min(boundary,edgeAge+float(i*32+findMSB(w)+1)*stepTime);
    }
    return live?min(boundary,edgeAge):-1.;
}
float ramp(float t){
    if(t<=0.)return 0.;
    if(t>=spinUp)return t-.5*spinUp;
    float x=t/spinUp;
    return t*x*x*(1.-.5*x);
}
float turnsNow(){
    if(epochAge<=0.)return 0.;
    if(edgeAge>=2.*period+spinUp)return live?fract(rpm60*(epochAge-.5*spinUp)):0.;
    float phase=fract(epochAge*rpm60)*period;
    float turns=0.;
    for(int k=0;k<3;k++){
        float start=phase+float(k)*period;
        if(start>epochAge+.0001 || start>=2.*period+spinUp)break;
        float a=firstPowerAge(start);
        if(a>max(0.,start-period) && a<period+spinUp)
            turns+=rpm60*(ramp(a)-ramp(a-period));
    }
    return fract(turns);
}

float boreLevel(float feed,float seed){
    float power=lampLevel(25);
    float flicker=.97+.03*sin(u._GameTime*7.1+seed*49.);
    return smoothstep(.37,.92,feed)*power*flicker;
}
