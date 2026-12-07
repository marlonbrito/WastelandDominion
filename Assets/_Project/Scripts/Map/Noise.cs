using UnityEngine;

namespace WastelandDominion.MapGen
{
    /// <summary>Deterministic value noise. Same seed always yields the same battlefield.</summary>
    public static class Noise
    {
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 374761393u;
                h += (uint)x * 668265263u;
                h += (uint)y * 1442695041u;
                h ^= h >> 13;
                h *= 1274126177u;
                h ^= h >> 16;
                h *= 2246822519u;
                h += 3266489917u;
                h ^= h >> 15;
                h *= 668265263u;
                h ^= h >> 13;
                return (h & 0x7FFFFFFFu) / 2147483647f;
            }
        }

        static float Smooth(float t)
        {
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Hermite smoothstep between two edges (either order). Unlike Mathf.SmoothStep this
        /// normalises the input, so it returns 0..1 instead of interpolating the edge values.
        /// </summary>
        public static float SmoothRange(float edge0, float edge1, float x)
        {
            float denominator = edge1 - edge0;
            if (Mathf.Abs(denominator) < 0.000001f) return x < edge0 ? 0f : 1f;
            float t = Mathf.Clamp01((x - edge0) / denominator);
            return t * t * (3f - 2f * t);
        }

        public static float Value(float x, float y, int seed)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = Smooth(x - x0);
            float fy = Smooth(y - y0);

            float v00 = Hash(x0, y0, seed);
            float v10 = Hash(x0 + 1, y0, seed);
            float v01 = Hash(x0, y0 + 1, seed);
            float v11 = Hash(x0 + 1, y0 + 1, seed);

            float a = Mathf.Lerp(v00, v10, fx);
            float b = Mathf.Lerp(v01, v11, fx);
            return Mathf.Lerp(a, b, fy);
        }

        public static float Fbm(float x, float y, int seed, int octaves, float lacunarity = 2.05f, float gain = 0.5f)
        {
            float sum = 0f;
            float amplitude = 1f;
            float frequency = 1f;
            float normalisation = 0f;

            for (int i = 0; i < octaves; i++)
            {
                sum += Value(x * frequency, y * frequency, seed + i * 7331) * amplitude;
                normalisation += amplitude;
                amplitude *= gain;
                frequency *= lacunarity;
            }

            return normalisation > 0f ? sum / normalisation : 0f;
        }

        public static float Ridged(float x, float y, int seed, int octaves)
        {
            float sum = 0f;
            float amplitude = 1f;
            float frequency = 1f;
            float normalisation = 0f;

            for (int i = 0; i < octaves; i++)
            {
                float n = Value(x * frequency, y * frequency, seed + i * 977);
                n = 1f - Mathf.Abs(n * 2f - 1f);
                sum += n * n * amplitude;
                normalisation += amplitude;
                amplitude *= 0.5f;
                frequency *= 2.1f;
            }

            return normalisation > 0f ? sum / normalisation : 0f;
        }
    }
}
