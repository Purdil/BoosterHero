// Stable shared screen-space noise: all overlapping parts disappear together.
void ClipPlayerCoverage(float2 pixelPosition)
{
    float2 p = floor(pixelPosition);
    float threshold = frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715))));
    clip(_BaseColor.a - max(threshold, 0.00001));
}
