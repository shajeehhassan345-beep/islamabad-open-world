using UnityEngine;

namespace IslamabadOpenWorld.World
{
    public enum SignalAxis
    {
        NorthSouth,
        EastWest
    }

    public class TrafficLightController : MonoBehaviour
    {
        public Renderer nsRedRenderer, nsAmberRenderer, nsGreenRenderer;
        public Renderer ewRedRenderer, ewAmberRenderer, ewGreenRenderer;

        public bool IsGreenForDirection(Vector3 forward)
        {
            bool isNS = Mathf.Abs(forward.z) >= Mathf.Abs(forward.x);
            float cycle = Time.time % 24f;
            if (isNS)
            {
                return cycle < 10f; // 0-10s NS Green
            }
            else
            {
                return cycle >= 12f && cycle < 22f; // 12-22s EW Green
            }
        }

        private void Update()
        {
            float cycle = Time.time % 24f;
            bool nsGreen = cycle < 10f;
            bool nsAmber = cycle >= 10f && cycle < 12f;
            bool nsRed = cycle >= 12f;

            bool ewGreen = cycle >= 12f && cycle < 22f;
            bool ewAmber = cycle >= 22f;
            bool ewRed = cycle < 12f;

            SetLamp(nsRedRenderer, nsRed ? Color.red * 2.2f : Color.black);
            SetLamp(nsAmberRenderer, nsAmber ? new Color(1f, 0.65f, 0f) * 2.2f : Color.black);
            SetLamp(nsGreenRenderer, nsGreen ? Color.green * 2.2f : Color.black);

            SetLamp(ewRedRenderer, ewRed ? Color.red * 2.2f : Color.black);
            SetLamp(ewAmberRenderer, ewAmber ? new Color(1f, 0.65f, 0f) * 2.2f : Color.black);
            SetLamp(ewGreenRenderer, ewGreen ? Color.green * 2.2f : Color.black);
        }

        private static void SetLamp(Renderer r, Color emission)
        {
            if (r == null) return;
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor("_EmissionColor", emission);
        }
    }
}
