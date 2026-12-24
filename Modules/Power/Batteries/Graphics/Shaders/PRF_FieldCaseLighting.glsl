vec4 prfBatteryBand(float charge, vec3 thresholds, vec4 low, vec4 medium, vec4 normal, vec4 nearFull)
{
    if (charge < thresholds.x)
        return low;
    if (charge < thresholds.y)
        return medium;
    return charge >= 1.0 || charge > thresholds.z ? nearFull : normal;
}

float prfBatteryNoise(uint value)
{
    value ^= value >> 16u;
    value *= 0x7FEB352Du;
    value ^= value >> 15u;
    value *= 0x846CA68Bu;
    value ^= value >> 16u;
    return float(value & 0xFFFFFFu) / 16777216.0;
}

float prfBatteryPulse(float time, float seed)
{
    // Jitter the peak within each cycle. Consecutive peaks are 1.30–2.40 seconds apart.
    const float period = 1.85;
    uint instance = uint(seed);
    float shifted = time + period * prfBatteryNoise(instance);
    float cycle = floor(shifted / period + 0.5);
    float jitter = 0.55 * (prfBatteryNoise(uint(cycle) ^ (instance * 747796405u)) - 0.5);
    float sincePeak = shifted - (cycle * period + jitter);
    return smoothstep(-0.16, 0.0, sincePeak) * (1.0 - smoothstep(0.0, 0.55, sincePeak));
}
