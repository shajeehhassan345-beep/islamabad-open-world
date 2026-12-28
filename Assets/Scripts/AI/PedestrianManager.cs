using System.Collections.Generic;
using UnityEngine;
using IslamabadOpenWorld.Characters;
using IslamabadOpenWorld.Core;

namespace IslamabadOpenWorld.AI
{
    public class PedestrianManager : MonoBehaviour
    {
        public static PedestrianManager Instance { get; private set; }

        [SerializeField] private int targetPedestrians = 24;

        private readonly List<PedestrianAgent> peds = new List<PedestrianAgent>();

        private class PedestrianAgent
        {
            public GameObject go;
            public ProceduralHumanoidRig rig;
            public Vector3 start;
            public Vector3 end;
            public float progress;
            public float speed;
            public bool forward = true;
            public bool fleeing;
            public float fleeTimer;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            SpawnPedestrians();
        }

        private void SpawnPedestrians()
        {
            // Sidewalks run along avenues at +/- 9.5m from road centerlines (-120, 0, 120)
            float[] sidewalkOffsets = { -129.5f, -110.5f, -9.5f, 9.5f, 110.5f, 129.5f };

            for (int i = 0; i < targetPedestrians; i++)
            {
                bool alongX = (i % 2 == 0);
                float line = sidewalkOffsets[i % sidewalkOffsets.Length];
                Vector3 a = alongX ? new Vector3(-175f, 0.12f, line) : new Vector3(line, 0.12f, -175f);
                Vector3 b = alongX ? new Vector3(175f, 0.12f, line) : new Vector3(line, 0.12f, 175f);

                float prog = Random.Range(0.05f, 0.95f);
                Vector3 spawnPos = Vector3.Lerp(a, b, prog);

                GameObject go = new GameObject($"Pedestrian_{i}");
                go.tag = "Pedestrian";
                go.transform.position = spawnPos;

                ProceduralHumanoidRig rig = go.AddComponent<ProceduralHumanoidRig>();
                CharacterProfile profile = new CharacterProfile
                {
                    id = (CharacterId)(i % 5),
                    displayName = $"Citizen_{i}",
                    idleActivity = IdleActivityType.ObservingView,
                    isFemale = (i % 3 == 0)
                };
                rig.BuildCharacterRig(profile);

                peds.Add(new PedestrianAgent
                {
                    go = go,
                    rig = rig,
                    start = a,
                    end = b,
                    progress = prog,
                    speed = Random.Range(1.35f, 1.85f),
                    forward = (i % 2 == 0)
                });
            }
        }

        private void Update()
        {
            Transform playerTf = CharacterSwitchSystem.Instance != null && CharacterSwitchSystem.Instance.ActiveCharacter != null
                ? CharacterSwitchSystem.Instance.ActiveCharacter.transform
                : null;

            bool highDanger = GameManager.Instance != null && GameManager.Instance.WantedLevel >= 2;
            float dt = Time.deltaTime;

            for (int i = 0; i < peds.Count; i++)
            {
                PedestrianAgent p = peds[i];
                if (p.go == null) continue;

                Vector3 pos = p.go.transform.position;

                // Flee if wanted level is high or player approaches fast in vehicle
                if (playerTf != null && Vector3.Distance(pos, playerTf.position) < 11f && highDanger)
                {
                    p.fleeing = true;
                    p.fleeTimer = 4f;
                }

                if (p.fleeing)
                {
                    p.fleeTimer -= dt;
                    if (p.fleeTimer <= 0f) p.fleeing = false;

                    Vector3 away = playerTf != null ? (pos - playerTf.position).normalized : p.go.transform.forward;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                    p.go.transform.position += away * (4.8f * dt);
                    p.go.transform.rotation = Quaternion.Slerp(p.go.transform.rotation, Quaternion.LookRotation(away, Vector3.up), dt * 8f);
                    p.rig.SetAnimationState(LocomotionAnimState.Run, 4.8f);
                    continue;
                }

                float len = Vector3.Distance(p.start, p.end);
                float delta = (p.speed * dt) / Mathf.Max(1f, len);
                p.progress += p.forward ? delta : -delta;

                if (p.progress >= 1f) { p.progress = 1f; p.forward = false; }
                else if (p.progress <= 0f) { p.progress = 0f; p.forward = true; }

                Vector3 target = Vector3.Lerp(p.start, p.end, p.progress);
                Vector3 dir = (target - pos);
                dir.y = 0f;

                p.go.transform.position = Vector3.MoveTowards(pos, target, p.speed * dt);
                if (dir.sqrMagnitude > 0.0001f)
                {
                    p.go.transform.rotation = Quaternion.Slerp(p.go.transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), dt * 8f);
                }
                p.rig.SetAnimationState(LocomotionAnimState.Walk, p.speed);
            }
        }
    }
}
