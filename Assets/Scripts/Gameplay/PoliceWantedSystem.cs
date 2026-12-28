using System.Collections.Generic;
using UnityEngine;
using IslamabadOpenWorld.Characters;
using IslamabadOpenWorld.Core;
using IslamabadOpenWorld.Vehicles;

namespace IslamabadOpenWorld.Gameplay
{
    public class PoliceWantedSystem : MonoBehaviour
    {
        public static PoliceWantedSystem Instance { get; private set; }

        private readonly List<VehicleController> activePolice = new List<VehicleController>();
        private float bustedTimer;
        private float cooldownTimer;

        private void Awake()
        {
            Instance = this;
        }

        public void ReportCrime(int addStars)
        {
            if (GameManager.Instance == null) return;
            int next = Mathf.Min(5, GameManager.Instance.WantedLevel + addStars);
            GameManager.Instance.SetWantedLevel(next);
            cooldownTimer = 25f;
            EnsurePoliceUnits(next);
        }

        private void EnsurePoliceUnits(int stars)
        {
            int desired = Mathf.Clamp(stars, 0, 4);
            Transform player = CharacterSwitchSystem.Instance?.ActiveCharacter?.transform;
            if (player == null) return;

            while (activePolice.Count < desired)
            {
                Vector3 offset = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 55f;
                Vector3 spawnPos = player.position + offset;
                spawnPos.y = 0.25f;
                VehicleController cop = VehicleBuilder.CreateVehicle(VehicleType.PoliceCar, spawnPos, Quaternion.LookRotation(player.position - spawnPos));
                cop.SirenActive = true;
                activePolice.Add(cop);
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing) return;

            int stars = GameManager.Instance.WantedLevel;
            if (stars <= 0)
            {
                bustedTimer = 0f;
                return;
            }

            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer <= 0f)
            {
                GameManager.Instance.SetWantedLevel(stars - 1);
                cooldownTimer = 18f;
            }

            ThirdPersonController player = CharacterSwitchSystem.Instance?.ActiveCharacter;
            if (player == null) return;

            bool nearCop = false;
            for (int i = 0; i < activePolice.Count; i++)
            {
                VehicleController cop = activePolice[i];
                if (cop == null || cop.IsPlayerDriven) continue;

                Vector3 toPlayer = player.transform.position - cop.transform.position;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;

                if (dist > 6f)
                {
                    Vector3 dir = toPlayer.normalized;
                    cop.transform.rotation = Quaternion.Slerp(cop.transform.rotation, Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * 4f);
                    cop.transform.position += dir * (Mathf.Min(22f, 12f + stars * 2.5f) * Time.deltaTime);
                }

                if (dist < 7.5f) nearCop = true;
            }

            float playerSpeed = player.IsInVehicle && player.CurrentVehicle != null ? player.CurrentVehicle.CurrentSpeedKmh : 0f;
            if (nearCop && playerSpeed < 8f)
            {
                bustedTimer += Time.deltaTime;
                if (bustedTimer > 2.8f)
                {
                    bustedTimer = 0f;
                    GameManager.Instance.SpendMoney(2000);
                    GameManager.Instance.TriggerBusted();
                }
            }
            else
            {
                bustedTimer = Mathf.Max(0f, bustedTimer - Time.deltaTime);
            }
        }

        public void RespawnAfterWastedOrBusted(bool busted)
        {
            ThirdPersonController player = CharacterSwitchSystem.Instance?.ActiveCharacter;
            if (player != null)
            {
                Vector3 respawn = busted ? new Vector3(-140f, 0.2f, 88f) : new Vector3(-140f, 0.2f, -88f);
                player.TeleportTo(respawn, 90f);
            }
            GameManager.Instance?.HealFull();
            GameManager.Instance?.SetWantedLevel(0);
            GameManager.Instance?.SetGameState(GameState.Playing);
        }
    }
}
