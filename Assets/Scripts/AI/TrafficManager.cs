using System.Collections.Generic;
using UnityEngine;
using IslamabadOpenWorld.Characters;
using IslamabadOpenWorld.Vehicles;
using IslamabadOpenWorld.World;

namespace IslamabadOpenWorld.AI
{
    public class TrafficManager : MonoBehaviour
    {
        public static TrafficManager Instance { get; private set; }

        [SerializeField] private int targetActiveVehicles = 18;
        [SerializeField] private float despawnDistance = 240f;

        private readonly List<TrafficAgent> agents = new List<TrafficAgent>();
        private readonly List<TrafficLane> lanes = new List<TrafficLane>();
        private TrafficLightController[] lights;

        private class TrafficLane
        {
            public Vector3 start;
            public Vector3 end;
            public Vector3 dir;
            public float length;
        }

        private class TrafficAgent
        {
            public VehicleController vehicle;
            public TrafficLane lane;
            public float progress;
            public float speed;
            public float honkCooldown;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            BuildLeftHandLanes();
            lights = FindObjectsByType<TrafficLightController>(FindObjectsSortMode.None);
            SpawnPool();
        }

        private void BuildLeftHandLanes()
        {
            // Pakistan = Left-Hand Traffic!
            // Eastbound drives on North/Left side (z + 4.5m); Westbound drives on South/Left side (z - 4.5m)
            float[] roadZ = { -120f, 0f, 120f };
            foreach (float z in roadZ)
            {
                // West -> East (left lane is +Z offset)
                AddLane(new Vector3(-220f, 0.1f, z + 4.2f), new Vector3(220f, 0.1f, z + 4.2f));
                // East -> West (left lane is -Z offset)
                AddLane(new Vector3(220f, 0.1f, z - 4.2f), new Vector3(-220f, 0.1f, z - 4.2f));
            }

            float[] roadX = { -120f, 0f, 120f };
            foreach (float x in roadX)
            {
                // South -> North (left lane is -X offset)
                AddLane(new Vector3(x - 4.2f, 0.1f, -220f), new Vector3(x - 4.2f, 0.1f, 220f));
                // North -> South (left lane is +X offset)
                AddLane(new Vector3(x + 4.2f, 0.1f, 220f), new Vector3(x + 4.2f, 0.1f, -220f));
            }
        }

        private void AddLane(Vector3 start, Vector3 end)
        {
            Vector3 d = end - start;
            lanes.Add(new TrafficLane
            {
                start = start,
                end = end,
                dir = d.normalized,
                length = d.magnitude
            });
        }

        private void SpawnPool()
        {
            VehicleType[] civicPool =
            {
                VehicleType.Sedan, VehicleType.Hatchback, VehicleType.Taxi,
                VehicleType.AutoRickshaw, VehicleType.SUV, VehicleType.Pickup,
                VehicleType.Van, VehicleType.SportsCar
            };

            for (int i = 0; i < targetActiveVehicles; i++)
            {
                TrafficLane lane = lanes[i % lanes.Count];
                float progress = Random.Range(0.05f, 0.95f);
                Vector3 pos = Vector3.Lerp(lane.start, lane.end, progress);
                Quaternion rot = Quaternion.LookRotation(lane.dir, Vector3.up);

                VehicleType t = civicPool[i % civicPool.Length];
                VehicleController vc = VehicleBuilder.CreateVehicle(t, pos, rot);
                agents.Add(new TrafficAgent
                {
                    vehicle = vc,
                    lane = lane,
                    progress = progress,
                    speed = Random.Range(8.5f, 13.5f)
                });
            }
        }

        private void Update()
        {
            Transform playerTf = CharacterSwitchSystem.Instance != null && CharacterSwitchSystem.Instance.ActiveCharacter != null
                ? CharacterSwitchSystem.Instance.ActiveCharacter.transform
                : null;

            float dt = Time.deltaTime;

            for (int i = 0; i < agents.Count; i++)
            {
                TrafficAgent a = agents[i];
                if (a.vehicle == null || a.vehicle.IsPlayerDriven) continue;

                bool shouldStop = false;

                // Check traffic lights near intersections (-120, 0, 120)
                Vector3 pos = a.vehicle.transform.position;
                if (lights != null)
                {
                    for (int l = 0; l < lights.Length; l++)
                    {
                        if (lights[l] == null) continue;
                        float distToLight = Vector3.Distance(pos, lights[l].transform.position);
                        if (distToLight < 15f && distToLight > 6f)
                        {
                            Vector3 toLight = (lights[l].transform.position - pos).normalized;
                            if (Vector3.Dot(a.lane.dir, toLight) > 0.6f && !lights[l].IsGreenForDirection(a.lane.dir))
                            {
                                shouldStop = true;
                                break;
                            }
                        }
                    }
                }

                // Slow down & honk for player
                if (!shouldStop && playerTf != null)
                {
                    Vector3 toPlayer = playerTf.position - pos;
                    float distP = toPlayer.magnitude;
                    if (distP < 10f && Vector3.Dot(a.lane.dir, toPlayer.normalized) > 0.72f)
                    {
                        shouldStop = true;
                        a.honkCooldown -= dt;
                        if (a.honkCooldown <= 0f)
                        {
                            a.honkCooldown = 3.5f;
                            Audio.AudioManager.Instance?.PlayHornSound();
                        }
                    }
                }

                if (shouldStop)
                {
                    a.vehicle.ThrottleInput = 0f;
                    a.vehicle.BrakeInput = 0.8f;
                }
                else
                {
                    a.progress += (a.speed * dt) / a.lane.length;
                    if (a.progress >= 1f)
                    {
                        // Respawn on a new lane out of sight
                        a.lane = lanes[Random.Range(0, lanes.Count)];
                        a.progress = 0f;
                        a.vehicle.transform.SetPositionAndRotation(a.lane.start, Quaternion.LookRotation(a.lane.dir, Vector3.up));
                    }

                    Vector3 targetPos = Vector3.Lerp(a.lane.start, a.lane.end, a.progress);
                    Vector3 moveDir = (targetPos - pos).normalized;
                    a.vehicle.transform.position = Vector3.MoveTowards(pos, targetPos, a.speed * dt);
                    if (moveDir.sqrMagnitude > 0.01f)
                    {
                        a.vehicle.transform.rotation = Quaternion.Slerp(a.vehicle.transform.rotation, Quaternion.LookRotation(moveDir, Vector3.up), dt * 6f);
                    }
                }

                // Distance culling / recycling
                if (playerTf != null && Vector3.Distance(pos, playerTf.position) > despawnDistance)
                {
                    a.progress = Random.Range(0.1f, 0.9f);
                    Vector3 respawnPos = Vector3.Lerp(a.lane.start, a.lane.end, a.progress);
                    if (Vector3.Distance(respawnPos, playerTf.position) < despawnDistance * 0.85f)
                    {
                        a.vehicle.transform.position = respawnPos;
                    }
                }
            }
        }
    }
}
