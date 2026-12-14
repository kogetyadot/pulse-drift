using UnityEngine;
using UnityEngine.InputSystem;

namespace PulseDrift
{
    /// <summary>
    /// Ultra-responsive cyber ship controller with crisp banking, coyote/buffered jump,
    /// fast-drop slam, StarSparrow29 visual mounting, twin neon trails, and fair hitbox + graze sensor.
    /// </summary>
    public class PulsePlayerController : MonoBehaviour
    {
        [Header("Visual Reference (Optional Asset Store Ship)")]
        public GameObject shipPrefab;

        [Header("Movement Tuning")]
        public float lateralSpeed = 15.5f;
        public float lateralAccel = 22f;
        public float maxX = 4.35f;
        public float jumpVelocity = 15.2f;
        public float gravity = 42f;
        public float fastDropGravity = 88f;
        public float hoverHeight = 0.72f;

        private Transform _visualRoot;
        private TrailRenderer _trailLeft;
        private TrailRenderer _trailRight;
        private Renderer _overdriveHalo;
        private Material _haloMat;

        private float _velX;
        private float _velY;
        private float _posX;
        private float _posY;
        private bool _isGrounded = true;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _landingSquash;
        private float _currentBank;

        // Touch / Mobile gesture state
        private bool _touchActive;
        private Vector2 _lastTouchPos;
        private float _verticalSwipeAccum;
        private bool _swipeJumpConsumed;

        public float CurrentX => _posX;
        public float CurrentY => _posY;
        public float NormalizedBank => _currentBank / 28f;
        public bool IsGrounded => _isGrounded;

        private void Awake()
        {
            BuildShipVisuals();
            ResetPlayer();
        }

        private void BuildShipVisuals()
        {
            var visualGo = new GameObject("ShipVisual");
            visualGo.transform.SetParent(transform, false);
            _visualRoot = visualGo.transform;

            if (shipPrefab != null)
            {
                var inst = Instantiate(shipPrefab, _visualRoot);
                inst.name = "StarSparrowModel";
                inst.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.22f;
                // Remove any physics colliders on the visual model
                foreach (var col in inst.GetComponentsInChildren<Collider>())
                    Destroy(col);
            }
            else
            {
                // Sleek fallback procedural delta-wing craft
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(_visualRoot, false);
                body.transform.localScale = new Vector3(0.9f, 0.35f, 2.2f);
                body.GetComponent<Renderer>().sharedMaterial =
                    PulseDriftPalette.CreateEmissiveMat("ShipBodyMat", PulseDriftPalette.TrackObsidian, PulseDriftPalette.NeonCyan, 1.8f);

                var wing = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(wing.GetComponent<Collider>());
                wing.transform.SetParent(_visualRoot, false);
                wing.transform.localPosition = new Vector3(0f, -0.05f, -0.25f);
                wing.transform.localScale = new Vector3(2.1f, 0.12f, 0.85f);
                wing.GetComponent<Renderer>().sharedMaterial =
                    PulseDriftPalette.CreateEmissiveMat("ShipWingMat", PulseDriftPalette.NeonCyan, PulseDriftPalette.NeonCyan, 2.5f);
            }

            // Twin glowing thruster trails
            _trailLeft = CreateThrusterTrail("TrailL", new Vector3(-0.48f, 0.04f, -0.95f));
            _trailRight = CreateThrusterTrail("TrailR", new Vector3(0.48f, 0.04f, -0.95f));

            // Overdrive energy aura shell
            var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            halo.name = "OverdriveHalo";
            Destroy(halo.GetComponent<Collider>());
            halo.transform.SetParent(_visualRoot, false);
            halo.transform.localPosition = Vector3.zero;
            halo.transform.localScale = new Vector3(2.1f, 0.9f, 2.7f);
            _haloMat = PulseDriftPalette.CreateUnlitGlowMat("OverdriveHaloMat", PulseDriftPalette.NeonGold, 1.8f);
            _overdriveHalo = halo.GetComponent<Renderer>();
            _overdriveHalo.sharedMaterial = _haloMat;
            _overdriveHalo.enabled = false;
        }

