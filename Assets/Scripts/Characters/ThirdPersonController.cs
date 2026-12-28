using System.Collections;
using UnityEngine;
using IslamabadOpenWorld.Core;
using IslamabadOpenWorld.Vehicles;

namespace IslamabadOpenWorld.Characters
{
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonController : MonoBehaviour
    {
        [Header("Movement Speeds")]
        [SerializeField] private float walkSpeed = 2.6f;
        [SerializeField] private float runSpeed = 5.4f;
        [SerializeField] private float sprintSpeed = 8.4f;
        [SerializeField] private float turnSmoothSpeed = 12f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -22f;

        public bool IsActivePlayer { get; set; }
        public bool IsInVehicle { get; private set; }
        public VehicleController CurrentVehicle { get; private set; }
        public ProceduralHumanoidRig Rig { get; private set; }

        private CharacterController controller;
        private Vector3 verticalVelocity;
        private bool isTransitioningVehicle;
        private Transform cameraTransform;

        // Touch / Virtual input hooks
        public Vector2 MoveInput { get; set; }
        public bool SprintHeld { get; set; }
        private bool jumpRequested;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.height = 1.78f;
            controller.radius = 0.30f;
            controller.center = new Vector3(0f, 0.89f, 0f);
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 48f;

            Rig = GetComponent<ProceduralHumanoidRig>();
            if (Rig == null) Rig = gameObject.AddComponent<ProceduralHumanoidRig>();
        }

        private void Start()
        {
            if (UnityEngine.Camera.main != null)
            {
                cameraTransform = UnityEngine.Camera.main.transform;
            }
        }

        public void RequestJump()
        {
            jumpRequested = true;
        }

        private void Update()
        {
            if (!IsActivePlayer)
            {
                if (Rig != null && !IsInVehicle)
                {
                    Rig.SetAnimationState(LocomotionAnimState.Idle, 0f);
                }
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if (IsInVehicle)
            {
                if (CurrentVehicle != null && Rig != null)
                {
                    Rig.SetAnimationState(LocomotionAnimState.DrivePose, 0f, CurrentVehicle.SteerInput);
                }
                return;
            }

            if (isTransitioningVehicle) return;

            HandleOnFootMovement();
        }

        private void HandleOnFootMovement()
        {
            if (cameraTransform == null && UnityEngine.Camera.main != null)
            {
                cameraTransform = UnityEngine.Camera.main.transform;
            }

            // Combine touch joystick + keyboard fallback
            float h = MoveInput.x;
            float v = MoveInput.y;
            if (Mathf.Abs(h) < 0.05f && Mathf.Abs(v) < 0.05f)
            {
                h = Input.GetAxisRaw("Horizontal");
                v = Input.GetAxisRaw("Vertical");
            }
            bool sprint = SprintHeld || Input.GetKey(KeyCode.LeftShift);
            if (Input.GetButtonDown("Jump")) jumpRequested = true;

            Vector2 rawInput = new Vector2(h, v);
            float inputMag = Mathf.Clamp01(rawInput.magnitude);

            Vector3 moveDir = Vector3.zero;
            if (inputMag > 0.05f)
            {
                Vector3 camFwd = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
                Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;
                camFwd.y = 0f;
                camRight.y = 0f;
                camFwd.Normalize();
                camRight.Normalize();

                moveDir = (camFwd * rawInput.y + camRight * rawInput.x).normalized;
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSmoothSpeed);
            }

            float targetSpeed = 0f;
            LocomotionAnimState animState = LocomotionAnimState.Idle;

            if (inputMag > 0.05f)
            {
                if (sprint)
                {
                    targetSpeed = sprintSpeed;
                    animState = LocomotionAnimState.Sprint;
                }
                else if (inputMag > 0.55f)
                {
                    targetSpeed = runSpeed;
                    animState = LocomotionAnimState.Run;
                }
                else
                {
                    targetSpeed = walkSpeed;
                    animState = LocomotionAnimState.Walk;
                }
            }

            if (controller.isGrounded && verticalVelocity.y < 0f)
            {
                verticalVelocity.y = -3f;
            }

            if (jumpRequested && controller.isGrounded)
            {
                verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            jumpRequested = false;

            verticalVelocity.y += gravity * Time.deltaTime;

            Vector3 motion = moveDir * targetSpeed + verticalVelocity;
            controller.Move(motion * Time.deltaTime);

            if (!controller.isGrounded)
            {
                animState = LocomotionAnimState.Jump;
            }

            if (Rig != null)
            {
                Rig.SetAnimationState(animState, targetSpeed);
            }
        }

        public void TryEnterOrExitNearestVehicle(float searchRadius = 4.5f)
        {
            if (isTransitioningVehicle) return;

            if (IsInVehicle && CurrentVehicle != null)
            {
                StartCoroutine(ExitVehicleRoutine(CurrentVehicle));
                return;
            }

            VehicleController nearest = FindNearestVehicle(searchRadius);
            if (nearest != null)
            {
                StartCoroutine(EnterVehicleRoutine(nearest));
            }
        }

        private VehicleController FindNearestVehicle(float radius)
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, radius);
            VehicleController best = null;
            float bestDist = float.MaxValue;
            foreach (Collider col in hits)
            {
                VehicleController vc = col.GetComponentInParent<VehicleController>();
                if (vc != null)
                {
                    float d = Vector3.Distance(transform.position, vc.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = vc;
                    }
                }
            }
            return best;
        }

        private IEnumerator EnterVehicleRoutine(VehicleController vehicle)
        {
            isTransitioningVehicle = true;
            controller.enabled = false;

            // Open left-side door (Pakistan RHD driver seat on right, or accessible door)
            vehicle.SetDriverDoorOpen(true);
            Transform seat = vehicle.DriverSeat != null ? vehicle.DriverSeat : vehicle.transform;
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;

            float elapsed = 0f;
            float duration = 0.45f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                transform.position = Vector3.Lerp(startPos, seat.position, t);
                transform.rotation = Quaternion.Slerp(startRot, seat.rotation, t);
                if (Rig != null) Rig.SetAnimationState(LocomotionAnimState.DrivePose, 0f, 0f);
                yield return null;
            }

            transform.SetParent(seat, true);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            vehicle.SetDriverDoorOpen(false);
            vehicle.AssignPlayerDriver(this);
            CurrentVehicle = vehicle;
            IsInVehicle = true;
            isTransitioningVehicle = false;
        }

        private IEnumerator ExitVehicleRoutine(VehicleController vehicle)
        {
            isTransitioningVehicle = true;
            vehicle.ReleasePlayerDriver();
            vehicle.SetDriverDoorOpen(true);

            transform.SetParent(null, true);
            Vector3 exitPos = vehicle.ExitPoint != null
                ? vehicle.ExitPoint.position
                : vehicle.transform.position + vehicle.transform.right * 1.8f;
            exitPos.y = Mathf.Max(0.15f, exitPos.y);

            Vector3 startPos = transform.position;
            float elapsed = 0f;
            float duration = 0.4f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                transform.position = Vector3.Lerp(startPos, exitPos, t);
                yield return null;
            }

            vehicle.SetDriverDoorOpen(false);
            IsInVehicle = false;
            CurrentVehicle = null;
            verticalVelocity = Vector3.zero;
            controller.enabled = true;
            isTransitioningVehicle = false;
        }

        public void TeleportTo(Vector3 pos, float yaw)
        {
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            verticalVelocity = Vector3.zero;
            controller.enabled = wasEnabled;
        }
    }
}
