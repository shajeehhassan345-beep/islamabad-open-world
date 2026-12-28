using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IslamabadOpenWorld.Characters;
using IslamabadOpenWorld.Core;

namespace IslamabadOpenWorld.UI
{
    public class MainMenuController : MonoBehaviour
    {
        private UnityEngine.Camera menuCam;
        private GameObject settingsPanel;
        private GameObject charPanel;

        private void Awake()
        {
            GameManager.EnforceLandscapeOrientation();
        }

        private void Start()
        {
            if (FindFirstObjectByType<GameManager>() == null)
            {
                new GameObject("GameManager").AddComponent<GameManager>();
            }
            if (FindFirstObjectByType<Audio.AudioManager>() == null)
            {
                new GameObject("AudioManager").AddComponent<Audio.AudioManager>();
            }
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            menuCam = UnityEngine.Camera.main;
            BuildMenuUI();
        }

        private void Update()
        {
            if (menuCam != null)
            {
                float t = Time.time * 0.25f;
                menuCam.transform.position = new Vector3(Mathf.Sin(t) * 28f, 14f, Mathf.Cos(t) * 28f);
                menuCam.transform.LookAt(Vector3.zero);
            }
        }

        private void BuildMenuUI()
        {
            GameObject canvasObj = new GameObject("MainMenuCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Gradient-style dark panel
            GameObject bg = CreatePanel("MenuBG", canvasObj.transform, Vector2.zero, new Vector2(1920f, 1080f), new Color(0.05f, 0.09f, 0.14f, 0.88f));

            CreateText("Title", bg.transform, new Vector2(0f, 300f), new Vector2(1200f, 100f),
                "ISLAMABAD OPEN WORLD", 68, new Color(1f, 0.84f, 0.20f), TextAnchor.MiddleCenter);
            CreateText("Subtitle", bg.transform, new Vector2(0f, 225f), new Vector2(900f, 50f),
                "Jinnah Avenue • Faisal Mosque • The Centaurus • Rawal Lake", 26, new Color(0.85f, 0.90f, 0.96f), TextAnchor.MiddleCenter);

            CreateButton("PlayBtn", bg.transform, new Vector2(0f, 95f), new Vector2(420f, 84f), "PLAY ISLAMABAD",
                new Color(0.14f, 0.62f, 0.34f, 1f), () =>
                {
                    GameManager.Instance?.SetGameState(GameState.Playing);
                    SceneManager.LoadScene("IslamabadCity");
                });

            CreateButton("CharSelectBtn", bg.transform, new Vector2(0f, -10f), new Vector2(420f, 72f), "SELECT CHARACTER",
                new Color(0.75f, 0.44f, 0.14f, 1f), () => charPanel?.SetActive(true));

            CreateButton("SettingsBtn", bg.transform, new Vector2(0f, -105f), new Vector2(420f, 72f), "GRAPHICS & AUDIO",
                new Color(0.20f, 0.36f, 0.56f, 1f), () => settingsPanel?.SetActive(true));

            CreateText("VersionLabel", bg.transform, new Vector2(0f, -450f), new Vector2(600f, 40f),
                "v1.0.0 • com.shajee.islamabadopenworld", 20, new Color(0.6f, 0.65f, 0.72f), TextAnchor.MiddleCenter);

            BuildCharacterPanel(canvasObj.transform);
            BuildSettingsPanel(canvasObj.transform);
        }

        private void BuildCharacterPanel(Transform parent)
        {
            charPanel = CreatePanel("CharSelectPanel", parent, Vector2.zero, new Vector2(900f, 560f), new Color(0.06f, 0.08f, 0.12f, 0.96f));
            CreateText("CTitle", charPanel.transform, new Vector2(0f, 220f), new Vector2(600f, 50f), "CHOOSE STARTING CHARACTER", 30, Color.white, TextAnchor.MiddleCenter);

            CharacterProfile[] profiles = CharacterProfile.GetAllProfiles();
            for (int i = 0; i < profiles.Length; i++)
            {
                int idx = i;
                float x = (i - 2) * 165f;
                CreateButton($"Char_{profiles[i].displayName}", charPanel.transform, new Vector2(x, 20f), new Vector2(150f, 200f),
                    $"{profiles[i].displayName}\n\n<size=14>{profiles[i].subtitle}</size>", profiles[i].themeColor, () =>
                    {
                        GameManager.Instance?.SetActiveCharacterIndex(idx);
                        charPanel.SetActive(false);
                    });
            }
            CreateButton("CloseChar", charPanel.transform, new Vector2(0f, -200f), new Vector2(200f, 56f), "BACK",
                new Color(0.4f, 0.4f, 0.45f, 1f), () => charPanel.SetActive(false));
            charPanel.SetActive(false);
        }

        private void BuildSettingsPanel(Transform parent)
        {
            settingsPanel = CreatePanel("SettingsPanel", parent, Vector2.zero, new Vector2(760f, 520f), new Color(0.06f, 0.08f, 0.12f, 0.96f));
            CreateText("STitle", settingsPanel.transform, new Vector2(0f, 205f), new Vector2(500f, 50f), "SETTINGS", 32, Color.white, TextAnchor.MiddleCenter);

            CreateButton("LowQ", settingsPanel.transform, new Vector2(-180f, 95f), new Vector2(160f, 56f), "LOW (60FPS)",
                new Color(0.28f, 0.32f, 0.38f, 1f), () => GameManager.Instance?.ApplyGraphicsTier(GraphicsTier.Low));
            CreateButton("MedQ", settingsPanel.transform, new Vector2(0f, 95f), new Vector2(160f, 56f), "MEDIUM",
                new Color(0.22f, 0.46f, 0.62f, 1f), () => GameManager.Instance?.ApplyGraphicsTier(GraphicsTier.Medium));
            CreateButton("HighQ", settingsPanel.transform, new Vector2(180f, 95f), new Vector2(160f, 56f), "HIGH",
                new Color(0.18f, 0.58f, 0.36f, 1f), () => GameManager.Instance?.ApplyGraphicsTier(GraphicsTier.High));

            CreateButton("ResetSave", settingsPanel.transform, new Vector2(0f, -20f), new Vector2(260f, 56f), "RESET SAVE DATA",
                new Color(0.72f, 0.20f, 0.20f, 1f), () => GameManager.Instance?.ResetSave());

            CreateButton("CloseSet", settingsPanel.transform, new Vector2(0f, -185f), new Vector2(200f, 56f), "BACK",
                new Color(0.4f, 0.4f, 0.45f, 1f), () => settingsPanel.SetActive(false));
            settingsPanel.SetActive(false);
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            RectTransform rt = go.GetComponent<RectTransform>();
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

        private static void CreateButton(string name, Transform parent, Vector2 pos, Vector2 size, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreatePanel(name, parent, pos, size, color);
            Button b = go.AddComponent<Button>();
            b.onClick.AddListener(() =>
            {
                Audio.AudioManager.Instance?.PlayUIClick();
                onClick?.Invoke();
            });
            CreateText("Label", go.transform, Vector2.zero, size - new Vector2(12f, 12f), label, 24, Color.white, TextAnchor.MiddleCenter);
        }
    }
}
