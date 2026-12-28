using UnityEngine;
using IslamabadOpenWorld.Core;
using IslamabadOpenWorld.Vehicles;

namespace IslamabadOpenWorld.Camera
{
    public enum CameraDistanceMode
    {
        Close = 0,
        Far = 1,
        Hood = 2
    }

    public class GTACameraController : MonoBehaviour
    {
        [Header("Follow & Orbit")]
        [SerializeField] private float orbitSensitivity = 0.22f;
        [SerializeField] private float minPitch = -12f;
        [SerializeField] private float maxPitch = 62f;
        [SerializeField] private float positionDamping = 14f;
        [SerializeField] private float collisionRadius = 0.35f;
        [SerializeField] private LayerMask collisionMask = ~0;

        [Header("FOV")]
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float maxDriveFov = 78f;

        public CameraDistanceMode DistanceMode { get; private set; } = CameraDistanceMode.Close;

        private Transform targetTransform;
        private VehicleController targetVehicle;
        private UnityEngine.Camera cam;
        private float yaw;
        private float pitch = 16f;
        private bool externalOverride;
        private Vector3 smoothPivot;

        // Touch drag tracking (right side of screen)
        private int orbitFingerId = -1;
        private Vector2 lastOrbitPos;

        private void Awake()
        {
            cam = GetComponent<UnityEngine.Camera>();
            if (cam == null) cam = gameObject.AddComponent<UnityEngine.Camera>();
        }

        public void SetFollowTarget(Transform target, VehicleController vehicle)
        {
            targetTransform = target;
            targetVehicle = vehicle;
            if (target != null)
            {
                smoothPivot = target.position + Vector3.up * 1.45f;
                yaw = target.eulerAngles.y;
            }
        }

        public void SetExternalOverride(bool active)
        {
            externalOverride = active;
        }

        public void CycleDistanceMode()
        {
            DistanceMode = (CameraDistanceMode)(((int)DistanceMode + 1) % 3);
        }

        public void SnapToTarget()
        {
            if (targetTransform == null) return;
            smoothPivot = targetTransform.position + Vector3.up * 1.45f;
            yaw = targetTransform.eulerAngles.y;
            UpdateCameraTransform(1f);
        }

        private void LateUpdate()
        {
            if (externalOverride || targetTransform == null) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            HandleTouchOrbit();
            UpdateCameraTransform(Time.deltaTime * positionDamping);
        }

        private void HandleTouchOrbit()
        {
            float sens = orbitSensitivity * (GameManager.Instance != null ? GameManager.Instance.Settings.cameraSensitivity : 1f);

            // Multi-touch: use right half of screen for camera orbit without blocking left joystick or buttons
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && t.position.x > Screen.width * 0.45f && orbitFingerId == -1)
                {
                    orbitFingerId = t.fingerId;
                    lastOrbitPos = t.position;
                }
                else if (t.fingerId == orbitFingerId)
                {
                    if (t.phase == TouchPhase.Moved)
                    {
                        Vector2 delta = t.position - lastOrbitPos;
                        yaw += delta.x * sens;
                        pitch = Mathf.Clamp(pitch - delta.y * sens, minPitch, maxPitch);
                        lastOrbitPos = t.position;
                    }
                    else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        orbitFingerId = -1;
                    }
                }
            }

            // Mouse fallback for Editor/PC
            if (Input.touchCount == 0 && Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * 3.5f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.5f, minPitch, maxPitch);
            }
        }

        private void UpdateCameraTransform(float lerpFactor)
        {
            bool inVehicle = targetVehicle != null;
            Transform anchor = inVehicle ? targetVehicle.transform : targetTransform;

            if (inVehicle && DistanceMode == CameraDistanceMode.Hood)
            {
                Vector3 hoodPos = anchor.position + anchor.up * 1.45f + anchor.forward * 0.65f;
                transform.position = hoodPos;
                transform.rotation = Quaternion.LookRotation(anchor.forward, Vector3.up);
                UpdateFov(inVehicle);
                return;
            }

            // Auto-align gently behind moving vehicle when not dragging
            if (inVehicle && orbitFingerId == -1 && targetVehicle.CurrentSpeedKmh > 12f)
            {
                yaw = Mathf.LerpAngle(yaw, anchor.eulerAngles.y, Time.deltaTime * 2.2f);
            }

            Vector3 desiredPivot = anchor.position + Vector3.up * (inVehicle ? 1.55f : 1.45f);
            smoothPivot = Vector3.Lerp(smoothPivot, desiredPivot, Mathf.Clamp01(lerpFactor));

            float dist = inVehicle
                ? (DistanceMode == CameraDistanceMode.Close ? 5.6f : 8.2f)
                : (DistanceMode == CameraDistanceMode.Close ? 3.8f : 5.8f);

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredPos = smoothPivot + rot * new Vector3(0f, 0f, -dist);

            // SphereCast collision check so camera never clips into buildings, cars, or terrain
            Vector3 dir = desiredPos - smoothPivot;
            float maxDist = dir.magnitude;
            if (maxDist > 0.01f)
            {
                if (Physics.SphereCast(smoothPivot, collisionRadius, dir.normalized, out RaycastHit hit, maxDist, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.collider.transform.IsChildOf(anchor))
                    {
                        desiredPos = smoothPivot + dir.normalized * Mathf.Max(0.8f, hit.distance - 0.15f);
                    }
                }
            }

            // Prevent camera from dipping below ground
            if (Physics.Raycast(desiredPos + Vector3.up * 2f, Vector3.down, out RaycastHit groundHit, 5f, collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (desiredPos.y < groundHit.point.y + 0.45f)
                {
                    desiredPos.y = groundHit.point.y + 0.45f;
                }
            }

            transform.position = desiredPos;
            transform.LookAt(smoothPivot);
            UpdateFov(inVehicle);
        }

        private void UpdateFov(bool inVehicle)
        {
            if (cam == null) return;
            float targetFov = baseFov;
            if (inVehicle && targetVehicle != null)
            {
                float speedRatio = Mathf.Clamp01(targetVehicle.CurrentSpeedKmh / 140f);
                targetFov = Mathf.Lerp(baseFov, maxDriveFov, speedRatio);
            }
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * 6f);
        }
    }
}
