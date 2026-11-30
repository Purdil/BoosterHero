// Shared pixel coverage prevents rear limbs/triangles showing through front ones.
// Every part uses the same screen-space threshold and writes opaque depth.
void ClipPlayerCoverage(float2 pixelPosition)
{
    uint2 p = (uint2)pixelPosition & 3u;
    const float thresholds[16] = {
        0.5, 8.5, 2.5, 10.5, 12.5, 4.5, 14.5, 6.5,
        3.5, 11.5, 1.5, 9.5, 15.5, 7.5, 13.5, 5.5
    };
    clip(_BaseColor.a - thresholds[p.y * 4u + p.x] / 16.0);
}
