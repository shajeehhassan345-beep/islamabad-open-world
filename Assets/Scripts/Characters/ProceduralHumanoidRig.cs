using UnityEngine;

namespace IslamabadOpenWorld.Characters
{
    public enum LocomotionAnimState
    {
        Idle,
        Walk,
        Run,
        Sprint,
        Jump,
        EnterCar,
        ExitCar,
        DrivePose
    }

    /// <summary>
    /// Builds a realistic 7.5-heads-tall articulated humanoid rig with character-specific
    /// clothing, hair, glasses/hijab/saree/bangles, and drives smooth procedural skeletal
    /// animation with zero T-pose and speed-matched stride (no foot sliding).
    /// </summary>
    public class ProceduralHumanoidRig : MonoBehaviour
    {
        public Transform Pelvis { get; private set; }
        public Transform Spine { get; private set; }
        public Transform Chest { get; private set; }
        public Transform Head { get; private set; }
        public Transform UpperArmL { get; private set; }
        public Transform ForearmL { get; private set; }
        public Transform UpperArmR { get; private set; }
        public Transform ForearmR { get; private set; }
        public Transform ThighL { get; private set; }
        public Transform ShinL { get; private set; }
        public Transform FootL { get; private set; }
        public Transform ThighR { get; private set; }
        public Transform ShinR { get; private set; }
        public Transform FootR { get; private set; }

        private LocomotionAnimState currentState = LocomotionAnimState.Idle;
        private IdleActivityType idleActivity = IdleActivityType.CheckingPhone;
        private float stridePhase;
        private float blendTimer;
        private float currentSpeed;
        private float steerInput;

