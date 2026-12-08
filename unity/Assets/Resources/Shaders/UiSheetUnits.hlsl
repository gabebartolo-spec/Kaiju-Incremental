// Linear light to display (sRGB) units and back, the exact curve, for the UI sheet's shaders.
float3 ToDisplay(float3 c)
{
    return lerp(c * 12.92, 1.055 * pow(max(c, 1e-7), 1.0 / 2.4) - 0.055, step(0.0031308, c));
}

float3 ToLinear(float3 c)
{
    return lerp(c / 12.92, pow((max(c, 1e-7) + 0.055) / 1.055, 2.4), step(0.04045, c));
}
