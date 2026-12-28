using UnityEngine;

namespace IslamabadOpenWorld.Vehicles
{
    public enum VehicleType
    {
        Sedan,
        SUV,
        Hatchback,
        Taxi,
        Pickup,
        SportsCar,
        Van,
        AutoRickshaw,
        PoliceCar
    }

    [System.Serializable]
    public class VehicleSpec
    {
        public VehicleType type;
        public string displayName;
        public float mass = 1350f;
        public float motorTorque = 1850f;
        public float brakeTorque = 3600f;
        public float maxSpeedKmh = 145f;
        public float maxSteerAngle = 32f;
        public float antiRollStiffness = 9500f;
        public float wheelRadius = 0.34f;
        public float suspensionDistance = 0.16f;
        public Vector3 bodySize = new Vector3(1.85f, 0.72f, 4.35f);
        public Vector3 cabinSize = new Vector3(1.58f, 0.58f, 2.15f);
        public Color defaultPaint = new Color(0.75f, 0.78f, 0.82f);
        public bool isThreeWheeler = false;

        public static VehicleSpec GetSpec(VehicleType type)
        {
            switch (type)
            {
                case VehicleType.Sedan:
                    return new VehicleSpec
                    {
                        type = VehicleType.Sedan,
                        displayName = "Civic Islamabad",
                        mass = 1320f,
                        motorTorque = 1950f,
                        brakeTorque = 3800f,
                        maxSpeedKmh = 155f,
                        maxSteerAngle = 33f,
                        antiRollStiffness = 10000f,
                        bodySize = new Vector3(1.82f, 0.66f, 4.45f),
                        cabinSize = new Vector3(1.54f, 0.54f, 2.20f),
                        defaultPaint = new Color(0.18f, 0.24f, 0.34f)
                    };
                case VehicleType.SUV:
                    return new VehicleSpec
                    {
                        type = VehicleType.SUV,
                        displayName = "Margalla Cruiser 4x4",
                        mass = 1950f,
                        motorTorque = 2850f,
                        brakeTorque = 4800f,
                        maxSpeedKmh = 145f,
                        maxSteerAngle = 30f,
                        antiRollStiffness = 13500f,
                        wheelRadius = 0.40f,
                        suspensionDistance = 0.22f,
                        bodySize = new Vector3(1.98f, 0.82f, 4.75f),
                        cabinSize = new Vector3(1.78f, 0.68f, 2.85f),
                        defaultPaint = new Color(0.92f, 0.93f, 0.94f)
                    };
                case VehicleType.Hatchback:
                    return new VehicleSpec
                    {
                        type = VehicleType.Hatchback,
                        displayName = "Alto Sector",
                        mass = 980f,
                        motorTorque = 1450f,
                        brakeTorque = 3000f,
                        maxSpeedKmh = 130f,
                        maxSteerAngle = 36f,
                        antiRollStiffness = 8200f,
                        wheelRadius = 0.30f,
                        bodySize = new Vector3(1.66f, 0.64f, 3.65f),
                        cabinSize = new Vector3(1.46f, 0.56f, 2.10f),
                        defaultPaint = new Color(0.75f, 0.16f, 0.18f)
                    };
                case VehicleType.Taxi:
                    return new VehicleSpec
                    {
                        type = VehicleType.Taxi,
                        displayName = "Islamabad Cab",
                        mass = 1280f,
                        motorTorque = 1800f,
                        brakeTorque = 3600f,
                        maxSpeedKmh = 140f,
                        maxSteerAngle = 34f,
                        antiRollStiffness = 9800f,
                        bodySize = new Vector3(1.78f, 0.66f, 4.30f),
                        cabinSize = new Vector3(1.52f, 0.54f, 2.15f),
                        defaultPaint = new Color(0.95f, 0.76f, 0.10f) // Taxi yellow
                    };
                case VehicleType.Pickup:
                    return new VehicleSpec
                    {
                        type = VehicleType.Pickup,
                        displayName = "Indus Pickup",
                        mass = 1850f,
                        motorTorque = 2650f,
                        brakeTorque = 4500f,
                        maxSpeedKmh = 138f,
                        maxSteerAngle = 30f,
                        antiRollStiffness = 12500f,
                        wheelRadius = 0.39f,
                        suspensionDistance = 0.21f,
                        bodySize = new Vector3(1.92f, 0.78f, 4.90f),
                        cabinSize = new Vector3(1.72f, 0.64f, 1.85f),
                        defaultPaint = new Color(0.14f, 0.32f, 0.22f)
                    };
                case VehicleType.SportsCar:
                    return new VehicleSpec
                    {
                        type = VehicleType.SportsCar,
                        displayName = "F-6 GT Coupe",
                        mass = 1260f,
                        motorTorque = 2900f,
                        brakeTorque = 4600f,
                        maxSpeedKmh = 215f,
                        maxSteerAngle = 32f,
                        antiRollStiffness = 14000f,
                        wheelRadius = 0.34f,
                        suspensionDistance = 0.12f,
                        bodySize = new Vector3(1.92f, 0.56f, 4.50f),
                        cabinSize = new Vector3(1.54f, 0.45f, 1.95f),
                        defaultPaint = new Color(0.84f, 0.12f, 0.14f)
                    };
                case VehicleType.Van:
                    return new VehicleSpec
                    {
                        type = VehicleType.Van,
                        displayName = "Hiace Metro Van",
                        mass = 2050f,
                        motorTorque = 2400f,
                        brakeTorque = 4600f,
                        maxSpeedKmh = 125f,
                        maxSteerAngle = 32f,
                        antiRollStiffness = 13000f,
                        wheelRadius = 0.36f,
                        bodySize = new Vector3(1.88f, 0.92f, 4.65f),
                        cabinSize = new Vector3(1.78f, 0.78f, 3.85f),
                        defaultPaint = new Color(0.88f, 0.89f, 0.91f)
                    };
                case VehicleType.AutoRickshaw:
                    return new VehicleSpec
                    {
                        type = VehicleType.AutoRickshaw,
                        displayName = "Pakistani Auto-Rickshaw",
                        mass = 520f,
                        motorTorque = 780f,
                        brakeTorque = 1800f,
                        maxSpeedKmh = 75f,
                        maxSteerAngle = 38f,
                        antiRollStiffness = 6500f,
                        wheelRadius = 0.24f,
                        suspensionDistance = 0.12f,
                        bodySize = new Vector3(1.34f, 0.62f, 2.65f),
                        cabinSize = new Vector3(1.26f, 0.72f, 1.85f),
                        defaultPaint = new Color(0.10f, 0.55f, 0.26f),
                        isThreeWheeler = true
                    };
                case VehicleType.PoliceCar:
                default:
                    return new VehicleSpec
                    {
                        type = VehicleType.PoliceCar,
                        displayName = "Islamabad Police Cruiser",
                        mass = 1520f,
                        motorTorque = 2650f,
                        brakeTorque = 4500f,
                        maxSpeedKmh = 185f,
                        maxSteerAngle = 33f,
                        antiRollStiffness = 12500f,
                        bodySize = new Vector3(1.86f, 0.68f, 4.55f),
                        cabinSize = new Vector3(1.60f, 0.56f, 2.25f),
                        defaultPaint = new Color(0.95f, 0.96f, 0.98f)
                    };
            }
        }
    }
}
