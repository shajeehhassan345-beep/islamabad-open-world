using System.Collections.Generic;
using UnityEngine;

namespace IslamabadOpenWorld.Vehicles
{
    public static class VehicleBuilder
    {
        private static Material CreateMat(Color color, float metallic = 0.2f, float smoothness = 0.6f, Color? emission = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = color;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            return mat;
        }

        public static VehicleController CreateVehicle(VehicleType type, Vector3 position, Quaternion rotation, Color? overridePaint = null)
        {
            VehicleSpec spec = VehicleSpec.GetSpec(type);
            Color paint = overridePaint ?? spec.defaultPaint;

            GameObject root = new GameObject($"Vehicle_{spec.displayName}");
            root.tag = type == VehicleType.PoliceCar ? "Police" : "Vehicle";
            int layer = LayerMask.NameToLayer("Vehicle");
            if (layer >= 0) root.layer = layer;
            root.transform.SetPositionAndRotation(position, rotation);

            // Clearcoat metallic car paint
            Material paintMat = CreateMat(paint, 0.45f, 0.88f);
            Material darkTrimMat = CreateMat(new Color(0.10f, 0.10f, 0.12f), 0.15f, 0.35f);
            Material chromeMat = CreateMat(new Color(0.84f, 0.86f, 0.88f), 0.92f, 0.90f);
            Material glassMat = CreateGlassMat();
            Material seatMat = CreateMat(new Color(0.24f, 0.20f, 0.18f), 0.05f, 0.25f);
            Material headlightMat = CreateMat(Color.white, 0f, 0.9f, new Color(1.6f, 1.55f, 1.35f));
            Material taillightMat = CreateMat(Color.red, 0f, 0.8f, new Color(1.4f, 0.1f, 0.1f));
            Material tireMat = CreateMat(new Color(0.08f, 0.08f, 0.09f), 0.02f, 0.22f);
            Material plateMat = CreateMat(new Color(0.95f, 0.95f, 0.95f), 0f, 0.4f);

            float groundClearance = spec.wheelRadius * 0.72f;
            float bodyY = groundClearance + spec.bodySize.y * 0.5f;

            // Main lower body with collider
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "BodyChassis";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, bodyY, 0f);
            body.transform.localScale = spec.bodySize;
            body.GetComponent<Renderer>().sharedMaterial = paintMat;

            // Front & Rear bumpers
            CreateVisualPart("FrontBumper", root.transform, PrimitiveType.Cube,
                new Vector3(0f, groundClearance + 0.18f, spec.bodySize.z * 0.51f),
                new Vector3(spec.bodySize.x * 0.96f, 0.22f, 0.14f), darkTrimMat);
            CreateVisualPart("RearBumper", root.transform, PrimitiveType.Cube,
                new Vector3(0f, groundClearance + 0.18f, -spec.bodySize.z * 0.51f),
                new Vector3(spec.bodySize.x * 0.96f, 0.22f, 0.14f), darkTrimMat);

            // Cabin & Tinted Glass + Interior Seats
            float cabinY = bodyY + spec.bodySize.y * 0.5f + spec.cabinSize.y * 0.5f - 0.04f;
            float cabinZ = type == VehicleType.Pickup ? 0.35f : -0.15f;

            // Interior seats visible through glass
            CreateVisualPart("DriverSeatMesh", root.transform, PrimitiveType.Cube,
                new Vector3(0.35f, bodyY + 0.25f, cabinZ - 0.1f),
                new Vector3(0.45f, 0.55f, 0.45f), seatMat);
            if (!spec.isThreeWheeler)
            {
                CreateVisualPart("PassengerSeatMesh", root.transform, PrimitiveType.Cube,
                    new Vector3(-0.35f, bodyY + 0.25f, cabinZ - 0.1f),
                    new Vector3(0.45f, 0.55f, 0.45f), seatMat);
            }

            // Glass cabin shell + solid roof
            CreateVisualPart("CabinGlass", root.transform, PrimitiveType.Cube,
                new Vector3(0f, cabinY, cabinZ),
                spec.cabinSize, glassMat);
            CreateVisualPart("CabinRoof", root.transform, PrimitiveType.Cube,
                new Vector3(0f, cabinY + spec.cabinSize.y * 0.48f, cabinZ),
                new Vector3(spec.cabinSize.x * 0.98f, 0.08f, spec.cabinSize.z * 0.96f),
                type == VehicleType.AutoRickshaw ? CreateMat(new Color(0.95f, 0.72f, 0.12f), 0.1f, 0.4f) : paintMat);

