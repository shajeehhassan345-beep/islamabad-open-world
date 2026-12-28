using UnityEngine;
using UnityEngine.UI;
using IslamabadOpenWorld.Camera;
using IslamabadOpenWorld.Characters;
using IslamabadOpenWorld.Core;
using IslamabadOpenWorld.Gameplay;
using IslamabadOpenWorld.Vehicles;
using IslamabadOpenWorld.World;

namespace IslamabadOpenWorld.UI
{
    public class HUDController : MonoBehaviour
    {
        private Text moneyText;
        private Text wantedText;
        private Text missionText;
        private Text speedoText;
        private Text interactText;
        private Image healthFill;
        private Image nitroFill;
        private GameObject interactBtnObj;
        private GameObject onFootGroup;
        private GameObject vehicleGroup;
        private GameObject switchWheelPanel;
        private GameObject pausePanel;
        private GameObject fullMapPanel;
        private GameObject endScreenPanel;
        private Text endScreenTitle;
        private Text endScreenSub;
        private bool endIsBusted;
        private bool endIsMission;

        private VirtualJoystick joystick;
        private TouchHoldButton gasBtn, brakeBtn, steerLeftBtn, steerRightBtn, driftBtn, nitroBtn, sprintBtn;
        private UnityEngine.Camera minimapCam;
        private RectTransform minimapBlip;

        private void Start()
        {
            BuildHUDCanvas();
            SetupMinimapCamera();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnMoneyChanged += OnMoneyChanged;
                GameManager.Instance.OnHealthChanged += OnHealthChanged;
                GameManager.Instance.OnWantedLevelChanged += OnWantedChanged;
                GameManager.Instance.OnGameStateChanged += OnStateChanged;
                OnMoneyChanged(GameManager.Instance.MoneyRs);
                OnHealthChanged(GameManager.Instance.Health, GameManager.Instance.MaxHealth);
                OnWantedChanged(GameManager.Instance.WantedLevel);
            }

            if (MissionSystem.Instance != null)
            {
                MissionSystem.Instance.OnMissionStarted += m =>
                {
                    if (missionText != null) missionText.text = $"{m.title}: {m.description}";
                };
                MissionSystem.Instance.OnMissionCompleted += m =>
                {
                    ShowEndScreen("MISSION PASSED!", $"{m.title}\nReward: Rs {m.rewardRs:N0}  ★★★★★", false, true);
                };
            }
        }

        private void BuildHUDCanvas()
        {
            GameObject canvasObj = new GameObject("HUDCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Top-Right Status Cluster (Money, Wanted Stars, Health, Quick Buttons)
            GameObject statusPanel = CreatePanel("StatusPanel", canvasObj.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-240f, -110f), new Vector2(440f, 180f), new Color(0.06f, 0.08f, 0.12f, 0.72f));

            moneyText = CreateText("MoneyText", statusPanel.transform, new Vector2(0f, 52f), new Vector2(400f, 44f),
                "Rs 25,000", 30, new Color(0.28f, 0.90f, 0.48f), TextAnchor.MiddleRight);
            wantedText = CreateText("WantedText", statusPanel.transform, new Vector2(0f, 14f), new Vector2(400f, 36f),
                "☆☆☆☆☆", 26, new Color(1.0f, 0.80f, 0.16f), TextAnchor.MiddleRight);

            // Health bar
            GameObject hBg = CreatePanel("HealthBG", statusPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -26f), new Vector2(390f, 22f), new Color(0.18f, 0.18f, 0.22f, 0.9f));
            GameObject hFillObj = CreatePanel("HealthFill", hBg.transform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero, new Color(0.86f, 0.22f, 0.24f, 1f));
            healthFill = hFillObj.GetComponent<Image>();
            healthFill.type = Image.Type.Filled;
            healthFill.fillMethod = Image.FillMethod.Horizontal;

