using UnityEngine;

namespace PulseDrift
{
    /// <summary>
    /// Centralized Art Bible palette and procedural URP material/texture factory for PULSE DRIFT.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class PulseDriftPalette
    {
        // Core Cyber-Synthwave Neon Palette
        public static readonly Color VoidBg = new Color(0.025f, 0.022f, 0.075f, 1f);
        public static readonly Color FogColor = new Color(0.035f, 0.028f, 0.11f, 1f);
        public static readonly Color TrackObsidian = new Color(0.055f, 0.065f, 0.145f, 1f);
        public static readonly Color NeonCyan = new Color(0.0f, 0.94f, 1.0f, 1f);
        public static readonly Color NeonMagenta = new Color(1.0f, 0.12f, 0.45f, 1f);
        public static readonly Color NeonGold = new Color(1.0f, 0.88f, 0.05f, 1f);
        public static readonly Color NeonMint = new Color(0.05f, 1.0f, 0.62f, 1f);
        public static readonly Color NeonPurple = new Color(0.62f, 0.16f, 1.0f, 1f);
        public static readonly Color NeonOrange = new Color(1.0f, 0.42f, 0.05f, 1f);
        public static readonly Color HudWhite = new Color(0.97f, 0.98f, 1.0f, 1f);

        private static Shader _urpLit;
        private static Shader _urpUnlit;
        private static Shader _urpParticlesUnlit;

        public static Shader UrpLit
        {
            get
            {
                if (_urpLit == null)
                    _urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                return _urpLit;
            }
        }

        public static Shader UrpUnlit
        {
            get
            {
                if (_urpUnlit == null)
                    _urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                return _urpUnlit;
            }
        }

        public static Shader UrpParticlesUnlit
        {
            get
            {
                if (_urpParticlesUnlit == null)
                    _urpParticlesUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                         ?? Shader.Find("Particles/Standard Unlit")
                                         ?? UrpUnlit;
                return _urpParticlesUnlit;
            }
        }

        public static Material CreateEmissiveMat(string name, Color baseColor, Color emissionColor, float emissionIntensity = 2.5f, float smoothness = 0.85f, float metallic = 0.25f)
        {
            var mat = new Material(UrpLit) { name = name };
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor * emissionIntensity);
            return mat;
        }

        public static Material CreateUnlitGlowMat(string name, Color color, float intensity = 2.0f)
        {
            var mat = new Material(UrpUnlit) { name = name };
            mat.SetColor("_BaseColor", color * intensity);
            return mat;
        }

        public static Material CreateParticleMat(string name, Color color, float intensity = 2.2f)
        {
            var mat = new Material(UrpParticlesUnlit) { name = name };
            mat.SetColor("_BaseColor", color * intensity);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color * intensity);
            return mat;
        }

        /// <summary>
        /// Generates a crisp high-contrast cyber grid texture with 3-lane markers and bright border rails.
        /// </summary>
        public static Texture2D CreateTrackGridTexture(int width = 512, int height = 512)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
                name = "PulseTrackGridTex"
            };

            Color bg = new Color(0.03f, 0.035f, 0.08f, 1f);
            Color subGrid = new Color(0.05f, 0.25f, 0.42f, 1f);
            Color laneLine = new Color(0.0f, 0.82f, 1.0f, 1f);
            Color edgeRail = new Color(0.25f, 0.96f, 1.0f, 1f);

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                bool isMajorZ = (y < 6 || y > height - 6);
                bool isMidZ = Mathf.Abs(v - 0.5f) < 0.008f;

                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    Color c = bg;

                    // Subtle longitudinal sheen variation
                    float centerDist = Mathf.Abs(u - 0.5f) * 2f;
                    c += new Color(0.01f, 0.015f, 0.03f, 0f) * (1f - centerDist);

                    // Horizontal speed stripes
                    if (isMajorZ)
                        c = Color.Lerp(c, laneLine, 0.72f);
                    else if (isMidZ)
                        c = Color.Lerp(c, subGrid, 0.5f);

                    // 3-lane divider lines at u = 1/3 and u = 2/3 (dashed)
                    bool dashOn = (y % 64) < 38;
                    if (dashOn && (Mathf.Abs(u - 0.333f) < 0.006f || Mathf.Abs(u - 0.667f) < 0.006f))
                        c = Color.Lerp(c, laneLine, 0.75f);

                    // Subtle fine grid
                    if (x % 64 < 2)
                        c = Color.Lerp(c, subGrid, 0.28f);

                    // Bright edge rails
                    if (u < 0.025f || u > 0.975f)
                        c = edgeRail;

                    pixels[y * width + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        public static Material CreateTrackMaterial()
        {
            var gridTex = CreateTrackGridTexture();
            var mat = new Material(UrpLit) { name = "PulseTrackMat" };
            mat.SetTexture("_BaseMap", gridTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.88f);
            mat.SetFloat("_Metallic", 0.35f);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", gridTex);
            mat.SetColor("_EmissionColor", NeonCyan * 1.15f);
            return mat;
        }
    }
}
