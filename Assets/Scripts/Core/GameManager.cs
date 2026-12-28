using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IslamabadOpenWorld.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        FullMap,
        Wasted,
        Busted,
        MissionPassed,
        SwitchingCharacter
    }

    public enum GraphicsTier
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    [Serializable]
    public class SaveData
    {
        public int moneyRs = 25000;
        public float health = 100f;
        public int currentCharacterIndex = 0;
        public List<string> completedMissions = new List<string>();
        public int collectiblesFound = 0;
        public int stuntJumpsCompleted = 0;
        public float playerPosX;
        public float playerPosY;
        public float playerPosZ;
        public bool hasSavedPosition = false;
        public int graphicsTier = 1;
        public float musicVolume = 0.65f;
        public float sfxVolume = 0.85f;
        public float cameraSensitivity = 1.0f;
        public int controlLayout = 0; // 0 = Touch Buttons, 1 = Tilt + Buttons
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Player Economy & Status (Shared Across Characters)")]
        [SerializeField] private int moneyRs = 25000;
        [SerializeField] private float health = 100f;
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private int wantedLevel = 0;

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public int MoneyRs => moneyRs;
        public float Health => health;
        public float MaxHealth => maxHealth;
        public int WantedLevel => wantedLevel;
        public int CurrentCharacterIndex { get; private set; } = 0;
        public SaveData Settings { get; private set; } = new SaveData();

        public event Action<int> OnMoneyChanged;
        public event Action<float, float> OnHealthChanged;
        public event Action<int> OnWantedLevelChanged;
        public event Action<GameState> OnGameStateChanged;
        public event Action<int> OnCharacterSwitched;

        private const string SaveKey = "IslamabadOpenWorld_Save_v1";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnforceLandscapeOrientation();
            Application.targetFrameRate = 60;
            LoadGame();
            ApplyGraphicsTier((GraphicsTier)Settings.graphicsTier);
        }

        private void Update()
        {
            // Continuously guard against OS rotation to portrait
            if (Screen.orientation == ScreenOrientation.Portrait ||
                Screen.orientation == ScreenOrientation.PortraitUpsideDown)
            {
                EnforceLandscapeOrientation();
            }
        }

        public static void EnforceLandscapeOrientation()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            if (Screen.orientation != ScreenOrientation.LandscapeLeft &&
                Screen.orientation != ScreenOrientation.LandscapeRight)
            {
                Screen.orientation = ScreenOrientation.LandscapeLeft;
            }
        }

        public void SetGameState(GameState newState)
        {
            CurrentState = newState;
            Time.timeScale = (newState == GameState.Paused || newState == GameState.FullMap) ? 0f : 1f;
            OnGameStateChanged?.Invoke(newState);
        }

        public void AddMoney(int amount)
        {
            moneyRs = Mathf.Max(0, moneyRs + amount);
            OnMoneyChanged?.Invoke(moneyRs);
        }

        public bool SpendMoney(int amount)
        {
            if (moneyRs < amount) return false;
            moneyRs -= amount;
            OnMoneyChanged?.Invoke(moneyRs);
            return true;
        }

        public void SetHealth(float newHealth)
        {
            health = Mathf.Clamp(newHealth, 0f, maxHealth);
            OnHealthChanged?.Invoke(health, maxHealth);
            if (health <= 0f && CurrentState == GameState.Playing)
            {
                TriggerWasted();
            }
        }

        public void TakeDamage(float amount)
        {
            if (CurrentState != GameState.Playing) return;
            SetHealth(health - amount);
        }

        public void HealFull()
        {
            SetHealth(maxHealth);
        }

        public void SetWantedLevel(int stars)
        {
            int clamped = Mathf.Clamp(stars, 0, 5);
            if (clamped == wantedLevel) return;
            wantedLevel = clamped;
            OnWantedLevelChanged?.Invoke(wantedLevel);
        }

        public void TriggerWasted()
        {
            SetWantedLevel(0);
            SetGameState(GameState.Wasted);
        }

        public void TriggerBusted()
        {
            SetWantedLevel(0);
            SetGameState(GameState.Busted);
        }

        public void SetActiveCharacterIndex(int index)
        {
            CurrentCharacterIndex = Mathf.Clamp(index, 0, 4);
            Settings.currentCharacterIndex = CurrentCharacterIndex;
            OnCharacterSwitched?.Invoke(CurrentCharacterIndex);
        }

        public void ApplyGraphicsTier(GraphicsTier tier)
        {
            Settings.graphicsTier = (int)tier;
            QualitySettings.SetQualityLevel((int)tier, true);

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                switch (tier)
                {
                    case GraphicsTier.Low:
                        urp.renderScale = 0.75f;
                        urp.msaaSampleCount = 1;
                        urp.shadowDistance = 55f;
                        break;
                    case GraphicsTier.Medium:
                        urp.renderScale = 0.90f;
                        urp.msaaSampleCount = 2;
                        urp.shadowDistance = 95f;
                        break;
                    case GraphicsTier.High:
                        urp.renderScale = 1.0f;
                        urp.msaaSampleCount = 4;
                        urp.shadowDistance = 140f;
                        break;
                }
            }
        }

        public void SaveGame(Vector3? playerPos = null)
        {
            Settings.moneyRs = moneyRs;
            Settings.health = health;
            Settings.currentCharacterIndex = CurrentCharacterIndex;
            if (playerPos.HasValue)
            {
                Settings.playerPosX = playerPos.Value.x;
                Settings.playerPosY = playerPos.Value.y;
                Settings.playerPosZ = playerPos.Value.z;
                Settings.hasSavedPosition = true;
            }
            string json = JsonUtility.ToJson(Settings);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }

        public void LoadGame()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                string json = PlayerPrefs.GetString(SaveKey);
                SaveData loaded = JsonUtility.FromJson<SaveData>(json);
                if (loaded != null)
                {
                    Settings = loaded;
                    moneyRs = loaded.moneyRs;
                    health = loaded.health > 0 ? loaded.health : maxHealth;
                    CurrentCharacterIndex = Mathf.Clamp(loaded.currentCharacterIndex, 0, 4);
                }
            }
            OnMoneyChanged?.Invoke(moneyRs);
            OnHealthChanged?.Invoke(health, maxHealth);
            OnWantedLevelChanged?.Invoke(wantedLevel);
        }

        public void ResetSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            Settings = new SaveData();
            moneyRs = Settings.moneyRs;
            health = maxHealth;
            CurrentCharacterIndex = 0;
            wantedLevel = 0;
            OnMoneyChanged?.Invoke(moneyRs);
            OnHealthChanged?.Invoke(health, maxHealth);
            OnWantedLevelChanged?.Invoke(wantedLevel);
        }
    }
}