            // Top buttons: Pause, Map, Weather, Switch
            CreateActionButton("PauseBtn", statusPanel.transform, new Vector2(-145f, -66f), new Vector2(90f, 40f), "PAUSE",
                new Color(0.22f, 0.26f, 0.34f, 0.95f), () => GameManager.Instance?.SetGameState(GameState.Paused));
            CreateActionButton("MapBtn", statusPanel.transform, new Vector2(-45f, -66f), new Vector2(90f, 40f), "MAP",
                new Color(0.18f, 0.38f, 0.58f, 0.95f), () =>
                {
                    if (fullMapPanel != null) fullMapPanel.SetActive(!fullMapPanel.activeSelf);
                });
            CreateActionButton("WeatherBtn", statusPanel.transform, new Vector2(55f, -66f), new Vector2(95f, 40f), "RAIN",
                new Color(0.20f, 0.44f, 0.46f, 0.95f), () => DayNightWeatherSystem.Instance?.CycleWeather());
            CreateActionButton("SwitchBtn", statusPanel.transform, new Vector2(155f, -66f), new Vector2(95f, 40f), "CHARS",
                new Color(0.75f, 0.42f, 0.14f, 0.95f), () =>
                {
                    if (switchWheelPanel != null) switchWheelPanel.SetActive(!switchWheelPanel.activeSelf);
                });

            // Top-Left Mission Objective Banner
            GameObject missionBox = CreatePanel("MissionBanner", canvasObj.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(310f, -55f), new Vector2(580f, 70f), new Color(0.06f, 0.08f, 0.12f, 0.72f));
            missionText = CreateText("MissionText", missionBox.transform, Vector2.zero, new Vector2(550f, 60f),
                "Explore Islamabad", 22, Color.white, TextAnchor.MiddleLeft);

            // Bottom-Left Circular Minimap
            GameObject mapFrame = CreatePanel("MinimapFrame", canvasObj.transform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(150f, 150f), new Vector2(240f, 240f), new Color(0.08f, 0.10f, 0.14f, 0.92f));
            CreateText("NorthN", mapFrame.transform, new Vector2(0f, 106f), new Vector2(40f, 26f), "N", 20, new Color(1f, 0.82f, 0.18f), TextAnchor.MiddleCenter);

            // On-foot Touch Controls
            onFootGroup = new GameObject("OnFootControls");
            onFootGroup.transform.SetParent(canvasObj.transform, false);
            RectTransform ofRt = onFootGroup.AddComponent<RectTransform>();
            ofRt.anchorMin = Vector2.zero; ofRt.anchorMax = Vector2.one; ofRt.offsetMin = Vector2.zero; ofRt.offsetMax = Vector2.zero;

            GameObject joyBg = CreatePanel("JoystickBG", onFootGroup.transform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(390f, 150f), new Vector2(190f, 190f), new Color(1f, 1f, 1f, 0.16f));
            GameObject joyHandle = CreatePanel("JoystickHandle", joyBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(80f, 80f), new Color(1f, 1f, 1f, 0.55f));
            joystick = joyBg.AddComponent<VirtualJoystick>();
            joystick.background = joyBg.GetComponent<RectTransform>();
            joystick.handle = joyHandle.GetComponent<RectTransform>();

            sprintBtn = CreateHoldButton("SprintBtn", onFootGroup.transform, new Vector2(1f, 0f), new Vector2(-130f, 250f), new Vector2(130f, 90f), "SPRINT", new Color(0.18f, 0.52f, 0.82f, 0.85f));
            CreateActionButton("JumpBtn", onFootGroup.transform, new Vector2(1f, 0f), new Vector2(-280f, 140f), new Vector2(130f, 90f), "JUMP",
                new Color(0.22f, 0.65f, 0.40f, 0.85f), () => CharacterSwitchSystem.Instance?.ActiveCharacter?.RequestJump());

            // Vehicle Multi-Touch Controls
            vehicleGroup = new GameObject("VehicleControls");
            vehicleGroup.transform.SetParent(canvasObj.transform, false);
            RectTransform vRt = vehicleGroup.AddComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero; vRt.anchorMax = Vector2.one; vRt.offsetMin = Vector2.zero; vRt.offsetMax = Vector2.zero;

