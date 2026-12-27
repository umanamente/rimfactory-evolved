layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _RFETransitTick;
    vec4 _ChargeContact;  // @default = vec4(0.0,0.0,0.0,0.0)
    // Center of the wagon, whether there is a wire, and its reach in cells if it is too short.
    vec4 _ChargeGoal;     // @default = vec4(0.0,0.0,0.0,0.0)
    // Tick and epoch of the last change of the wire, then of the last start or stop.
    vec4 _ChargeTimes;    // @default = vec4(0.0,0.0,0.0,0.0)
    // Length of the conduit from the contact to the east, west, north and south.
    vec4 _ChargeBranches; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
