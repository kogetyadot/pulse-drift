using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;

namespace PulseDrift.Editor
{
    public static class PulseDriftSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/PulseDrift.unity";
        private const string ShipPrefabPath = "Assets/StarSparrow/Prefabs/Examples/StarSparrow29.prefab";

        [MenuItem("PulseDrift/Build & Open Scene")]
        public static string BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting: Crisp synthwave key light + subtle magenta rim fill
            var keyLightGo = new GameObject("KeyLight");
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(0.75f, 0.92f, 1f, 1f);
            keyLight.intensity = 1.35f;
            keyLightGo.transform.rotation = Quaternion.Euler(42f, -24f, 0f);

            var rimLightGo = new GameObject("RimLight");
            var rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(1f, 0.25f, 0.65f, 1f);
            rimLight.intensity = 0.7f;
            rimLightGo.transform.rotation = Quaternion.Euler(22f, 155f, 0f);

            // Main Camera with URP Post-Processing + PulseCameraRig + AudioListener
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = PulseDriftPalette.VoidBg;
            cam.fieldOfView = 62f;
            cam.farClipPlane = 290f;
            camGo.AddComponent<AudioListener>();
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            var camRig = camGo.AddComponent<PulseCameraRig>();

            // Post-Processing Volume
            var ppGo = new GameObject("PostProcessVolume");
            var ppCtrl = ppGo.AddComponent<PulsePostProcessController>();

            // Track Manager
            var trackGo = new GameObject("TrackManager");
            var trackMgr = trackGo.AddComponent<PulseTrackManager>();

            // Player Ship with StarSparrow29 Asset Store Prefab
            var playerGo = new GameObject("PlayerShip");
            var playerCtrl = playerGo.AddComponent<PulsePlayerController>();
            var shipAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ShipPrefabPath);
            if (shipAsset != null)
            {
                playerCtrl.shipPrefab = shipAsset;
            }
            camRig.target = playerGo.transform;

            // VFX, Audio, HUD
            var vfxGo = new GameObject("VfxManager");
            var vfxMgr = vfxGo.AddComponent<PulseVfxManager>();

            var audioGo = new GameObject("AudioEngine");
            var audioEngine = audioGo.AddComponent<PulseAudioEngine>();

            var hudGo = new GameObject("HudManager");
            var hudMgr = hudGo.AddComponent<PulseHudManager>();

            // EventSystem using InputSystemUIInputModule for Mute button & UI
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Central Game Manager
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<PulseGameManager>();
            gm.trackManager = trackMgr;
            gm.player = playerCtrl;
            gm.cameraRig = camRig;
            gm.postProcess = ppCtrl;
            gm.hud = hudMgr;
            gm.vfx = vfxMgr;
            gm.audioEngine = audioEngine;

            // Save Scene & Register in Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();

            return $"Built {ScenePath} (StarSparrow29={(shipAsset != null ? "FOUND" : "FALLBACK")})";
        }
    }
}
