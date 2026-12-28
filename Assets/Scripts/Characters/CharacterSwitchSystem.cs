using System.Collections;
using UnityEngine;
using IslamabadOpenWorld.Camera;
using IslamabadOpenWorld.Core;

namespace IslamabadOpenWorld.Characters
{
    public class CharacterSwitchSystem : MonoBehaviour
    {
        public static CharacterSwitchSystem Instance { get; private set; }

        public CharacterProfile[] Profiles { get; private set; }
        public ThirdPersonController[] SpawnedCharacters { get; private set; }
        public ThirdPersonController ActiveCharacter { get; private set; }
        public int ActiveIndex { get; private set; }

        private bool isSwitching;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Profiles = CharacterProfile.GetAllProfiles();
            SpawnedCharacters = new ThirdPersonController[Profiles.Length];
        }

        private void Start()
        {
            SpawnAllCharacters();
            int startIdx = GameManager.Instance != null ? GameManager.Instance.CurrentCharacterIndex : 0;
            ActivateImmediate(startIdx);
        }

        private void SpawnAllCharacters()
        {
            for (int i = 0; i < Profiles.Length; i++)
            {
                CharacterProfile p = Profiles[i];
                GameObject go = new GameObject($"Player_{p.displayName}");
                go.tag = "Player";
                go.layer = LayerMask.NameToLayer("Character");
                if (go.layer < 0) go.layer = 0;

                go.transform.position = p.spawnPosition;
                go.transform.rotation = Quaternion.Euler(0f, p.spawnYaw, 0f);

                ThirdPersonController tpc = go.AddComponent<ThirdPersonController>();
                tpc.Rig.BuildCharacterRig(p);
                tpc.IsActivePlayer = false;
                SpawnedCharacters[i] = tpc;
            }
        }

        public void ActivateImmediate(int index)
        {
            index = Mathf.Clamp(index, 0, SpawnedCharacters.Length - 1);
            for (int i = 0; i < SpawnedCharacters.Length; i++)
            {
                if (SpawnedCharacters[i] != null)
                {
                    SpawnedCharacters[i].IsActivePlayer = (i == index);
                }
            }
            ActiveIndex = index;
            ActiveCharacter = SpawnedCharacters[index];
            GameManager.Instance?.SetActiveCharacterIndex(index);

            GTACameraController cam = FindFirstObjectByType<GTACameraController>();
            if (cam != null && ActiveCharacter != null)
            {
                cam.SetFollowTarget(ActiveCharacter.transform, null);
                cam.SnapToTarget();
            }
        }

        public void SwitchToCharacter(int targetIndex)
        {
            if (isSwitching || targetIndex == ActiveIndex) return;
            if (targetIndex < 0 || targetIndex >= SpawnedCharacters.Length) return;
            StartCoroutine(GTASkyZoomSwitchRoutine(targetIndex));
        }

        private IEnumerator GTASkyZoomSwitchRoutine(int targetIndex)
        {
            isSwitching = true;
            GameManager.Instance?.SetGameState(GameState.SwitchingCharacter);

            ThirdPersonController oldChar = ActiveCharacter;
            ThirdPersonController newChar = SpawnedCharacters[targetIndex];
            if (oldChar != null) oldChar.IsActivePlayer = false;

            GTACameraController cam = FindFirstObjectByType<GTACameraController>();
            if (cam != null && oldChar != null && newChar != null)
            {
                cam.SetExternalOverride(true);

                Vector3 startPos = cam.transform.position;
                Vector3 oldSkyPos = oldChar.transform.position + new Vector3(0f, 140f, -25f);
                Vector3 newSkyPos = newChar.transform.position + new Vector3(0f, 140f, -25f);
                Vector3 endPos = newChar.transform.position + new Vector3(0f, 3.2f, -4.5f);

                // Phase 1: Zoom up to sky
                float t = 0f;
                while (t < 0.65f)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, t / 0.65f);
                    cam.transform.position = Vector3.Lerp(startPos, oldSkyPos, k);
                    cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.Euler(78f, 0f, 0f), k);
                    yield return null;
                }

                // Phase 2: Pan across Islamabad skyline
                t = 0f;
                while (t < 0.85f)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, t / 0.85f);
                    cam.transform.position = Vector3.Lerp(oldSkyPos, newSkyPos, k);
                    yield return null;
                }

                // Phase 3: Zoom down to new character
                t = 0f;
                Quaternion targetLook = Quaternion.LookRotation((newChar.transform.position + Vector3.up * 1.4f - endPos).normalized);
                while (t < 0.65f)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, t / 0.65f);
                    cam.transform.position = Vector3.Lerp(newSkyPos, endPos, k);
                    cam.transform.rotation = Quaternion.Slerp(Quaternion.Euler(78f, 0f, 0f), targetLook, k);
                    yield return null;
                }

                cam.SetExternalOverride(false);
            }

            ActiveIndex = targetIndex;
            ActiveCharacter = newChar;
            if (newChar != null) newChar.IsActivePlayer = true;
            GameManager.Instance?.SetActiveCharacterIndex(targetIndex);

            if (cam != null && newChar != null)
            {
                cam.SetFollowTarget(newChar.transform, newChar.IsInVehicle ? newChar.CurrentVehicle : null);
                cam.SnapToTarget();
            }

            GameManager.Instance?.SetGameState(GameState.Playing);
            isSwitching = false;
        }
    }
}
