using UnityEngine;
using UnityEngine.InputSystem;

namespace PulseDrift
{
    public enum GameState
    {
        Title,
        Playing,
        GameOver
    }

    /// <summary>
    /// Central coordinator for PULSE DRIFT: state machine, dopamine combo/graze/overdrive loop,
    /// deterministic collision + near-miss detection, hit-stop, and zero-reload instant retry.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class PulseGameManager : MonoBehaviour
    {
        public static PulseGameManager Instance { get; private set; }

        [Header("Scene References")]
        public PulseTrackManager trackManager;
        public PulsePlayerController player;
        public PulseCameraRig cameraRig;
        public PulsePostProcessController postProcess;
        public PulseHudManager hud;
        public PulseVfxManager vfx;
        public PulseAudioEngine audioEngine;

        [Header("Speed & Progression")]
        public float baseSpeed = 34f;
        public float maxSpeed = 68f;
        public float overdriveSpeedBonus = 24f;
        public float overdriveDuration = 6f;

        private const string HighScoreKey = "PulseDrift_HighScore_v1";

        private static readonly string[] ZoneNames =
        {
            "ゾーン1：ネオン突入",
            "ゾーン2：ハイパーレーン",
            "ゾーン3：レーザーストーム",
            "ゾーン4：シンギュラリティ"
        };

        private static readonly int[] MultiplierLadder = { 1, 2, 3, 4, 6, 8, 12, 16, 24, 32 };

        public GameState State { get; private set; } = GameState.Title;
        public int Score { get; private set; }
        public int HighScore { get; private set; }
        public int ComboCount { get; private set; }
        public int MaxMultiplier { get; private set; } = 1;
        public int SmashCount { get; private set; }
        public float Distance { get; private set; }
        public float OverdriveCharge { get; private set; }
        public bool OverdriveActive { get; private set; }
        public float OverdriveTimer { get; private set; }
        public int CurrentZone { get; private set; }

        private float _scoreAccumulator;
        private float _comboDecayTimer;
        private int _orbStreak;
        private float _hitStopTimer;
        private float _retryLockTimer;

        public int CurrentMultiplier => MultiplierLadder[Mathf.Clamp(ComboCount, 0, MultiplierLadder.Length - 1)];

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = PulseDriftPalette.FogColor;
            RenderSettings.fogDensity = 0.0085f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.14f, 0.16f, 0.30f, 1f);
        }

        private void Start()
        {
            if (vfx != null && cameraRig != null)
                vfx.AttachSpeedLines(cameraRig.transform);

            EnterTitle();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame)
            {
                audioEngine?.ToggleMute();
                hud?.RefreshMuteLabel();
            }

            float rawDt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // Micro hit-stop for juicy smash impact
            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= rawDt;
                return;
            }

            switch (State)
            {
                case GameState.Title:
                    TickTitle(rawDt);
                    break;
                case GameState.Playing:
                    TickPlaying(rawDt);
                    break;
                case GameState.GameOver:
                    TickGameOver(rawDt);
                    break;
            }
        }

        private void EnterTitle()
        {
            State = GameState.Title;
            trackManager.ResetTrack(false);
            player.ResetPlayer();
            hud.ShowTitle(HighScore);
        }

        public void StartRun()
        {
            State = GameState.Playing;
            Score = 0;
            _scoreAccumulator = 0f;
            ComboCount = 0;
            MaxMultiplier = 1;
            SmashCount = 0;
            Distance = 0f;
            OverdriveCharge = 0.25f; // Start with 25% charge for instant momentum!
            OverdriveActive = false;
            OverdriveTimer = 0f;
            CurrentZone = 0;
            _orbStreak = 0;
            _comboDecayTimer = 0f;

            trackManager.ResetTrack(true);
            player.ResetPlayer();
            hud.ShowGameplay();
            audioEngine?.EnsureStarted();
            audioEngine?.PlayUiStart();
            postProcess?.TriggerFlash(0.45f);
            cameraRig?.AddFovPunch(6f);
        }

        private void TickTitle(float dt)
        {
            float cruiseSpeed = 28f;
            trackManager.TickTrack(cruiseSpeed, dt, false, 0, false);
            player.TickTitleCruise(dt);
            cameraRig.TickCamera(dt, false, 0.2f, false, player.NormalizedBank);
            postProcess.TickPostProcess(dt, 0.2f, false);
            vfx?.UpdateSpeedLines(0.2f, false);
            audioEngine?.SetOverdriveMix(false, 0.1f);
            hud.TickHud(dt, State, 0, 1, 0f, false, 0f, cruiseSpeed * 5f, ZoneNames[0]);

            if (WasLaunchInputPressed())
                StartRun();
        }

        private void TickPlaying(float dt)
        {
            float speedRatio = Mathf.Clamp01(Distance / 2200f);
            int newZone = Mathf.Clamp(Mathf.FloorToInt(Distance / 550f), 0, ZoneNames.Length - 1);
            if (newZone > CurrentZone)
            {
                CurrentZone = newZone;
                hud.ShowCallout(ZoneNames[CurrentZone], PulseDriftPalette.NeonCyan, 1.15f);
                postProcess?.TriggerFlash(0.55f);
                cameraRig?.AddFovPunch(7f);
                audioEngine?.PlayOverdriveStart();
            }

            float currentSpeed = Mathf.Lerp(baseSpeed, maxSpeed, speedRatio) + (OverdriveActive ? overdriveSpeedBonus : 0f);
            Distance += currentSpeed * dt;

            // Passive distance score scaled by multiplier
            _scoreAccumulator += currentSpeed * dt * 2.2f * CurrentMultiplier;
            if (_scoreAccumulator >= 1f)
            {
                int add = Mathf.FloorToInt(_scoreAccumulator);
                Score += add;
                _scoreAccumulator -= add;
            }

            // Combo decay gentle window (5.5s so players can keep chains alive!)
            if (ComboCount > 0 && !OverdriveActive)
            {
                _comboDecayTimer -= dt;
                if (_comboDecayTimer <= 0f)
                {
                    ComboCount = Mathf.Max(0, ComboCount - 1);
                    _comboDecayTimer = 2.5f;
                }
            }

            // Overdrive active timer
            if (OverdriveActive)
            {
                OverdriveTimer -= dt;
                if (OverdriveTimer <= 0f)
                {
                    OverdriveActive = false;
                    OverdriveCharge = 0f;
                    hud.ShowCallout("オーバードライブ終了", PulseDriftPalette.NeonCyan, 0.55f);
                }
            }

            // Player input & movement
            player.TickGameplay(dt, OverdriveActive, out bool requestedOverdrive);
            if ((requestedOverdrive || (hud != null && hud.ConsumeOverdriveButtonTap())) && !OverdriveActive && OverdriveCharge >= 0.999f)
            {
                ActivateOverdrive(false);
            }

            // Advance world
            trackManager.TickTrack(currentSpeed, dt, true, CurrentZone, OverdriveActive);

            // Evaluate orbs, near-misses, and collisions
            EvaluateOrbs();
            EvaluateObstacles();

            // Update Juice & Feedback
            cameraRig.TickCamera(dt, true, speedRatio, OverdriveActive, player.NormalizedBank);
            postProcess.TickPostProcess(dt, speedRatio, OverdriveActive);
            vfx?.UpdateSpeedLines(speedRatio, OverdriveActive);
            audioEngine?.SetOverdriveMix(OverdriveActive, speedRatio);
            hud.TickHud(dt, State, Score, CurrentMultiplier, OverdriveCharge, OverdriveActive, OverdriveTimer, currentSpeed * 5.2f, ZoneNames[CurrentZone]);
        }

        private void TickGameOver(float dt)
        {
            _retryLockTimer -= dt;
            trackManager.TickTrack(6f, dt, false, CurrentZone, false);
            cameraRig.TickCamera(dt, false, 0f, false, 0f);
            postProcess.TickPostProcess(dt, 0f, false);
            vfx?.UpdateSpeedLines(0f, false);
            audioEngine?.SetOverdriveMix(false, 0f);
            hud.TickHud(dt, State, Score, CurrentMultiplier, 0f, false, 0f, 0f, ZoneNames[CurrentZone]);

            if (_retryLockTimer <= 0f && WasRetryInputPressed())
                StartRun();
        }

        private void ActivateOverdrive(bool autoGuard)
        {
            OverdriveActive = true;
            OverdriveTimer = overdriveDuration;
            OverdriveCharge = 1f;
            _comboDecayTimer = 6f;

            audioEngine?.PlayOverdriveStart();
            postProcess?.TriggerFlash(0.95f);
            cameraRig?.AddShake(0.45f);
            cameraRig?.AddFovPunch(10f);
            hud.ShowCallout(autoGuard ? "緊急オーバードライブ発動!!" : "★ オーバードライブ発動!! ★", PulseDriftPalette.NeonGold, 1.05f);
        }

        private void EvaluateOrbs()
        {
            Vector3 pPos = new Vector3(player.CurrentX, player.CurrentY, 0f);
            var orbs = trackManager.Orbs;

            for (int i = 0; i < orbs.Count; i++)
            {
                var orb = orbs[i];
                if (orb.Collected || orb.Root == null) continue;

                Vector3 oPos = orb.Root.transform.position;
                if (Mathf.Abs(oPos.z) > 2.2f) continue;

                float distSq = (oPos - pPos).sqrMagnitude;
                if (distSq <= 2.45f) // Generous magnetic pickup feel
                {
                    orb.Collected = true;
                    _orbStreak++;
                    int pts = 50 * CurrentMultiplier;
                    Score += pts;
                    if (!OverdriveActive)
                        OverdriveCharge = Mathf.Clamp01(OverdriveCharge + 0.055f);

                    vfx?.SpawnOrbPickup(oPos);
                    audioEngine?.PlayOrb(_orbStreak);
                    Destroy(orb.Root);
                    orb.Root = null;
                }
            }
        }

        private void EvaluateObstacles()
        {
            Vector3 pPos = new Vector3(player.CurrentX, player.CurrentY, 0f);
            Vector3 pHalf = new Vector3(0.46f, 0.34f, 0.68f);

            var obstacles = trackManager.Obstacles;
            for (int i = 0; i < obstacles.Count; i++)
            {
                var ob = obstacles[i];
                if (ob.Smashed || ob.Root == null) continue;

                Vector3 oPos = ob.Root.transform.position;
                if (oPos.z > 3.0f || oPos.z < -3.0f) continue;

                float dx = Mathf.Abs(pPos.x - oPos.x) - (pHalf.x + ob.HalfExtents.x);
                float dy = Mathf.Abs(pPos.y - oPos.y) - (pHalf.y + ob.HalfExtents.y);
                float dz = Mathf.Abs(pPos.z - oPos.z) - (pHalf.z + ob.HalfExtents.z);

                bool isHit = dx < 0f && dy < 0f && dz < 0f;
                if (isHit)
                {
                    if (OverdriveActive)
                    {
                        SmashObstacle(ob, oPos);
                        continue;
                    }
                    else if (OverdriveCharge >= 0.999f)
                    {
                        // Dopamine Auto-Guard: full gauge auto-triggers Overdrive instead of frustrating death!
                        ActivateOverdrive(true);
                        SmashObstacle(ob, oPos);
                        continue;
                    }
                    else
                    {
                        TriggerCrash(pPos);
                        return;
                    }
                }

                // Near-Miss (GRAZE) detection: close clearance as obstacle passes ship
                if (!ob.Grazed && oPos.z <= 0.65f && oPos.z >= -1.8f)
                {
                    bool closeHorizontal = dx < 1.55f && dy < 0.75f;
                    bool closeJumpOver = ob.Kind == ObstacleKind.JumpBar && dx < 0.5f && dy >= 0f && dy < 1.65f;

                    if (closeHorizontal || closeJumpOver)
                    {
                        ob.Grazed = true;
                        TriggerGraze(Vector3.Lerp(pPos, oPos, 0.45f));
                    }
                }
            }
        }

        private void TriggerGraze(Vector3 sparkPos)
        {
            ComboCount++;
            _comboDecayTimer = 5.5f;
            if (CurrentMultiplier > MaxMultiplier)
                MaxMultiplier = CurrentMultiplier;

            int bonus = 200 * CurrentMultiplier;
            Score += bonus;

            if (!OverdriveActive)
                OverdriveCharge = Mathf.Clamp01(OverdriveCharge + 0.20f);

            vfx?.SpawnGraze(sparkPos);
            audioEngine?.PlayGraze(ComboCount);
            cameraRig?.AddShake(0.24f);
            cameraRig?.AddFovPunch(3.8f);
            postProcess?.TriggerFlash(0.4f);

            string label = ComboCount >= 5 ? $"神回避!! +{bonus}" : $"ギリギリ回避！ +{bonus}";
            hud.ShowCallout(label, ComboCount >= 5 ? PulseDriftPalette.NeonGold : PulseDriftPalette.NeonMint, 0.68f);
        }

        private void SmashObstacle(PulseObstacle ob, Vector3 hitPos)
        {
            ob.Smashed = true;
            SmashCount++;
            ComboCount++;
            _comboDecayTimer = 6f;
            if (CurrentMultiplier > MaxMultiplier)
                MaxMultiplier = CurrentMultiplier;

            int bonus = 500 * CurrentMultiplier;
            Score += bonus;

            vfx?.SpawnSmash(hitPos);
            audioEngine?.PlaySmash(SmashCount);
            cameraRig?.AddShake(0.62f);
            cameraRig?.AddFovPunch(6.5f);
            postProcess?.TriggerFlash(0.75f);
            _hitStopTimer = 0.032f;

            hud.ShowCallout($"粉砕!! +{bonus}", PulseDriftPalette.NeonMagenta, 0.65f);

            Destroy(ob.Root);
            ob.Root = null;
        }

        private void TriggerCrash(Vector3 crashPos)
        {
            State = GameState.GameOver;
            _retryLockTimer = 0.22f;

            player.SetCrashedVisual(true);
            vfx?.SpawnCrash(crashPos);
            audioEngine?.PlayCrash();
            cameraRig?.AddShake(0.95f);
            postProcess?.TriggerFlash(1f);

            bool isNewRecord = Score > HighScore;
            if (isNewRecord)
            {
                HighScore = Score;
                PlayerPrefs.SetInt(HighScoreKey, HighScore);
                PlayerPrefs.Save();
            }

            hud.ShowGameOver(Score, HighScore, isNewRecord, MaxMultiplier, SmashCount, Distance);
        }

        private bool WasLaunchInputPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                               kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame ||
                               kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame ||
                               kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
                return true;

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                return true;

            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
                return true;

            return false;
        }

        private bool WasRetryInputPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame))
                return true;

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                return true;

            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
                return true;

            return false;
        }
    }
}
