using UnityEngine;
using UnityEngine.UI;

namespace PulseDrift
{
    /// <summary>
    /// High-contrast, zero-friction neon arcade HUD built programmatically with uGUI.
    /// Features rolling score, bouncing combo multiplier, glowing Overdrive bar,
    /// instant dopamine callouts, and 1-tap title/retry screens.
    /// </summary>
    public class PulseHudManager : MonoBehaviour
    {
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private Font _font;
        private GameObject _overdriveTapBtn;
        private bool _overdriveTapPending;
        private Rect _lastSafeArea;

        // Title UI
        private GameObject _titleGroup;
        private Text _titlePrompt;
        private Text _titleBest;

        // Gameplay HUD
        private GameObject _hudGroup;
        private Text _scoreText;
        private Text _comboText;
        private Text _speedText;
        private Text _zoneText;
        private Text _controlsHint;
        private Image _overdriveFill;
        private Text _overdriveLabel;
        private Text _muteButtonText;

        // Center Callout
        private Text _calloutText;
        private float _calloutTimer;
        private float _calloutDuration = 0.7f;

        // Game Over UI
        private GameObject _gameOverGroup;
        private Text _finalScoreText;
        private Text _finalBestText;
        private Text _finalStatsText;
        private Text _retryPrompt;

        private float _displayedScore;
        private float _comboPopScale = 1f;
        private float _controlsFadeTimer;

        private void Awake()
        {
            // Prefer bundled OFL Japanese font (required for WebGL & iPhone Safari)
            _font = Resources.Load<Font>("Fonts/MPLUS1p-Bold");
            if (_font == null)
                _font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Yu Gothic UI", "Meiryo UI", "Meiryo", "MS Gothic", "Arial" }, 32);
            if (_font == null)
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            BuildCanvas();
            BuildTitleScreen();
            BuildGameplayHud();
            BuildCallout();
            BuildGameOverScreen();
            ApplySafeArea();
        }

        public bool ConsumeOverdriveButtonTap()
        {
            if (!_overdriveTapPending) return false;
            _overdriveTapPending = false;
            return true;
        }

        private void ApplySafeArea()
        {
            if (_safeRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect sa = Screen.safeArea;
            if (sa == _lastSafeArea) return;
            _lastSafeArea = sa;

            Vector2 anchorMin = new Vector2(sa.x / Screen.width, sa.y / Screen.height);
            Vector2 anchorMax = new Vector2((sa.x + sa.width) / Screen.width, (sa.y + sa.height) / Screen.height);
            _safeRoot.anchorMin = anchorMin;
            _safeRoot.anchorMax = anchorMax;
            _safeRoot.offsetMin = Vector2.zero;
            _safeRoot.offsetMax = Vector2.zero;
        }

        private void BuildCanvas()
        {
            var go = new GameObject("PulseHudCanvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();

            var safeObj = new GameObject("SafeAreaRoot");
            safeObj.transform.SetParent(go.transform, false);
            _safeRoot = safeObj.AddComponent<RectTransform>();
            SetStretch(_safeRoot);
        }

        private void BuildTitleScreen()
        {
            _titleGroup = CreatePanel("TitleGroup", _safeRoot, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f));

            var title = CreateText("TitleLogo", _titleGroup.transform, "PULSE DRIFT", 118, TextAnchor.MiddleCenter, PulseDriftPalette.NeonCyan, FontStyle.BoldAndItalic);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1200f, 160f));

