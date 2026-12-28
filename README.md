# Islamabad Open World (Unity 6000.0.71f1)

A GTA-style 3D open-world mobile game set in **Islamabad, Pakistan**, built for **Android (ARM64, IL2CPP, Landscape Only, minSdk 24, targetSdk 35)** using Unity 6 (`6000.0.71f1`) and Universal Render Pipeline (URP).

- **Package Name:** `com.shajee.islamabadopenworld`
- **Version:** `1.0.0`
- **Currency:** Pakistani Rupees (`Rs`)

## Controls
- **On-Foot (Touch):** Left virtual thumbstick to walk/run, `SPRINT` button, `JUMP` button, right-side screen drag to orbit camera, `CAR / EXIT` to enter nearby vehicles, `INTERACT` when near facilities.
- **Driving (Multi-Touch):** `◀` / `▶` steer, `GAS`, `BRAKE` (hold at stop for reverse), `DRIFT` (handbrake), `NITRO`, `CAM` (cycle Close / Far / Hood camera), `CAR / EXIT` to exit.
- **Character Switch:** Tap `CHARS` to open the 5-character radial switch wheel (**Shajee, Talha, Minhal, Anvisha, Rija**) with GTA V-style sky-zoom transition.
- **Editor/PC Fallback:** `WASD` / Arrow keys, `Shift` (Sprint / Nitro), `Space` (Jump / Handbrake), Right-mouse drag (Orbit).

## Systems Included
- **Islamabad World & Landmarks:** Jinnah Avenue, Constitution Avenue, Kashmir Highway, Margalla Road, sector streets, working intersection traffic lights, Margalla Hills terrain with trees, Rawal Lake, Faisal Mosque (tent roof & 4 minarets), The Centaurus Mall (3 towers), Blue Area towers, PIMS Hospital, Islamabad Police HQ, PSO Petrol Pump, Bank, Garage/Workshop, and Quetta Chai Dhaba.
- **5 Playable Characters:** Shajee, Talha, Minhal, Anvisha, and Rija with 7.5-head articulated procedural humanoid rigs and speed-matched skeletal animation.
- **9 Vehicle Types:** Sedan, SUV, Hatchback, Taxi, Pickup, Sports Car, Van, Pakistani Auto-Rickshaw (3-wheeler with truck-art stripes), and Islamabad Police Cruiser with `WheelCollider` physics, anti-roll bars, drift, nitro, and opening doors.
- **Left-Hand Traffic & Pedestrians:** Pooled left-hand traffic obeying red lights + pooled sidewalk pedestrians who flee danger.
- **Police & Missions:** 1–5 star wanted system, police pursuit, Busted/Wasted screens, 7 story missions, taxi side fares, stunt ramps, and collectibles.
- **Lighting, Weather & Audio:** 10-minute day/night cycle starting in bright morning daylight, Clear/Cloudy/Rain weather with wet-road reflections, URP Bloom/Color Grading/Vignette, and procedural engine/siren/crash/horn/music audio.

## Asset Sources & Licenses
- All 3D geometry, articulated character rigs, vehicles, PBR textures, UI, and audio clips in this repository are procedurally generated in-engine via C# (`Assets/Scripts/`) with zero third-party proprietary or restrictive assets.

## GitHub Actions CI Setup (APK Build)
To compile the Android release `.apk` automatically on GitHub Actions:
1. Open your GitHub repository **Settings → Secrets and variables → Actions**.
2. Add your Unity license secret (`UNITY_LICENSE` — contents of your `.ulf` file, or `UNITY_EMAIL`, `UNITY_PASSWORD`, and `UNITY_SERIAL`).
3. Run the **Build Android Release APK** workflow (or push to `main`), then download `IslamabadOpenWorld-Android-APK-v1.0.0` and `IslamabadOpenWorld-UnityProject-v1.0.0` from the workflow artifacts.

## Known Limitations / Honesty Note
- This project was authored and pushed from a Linux VM without Unity Editor installed locally; **compilation and runtime playtesting happen in GitHub Actions (`game-ci/unity-builder` on Unity `6000.0.71f1`) or when opened in Unity 6 locally**, not on this VM.
- Characters, vehicles, and landmarks use clean procedural 3D meshes and procedural PBR textures rather than external CC0 FBX packs so the repository is 100% self-contained and dependency-free.
