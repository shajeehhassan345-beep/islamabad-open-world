using UnityEngine;
using UnityEngine.EventSystems;
using IslamabadOpenWorld.AI;
using IslamabadOpenWorld.Audio;
using IslamabadOpenWorld.Camera;
using IslamabadOpenWorld.Characters;
using IslamabadOpenWorld.Gameplay;
using IslamabadOpenWorld.UI;
using IslamabadOpenWorld.World;

namespace IslamabadOpenWorld.Core
{
    public class CitySceneBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            GameManager.EnforceLandscapeOrientation();

            if (FindFirstObjectByType<GameManager>() == null)
                new GameObject("GameManager").AddComponent<GameManager>();

            if (FindFirstObjectByType<AudioManager>() == null)
                new GameObject("AudioManager").AddComponent<AudioManager>();

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            // Sun & Weather
            DayNightWeatherSystem weather = FindFirstObjectByType<DayNightWeatherSystem>();
            if (weather == null)
            {
                GameObject wObj = new GameObject("DayNightWeatherSystem");
                weather = wObj.AddComponent<DayNightWeatherSystem>();
            }
            if (weather.sunLight == null)
            {
                Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                foreach (Light l in lights)
                {
                    if (l.type == LightType.Directional) { weather.sunLight = l; break; }
                }
                if (weather.sunLight == null)
                {
                    GameObject sunObj = new GameObject("SunDirectionalLight");
                    Light sun = sunObj.AddComponent<Light>();
                    sun.type = LightType.Directional;
                    sun.shadows = LightShadows.Soft;
                    weather.sunLight = sun;
                }
            }

            // Build Islamabad World
            IslamabadWorldBuilder world = FindFirstObjectByType<IslamabadWorldBuilder>();
            if (world == null)
            {
                world = new GameObject("IslamabadWorld").AddComponent<IslamabadWorldBuilder>();
            }
            world.weatherSystem = weather;
            world.BuildWorldIfNeeded();

            // Main Camera
            UnityEngine.Camera mainCam = UnityEngine.Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<UnityEngine.Camera>();
                camObj.AddComponent<AudioListener>();
            }
            if (mainCam.GetComponent<GTACameraController>() == null)
            {
                mainCam.gameObject.AddComponent<GTACameraController>();
            }

            // Gameplay Systems
            if (FindFirstObjectByType<CharacterSwitchSystem>() == null)
                new GameObject("CharacterSwitchSystem").AddComponent<CharacterSwitchSystem>();

            if (FindFirstObjectByType<TrafficManager>() == null)
                new GameObject("TrafficManager").AddComponent<TrafficManager>();

            if (FindFirstObjectByType<PedestrianManager>() == null)
                new GameObject("PedestrianManager").AddComponent<PedestrianManager>();

            if (FindFirstObjectByType<PoliceWantedSystem>() == null)
                new GameObject("PoliceWantedSystem").AddComponent<PoliceWantedSystem>();

            if (FindFirstObjectByType<MissionSystem>() == null)
                new GameObject("MissionSystem").AddComponent<MissionSystem>();

            if (FindFirstObjectByType<HUDController>() == null)
                new GameObject("HUDController").AddComponent<HUDController>();
        }
    }
}
