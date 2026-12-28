using System.Collections.Generic;
using UnityEngine;
using IslamabadOpenWorld.Gameplay;
using IslamabadOpenWorld.Vehicles;

namespace IslamabadOpenWorld.World
{
    public class IslamabadWorldBuilder : MonoBehaviour
    {
        public static IslamabadWorldBuilder Instance { get; private set; }

        [Header("Runtime References")]
        public DayNightWeatherSystem weatherSystem;

        private Material roadMat;
        private Material sidewalkMat;
        private Material grassMat;
        private Material trunkMat;
        private Material foliageMat;
        private Material darkMetalMat;
        private Material whiteMarbleMat;
        private Material goldMat;
        private Material glassBlueMat;

        private readonly List<Material> facadeMaterials = new List<Material>();
        private readonly List<Light> streetLights = new List<Light>();

        private void Awake()
        {
            Instance = this;
        }

        public void BuildWorldIfNeeded()
        {
            if (transform.Find("IslamabadCityRoot") != null) return;

            GameObject root = new GameObject("IslamabadCityRoot");
            root.transform.SetParent(transform, false);

            InitMaterials();
            BuildGroundAndMargallaHills(root.transform);
            BuildRawalLake(root.transform);
            BuildRoadNetworkAndMedians(root.transform);
            BuildFaisalMosque(root.transform, new Vector3(-55f, 0f, 165f));
            BuildCentaurusMall(root.transform, new Vector3(85f, 0f, 45f));
            BuildBlueAreaAndSectors(root.transform);
            BuildInteractiveFacilities(root.transform);
            BuildStuntJumpsAndCollectibles(root.transform);
            SpawnInitialPlayerVehicles();

            if (weatherSystem != null)
            {
                weatherSystem.roadMaterial = roadMat;
                weatherSystem.emissiveWindowMaterials = facadeMaterials;
                weatherSystem.streetLights = streetLights;
            }
        }

        private void InitMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            roadMat = new Material(urpLit);
            roadMat.mainTexture = ProceduralTextureFactory.CreateAsphaltTexture(true);
            roadMat.mainTextureScale = new Vector2(1f, 18f);
            roadMat.SetFloat("_Smoothness", 0.22f);

            sidewalkMat = new Material(urpLit);
            sidewalkMat.mainTexture = ProceduralTextureFactory.CreateSidewalkTexture();
            sidewalkMat.mainTextureScale = new Vector2(4f, 40f);
            sidewalkMat.SetFloat("_Smoothness", 0.2f);

            grassMat = new Material(urpLit);
            grassMat.mainTexture = ProceduralTextureFactory.CreateGrassTexture();
            grassMat.mainTextureScale = new Vector2(45f, 45f);
            grassMat.SetFloat("_Smoothness", 0.15f);

            trunkMat = CreateSolidMat(new Color(0.28f, 0.19f, 0.12f), 0f, 0.15f);
            foliageMat = CreateSolidMat(new Color(0.14f, 0.36f, 0.15f), 0f, 0.20f);
            darkMetalMat = CreateSolidMat(new Color(0.16f, 0.17f, 0.19f), 0.75f, 0.55f);
            whiteMarbleMat = CreateSolidMat(new Color(0.94f, 0.94f, 0.92f), 0.05f, 0.65f);
            goldMat = CreateSolidMat(new Color(0.92f, 0.74f, 0.22f), 0.90f, 0.85f);
            glassBlueMat = CreateSolidMat(new Color(0.14f, 0.34f, 0.48f), 0.35f, 0.90f);

            Color[] wallTints =
            {
                new Color(0.84f, 0.80f, 0.72f),
                new Color(0.72f, 0.75f, 0.78f),
                new Color(0.82f, 0.72f, 0.62f),
                new Color(0.65f, 0.68f, 0.72f)
            };

