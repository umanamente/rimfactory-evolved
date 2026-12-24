// A common clock for the coolant, focal point and debris. No per-frame uploads.
float powerAt(float ago){return smoothstep(.015,.72,depthAt(ago));}
float phaseAt(float seed){return epochAge+seed*4.17;}
float glowAt(float t){
    return .80+.095*sin(t*7.4)+.064*sin(t*13.91)+.04*sin(t*29.4);
}
float luminanceAt(float seed,int surface){
    float t=phaseAt(seed);
    float lamp=lampLevel(14);
    if(surface<2)return powerAt(0.)*(.77+.19*glowAt(t)+.06*sin(t*10.+float(surface)*2.73));
    if(surface==2)return lamp*(.77+.23*sin(8.*t));
    if(surface<5)return lamp*(.79+.21*sin(4.33*t+float(surface)*1.2));
    return lamp*(.88+.10*sin(4.75*t+.4*float(surface)));
}