            // Pakistani Truck-Art stripes on Auto-Rickshaw
            if (type == VehicleType.AutoRickshaw)
            {
                Material artPink = CreateMat(new Color(0.92f, 0.18f, 0.48f), 0.1f, 0.5f);
                Material artCyan = CreateMat(new Color(0.10f, 0.72f, 0.85f), 0.1f, 0.5f);
                CreateVisualPart("TruckArtStripeL", root.transform, PrimitiveType.Cube,
                    new Vector3(-spec.bodySize.x * 0.51f, bodyY, 0f),
                    new Vector3(0.03f, 0.22f, spec.bodySize.z * 0.85f), artPink);
                CreateVisualPart("TruckArtStripeR", root.transform, PrimitiveType.Cube,
                    new Vector3(spec.bodySize.x * 0.51f, bodyY, 0f),
                    new Vector3(0.03f, 0.22f, spec.bodySize.z * 0.85f), artCyan);
            }

            // Taxi roof sign
            if (type == VehicleType.Taxi)
            {
                CreateVisualPart("TaxiSign", root.transform, PrimitiveType.Cube,
                    new Vector3(0f, cabinY + spec.cabinSize.y * 0.58f, cabinZ + 0.2f),
                    new Vector3(0.45f, 0.16f, 0.22f),
                    CreateMat(new Color(1f, 0.9f, 0.3f), 0f, 0.5f, new Color(0.6f, 0.5f, 0.1f)));
            }

            // Side Mirrors
            CreateVisualPart("MirrorL", root.transform, PrimitiveType.Cube,
                new Vector3(-spec.bodySize.x * 0.54f, bodyY + spec.bodySize.y * 0.48f, cabinZ + 0.65f),
                new Vector3(0.16f, 0.10f, 0.12f), darkTrimMat);
            CreateVisualPart("MirrorR", root.transform, PrimitiveType.Cube,
                new Vector3(spec.bodySize.x * 0.54f, bodyY + spec.bodySize.y * 0.48f, cabinZ + 0.65f),
                new Vector3(0.16f, 0.10f, 0.12f), darkTrimMat);

            // Headlights & Taillights
            float lightX = spec.bodySize.x * 0.34f;
            float lightY = bodyY + 0.06f;
            CreateVisualPart("HeadlightL", root.transform, PrimitiveType.Cube,
                new Vector3(-lightX, lightY, spec.bodySize.z * 0.505f),
                new Vector3(0.28f, 0.14f, 0.04f), headlightMat);
            CreateVisualPart("HeadlightR", root.transform, PrimitiveType.Cube,
                new Vector3(lightX, lightY, spec.bodySize.z * 0.505f),
                new Vector3(0.28f, 0.14f, 0.04f), headlightMat);
            CreateVisualPart("TaillightL", root.transform, PrimitiveType.Cube,
                new Vector3(-lightX, lightY, -spec.bodySize.z * 0.505f),
                new Vector3(0.30f, 0.14f, 0.04f), taillightMat);
            CreateVisualPart("TaillightR", root.transform, PrimitiveType.Cube,
                new Vector3(lightX, lightY, -spec.bodySize.z * 0.505f),
                new Vector3(0.30f, 0.14f, 0.04f), taillightMat);

            // Islamabad ICT License Plates
            CreateVisualPart("PlateFront", root.transform, PrimitiveType.Cube,
                new Vector3(0f, groundClearance + 0.22f, spec.bodySize.z * 0.525f),
                new Vector3(0.42f, 0.12f, 0.02f), plateMat);
            CreateVisualPart("PlateRear", root.transform, PrimitiveType.Cube,
                new Vector3(0f, groundClearance + 0.22f, -spec.bodySize.z * 0.525f),
                new Vector3(0.42f, 0.12f, 0.02f), plateMat);