            steerLeftBtn = CreateHoldButton("SteerLeft", vehicleGroup.transform, new Vector2(0f, 0f), new Vector2(345f, 125f), new Vector2(125f, 110f), "◀", new Color(0.18f, 0.22f, 0.28f, 0.85f));
            steerRightBtn = CreateHoldButton("SteerRight", vehicleGroup.transform, new Vector2(0f, 0f), new Vector2(485f, 125f), new Vector2(125f, 110f), "▶", new Color(0.18f, 0.22f, 0.28f, 0.85f));
            gasBtn = CreateHoldButton("GasBtn", vehicleGroup.transform, new Vector2(1f, 0f), new Vector2(-120f, 130f), new Vector2(140f, 140f), "GAS", new Color(0.16f, 0.66f, 0.34f, 0.88f));
            brakeBtn = CreateHoldButton("BrakeBtn", vehicleGroup.transform, new Vector2(1f, 0f), new Vector2(-280f, 115f), new Vector2(130f, 110f), "BRAKE", new Color(0.78f, 0.20f, 0.22f, 0.88f));
            driftBtn = CreateHoldButton("DriftBtn", vehicleGroup.transform, new Vector2(1f, 0f), new Vector2(-280f, 240f), new Vector2(130f, 80f), "DRIFT", new Color(0.85f, 0.55f, 0.14f, 0.88f));
            nitroBtn = CreateHoldButton("NitroBtn", vehicleGroup.transform, new Vector2(1f, 0f), new Vector2(-120f, 290f), new Vector2(135f, 85f), "NITRO", new Color(0.16f, 0.62f, 0.92f, 0.90f));

