using UnityEngine;

namespace IslamabadOpenWorld.Characters
{
    public enum IdleActivityType
    {
        CheckingPhone,
        DrinkingChai,
        ObservingView,
        Stretching,
        ReadingNotes
    }

    public enum CharacterId
    {
        Shajee = 0,
        Talha = 1,
        Minhal = 2,
        Anvisha = 3,
        Rija = 4
    }

    [System.Serializable]
    public class CharacterProfile
    {
        public CharacterId id;
        public string displayName;
        public string subtitle;
        public Vector3 spawnPosition;
        public float spawnYaw;
        public IdleActivityType idleActivity;
        public Color themeColor;
        public bool isFemale;

        public static CharacterProfile[] GetAllProfiles()
        {
            return new CharacterProfile[]
            {
                new CharacterProfile
                {
                    id = CharacterId.Shajee,
                    displayName = "Shajee",
                    subtitle = "Blue Area Strategist",
                    spawnPosition = new Vector3(-40f, 0.1f, -20f),
                    spawnYaw = 35f,
                    idleActivity = IdleActivityType.CheckingPhone,
                    themeColor = new Color(0.72f, 0.32f, 0.18f), // Rust-brown
                    isFemale = false
                },
                new CharacterProfile
                {
                    id = CharacterId.Talha,
                    displayName = "Talha",
                    subtitle = "Centaurus Nightrunner",
                    spawnPosition = new Vector3(95f, 0.1f, 35f),
                    spawnYaw = 180f,
                    idleActivity = IdleActivityType.ObservingView,
                    themeColor = new Color(0.18f, 0.20f, 0.24f), // Sleek black
                    isFemale = false
                },
                new CharacterProfile
                {
                    id = CharacterId.Minhal,
                    displayName = "Minhal",
                    subtitle = "Constitution Fixer",
                    spawnPosition = new Vector3(-110f, 0.1f, 95f),
                    spawnYaw = 120f,
                    idleActivity = IdleActivityType.ReadingNotes,
                    themeColor = new Color(0.85f, 0.68f, 0.22f), // Gold accent
                    isFemale = false
                },
                new CharacterProfile
                {
                    id = CharacterId.Anvisha,
                    displayName = "Anvisha",
                    subtitle = "F-7 Tech Architect",
                    spawnPosition = new Vector3(30f, 0.1f, -110f),
                    spawnYaw = 0f,
                    idleActivity = IdleActivityType.DrinkingChai,
                    themeColor = new Color(0.08f, 0.42f, 0.44f), // Dark teal
                    isFemale = true
                },
                new CharacterProfile
                {
                    id = CharacterId.Rija,
                    displayName = "Rija",
                    subtitle = "Rawal Lake Drift Queen",
                    spawnPosition = new Vector3(145f, 0.1f, -85f),
                    spawnYaw = -90f,
                    idleActivity = IdleActivityType.Stretching,
                    themeColor = new Color(0.82f, 0.52f, 0.58f), // Dusty pink
                    isFemale = true
                }
            };
        }
    }
}