            foreach (Color t in wallTints)
            {
                Texture2D emMap;
                Texture2D alb = ProceduralTextureFactory.CreateBuildingFacadeTexture(t, out emMap);
                Material m = new Material(urpLit);
                m.mainTexture = alb;
                m.SetTexture("_EmissionMap", emMap);
                m.SetFloat("_Smoothness", 0.42f);
                facadeMaterials.Add(m);
            }
        }

        private static Material CreateSolidMat(Color c, float metallic, float smoothness)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            m.color = c;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private void BuildGroundAndMargallaHills(Transform parent)
        {
            // City Base Ground
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "CityGround";
            ground.transform.SetParent(parent, false);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            ground.GetComponent<Renderer>().sharedMaterial = grassMat;

            // Real Elevated Margalla Hills Terrain on the North Horizon
            TerrainData td = new TerrainData();
            td.heightmapResolution = 129;
            td.size = new Vector3(640f, 95f, 220f);
            float[,] heights = new float[129, 129];
            for (int z = 0; z < 129; z++)
            {
                float zn = z / 128f;
                for (int x = 0; x < 129; x++)
                {
                    float xn = x / 128f;
                    float ridge = Mathf.PerlinNoise(xn * 4.5f, zn * 3.2f) * 0.65f +
                                  Mathf.PerlinNoise(xn * 11f + 5f, zn * 9f) * 0.25f;
                    float slope = Mathf.SmoothStep(0f, 1f, zn);
                    heights[z, x] = slope * ridge;
                }
            }
            td.SetHeights(0, 0, heights);

            GameObject terrainObj = Terrain.CreateTerrainGameObject(td);
            terrainObj.name = "MargallaHillsTerrain";
            terrainObj.transform.SetParent(parent, false);
            terrainObj.transform.position = new Vector3(-320f, 0f, 195f);

            // Populate Margalla Hills with lush trees
            for (int i = 0; i < 65; i++)
            {
                float tx = Random.Range(-240f, 240f);
                float tz = Random.Range(205f, 340f);
                float ty = terrainObj.GetComponent<Terrain>().SampleHeight(new Vector3(tx, 0f, tz));
                CreateTree(parent, new Vector3(tx, ty, tz), Random.Range(1.1f, 1.8f));
            }
        }

        private void BuildRawalLake(Transform parent)
        {
            GameObject lake = GameObject.CreatePrimitive(PrimitiveType.Plane);
            lake.name = "RawalLake";
            lake.transform.SetParent(parent, false);
            lake.transform.position = new Vector3(195f, 0.06f, -175f);
            lake.transform.localScale = new Vector3(11f, 1f, 9f);
            Material waterMat = CreateSolidMat(new Color(0.08f, 0.36f, 0.52f), 0.15f, 0.94f);
            lake.GetComponent<Renderer>().sharedMaterial = waterMat;

            // Lakeside Promenade
            CreateBox("RawalLakePromenade", parent, new Vector3(135f, 0.12f, -175f), new Vector3(8f, 0.25f, 88f), sidewalkMat);
        }

