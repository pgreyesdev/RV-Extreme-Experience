using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Management;
using Object = UnityEngine.Object;

/// <summary>
/// Genera la escena completa del prototipo "Al Filo" solo con primitivas y materiales simples,
/// conecta todas las referencias entre componentes y configura el proyecto para Android/Cardboard.
/// Menú: Al Filo → Construir escena / Configurar Android.
/// </summary>
public static class AlFiloSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/AlFilo.unity";
    private const string LightingPath = "Assets/Scenes/AlFiloLighting.lighting";
    private const string MatDir = "Assets/Art/Materials";
    private const string GenDir = "Assets/Art/Generated";
    private const string AudioDir = "Assets/Audio/Generated";
    private const string PhysicsMatPath = "Assets/Art/Materials/ReboteMetal.asset";

    // Medidas del escenario (metros)
    private const float TopY = 300f;            // altura de la viga / última planta
    private const float ElevatorStartY = 240f;  // el montacargas sube de 240 a 300 m
    private const float BeamLength = 20f;
    private const float BeamWidth = 0.4f;
    private const float EyeHeight = 1.7f;
    private const float TowerZ = -15f;          // centro del rascacielos (ocupa z -27..-3)
    private const float TowerSize = 24f;
    private static readonly Vector3 LandingCenter = new Vector3(0f, 0f, 380f);
    private const float LandingHeight = 180f;
    private const float LandingSize = 36f;
    private const int IgnoreRaycastLayer = 2;
    private const int FlagCount = 4;

    private static Font font;
    private static Camera mainCamera;
    private static AudioSource uiClick;
    private static AudioClip windClip, cityClip, motorClip;
    private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    // ------------------------------------------------------------------------------------------
    // MENÚ: CONSTRUIR ESCENA
    // ------------------------------------------------------------------------------------------

    [MenuItem("Al Filo/Construir escena", priority = 0)]
    public static void BuildScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Al Filo", "Sal del modo Play antes de construir la escena.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!Application.isBatchMode && File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Al Filo", $"{ScenePath} ya existe. ¿Regenerarla desde cero?", "Regenerar", "Cancelar"))
            return;

        try
        {
            Progress("Recursos", 0.05f);
            EnsureFolder(MatDir); EnsureFolder(GenDir); EnsureFolder(AudioDir); EnsureFolder("Assets/Scenes");
            CreateMaterials();
            Sprite vignetteSprite = CreateSprite(GenDir + "/Vineta.png", 256, r => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.18f, 0.5f, r)));
            Sprite ringSprite = CreateSprite(GenDir + "/Reticulo.png", 128, r => Mathf.InverseLerp(0.62f, 0.7f, r) * (1f - Mathf.InverseLerp(0.92f, 1f, r)));
            Sprite dotSprite = CreateSprite(GenDir + "/PuntoMira.png", 32, r => 1f - Mathf.InverseLerp(0.7f, 1f, r));
            AudioClip clickClip = CreateWav(AudioDir + "/Click.wav", 0.08f,
                t => Mathf.Sin(2f * Mathf.PI * 1400f * t) * Mathf.Exp(-t * 60f));
            AudioClip pickupClip = CreateWav(AudioDir + "/Recoger.wav", 0.45f,
                t => Mathf.Sin(2f * Mathf.PI * (t < 0.12f ? 880f : 1320f) * t) * Mathf.Exp(-t * 7f));
            AudioClip hitClip = CreateWav(AudioDir + "/Golpe.wav", 0.6f,
                t => (Mathf.Sin(2f * Mathf.PI * 523f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1231f * t) +
                      0.4f * Mathf.Sin(2f * Mathf.PI * 2087f * t)) * 0.5f * Mathf.Exp(-t * 9f));
            AudioClip achievementClip = CreateWav(AudioDir + "/Logro.wav", 0.7f,
                t => Mathf.Sin(2f * Mathf.PI * (t < 0.15f ? 660f : t < 0.3f ? 880f : 1320f) * t) * Mathf.Exp(-t * 4f));
            // Bucles ambientales provisionales (ruido filtrado y zumbido), sin assets externos
            windClip = CreateLoopWav(AudioDir + "/Viento.wav", 4f, NoiseLoop(4f, 7, cutoff: 0.02f, gain: 9f, wobbleHz: 0.5f));
            cityClip = CreateLoopWav(AudioDir + "/Ciudad.wav", 6f, NoiseLoop(6f, 11, cutoff: 0.006f, gain: 18f, wobbleHz: 0.33f));
            motorClip = CreateLoopWav(AudioDir + "/Motor.wav", 2f, MotorLoop(2f));
            font = LoadFont();

            Progress("Escena y entorno", 0.2f);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupEnvironment();

            Progress("Jugador", 0.3f);
            var player = BuildPlayer(vignetteSprite, ringSprite, dotSprite, clickClip);

            Progress("GameManager", 0.35f);
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            var mic = gmGo.AddComponent<MicrophoneLoudness>();
            var jump = gmGo.AddComponent<JumpTrigger>();
            var flow = gmGo.AddComponent<SceneFlow>();
            gmGo.AddComponent<CardboardStartup>();   // Práctica 5: QR del visor, botones X / engranaje, recentrar
            var achievements = gmGo.AddComponent<Achievements>();
            var achievementsUI = gmGo.AddComponent<AchievementsUI>();
            SetRef(jump, "microphone", mic);
            SetRef(achievements, "jumpTrigger", jump);
            SetInt(achievements, "totalFlags", FlagCount);

            Progress("Rascacielos y montacargas", 0.45f);
            BuildTower();
            var elevator = BuildElevator(player.rig.transform);

            Progress("Menú", 0.5f);
            var menu = BuildMenu(elevator.transform, gm, flow, out Text comfortLabel, out Text locomotionLabel);

            Progress("Viga y banderas", 0.55f);
            BuildBeam(pickupClip);
            BuildDebris(hitClip);
            GameObject jumpPanel = BuildJumpPanel(out GazeButton jumpButton);
            SetRef(jump, "shoutHintUI", jumpPanel);
            SetRef(jump, "jumpButton", jumpButton);

            Progress("Panel final", 0.6f);
            GameObject endPanel = BuildEndPanel(player.rig.transform, flow, out Text endScore, out Text endAchievements);
            var achievementSound = CreateAudio("Audio_Logro", mainCamera.transform, Vector3.zero, achievementClip, loop: false, playOnAwake: false, 1f, 10f, spatialBlend: 0f);
            SetRef(achievementsUI, "achievements", achievements);
            SetRef(achievementsUI, "toast", player.toastText);
            SetRef(achievementsUI, "endList", endAchievements);
            SetRef(achievementsUI, "sound", achievementSound);

            Progress("Ciudad", 0.7f);
            BuildCity();
            BuildLandingBuilding();

            Progress("Audio", 0.85f);
            BuildAmbientAudio();

            // SceneFlow: une estado del juego con UI y locomoción
            SetRef(flow, "menuRoot", menu);
            SetRef(flow, "endPanel", endPanel);
            SetRef(flow, "endScoreText", endScore);
            SetRef(flow, "hudScoreText", player.hudText);
            SetRef(flow, "comfortLabel", comfortLabel);
            SetRef(flow, "locomotionLabel", locomotionLabel);
            SetRef(flow, "stepDetector", player.step);
            SetRef(flow, "comfortVignette", player.comfort);
            SetRef(flow, "screenFader", player.fader);
            SetRef(flow, "playerRig", player.rig.transform);
            SetRef(flow, "head", mainCamera.transform);

            Progress("Guardando", 0.95f);
            SetupLighting();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("No se pudo guardar " + ScenePath);
            AddSceneToBuildSettings();
            AssetDatabase.SaveAssets();

            int problems = ValidateScene(scene);
            Debug.Log(problems == 0
                ? $"[Al Filo] Escena generada en {ScenePath} sin referencias nulas. Pulsa Play (W = paso, Alt/clic derecho + ratón = mirar)."
                : $"[Al Filo] Escena generada en {ScenePath} con {problems} avisos (ver arriba).");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            mats.Clear();
        }
    }

    // ------------------------------------------------------------------------------------------
    // ENTORNO: cielo, sol horneable, niebla, lightmapping
    // ------------------------------------------------------------------------------------------

    private static void SetupEnvironment()
    {
        var sunGo = new GameObject("Sol");
        sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.86f);
        sun.intensity = 1.1f;
        sun.shadows = LightShadows.None;              // sin sombras en tiempo real (rendimiento móvil)
        sun.lightmapBakeType = LightmapBakeType.Mixed; // horneable: luz indirecta en lightmaps

        var sky = SaveMaterial("Cielo", Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunSize", 0.04f);
        sky.SetFloat("_AtmosphereThickness", 0.9f);
        sky.SetColor("_SkyTint", new Color(0.5f, 0.6f, 0.75f));
        sky.SetColor("_GroundColor", new Color(0.42f, 0.42f, 0.42f));
        sky.SetFloat("_Exposure", 1.2f);

        RenderSettings.skybox = sky;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.fog = true;                    // profundidad atmosférica; el horizonte sigue visible
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.88f);
        RenderSettings.fogStartDistance = 450f;
        RenderSettings.fogEndDistance = 1900f;
    }

    private static void SetupLighting()
    {
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingPath);
        if (!ls)
        {
            ls = new LightingSettings { name = "AlFiloLighting" };
            AssetDatabase.CreateAsset(ls, LightingPath);
        }
        ls.bakedGI = true;
        ls.realtimeGI = false;
        ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        ls.lightmapResolution = 1f;
        ls.lightmapMaxSize = 1024;
        ls.directionalityMode = LightmapsMode.NonDirectional;
        EditorUtility.SetDirty(ls);
        Lightmapping.lightingSettings = ls;
    }

    // ------------------------------------------------------------------------------------------
    // JUGADOR
    // ------------------------------------------------------------------------------------------

    private struct PlayerParts
    {
        public GameObject rig;
        public StepDetector step;
        public ComfortVignette comfort;
        public ScreenFader fader;
        public Text hudText;
        public Text toastText;
    }

    private static PlayerParts BuildPlayer(Sprite vignetteSprite, Sprite ringSprite, Sprite dotSprite, AudioClip clickClip)
    {
        var rig = new GameObject("PlayerRig") { tag = "Player", layer = IgnoreRaycastLayer };
        rig.transform.position = new Vector3(0f, ElevatorStartY, -1.5f);
        var capsule = rig.AddComponent<CapsuleCollider>();
        capsule.height = 1.8f;
        capsule.radius = 0.3f;
        capsule.center = new Vector3(0f, 0.9f, 0f);
        var rb = rig.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // Cámara (cabeza)
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.transform.SetParent(rig.transform, false);
        camGo.transform.localPosition = new Vector3(0f, EyeHeight, 0f);
        mainCamera = camGo.AddComponent<Camera>();
        mainCamera.nearClipPlane = 0.05f;
        mainCamera.farClipPlane = 2500f;
        mainCamera.clearFlags = CameraClearFlags.Skybox;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<HeadTracking>();
        var gaze = camGo.AddComponent<GazeInteractor>();

        uiClick = CreateAudio("Audio_ClickUI", camGo.transform, Vector3.zero, clickClip, loop: false, playOnAwake: false, 1f, 10f, spatialBlend: 0f);

        // Canvas pegado a la cámara a 1 m: viñeta, retículo, marcador y fundido
        Canvas camCanvas = CreateCanvas("CanvasCamara", camGo.transform, new Vector3(0f, 0f, 1f), new Vector2(1000f, 1000f));
        Image vignette = CreateImage("Vineta", camCanvas.transform, vignetteSprite, Color.black, new Vector2(4000f, 4000f), Vector2.zero);
        var vignetteGroup = AddCanvasGroup(vignette.gameObject);
        CreateImage("PuntoMira", camCanvas.transform, dotSprite, new Color(1f, 1f, 1f, 0.9f), new Vector2(10f, 10f), Vector2.zero);
        Image reticle = CreateImage("Reticulo", camCanvas.transform, ringSprite, new Color(1f, 0.82f, 0.2f), new Vector2(46f, 46f), Vector2.zero);
        reticle.type = Image.Type.Filled;
        reticle.fillMethod = Image.FillMethod.Radial360;
        reticle.fillOrigin = (int)Image.Origin360.Top;
        reticle.fillClockwise = true;
        reticle.fillAmount = 0f;
        Text hud = CreateText("Marcador", camCanvas.transform, "Puntos: 0", 34, new Vector2(0f, -300f), new Vector2(600f, 60f), Color.white);
        hud.gameObject.SetActive(false);
        Text toast = CreateText("AvisoLogro", camCanvas.transform, "", 36, new Vector2(0f, 220f), new Vector2(700f, 60f), new Color(1f, 0.82f, 0.2f), FontStyle.Bold);
        Image fade = CreateImage("Fundido", camCanvas.transform, null, Color.black, new Vector2(8000f, 8000f), Vector2.zero);
        var fadeGroup = AddCanvasGroup(fade.gameObject);

        SetRef(gaze, "reticleFill", reticle);
        SetInt(gaze, "interactableLayers", Physics.DefaultRaycastLayers); // ignora triggers de zona y al jugador

        // Componentes del rig
        var windGlide = CreateAudio("Audio_VientoPlaneo", rig.transform, new Vector3(0f, EyeHeight, 0f), windClip, loop: true, playOnAwake: false, 1f, 20f);

        var step = rig.AddComponent<StepDetector>();
        SetRef(step, "playerRig", rig.transform);
        SetRef(step, "head", camGo.transform);

        var wing = rig.AddComponent<WingsuitController>();
        SetRef(wing, "playerRig", rig.transform);
        SetRef(wing, "head", camGo.transform);
        SetRef(wing, "windAudio", windGlide);

        var comfort = rig.AddComponent<ComfortVignette>();
        SetRef(comfort, "vignette", vignetteGroup);
        SetRef(comfort, "playerRig", rig.transform);

        var fader = rig.AddComponent<ScreenFader>();
        SetRef(fader, "fadeGroup", fadeGroup);

        var body = rig.AddComponent<PlayerBody>();
        SetRef(body, "playerRig", rig.transform);

        return new PlayerParts { rig = rig, step = step, comfort = comfort, fader = fader, hudText = hud, toastText = toast };
    }

    // ------------------------------------------------------------------------------------------
    // RASCACIELOS EN CONSTRUCCIÓN + GRÚA
    // ------------------------------------------------------------------------------------------

    private static void BuildTower()
    {
        var tower = new GameObject("Rascacielos").transform;
        float finished = ElevatorStartY;

        Prim(PrimitiveType.Cube, "Cuerpo", tower, new Vector3(0f, finished / 2f, TowerZ),
             new Vector3(TowerSize, finished, TowerSize), mats["Cristal"]);
        // Franjas de forjado cada 12 m: referencia de escala que refuerza la sensación de altura
        for (float y = 12f; y < finished; y += 12f)
            Prim(PrimitiveType.Cube, $"Franja_{y:0}", tower, new Vector3(0f, y, TowerZ),
                 new Vector3(TowerSize + 0.3f, 0.6f, TowerSize + 0.3f), mats["Hormigon"], collider: false);

        // Parte en obra: núcleo, forjados cada 4 m y pilares de acero
        Prim(PrimitiveType.Cube, "Nucleo", tower, new Vector3(0f, (finished + TopY) / 2f, TowerZ),
             new Vector3(8f, TopY - finished, 8f), mats["Hormigon"]);
        for (float y = finished + 4f; y <= TopY + 0.01f; y += 4f)
            Prim(PrimitiveType.Cube, $"Forjado_{y:0}", tower, new Vector3(0f, y - 0.15f, TowerZ),
                 new Vector3(TowerSize, 0.3f, TowerSize), mats["Hormigon"]);
        float e = TowerSize / 2f - 0.3f;
        foreach (float x in new[] { -e, 0f, e })
            foreach (float dz in new[] { -e, 0f, e })
            {
                if (x == 0f && dz == 0f) continue; // ahí está el núcleo
                Prim(PrimitiveType.Cube, "Pilar", tower, new Vector3(x, (finished + TopY) / 2f, TowerZ + dz),
                     new Vector3(0.5f, TopY - finished, 0.5f), mats["Acero"]);
            }

        // Grúa torre sobre la azotea (sin colisiones: es decorado)
        var crane = new GameObject("Grua").transform;
        crane.SetParent(tower, false);
        Vector3 mast = new Vector3(-8f, TopY, TowerZ - 8f);
        Prim(PrimitiveType.Cube, "Mastil", crane, mast + new Vector3(0f, 22.5f, 0f), new Vector3(1.8f, 45f, 1.8f), mats["Grua"], false);
        Prim(PrimitiveType.Cube, "Pluma", crane, mast + new Vector3(18f, 46f, 0f), new Vector3(60f, 1.4f, 1.4f), mats["Grua"], false);
        Prim(PrimitiveType.Cube, "Contrapeso", crane, mast + new Vector3(-9f, 45f, 0f), new Vector3(4f, 3f, 2.5f), mats["Hormigon"], false);
        Prim(PrimitiveType.Cube, "Cabina", crane, mast + new Vector3(1.6f, 43.5f, 0f), new Vector3(2.5f, 2.5f, 2.5f), mats["Panel"], false);
        Prim(PrimitiveType.Cube, "Torreta", crane, mast + new Vector3(0f, 51f, 0f), new Vector3(1f, 8f, 1f), mats["Grua"], false);
        Prim(PrimitiveType.Cube, "Cable", crane, mast + new Vector3(38f, 33.5f, 0f), new Vector3(0.08f, 25f, 0.08f), mats["Acero"], false);
        Prim(PrimitiveType.Cube, "CargaViga", crane, mast + new Vector3(38f, 20.8f, 0f), new Vector3(6f, 0.3f, 0.3f), mats["Acero"], false);
        CreateAudio("Audio_Grua", crane, mast + new Vector3(1.6f, 43.5f, 0f), motorClip, loop: true, playOnAwake: true, 20f, 250f).pitch = 0.6f;
    }

    private static GameObject BuildElevator(Transform playerRig)
    {
        // Guías verticales del montacargas pegadas a la fachada
        var rails = new GameObject("GuiasMontacargas").transform;
        foreach (float x in new[] { -1.75f, 1.75f })
            Prim(PrimitiveType.Cube, "Guia", rails, new Vector3(x, (TopY + 5f) / 2f, -2.85f), new Vector3(0.3f, TopY + 5f, 0.3f), mats["Acero"]);
        Prim(PrimitiveType.Cube, "Travesano", rails, new Vector3(0f, TopY + 5f, -2.85f), new Vector3(3.8f, 0.3f, 0.3f), mats["Acero"]);

        // Plataforma móvil (abierta por delante, hacia la viga)
        var elevator = new GameObject("Montacargas");
        elevator.transform.position = new Vector3(0f, ElevatorStartY, -1.5f);
        var rb = elevator.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        Transform t = elevator.transform;
        Prim(PrimitiveType.Cube, "Plataforma", t, new Vector3(0f, -0.1f, 0f), new Vector3(3f, 0.2f, 3f), mats["Grua"], collider: true, isStatic: false);
        foreach (float h in new[] { 0.55f, 1.05f })
        {
            Prim(PrimitiveType.Cube, "Barandilla_Izq", t, new Vector3(-1.45f, h, 0f), new Vector3(0.06f, 0.06f, 3f), mats["Grua"], false, false);
            Prim(PrimitiveType.Cube, "Barandilla_Der", t, new Vector3(1.45f, h, 0f), new Vector3(0.06f, 0.06f, 3f), mats["Grua"], false, false);
            Prim(PrimitiveType.Cube, "Barandilla_Fondo", t, new Vector3(0f, h, -1.45f), new Vector3(3f, 0.06f, 0.06f), mats["Grua"], false, false);
        }
        foreach (float x in new[] { -1.45f, 1.45f })
            foreach (float z in new[] { -1.45f, 1.45f })
                Prim(PrimitiveType.Cube, "Poste", t, new Vector3(x, 0.55f, z), new Vector3(0.08f, 1.1f, 0.08f), mats["Grua"], false, false);

        var motor = CreateAudio("Audio_Montacargas", t, new Vector3(0f, -0.4f, -1.2f), motorClip, loop: true, playOnAwake: false, 3f, 60f);

        var lift = elevator.AddComponent<ElevatorLift>();
        SetRef(lift, "platform", t);
        SetRef(lift, "playerRig", playerRig);
        SetFloat(lift, "travelHeight", TopY - ElevatorStartY);
        SetRef(lift, "motorAudio", motor);
        return elevator;
    }

    // ------------------------------------------------------------------------------------------
    // MENÚ INICIAL (hijo del montacargas, a 2 m del jugador)
    // ------------------------------------------------------------------------------------------

    private static GameObject BuildMenu(Transform elevator, GameManager gm, SceneFlow flow, out Text comfortLabel, out Text locomotionLabel)
    {
        var menu = new GameObject("MenuInicial");
        menu.transform.SetParent(elevator, false);
        menu.transform.localPosition = new Vector3(0f, 1.6f, 2f);

        Prim(PrimitiveType.Quad, "Fondo", menu.transform, new Vector3(0f, 0f, 0.02f), new Vector3(1.7f, 1.35f, 1f), mats["Panel"], false, false);
        Canvas c = CreateCanvas("Textos", menu.transform, Vector3.zero, new Vector2(1700f, 1350f));
        CreateText("Titulo", c.transform, "AL FILO", 110, new Vector2(0f, 560f), new Vector2(1600f, 130f), new Color(1f, 0.82f, 0.2f), FontStyle.Bold);
        CreateText("Subtitulo", c.transform, "Experiencias extremas en RV", 42, new Vector2(0f, 470f), new Vector2(1600f, 60f), Color.white);
        CreateText("Aviso", c.transform,
            "<b>AVISO DE SEGURIDAD</b>\nJuega sentado o de pie en un espacio despejado.\n" +
            "Si notas mareo o malestar, quítate el visor y descansa.\n" +
            "El micrófono sirve para saltar (también puedes saltar mirando un botón).",
            34, new Vector2(0f, 270f), new Vector2(1560f, 280f), new Color(1f, 0.9f, 0.8f));
        CreateText("Instrucciones", c.transform, "Mira un botón 1,5 s o pulsa el botón del visor",
            30, new Vector2(0f, -620f), new Vector2(1600f, 50f), new Color(0.8f, 0.85f, 0.9f));

        var start = CreateGazeButton("Boton_Empezar", menu.transform, new Vector3(0f, -0.05f, -0.03f), new Vector2(0.8f, 0.2f), "EMPEZAR", "BotonVerde", out _);
        UnityEventTools.AddPersistentListener(start.onActivate, gm.StartGame);

        var comfort = CreateGazeButton("Boton_ModoConfort", menu.transform, new Vector3(0f, -0.27f, -0.03f), new Vector2(0.8f, 0.17f), "MODO CONFORT: SÍ", "Boton", out comfortLabel);
        UnityEventTools.AddPersistentListener(comfort.onActivate, flow.ToggleComfort);

        var walk = CreateGazeButton("Boton_Locomocion", menu.transform, new Vector3(0f, -0.46f, -0.03f), new Vector2(0.8f, 0.17f), "ANDAR: PASOS REALES", "Boton", out locomotionLabel);
        UnityEventTools.AddPersistentListener(walk.onActivate, flow.ToggleLocomotion);
        return menu;
    }

    // ------------------------------------------------------------------------------------------
    // VIGA, BANDERAS Y ZONAS
    // ------------------------------------------------------------------------------------------

    private static void BuildBeam(AudioClip pickupClip)
    {
        var beam = new GameObject("Viga").transform;
        // Perfil en I: el ala superior (0,4 m) es la superficie que se pisa
        Prim(PrimitiveType.Cube, "AlaSuperior", beam, new Vector3(0f, TopY - 0.02f, BeamLength / 2f), new Vector3(BeamWidth, 0.04f, BeamLength), mats["Acero"]);
        Prim(PrimitiveType.Cube, "Alma", beam, new Vector3(0f, TopY - 0.19f, BeamLength / 2f), new Vector3(0.06f, 0.3f, BeamLength), mats["Acero"], false);
        Prim(PrimitiveType.Cube, "AlaInferior", beam, new Vector3(0f, TopY - 0.36f, BeamLength / 2f), new Vector3(BeamWidth, 0.04f, BeamLength), mats["Acero"], false);
        Prim(PrimitiveType.Cube, "MarcaFinal", beam, new Vector3(0f, TopY + 0.005f, BeamLength - 1f), new Vector3(BeamWidth + 0.02f, 0.02f, 2f), mats["Peligro"], false);

        // Banderas recogibles (al atravesarlas o mirándolas)
        for (int i = 0; i < FlagCount; i++)
        {
            var flag = new GameObject($"Bandera_{i + 1}");
            flag.transform.SetParent(beam, false);
            flag.transform.position = new Vector3(0f, TopY, 4f + i * 4f);
            var box = flag.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.7f, 2f, 0.7f);
            box.center = new Vector3(0f, 1f, 0f);
            Prim(PrimitiveType.Cylinder, "Mastil", flag.transform, new Vector3(0.12f, 0.6f, 0f), new Vector3(0.04f, 0.6f, 0.04f), mats["Metal"], false, false);
            Prim(PrimitiveType.Cube, "Tela", flag.transform, new Vector3(0.34f, 1.05f, 0f), new Vector3(0.44f, 0.28f, 0.02f), mats["Bandera"], false, false);
            var col = flag.AddComponent<Collectible>();
            SetRef(col, "pickupClip", pickupClip);
        }

        var zones = new GameObject("Zonas").transform;
        CreateZone("Zona_InicioViga", zones, new Vector3(0f, TopY + 1f, 0.75f), new Vector3(2f, 2f, 1.5f), ZoneTrigger.ZoneType.BeamStart);
        CreateZone("Zona_FinViga", zones, new Vector3(0f, TopY + 1.2f, BeamLength - 1f), new Vector3(3f, 2.4f, 2f), ZoneTrigger.ZoneType.BeamEnd);
        // Caída: grande, bajo la viga. Empieza en z=0,5 para no tocar el hueco del montacargas.
        CreateZone("Zona_Caida", zones, new Vector3(0f, TopY - 15f, 25.25f), new Vector3(60f, 24f, 49.5f), ZoneTrigger.ZoneType.Fall);
        CreateZone("Zona_Aterrizaje", zones, new Vector3(LandingCenter.x, LandingHeight + 12f, LandingCenter.z),
                   new Vector3(LandingSize, 24f, LandingSize), ZoneTrigger.ZoneType.LandingTarget, 100);
    }

    /// <summary>
    /// Material de obra suelto sobre la viga (Práctica 2): Rigidbody dinámico, Physics Material con
    /// rebote y LooseDebris para tirarlo al vacío con la mirada (AddForce Impulse).
    /// </summary>
    private static void BuildDebris(AudioClip hitClip)
    {
        var bounce = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(PhysicsMatPath);
        if (!bounce)
        {
            bounce = new PhysicsMaterial("ReboteMetal");
            AssetDatabase.CreateAsset(bounce, PhysicsMatPath);
        }
        bounce.bounciness = 0.45f;
        bounce.dynamicFriction = 0.3f;
        bounce.staticFriction = 0.4f;
        bounce.bounceCombine = PhysicsMaterialCombine.Maximum;
        EditorUtility.SetDirty(bounce);

        var root = new GameObject("Escombros").transform;
        // (tipo, posición sobre la viga, escala, masa): fuera de la línea de las banderas
        var items = new (PrimitiveType shape, string name, Vector3 pos, Vector3 scale, float mass)[]
        {
            // Cubos y no cilindros: el cilindro primitivo lleva CapsuleCollider y rodaría solo por la viga.
            (PrimitiveType.Cube, "Tuerca", new Vector3(0.12f, TopY + 0.03f, 2.5f), new Vector3(0.08f, 0.05f, 0.08f), 0.2f),
            (PrimitiveType.Cube, "LataPintura", new Vector3(-0.1f, TopY + 0.105f, 9.5f), new Vector3(0.14f, 0.2f, 0.14f), 1f),
            (PrimitiveType.Cube, "Ladrillo", new Vector3(0.08f, TopY + 0.04f, 15f), new Vector3(0.1f, 0.07f, 0.2f), 2f),
        };
        foreach (var it in items)
        {
            var go = Prim(it.shape, it.name, root, it.pos, it.scale, mats["Metal"], collider: true, isStatic: false);
            go.GetComponent<Collider>().sharedMaterial = bounce;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = it.mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // cae 300 m: que no atraviese el suelo
            var debris = go.AddComponent<LooseDebris>();
            SetRef(debris, "hitClip", hitClip);
        }
    }

    private static GameObject BuildJumpPanel(out GazeButton jumpButton)
    {
        var panel = new GameObject("PanelSalto");
        panel.transform.position = new Vector3(0f, TopY + 1.8f, BeamLength + 3.5f);
        Prim(PrimitiveType.Quad, "Fondo", panel.transform, new Vector3(0f, 0f, 0.02f), new Vector3(2.4f, 1.2f, 1f), mats["Panel"], false, false);
        Canvas c = CreateCanvas("Textos", panel.transform, Vector3.zero, new Vector2(2400f, 1200f));
        CreateText("Grita", c.transform, "¡GRITA «¡YA!» PARA SALTAR!", 110, new Vector2(0f, 400f), new Vector2(2350f, 140f), new Color(1f, 0.82f, 0.2f), FontStyle.Bold);
        CreateText("Alternativa", c.transform, "o mira el botón", 56, new Vector2(0f, 270f), new Vector2(2300f, 80f), Color.white);
        // Sin listener persistente: JumpTrigger se suscribe por código con AddListener (Práctica 5.2).
        jumpButton = CreateGazeButton("Boton_Saltar", panel.transform, new Vector3(0f, -0.2f, -0.03f), new Vector2(1f, 0.3f), "SALTAR", "BotonVerde", out _);
        panel.SetActive(false); // JumpTrigger lo muestra en ReadyToJump
        return panel;
    }

    private static GameObject BuildEndPanel(Transform rig, SceneFlow flow, out Text scoreText, out Text achievementsText)
    {
        var panel = new GameObject("PanelFinal");
        panel.transform.SetParent(rig, false);
        panel.transform.localPosition = new Vector3(0f, 1.6f, 2.5f);
        Prim(PrimitiveType.Quad, "Fondo", panel.transform, new Vector3(0f, -0.1f, 0.02f), new Vector3(1.6f, 1.2f, 1f), mats["Panel"], false, false);
        Canvas c = CreateCanvas("Textos", panel.transform, Vector3.zero, new Vector2(1600f, 1000f));
        scoreText = CreateText("Resultado", c.transform, "¡ATERRIZAJE PERFECTO!\nPuntos: 0", 70, new Vector2(0f, 300f), new Vector2(1550f, 200f), new Color(1f, 0.82f, 0.2f), FontStyle.Bold);
        achievementsText = CreateText("Logros", c.transform, "Logros: ninguno", 40, new Vector2(0f, 60f), new Vector2(1550f, 240f), Color.white);
        var btn = CreateGazeButton("Boton_Reintentar", panel.transform, new Vector3(0f, -0.4f, -0.03f), new Vector2(0.9f, 0.2f), "VOLVER A JUGAR", "BotonVerde", out _);
        UnityEventTools.AddPersistentListener(btn.onActivate, flow.RestartWithFade);
        panel.SetActive(false);
        return panel;
    }

    // ------------------------------------------------------------------------------------------
    // CIUDAD Y EDIFICIO DE ATERRIZAJE
    // ------------------------------------------------------------------------------------------

    private static void BuildCity()
    {
        var city = new GameObject("Ciudad").transform;
        var ground = Prim(PrimitiveType.Plane, "Suelo", city, new Vector3(0f, 0f, 120f), new Vector3(170f, 1f, 170f), mats["Asfalto"]);
        ground.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;

        var rnd = new System.Random(1234);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        string[] palette = { "Edificio1", "Edificio2", "Edificio3", "Edificio4" };
        const float pitch = 60f;

        for (int gx = -10; gx <= 10; gx++)
            for (int gz = -9; gz <= 12; gz++)
            {
                float x = gx * pitch + R(-6f, 6f);
                float z = gz * pitch + 30f + R(-6f, 6f);
                if (Mathf.Abs(x) < 45f && z > -60f && z < 35f) continue;                         // rascacielos
                if (Mathf.Abs(x) < 45f && Mathf.Abs(z - LandingCenter.z) < 45f) continue;       // edificio destino

                if (rnd.NextDouble() < 0.06)
                {
                    Prim(PrimitiveType.Cube, "Parque", city, new Vector3(x, 0.25f, z), new Vector3(40f, 0.5f, 40f), mats["Cesped"])
                        .GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
                    continue;
                }
                float h = rnd.NextDouble() < 0.1 ? R(120f, 220f) : R(15f, 110f);
                bool inGlideCorridor = Mathf.Abs(x) < 75f && z > -20f && z < 460f;
                if (inGlideCorridor) h = Mathf.Min(h, 90f); // pasillo de planeo despejado
                float w = R(22f, 40f), d = R(22f, 40f);
                var b = Prim(PrimitiveType.Cube, "Edificio", city, new Vector3(x, h / 2f, z), new Vector3(w, h, d),
                             mats[palette[rnd.Next(palette.Length)]]);
                b.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes; // lightmaps solo para lo cercano
            }
    }

    private static void BuildLandingBuilding()
    {
        var root = new GameObject("EdificioAterrizaje").transform;
        Vector3 c = LandingCenter;
        Prim(PrimitiveType.Cube, "Cuerpo", root, new Vector3(c.x, LandingHeight / 2f, c.z), new Vector3(LandingSize, LandingHeight, LandingSize), mats["EdificioDestino"]);
        // Diana: discos concéntricos sobre la azotea
        float[] radii = { 13f, 9f, 5f, 1.8f };
        for (int i = 0; i < radii.Length; i++)
            Prim(PrimitiveType.Cylinder, $"Diana_{i}", root, new Vector3(c.x, LandingHeight + 0.02f + i * 0.012f, c.z),
                 new Vector3(radii[i] * 2f, 0.01f, radii[i] * 2f), mats[i % 2 == 0 ? "DianaBlanco" : "DianaRojo"], false);
        // Balizas en las esquinas para localizar la diana desde lejos
        float e = LandingSize / 2f - 1f;
        foreach (float dx in new[] { -e, e })
            foreach (float dz in new[] { -e, e })
            {
                Prim(PrimitiveType.Cube, "Baliza", root, new Vector3(c.x + dx, LandingHeight + 4f, c.z + dz), new Vector3(0.3f, 8f, 0.3f), mats["Metal"], false);
                Prim(PrimitiveType.Sphere, "Luz", root, new Vector3(c.x + dx, LandingHeight + 8.5f, c.z + dz), Vector3.one * 1.2f, mats["DianaRojo"], false);
            }
    }

    private static void BuildAmbientAudio()
    {
        var audio = new GameObject("AudioAmbiente").transform;
        CreateAudio("Audio_VientoAltura", audio, new Vector3(0f, TopY + 3f, BeamLength / 2f), windClip, true, true, 8f, 120f);
        CreateAudio("Audio_Ciudad_Bajo", audio, new Vector3(0f, 2f, 60f), cityClip, true, true, 80f, 1200f);
        CreateAudio("Audio_Ciudad_Destino", audio, new Vector3(0f, 2f, 300f), cityClip, true, true, 80f, 1200f);
    }

    // ------------------------------------------------------------------------------------------
    // MENÚ: CONFIGURAR ANDROID
    // ------------------------------------------------------------------------------------------

    [MenuItem("Al Filo/Configurar Android", priority = 1)]
    public static void ConfigureAndroid()
    {
        var log = new StringBuilder();
        NamedBuildTarget android = NamedBuildTarget.Android;

        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        // Extras que pide el Quickstart de Cardboard
        PlayerSettings.Android.optimizedFramePacing = false;
        PlayerSettings.Android.forceInternetPermission = true;
        log.AppendLine("IL2CPP, ARM64, API mínima 26, OpenGLES3, Landscape Left, sin Optimized Frame Pacing e Internet Access = Require.");

        bool inputChanged = SetActiveInputHandlingBoth(log);
        log.AppendLine(ConfigureCardboardGradle());
        AssetDatabase.SaveAssets();

        if (!Application.isBatchMode && EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                log.AppendLine("AVISO: el módulo Android Build Support no está instalado (Unity Hub → Add modules).");
            else if (EditorUtility.DisplayDialog("Al Filo", "¿Cambiar ahora la plataforma activa a Android? (reimporta los assets)", "Cambiar", "Más tarde"))
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        log.AppendLine(EnableCardboardLoader());
        Debug.Log("[Al Filo] Configurar Android:\n" + log);

        if (inputChanged && !Application.isBatchMode &&
            EditorUtility.DisplayDialog("Al Filo", "Active Input Handling = Both requiere reiniciar Unity. ¿Reiniciar ahora?", "Reiniciar", "Luego"))
            EditorApplication.OpenProject(Directory.GetCurrentDirectory());
    }

    /// <summary>XR Plug-in Management → Android → Cardboard XR Plugin, con inicio automático de XR.</summary>
    private static string EnableCardboardLoader()
    {
        const BuildTargetGroup group = BuildTargetGroup.Android;
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget perTarget))
        {
            EnsureFolder("Assets/XR");
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perTarget, true);
        }
        if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
        if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

        XRGeneralSettings settings = perTarget.SettingsForBuildTarget(group);
        settings.InitManagerOnStart = true;
        EditorUtility.SetDirty(settings);

        bool active = settings.Manager.activeLoaders.Any(l => l && l.GetType().FullName == CardboardLoader);
        if (!active) active = XRPackageMetadataStore.AssignLoader(settings.Manager, CardboardLoader, group);
        return active
            ? "XR Plug-in Management (Android): Cardboard XR Plugin activado."
            : "AVISO: no se pudo activar Cardboard en XR Plug-in Management; márcalo a mano.";
    }

    private const string CardboardLoader = "Google.XR.Cardboard.XRLoader";

    private static bool SetActiveInputHandlingBoth(StringBuilder log)
    {
        // No hay API pública: se edita el campo serializado de PlayerSettings (0 = antiguo, 1 = nuevo, 2 = ambos).
        var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault(o => o is PlayerSettings);
        var prop = settings ? new SerializedObject(settings).FindProperty("activeInputHandler") : null;
        if (prop == null) { log.AppendLine("AVISO: no se pudo leer Active Input Handling; ponlo a Both a mano."); return false; }
        if (prop.intValue == 2) { log.AppendLine("Active Input Handling ya estaba en Both."); return false; }
        prop.intValue = 2;
        prop.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("Active Input Handling = Both (requiere reiniciar el editor).");
        return true;
    }

    // Dependencias que pide el Quickstart de Cardboard XR Plugin para Unity.
    private static readonly string[] CardboardDeps =
    {
        "androidx.appcompat:appcompat:1.6.1",
        "com.google.android.gms:play-services-vision:20.1.3",
        "com.google.android.material:material:1.12.0",
        "com.google.protobuf:protobuf-javalite:3.19.4",
    };

    private static string ConfigureCardboardGradle()
    {
        string templates;
        try
        {
            templates = Path.Combine(BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None), "Tools", "GradleTemplates");
        }
        catch (Exception) { templates = null; }
        if (templates == null || !Directory.Exists(templates))
            return "AVISO: sin módulo Android no se pudieron crear las plantillas Gradle de Cardboard.";

        const string dir = "Assets/Plugins/Android";
        Directory.CreateDirectory(dir);
        var notes = new StringBuilder();

        string main = dir + "/mainTemplate.gradle";
        if (!File.Exists(main)) File.Copy(Path.Combine(templates, "mainTemplate.gradle"), main);
        string text = File.ReadAllText(main);
        foreach (string dep in CardboardDeps)
        {
            string groupArtifact = dep.Substring(0, dep.LastIndexOf(':'));
            if (text.Contains(groupArtifact)) continue;
            if (!text.Contains("**DEPS**")) { notes.AppendLine($"AVISO: añade a mano en {main}: implementation '{dep}'"); continue; }
            text = text.Replace("**DEPS**", $"    implementation '{dep}'\n**DEPS**");
        }
        File.WriteAllText(main, text);

        string props = dir + "/gradleTemplate.properties";
        if (!File.Exists(props)) File.Copy(Path.Combine(templates, "gradleTemplate.properties"), props);
        string p = File.ReadAllText(props);
        foreach (string line in new[] { "android.useAndroidX=true", "android.enableJetifier=true" })
        {
            if (p.Contains(line.Split('=')[0])) continue;
            p = p.Contains("**ADDITIONAL_PROPERTIES**")
                ? p.Replace("**ADDITIONAL_PROPERTIES**", line + "\n**ADDITIONAL_PROPERTIES**")
                : p.TrimEnd() + "\n" + line + "\n";
        }
        File.WriteAllText(props, p);

        AssetDatabase.ImportAsset(main);
        AssetDatabase.ImportAsset(props);
        notes.Append("Plantillas Gradle de Cardboard (mainTemplate.gradle y gradleTemplate.properties) listas.");
        return notes.ToString();
    }

    // ------------------------------------------------------------------------------------------
    // UTILIDADES: primitivas, materiales, UI, audio, recursos generados
    // ------------------------------------------------------------------------------------------

    /// <summary>Primitiva con material. La posición es local al padre (los padres estáticos están en el origen).</summary>
    private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale,
                                   Material mat, bool collider = true, bool isStatic = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        if (isStatic)
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
        return go;
    }

    private static void CreateMaterials()
    {
        Mat("Hormigon", new Color(0.62f, 0.62f, 0.6f));
        Mat("Cristal", new Color(0.32f, 0.45f, 0.55f));
        Mat("Acero", new Color(0.75f, 0.28f, 0.15f));   // vigas pintadas de minio
        Mat("Grua", new Color(0.95f, 0.72f, 0.1f));
        Mat("Metal", new Color(0.8f, 0.8f, 0.82f));
        Mat("Peligro", new Color(1f, 0.85f, 0f), unlit: true);
        Mat("Bandera", new Color(0.9f, 0.12f, 0.12f), unlit: true);
        Mat("Asfalto", new Color(0.24f, 0.25f, 0.27f));
        Mat("Cesped", new Color(0.3f, 0.5f, 0.25f));
        Mat("Edificio1", new Color(0.55f, 0.58f, 0.62f));
        Mat("Edificio2", new Color(0.72f, 0.68f, 0.6f));
        Mat("Edificio3", new Color(0.45f, 0.5f, 0.58f));
        Mat("Edificio4", new Color(0.8f, 0.78f, 0.74f));
        Mat("EdificioDestino", new Color(0.35f, 0.38f, 0.45f));
        Mat("DianaRojo", new Color(0.9f, 0.1f, 0.1f), unlit: true);
        Mat("DianaBlanco", Color.white, unlit: true);
        Mat("Panel", new Color(0.08f, 0.1f, 0.14f), unlit: true);
        Mat("Boton", new Color(0.2f, 0.4f, 0.75f), unlit: true);
        Mat("BotonVerde", new Color(0.15f, 0.6f, 0.3f), unlit: true);
    }

    private static void Mat(string name, Color color, bool unlit = false)
    {
        bool urp = GraphicsSettings.currentRenderPipeline != null;
        string shaderName = urp
            ? (unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Simple Lit")
            : (unlit ? "Unlit/Color" : "Standard");
        Shader shader = Shader.Find(shaderName) ?? Shader.Find("Standard");
        var m = SaveMaterial(name, shader);
        m.color = color; // _Color (Built-in) o _BaseColor (URP, [MainColor])
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.05f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
        mats[name] = m;
    }

    private static Material SaveMaterial(string name, Shader shader)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        else m.shader = shader;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Canvas CreateCanvas(string name, Transform parent, Vector3 localPos, Vector2 sizePx)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = mainCamera;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = sizePx;
        rt.localPosition = localPos;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one * 0.001f; // 1 px = 1 mm
        return canvas;
    }

    private static Text CreateText(string name, Transform parent, string content, int size, Vector2 pos, Vector2 box,
                                   Color color, FontStyle style = FontStyle.Normal)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        return t;
    }

    private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return img;
    }

    private static CanvasGroup AddCanvasGroup(GameObject go)
    {
        var g = go.AddComponent<CanvasGroup>();
        g.alpha = 0f;
        g.interactable = false;
        g.blocksRaycasts = false;
        return g;
    }

    /// <summary>Botón 3D por mirada: raíz con BoxCollider + GazeButton, cubo visual y etiqueta.</summary>
    private static GazeButton CreateGazeButton(string name, Transform parent, Vector3 localPos, Vector2 size,
                                               string label, string matName, out Text labelText)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPos;
        var box = root.AddComponent<BoxCollider>();
        box.size = new Vector3(size.x, size.y, 0.06f);

        const float depth = 0.04f;
        var visual = Prim(PrimitiveType.Cube, "Visual", root.transform, Vector3.zero, new Vector3(size.x, size.y, depth), mats[matName], false, false);

        Canvas c = CreateCanvas("Etiqueta", root.transform, new Vector3(0f, 0f, -depth / 2f - 0.003f), size * 1000f);
        labelText = CreateText("Texto", c.transform, label, Mathf.RoundToInt(size.y * 1000f * 0.45f), Vector2.zero, size * 1000f, Color.white, FontStyle.Bold);

        var btn = root.AddComponent<GazeButton>();
        SetRef(btn, "targetRenderer", visual.GetComponent<MeshRenderer>());
        SetColor(btn, "normalColor", mats[matName].color);
        SetRef(btn, "clickSound", uiClick);
        if (btn.onActivate == null) btn.onActivate = new UnityEngine.Events.UnityEvent();
        return btn;
    }

    private static void CreateZone(string name, Transform parent, Vector3 center, Vector3 size, ZoneTrigger.ZoneType type, int bonus = 100)
    {
        var go = new GameObject(name) { layer = IgnoreRaycastLayer }; // no bloquea la mirada
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        var zone = go.AddComponent<ZoneTrigger>();
        Set(zone, "type", p => p.enumValueIndex = (int)type);
        SetInt(zone, "landingBonus", bonus);
    }

    private static AudioSource CreateAudio(string name, Transform parent, Vector3 localPos, AudioClip clip, bool loop, bool playOnAwake,
                                           float minDistance, float maxDistance, float spatialBlend = 1f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = loop;
        src.playOnAwake = playOnAwake;
        src.spatialBlend = spatialBlend;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = minDistance;
        src.maxDistance = maxDistance;
        src.dopplerLevel = 0f; // evita cambios de tono raros al planear
        return src;
    }

    private static Font LoadFont()
    {
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }

    /// <summary>Genera una textura radial (blanca con alfa) y la importa como Sprite. r = 0 centro, 1 borde.</summary>
    private static Sprite CreateSprite(string path, int size, Func<float, float> alphaFromRadius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color32[size * size];
        float half = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude / half;
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alphaFromRadius(r)) * 255f));
            }
        tex.SetPixels32(px);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private const int SampleRate = 44100;

    /// <summary>Genera un WAV mono de 16 bits (sonidos provisionales de interfaz).</summary>
    private static AudioClip CreateWav(string path, float seconds, Func<float, float> wave)
    {
        var samples = new float[Mathf.CeilToInt(seconds * SampleRate)];
        for (int i = 0; i < samples.Length; i++) samples[i] = wave(i / (float)SampleRate);
        return WriteWav(path, samples);
    }

    /// <summary>
    /// WAV en bucle sin chasquido: se generan 'seconds' + 0,25 s y la cola se funde con el principio.
    /// </summary>
    private static AudioClip CreateLoopWav(string path, float seconds, float[] raw)
    {
        int n = Mathf.CeilToInt(seconds * SampleRate);
        int fade = raw.Length - n;
        var samples = new float[n];
        Array.Copy(raw, samples, n);
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            samples[i] = raw[i] * k + raw[n + i] * (1f - k);
        }
        WriteWav(path, samples);
        var imp = (AudioImporter)AssetImporter.GetAtPath(path);
        var s = imp.defaultSampleSettings;
        s.loadType = AudioClipLoadType.CompressedInMemory;
        imp.defaultSampleSettings = s;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    /// <summary>Ruido blanco filtrado (paso bajo de un polo) con un vaivén lento de volumen: viento / ciudad.</summary>
    private static float[] NoiseLoop(float seconds, int seed, float cutoff, float gain, float wobbleHz)
    {
        var rnd = new System.Random(seed);
        var raw = new float[Mathf.CeilToInt((seconds + 0.25f) * SampleRate)];
        float y = 0f;
        for (int i = 0; i < raw.Length; i++)
        {
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            y += cutoff * (white - y);
            float t = i / (float)SampleRate;
            float wobble = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * wobbleHz * t);
            raw[i] = Mathf.Clamp(y * gain * wobble, -1f, 1f) * 0.6f;
        }
        return raw;
    }

    /// <summary>Zumbido de motor eléctrico: fundamental de 50 Hz con armónicos y algo de ruido.</summary>
    private static float[] MotorLoop(float seconds)
    {
        var rnd = new System.Random(3);
        var raw = new float[Mathf.CeilToInt((seconds + 0.25f) * SampleRate)];
        for (int i = 0; i < raw.Length; i++)
        {
            float t = i / (float)SampleRate;
            float hum = Mathf.Sin(2f * Mathf.PI * 50f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 100f * t) +
                        0.3f * Mathf.Sin(2f * Mathf.PI * 150f * t) + 0.15f * Mathf.Sin(2f * Mathf.PI * 300f * t);
            raw[i] = (hum * 0.3f + (float)(rnd.NextDouble() * 2.0 - 1.0) * 0.05f) * 0.7f;
        }
        return raw;
    }

    private static AudioClip WriteWav(string path, float[] samples)
    {
        const int rate = SampleRate;
        int n = samples.Length;
        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms))
        {
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
            for (int i = 0; i < n; i++)
                w.Write((short)(Mathf.Clamp(samples[i], -1f, 1f) * 0.8f * short.MaxValue));
            w.Flush();
            File.WriteAllBytes(path, ms.ToArray());
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static void AddSceneToBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void Progress(string step, float t) =>
        EditorUtility.DisplayProgressBar("Al Filo: construyendo escena", step, t);

    // --- SerializedObject: asigna campos privados [SerializeField] y falla claro si alguno no existe ---

    private static void Set(Object target, string field, Action<SerializedProperty> setter)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field)
                ?? throw new InvalidOperationException($"{target.GetType().Name} no tiene el campo serializado '{field}'.");
        setter(p);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetRef(Object t, string f, Object v) => Set(t, f, p => p.objectReferenceValue = v);
    private static void SetFloat(Object t, string f, float v) => Set(t, f, p => p.floatValue = v);
    private static void SetInt(Object t, string f, int v) => Set(t, f, p => p.intValue = v);
    private static void SetColor(Object t, string f, Color v) => Set(t, f, p => p.colorValue = v);

    /// <summary>Comprueba que ningún campo de referencia de los scripts del juego queda vacío.</summary>
    private static int ValidateScene(Scene scene)
    {
        int problems = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                string scriptPath = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(mb));
                if (!scriptPath.StartsWith("Assets/Scripts")) continue;

                var it = new SerializedObject(mb).GetIterator();
                while (it.NextVisible(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.name == "m_Script") continue;
                    if (it.propertyPath.Contains("m_PersistentCalls")) continue;
                    if (it.objectReferenceValue == null)
                    {
                        Debug.LogWarning($"[Al Filo] Referencia nula: {mb.gameObject.name}.{mb.GetType().Name}.{it.propertyPath}", mb);
                        problems++;
                    }
                }
                if (mb is GazeButton gb && gb.onActivate.GetPersistentEventCount() == 0 && gb.name != "Boton_Saltar") // JumpTrigger usa AddListener
                {
                    Debug.LogWarning($"[Al Filo] {gb.name} no tiene acción en onActivate.", gb);
                    problems++;
                }
            }
        return problems;
    }
}