            // Speedometer
            GameObject speedoBox = CreatePanel("Speedometer", vehicleGroup.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 85f), new Vector2(310f, 95f), new Color(0.06f, 0.08f, 0.12f, 0.78f));
            speedoText = CreateText("SpeedoText", speedoBox.transform, new Vector2(0f, 12f), new Vector2(290f, 50f),
                "0 km/h | G1", 28, Color.white, TextAnchor.MiddleCenter);
            GameObject nBg = CreatePanel("NitroBG", speedoBox.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -26f), new Vector2(260f, 14f), new Color(0.2f, 0.2f, 0.25f, 0.9f));
            GameObject nFillObj = CreatePanel("NitroFill", nBg.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.16f, 0.72f, 1.0f, 1f));
            nitroFill = nFillObj.GetComponent<Image>();
            nitroFill.type = Image.Type.Filled;
            nitroFill.fillMethod = Image.FillMethod.Horizontal;

            vehicleGroup.SetActive(false);

            // Always-available Car Enter/Exit & CAM buttons
            CreateActionButton("EnterExitBtn", canvasObj.transform, new Vector2(1f, 0f), new Vector2(-120f, 410f), new Vector2(140f, 75f), "CAR / EXIT",
                new Color(0.82f, 0.62f, 0.14f, 0.92f), () => CharacterSwitchSystem.Instance?.ActiveCharacter?.TryEnterOrExitNearestVehicle());
            CreateActionButton("CamBtn", canvasObj.transform, new Vector2(1f, 0f), new Vector2(-280f, 410f), new Vector2(115f, 75f), "CAM",
                new Color(0.25f, 0.30f, 0.38f, 0.90f), () => FindFirstObjectByType<GTACameraController>()?.CycleDistanceMode());

            // Context Interact Prompt
            interactBtnObj = CreateActionButton("InteractBtn", canvasObj.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -180f), new Vector2(460f, 68f), "INTERACT",
                new Color(0.12f, 0.55f, 0.32f, 0.95f), () => InteractableZone.CurrentNearbyZone?.ExecuteInteraction());
            interactText = interactBtnObj.GetComponentInChildren<Text>();
            interactBtnObj.SetActive(false);

            BuildSwitchWheelOverlay(canvasObj.transform);
            BuildPauseOverlay(canvasObj.transform);
            BuildFullMapOverlay(canvasObj.transform);
            BuildEndScreenOverlay(canvasObj.transform);
        }

        private void BuildSwitchWheelOverlay(Transform parent)
        {
            switchWheelPanel = CreatePanel("SwitchWheelOverlay", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 520f), new Color(0.05f, 0.07f, 0.11f, 0.92f));
            CreateText("WheelTitle", switchWheelPanel.transform, new Vector2(0f, 210f), new Vector2(520f, 50f),
                "SELECT CHARACTER (ISLAMABAD)", 28, new Color(1f, 0.82f, 0.18f), TextAnchor.MiddleCenter);

            CharacterProfile[] profiles = CharacterProfile.GetAllProfiles();
            Vector2[] offsets =
            {
                new Vector2(0f, 115f),
                new Vector2(210f, 25f),
                new Vector2(140f, -120f),
                new Vector2(-140f, -120f),
                new Vector2(-210f, 25f)
            };

            for (int i = 0; i < profiles.Length; i++)
            {
                int idx = i;
                CreateActionButton($"WheelChar_{profiles[i].displayName}", switchWheelPanel.transform, offsets[i],
                    new Vector2(200f, 82f), $"{profiles[i].displayName}\n<size=14>{profiles[i].subtitle}</size>",
                    profiles[i].themeColor, () =>
                    {
                        switchWheelPanel.SetActive(false);
                        CharacterSwitchSystem.Instance?.SwitchToCharacter(idx);
                    });
            }

            CreateActionButton("CloseWheel", switchWheelPanel.transform, new Vector2(0f, -210f), new Vector2(160f, 50f), "CLOSE",
                new Color(0.35f, 0.35f, 0.4f, 1f), () => switchWheelPanel.SetActive(false));
            switchWheelPanel.SetActive(false);
        }

        private void BuildPauseOverlay(Transform parent)
        {
            pausePanel = CreatePanel("PauseOverlay", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(540f, 480f), new Color(0.06f, 0.08f, 0.12f, 0.95f));
            CreateText("PauseTitle", pausePanel.transform, new Vector2(0f, 185f), new Vector2(400f, 50f), "PAUSED", 34, Color.white, TextAnchor.MiddleCenter);

            CreateActionButton("ResumeBtn", pausePanel.transform, new Vector2(0f, 100f), new Vector2(320f, 58f), "RESUME GAME",
                new Color(0.16f, 0.62f, 0.34f, 1f), () => GameManager.Instance?.SetGameState(GameState.Playing));
            CreateActionButton("SaveBtn", pausePanel.transform, new Vector2(0f, 25f), new Vector2(320f, 58f), "SAVE PROGRESS",
                new Color(0.18f, 0.46f, 0.72f, 1f), () =>
                {
                    Vector3? p = CharacterSwitchSystem.Instance?.ActiveCharacter?.transform.position;
                    GameManager.Instance?.SaveGame(p);
                });
            CreateActionButton("QualLow", pausePanel.transform, new Vector2(-115f, -55f), new Vector2(105f, 50f), "LOW",
                new Color(0.3f, 0.3f, 0.35f, 1f), () => GameManager.Instance?.ApplyGraphicsTier(GraphicsTier.Low));
            CreateActionButton("QualMed", pausePanel.transform, new Vector2(0f, -55f), new Vector2(105f, 50f), "MED",
                new Color(0.3f, 0.3f, 0.35f, 1f), () => GameManager.Instance?.ApplyGraphicsTier(GraphicsTier.Medium));
            CreateActionButton("QualHigh", pausePanel.transform, new Vector2(115f, -55f), new Vector2(105f, 50f), "HIGH",
                new Color(0.3f, 0.3f, 0.35f, 1f), () => GameManager.Instance?.ApplyGraphicsTier(GraphicsTier.High));
            CreateActionButton("TaxiFareBtn", pausePanel.transform, new Vector2(0f, -135f), new Vector2(320f, 54f), "START TAXI SIDE FARE",
                new Color(0.82f, 0.62f, 0.12f, 1f), () =>
                {
                    GameManager.Instance?.SetGameState(GameState.Playing);
                    MissionSystem.Instance?.StartTaxiSideFare();
                });

            pausePanel.SetActive(false);
        }

        private void BuildFullMapOverlay(Transform parent)
        {
            fullMapPanel = CreatePanel("FullMapOverlay", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(900f, 640f), new Color(0.06f, 0.08f, 0.12f, 0.96f));
            CreateText("MapTitle", fullMapPanel.transform, new Vector2(0f, 270f), new Vector2(700f, 50f),
                "ISLAMABAD CITY MAP & LANDMARK LEGEND", 30, new Color(1f, 0.82f, 0.18f), TextAnchor.MiddleCenter);
            CreateText("MapLegend", fullMapPanel.transform, new Vector2(0f, 0f), new Vector2(780f, 420f),
                "• North: Margalla Hills & Faisal Mosque\n• Center: Jinnah Avenue, Blue Area & Roundabout\n• East-Center: The Centaurus Mall (3 Towers)\n• West: Constitution Ave, Police HQ & PIMS Hospital\n• South: Kashmir Highway, Sector F-7, Quetta Chai Dhaba & Bank\n• South-East: Rawal Lake Promenade & Sector Garage",
                24, Color.white, TextAnchor.MiddleLeft);
            CreateActionButton("CloseMap", fullMapPanel.transform, new Vector2(0f, -260f), new Vector2(200f, 54f), "CLOSE MAP",
                new Color(0.75f, 0.22f, 0.22f, 1f), () => fullMapPanel.SetActive(false));
            fullMapPanel.SetActive(false);
        }

        private void BuildEndScreenOverlay(Transform parent)
        {
            endScreenPanel = CreatePanel("EndScreenOverlay", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 360f), new Color(0.04f, 0.05f, 0.08f, 0.94f));
            endScreenTitle = CreateText("EndTitle", endScreenPanel.transform, new Vector2(0f, 95f), new Vector2(620f, 70f), "WASTED", 48, Color.red, TextAnchor.MiddleCenter);
            endScreenSub = CreateText("EndSub", endScreenPanel.transform, new Vector2(0f, 0f), new Vector2(600f, 90f), "", 24, Color.white, TextAnchor.MiddleCenter);
            CreateActionButton("ContinueEndBtn", endScreenPanel.transform, new Vector2(0f, -110f), new Vector2(260f, 62f), "CONTINUE",
                new Color(0.16f, 0.62f, 0.34f, 1f), () =>
                {
                    endScreenPanel.SetActive(false);
                    if (endIsMission)
                    {
                        GameManager.Instance?.SetGameState(GameState.Playing);
                        MissionSystem.Instance?.AdvanceToNextMission();
                    }
                    else
                    {
                        PoliceWantedSystem.Instance?.RespawnAfterWastedOrBusted(endIsBusted);
                    }
                });
            endScreenPanel.SetActive(false);
        }

        private void ShowEndScreen(string title, string sub, bool busted, bool mission)
        {
            if (endScreenPanel == null) return;
            endIsBusted = busted;
            endIsMission = mission;
            endScreenTitle.text = title;
            endScreenTitle.color = mission ? new Color(1f, 0.82f, 0.18f) : (busted ? new Color(0.35f, 0.65f, 1f) : new Color(0.92f, 0.22f, 0.22f));
            endScreenSub.text = sub;
            endScreenPanel.SetActive(true);
        }

        private void SetupMinimapCamera()
        {
            GameObject camObj = new GameObject("MinimapCamera");
            minimapCam = camObj.AddComponent<UnityEngine.Camera>();
            minimapCam.orthographic = true;
            minimapCam.orthographicSize = 75f;
            minimapCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            minimapCam.clearFlags = CameraClearFlags.SolidColor;
            minimapCam.backgroundColor = new Color(0.12f, 0.16f, 0.14f);

            RenderTexture rt = new RenderTexture(256, 256, 16);
            minimapCam.targetTexture = rt;

            Transform frame = transform.Find("HUDCanvas/MinimapFrame");
            if (frame != null)
            {
                GameObject rawObj = new GameObject("MinimapImage");
                rawObj.transform.SetParent(frame, false);
                RawImage raw = rawObj.AddComponent<RawImage>();
                raw.texture = rt;
                RectTransform rrt = raw.GetComponent<RectTransform>();
                rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
                rrt.offsetMin = new Vector2(10f, 10f); rrt.offsetMax = new Vector2(-10f, -10f);
            }
        }

        private void Update()
        {
            ThirdPersonController player = CharacterSwitchSystem.Instance?.ActiveCharacter;
            if (player == null) return;

            // Update minimap camera position
            if (minimapCam != null)
            {
                minimapCam.transform.position = player.transform.position + Vector3.up * 130f;
            }

            // Route multi-touch inputs
            bool inCar = player.IsInVehicle && player.CurrentVehicle != null;
            if (onFootGroup != null) onFootGroup.SetActive(!inCar);
            if (vehicleGroup != null) vehicleGroup.SetActive(inCar);

            if (!inCar)
            {
                player.MoveInput = joystick != null ? joystick.Value : Vector2.zero;
                player.SprintHeld = sprintBtn != null && sprintBtn.IsHeld;
            }
            else
            {
                VehicleController vc = player.CurrentVehicle;
                vc.ThrottleInput = gasBtn != null && gasBtn.IsHeld ? 1f : 0f;
                vc.BrakeInput = brakeBtn != null && brakeBtn.IsHeld ? 1f : 0f;
                float steer = 0f;
                if (steerLeftBtn != null && steerLeftBtn.IsHeld) steer -= 1f;
                if (steerRightBtn != null && steerRightBtn.IsHeld) steer += 1f;
                vc.ExternalSteerInput = steer;
                vc.HandbrakeHeld = driftBtn != null && driftBtn.IsHeld;
                vc.NitroHeld = nitroBtn != null && nitroBtn.IsHeld;

                if (speedoText != null)
                {
                    string gear = vc.CurrentGear == 0 ? "R" : $"G{vc.CurrentGear}";
                    speedoText.text = $"{Mathf.RoundToInt(vc.CurrentSpeedKmh)} km/h | {gear}";
                }
                if (nitroFill != null) nitroFill.fillAmount = vc.NitroAmount / 100f;
            }

            // Context Interact button
            if (interactBtnObj != null)
            {
                bool hasZone = InteractableZone.CurrentNearbyZone != null;
                interactBtnObj.SetActive(hasZone);
                if (hasZone && interactText != null)
                {
                    interactText.text = InteractableZone.CurrentNearbyZone.promptText;
                }
            }
        }

        private void OnMoneyChanged(int rs)
        {
            if (moneyText != null) moneyText.text = $"Rs {rs:N0}";
        }

        private void OnHealthChanged(float hp, float max)
        {
            if (healthFill != null) healthFill.fillAmount = Mathf.Clamp01(hp / Mathf.Max(1f, max));
        }

        private void OnWantedChanged(int stars)
        {
            if (wantedText == null) return;
            string s = "";
            for (int i = 0; i < 5; i++) s += i < stars ? "★" : "☆";
            wantedText.text = s;
        }

        private void OnStateChanged(GameState state)
        {
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (state == GameState.Wasted) ShowEndScreen("WASTED", "Respawning at PIMS Hospital...", false, false);
            else if (state == GameState.Busted) ShowEndScreen("BUSTED", "Fined Rs 2,000 at Islamabad Police HQ", true, false);
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static Text CreateText(string name, Transform parent, Vector2 pos, Vector2 size, string content, int fontSize, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = content;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.supportRichText = true;
            RectTransform rt = t.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return t;
        }

        private static GameObject CreateActionButton(string name, Transform parent, Vector2 pos, Vector2 size, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            return CreateActionButton(name, parent, new Vector2(0.5f, 0.5f), pos, size, label, color, onClick);
        }

        private static GameObject CreateActionButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreatePanel(name, parent, anchor, anchor, pos, size, color);
            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                Audio.AudioManager.Instance?.PlayUIClick();
                onClick?.Invoke();
            });
            CreateText("Label", go.transform, Vector2.zero, size - new Vector2(8f, 8f), label, 20, Color.white, TextAnchor.MiddleCenter);
            return go;
        }

        private static TouchHoldButton CreateHoldButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color color)
        {
            GameObject go = CreatePanel(name, parent, anchor, anchor, pos, size, color);
            CreateText("Label", go.transform, Vector2.zero, size - new Vector2(8f, 8f), label, 22, Color.white, TextAnchor.MiddleCenter);
            return go.AddComponent<TouchHoldButton>();
        }
    }
}
