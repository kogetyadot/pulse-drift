using UnityEngine;

namespace PulseDrift
{
    /// <summary>
    /// High-speed dynamic chase camera: speed-reactive FOV, banking roll, trauma shake,
    /// and seamless transition from live title hero framing into gameplay.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PulseCameraRig : MonoBehaviour
    {
        public Transform target;

        private Camera _cam;
        private float _trauma;
        private float _fovPunch;

        private readonly Vector3 _playOffset = new Vector3(0f, 3.25f, -7.2f);
        private readonly Vector3 _titleOffset = new Vector3(2.4f, 2.35f, -5.8f);

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = PulseDriftPalette.VoidBg;
            _cam.farClipPlane = 290f;
            _cam.nearClipPlane = 0.2f;
        }

        public void AddShake(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        public void AddFovPunch(float degrees)
        {
            _fovPunch = Mathf.Clamp(_fovPunch + degrees, -8f, 14f);
        }

        public void TickCamera(float dt, bool isPlaying, float speedRatio, bool overdrive, float bankNorm)
        {
            if (target == null || _cam == null) return;

            bool isPortrait = _cam.aspect < 0.95f;
            Vector3 playBase = isPortrait ? new Vector3(0f, 3.85f, -9.6f) : _playOffset;
            Vector3 titleBase = isPortrait ? new Vector3(1.6f, 2.9f, -7.8f) : _titleOffset;

            Vector3 baseOffset = isPlaying ? playBase : titleBase;
            if (overdrive && isPlaying)
                baseOffset += new Vector3(0f, -0.35f, -0.8f);

            Vector3 desiredPos = new Vector3(
                target.position.x * (isPlaying ? 0.68f : 0.45f) + baseOffset.x,
                Mathf.Lerp(baseOffset.y, target.position.y + baseOffset.y * 0.8f, 0.45f),
                baseOffset.z
            );

            // Trauma shake
            _trauma = Mathf.MoveTowards(_trauma, 0f, dt * 2.6f);
            float shake = _trauma * _trauma;
            Vector3 shakeVec = new Vector3(
                (Mathf.PerlinNoise(Time.time * 42f, 0.3f) - 0.5f) * 1.1f,
                (Mathf.PerlinNoise(0.7f, Time.time * 42f) - 0.5f) * 1.1f,
                0f
            ) * shake;

            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-10f * dt)) + shakeVec;

            Vector3 lookPoint = new Vector3(
                target.position.x * 0.55f,
                target.position.y * 0.4f + 1.15f,
                isPlaying ? 18f : 12f
            );

            Quaternion targetRot = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
            float roll = isPlaying ? -bankNorm * 4.5f : -3f;
            targetRot *= Quaternion.Euler(0f, 0f, roll);

            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-11f * dt));

            // Speed-reactive FOV + Portrait boost + Overdrive hyper-zoom + graze/smash punch
            _fovPunch = Mathf.Lerp(_fovPunch, 0f, 1f - Mathf.Exp(-10f * dt));
            float portraitFovBoost = isPortrait ? 13f : 0f;
            float baseFov = (isPlaying ? Mathf.Lerp(62f, 77f, speedRatio) : 58f) + portraitFovBoost;
            if (overdrive && isPlaying) baseFov += 9.5f;

            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, baseFov + _fovPunch, 1f - Mathf.Exp(-9f * dt));
        }
    }
}
