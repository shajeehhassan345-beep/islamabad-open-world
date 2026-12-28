using System;
using System.Collections.Generic;
using UnityEngine;
using IslamabadOpenWorld.Characters;
using IslamabadOpenWorld.Core;

namespace IslamabadOpenWorld.Gameplay
{
    [Serializable]
    public class MissionData
    {
        public string id;
        public string title;
        public string description;
        public Vector3 targetPosition;
        public int rewardRs;
        public int starsEarned = 5;
    }

    public class MissionSystem : MonoBehaviour
    {
        public static MissionSystem Instance { get; private set; }

        public List<MissionData> StoryMissions { get; private set; } = new List<MissionData>();
        public MissionData ActiveMission { get; private set; }
        public int CurrentMissionIndex { get; private set; }
        public bool IsSideActivityActive { get; private set; }
        public string SideActivityLabel { get; private set; }

        public event Action<MissionData> OnMissionStarted;
        public event Action<MissionData> OnMissionCompleted;

        private GameObject worldMarker;

        private void Awake()
        {
            Instance = this;
            InitStoryMissions();
        }

        private void Start()
        {
            CreateMarkerVisual();
            StartMission(0);
        }

        private void InitStoryMissions()
        {
            StoryMissions = new List<MissionData>
            {
                new MissionData { id = "M1", title = "Blue Area Briefing", description = "Drive to The Centaurus Mall on Jinnah Avenue.", targetPosition = new Vector3(85f, 0.5f, 22f), rewardRs = 5000 },
                new MissionData { id = "M2", title = "Faisal Mosque Sunrise", description = "Head north to Faisal Mosque against the Margalla Hills.", targetPosition = new Vector3(-55f, 0.5f, 134f), rewardRs = 7500 },
                new MissionData { id = "M3", title = "Margalla Sprint", description = "Race across Margalla Road to Sector F-6.", targetPosition = new Vector3(120f, 0.5f, 120f), rewardRs = 9000 },
                new MissionData { id = "M4", title = "Chai & Circuits", description = "Meet Anvisha at the F-7 Quetta Chai Dhaba.", targetPosition = new Vector3(30f, 0.5f, -92f), rewardRs = 6500 },
                new MissionData { id = "M5", title = "Rawal Lake Drift", description = "Cruise down to Rawal Lake Promenade.", targetPosition = new Vector3(135f, 0.5f, -165f), rewardRs = 10000 },
                new MissionData { id = "M6", title = "PIMS Emergency Run", description = "Deliver urgent supplies to PIMS Hospital.", targetPosition = new Vector3(-140f, 0.5f, -88f), rewardRs = 12000 },
                new MissionData { id = "M7", title = "Jinnah Avenue Escape", description = "Evade the police and reach the Sector Garage!", targetPosition = new Vector3(145f, 0.5f, -38f), rewardRs = 20000 }
            };
        }

        private void CreateMarkerVisual()
        {
            worldMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            worldMarker.name = "MissionWaypointBeacon";
            worldMarker.transform.localScale = new Vector3(4.5f, 18f, 4.5f);
            Destroy(worldMarker.GetComponent<Collider>());

            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            m.color = new Color(1f, 0.82f, 0.12f, 0.45f);
            m.SetFloat("_Surface", 1f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.12f) * 1.8f);
            worldMarker.GetComponent<Renderer>().sharedMaterial = m;
        }

        public void StartMission(int index)
        {
            if (index < 0 || index >= StoryMissions.Count) return;
            CurrentMissionIndex = index;
            ActiveMission = StoryMissions[index];
            IsSideActivityActive = false;

            if (worldMarker != null)
            {
                worldMarker.SetActive(true);
                worldMarker.transform.position = ActiveMission.targetPosition + Vector3.up * 9f;
            }

            if (ActiveMission.id == "M7")
            {
                PoliceWantedSystem.Instance?.ReportCrime(3);
            }

            OnMissionStarted?.Invoke(ActiveMission);
        }

        public void StartTaxiSideFare()
        {
            Vector3[] stops =
            {
                new Vector3(-55f, 0.5f, 134f),
                new Vector3(85f, 0.5f, 22f),
                new Vector3(135f, 0.5f, -165f),
                new Vector3(-140f, 0.5f, -88f)
            };
            Vector3 dest = stops[UnityEngine.Random.Range(0, stops.Length)];
            ActiveMission = new MissionData
            {
                id = "TAXI",
                title = "Islamabad Taxi Fare",
                description = "Drop your passenger at the yellow beacon!",
                targetPosition = dest,
                rewardRs = 2500
            };
            IsSideActivityActive = true;
            SideActivityLabel = "Taxi Fare";
            if (worldMarker != null)
            {
                worldMarker.SetActive(true);
                worldMarker.transform.position = dest + Vector3.up * 9f;
            }
            OnMissionStarted?.Invoke(ActiveMission);
        }

        private void Update()
        {
            if (ActiveMission == null || GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
                return;

            ThirdPersonController player = CharacterSwitchSystem.Instance?.ActiveCharacter;
            if (player == null) return;

            float dist = Vector3.Distance(
                new Vector3(player.transform.position.x, 0f, player.transform.position.z),
                new Vector3(ActiveMission.targetPosition.x, 0f, ActiveMission.targetPosition.z)
            );

            if (dist < 6.5f)
            {
                CompleteCurrentMission();
            }
        }

        private void CompleteCurrentMission()
        {
            MissionData done = ActiveMission;
            ActiveMission = null;
            if (worldMarker != null) worldMarker.SetActive(false);

            GameManager.Instance?.AddMoney(done.rewardRs);
            if (!IsSideActivityActive && GameManager.Instance != null && !GameManager.Instance.Settings.completedMissions.Contains(done.id))
            {
                GameManager.Instance.Settings.completedMissions.Add(done.id);
                GameManager.Instance.SaveGame();
            }
            Audio.AudioManager.Instance?.PlayMissionPassedJingle();
            OnMissionCompleted?.Invoke(done);
        }

        public void AdvanceToNextMission()
        {
            int next = (CurrentMissionIndex + 1) % StoryMissions.Count;
            StartMission(next);
        }
    }
}