            var sub = CreateText("TitleSub", _titleGroup.transform, "ギリギリ回避でチャージ  •  オーバードライブで障害物を粉砕！", 28, TextAnchor.MiddleCenter, PulseDriftPalette.HudWhite, FontStyle.Bold);
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.60f), new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(1200f, 54f));

            _titleBest = CreateText("TitleBest", _titleGroup.transform, "", 28, TextAnchor.MiddleCenter, PulseDriftPalette.NeonGold, FontStyle.Bold);
            SetRect(_titleBest.rectTransform, new Vector2(0.5f, 0.53f), new Vector2(0.5f, 0.53f), Vector2.zero, new Vector2(800f, 44f));

            _titlePrompt = CreateText("TitlePrompt", _titleGroup.transform, "[ タップ / スペース ]  スタート！", 40, TextAnchor.MiddleCenter, PulseDriftPalette.NeonMint, FontStyle.Bold);
            SetRect(_titlePrompt.rectTransform, new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(1100f, 70f));
        }

        private void BuildGameplayHud()
        {
            _hudGroup = CreatePanel("HudGroup", _safeRoot, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f));

            // Top-Left Score & Multiplier
            _scoreText = CreateText("ScoreText", _hudGroup.transform, "0", 72, TextAnchor.UpperLeft, PulseDriftPalette.HudWhite, FontStyle.BoldAndItalic);
            SetRect(_scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -36f), new Vector2(680f, 92f));
            _scoreText.rectTransform.pivot = new Vector2(0f, 1f);

            _comboText = CreateText("ComboText", _hudGroup.transform, "x1", 52, TextAnchor.UpperLeft, PulseDriftPalette.NeonGold, FontStyle.BoldAndItalic);
            SetRect(_comboText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -118f), new Vector2(450f, 72f));
            _comboText.rectTransform.pivot = new Vector2(0f, 1f);

            // Top-Right Speed, Zone & Mute
            _speedText = CreateText("SpeedText", _hudGroup.transform, "180 KM/H", 44, TextAnchor.UpperRight, PulseDriftPalette.NeonCyan, FontStyle.BoldAndItalic);
            SetRect(_speedText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -36f), new Vector2(460f, 58f));
            _speedText.rectTransform.pivot = new Vector2(1f, 1f);

            _zoneText = CreateText("ZoneText", _hudGroup.transform, "ゾーン1：ネオン突入", 24, TextAnchor.UpperRight, PulseDriftPalette.HudWhite, FontStyle.Bold);
            SetRect(_zoneText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -92f), new Vector2(520f, 40f));
            _zoneText.rectTransform.pivot = new Vector2(1f, 1f);

            // Mute Pill Button
            var muteObj = CreatePanel("MuteBtn", _hudGroup.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Color(0.06f, 0.08f, 0.18f, 0.72f));
            var muteRect = muteObj.GetComponent<RectTransform>();
            muteRect.pivot = new Vector2(1f, 1f);
            muteRect.anchoredPosition = new Vector2(-56f, -138f);
            muteRect.sizeDelta = new Vector2(150f, 38f);
            var btn = muteObj.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                PulseAudioEngine.Instance?.ToggleMute();
                RefreshMuteLabel();
            });
            _muteButtonText = CreateText("MuteTxt", muteObj.transform, "音: ON [M]", 18, TextAnchor.MiddleCenter, PulseDriftPalette.NeonCyan, FontStyle.Bold);
            SetStretch(_muteButtonText.rectTransform);

            // Bottom-Center Overdrive Bar
            var barBg = CreatePanel("OverdriveBg", _hudGroup.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Color(0.05f, 0.06f, 0.14f, 0.85f));
            var bgRect = barBg.GetComponent<RectTransform>();
            bgRect.pivot = new Vector2(0.5f, 0f);
            bgRect.anchoredPosition = new Vector2(0f, 52f);
            bgRect.sizeDelta = new Vector2(620f, 30f);

            var fillObj = new GameObject("OverdriveFill");
            fillObj.transform.SetParent(barBg.transform, false);
            _overdriveFill = fillObj.AddComponent<Image>();
            _overdriveFill.color = PulseDriftPalette.NeonCyan;
            var fillRect = _overdriveFill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = new Vector2(4f, 4f);
            fillRect.offsetMax = new Vector2(-4f, -4f);

            _overdriveLabel = CreateText("OverdriveLabel", _hudGroup.transform, "オーバードライブ  0%", 26, TextAnchor.MiddleCenter, PulseDriftPalette.HudWhite, FontStyle.Bold);
            SetRect(_overdriveLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 102f), new Vector2(900f, 40f));

            // Big glowing mobile-friendly Overdrive tap button (visible when 100% charged)
            _overdriveTapBtn = CreatePanel("OverdriveTapBtn", _hudGroup.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Color(1f, 0.78f, 0.05f, 0.92f));
            var odBtnRect = _overdriveTapBtn.GetComponent<RectTransform>();
            odBtnRect.pivot = new Vector2(0.5f, 0f);
            odBtnRect.anchoredPosition = new Vector2(0f, 146f);
            odBtnRect.sizeDelta = new Vector2(440f, 74f);
            var odBtn = _overdriveTapBtn.AddComponent<Button>();
            odBtn.onClick.AddListener(() => _overdriveTapPending = true);
            var odBtnTxt = CreateText("OverdriveTapTxt", _overdriveTapBtn.transform, "★ タップで無敵粉砕!! ★", 30, TextAnchor.MiddleCenter, new Color(0.05f, 0.04f, 0.12f, 1f), FontStyle.Bold);
            SetStretch(odBtnTxt.rectTransform);
            _overdriveTapBtn.SetActive(false);

            bool mobileLayout = Application.isMobilePlatform || Screen.width < Screen.height;
            string hint = mobileLayout
                ? "左右ドラッグ：移動　　上スワイプ：ジャンプ　　下スワイプ：急降下"
                : "A・D / ドラッグ：移動　　スペース / 上スワイプ：ジャンプ　　Shift：無敵粉砕";
            _controlsHint = CreateText("ControlsHint", _hudGroup.transform, hint, 21, TextAnchor.MiddleCenter, new Color(0.85f, 0.94f, 1f, 0.9f), FontStyle.Bold);
            SetRect(_controlsHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(1400f, 32f));
        }

        private void BuildCallout()
        {
            _calloutText = CreateText("CenterCallout", _safeRoot, "", 62, TextAnchor.MiddleCenter, PulseDriftPalette.NeonMint, FontStyle.BoldAndItalic);
            SetRect(_calloutText.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(1100f, 100f));
            _calloutText.enabled = false;
        }

        private void BuildGameOverScreen()
        {
            _gameOverGroup = CreatePanel("GameOverGroup", _safeRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.02f, 0.07f, 0.72f));

            var header = CreateText("GameOverHeader", _gameOverGroup.transform, "クラッシュ！", 86, TextAnchor.MiddleCenter, PulseDriftPalette.NeonMagenta, FontStyle.Bold);
            SetRect(header.rectTransform, new Vector2(0.5f, 0.74f), new Vector2(0.5f, 0.74f), Vector2.zero, new Vector2(1000f, 110f));

            _finalScoreText = CreateText("FinalScore", _gameOverGroup.transform, "0", 112, TextAnchor.MiddleCenter, PulseDriftPalette.HudWhite, FontStyle.BoldAndItalic);
            SetRect(_finalScoreText.rectTransform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(1000f, 130f));

            _finalBestText = CreateText("FinalBest", _gameOverGroup.transform, "ベストスコア: 0", 36, TextAnchor.MiddleCenter, PulseDriftPalette.NeonGold, FontStyle.Bold);
            SetRect(_finalBestText.rectTransform, new Vector2(0.5f, 0.47f), new Vector2(0.5f, 0.47f), Vector2.zero, new Vector2(900f, 50f));

            _finalStatsText = CreateText("FinalStats", _gameOverGroup.transform, "", 28, TextAnchor.MiddleCenter, PulseDriftPalette.NeonCyan, FontStyle.Bold);
            SetRect(_finalStatsText.rectTransform, new Vector2(0.5f, 0.39f), new Vector2(0.5f, 0.39f), Vector2.zero, new Vector2(1200f, 46f));

            _retryPrompt = CreateText("RetryPrompt", _gameOverGroup.transform, "[ タップ / スペース ]  もう一回！", 44, TextAnchor.MiddleCenter, PulseDriftPalette.NeonMint, FontStyle.Bold);
            SetRect(_retryPrompt.rectTransform, new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(1100f, 70f));
        }

        public void ShowTitle(int highScore)
        {
            _titleGroup.SetActive(true);
            _hudGroup.SetActive(false);
            _gameOverGroup.SetActive(false);
            _calloutText.enabled = false;
            _titleBest.text = highScore > 0 ? $"ベストスコア  {highScore:N0}" : "";
        }

        public void ShowGameplay()
        {
            _titleGroup.SetActive(false);
            _hudGroup.SetActive(true);
            _gameOverGroup.SetActive(false);
            _displayedScore = 0f;
            _controlsFadeTimer = 9.0f;
            RefreshMuteLabel();
        }

        public void ShowGameOver(int score, int bestScore, bool isNewRecord, int maxCombo, int smashCount, float distance)
        {
            _titleGroup.SetActive(false);
            _hudGroup.SetActive(false);
            _gameOverGroup.SetActive(true);
            _calloutText.enabled = false;

            _finalScoreText.text = $"{score:N0}";
            _finalBestText.text = isNewRecord ? $"★ 新記録達成!!  {bestScore:N0} ★" : $"ベストスコア  {bestScore:N0}";
            _finalBestText.color = isNewRecord ? PulseDriftPalette.NeonMint : PulseDriftPalette.NeonGold;
            _finalStatsText.text = $"最大倍率 ×{maxCombo}　・　粉砕数 {smashCount}　・　走行距離 {Mathf.FloorToInt(distance)}m";
        }

        public void ShowCallout(string text, Color color, float duration = 0.72f)
        {
            _calloutText.text = text;
            _calloutText.color = color;
            _calloutText.enabled = true;
            _calloutTimer = duration;
            _calloutDuration = duration;
            _comboPopScale = 1.48f;
        }

        public void RefreshMuteLabel()
        {
            if (_muteButtonText == null) return;
            bool muted = PulseAudioEngine.Instance != null && PulseAudioEngine.Instance.IsMuted;
            _muteButtonText.text = muted ? "音: OFF [M]" : "音: ON [M]";
            _muteButtonText.color = muted ? PulseDriftPalette.NeonMagenta : PulseDriftPalette.NeonCyan;
        }

        public void TickHud(float dt, GameState state, int score, int multiplier, float overdriveCharge, bool overdriveActive, float overdriveTimeLeft, float speedKmh, string zoneName)
        {
            ApplySafeArea();

            // Pulsing title/retry prompts
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6.5f);
            if (state == GameState.Title && _titlePrompt != null)
            {
                var c = PulseDriftPalette.NeonMint;
                c.a = pulse;
                _titlePrompt.color = c;
            }
            else if (state == GameState.GameOver && _retryPrompt != null)
            {
                var c = PulseDriftPalette.NeonMint;
                c.a = pulse;
                _retryPrompt.color = c;
            }

            if (state != GameState.Playing) return;

            // Smooth rolling score
            _displayedScore = Mathf.Lerp(_displayedScore, score, 1f - Mathf.Exp(-14f * dt));
            if (Mathf.Abs(score - _displayedScore) < 2f) _displayedScore = score;
            _scoreText.text = $"{Mathf.RoundToInt(_displayedScore):N0}";

            // Bouncing multiplier
            _comboPopScale = Mathf.Lerp(_comboPopScale, 1f, 1f - Mathf.Exp(-12f * dt));
            _comboText.text = $"x{multiplier}";
            _comboText.rectTransform.localScale = Vector3.one * _comboPopScale;
            _comboText.color = multiplier >= 16 ? PulseDriftPalette.NeonMagenta
                             : multiplier >= 8 ? PulseDriftPalette.NeonGold
                             : multiplier >= 4 ? PulseDriftPalette.NeonMint
                             : PulseDriftPalette.NeonCyan;

            _speedText.text = $"{Mathf.RoundToInt(speedKmh)} KM/H";
            _zoneText.text = zoneName;

            // Overdrive bar fill & glow
            float fillRatio = overdriveActive ? Mathf.Clamp01(overdriveTimeLeft / 6f) : Mathf.Clamp01(overdriveCharge);
            var fillRect = _overdriveFill.rectTransform;
            fillRect.anchorMax = new Vector2(fillRatio, 1f);

            if (_overdriveTapBtn != null)
            {
                bool ready = !overdriveActive && overdriveCharge >= 0.999f;
                _overdriveTapBtn.SetActive(ready);
                if (ready)
                {
                    float s = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 10f);
                    _overdriveTapBtn.transform.localScale = Vector3.one * s;
                }
            }

            if (overdriveActive)
            {
                _overdriveFill.color = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 1.6f, 1f), 0.9f, 1f);
                _overdriveLabel.text = $"★ オーバードライブ発動中！ 残り {overdriveTimeLeft:0.0}秒 ★";
                _overdriveLabel.color = PulseDriftPalette.NeonGold;
            }
            else if (overdriveCharge >= 0.999f)
            {
                _overdriveFill.color = Color.Lerp(PulseDriftPalette.NeonGold, PulseDriftPalette.NeonMint, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f));
                _overdriveLabel.text = "★ 満タン！ [ Shift / 右クリック ] で無敵粉砕！ ★";
                _overdriveLabel.color = PulseDriftPalette.NeonGold;
            }
            else
            {
                _overdriveFill.color = Color.Lerp(PulseDriftPalette.NeonCyan, PulseDriftPalette.NeonMint, fillRatio);
                _overdriveLabel.text = $"オーバードライブ  {Mathf.RoundToInt(fillRatio * 100f)}%";
                _overdriveLabel.color = PulseDriftPalette.HudWhite;
            }

            // Fade out controls hint gently
            if (_controlsFadeTimer > 0f)
            {
                _controlsFadeTimer -= dt;
                float a = Mathf.Clamp01(_controlsFadeTimer * 0.5f);
                var cc = _controlsHint.color;
                cc.a = a * 0.8f;
                _controlsHint.color = cc;
            }

            // Center callout spring animation
            if (_calloutTimer > 0f)
            {
                _calloutTimer -= dt;
                float p = 1f - Mathf.Clamp01(_calloutTimer / _calloutDuration);
                float scale = p < 0.18f ? Mathf.Lerp(0.55f, 1.24f, p / 0.18f) : Mathf.Lerp(1.24f, 0.95f, (p - 0.18f) / 0.82f);
                _calloutText.rectTransform.localScale = Vector3.one * scale;
                _calloutText.rectTransform.anchoredPosition = new Vector2(0f, p * 42f);
                var c = _calloutText.color;
                c.a = p > 0.7f ? Mathf.Lerp(1f, 0f, (p - 0.7f) / 0.3f) : 1f;
                _calloutText.color = c;
                if (_calloutTimer <= 0f) _calloutText.enabled = false;
            }
        }

        private GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rect = img.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return go;
        }

        private Text CreateText(string name, Transform parent, string content, int size, TextAnchor align, Color color, FontStyle style)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.fontStyle = style;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0.05f, 0.92f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0.05f, 0.15f, 0.65f);
            shadow.effectDistance = new Vector2(0f, -4f);

            return txt;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetStretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
