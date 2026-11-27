#ifndef DARK_PROJECTILE_NOISE_INCLUDED
#define DARK_PROJECTILE_NOISE_INCLUDED

float DarkNoiseCorner(float2 cell, float period)
{
    cell = cell - floor(cell / period) * period;
    return frac(sin(dot(cell, float2(127.1, 311.7)) + 3.0) * 43758.5453);
}

float DarkValueNoise(float2 uv, float period)
{
    float2 grid = uv * period;
    float2 cell = floor(grid);
    float2 f = frac(grid);
    f = f * f * (3.0 - 2.0 * f);
    float lower = lerp(DarkNoiseCorner(cell, period),
                       DarkNoiseCorner(cell + float2(1, 0), period), f.x);
    float upper = lerp(DarkNoiseCorner(cell + float2(0, 1), period),
                       DarkNoiseCorner(cell + float2(1, 1), period), f.x);
    return lerp(lower, upper, f.y);
}

float DarkRidgedNoise(float2 uv)
{
    float coarse = 1.0 - abs(2.0 * DarkValueNoise(uv, 7.0) - 1.0);
    float detail = 1.0 - abs(2.0 * DarkValueNoise(uv, 11.0) - 1.0);
    return saturate(0.72 * coarse + 0.28 * detail);
}

#endif