        private TrailRenderer CreateThrusterTrail(string trailName, Vector3 localPos)
        {
            var go = new GameObject(trailName);
            go.transform.SetParent(_visualRoot, false);
            go.transform.localPosition = localPos;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.28f;
            tr.startWidth = 0.22f;
            tr.endWidth = 0.02f;
            tr.minVertexDistance = 0.05f;
            tr.material = PulseDriftPalette.CreateUnlitGlowMat(trailName + "_Mat", PulseDriftPalette.NeonCyan, 2.8f);
            tr.startColor = PulseDriftPalette.NeonCyan;
            tr.endColor = new Color(0f, 0.9f, 1f, 0f);
            return tr;
        }

        public void ResetPlayer()
        {
            _posX = 0f;
            _posY = hoverHeight;
            _velX = 0f;
            _velY = 0f;
            _isGrounded = true;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _landingSquash = 0f;
            _currentBank = 0f;

            transform.position = new Vector3(_posX, _posY, 0f);
            if (_visualRoot != null)
            {
                _visualRoot.gameObject.SetActive(true);
                _visualRoot.localRotation = Quaternion.identity;
                _visualRoot.localScale = Vector3.one;
            }
            if (_trailLeft != null) _trailLeft.Clear();
            if (_trailRight != null) _trailRight.Clear();
        }

        public void SetCrashedVisual(bool crashed)
        {
            if (_visualRoot != null)
                _visualRoot.gameObject.SetActive(!crashed);
        }

        public void TickTitleCruise(float dt)
        {
            float targetX = Mathf.Sin(Time.time * 0.85f) * 1.9f;
            float dx = (targetX - _posX) * 4f;
            _posX = Mathf.Lerp(_posX, targetX, dt * 3.5f);
            _posY = hoverHeight + Mathf.Sin(Time.time * 3.2f) * 0.12f;
            transform.position = new Vector3(_posX, _posY, 0f);

            _currentBank = Mathf.Lerp(_currentBank, -dx * 5.5f, dt * 8f);
            if (_visualRoot != null)
            {
                _visualRoot.localRotation = Quaternion.Euler(0f, 0f, _currentBank);
                _visualRoot.localScale = Vector3.one;
            }
            UpdateOverdriveVisual(false);
        }

        public void TickGameplay(float dt, bool overdrive, out bool requestedOverdrive)
        {
            requestedOverdrive = false;
            float moveInput = 0f;
            bool jumpPressed = false;
            bool slamHeld = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput += 1f;

                if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                    jumpPressed = true;

                if (kb.sKey.isPressed || kb.downArrowKey.isPressed)
                    slamHeld = true;

                if (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
                    requestedOverdrive = true;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.wasPressedThisFrame)
                    requestedOverdrive = true;
            }

            // Mobile / iPhone 1-thumb touch controls (drag to steer, flick up to jump, flick down to slam)
            float touchSteerDeltaX = 0f;
            var ts = Touchscreen.current;
            if (ts != null)
            {
                var touch = ts.primaryTouch;
                bool pressed = touch.press.isPressed;
                Vector2 pos = touch.position.ReadValue();

                if (pressed && !_touchActive)
                {
                    _touchActive = true;
                    _lastTouchPos = pos;
                    _verticalSwipeAccum = 0f;
                    _swipeJumpConsumed = false;
                }
                else if (pressed && _touchActive)
                {
                    Vector2 delta = pos - _lastTouchPos;
                    _lastTouchPos = pos;

                    float screenRef = Mathf.Max(320f, Screen.width);
                    touchSteerDeltaX = (delta.x / screenRef) * (maxX * 2.75f);

                    _verticalSwipeAccum += delta.y;
                    float swipeThreshold = Mathf.Max(36f, Screen.height * 0.045f);
                    if (!_swipeJumpConsumed && _verticalSwipeAccum > swipeThreshold)
                    {
                        jumpPressed = true;
                        _swipeJumpConsumed = true;
                        _verticalSwipeAccum = 0f;
                    }
                    else if (!_isGrounded && _verticalSwipeAccum < -swipeThreshold)
                    {
                        slamHeld = true;
                    }
                }
                else if (!pressed)
                {
                    _touchActive = false;
                    _verticalSwipeAccum = 0f;
                    _swipeJumpConsumed = false;
                }
            }

