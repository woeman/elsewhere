using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere
{
    /// <summary>
    /// The theme switcher. The island's layout never changes; a theme swaps colours, light,
    /// fog and sky. Gothic night is the default (Will wants the castle creepy).
    /// </summary>
    public static class Look
    {
        public static event Action<Theme> Changed;
        public static Light Sun;
        public static Camera Cam;

        public static readonly string[] Names = { "Gothic night", "Sunny farm", "Psychedelic" };

        public static void Next() => Set((Theme)(((int)Mats.Current + 1) % Mats.ThemeCount));

        public static void Set(Theme t)
        {
            Mats.SetTheme(t);
            switch (t)
            {
                case Theme.GothicNight:
                    Apply(sunColour: new Color(0.55f, 0.70f, 0.78f), sunIntensity: 0.55f, sunEuler: new Vector3(38, 205, 0),
                          ambient: new Color(0.10f, 0.13f, 0.16f), fog: new Color(0.07f, 0.11f, 0.12f), fogDensity: 0.009f,
                          sky: new Color(0.03f, 0.05f, 0.08f));
                    break;
                case Theme.SunnyFarm:
                    Apply(sunColour: new Color(1.0f, 0.86f, 0.66f), sunIntensity: 1.25f, sunEuler: new Vector3(48, 140, 0),
                          ambient: new Color(0.50f, 0.55f, 0.62f), fog: new Color(0.70f, 0.80f, 0.90f), fogDensity: 0.0022f,
                          sky: new Color(0.52f, 0.72f, 0.92f));
                    break;
                default:
                    Apply(sunColour: new Color(1.0f, 0.55f, 0.95f), sunIntensity: 1.0f, sunEuler: new Vector3(30, 60, 0),
                          ambient: new Color(0.35f, 0.18f, 0.45f), fog: new Color(0.30f, 0.10f, 0.40f), fogDensity: 0.004f,
                          sky: new Color(0.16f, 0.04f, 0.26f));
                    break;
            }
            Changed?.Invoke(t);
        }

        static void Apply(Color sunColour, float sunIntensity, Vector3 sunEuler, Color ambient, Color fog, float fogDensity, Color sky)
        {
            if (Sun != null)
            {
                Sun.color = sunColour;
                Sun.intensity = sunIntensity;
                Sun.transform.rotation = Quaternion.Euler(sunEuler);
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.skybox = null;
            if (Cam != null)
            {
                Cam.clearFlags = CameraClearFlags.SolidColor;
                Cam.backgroundColor = sky;
            }
        }
    }
}
