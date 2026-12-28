using UnityEngine;
using IslamabadOpenWorld.Characters;
using IslamabadOpenWorld.Core;

namespace IslamabadOpenWorld.Vehicles
{
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        public VehicleSpec Spec { get; private set; }
        public WheelCollider[] WheelColliders { get; private set; }
        public Transform[] WheelMeshes { get; private set; }
        public Transform DriverSeat { get; set; }
        public Transform ExitPoint { get; set; }
        public Transform DriverDoor { get; set; }
        public Renderer PaintRenderer { get; set; }
        public Light[] Headlights { get; set; }
        public Light SirenLightRed { get; set; }
        public Light SirenLightBlue { get; set; }
        public ParticleSystem NitroFlame { get; set; }

        public bool IsPlayerDriven { get; private set; }
        public float CurrentSpeedKmh { get; private set; }
        public int CurrentGear { get; private set; } = 1;
        public float EngineRpmNormalized { get; private set; }
        public float NitroAmount { get; private set; } = 100f;
        public float FuelAmount { get; private set; } = 100f;
        public float Health { get; private set; } = 100f;
        public float SteerInput { get; private set; }
        public bool IsDrifting { get; private set; }
        public bool SirenActive { get; set; }

        // Touch / AI inputs
        public float ThrottleInput { get; set; }
        public float BrakeInput { get; set; }
        public float ExternalSteerInput { get; set; }
        public bool HandbrakeHeld { get; set; }
        public bool NitroHeld { get; set; }

        private Rigidbody rb;
        private bool doorOpen;
        private float doorAngle;
        private float sirenTimer;