        private void BuildRoadNetworkAndMedians(Transform parent)
        {
            float[] zAvenues = { -120f, 0f, 120f }; // Kashmir Hwy, Jinnah Ave, Margalla Rd
            foreach (float z in zAvenues)
            {
                // Asphalt Road
                GameObject road = CreateBox($"Avenue_Z_{z}", parent, new Vector3(0f, 0.03f, z), new Vector3(440f, 0.06f, 16f), roadMat);
                road.tag = "Road";

                // Sidewalks
                CreateBox($"Sidewalk_N_{z}", parent, new Vector3(0f, 0.10f, z + 9.5f), new Vector3(440f, 0.20f, 3f), sidewalkMat);
                CreateBox($"Sidewalk_S_{z}", parent, new Vector3(0f, 0.10f, z - 9.5f), new Vector3(440f, 0.20f, 3f), sidewalkMat);

                // Green median & streetlights
                for (float x = -180f; x <= 180f; x += 30f)
                {
                    if (Mathf.Abs(x) < 12f || Mathf.Abs(x - 120f) < 12f || Mathf.Abs(x + 120f) < 12f) continue;
                    CreateTree(parent, new Vector3(x, 0.1f, z + 11.8f), 1.0f);
                    CreateStreetLight(parent, new Vector3(x + 12f, 0.1f, z + 8.5f));
                }
            }

            float[] xAvenues = { -120f, 0f, 120f }; // Constitution Ave, Sector Central, Park Rd
            foreach (float x in xAvenues)
            {
                GameObject road = CreateBox($"Avenue_X_{x}", parent, new Vector3(x, 0.025f, 0f), new Vector3(16f, 0.05f, 440f), roadMat);
                road.tag = "Road";

                CreateBox($"Sidewalk_E_{x}", parent, new Vector3(x + 9.5f, 0.10f, 0f), new Vector3(3f, 0.20f, 440f), sidewalkMat);
                CreateBox($"Sidewalk_W_{x}", parent, new Vector3(x - 9.5f, 0.10f, 0f), new Vector3(3f, 0.20f, 440f), sidewalkMat);
            }

            // Roundabout at (0, 0) Jinnah Ave x Central Ave
            CreateCylinder("JinnahRoundaboutIsland", parent, new Vector3(0f, 0.16f, 0f), new Vector3(11f, 0.30f, 11f), grassMat);
            CreateCylinder("RoundaboutMonument", parent, new Vector3(0f, 2.5f, 0f), new Vector3(1.6f, 4.5f, 1.6f), whiteMarbleMat);

            // Working Traffic Lights at major intersections
            Vector3[] intersections =
            {
                new Vector3(-120f, 0f, 0f),
                new Vector3(120f, 0f, 0f),
                new Vector3(0f, 0f, 120f),
                new Vector3(0f, 0f, -120f)
            };
            foreach (Vector3 inter in intersections)
            {
                CreateTrafficLightIntersection(parent, inter);
            }
        }

        private void CreateTrafficLightIntersection(Transform parent, Vector3 center)
        {
            GameObject tlObj = new GameObject($"TrafficLight_{center.x}_{center.z}");
            tlObj.transform.SetParent(parent, false);
            tlObj.transform.position = center;
            TrafficLightController tlc = tlObj.AddComponent<TrafficLightController>();

            // Pole on corner
            Vector3 polePos = new Vector3(9f, 2.5f, 9f);
            CreateBox("Pole", tlObj.transform, polePos, new Vector3(0.25f, 5f, 0.25f), darkMetalMat);
            CreateBox("Housing", tlObj.transform, polePos + new Vector3(0f, 2.1f, 0f), new Vector3(0.6f, 1.3f, 0.6f), darkMetalMat);

            tlc.nsRedRenderer = CreateBox("NS_R", tlObj.transform, polePos + new Vector3(0f, 2.4f, 0.32f), Vector3.one * 0.22f, CreateSolidMat(Color.red, 0f, 0.5f)).GetComponent<Renderer>();
            tlc.nsAmberRenderer = CreateBox("NS_A", tlObj.transform, polePos + new Vector3(0f, 2.1f, 0.32f), Vector3.one * 0.22f, CreateSolidMat(Color.yellow, 0f, 0.5f)).GetComponent<Renderer>();
            tlc.nsGreenRenderer = CreateBox("NS_G", tlObj.transform, polePos + new Vector3(0f, 1.8f, 0.32f), Vector3.one * 0.22f, CreateSolidMat(Color.green, 0f, 0.5f)).GetComponent<Renderer>();

            tlc.ewRedRenderer = CreateBox("EW_R", tlObj.transform, polePos + new Vector3(0.32f, 2.4f, 0f), Vector3.one * 0.22f, CreateSolidMat(Color.red, 0f, 0.5f)).GetComponent<Renderer>();
            tlc.ewAmberRenderer = CreateBox("EW_A", tlObj.transform, polePos + new Vector3(0.32f, 2.1f, 0f), Vector3.one * 0.22f, CreateSolidMat(Color.yellow, 0f, 0.5f)).GetComponent<Renderer>();
            tlc.ewGreenRenderer = CreateBox("EW_G", tlObj.transform, polePos + new Vector3(0.32f, 1.8f, 0f), Vector3.one * 0.22f, CreateSolidMat(Color.green, 0f, 0.5f)).GetComponent<Renderer>();
        }