            // Smooth yet snappy horizontal movement (keyboard + direct touch drag)
            if (Mathf.Abs(touchSteerDeltaX) > 0.0001f)
            {
                _posX = Mathf.Clamp(_posX + touchSteerDeltaX, -maxX, maxX);
                _velX = Mathf.Clamp(touchSteerDeltaX / Mathf.Max(dt, 0.008f), -lateralSpeed * 1.4f, lateralSpeed * 1.4f);
            }
            else
            {
                float targetVelX = moveInput * lateralSpeed * (overdrive ? 1.15f : 1f);
                _velX = Mathf.Lerp(_velX, targetVelX, 1f - Mathf.Exp(-lateralAccel * dt));
                _posX = Mathf.Clamp(_posX + _velX * dt, -maxX, maxX);
            }

            if (Mathf.Abs(_posX) >= maxX - 0.01f && Mathf.Sign(_velX) == Mathf.Sign(_posX))
                _velX *= 0.25f;

            // Jump buffering & coyote time
            if (jumpPressed) _jumpBufferTimer = 0.14f;
            else _jumpBufferTimer -= dt;

            if (_isGrounded) _coyoteTimer = 0.1f;
            else _coyoteTimer -= dt;

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _velY = jumpVelocity;
                _isGrounded = false;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                PulseAudioEngine.Instance?.PlayJump();
            }

            // Vertical motion
            if (!_isGrounded)
            {
                float g = slamHeld ? fastDropGravity : gravity;
                _velY -= g * dt;
                _posY += _velY * dt;

                if (_posY <= hoverHeight)
                {
                    _posY = hoverHeight;
                    _velY = 0f;
                    _isGrounded = true;
                    _landingSquash = 1f;
                    PulseAudioEngine.Instance?.PlayLand();
                }
            }
            else
            {
                _posY = hoverHeight + Mathf.Sin(Time.time * 7f) * 0.055f;
            }

            transform.position = new Vector3(_posX, _posY, 0f);

            // Dynamic ship banking, pitch, and landing squash
            float targetBank = -(_velX / lateralSpeed) * 28f;
            _currentBank = Mathf.Lerp(_currentBank, targetBank, 1f - Mathf.Exp(-16f * dt));
            float pitch = _isGrounded ? 0f : Mathf.Clamp(-_velY * 1.4f, -22f, 18f);

            _landingSquash = Mathf.MoveTowards(_landingSquash, 0f, dt * 6.5f);
            float sx = 1f + _landingSquash * 0.22f;
            float sy = 1f - _landingSquash * 0.24f;

            if (_visualRoot != null)
            {
                _visualRoot.localRotation = Quaternion.Euler(pitch, 0f, _currentBank);
                _visualRoot.localScale = new Vector3(sx, sy, 1f);
            }

            UpdateOverdriveVisual(overdrive);
        }

        private void UpdateOverdriveVisual(bool overdrive)
        {
            if (_overdriveHalo != null)
            {
                _overdriveHalo.enabled = overdrive;
                if (overdrive)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 28f) * 0.08f;
                    _overdriveHalo.transform.localScale = new Vector3(2.15f * pulse, 0.95f * pulse, 2.75f * pulse);
                    Color c = Color.HSVToRGB(Mathf.Repeat(Time.time * 1.4f, 1f), 0.9f, 1f);
                    _haloMat.SetColor("_BaseColor", c * 1.6f);
                }
            }

            Color trailCol = overdrive ? PulseDriftPalette.NeonGold : PulseDriftPalette.NeonCyan;
            if (_trailLeft != null)
            {
                _trailLeft.startColor = trailCol;
                _trailLeft.material.SetColor("_BaseColor", trailCol * (overdrive ? 3.5f : 2.6f));
            }
            if (_trailRight != null)
            {
                _trailRight.startColor = trailCol;
                _trailRight.material.SetColor("_BaseColor", trailCol * (overdrive ? 3.5f : 2.6f));
            }
        }
    }
}