        private static Material CreatePBRMat(Color color, float metallic = 0f, float smoothness = 0.35f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = color;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        public void BuildCharacterRig(CharacterProfile profile)
        {
            idleActivity = profile.idleActivity;
            foreach (Transform child in transform)
            {
                Destroy(child.gameObject);
            }

            // 7.5-heads-tall proportions (total height ~ 1.78m)
            Color skinTone = profile.isFemale
                ? new Color(0.76f, 0.58f, 0.45f)
                : new Color(0.68f, 0.50f, 0.38f);
            Material skinMat = CreatePBRMat(skinTone, 0f, 0.38f);
            Material hairMat = CreatePBRMat(new Color(0.08f, 0.06f, 0.05f), 0.05f, 0.45f);
            Material shoeMat = CreatePBRMat(new Color(0.10f, 0.08f, 0.07f), 0.1f, 0.55f);

            // Outfit materials per character
            Material jacketMat, shirtMat, pantsMat, accentMat;
            GetOutfitMaterials(profile.id, out jacketMat, out shirtMat, out pantsMat, out accentMat);

            Pelvis = CreateJoint("Pelvis", transform, new Vector3(0f, 0.94f, 0f));
            CreatePart("PelvisMesh", Pelvis, PrimitiveType.Capsule, new Vector3(0f, 0.02f, 0f),
                new Vector3(0.28f, 0.12f, 0.20f), pantsMat);

            Spine = CreateJoint("Spine", Pelvis, new Vector3(0f, 0.10f, 0f));
            CreatePart("WaistMesh", Spine, PrimitiveType.Capsule, new Vector3(0f, 0.11f, 0f),
                new Vector3(0.26f, 0.14f, 0.19f), profile.isFemale ? jacketMat : shirtMat);

            Chest = CreateJoint("Chest", Spine, new Vector3(0f, 0.22f, 0f));
            CreatePart("TorsoMesh", Chest, PrimitiveType.Capsule, new Vector3(0f, 0.13f, 0f),
                new Vector3(profile.isFemale ? 0.29f : 0.34f, 0.18f, 0.21f), jacketMat);

            // Tie / Collar / Gold buttons / Saree pallu
            if (profile.id == CharacterId.Shajee)
            {
                // White shirt V + patterned tie
                CreatePart("ShirtV", Chest, PrimitiveType.Cube, new Vector3(0f, 0.18f, 0.095f),
                    new Vector3(0.09f, 0.16f, 0.03f), shirtMat);
                CreatePart("Tie", Chest, PrimitiveType.Cube, new Vector3(0f, 0.13f, 0.11f),
                    new Vector3(0.04f, 0.20f, 0.02f), accentMat);
            }
            else if (profile.id == CharacterId.Talha)
            {
                // White open-collar shirt
                CreatePart("OpenCollar", Chest, PrimitiveType.Cube, new Vector3(0f, 0.20f, 0.095f),
                    new Vector3(0.11f, 0.14f, 0.03f), shirtMat);
            }
            else if (profile.id == CharacterId.Minhal)
            {
                // Double-breasted gold buttons
                for (int r = 0; r < 3; r++)
                {
                    CreatePart($"GoldBtnL_{r}", Chest, PrimitiveType.Sphere, new Vector3(-0.05f, 0.06f + r * 0.07f, 0.105f),
                        Vector3.one * 0.022f, accentMat);
                    CreatePart($"GoldBtnR_{r}", Chest, PrimitiveType.Sphere, new Vector3(0.05f, 0.06f + r * 0.07f, 0.105f),
                        Vector3.one * 0.022f, accentMat);
                }
            }
            else if (profile.isFemale)
            {
                // Saree diagonal pallu drape
                GameObject pallu = CreatePart("SareePallu", Chest, PrimitiveType.Cube, new Vector3(0.02f, 0.14f, 0.01f),
                    new Vector3(0.16f, 0.34f, 0.23f), accentMat);
                pallu.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
            }

            // Neck & Head (head height ~0.235m -> 1.78 / 0.235 ≈ 7.57 heads)
            Transform neck = CreateJoint("Neck", Chest, new Vector3(0f, 0.29f, 0f));
            CreatePart("NeckMesh", neck, PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f),
                new Vector3(0.09f, 0.055f, 0.09f), skinMat);

            Head = CreateJoint("Head", neck, new Vector3(0f, 0.10f, 0f));
            CreatePart("HeadMesh", Head, PrimitiveType.Sphere, new Vector3(0f, 0.10f, 0f),
                new Vector3(0.18f, 0.235f, 0.20f), skinMat);

            // Facial features (eyes, nose)
            Material eyeMat = CreatePBRMat(new Color(0.05f, 0.05f, 0.05f), 0.1f, 0.8f);
            CreatePart("EyeL", Head, PrimitiveType.Sphere, new Vector3(-0.036f, 0.11f, 0.088f),
                new Vector3(0.022f, 0.015f, 0.015f), eyeMat);
            CreatePart("EyeR", Head, PrimitiveType.Sphere, new Vector3(0.036f, 0.11f, 0.088f),
                new Vector3(0.022f, 0.015f, 0.015f), eyeMat);
            CreatePart("Nose", Head, PrimitiveType.Capsule, new Vector3(0f, 0.09f, 0.098f),
                new Vector3(0.022f, 0.024f, 0.025f), skinMat);

            BuildCharacterHeadgearAndHair(profile, Head, hairMat, accentMat);

            // Arms
            float shoulderX = profile.isFemale ? 0.18f : 0.21f;
            UpperArmL = CreateJoint("UpperArmL", Chest, new Vector3(-shoulderX, 0.24f, 0f));
            CreatePart("UpperArmLMesh", UpperArmL, PrimitiveType.Capsule, new Vector3(0f, -0.13f, 0f),
                new Vector3(0.095f, 0.15f, 0.095f), jacketMat);
            ForearmL = CreateJoint("ForearmL", UpperArmL, new Vector3(0f, -0.27f, 0f));
            CreatePart("ForearmLMesh", ForearmL, PrimitiveType.Capsule, new Vector3(0f, -0.12f, 0f),
                new Vector3(0.082f, 0.135f, 0.082f), profile.id == CharacterId.Rija ? skinMat : jacketMat);
            CreatePart("HandL", ForearmL, PrimitiveType.Sphere, new Vector3(0f, -0.26f, 0f),
                new Vector3(0.065f, 0.085f, 0.045f), skinMat);

            UpperArmR = CreateJoint("UpperArmR", Chest, new Vector3(shoulderX, 0.24f, 0f));
            CreatePart("UpperArmRMesh", UpperArmR, PrimitiveType.Capsule, new Vector3(0f, -0.13f, 0f),
                new Vector3(0.095f, 0.15f, 0.095f), jacketMat);
            ForearmR = CreateJoint("ForearmR", UpperArmR, new Vector3(0f, -0.27f, 0f));
            CreatePart("ForearmRMesh", ForearmR, PrimitiveType.Capsule, new Vector3(0f, -0.12f, 0f),
                new Vector3(0.082f, 0.135f, 0.082f), profile.id == CharacterId.Rija ? skinMat : jacketMat);
            CreatePart("HandR", ForearmR, PrimitiveType.Sphere, new Vector3(0f, -0.26f, 0f),
                new Vector3(0.065f, 0.085f, 0.045f), skinMat);

            if (profile.id == CharacterId.Rija)
            {
                // Gold & dusty-pink bangles on wrists
                Material bangleMat = CreatePBRMat(new Color(0.92f, 0.76f, 0.30f), 0.85f, 0.85f);
                CreatePart("BanglesL", ForearmL, PrimitiveType.Cylinder, new Vector3(0f, -0.20f, 0f),
                    new Vector3(0.092f, 0.025f, 0.092f), bangleMat);
                CreatePart("BanglesR", ForearmR, PrimitiveType.Cylinder, new Vector3(0f, -0.20f, 0f),
                    new Vector3(0.092f, 0.025f, 0.092f), bangleMat);
            }

            // Legs
            float hipX = profile.isFemale ? 0.09f : 0.105f;
            ThighL = CreateJoint("ThighL", Pelvis, new Vector3(-hipX, -0.04f, 0f));
            CreatePart("ThighLMesh", ThighL, PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f),
                new Vector3(0.13f, 0.22f, 0.13f), pantsMat);
            ShinL = CreateJoint("ShinL", ThighL, new Vector3(0f, -0.43f, 0f));
            CreatePart("ShinLMesh", ShinL, PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f),
                new Vector3(0.105f, 0.22f, 0.105f), pantsMat);
            FootL = CreateJoint("FootL", ShinL, new Vector3(0f, -0.43f, 0f));
            CreatePart("FootLMesh", FootL, PrimitiveType.Cube, new Vector3(0f, -0.03f, 0.05f),
                new Vector3(0.095f, 0.065f, 0.22f), shoeMat);

