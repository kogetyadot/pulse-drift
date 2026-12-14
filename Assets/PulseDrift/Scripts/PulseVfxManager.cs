using UnityEngine;

namespace PulseDrift
{
    /// <summary>
    /// High-impact procedural neon VFX: graze spark bursts, obstacle shatter explosions,
    /// orb pickup rings, and hyperspace speed lines.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class PulseVfxManager : MonoBehaviour
    {
        public static PulseVfxManager Instance { get; private set; }

        private ParticleSystem _grazeSparks;
        private ParticleSystem _smashBurst;
        private ParticleSystem _orbBurst;
        private ParticleSystem _crashBurst;
        private ParticleSystem _speedLines;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _grazeSparks = CreateBurstSystem("GrazeSparks", PulseDriftPalette.NeonMint, 0.25f, 18f, 0.35f, 3.0f);
            _smashBurst = CreateBurstSystem("SmashBurst", PulseDriftPalette.NeonMagenta, 0.55f, 28f, 0.65f, 3.8f);
            _orbBurst = CreateBurstSystem("OrbBurst", PulseDriftPalette.NeonGold, 0.22f, 12f, 0.3f, 3.2f);
            _crashBurst = CreateBurstSystem("CrashBurst", PulseDriftPalette.NeonOrange, 0.65f, 32f, 0.9f, 4.0f);
            _speedLines = CreateSpeedLinesSystem();
        }

        public void AttachSpeedLines(Transform cameraTransform)
        {
            if (_speedLines == null || cameraTransform == null) return;
            _speedLines.transform.SetParent(cameraTransform, false);
            _speedLines.transform.localPosition = new Vector3(0f, 0.3f, 22f);
            _speedLines.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        public void UpdateSpeedLines(float speedRatio, bool overdrive)
        {
            if (_speedLines == null) return;
            var emission = _speedLines.emission;
            emission.rateOverTime = Mathf.Lerp(14f, 65f, speedRatio) + (overdrive ? 75f : 0f);

            var main = _speedLines.main;
            main.startSpeed = Mathf.Lerp(28f, 62f, speedRatio) + (overdrive ? 35f : 0f);
            main.startColor = overdrive ? PulseDriftPalette.NeonGold : PulseDriftPalette.NeonCyan;
        }

        public void SpawnGraze(Vector3 worldPos)
        {
            if (_grazeSparks == null) return;
            _grazeSparks.transform.position = worldPos;
            _grazeSparks.Emit(24);
        }

        public void SpawnSmash(Vector3 worldPos)
        {
            if (_smashBurst == null) return;
            _smashBurst.transform.position = worldPos;
            _smashBurst.Emit(48);
        }

        public void SpawnOrbPickup(Vector3 worldPos)
        {
            if (_orbBurst == null) return;
            _orbBurst.transform.position = worldPos;
            _orbBurst.Emit(16);
        }

        public void SpawnCrash(Vector3 worldPos)
        {
            if (_crashBurst == null) return;
            _crashBurst.transform.position = worldPos;
            _crashBurst.Emit(70);
        }

        private ParticleSystem CreateBurstSystem(string objName, Color color, float startSize, float startSpeed, float lifetime, float glowIntensity)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(startSpeed * 0.45f, startSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.5f, startSize);
            main.startColor = color;
            main.gravityModifier = 0.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.material = PulseDriftPalette.CreateEmissiveMat(objName + "_Mat", color, color, glowIntensity);

            return ps;
        }

        private ParticleSystem CreateSpeedLinesSystem()
        {
            var go = new GameObject("SpeedLines");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = 0.52f;
            main.startSpeed = 38f;
            main.startSize = 0.04f;
            main.startColor = PulseDriftPalette.NeonCyan;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 240;

            var emission = ps.emission;
            emission.rateOverTime = 24f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Donut;
            shape.radius = 12.5f;
            shape.donutRadius = 2.2f;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 14f;
            renderer.velocityScale = 0.12f;
            renderer.material = PulseDriftPalette.CreateParticleMat("SpeedLines_Mat", PulseDriftPalette.NeonCyan, 2.5f);

            return ps;
        }
    }
}
