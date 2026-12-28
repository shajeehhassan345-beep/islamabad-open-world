using UnityEngine;
using IslamabadOpenWorld.Characters;
using IslamabadOpenWorld.Core;
using IslamabadOpenWorld.Vehicles;

namespace IslamabadOpenWorld.Gameplay
{
    public enum InteractableType
    {
        PetrolPump,
        Garage,
        Hospital,
        Bank,
        ChaiDhaba,
        PoliceStation
    }

    public class InteractableZone : MonoBehaviour
    {
        public InteractableType type;
        public string promptText;

        public static InteractableZone CurrentNearbyZone { get; private set; }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponentInParent<ThirdPersonController>() != null)
            {
                CurrentNearbyZone = this;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (CurrentNearbyZone == this)
            {
                CurrentNearbyZone = null;
            }
        }

        public void ExecuteInteraction()
        {
            if (GameManager.Instance == null) return;
            ThirdPersonController player = CharacterSwitchSystem.Instance?.ActiveCharacter;
            VehicleController vehicle = player != null ? player.CurrentVehicle : null;

            switch (type)
            {
                case InteractableType.PetrolPump:
                    if (vehicle != null && GameManager.Instance.SpendMoney(300))
                    {
                        vehicle.Refuel();
                    }
                    break;

                case InteractableType.Garage:
                    if (vehicle != null && GameManager.Instance.SpendMoney(1000))
                    {
                        vehicle.RepairAndRefuel();
                        Color[] metallicPalette =
                        {
                            new Color(0.82f, 0.14f, 0.16f),
                            new Color(0.12f, 0.34f, 0.72f),
                            new Color(0.10f, 0.50f, 0.30f),
                            new Color(0.92f, 0.74f, 0.16f),
                            new Color(0.15f, 0.15f, 0.18f)
                        };
                        vehicle.SetPaintColor(metallicPalette[Random.Range(0, metallicPalette.Length)]);
                    }
                    break;

                case InteractableType.Hospital:
                    if (GameManager.Instance.SpendMoney(500))
                    {
                        GameManager.Instance.HealFull();
                    }
                    break;

                case InteractableType.ChaiDhaba:
                    if (GameManager.Instance.SpendMoney(100))
                    {
                        GameManager.Instance.SetHealth(GameManager.Instance.Health + 35f);
                    }
                    break;

                case InteractableType.Bank:
                    GameManager.Instance.AddMoney(1500);
                    break;

                case InteractableType.PoliceStation:
                    MissionSystem.Instance?.StartTaxiSideFare();
                    break;
            }
        }
    }

    public class CollectibleSpin : MonoBehaviour
    {
        private void Update()
        {
            transform.Rotate(0f, 0f, 110f * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponentInParent<ThirdPersonController>() != null)
            {
                GameManager.Instance?.AddMoney(1000);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.Settings.collectiblesFound++;
                }
                Audio.AudioManager.Instance?.PlayUIClick();
                Destroy(gameObject);
            }
        }
    }
}