            ThighR = CreateJoint("ThighR", Pelvis, new Vector3(hipX, -0.04f, 0f));
            CreatePart("ThighRMesh", ThighR, PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f),
                new Vector3(0.13f, 0.22f, 0.13f), pantsMat);
            ShinR = CreateJoint("ShinR", ThighR, new Vector3(0f, -0.43f, 0f));
            CreatePart("ShinRMesh", ShinR, PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f),
                new Vector3(0.105f, 0.22f, 0.105f), pantsMat);
            FootR = CreateJoint("FootR", ShinR, new Vector3(0f, -0.43f, 0f));
            CreatePart("FootRMesh", FootR, PrimitiveType.Cube, new Vector3(0f, -0.03f, 0.05f),
                new Vector3(0.095f, 0.065f, 0.22f), shoeMat);

            // Ensure natural idle pose immediately (never T-pose)
            ApplyPose(Time.deltaTime);
        }

        private void GetOutfitMaterials(CharacterId id, out Material jacket, out Material shirt, out Material pants, out Material accent)
        {
            switch (id)
            {
                case CharacterId.Shajee:
                    jacket = CreatePBRMat(new Color(0.55f, 0.25f, 0.14f), 0.05f, 0.28f); // Rust-brown suit
                    shirt = CreatePBRMat(new Color(0.95f, 0.95f, 0.96f), 0.0f, 0.25f);
                    pants = CreatePBRMat(new Color(0.45f, 0.20f, 0.12f), 0.05f, 0.25f);
                    accent = CreatePBRMat(new Color(0.15f, 0.28f, 0.45f), 0.1f, 0.45f); // Patterned tie
                    break;
                case CharacterId.Talha:
                    jacket = CreatePBRMat(new Color(0.10f, 0.10f, 0.12f), 0.08f, 0.35f); // Black suit
                    shirt = CreatePBRMat(new Color(0.96f, 0.96f, 0.97f), 0.0f, 0.25f);
                    pants = CreatePBRMat(new Color(0.09f, 0.09f, 0.11f), 0.08f, 0.32f);
                    accent = CreatePBRMat(new Color(0.15f, 0.15f, 0.18f), 0.7f, 0.85f); // Aviator frame
                    break;
                case CharacterId.Minhal:
                    jacket = CreatePBRMat(new Color(0.08f, 0.08f, 0.10f), 0.10f, 0.36f); // Black double-breasted
                    shirt = CreatePBRMat(new Color(0.07f, 0.07f, 0.08f), 0.05f, 0.30f); // Black shirt
                    pants = CreatePBRMat(new Color(0.08f, 0.08f, 0.10f), 0.10f, 0.34f);
                    accent = CreatePBRMat(new Color(0.90f, 0.72f, 0.22f), 0.90f, 0.85f); // Gold buttons
                    break;
                case CharacterId.Anvisha:
                    jacket = CreatePBRMat(new Color(0.08f, 0.16f, 0.38f), 0.15f, 0.50f); // Navy saree blouse
                    shirt = CreatePBRMat(new Color(0.06f, 0.35f, 0.37f), 0.05f, 0.35f);  // Dark teal hijab
                    pants = CreatePBRMat(new Color(0.09f, 0.18f, 0.42f), 0.15f, 0.48f);  // Navy saree lower
                    accent = CreatePBRMat(new Color(0.85f, 0.70f, 0.35f), 0.45f, 0.65f); // Embroidered gold trim
                    break;
                default: // Rija
                    jacket = CreatePBRMat(new Color(0.82f, 0.54f, 0.60f), 0.25f, 0.65f); // Dusty-pink shimmering saree
                    shirt = CreatePBRMat(new Color(0.86f, 0.60f, 0.65f), 0.30f, 0.70f);
                    pants = CreatePBRMat(new Color(0.78f, 0.50f, 0.56f), 0.25f, 0.65f);
                    accent = CreatePBRMat(new Color(0.92f, 0.75f, 0.55f), 0.50f, 0.75f);
                    break;
            }
        }

        private void BuildCharacterHeadgearAndHair(CharacterProfile profile, Transform head, Material hairMat, Material accentMat)
        {
            Material glassFrame = CreatePBRMat(new Color(0.12f, 0.12f, 0.14f), 0.8f, 0.8f);
            Material glassLens = CreatePBRMat(new Color(0.10f, 0.14f, 0.18f, 0.75f), 0.2f, 0.95f);

            switch (profile.id)
            {
                case CharacterId.Shajee:
                    // Middle-parted dark hair + trimmed beard + rectangular glasses
                    CreatePart("HairL", head, PrimitiveType.Sphere, new Vector3(-0.045f, 0.175f, -0.01f),
                        new Vector3(0.11f, 0.11f, 0.19f), hairMat);
                    CreatePart("HairR", head, PrimitiveType.Sphere, new Vector3(0.045f, 0.175f, -0.01f),
                        new Vector3(0.11f, 0.11f, 0.19f), hairMat);
                    CreatePart("Beard", head, PrimitiveType.Sphere, new Vector3(0f, 0.03f, 0.045f),
                        new Vector3(0.145f, 0.095f, 0.13f), hairMat);
                    CreatePart("GlassesL", head, PrimitiveType.Cube, new Vector3(-0.04f, 0.11f, 0.098f),
                        new Vector3(0.055f, 0.032f, 0.012f), glassFrame);
                    CreatePart("GlassesR", head, PrimitiveType.Cube, new Vector3(0.04f, 0.11f, 0.098f),
                        new Vector3(0.055f, 0.032f, 0.012f), glassFrame);
                    CreatePart("GlassesBridge", head, PrimitiveType.Cube, new Vector3(0f, 0.115f, 0.098f),
                        new Vector3(0.03f, 0.008f, 0.012f), glassFrame);
                    break;

                case CharacterId.Talha:
                    // Swept-back hair + goatee + aviator sunglasses
                    CreatePart("SweptHair", head, PrimitiveType.Sphere, new Vector3(0f, 0.185f, -0.025f),
                        new Vector3(0.185f, 0.11f, 0.21f), hairMat);
                    CreatePart("Goatee", head, PrimitiveType.Capsule, new Vector3(0f, 0.028f, 0.075f),
                        new Vector3(0.05f, 0.04f, 0.045f), hairMat);
                    CreatePart("AviatorL", head, PrimitiveType.Sphere, new Vector3(-0.042f, 0.108f, 0.098f),
                        new Vector3(0.058f, 0.045f, 0.015f), glassLens);
                    CreatePart("AviatorR", head, PrimitiveType.Sphere, new Vector3(0.042f, 0.108f, 0.098f),
                        new Vector3(0.058f, 0.045f, 0.015f), glassLens);
                    CreatePart("AviatorBar", head, PrimitiveType.Cube, new Vector3(0f, 0.125f, 0.098f),
                        new Vector3(0.09f, 0.008f, 0.012f), accentMat);
                    break;

                case CharacterId.Minhal:
                    // Short hair + trimmed beard + round glasses
                    CreatePart("ShortHair", head, PrimitiveType.Sphere, new Vector3(0f, 0.175f, -0.015f),
                        new Vector3(0.185f, 0.10f, 0.20f), hairMat);
                    CreatePart("Beard", head, PrimitiveType.Sphere, new Vector3(0f, 0.03f, 0.045f),
                        new Vector3(0.145f, 0.09f, 0.13f), hairMat);
                    CreatePart("RoundGlassL", head, PrimitiveType.Cylinder, new Vector3(-0.04f, 0.11f, 0.098f),
                        new Vector3(0.045f, 0.006f, 0.045f), glassFrame).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    CreatePart("RoundGlassR", head, PrimitiveType.Cylinder, new Vector3(0.04f, 0.11f, 0.098f),
                        new Vector3(0.045f, 0.006f, 0.045f), glassFrame).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;

                case CharacterId.Anvisha:
                    // Dark teal hijab wrapping head and neck
                    Material hijabMat = CreatePBRMat(new Color(0.06f, 0.35f, 0.37f), 0.05f, 0.35f);
                    CreatePart("HijabWrap", head, PrimitiveType.Sphere, new Vector3(0f, 0.11f, -0.025f),
                        new Vector3(0.225f, 0.25f, 0.23f), hijabMat);
                    CreatePart("HijabDrape", head, PrimitiveType.Cylinder, new Vector3(0f, -0.05f, -0.015f),
                        new Vector3(0.20f, 0.11f, 0.19f), hijabMat);
                    break;

                case CharacterId.Rija:
                    // Dark hair in a low bun
                    CreatePart("HairTop", head, PrimitiveType.Sphere, new Vector3(0f, 0.155f, -0.015f),
                        new Vector3(0.195f, 0.15f, 0.21f), hairMat);
                    CreatePart("LowBun", head, PrimitiveType.Sphere, new Vector3(0f, 0.065f, -0.125f),
                        new Vector3(0.095f, 0.095f, 0.095f), hairMat);
                    break;
            }
        }

        private static Transform CreateJoint(string name, Transform parent, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static GameObject CreatePart(string name, Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        public void SetAnimationState(LocomotionAnimState state, float horizontalSpeed, float steer = 0f)
        {
            currentState = state;
            currentSpeed = horizontalSpeed;
            steerInput = steer;
        }

        private void Update()
        {
            ApplyPose(Time.deltaTime);
        }

        private void ApplyPose(float dt)
        {
            if (Pelvis == null) return;

            float blend = Mathf.Clamp01(dt * 12f);
            float t = Time.time;

            if (currentState == LocomotionAnimState.DrivePose)
            {
                Pelvis.localPosition = Vector3.Lerp(Pelvis.localPosition, new Vector3(0f, 0.56f, 0f), blend);
                Spine.localRotation = Quaternion.Slerp(Spine.localRotation, Quaternion.Euler(-12f, 0f, 0f), blend);
                ThighL.localRotation = Quaternion.Slerp(ThighL.localRotation, Quaternion.Euler(-78f, 0f, 0f), blend);
                ShinL.localRotation = Quaternion.Slerp(ShinL.localRotation, Quaternion.Euler(72f, 0f, 0f), blend);
                ThighR.localRotation = Quaternion.Slerp(ThighR.localRotation, Quaternion.Euler(-78f, 0f, 0f), blend);
                ShinR.localRotation = Quaternion.Slerp(ShinR.localRotation, Quaternion.Euler(72f, 0f, 0f), blend);

                float wheelTurn = steerInput * 22f;
                UpperArmL.localRotation = Quaternion.Slerp(UpperArmL.localRotation, Quaternion.Euler(-60f, 12f, -wheelTurn * 0.25f), blend);
                ForearmL.localRotation = Quaternion.Slerp(ForearmL.localRotation, Quaternion.Euler(-35f, 0f, 0f), blend);
                UpperArmR.localRotation = Quaternion.Slerp(UpperArmR.localRotation, Quaternion.Euler(-60f, -12f, -wheelTurn * 0.25f), blend);
                ForearmR.localRotation = Quaternion.Slerp(ForearmR.localRotation, Quaternion.Euler(-35f, 0f, 0f), blend);
                Head.localRotation = Quaternion.Slerp(Head.localRotation, Quaternion.Euler(4f, steerInput * 12f, 0f), blend);
                return;
            }

            if (currentState == LocomotionAnimState.Jump)
            {
                Pelvis.localPosition = Vector3.Lerp(Pelvis.localPosition, new Vector3(0f, 0.96f, 0f), blend);
                ThighL.localRotation = Quaternion.Slerp(ThighL.localRotation, Quaternion.Euler(-35f, 0f, 0f), blend);
                ShinL.localRotation = Quaternion.Slerp(ShinL.localRotation, Quaternion.Euler(55f, 0f, 0f), blend);
                ThighR.localRotation = Quaternion.Slerp(ThighR.localRotation, Quaternion.Euler(15f, 0f, 0f), blend);
                ShinR.localRotation = Quaternion.Slerp(ShinR.localRotation, Quaternion.Euler(25f, 0f, 0f), blend);
                UpperArmL.localRotation = Quaternion.Slerp(UpperArmL.localRotation, Quaternion.Euler(-50f, 0f, 18f), blend);
                UpperArmR.localRotation = Quaternion.Slerp(UpperArmR.localRotation, Quaternion.Euler(-50f, 0f, -18f), blend);
                return;
            }

            if (currentState == LocomotionAnimState.Walk ||
                currentState == LocomotionAnimState.Run ||
                currentState == LocomotionAnimState.Sprint)
            {
                // Match stride frequency to ground speed to prevent foot sliding
                float strideLength = currentState == LocomotionAnimState.Sprint ? 1.55f : 1.15f;
                float cycleFreq = Mathf.Max(1.2f, currentSpeed / strideLength);
                stridePhase += dt * cycleFreq * Mathf.PI * 2f;

                float swingAmp = currentState == LocomotionAnimState.Sprint ? 46f :
                                 currentState == LocomotionAnimState.Run ? 38f : 26f;
                float armAmp = swingAmp * 0.85f;
                float bob = Mathf.Abs(Mathf.Sin(stridePhase)) * (currentState == LocomotionAnimState.Sprint ? 0.055f : 0.032f);
                float forwardLean = currentState == LocomotionAnimState.Sprint ? 16f :
                                    currentState == LocomotionAnimState.Run ? 10f : 4f;

                float s = Mathf.Sin(stridePhase);
                float c = Mathf.Cos(stridePhase);

                Pelvis.localPosition = Vector3.Lerp(Pelvis.localPosition, new Vector3(0f, 0.94f + bob, 0f), blend);
                Spine.localRotation = Quaternion.Slerp(Spine.localRotation, Quaternion.Euler(forwardLean, s * 4f, 0f), blend);

                ThighL.localRotation = Quaternion.Slerp(ThighL.localRotation, Quaternion.Euler(s * swingAmp, 0f, 0f), blend);
                ShinL.localRotation = Quaternion.Slerp(ShinL.localRotation, Quaternion.Euler(Mathf.Max(0f, -c * 48f), 0f, 0f), blend);

                ThighR.localRotation = Quaternion.Slerp(ThighR.localRotation, Quaternion.Euler(-s * swingAmp, 0f, 0f), blend);
                ShinR.localRotation = Quaternion.Slerp(ShinR.localRotation, Quaternion.Euler(Mathf.Max(0f, c * 48f), 0f, 0f), blend);

                UpperArmL.localRotation = Quaternion.Slerp(UpperArmL.localRotation, Quaternion.Euler(-s * armAmp, 0f, 5f), blend);
                ForearmL.localRotation = Quaternion.Slerp(ForearmL.localRotation, Quaternion.Euler(-28f, 0f, 0f), blend);
                UpperArmR.localRotation = Quaternion.Slerp(UpperArmR.localRotation, Quaternion.Euler(s * armAmp, 0f, -5f), blend);
                ForearmR.localRotation = Quaternion.Slerp(ForearmR.localRotation, Quaternion.Euler(-28f, 0f, 0f), blend);
                Head.localRotation = Quaternion.Slerp(Head.localRotation, Quaternion.Euler(-forwardLean * 0.4f, 0f, 0f), blend);
                return;
            }

            // Natural Idle + character-specific subtle activity (never T-pose)
            float breathe = Mathf.Sin(t * 1.8f) * 0.008f;
            Pelvis.localPosition = Vector3.Lerp(Pelvis.localPosition, new Vector3(0f, 0.94f + breathe, 0f), blend);
            Spine.localRotation = Quaternion.Slerp(Spine.localRotation, Quaternion.Euler(1.5f, Mathf.Sin(t * 0.6f) * 2f, 0f), blend);
            ThighL.localRotation = Quaternion.Slerp(ThighL.localRotation, Quaternion.Euler(-2f, 0f, 2f), blend);
            ShinL.localRotation = Quaternion.Slerp(ShinL.localRotation, Quaternion.Euler(4f, 0f, 0f), blend);
            ThighR.localRotation = Quaternion.Slerp(ThighR.localRotation, Quaternion.Euler(2f, 0f, -2f), blend);
            ShinR.localRotation = Quaternion.Slerp(ShinR.localRotation, Quaternion.Euler(3f, 0f, 0f), blend);

            if (idleActivity == IdleActivityType.CheckingPhone)
            {
                UpperArmR.localRotation = Quaternion.Slerp(UpperArmR.localRotation, Quaternion.Euler(-45f, -15f, -6f), blend);
                ForearmR.localRotation = Quaternion.Slerp(ForearmR.localRotation, Quaternion.Euler(-70f, 0f, 0f), blend);
                UpperArmL.localRotation = Quaternion.Slerp(UpperArmL.localRotation, Quaternion.Euler(4f, 0f, 7f), blend);
                ForearmL.localRotation = Quaternion.Slerp(ForearmL.localRotation, Quaternion.Euler(-14f, 0f, 0f), blend);
                Head.localRotation = Quaternion.Slerp(Head.localRotation, Quaternion.Euler(14f, 6f, 0f), blend);
            }
            else if (idleActivity == IdleActivityType.DrinkingChai)
            {
                float sip = Mathf.Sin(t * 0.8f) > 0.4f ? -58f : -28f;
                UpperArmR.localRotation = Quaternion.Slerp(UpperArmR.localRotation, Quaternion.Euler(sip, -10f, -5f), blend * 0.5f);
                ForearmR.localRotation = Quaternion.Slerp(ForearmR.localRotation, Quaternion.Euler(-65f, 0f, 0f), blend);
                UpperArmL.localRotation = Quaternion.Slerp(UpperArmL.localRotation, Quaternion.Euler(3f, 0f, 6f), blend);
                ForearmL.localRotation = Quaternion.Slerp(ForearmL.localRotation, Quaternion.Euler(-12f, 0f, 0f), blend);
                Head.localRotation = Quaternion.Slerp(Head.localRotation, Quaternion.Euler(5f, Mathf.Sin(t * 0.5f) * 8f, 0f), blend);
            }
            else
            {
                UpperArmL.localRotation = Quaternion.Slerp(UpperArmL.localRotation, Quaternion.Euler(3f, 0f, 7f), blend);
                ForearmL.localRotation = Quaternion.Slerp(ForearmL.localRotation, Quaternion.Euler(-14f, 0f, 0f), blend);
                UpperArmR.localRotation = Quaternion.Slerp(UpperArmR.localRotation, Quaternion.Euler(3f, 0f, -7f), blend);
                ForearmR.localRotation = Quaternion.Slerp(ForearmR.localRotation, Quaternion.Euler(-14f, 0f, 0f), blend);
                Head.localRotation = Quaternion.Slerp(Head.localRotation, Quaternion.Euler(0f, Mathf.Sin(t * 0.7f) * 12f, 0f), blend);
            }
        }
    }
}