            // Hinged Driver Door (Right-hand drive in Pakistan)
            GameObject doorPivot = new GameObject("DriverDoorPivot");
            doorPivot.transform.SetParent(root.transform, false);
            doorPivot.transform.localPosition = new Vector3(spec.bodySize.x * 0.505f, bodyY, cabinZ + 0.45f);
            CreateVisualPart("DriverDoorPanel", doorPivot.transform, PrimitiveType.Cube,
                new Vector3(0f, 0f, -0.45f),
                new Vector3(0.05f, spec.bodySize.y * 0.85f, 0.90f), paintMat);

            // Driver Seat & Exit Point
            GameObject driverSeat = new GameObject("DriverSeat");
            driverSeat.transform.SetParent(root.transform, false);
            driverSeat.transform.localPosition = new Vector3(spec.isThreeWheeler ? 0f : 0.35f, bodyY - 0.15f, cabinZ);

            GameObject exitPoint = new GameObject("ExitPoint");
            exitPoint.transform.SetParent(root.transform, false);
            exitPoint.transform.localPosition = new Vector3(spec.bodySize.x * 0.92f, 0.15f, cabinZ);

            // Police Car Lightbar
            Light redLight = null, blueLight = null;
            if (type == VehicleType.PoliceCar)
            {
                Material blueBand = CreateMat(new Color(0.08f, 0.24f, 0.58f), 0.2f, 0.6f);
                CreateVisualPart("PoliceStripeL", root.transform, PrimitiveType.Cube,
                    new Vector3(-spec.bodySize.x * 0.505f, bodyY, 0f),
                    new Vector3(0.02f, 0.22f, spec.bodySize.z * 0.88f), blueBand);
                CreateVisualPart("PoliceStripeR", root.transform, PrimitiveType.Cube,
                    new Vector3(spec.bodySize.x * 0.505f, bodyY, 0f),
                    new Vector3(0.02f, 0.22f, spec.bodySize.z * 0.88f), blueBand);

                float barY = cabinY + spec.cabinSize.y * 0.58f;
                CreateVisualPart("SirenBarRed", root.transform, PrimitiveType.Cube,
                    new Vector3(-0.28f, barY, cabinZ), new Vector3(0.42f, 0.12f, 0.24f),
                    CreateMat(Color.red, 0f, 0.8f, Color.red * 2f));
                CreateVisualPart("SirenBarBlue", root.transform, PrimitiveType.Cube,
                    new Vector3(0.28f, barY, cabinZ), new Vector3(0.42f, 0.12f, 0.24f),
                    CreateMat(Color.blue, 0f, 0.8f, Color.blue * 2f));

                redLight = CreatePointLight("PoliceRedLight", root.transform, new Vector3(-0.35f, barY + 0.15f, cabinZ), Color.red, 12f, 2.5f);
                blueLight = CreatePointLight("PoliceBlueLight", root.transform, new Vector3(0.35f, barY + 0.15f, cabinZ), Color.blue, 12f, 2.5f);
            }

            // Headlight SpotLights
            Light hlL = CreateSpotLight("HeadSpotL", root.transform, new Vector3(-lightX, lightY, spec.bodySize.z * 0.53f), new Color(1f, 0.96f, 0.85f));
            Light hlR = CreateSpotLight("HeadSpotR", root.transform, new Vector3(lightX, lightY, spec.bodySize.z * 0.53f), new Color(1f, 0.96f, 0.85f));

            // WheelColliders & Wheel Meshes
            List<WheelCollider> colliders = new List<WheelCollider>();
            List<Transform> meshes = new List<Transform>();

            float wheelX = spec.bodySize.x * 0.48f;
            float frontZ = spec.bodySize.z * 0.33f;
            float rearZ = -spec.bodySize.z * 0.33f;
            float wheelY = spec.wheelRadius + spec.suspensionDistance * 0.45f;

