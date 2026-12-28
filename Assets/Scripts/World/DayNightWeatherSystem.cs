using System.Collections.Generic;
using UnityEngine;
using IslamabadOpenWorld.Vehicles;

namespace IslamabadOpenWorld.World
{
    public enum WeatherType
    {
        Clear = 0,
        Cloudy = 1,
        Rain = 2
    }

    public class DayNightWeatherSystem : MonoBehaviour
    {
        public static DayNightWeatherSystem Instance { get; private set; }

        [Header("Cycle Settings")]
        [Tooltip("Full day/night cycle duration in seconds (600s = 10 minutes).")]
        [SerializeField] private float cycleDurationSeconds = 600f;
        [Range(0f, 1f)]
        [SerializeField] private float timeOfDay = 0.34f; // Bright morning daylight (~8:15 AM)

        [Header("References")]
        public Light sunLight;
        public Material roadMaterial;
        public List<Material> emissiveWindowMaterials = new List<Material>();
        public List<Light> streetLights = new List<Light>();

        public WeatherType CurrentWeather { get; private set; } = WeatherType.Clear;
        public bool IsNight => timeOfDay < 0.23f || timeOfDay > 0.78f;

        private ParticleSystem rainParticles;
        private float weatherTimer;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            CreateRainSystem();
            ApplyTimeAndWeather();
        }

        public void SetWeather(WeatherType weather)
        {
            CurrentWeather = weather;
            if (rainParticles != null)
            {
                if (weather == WeatherType.Rain && !rainParticles.isPlaying) rainParticles.Play();
                else if (weather != WeatherType.Rain && rainParticles.isPlaying) rainParticles.Stop();
            }

            if (roadMaterial != null)
            {
                // Wet-road reflections during rain
                roadMaterial.SetFloat("_Smoothness", weather == WeatherType.Rain ? 0.88f : 0.22f);
            }
        }

        public void CycleWeather()
        {
            SetWeather((WeatherType)(((int)CurrentWeather + 1) % 3));
        }

        private void Update()
        {
            timeOfDay = (timeOfDay + Time.deltaTime / Mathf.Max(60f, cycleDurationSeconds)) % 1f;

            // Automatic weather variation every ~90 seconds
            weatherTimer += Time.deltaTime;
            if (weatherTimer > 95f)
            {
                weatherTimer = 0f;
                CycleWeather();
            }

            if (rainParticles != null && UnityEngine.Camera.main != null)
            {
                rainParticles.transform.position = UnityEngine.Camera.main.transform.position + Vector3.up * 14f + UnityEngine.Camera.main.transform.forward * 8f;
            }

            ApplyTimeAndWeather();
        }

        private void ApplyTimeAndWeather()
        {
            // Sun rotation: 0.25 = sunrise, 0.5 = noon, 0.75 = sunset
            float sunAngle = (timeOfDay - 0.25f) * 360f;
            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(sunAngle, 155f, 0f);
                float daylightFactor = Mathf.Clamp01(Mathf.Sin(timeOfDay * Mathf.PI * 2f - Mathf.PI * 0.5f) * 0.5f + 0.5f);

                Color morningSun = new Color(1.0f, 0.94f, 0.82f);
                Color noonSun = new Color(1.0f, 0.98f, 0.93f);
                Color sunsetSun = new Color(1.0f, 0.58f, 0.34f);
                Color moonLight = new Color(0.45f, 0.56f, 0.78f);

                if (IsNight)
                {
                    sunLight.color = moonLight;
                    sunLight.intensity = 0.55f; // Never pitch black
                }
                else
                {
                    Color dayCol = timeOfDay < 0.45f ? Color.Lerp(morningSun, noonSun, (timeOfDay - 0.25f) * 5f)
                                 : timeOfDay > 0.65f ? Color.Lerp(noonSun, sunsetSun, (timeOfDay - 0.65f) * 8f)
                                 : noonSun;
                    sunLight.color = dayCol;
                    sunLight.intensity = CurrentWeather == WeatherType.Clear ? 1.55f :
                                         CurrentWeather == WeatherType.Cloudy ? 1.05f : 0.82f;
                }

                // Ambient lighting (kept readable even at night)
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                if (IsNight)
                {
                    RenderSettings.ambientSkyColor = new Color(0.18f, 0.24f, 0.36f);
                    RenderSettings.ambientEquatorColor = new Color(0.15f, 0.19f, 0.28f);
                    RenderSettings.ambientGroundColor = new Color(0.09f, 0.10f, 0.14f);
                    RenderSettings.fogColor = new Color(0.10f, 0.13f, 0.20f);
                }
                else
                {
                    RenderSettings.ambientSkyColor = CurrentWeather == WeatherType.Rain
                        ? new Color(0.45f, 0.52f, 0.60f)
                        : new Color(0.58f, 0.74f, 0.94f);
                    RenderSettings.ambientEquatorColor = new Color(0.52f, 0.56f, 0.58f);
                    RenderSettings.ambientGroundColor = new Color(0.24f, 0.26f, 0.22f);
                    RenderSettings.fogColor = CurrentWeather == WeatherType.Rain
                        ? new Color(0.48f, 0.54f, 0.60f)
                        : new Color(0.72f, 0.82f, 0.92f);
                }
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = CurrentWeather == WeatherType.Rain ? 0.0045f : 0.0022f;
            }

            // Streetlights & building emissive windows at night
            bool night = IsNight;
            for (int i = 0; i < streetLights.Count; i++)
            {
                if (streetLights[i] != null) streetLights[i].enabled = night;
            }

            for (int i = 0; i < emissiveWindowMaterials.Count; i++)
            {
                Material m = emissiveWindowMaterials[i];
                if (m == null) continue;
                if (night)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Color.white * 1.4f);
                }
                else
                {
                    m.SetColor("_EmissionColor", Color.black);
                }
            }
        }

        private void CreateRainSystem()
        {
            GameObject go = new GameObject("RainParticleSystem");
            go.transform.SetParent(transform, false);
            rainParticles = go.AddComponent<ParticleSystem>();

            var main = rainParticles.main;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 24f;
            main.startSize = 0.08f;
            main.startColor = new Color(0.82f, 0.88f, 0.96f, 0.55f);
            main.maxParticles = 1200;

            var emission = rainParticles.emission;
            emission.rateOverTime = 650f;

            var shape = rainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 1f, 36f);
            shape.rotation = new Vector3(95f, 0f, 0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 6f;

            rainParticles.Stop();
        }
    }
}
