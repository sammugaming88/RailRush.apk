using UnityEngine;
using UnityEngine.Rendering;
using RailRush.Controls;
using RailRush.Player;
using RailRush.UI;
using RailRush.World;

namespace RailRush.Core
{
    /// <summary>
    /// The only component the scene needs. It builds the whole game in a fixed
    /// order - game manager, audio, lighting, input, player, power-ups, track,
    /// camera, HUD, screens - so the project opens, plays and builds with no
    /// prefabs or authored assets.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] bool buildOnAwake = true;
        [SerializeField] int targetFrameRate = 60;

        public GameManager Game { get; private set; }
        public PlayerController Player { get; private set; }
        public TrackGenerator Track { get; private set; }
        public CameraSystem.CameraRig CameraRig { get; private set; }
        public HudController Hud { get; private set; }
        public ScreenManager Screens { get; private set; }
        public SwipeInput Input { get; private set; }
        public PowerUpController PowerUps { get; private set; }
        public AudioService Audio { get; private set; }

        void Awake()
        {
            Debug.Log(BuildInfo.LogLine);
            if (!buildOnAwake) return;
            BuildWorld();
        }

        public void BuildWorld()
        {
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Game = GetComponent<GameManager>();
            if (Game == null) Game = gameObject.AddComponent<GameManager>();

            GameObject audioObject = new GameObject("Audio");
            audioObject.transform.SetParent(transform, false);
            Audio = audioObject.AddComponent<AudioService>();
            Audio.Initialize(Game.Save.sfxEnabled, Game.Save.musicEnabled);
            Game.Audio = Audio;

            SetupLighting();

            GameObject inputObject = new GameObject("Input");
            inputObject.transform.SetParent(transform, false);
            Input = inputObject.AddComponent<SwipeInput>();

            int characterIndex = Mathf.Clamp(Game.Save.selectedCharacter, 0, CharacterCatalog.Count - 1);
            Player = PlayerRigBuilder.Create(Game, Input, CharacterCatalog.Get(characterIndex));
            Player.transform.SetParent(transform, false);

            PlayerRig rig = Player.GetComponent<PlayerRig>();

            GameObject powerObject = new GameObject("PowerUps");
            powerObject.transform.SetParent(transform, false);
            PowerUps = powerObject.AddComponent<PowerUpController>();
            PowerUps.Initialize(Game, Player, rig != null ? rig.Jetpack : null, rig != null ? rig.Flame : null);
            Game.PowerUps = PowerUps;

            GameObject trackObject = new GameObject("Track");
            trackObject.transform.SetParent(transform, false);
            Track = trackObject.AddComponent<TrackGenerator>();
            Track.Initialize(Game.Settings, Player);

            CameraRig = CreateCamera();
            CameraRig.Initialize(Player.transform, Player, CameraRig.Camera);

            GameObject hudObject = new GameObject("HUD");
            hudObject.transform.SetParent(transform, false);
            Hud = hudObject.AddComponent<HudController>();
            Hud.Build(Game, OnPausePressed);

            GameObject screenObject = new GameObject("Screens");
            screenObject.transform.SetParent(transform, false);
            Screens = screenObject.AddComponent<ScreenManager>();
            Screens.Initialize(Game, Player, Track, Input, Hud, CameraRig);

            Game.ApplySettings();
        }

        void OnPausePressed()
        {
            if (Game.State == GameState.Running) Game.PauseRun();
        }

        // ------------------------------------------------------------------
        // Scene lighting - done in code so the scene file stays empty
        // ------------------------------------------------------------------

        void SetupLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.47f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.21f, 0.18f);
            RenderSettings.ambientIntensity = 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0065f;
            RenderSettings.fogColor = new Color(0.74f, 0.8f, 0.88f);

            Material skybox = CreateSkybox();
            if (skybox != null) RenderSettings.skybox = skybox;

            GameObject sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(transform, false);
            sunObject.transform.rotation = Quaternion.Euler(44f, -42f, 0f);

            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.84f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;

            RenderSettings.sun = sun;

            QualitySettings.shadowDistance = 70f;
            QualitySettings.shadowCascades = 2;

            DynamicGI.UpdateEnvironment();
        }

        static Material CreateSkybox()
        {
            Shader shader = Shader.Find("Skybox/Procedural");
            if (shader == null) return null;

            Material material = new Material(shader);
            material.name = "RR_Skybox";
            material.SetFloat("_SunSize", 0.05f);
            material.SetFloat("_SunSizeConvergence", 5f);
            material.SetFloat("_AtmosphereThickness", 0.7f);
            material.SetColor("_SkyTint", new Color(0.42f, 0.6f, 0.86f));
            material.SetColor("_GroundColor", new Color(0.34f, 0.32f, 0.28f));
            material.SetFloat("_Exposure", 1.3f);
            return material;
        }

        CameraSystem.CameraRig CreateCamera()
        {
            CameraSystem.CameraRig existing = FindAnyObjectByType<CameraSystem.CameraRig>();
            if (existing != null) return existing;

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(transform, false);

            UnityEngine.Camera camera = cameraObject.AddComponent<UnityEngine.Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 320f;
            camera.fieldOfView = 60f;

            cameraObject.AddComponent<AudioListener>();

            CameraSystem.CameraRig rig = cameraObject.AddComponent<CameraSystem.CameraRig>();
            rig.Camera = camera;
            return rig;
        }
    }
}