            if (spec.isThreeWheeler)
            {
                AddWheel("WheelF", root.transform, new Vector3(0f, wheelY, frontZ), spec, tireMat, chromeMat, colliders, meshes);
                AddWheel("WheelRL", root.transform, new Vector3(-wheelX, wheelY, rearZ), spec, tireMat, chromeMat, colliders, meshes);
                AddWheel("WheelRR", root.transform, new Vector3(wheelX, wheelY, rearZ), spec, tireMat, chromeMat, colliders, meshes);
            }
            else
            {
                AddWheel("WheelFL", root.transform, new Vector3(-wheelX, wheelY, frontZ), spec, tireMat, chromeMat, colliders, meshes);
                AddWheel("WheelFR", root.transform, new Vector3(wheelX, wheelY, frontZ), spec, tireMat, chromeMat, colliders, meshes);
                AddWheel("WheelRL", root.transform, new Vector3(-wheelX, wheelY, rearZ), spec, tireMat, chromeMat, colliders, meshes);
                AddWheel("WheelRR", root.transform, new Vector3(wheelX, wheelY, rearZ), spec, tireMat, chromeMat, colliders, meshes);
            }

            VehicleController vc = root.AddComponent<VehicleController>();
            vc.DriverSeat = driverSeat.transform;
            vc.ExitPoint = exitPoint.transform;
            vc.DriverDoor = doorPivot.transform;
            vc.PaintRenderer = body.GetComponent<Renderer>();
            vc.Headlights = new[] { hlL, hlR };
            vc.SirenLightRed = redLight;
            vc.SirenLightBlue = blueLight;
            vc.Initialize(spec, colliders.ToArray(), meshes.ToArray());

            return vc;
        }

        private static void AddWheel(string name, Transform parent, Vector3 localPos, VehicleSpec spec,
            Material tireMat, Material rimMat, List<WheelCollider> colliders, List<Transform> meshes)
        {
            GameObject wcObj = new GameObject(name + "_Collider");
            wcObj.transform.SetParent(parent, false);
            wcObj.transform.localPosition = localPos;

            WheelCollider wc = wcObj.AddComponent<WheelCollider>();
            wc.mass = 22f;
            wc.radius = spec.wheelRadius;
            wc.suspensionDistance = spec.suspensionDistance;
            wc.wheelDampingRate = 0.25f;

            JointSpring spring = wc.suspensionSpring;
            spring.spring = spec.mass * 24f;
            spring.damper = spec.mass * 2.6f;
            spring.targetPosition = 0.5f;
            wc.suspensionSpring = spring;

            WheelFrictionCurve fwd = wc.forwardFriction;
            fwd.stiffness = 1.65f;
            wc.forwardFriction = fwd;

            WheelFrictionCurve side = wc.sidewaysFriction;
            side.stiffness = 1.65f;
            wc.sidewaysFriction = side;

            colliders.Add(wc);

            // Visual Wheel (Tire + Rim)
            GameObject meshRoot = new GameObject(name + "_Mesh");
            meshRoot.transform.SetParent(parent, false);
            meshRoot.transform.localPosition = localPos;

            GameObject tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tire.name = "Tire";
            tire.transform.SetParent(meshRoot.transform, false);
            tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            tire.transform.localScale = new Vector3(spec.wheelRadius * 2f, 0.11f, spec.wheelRadius * 2f);
            Object.Destroy(tire.GetComponent<Collider>());
            tire.GetComponent<Renderer>().sharedMaterial = tireMat;

            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "Rim";
            rim.transform.SetParent(meshRoot.transform, false);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rim.transform.localScale = new Vector3(spec.wheelRadius * 1.25f, 0.118f, spec.wheelRadius * 1.25f);
            Object.Destroy(rim.GetComponent<Collider>());
            rim.GetComponent<Renderer>().sharedMaterial = rimMat;

            meshes.Add(meshRoot.transform);
        }

        private static Material CreateGlassMat()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = new Color(0.10f, 0.16f, 0.22f, 0.55f);
            mat.SetFloat("_Surface", 1f); // Transparent in URP
            mat.SetFloat("_Metallic", 0.15f);
            mat.SetFloat("_Smoothness", 0.95f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            return mat;
        }

        private static GameObject CreateVisualPart(string name, Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        private static Light CreatePointLight(string name, Transform parent, Vector3 pos, Color color, float range, float intensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.enabled = false;
            return l;
        }

        private static Light CreateSpotLight(string name, Transform parent, Vector3 pos, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.range = 28f;
            l.spotAngle = 52f;
            l.intensity = 3.2f;
            l.enabled = false;
            return l;
        }
    }
}