        private void BuildFaisalMosque(Transform parent, Vector3 pos)
        {
            GameObject fm = new GameObject("FaisalMosque");
            fm.transform.SetParent(parent, false);
            fm.transform.position = pos;

            // Marble courtyard platform
            CreateBox("Courtyard", fm.transform, new Vector3(0f, 0.4f, 0f), new Vector3(56f, 0.8f, 56f), whiteMarbleMat);

            // Iconic tent-like folded-plate prayer hall (4 angled white slopes meeting at apex)
            for (int i = 0; i < 4; i++)
            {
                GameObject slope = CreateBox($"TentSlope_{i}", fm.transform, Vector3.zero, new Vector3(26f, 1.0f, 24f), whiteMarbleMat);
                float angle = i * 90f;
                slope.transform.localPosition = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 10.5f, 8.5f);
                slope.transform.localRotation = Quaternion.Euler(46f, angle, 0f);
            }

            // Four tall slender minarets with golden finials
            Vector3[] minaretOffsets =
            {
                new Vector3(-22f, 0f, -22f),
                new Vector3(22f, 0f, -22f),
                new Vector3(-22f, 0f, 22f),
                new Vector3(22f, 0f, 22f)
            };
            foreach (Vector3 mOff in minaretOffsets)
            {
                CreateCylinder("Minaret", fm.transform, mOff + new Vector3(0f, 21f, 0f), new Vector3(2.2f, 21f, 2.2f), whiteMarbleMat);
                CreateCylinder("MinaretFinial", fm.transform, mOff + new Vector3(0f, 43f, 0f), new Vector3(0.8f, 2.5f, 0.8f), goldMat);
            }
        }

        private void BuildCentaurusMall(Transform parent, Vector3 pos)
        {
            GameObject cm = new GameObject("CentaurusMall");
            cm.transform.SetParent(parent, false);
            cm.transform.position = pos;

            // Grand commercial podium
            CreateBox("CentaurusPodium", cm.transform, new Vector3(0f, 5f, 0f), new Vector3(44f, 10f, 28f), facadeMaterials[1]);
            // Three signature towers
            CreateCylinder("CentaurusTower1", cm.transform, new Vector3(-13f, 26f, 0f), new Vector3(9.5f, 22f, 9.5f), glassBlueMat);
            CreateCylinder("CentaurusTower2", cm.transform, new Vector3(0f, 32f, 0f), new Vector3(11f, 28f, 11f), glassBlueMat);
            CreateCylinder("CentaurusTower3", cm.transform, new Vector3(13f, 26f, 0f), new Vector3(9.5f, 22f, 9.5f), glassBlueMat);
        }

        private void BuildBlueAreaAndSectors(Transform parent)
        {
            // Blue Area towers along Jinnah Avenue & Sector blocks (G-11, F-7, F-6, I-8)
            Vector3[] buildingPositions =
            {
                new Vector3(-55f, 0f, -26f), new Vector3(-85f, 0f, -26f), new Vector3(-55f, 0f, 26f),
                new Vector3(45f, 0f, -26f),  new Vector3(85f, 0f, -26f),  new Vector3(45f, 0f, 26f),
                new Vector3(-155f, 0f, 45f), new Vector3(-155f, 0f, -45f),
                new Vector3(-55f, 0f, -155f), new Vector3(45f, 0f, -155f),
                new Vector3(155f, 0f, 45f),  new Vector3(155f, 0f, 95f)
            };

            for (int i = 0; i < buildingPositions.Length; i++)
            {
                Vector3 p = buildingPositions[i];
                float w = 16f + (i % 3) * 4f;
                float d = 14f + ((i + 1) % 3) * 3f;
                float h = (Mathf.Abs(p.z) < 40f) ? 24f + (i % 4) * 7f : 12f + (i % 3) * 5f;
                Material fac = facadeMaterials[i % facadeMaterials.Count];

                GameObject b = CreateBox($"Building_{i}", parent, p + new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), fac);
                b.tag = "Building";

                // Rooftop AC units & awning detail
                CreateBox($"ACUnit_{i}", parent, p + new Vector3(2f, h + 0.8f, 1f), new Vector3(2.4f, 1.6f, 2.0f), darkMetalMat);
                CreateBox($"Awning_{i}", parent, p + new Vector3(0f, 3.2f, d * 0.5f + 0.8f), new Vector3(w * 0.65f, 0.3f, 1.8f),
                    CreateSolidMat(i % 2 == 0 ? new Color(0.12f, 0.42f, 0.25f) : new Color(0.65f, 0.20f, 0.16f), 0.1f, 0.3f));
            }
        }

        private void BuildInteractiveFacilities(Transform parent)
        {
            // PIMS Hospital
            CreateFacilityBuilding(parent, "PIMSHospital", new Vector3(-155f, 0f, -95f), new Vector3(22f, 11f, 16f),
                whiteMarbleMat, InteractableType.Hospital, "PIMS Hospital (Heal Rs 500)");

            // Islamabad Police Station
            CreateFacilityBuilding(parent, "PoliceStation", new Vector3(-155f, 0f, 95f), new Vector3(20f, 9f, 15f),
                CreateSolidMat(new Color(0.16f, 0.26f, 0.44f), 0.1f, 0.4f), InteractableType.PoliceStation, "Islamabad Police HQ");

            // PSO Petrol Pump
            CreateFacilityBuilding(parent, "PSOPetrolPump", new Vector3(45f, 0f, -95f), new Vector3(14f, 4.5f, 10f),
                CreateSolidMat(new Color(0.10f, 0.52f, 0.24f), 0.1f, 0.5f), InteractableType.PetrolPump, "PSO Fuel Station (Refuel Rs 300)");

            // Garage / Workshop
            CreateFacilityBuilding(parent, "IslamabadGarage", new Vector3(155f, 0f, -45f), new Vector3(16f, 6f, 14f),
                CreateSolidMat(new Color(0.55f, 0.30f, 0.15f), 0.2f, 0.4f), InteractableType.Garage, "Sector Garage (Repair & Paint Rs 1,000)");

            // Islamabad Bank
            CreateFacilityBuilding(parent, "IslamabadBank", new Vector3(-45f, 0f, -95f), new Vector3(18f, 10f, 14f),
                facadeMaterials[2], InteractableType.Bank, "Islamabad Bank (Collect Daily Bonus)");

            // Chai Dhaba
            CreateFacilityBuilding(parent, "ChaiDhaba_F7", new Vector3(30f, 0f, -100f), new Vector3(9f, 3.6f, 7f),
                CreateSolidMat(new Color(0.74f, 0.48f, 0.22f), 0.05f, 0.3f), InteractableType.ChaiDhaba, "Quetta Chai Dhaba (Chai Rs 100)");
        }

        private void CreateFacilityBuilding(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, InteractableType type, string prompt)
        {
            GameObject b = CreateBox(name, parent, pos + new Vector3(0f, size.y * 0.5f, 0f), size, mat);
            b.tag = "Building";

            GameObject trig = new GameObject($"{name}_Interact");
            trig.tag = "Interactable";
            trig.transform.SetParent(parent, false);
            trig.transform.position = pos + new Vector3(0f, 1f, size.z * 0.5f + 3f);

            SphereCollider sc = trig.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 4.2f;

            InteractableZone zone = trig.AddComponent<InteractableZone>();
            zone.type = type;
            zone.promptText = prompt;
        }

        private void BuildStuntJumpsAndCollectibles(Transform parent)
        {
            Vector3[] rampPositions =
            {
                new Vector3(15f, 0f, -55f),
                new Vector3(-75f, 0f, 55f),
                new Vector3(105f, 0f, -120f),
                new Vector3(-120f, 0f, -65f)
            };

            foreach (Vector3 rp in rampPositions)
            {
                GameObject ramp = CreateBox("StuntRamp", parent, rp + new Vector3(0f, 1.1f, 0f), new Vector3(6f, 0.4f, 11f),
                    CreateSolidMat(new Color(0.85f, 0.42f, 0.12f), 0.1f, 0.4f));
                ramp.transform.rotation = Quaternion.Euler(-16f, 0f, 0f);
                ramp.tag = "StuntJump";
            }

            Vector3[] tokenSpots =
            {
                new Vector3(-55f, 1.5f, 138f), // Faisal Mosque
                new Vector3(85f, 1.5f, 22f),   // Centaurus
                new Vector3(0f, 1.5f, 12f),    // Jinnah Roundabout
                new Vector3(140f, 1.5f, -160f),// Rawal Lake
                new Vector3(-140f, 1.5f, -80f),// PIMS
                new Vector3(50f, 1.5f, -82f),  // PSO
                new Vector3(145f, 1.5f, -35f), // Garage
                new Vector3(-140f, 1.5f, 80f), // Police HQ
                new Vector3(-35f, 1.5f, -82f), // Bank
                new Vector3(25f, 1.5f, -92f)   // Chai Dhaba
            };

            for (int i = 0; i < tokenSpots.Length; i++)
            {
                GameObject tok = CreateCylinder($"Collectible_{i}", parent, tokenSpots[i], new Vector3(1.1f, 0.15f, 1.1f), goldMat);
                tok.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                tok.tag = "Collectible";
                tok.GetComponent<Collider>().isTrigger = true;
                tok.AddComponent<CollectibleSpin>();
            }
        }

        private void SpawnInitialPlayerVehicles()
        {
            VehicleBuilder.CreateVehicle(VehicleType.Sedan, new Vector3(-34f, 0.2f, -14f), Quaternion.Euler(0f, 90f, 0f));
            VehicleBuilder.CreateVehicle(VehicleType.AutoRickshaw, new Vector3(24f, 0.2f, -106f), Quaternion.Euler(0f, 0f, 0f));
            VehicleBuilder.CreateVehicle(VehicleType.SportsCar, new Vector3(82f, 0.2f, 20f), Quaternion.Euler(0f, 180f, 0f));
            VehicleBuilder.CreateVehicle(VehicleType.SUV, new Vector3(-102f, 0.2f, 90f), Quaternion.Euler(0f, 90f, 0f));
            VehicleBuilder.CreateVehicle(VehicleType.PoliceCar, new Vector3(-145f, 0.2f, 82f), Quaternion.Euler(0f, 90f, 0f));
        }

        private void CreateStreetLight(Transform parent, Vector3 pos)
        {
            CreateBox("LightPole", parent, pos + new Vector3(0f, 3.2f, 0f), new Vector3(0.18f, 6.4f, 0.18f), darkMetalMat);
            GameObject bulb = new GameObject("StreetLight");
            bulb.transform.SetParent(parent, false);
            bulb.transform.position = pos + new Vector3(0f, 6.2f, 0f);
            Light l = bulb.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.85f, 0.55f);
            l.range = 24f;
            l.intensity = 2.6f;
            l.enabled = false;
            streetLights.Add(l);
        }

        private void CreateTree(Transform parent, Vector3 pos, float scale)
        {
            CreateCylinder("Trunk", parent, pos + new Vector3(0f, 1.4f * scale, 0f), new Vector3(0.35f, 1.4f, 0.35f) * scale, trunkMat);
            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Crown";
            crown.transform.SetParent(parent, false);
            crown.transform.position = pos + new Vector3(0f, 3.4f * scale, 0f);
            crown.transform.localScale = new Vector3(2.4f, 2.8f, 2.4f) * scale;
            crown.GetComponent<Renderer>().sharedMaterial = foliageMat;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
