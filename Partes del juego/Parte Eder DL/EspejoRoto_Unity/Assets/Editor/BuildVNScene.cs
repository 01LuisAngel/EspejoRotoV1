using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EspejoRoto.EditorTools
{
    /// <summary>Genera Assets/Scenes/MainScene.unity con toda la jerarquía enlazada.</summary>
    [InitializeOnLoad]
    public static class BuildVNScene
    {
        private const string ScenePath = "Assets/Scenes/MainScene.unity";
        private const string SpriteFolder = "Assets/Sprites";
        private const string GeneratedFolder = "Assets/Generated";

        private static VNManager vn;
        private static Font editorFont;

        static BuildVNScene()
        {
            EditorApplication.delayCall += AutoBuild;
        }

        private static void AutoBuild()
        {
            if (File.Exists(ScenePath) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += AutoBuild;
                return;
            }
            if (!File.Exists(SpriteFolder + "/pantalla_titulo.png"))
            {
                Debug.LogWarning("[Espejo Roto] Faltan los sprites. Ejecuta extract_assets.py y usa el menú Espejo Roto > Construir Escena.");
                return;
            }
            Build();
        }

        [MenuItem("Espejo Roto/Construir Escena")]
        public static void BuildFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        private static void Build()
        {
            PrepareSprites();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            editorFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // ---------------- cámara, audio y eventos
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = NoirTheme.Background;
            camera.cullingMask = 0;
            cameraObject.AddComponent<AudioListener>();
            ProceduralAudio audioDirector = cameraObject.AddComponent<ProceduralAudio>();
            AssignClips(audioDirector);

            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>().sendNavigationEvents = false;   // Espacio/Enter los gestiona VNManager
            events.AddComponent<StandaloneInputModule>();

            var game = new GameObject("Espejo Roto");
            FontProvider fonts = game.AddComponent<FontProvider>();
            fonts.typewriterAsset = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SpecialElite-Regular.ttf");
            fonts.serifAsset = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/CormorantGaramond-SemiBold.ttf");
            vn = game.AddComponent<VNManager>();
            vn.audioDirector = audioDirector;

            // ---------------- lienzo 16:9
            var canvasObject = new GameObject("Canvas", typeof(RectTransform));
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            RectTransform stageRoot = Node("Stage", canvasObject.transform);
            Center(stageRoot, Vector2.zero, new Vector2(1920f, 1080f));
            stageRoot.gameObject.AddComponent<StageScaler>().canvasRect = (RectTransform)canvasObject.transform;
            stageRoot.gameObject.AddComponent<RectMask2D>();
            Picture("Negro", stageRoot, null, Color.black);

            OverlayScreens screens = game.AddComponent<OverlayScreens>();
            vn.screens = screens;

            BuildStage(stageRoot);
            BuildFolder(stageRoot);
            BuildClickCatcher(stageRoot);
            HUDController hud = game.AddComponent<HUDController>();
            vn.hud = hud;
            BuildHud(stageRoot, hud);
            BuildDialogue(stageRoot, game.AddComponent<DialogueUI>());
            BuildTitle(stageRoot, screens);
            BuildPause(stageRoot, hud);

            var panels = new List<OverlayPanel>
            {
                BuildNamePanel(stageRoot, screens),
                BuildSlotsPanel(stageRoot, screens),
                BuildExitPanel(stageRoot),
                BuildByePanel(stageRoot),
                BuildLogPanel(stageRoot, screens),
                BuildOptionsPanel(stageRoot, screens),
                BuildProfilesPanel(stageRoot, screens),
                BuildCreditsPanel(stageRoot)
            };
            screens.panels = panels.ToArray();
            BuildEnding(stageRoot, screens);
            BuildToast(stageRoot, hud);
            BuildBrightness(stageRoot, screens);

            // Estado inicial visible en el Editor: pantalla de título.
            foreach (OverlayPanel panel in panels) panel.root.SetActive(false);
            screens.endingScreen.SetActive(false);
            hud.pausePanel.SetActive(false);
            hud.hudRoot.SetActive(false);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.36f, 0.38f);

            PlayerSettings.productName = "Espejo Roto";
            PlayerSettings.colorSpace = ColorSpace.Gamma;   // mezcla de transparencias como en el navegador
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("[Espejo Roto] No se pudo guardar la escena.");
                return;
            }
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Espejo Roto] Escena creada en " + ScenePath + ". Pulsa Play.");
        }

        private static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
                if (entry.path != ScenePath) scenes.Add(entry);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ==================================================================== recursos
        private static void PrepareSprites()
        {
            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(SpriteFolder, "*.png"))
            {
                var importer = AssetImporter.GetAtPath(file.Replace('\\', '/')) as TextureImporter;
                if (importer != null && SpriteImportSettings.Configure(importer)) importer.SaveAndReimport();
            }
        }

        private static Sprite Art(string name)
        {
            string path = SpriteFolder + "/" + name + ".png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new FileNotFoundException("[Espejo Roto] Falta " + path + ". Ejecuta extract_assets.py.");
            return sprite;
        }

        private static void AssignClips(ProceduralAudio audioDirector)
        {
            audioDirector.overrideClips = new List<KeyedClip>();
            foreach (string key in new[] { "investigacion", "oficina", "suspenso", "forense", "revelacion" })
            {
                foreach (string extension in new[] { ".mp3", ".ogg", ".wav" })
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_" + key + extension);
                    if (clip == null) continue;
                    audioDirector.overrideClips.Add(new KeyedClip { key = key, clip = clip });
                    break;
                }
            }
        }

        // ==================================================================== escenario
        private static void BuildStage(RectTransform root)
        {
            StageController stage = vn.gameObject.AddComponent<StageController>();
            vn.stage = stage;

            RectTransform backgrounds = Node("Fondos", root);
            Stretch(backgrounds);
            stage.backgroundA = Picture("Fondo A", backgrounds, Art("fondo_cabana"), Color.white);
            stage.backgroundB = Picture("Fondo B", backgrounds, Art("fondo_cabana"), new Color(1f, 1f, 1f, 0f));

            string investigation = File.Exists(SpriteFolder + "/sala_investigacion.png")
                ? "sala_investigacion" : "fondo_investigacion";
            string[,] map =
            {
                { "cabana", "fondo_cabana" }, { "cafe", "fondo_cafe" }, { "inv", investigation },
                { "tarde", "fondo_sendero_tarde" }, { "noche", "fondo_sendero_noche" },
                { "pueblo", "fondo_pueblo" }, { "sala", "fondo_interrogatorio" }, { "hospital", "fondo_hospital" }
            };
            stage.backgrounds = new List<KeyedSprite>();
            for (int i = 0; i < map.GetLength(0); i++)
                stage.backgrounds.Add(new KeyedSprite { key = map[i, 0], sprite = Art(map[i, 1]) });

            stage.tint = Picture("Tinte", root, null, NoirTheme.Tint("cold"));

            RectTransform actors = Node("Personajes", root);
            Stretch(actors);
            stage.actors = new[]
            {
                Actor(actors, "D", "Douglas", "sprite_douglas", 0.58f),
                Actor(actors, "A", "Alina", "sprite_alina", 0.06f),
                Actor(actors, "X", "El Detective", "sprite_detective_sombra", 0.56f)
            };
        }

        private static SpriteActor Actor(RectTransform parent, string key, string name, string art, float left)
        {
            Sprite sprite = Art(art);
            const float height = 1080f * 1.18f;
            RectTransform rect = Node(name, parent);
            TopLeft(rect, 1920f * left, 1080f * 0.07f, height * sprite.rect.width / sprite.rect.height, height);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            Shadow shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.3f);
            shadow.effectDistance = new Vector2(8f, -6f);
            CanvasGroup group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            return new SpriteActor { key = key, rect = rect, group = group };
        }

        // ==================================================================== expediente 3D
        private static void BuildFolder(RectTransform root)
        {
            Directory.CreateDirectory(GeneratedFolder);
            AssetDatabase.Refresh();

            RectTransform container = Node("Expediente 3D (UI)", root);
            TopLeft(container, 0f, 70f, 1920f, 718f);
            ForensicFolder3D folder = container.gameObject.AddComponent<ForensicFolder3D>();
            vn.folder = folder;
            CanvasGroup group = container.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            folder.group = group;

            RectTransform view = Node("Vista", container);
            Stretch(view);
            folder.view = view;
            Picture("Sombra", view, Art("ui_sombra_objeto"), Color.white);
            Image rays = Picture("Rayos", view, Art("ui_rayos"), Color.white);
            Center(rays.rectTransform, Vector2.zero, Vector2.one * 775f);
            folder.rays = rays.rectTransform;
            Image halo = Picture("Halo", view, Art("ui_halo"), Color.white);
            Center(halo.rectTransform, Vector2.zero, Vector2.one * 660f);
            folder.halo = halo.rectTransform;

            var texture = LoadOrCreate(GeneratedFolder + "/ExpedienteRT.renderTexture",
                () => new RenderTexture(1920, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 });
            RectTransform output = Node("Render", view);
            Stretch(output);
            RawImage raw = output.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;

            folder.motes = Particles(view, "Mota", Art("ui_mota"), 90, new Color(1f, 0.85f, 0.59f, 0.8f), 15f);
            folder.sparks = Particles(view, "Destello", Art("ui_destello"), 10, Color.white, 50f);

            // Montaje 3D, lejos de la cámara principal.
            var rig = new GameObject("Expediente 3D (escena)");
            rig.transform.position = new Vector3(0f, 1000f, 0f);
            folder.rigRoot = rig;

            var cameraObject = new GameObject("Camara expediente");
            cameraObject.transform.SetParent(rig.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0.15f, -7.2f);
            cameraObject.transform.localRotation = Quaternion.LookRotation(-new Vector3(0f, 0.15f, -7.2f));
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 20f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.allowHDR = false;
            camera.targetTexture = texture;
            folder.folderCamera = camera;

            AddLight(rig.transform, "Luz principal", LightType.Spot, new Vector3(1.2f, 4.2f, -3.5f), NoirTheme.Hex("#ffe2b0"), 2.2f, 20f);
            AddLight(rig.transform, "Relleno", LightType.Directional, new Vector3(-2f, 0.5f, -5f), NoirTheme.Hex("#fff1dc"), 0.65f, 0f);
            AddLight(rig.transform, "Contraluz frio", LightType.Point, new Vector3(-2.8f, 0.6f, 1.8f), NoirTheme.Hex("#6fb4ff"), 2.4f, 12f);
            AddLight(rig.transform, "Contraluz dorado", LightType.Point, new Vector3(2.8f, -0.4f, 1.8f), NoirTheme.Hex("#ffb55a"), 2.2f, 12f);

            var pivot = new GameObject("Pivote");
            pivot.transform.SetParent(rig.transform, false);
            folder.pivot = pivot.transform;
            BuildFolderModel(pivot.transform);
        }

        private static void BuildFolderModel(Transform pivot)
        {
            var model = new GameObject("Carpeta forense");
            model.transform.SetParent(pivot, false);
            model.transform.localScale = Vector3.one * (2.5f / 2.7f);   // mismo encuadre que fit()
            model.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            const float w = 1.9f, h = 2.5f;

            Material kraft = Surface("Kraft", NoirTheme.Hex("#8f6c42"), 0.18f, 0.02f, null);
            Material paper = Surface("Papel", NoirTheme.Hex("#e9e3d2"), 0.05f, 0f, null);
            Material band = Surface("Banda", NoirTheme.Hex("#6e1713"), 0.45f, 0.02f, null);
            Material metal = Surface("Clip", NoirTheme.Hex("#c9ccd1"), 0.72f, 0.85f, null);
            Material front = Surface("Portada", Color.white, 0.18f, 0.02f, ModelTexture("tex_expediente_portada"));
            Material rear = Surface("Contraportada", Color.white, 0.18f, 0.02f, ModelTexture("tex_expediente_contraportada"));

            // El eje Z va invertido respecto a Three.js.
            Part(model.transform, PrimitiveType.Cube, "Portada", new Vector3(0f, 0f, -0.11f), new Vector3(w, h, 0.035f), kraft);
            Part(model.transform, PrimitiveType.Quad, "Portada impresa", new Vector3(0f, 0f, -0.129f), new Vector3(w, h, 1f), front);
            Part(model.transform, PrimitiveType.Cube, "Contraportada", new Vector3(0f, 0f, 0.11f), new Vector3(w, h, 0.035f), kraft);
            Part(model.transform, PrimitiveType.Quad, "Contraportada impresa", new Vector3(0f, 0f, 0.129f), new Vector3(w, h, 1f), rear)
                .localRotation = Quaternion.Euler(0f, 180f, 0f);
            Part(model.transform, PrimitiveType.Cube, "Lomo", new Vector3(-w / 2f, 0f, 0f), new Vector3(0.06f, h, 0.255f), kraft);
            Part(model.transform, PrimitiveType.Cube, "Pestana", new Vector3(0.42f, h / 2f + 0.09f, 0.11f), new Vector3(0.62f, 0.2f, 0.035f), kraft);
            float[] depths = { -0.055f, 0f, 0.055f };
            for (int i = 0; i < depths.Length; i++)
                Part(model.transform, PrimitiveType.Cube, "Hojas " + (i + 1),
                        new Vector3(0.04f + i * 0.025f, 0.02f + i * 0.02f, -depths[i]), new Vector3(w - 0.14f, h - 0.1f, 0.04f), paper)
                    .localRotation = Quaternion.Euler(0f, 0f, (i - 1) * 0.014f * Mathf.Rad2Deg);
            Part(model.transform, PrimitiveType.Cube, "Banda elastica", new Vector3(w * 0.33f, 0f, 0f), new Vector3(0.09f, h + 0.04f, 0.29f), band);

            var clip = new GameObject("Clip");
            clip.transform.SetParent(model.transform, false);
            clip.transform.localPosition = new Vector3(-0.52f, h / 2f - 0.04f, -0.14f);
            clip.transform.localScale = new Vector3(1f, 1.7f, 1f);
            clip.AddComponent<MeshFilter>().sharedMesh =
                LoadOrCreate(GeneratedFolder + "/ClipTorus.asset", () => Torus(0.12f, 0.022f, 32, 10));
            clip.AddComponent<MeshRenderer>().sharedMaterial = metal;
        }

        private static Transform Part(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private static Texture2D ModelTexture(string name)
        {
            string path = SpriteFolder + "/" + name + ".png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) throw new FileNotFoundException("[Espejo Roto] Falta " + path);
            return texture;
        }

        private static Material Surface(string name, Color color, float smoothness, float metallic, Texture2D texture)
        {
            Material material = LoadOrCreate(GeneratedFolder + "/" + name + ".mat",
                () => new Material(Shader.Find("Standard")));
            material.color = color;
            material.mainTexture = texture;
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T LoadOrCreate<T>(string path, System.Func<T> create) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Mesh Torus(float radius, float tube, int segments, int sides)
        {
            var vertices = new Vector3[(segments + 1) * (sides + 1)];
            var triangles = new int[segments * sides * 6];
            for (int i = 0; i <= segments; i++)
            {
                float u = i * Mathf.PI * 2f / segments;
                for (int j = 0; j <= sides; j++)
                {
                    float v = j * Mathf.PI * 2f / sides;
                    float ring = radius + tube * Mathf.Cos(v);
                    vertices[i * (sides + 1) + j] = new Vector3(ring * Mathf.Cos(u), ring * Mathf.Sin(u), tube * Mathf.Sin(v));
                }
            }
            int t = 0;
            for (int i = 0; i < segments; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = i * (sides + 1) + j;
                    int b = a + sides + 1;
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                }
            var mesh = new Mesh { vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddLight(Transform parent, string name, LightType type, Vector3 position, Color color, float intensity, float range)
        {
            var lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = position;
            lightObject.transform.localRotation = Quaternion.LookRotation(-position);
            Light light = lightObject.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.renderMode = LightRenderMode.ForcePixel;
            if (range > 0f) light.range = range;
            if (type == LightType.Spot) light.spotAngle = 51f;
        }

        private static Image[] Particles(RectTransform parent, string name, Sprite sprite, int count, Color color, float size)
        {
            var images = new Image[count];
            RectTransform holder = Node(name + "s", parent);
            Stretch(holder);
            for (int i = 0; i < count; i++)
            {
                images[i] = Picture(name + " " + i, holder, sprite, color);
                Center(images[i].rectTransform, Vector2.zero, Vector2.one * size);
            }
            return images;
        }

        // ==================================================================== juego
        private static void BuildClickCatcher(RectTransform root)
        {
            Image catcher = Picture("Clic para avanzar", root, null, Color.clear);
            catcher.raycastTarget = true;
            Button button = MakeButton(catcher.gameObject, catcher);
            UnityEventTools.AddVoidPersistentListener(button.onClick, vn.Advance);
        }

        private static void BuildHud(RectTransform root, HUDController hud)
        {
            RectTransform bar = Node("HUD", root);
            TopLeft(bar, 0f, 0f, 1920f, 84f);
            Image shade = bar.gameObject.AddComponent<Image>();
            shade.sprite = Art("ui_degradado_hud");
            hud.hudRoot = bar.gameObject;

            hud.chapterText = Label("Capitulo", bar, "", 26, NoirTheme.Gold2, FontRole.Serif, TextAnchor.MiddleLeft, FontStyle.Bold);
            TopLeft(hud.chapterText.rectTransform, 27f, 12f, 900f, 46f);
            Outlined(hud.chapterText, Color.black, 2f);

            string[] labels = { "Historial", "Guardar", "Cargar", "Menú" };
            string[] actions = { "log", "save", "load", "pause" };
            float[] widths = { 170f, 150f, 135f, 110f };
            float x = 1920f - 27f;
            for (int i = labels.Length - 1; i >= 0; i--)
            {
                x -= widths[i];
                Button button = NoirButton(bar, labels[i], 22, new Vector2(widths[i], 42f), out _);
                TopLeft((RectTransform)button.transform, x, 15f, widths[i], 42f);
                Link(button, actions[i]);
                x -= 19f;
            }

            hud.clockText = Label("Reloj", bar, "00:00", 23, Fade(NoirTheme.Text, 0.85f), FontRole.Typewriter, TextAnchor.MiddleRight);
            TopLeft(hud.clockText.rectTransform, x - 140f, 15f, 140f, 42f);
        }

        private static void BuildDialogue(RectTransform root, DialogueUI ui)
        {
            vn.dialogue = ui;
            BuildDocument(root, ui);
            BuildChoices(root, ui);

            RectTransform box = Node("Cuadro de dialogo", root);
            box.anchorMin = new Vector2(0f, 0f);
            box.anchorMax = new Vector2(1f, 0f);
            box.pivot = new Vector2(0.5f, 0f);
            box.anchoredPosition = new Vector2(0f, 38f);
            box.sizeDelta = new Vector2(-192f, 259f);
            ui.boxRoot = box.gameObject;
            ui.box = box;

            ChamferGraphic panel = Shape("Panel", box, new Color32(21, 27, 36, 235), new Color32(8, 11, 15, 240), NoirTheme.Hex("#59616b"), 1.5f);
            Stretch(panel.rectTransform);

            Image cracks = Picture("Grietas", box, Art("ui_grietas_cuadro"), Color.white);
            Anchor(cracks.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-2f, 2f), new Vector2(288f, 168f));

            ChamferGraphic inner = Shape("Filete dorado", box, Color.clear, Color.clear, Fade(NoirTheme.Gold, 0.32f), 1.5f);
            inner.fill = false;
            Stretch(inner.rectTransform, 7f);

            ui.boxTopLine = Picture("Linea de acento", box, null, Fade(NoirTheme.Gold, 0.6f));
            Image line = ui.boxTopLine;
            line.rectTransform.anchorMin = new Vector2(0f, 1f);
            line.rectTransform.anchorMax = new Vector2(1f, 1f);
            line.rectTransform.pivot = new Vector2(0.5f, 1f);
            line.rectTransform.offsetMin = new Vector2(0f, -2f);
            line.rectTransform.offsetMax = Vector2.zero;
            Corners(box, NoirTheme.Gold, 29f, 3f);

            ui.narrationBar = Picture("Borde de narracion", box, null, Fade(NoirTheme.Gold, 0.47f));
            Anchor(ui.narrationBar.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -44f), new Vector2(4f, 120f));

            ui.bodyText = Label("Texto", box, "", 34, NoirTheme.Text, FontRole.Typewriter, TextAnchor.UpperLeft);
            Stretch(ui.bodyText.rectTransform);
            ui.bodyText.lineSpacing = 1.3f;
            Shadowed(ui.bodyText);

            RectTransform plate = Node("Placa de nombre", box);
            Anchor(plate, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f, 37f), new Vector2(420f, 52f));
            ui.namePlate = plate;
            ui.namePlateFrame = Shape("Marco", plate, NoirTheme.Hex("#2a323e"), NoirTheme.Hex("#141a22"), NoirTheme.Gold, 1.5f);
            ui.namePlateFrame.cutTopRight = new Vector2(21f, 52f);
            Stretch(ui.namePlateFrame.rectTransform);
            ui.nameText = Label("Nombre", plate, "◆", 31, NoirTheme.PlateText, FontRole.Serif, TextAnchor.MiddleLeft, FontStyle.Bold);
            Stretch(ui.nameText.rectTransform);
            ui.nameText.rectTransform.offsetMin = new Vector2(31f, 0f);
            ui.nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Shadowed(ui.nameText);

            RectTransform frame = Node("Retrato", box);
            Anchor(frame, Vector2.zero, Vector2.zero, new Vector2(36f, 31f), new Vector2(223f, 223f));
            ui.portraitFrame = frame.gameObject;
            ui.portraitBorder = Shape("Marco biselado", frame, NoirTheme.Hex("#4a4f57"), NoirTheme.Hex("#4a4f57"), NoirTheme.Gold2, 5f);
            Chamfer(ui.portraitBorder, 29f);
            Stretch(ui.portraitBorder.rectTransform);
            ChamferGraphic mask = Shape("Mascara", frame, Color.white, Color.white, Color.clear, 0f);
            Chamfer(mask, 25f);
            Stretch(mask.rectTransform, 4.6f);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            ui.portraitMask = mask.rectTransform;
            ui.portraitImage = Picture("Imagen", mask.rectTransform, Art("retrato_douglas_0"), Color.white);
            Anchor(ui.portraitImage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(214f, 304f));

            ui.advanceArrow = Label("Indicador", box, "◆", 25, NoirTheme.Gold2, FontRole.Typewriter, TextAnchor.MiddleCenter);
            Anchor(ui.advanceArrow.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, 16f), new Vector2(40f, 40f));
            ui.advanceArrow.gameObject.AddComponent<Blink>();

            ui.portraits = new List<PortraitSet>
            {
                new PortraitSet { key = "D", expressions = new[] { Art("retrato_douglas_0"), Art("retrato_douglas_1") } },
                new PortraitSet { key = "A", expressions = new[] { Art("retrato_alina_0"), Art("retrato_alina_1") } }
                // El original no muestra retrato del inspector (clave "T").
            };
        }

        private static void BuildDocument(RectTransform root, DialogueUI ui)
        {
            RectTransform paper = Node("Documento", root);
            Center(paper, new Vector2(0f, 22f), new Vector2(883f, 500f));
            paper.localRotation = Quaternion.Euler(0f, 0f, 0.6f);
            Image sheet = paper.gameObject.AddComponent<Image>();
            sheet.color = NoirTheme.Hex("#e9e6dc");
            sheet.raycastTarget = false;
            Shadow shadow = paper.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.66f);
            shadow.effectDistance = new Vector2(0f, -18f);
            VerticalLayoutGroup layout = paper.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(58, 58, 50, 50);
            layout.spacing = 27f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            paper.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ui.documentText = Label("Contenido", paper, "", 30, NoirTheme.Hex("#23211d"), FontRole.Typewriter, TextAnchor.UpperLeft);
            ui.documentText.lineSpacing = 1.25f;
            Label("Pie", paper, "— clic para continuar —", 21, NoirTheme.Hex("#23211d", 0.55f), FontRole.Typewriter, TextAnchor.MiddleCenter);
            ui.documentRoot = paper.gameObject;
        }

        private static void BuildChoices(RectTransform root, DialogueUI ui)
        {
            RectTransform list = Node("Decisiones", root);
            Center(list, Vector2.zero, new Vector2(1459f, 200f));
            list.pivot = new Vector2(0.5f, 0.38f);   // top:50% + translateY(-62%)
            VerticalLayoutGroup layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 21f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ui.choicesRoot = list.gameObject;

            ui.choiceButtons = new Button[4];
            ui.choiceLabels = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                Button button = NoirButton(list, "»", 33, new Vector2(1459f, 86f), out Text label);
                button.name = "Decision " + (i + 1);
                button.gameObject.AddComponent<LayoutElement>().preferredHeight = 86f;
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(44f, 0f);
                UnityEventTools.AddIntPersistentListener(button.onClick, vn.OnChoice, i);
                ui.choiceButtons[i] = button;
                ui.choiceLabels[i] = label;
            }
        }

        // ==================================================================== menús
        private static void BuildTitle(RectTransform root, OverlayScreens screens)
        {
            RectTransform title = Node("Pantalla de titulo", root);
            Stretch(title);
            Image art = Picture("Arte", title, Art("pantalla_titulo"), Color.white);
            art.raycastTarget = true;
            screens.titleScreen = title.gameObject;

            Image glow = Picture("Penumbra del menu", title, Art("ui_brillo_suave"), new Color32(4, 9, 11, 140));
            Anchor(glow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -630f), new Vector2(780f, 460f));

            string[] labels = { "Nueva partida", "Continuar", "Cargar partida", "Opciones", "Créditos", "Salir" };
            string[] actions = { "new", "cont", "load", "opt", "cred", "quit" };
            MenuSelector selector = title.gameObject.AddComponent<MenuSelector>();
            selector.items = new MenuItemView[labels.Length];
            vn.titleMenu = selector;
            for (int i = 0; i < labels.Length; i++)
            {
                float width = labels[i].Length * 24f + 100f;
                RectTransform item = Node(labels[i], title);
                TopLeft(item, 960f - width / 2f, 685f + i * 56f, width, 52f);
                Image hit = item.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                Button button = MakeButton(item.gameObject, hit);

                Image red = Picture("Resplandor", item, Art("ui_brillo_suave"), new Color32(216, 72, 52, 110));
                Stretch(red.rectTransform, -14f);
                Image left = Picture("Linea izquierda", item, Art("ui_linea_menu"), new Color32(230, 110, 90, 230));
                Anchor(left.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(28f, 2f));
                Image right = Picture("Linea derecha", item, Art("ui_linea_menu"), new Color32(230, 110, 90, 230));
                Anchor(right.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-14f, 0f), new Vector2(28f, 2f));
                right.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

                Text text = Label("Texto", item, labels[i], 39, NoirTheme.Hex("#cdd2cf"), FontRole.Typewriter, TextAnchor.MiddleCenter);
                Stretch(text.rectTransform);
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                Outlined(text, new Color(0f, 0f, 0f, 0.7f), 2f);

                selector.items[i] = MenuItem(item, selector, button, actions[i], text, null,
                    red.gameObject, left.gameObject, right.gameObject);
            }

            screens.savedLabel = Label("Partida guardada", title, "", 21, Fade(NoirTheme.Text, 0.7f), FontRole.Typewriter, TextAnchor.LowerLeft);
            Anchor(screens.savedLabel.rectTransform, Vector2.zero, Vector2.zero, new Vector2(38f, 31f), new Vector2(900f, 34f));
            Shadowed(screens.savedLabel);
        }

        private static void BuildPause(RectTransform root, HUDController hud)
        {
            Image veil = Picture("Menu de pausa", root, null, new Color32(3, 4, 6, 204));
            veil.raycastTarget = true;
            hud.pausePanel = veil.gameObject;

            const float height = 1037f;
            const float width = height * 1031f / 1526f;
            Image panel = Picture("Panel", veil.rectTransform, Art("panel_pausa"), Color.white);
            Center(panel.rectTransform, Vector2.zero, new Vector2(width, height));

            string[] labels = { "Reanudar", "Guardar", "Recargar", "Historial", "Perfiles", "Ajustes", "Créditos", "Menú principal" };
            string[] actions = { "resume", "save", "load", "log", "prof", "opt", "cred", "toTitle" };
            MenuSelector selector = veil.gameObject.AddComponent<MenuSelector>();
            selector.items = new MenuItemView[labels.Length];
            vn.pauseMenu = selector;
            for (int i = 0; i < labels.Length; i++)
            {
                RectTransform item = Node(labels[i], panel.rectTransform);
                TopLeft(item, width * 0.126f, height * 0.244f + i * 68f, width * 0.456f, 53f);

                Image glow = Picture("Resplandor", item, Art("ui_brillo_suave"), new Color32(110, 170, 225, 120));
                Stretch(glow.rectTransform, -34f);

                ChamferGraphic frame = Shape("Marco", item, NoirTheme.Hex("#1b212a"), NoirTheme.Hex("#0e1217"), NoirTheme.Hex("#a98355"), 2f);
                Chamfer(frame, 17f);
                Stretch(frame.rectTransform);
                frame.raycastTarget = true;
                Button button = MakeButton(item.gameObject, frame);

                Text text = Label("Texto", item, labels[i], 32, NoirTheme.Hex("#d3d9df"), FontRole.Serif, TextAnchor.MiddleCenter);
                Stretch(text.rectTransform);

                Image chevron = Picture("Chevron", item, Art("ui_chevron_menu"), Color.white);
                Anchor(chevron.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-48f, 0f), new Vector2(42f, 31f));

                selector.items[i] = MenuItem(item, selector, button, actions[i], text, frame,
                    glow.gameObject, chevron.gameObject);
            }
        }

        private static MenuItemView MenuItem(RectTransform item, MenuSelector selector, Button button, string action,
            Text label, ChamferGraphic frame, params GameObject[] decoration)
        {
            MenuItemView view = item.gameObject.AddComponent<MenuItemView>();
            view.selector = selector;
            view.button = button;
            view.action = action;
            view.label = label;
            view.frame = frame;
            view.group = item.gameObject.AddComponent<CanvasGroup>();
            view.selectedDecoration = decoration;
            foreach (GameObject element in decoration) element.SetActive(false);
            Link(button, action);
            return view;
        }

        // ==================================================================== pantallas superpuestas
        private static RectTransform Screen(RectTransform root, string name, string art, out GameObject panel)
        {
            Image background = Picture(name, root, Art(art), Color.white);
            background.raycastTarget = true;
            panel = background.gameObject;
            RectTransform column = Node("Contenido", background.rectTransform);
            Stretch(column);
            VerticalLayoutGroup layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 21f;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            return column;
        }

        private static OverlayPanel Panel(OverlayId id, GameObject root)
        {
            return new OverlayPanel { id = id, root = root };
        }

        private static Text Heading(RectTransform column, string content)
        {
            Text heading = Line(column, content, 63, NoirTheme.Hex("#e7eaee"), 1500f, 92f, FontRole.Serif, FontStyle.Bold);
            Image rule = Picture("Filete", heading.rectTransform, Art("ui_linea_titulo"), NoirTheme.Gold);
            Anchor(rule.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(307f, 2f));
            return heading;
        }

        private static Text Line(RectTransform column, string content, int size, Color color, float width, float height,
            FontRole role = FontRole.Typewriter, FontStyle style = FontStyle.Normal)
        {
            Text text = Label("Linea", column, content, size, color, role, TextAnchor.MiddleCenter, style);
            text.rectTransform.sizeDelta = new Vector2(width, height);
            return text;
        }

        private static Button MenuButton(RectTransform column, string content, string action, float width = 576f, float height = 70f, int size = 36)
        {
            Button button = NoirButton(column, content, size, new Vector2(width, height), out _);
            Link(button, action);
            return button;
        }

        private static OverlayPanel BuildNamePanel(RectTransform root, OverlayScreens screens)
        {
            RectTransform column = Screen(root, "Pantalla nombre", "ui_fondo_menu", out GameObject panel);
            Heading(column, "INTRODUCE TU NOMBRE");
            Line(column, "Así te llamarán durante la investigación, inspector.", 27, NoirTheme.Text, 1500f, 38f);

            RectTransform holder = Node("Campo", column);
            holder.sizeDelta = new Vector2(576f, 74f);
            RectTransform shaker = Node("Sacudida", holder);
            Stretch(shaker);
            screens.nameShake = shaker.gameObject.AddComponent<ShakeFx>();

            ChamferGraphic frame = Shape("Marco", shaker, NoirTheme.Hex("#0d1117"), NoirTheme.Hex("#0d1117"), NoirTheme.Steel, 1.5f);
            Stretch(frame.rectTransform);
            frame.raycastTarget = true;
            screens.nameFrame = frame;
            Image underline = Picture("Subrayado", shaker, null, NoirTheme.Gold);
            Anchor(underline.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(576f, 4f));

            Text hint = Label("Sugerencia", frame.rectTransform, "Inspector…", 38, Fade(NoirTheme.Text, 0.35f), FontRole.Typewriter, TextAnchor.MiddleCenter);
            Stretch(hint.rectTransform, 8f);
            Text typed = Label("Entrada", frame.rectTransform, "", 38, NoirTheme.Text, FontRole.Typewriter, TextAnchor.MiddleCenter);
            Stretch(typed.rectTransform, 8f);
            typed.supportRichText = false;

            InputField input = frame.gameObject.AddComponent<InputField>();
            input.targetGraphic = frame;
            input.transition = Selectable.Transition.None;
            input.navigation = new Navigation { mode = Navigation.Mode.None };
            input.textComponent = typed;
            input.placeholder = hint;
            input.characterLimit = 16;
            input.lineType = InputField.LineType.SingleLine;
            input.customCaretColor = true;
            input.caretColor = NoirTheme.Gold2;
            input.caretWidth = 3;
            input.selectionColor = Fade(NoirTheme.Cold, 0.7f);
            UnityEventTools.AddPersistentListener(input.onValueChanged, vn.OnNameChanged);
            screens.nameInput = input;

            screens.nameError = Line(column, "", 26, NoirTheme.ErrorText, 1500f, 42f);
            MenuButton(column, "Comenzar", "start");
            MenuButton(column, "Volver", "close", 200f, 54f, 28);
            return Panel(OverlayId.Name, panel);
        }

        private static OverlayPanel BuildSlotsPanel(RectTransform root, OverlayScreens screens)
        {
            RectTransform column = Screen(root, "Pantalla ranuras", "ui_fondo_menu", out GameObject panel);
            screens.slotsTitle = Heading(column, "GUARDAR PARTIDA");
            screens.slotViews = new SlotView[SaveSystem.SlotCount];
            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                Button button = NoirButton(column, "", 28, new Vector2(1114f, 116f), out Text unused);
                button.name = "Ranura " + (i + 1);
                Object.DestroyImmediate(unused.gameObject);
                RectTransform rect = (RectTransform)button.transform;

                Text title = Label("Titulo", rect, "RANURA " + (i + 1), 36, NoirTheme.Hex("#f1e6cf"), FontRole.Serif, TextAnchor.MiddleLeft, FontStyle.Bold);
                TopLeft(title.rectTransform, 35f, 14f, 600f, 46f);
                Text date = Label("Fecha", rect, "", 22, Fade(NoirTheme.Text, 0.72f), FontRole.Typewriter, TextAnchor.MiddleRight);
                TopLeft(date.rectTransform, 679f, 14f, 400f, 46f);
                Text info = Label("Detalle", rect, "", 24, Fade(NoirTheme.Text, 0.9f), FontRole.Typewriter, TextAnchor.MiddleLeft);
                TopLeft(info.rectTransform, 35f, 62f, 1044f, 40f);

                UnityEventTools.AddIntPersistentListener(button.onClick, vn.OnSlot, i);
                screens.slotViews[i] = new SlotView
                {
                    button = button, fx = button.GetComponent<NoirButtonFx>(), title = title, date = date, info = info
                };
            }
            MenuButton(column, "Volver", "close", 200f, 54f, 28);
            return Panel(OverlayId.Slots, panel);
        }

        private static OverlayPanel BuildExitPanel(RectTransform root)
        {
            RectTransform column = Screen(root, "Pantalla salir", "ui_fondo_menu", out GameObject panel);
            Heading(column, "¿SALIR DEL JUEGO?");
            Line(column, "Tu progreso guardado se conserva.", 27, NoirTheme.Text, 1500f, 40f);
            MenuButton(column, "Sí, salir", "quitYes");
            MenuButton(column, "Cancelar", "close");
            return Panel(OverlayId.Exit, panel);
        }

        private static OverlayPanel BuildByePanel(RectTransform root)
        {
            RectTransform column = Screen(root, "Pantalla despedida", "ui_fondo_menu", out GameObject panel);
            Heading(column, "GRACIAS POR JUGAR");
            Line(column, "Ya puedes cerrar esta ventana.", 27, NoirTheme.Text, 1500f, 40f);
            MenuButton(column, "Volver al inicio", "toTitle", 420f, 60f, 28);
            return Panel(OverlayId.Bye, panel);
        }

        private static OverlayPanel BuildLogPanel(RectTransform root, OverlayScreens screens)
        {
            RectTransform column = Screen(root, "Pantalla historial", "ui_fondo_menu", out GameObject panel);
            Heading(column, "HISTORIAL");

            RectTransform viewport = Node("Lista", column);
            viewport.sizeDelta = new Vector2(1536f, 660f);
            Image hit = viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = Node("Entradas", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 18f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            screens.logScroll = scroll;
            screens.logContent = content;
            screens.logTemplate = Label("Plantilla", content, "", 29, NoirTheme.Text, FontRole.Typewriter, TextAnchor.UpperLeft);
            screens.logTemplate.lineSpacing = 1.2f;
            screens.logTemplate.gameObject.SetActive(false);

            MenuButton(column, "Cerrar", "close", 200f, 54f, 28);
            return Panel(OverlayId.Log, panel);
        }

        private static OverlayPanel BuildOptionsPanel(RectTransform root, OverlayScreens screens)
        {
            RectTransform column = Screen(root, "Pantalla opciones", "ui_fondo_menu", out GameObject panel);
            Heading(column, "OPCIONES");

            RectTransform row = OptionRow(column, "Brillo");
            screens.brightnessSlider = MakeSlider(row, 50f, 130f, 100f);
            UnityEventTools.AddPersistentListener(screens.brightnessSlider.onValueChanged, vn.OnBrightness);

            row = OptionRow(column, "Color del narrador");
            screens.swatchRings = new Image[NoirTheme.NarratorSwatches.Length];
            for (int i = 0; i < NoirTheme.NarratorSwatches.Length; i++)
            {
                Image ring = Picture("Muestra " + (i + 1), row, Art("ui_circulo"), new Color(1f, 1f, 1f, 0.35f));
                TopLeft(ring.rectTransform, 380f + i * 77f, 0f, 58f, 58f);
                ring.raycastTarget = true;
                Image dot = Picture("Color", ring.rectTransform, Art("ui_circulo"), NoirTheme.Hex(NoirTheme.NarratorSwatches[i]));
                Stretch(dot.rectTransform, 4f);
                Button button = MakeButton(ring.gameObject, ring);
                UnityEventTools.AddIntPersistentListener(button.onClick, vn.OnNarratorColor, i);
                screens.swatchRings[i] = ring;
            }

            row = OptionRow(column, "Velocidad del texto");
            string[] speeds = { "Lenta", "Normal", "Rápida" };
            screens.speedButtons = new NoirButtonFx[speeds.Length];
            for (int i = 0; i < speeds.Length; i++)
            {
                Button button = NoirButton(row, speeds[i], 26, new Vector2(192f, 54f), out _);
                TopLeft((RectTransform)button.transform, 380f + i * 192f, 2f, 192f, 54f);
                UnityEventTools.AddIntPersistentListener(button.onClick, vn.OnSpeed, i);
                screens.speedButtons[i] = button.GetComponent<NoirButtonFx>();
            }

            row = OptionRow(column, "Música");
            screens.musicSlider = MakeSlider(row, 0f, 100f, 40f);
            UnityEventTools.AddPersistentListener(screens.musicSlider.onValueChanged, vn.OnMusicVolume);
            screens.musicValue = ValueLabel(row);

            row = OptionRow(column, "");
            Button pause = NoirButton(row, "Pausar", 26, new Vector2(210f, 52f), out Text pauseText);
            TopLeft((RectTransform)pause.transform, 380f, 3f, 210f, 52f);
            UnityEventTools.AddVoidPersistentListener(pause.onClick, vn.ToggleMusicPause);
            screens.musicPauseLabel = pauseText;
            Button mute = NoirButton(row, "Silenciar", 26, new Vector2(210f, 52f), out Text muteText);
            TopLeft((RectTransform)mute.transform, 613f, 3f, 210f, 52f);
            UnityEventTools.AddVoidPersistentListener(mute.onClick, vn.ToggleMusicMute);
            screens.musicMuteLabel = muteText;

            row = OptionRow(column, "Tecleo");
            screens.typeSlider = MakeSlider(row, 0f, 100f, 50f);
            UnityEventTools.AddPersistentListener(screens.typeSlider.onValueChanged, vn.OnTypeVolume);
            SliderReleaseRelay relay = screens.typeSlider.gameObject.AddComponent<SliderReleaseRelay>();
            UnityEventTools.AddVoidPersistentListener(relay.released, vn.TestTypeSound);
            screens.typeValue = ValueLabel(row);

            row = OptionRow(column, "");
            Button typeMute = NoirButton(row, "Silenciar", 26, new Vector2(210f, 52f), out Text typeMuteText);
            TopLeft((RectTransform)typeMute.transform, 380f, 3f, 210f, 52f);
            UnityEventTools.AddVoidPersistentListener(typeMute.onClick, vn.ToggleTypeMute);
            screens.typeMuteLabel = typeMuteText;

            MenuButton(column, "Cerrar", "close", 200f, 54f, 28);
            return Panel(OverlayId.Options, panel);
        }

        private static RectTransform OptionRow(RectTransform column, string name)
        {
            RectTransform row = Node("Fila " + name, column);
            row.sizeDelta = new Vector2(1070f, 58f);
            Text label = Label("Etiqueta", row, name, 28, NoirTheme.Text, FontRole.Typewriter, TextAnchor.MiddleRight);
            TopLeft(label.rectTransform, 0f, 0f, 350f, 58f);
            return row;
        }

        private static Text ValueLabel(RectTransform row)
        {
            Text label = Label("Valor", row, "", 28, NoirTheme.Text, FontRole.Typewriter, TextAnchor.MiddleLeft);
            TopLeft(label.rectTransform, 980f, 0f, 100f, 58f);
            return label;
        }

        private static Slider MakeSlider(RectTransform row, float minimum, float maximum, float value)
        {
            RectTransform rect = Node("Deslizador", row);
            TopLeft(rect, 380f, 13f, 576f, 32f);
            Image hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;

            Image track = Picture("Riel", rect, null, NoirTheme.Steel);
            Anchor(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(576f, 8f));
            RectTransform fillArea = Node("Area de relleno", rect);
            Stretch(fillArea);
            fillArea.offsetMin = new Vector2(0f, 12f);
            fillArea.offsetMax = new Vector2(0f, -12f);
            Image fill = Picture("Relleno", fillArea, null, NoirTheme.Gold);
            RectTransform handleArea = Node("Area del control", rect);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(15f, 0f);
            handleArea.offsetMax = new Vector2(-15f, 0f);
            Image handle = Picture("Control", handleArea, Art("ui_circulo"), NoirTheme.Gold2);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(30f, 0f);

            Slider slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.wholeNumbers = true;
            slider.minValue = minimum;
            slider.maxValue = maximum;
            slider.SetValueWithoutNotify(value);
            return slider;
        }

        private static OverlayPanel BuildProfilesPanel(RectTransform root, OverlayScreens screens)
        {
            RectTransform column = Screen(root, "Pantalla perfiles", "ui_fondo_menu", out GameObject panel);
            Heading(column, "PERFILES");

            RectTransform cards = Node("Tarjetas", column);
            cards.sizeDelta = new Vector2(1459f, 610f);
            Card(cards, 0, "sprite_douglas", "Carlton Douglas",
                "Hijo del fallecido. Te acompaña durante toda la historia… pero nada es lo que parece.", out _, out _, out _, out _);
            Card(cards, 1, "sprite_alina", "Alina",
                "Amante del senderismo y prima del inspector. Su ayuda es clave para revelar la verdad.", out _, out _, out _, out _);
            Card(cards, 2, "sprite_detective_sombra", "El Detective",
                "El inspector que guía la investigación: el personaje que controla el jugador.",
                out screens.detectiveCardImage, out screens.detectiveCardBackground,
                out screens.detectiveCardName, out screens.detectiveCardText);
            screens.detectiveShadow = Art("sprite_detective_sombra");
            screens.detectiveRevealed = Art("sprite_detective_revelado");

            RectTransform thumbs = Node("Escenarios", column);
            thumbs.sizeDelta = new Vector2(1749f, 114f);
            string[,] places =
            {
                { "fondo_cabana", "Cabaña" }, { "fondo_cafe", "Café" }, { "fondo_investigacion", "Investigación" },
                { "fondo_sendero_tarde", "Sendero (tarde)" }, { "fondo_sendero_noche", "Sendero (noche)" },
                { "fondo_pueblo", "Pueblo" }, { "fondo_interrogatorio", "Interrogatorio" }, { "fondo_hospital", "Hospital" }
            };
            for (int i = 0; i < places.GetLength(0); i++)
            {
                Image thumb = Picture(places[i, 1], thumbs, Art(places[i, 0]), Color.white);
                TopLeft(thumb.rectTransform, i * 221f, 0f, 202f, 114f);
                Text caption = Label("Nombre", thumb.rectTransform, places[i, 1], 17, NoirTheme.Text, FontRole.Typewriter, TextAnchor.LowerLeft);
                Stretch(caption.rectTransform, 6f);
                caption.horizontalOverflow = HorizontalWrapMode.Overflow;
                Outlined(caption, Color.black, 2f);
            }
            MenuButton(column, "Cerrar", "close", 200f, 54f, 28);
            return Panel(OverlayId.Profiles, panel);
        }

        private static void Card(RectTransform parent, int index, string art, string name, string description,
            out Image picture, out Image backdrop, out Text title, out Text body)
        {
            RectTransform card = Node(name, parent);
            TopLeft(card, index * 499f, 0f, 461f, 610f);
            ChamferGraphic frame = Shape("Marco", card, NoirTheme.Hex("#171b21"), NoirTheme.Hex("#0f1318"), NoirTheme.Hex("#59616b"), 1.5f);
            Stretch(frame.rectTransform);
            Image topLine = Picture("Filete", card, null, NoirTheme.Gold);
            TopLeft(topLine.rectTransform, 0f, 0f, 461f, 2f);

            backdrop = Picture("Fondo del retrato", card, null, index == 2 ? NoirTheme.Hex("#2a2d33") : Color.white);
            TopLeft(backdrop.rectTransform, 27f, 27f, 407f, 384f);
            picture = Picture("Personaje", backdrop.rectTransform, Art(art), Color.white);
            Stretch(picture.rectTransform);
            picture.preserveAspect = true;

            title = Label("Nombre", card, name, 33, NoirTheme.Text, FontRole.Serif, TextAnchor.MiddleCenter, FontStyle.Bold);
            TopLeft(title.rectTransform, 20f, 424f, 421f, 46f);
            body = Label("Descripcion", card, description, 22, NoirTheme.Text, FontRole.Typewriter, TextAnchor.UpperCenter);
            TopLeft(body.rectTransform, 27f, 476f, 407f, 120f);
        }

        private static OverlayPanel BuildCreditsPanel(RectTransform root)
        {
            RectTransform column = Screen(root, "Pantalla creditos", "ui_fondo_creditos", out GameObject panel);

            RectTransform card = Node("Expediente", column);
            card.sizeDelta = new Vector2(1190f, 720f);
            ChamferGraphic frame = Shape("Panel", card, new Color32(21, 27, 36, 230), new Color32(8, 11, 15, 242), NoirTheme.Hex("#59616b"), 1.5f);
            Stretch(frame.rectTransform);
            ChamferGraphic inner = Shape("Filete dorado", card, Color.clear, Color.clear, Fade(NoirTheme.Gold, 0.35f), 1.5f);
            inner.fill = false;
            Stretch(inner.rectTransform, 7f);
            Corners(card, NoirTheme.Gold, 29f, 3f);

            Image thread = Picture("Hilo rojo", card, null, NoirTheme.Hex("#8f1d16", 0.55f));
            Anchor(thread.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(1305f, 3f));
            thread.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 1.1f);

            Text kicker = Label("Archivo", card, "EXPEDIENTE N.º 54862 · ARCHIVO DEL EQUIPO", 22, Fade(NoirTheme.Gold2, 0.8f), FontRole.Typewriter, TextAnchor.MiddleCenter);
            TopLeft(kicker.rectTransform, 0f, 40f, 1190f, 32f);
            Text heading = Label("Titulo", card, "CRÉDITOS", 63, NoirTheme.Hex("#e7eaee"), FontRole.Serif, TextAnchor.MiddleCenter, FontStyle.Bold);
            TopLeft(heading.rectTransform, 0f, 80f, 1190f, 82f);
            Image rule = Picture("Subrayado", card, Art("ui_linea_titulo"), NoirTheme.Gold);
            TopLeft(rule.rectTransform, 441f, 172f, 308f, 2f);
            Text subtitle = Label("Subtitulo", card, "Quienes están detrás de <color=#dcbd80>Espejo Roto</color>", 26, Fade(NoirTheme.Text, 0.8f), FontRole.Typewriter, TextAnchor.MiddleCenter);
            TopLeft(subtitle.rectTransform, 0f, 190f, 1190f, 40f);

            string[] team =
            {
                "Luis Ángel Martínez Mendez", "Rubí Yazmin Saborido Hernández", "Natalia Monserrat Hernandez Munguía",
                "Sara Michelle De La Cruz Esteban", "Eder Ulises Dionisio Lucas"
            };
            StaggeredEntrance entrance = card.gameObject.AddComponent<StaggeredEntrance>();
            entrance.rows = new CanvasGroup[team.Length];
            entrance.contents = new RectTransform[team.Length];
            for (int i = 0; i < team.Length; i++)
            {
                RectTransform row = Node(team[i], card);
                TopLeft(row, 77f, 255f + i * 78f, 1036f, 66f);
                entrance.rows[i] = row.gameObject.AddComponent<CanvasGroup>();
                RectTransform content = Node("Fila", row);
                Stretch(content);
                entrance.contents[i] = content;

                Image wash = Picture("Fondo", content, Art("ui_linea_menu"), NoirTheme.Hex("#b8935a", 0.14f));
                Stretch(wash.rectTransform);
                wash.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                Image divider = Picture("Divisor", content, null, Fade(NoirTheme.Text, 0.14f));
                TopLeft(divider.rectTransform, 0f, 65f, 1036f, 1.5f);
                Text number = Label("Numero", content, (i + 1).ToString("00"), 22, NoirTheme.Hex("#d0604f"), FontRole.Typewriter, TextAnchor.MiddleLeft);
                TopLeft(number.rectTransform, 27f, 0f, 60f, 66f);
                Text person = Label("Nombre", content, team[i], 41, NoirTheme.Hex("#f1e6cf"), FontRole.Serif, TextAnchor.MiddleLeft, FontStyle.Bold);
                TopLeft(person.rectTransform, 100f, 0f, 930f, 66f);
            }

            ChamferGraphic stamp = Shape("Sello", card, NoirTheme.Hex("#0b0e13"), NoirTheme.Hex("#0b0e13"), NoirTheme.Hex("#b83a2c", 0.75f), 4f);
            Anchor(stamp.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-80f, -6f), new Vector2(270f, 56f));
            stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -11f);
            Text stampText = Label("Texto", stamp.rectTransform, "CASO CERRADO", 24, NoirTheme.Hex("#d0503f", 0.85f), FontRole.Typewriter, TextAnchor.MiddleCenter);
            Stretch(stampText.rectTransform);

            MenuButton(column, "Volver", "close", 200f, 54f, 28);
            return Panel(OverlayId.Credits, panel);
        }

        private static void BuildEnding(RectTransform root, OverlayScreens screens)
        {
            Image background = Picture("Pantalla final", root, Art("ui_fondo_menu"), Color.white);
            background.raycastTarget = true;
            screens.endingScreen = background.gameObject;

            RectTransform reveal = Node("Revelacion", background.rectTransform);
            Anchor(reveal, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-134f, 0f), new Vector2(515f, 1015f));
            Image aura = Picture("Aura", reveal, Art("ui_brillo_suave"), new Color32(232, 217, 191, 66));
            Center(aura.rectTransform, new Vector2(0f, -30f), new Vector2(979f, 954f));
            screens.endingShadow = Revealed(reveal, "En sombra", "sprite_detective_sombra");
            screens.endingReveal = Revealed(reveal, "Revelado", "sprite_detective_revelado");
            Image flash = Picture("Destello", reveal, Art("ui_brillo_suave"), Color.white);
            Stretch(flash.rectTransform);
            screens.endingFlash = flash.gameObject.AddComponent<CanvasGroup>();
            screens.endingReveal.alpha = 0f;
            screens.endingFlash.alpha = 0f;

            RectTransform column = Node("Contenido", background.rectTransform);
            TopLeft(column, 0f, 0f, 1152f, 1080f);
            VerticalLayoutGroup layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 24f;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            screens.endingTitle = Line(column, "", 82, NoirTheme.Text, 1100f, 120f, FontRole.Serif, FontStyle.Bold);
            screens.endingText = Line(column, "", 32, NoirTheme.Text, 806f, 110f);
            screens.endingCaption = Line(column, "", 29, NoirTheme.Text, 768f, 100f);
            screens.endingCaptionGroup = screens.endingCaption.gameObject.AddComponent<CanvasGroup>();
            MenuButton(column, "Ver créditos", "cred");
            MenuButton(column, "Volver al inicio", "toTitle");
        }

        private static CanvasGroup Revealed(RectTransform parent, string name, string art)
        {
            Image image = Picture(name, parent, Art(art), Color.white);
            image.preserveAspect = true;
            return image.gameObject.AddComponent<CanvasGroup>();
        }

        private static void BuildToast(RectTransform root, HUDController hud)
        {
            ChamferGraphic toast = Shape("Aviso", root, NoirTheme.Hex("#0b0f14", 0.93f), NoirTheme.Hex("#0b0f14", 0.93f), NoirTheme.Gold, 1.5f);
            Anchor(toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -115f), new Vector2(600f, 62f));
            hud.toast = toast.gameObject.AddComponent<CanvasGroup>();
            hud.toast.alpha = 0f;
            hud.toast.blocksRaycasts = false;
            hud.toastText = Label("Texto", toast.rectTransform, "", 29, NoirTheme.Text, FontRole.Typewriter, TextAnchor.MiddleCenter);
            Stretch(hud.toastText.rectTransform);
            hud.toastText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private static void BuildBrightness(RectTransform root, OverlayScreens screens)
        {
            Image image = Picture("Brillo", root, null, Color.white);
            BrightnessOverlay overlay = image.gameObject.AddComponent<BrightnessOverlay>();
            overlay.shader = Shader.Find("EspejoRoto/Brightness");
            image.enabled = false;
            screens.brightnessOverlay = overlay;
        }

        // ==================================================================== utilidades de UI
        private static RectTransform Node(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
        }

        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Center(RectTransform rect, Vector2 position, Vector2 size)
        {
            Anchor(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
        }

        /// <summary>Coordenadas estilo CSS: origen arriba a la izquierda.</summary>
        private static void TopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            Anchor(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, height));
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, Color color)
        {
            RectTransform rect = Node(name, parent);
            Stretch(rect);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static ChamferGraphic Shape(string name, Transform parent, Color top, Color bottom, Color border, float borderWidth)
        {
            RectTransform rect = Node(name, parent);
            ChamferGraphic shape = rect.gameObject.AddComponent<ChamferGraphic>();
            shape.fillStart = top;
            shape.fillEnd = bottom;
            shape.borderStart = shape.borderMiddle = shape.borderEnd = border;
            shape.borderWidth = borderWidth;
            shape.raycastTarget = false;
            return shape;
        }

        /// <summary>Corta las esquinas superior izquierda e inferior derecha, como el clip-path.</summary>
        private static void Chamfer(ChamferGraphic shape, float size)
        {
            shape.cutTopLeft = shape.cutBottomRight = Vector2.one * size;
        }

        private static void Corners(RectTransform panel, Color color, float length, float thickness)
        {
            var topLeft = new Vector2(0f, 1f);
            var bottomRight = new Vector2(1f, 0f);
            Bar(panel, color, topLeft, new Vector2(-2f, 2f), new Vector2(length, thickness));
            Bar(panel, color, topLeft, new Vector2(-2f, 2f), new Vector2(thickness, length));
            Bar(panel, color, bottomRight, new Vector2(2f, -2f), new Vector2(length, thickness));
            Bar(panel, color, bottomRight, new Vector2(2f, -2f), new Vector2(thickness, length));
        }

        private static void Bar(RectTransform panel, Color color, Vector2 corner, Vector2 position, Vector2 size)
        {
            Image bar = Picture("Esquina", panel, null, color);
            Anchor(bar.rectTransform, corner, corner, position, size);
        }

        private static Text Label(string name, Transform parent, string content, int size, Color color, FontRole role,
            TextAnchor alignment, FontStyle style = FontStyle.Normal)
        {
            RectTransform rect = Node(name, parent);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = editorFont;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            rect.gameObject.AddComponent<ThemedText>().role = role;
            return text;
        }

        private static void Shadowed(Text text)
        {
            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Color.black;
            shadow.effectDistance = new Vector2(0f, -2f);
        }

        private static void Outlined(Text text, Color color, float size)
        {
            Outline outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(size, -size);
        }

        private static Button MakeButton(GameObject target, Graphic graphic)
        {
            graphic.raycastTarget = true;
            Button button = target.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static Button NoirButton(Transform parent, string content, int fontSize, Vector2 size, out Text label)
        {
            ChamferGraphic background = Shape("Boton " + content, parent, NoirTheme.ButtonTop, NoirTheme.ButtonBottom, NoirTheme.Steel, 1.5f);
            background.rectTransform.sizeDelta = size;
            Button button = MakeButton(background.gameObject, background);

            Image accent = Picture("Acento", background.rectTransform, null, NoirTheme.Gold);
            accent.rectTransform.anchorMin = Vector2.zero;
            accent.rectTransform.anchorMax = new Vector2(0f, 1f);
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.anchoredPosition = Vector2.zero;
            accent.rectTransform.sizeDelta = new Vector2(5f, 0f);

            label = Label("Texto", background.rectTransform, content, fontSize, NoirTheme.Text, FontRole.Typewriter, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);

            NoirButtonFx fx = background.gameObject.AddComponent<NoirButtonFx>();
            fx.button = button;
            fx.background = background;
            fx.accentBar = accent;
            fx.group = background.gameObject.AddComponent<CanvasGroup>();
            return button;
        }

        private static void Link(Button button, string action)
        {
            UnityEventTools.AddStringPersistentListener(button.onClick, vn.DoAction, action);
        }

        private static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
