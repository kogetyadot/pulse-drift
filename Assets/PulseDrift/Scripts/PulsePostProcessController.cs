using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PulseDrift
{
    /// <summary>
    /// Configures and dynamically modulates URP Volume post-processing (Bloom, Tonemapping,
    /// Chromatic Aberration, Vignette) for high-energy neon feedback.
    /// </summary>
    public class PulsePostProcessController : MonoBehaviour
    {
        private Volume _volume;
        private Bloom _bloom;
        private ChromaticAberration _chromatic;
        private Vignette _vignette;
        private float _pulseFlash;

        private void Awake()
        {
            SetupCameraPostProcessing();
            SetupVolume();
        }

        private void SetupCameraPostProcessing()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam == null)
                urpCam = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.volumeLayerMask = ~0;
        }

        private void SetupVolume()
        {
            _volume = GetComponent<Volume>();
            if (_volume == null)
                _volume = gameObject.AddComponent<Volume>();

            _volume.isGlobal = true;
            _volume.priority = 10f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "PulseDriftRuntimeProfile";

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            _bloom = profile.Add<Bloom>(true);
            _bloom.threshold.Override(0.85f);
            _bloom.intensity.Override(1.35f);
            _bloom.scatter.Override(0.72f);

            _chromatic = profile.Add<ChromaticAberration>(true);
            _chromatic.intensity.Override(0.08f);

            _vignette = profile.Add<Vignette>(true);
            _vignette.color.Override(new Color(0.02f, 0.01f, 0.08f, 1f));
            _vignette.intensity.Override(0.28f);
            _vignette.smoothness.Override(0.42f);

            _volume.profile = profile;
        }

        public void TriggerFlash(float strength = 1f)
        {
            _pulseFlash = Mathf.Clamp01(_pulseFlash + strength);
        }

        public void TickPostProcess(float dt, float speedRatio, bool overdrive)
        {
            if (_bloom == null || _chromatic == null || _vignette == null) return;

            _pulseFlash = Mathf.MoveTowards(_pulseFlash, 0f, dt * 3.8f);

            float targetBloom = (overdrive ? 2.25f : Mathf.Lerp(1.25f, 1.7f, speedRatio)) + _pulseFlash * 1.1f;
            float targetChroma = (overdrive ? 0.42f : Mathf.Lerp(0.06f, 0.2f, speedRatio)) + _pulseFlash * 0.45f;
            float targetVignette = overdrive ? 0.34f : Mathf.Lerp(0.24f, 0.33f, speedRatio);

            _bloom.intensity.value = Mathf.Lerp(_bloom.intensity.value, targetBloom, dt * 10f);
            _chromatic.intensity.value = Mathf.Lerp(_chromatic.intensity.value, targetChroma, dt * 12f);
            _vignette.intensity.value = Mathf.Lerp(_vignette.intensity.value, targetVignette, dt * 8f);
        }
    }
}