        public void Initialize(VehicleSpec spec, WheelCollider[] colliders, Transform[] meshes)
        {
            Spec = spec;
            WheelColliders = colliders;
            WheelMeshes = meshes;

            rb = GetComponent<Rigidbody>();
            rb.mass = spec.mass;
            rb.centerOfMass = new Vector3(0f, -0.38f, 0.08f);
            rb.linearDamping = 0.04f;
            rb.angularDamping = 0.45f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void AssignPlayerDriver(ThirdPersonController driver)
        {
            IsPlayerDriven = true;
            if (Spec != null && Spec.type == VehicleType.PoliceCar)
            {
                SirenActive = true;
            }
        }

        public void ReleasePlayerDriver()
        {
            IsPlayerDriven = false;
            ThrottleInput = 0f;
            BrakeInput = 0f;
            ExternalSteerInput = 0f;
            HandbrakeHeld = false;
            NitroHeld = false;
            SirenActive = false;
        }

        public void SetDriverDoorOpen(bool open)
        {
            doorOpen = open;
        }

        public void SetPaintColor(Color color)
        {
            if (PaintRenderer != null)
            {
                PaintRenderer.material.color = color;
            }
        }

        public void RepairAndRefuel()
        {
            Health = 100f;
            FuelAmount = 100f;
            NitroAmount = 100f;
        }

        public void Refuel()
        {
            FuelAmount = 100f;
        }

        private void Update()
        {
            // Smooth door open/close
            if (DriverDoor != null)
            {
                float target = doorOpen ? -62f : 0f;
                doorAngle = Mathf.Lerp(doorAngle, target, Time.deltaTime * 10f);
                DriverDoor.localRotation = Quaternion.Euler(0f, doorAngle, 0f);
            }

            // Police siren strobe
            if (SirenLightRed != null && SirenLightBlue != null)
            {
                if (SirenActive)
                {
                    sirenTimer += Time.deltaTime * 9f;
                    bool phase = Mathf.Sin(sirenTimer) > 0f;
                    SirenLightRed.enabled = phase;
                    SirenLightBlue.enabled = !phase;
                }
                else
                {
                    SirenLightRed.enabled = false;
                    SirenLightBlue.enabled = false;
                }
            }
        }

        private void FixedUpdate()
        {
            if (rb == null || Spec == null || WheelColliders == null || WheelColliders.Length == 0) return;

            CurrentSpeedKmh = rb.linearVelocity.magnitude * 3.6f;

            float throttle = ThrottleInput;
            float brake = BrakeInput;
            float steer = ExternalSteerInput;
            bool handbrake = HandbrakeHeld;
            bool nitro = NitroHeld;

            if (IsPlayerDriven && (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing))
            {
                // Combine touch inputs with keyboard fallback
                float kbV = Input.GetAxis("Vertical");
                float kbH = Input.GetAxis("Horizontal");
                if (Mathf.Abs(throttle) < 0.01f && Mathf.Abs(brake) < 0.01f)
                {
                    if (kbV > 0.01f) throttle = kbV;
                    else if (kbV < -0.01f) brake = -kbV;
                }
                if (Mathf.Abs(steer) < 0.01f) steer = kbH;
                if (Input.GetKey(KeyCode.Space)) handbrake = true;
                if (Input.GetKey(KeyCode.LeftShift)) nitro = true;
            }

            SteerInput = Mathf.Lerp(SteerInput, Mathf.Clamp(steer, -1f, 1f), Time.fixedDeltaTime * 10f);

            // Speed-sensitive steering to prevent flipping at high speed
            float speedFactor = Mathf.Clamp01(CurrentSpeedKmh / 120f);
            float effectiveMaxSteer = Mathf.Lerp(Spec.maxSteerAngle, Spec.maxSteerAngle * 0.42f, speedFactor);
            float steerAngle = SteerInput * effectiveMaxSteer;

            // Fuel consumption when driving
            if (IsPlayerDriven && throttle > 0.1f)
            {
                FuelAmount = Mathf.Max(0f, FuelAmount - Time.fixedDeltaTime * 0.12f);
            }

            bool hasFuel = !IsPlayerDriven || FuelAmount > 0.5f;
            float forwardVel = Vector3.Dot(rb.linearVelocity, transform.forward);

            // Nitro boost
            bool usingNitro = nitro && NitroAmount > 2f && throttle > 0.1f && hasFuel;
            if (usingNitro)
            {
                NitroAmount = Mathf.Max(0f, NitroAmount - Time.fixedDeltaTime * 28f);
                rb.AddForce(transform.forward * (Spec.mass * 9.5f), ForceMode.Force);
                if (NitroFlame != null && !NitroFlame.isPlaying) NitroFlame.Play();
            }
            else
            {
                NitroAmount = Mathf.Min(100f, NitroAmount + Time.fixedDeltaTime * 5f);
                if (NitroFlame != null && NitroFlame.isPlaying) NitroFlame.Stop();
            }

            float motor = 0f;
            float appliedBrake = 0f;

            if (hasFuel && throttle > 0.05f && CurrentSpeedKmh < Spec.maxSpeedKmh)
            {
                motor = throttle * Spec.motorTorque * (usingNitro ? 1.35f : 1f);
            }

            if (brake > 0.05f)
            {
                if (forwardVel > 1.5f)
                {
                    appliedBrake = brake * Spec.brakeTorque;
                }
                else
                {
                    // Reverse gear
                    motor = -brake * Spec.motorTorque * 0.65f;
                }
            }

            IsDrifting = handbrake && CurrentSpeedKmh > 18f;

            for (int i = 0; i < WheelColliders.Length; i++)
            {
                WheelCollider wc = WheelColliders[i];
                if (wc == null) continue;

                bool isFront = i < (Spec.isThreeWheeler ? 1 : 2);
                if (isFront)
                {
                    wc.steerAngle = steerAngle;
                }

                // Drive wheels (all for SUV/Pickup/Sports, rear/front otherwise)
                wc.motorTorque = motor * (Spec.isThreeWheeler && i == 0 ? 0f : 0.5f);

                if (handbrake && !isFront)
                {
                    wc.brakeTorque = Spec.brakeTorque * 1.4f;
                    WheelFrictionCurve sf = wc.sidewaysFriction;
                    sf.stiffness = 0.72f; // Controlled drift without ice sliding
                    wc.sidewaysFriction = sf;
                }
                else
                {
                    wc.brakeTorque = appliedBrake;
                    WheelFrictionCurve sf = wc.sidewaysFriction;
                    sf.stiffness = 1.65f;
                    wc.sidewaysFriction = sf;
                }

                // Sync wheel mesh
                if (WheelMeshes != null && i < WheelMeshes.Length && WheelMeshes[i] != null)
                {
                    wc.GetWorldPose(out Vector3 pos, out Quaternion rot);
                    WheelMeshes[i].position = pos;
                    WheelMeshes[i].rotation = rot;
                }
            }

            // Anti-roll bars on front & rear axles
            if (!Spec.isThreeWheeler && WheelColliders.Length >= 4)
            {
                ApplyAntiRoll(WheelColliders[0], WheelColliders[1], Spec.antiRollStiffness);
                ApplyAntiRoll(WheelColliders[2], WheelColliders[3], Spec.antiRollStiffness);
            }

            // Gear & RPM calculation
            float speedRatio = Mathf.Clamp01(CurrentSpeedKmh / Spec.maxSpeedKmh);
            CurrentGear = forwardVel < -0.5f ? 0 : Mathf.Clamp(1 + Mathf.FloorToInt(speedRatio * 5f), 1, 5);
            EngineRpmNormalized = Mathf.Clamp01((speedRatio * 5f) % 1f * 0.7f + 0.25f);
        }

        private void ApplyAntiRoll(WheelCollider left, WheelCollider right, float antiRoll)
        {
            float travelL = 1f;
            float travelR = 1f;

            bool groundedL = left.GetGroundHit(out WheelHit hitL);
            if (groundedL)
                travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / left.suspensionDistance;

            bool groundedR = right.GetGroundHit(out WheelHit hitR);
            if (groundedR)
                travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / right.suspensionDistance;

            float antiRollForce = (travelL - travelR) * antiRoll;
            if (groundedL)
                rb.AddForceAtPosition(left.transform.up * -antiRollForce, left.transform.position);
            if (groundedR)
                rb.AddForceAtPosition(right.transform.up * antiRollForce, right.transform.position);
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 9f && IsPlayerDriven)
            {
                float dmg = (impact - 9f) * 1.4f;
                Health = Mathf.Max(0f, Health - dmg);
                Audio.AudioManager.Instance?.PlayCrashSound(Mathf.Clamp01(impact / 25f));
            }
        }
    }
}
