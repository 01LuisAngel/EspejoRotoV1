using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>
    /// Espejo Roto - novela visual. Port a Unity del juego HTML.
    /// Se crea sola al pulsar Play (no hace falta arrastrarla a ningún objeto).
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            new GameObject("EspejoRoto").AddComponent<Game>();
        }

        const string KSave = "espejoRoto.v2.save";
        const string KReveal = "espejoRoto.v2.reveal";
        const float StageW = 1920f, StageH = 1080f;

        static readonly Dictionary<string, Vector2> Dims = new Dictionary<string, Vector2>
        {
            { "Sprites/spr_D", new Vector2(506, 1004) }, { "Sprites/spr_A", new Vector2(444, 942) },
            { "Sprites/spr_X0", new Vector2(500, 986) }, { "Sprites/spr_X1", new Vector2(500, 986) },
            { "Portraits/por_D0", new Vector2(130, 185) }, { "Portraits/por_D1", new Vector2(135, 185) },
            { "Portraits/por_A0", new Vector2(135, 185) }, { "Portraits/por_A1", new Vector2(140, 185) },
        };

        // ---------------- estado de la historia ----------------
        readonly Dictionary<string, Node> N = new Dictionary<string, Node>();
        readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        string firstId;
        SaveData S;
        Node cur;
        bool play, typing, seen, choicesActive, returnToPause;
        string full = "";
        int typed;
        float typeAcc, clockAcc;

        // ---------------- interfaz ----------------
        RectTransform stage, box, choicesRoot, docRT, logContent;
        GameObject hud, advMark, portraitRing, nameTag;
        RawImage[] bg = new RawImage[2];
        float[] bgA = new float[2], bgT = new float[2];
        int bgFront;
        string curBg = "";
        Image tint, briOv;
        Color tintCur = Color.clear, tintTarget = Color.clear;
        Text chapTxt, clockTxt, nameTxt, txt, docTxt, savedTxt, endT, endP, rvCap;
        RawImage por, rvA, rvB, cX;
        Image cXbg;
        Text cXn, cXd;
        Button bCont;
        InputField nameInput;
        ScrollRect logScroll;
        GameObject ovTitle, ovName, ovPause, ovLog, ovOpt, ovProf, ovCred, ovEnd;
        readonly List<GameObject> overlays = new List<GameObject>();
        float endTimer; bool endAct;

        class Slot { public RawImage img; public bool on; public float t; public float left; }
        Slot sD, sA, sX;

        static readonly Color TWarm = new Color(245 / 255f, 148 / 255f, 67 / 255f, 0.14f);
        static readonly Color TCold = new Color(40 / 255f, 80 / 255f, 115 / 255f, 0.38f);

        // =====================================================================
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Kit.LoadFont();
            LoadStory();
            EnsureCameraAndEventSystem();
            BuildUI();
            seen = PlayerPrefs.GetInt(KReveal, 0) == 1;
            ToTitle();
        }

        void LoadStory()
        {
            var ta = Resources.Load<TextAsset>("Story/story");
            if (ta == null) { Debug.LogError("Espejo Roto: falta Assets/Resources/Story/story.json"); return; }
            var sf = JsonUtility.FromJson<StoryFile>(ta.text);
            foreach (var n in sf.nodes) N[n.id] = n;
            firstId = sf.nodes[0].id;
        }

        void EnsureCameraAndEventSystem()
        {
            if (Camera.allCamerasCount == 0)
            {
                var cgo = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
                cgo.tag = "MainCamera";
                cgo.transform.SetParent(transform, false);
                var c = cgo.GetComponent<Camera>();
                c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
            }
            else if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = Color.black;
            }
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
            }
        }

        // =====================================================================
        //  Construcción de la interfaz
        // =====================================================================
        void BuildUI()
        {
            var cgo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var cs = cgo.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(StageW, StageH);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var black = Kit.RT("Letterbox", cgo.transform); Kit.Stretch(black); Kit.Img(black, Color.black, false);

            stage = Kit.RT("Stage", cgo.transform);
            Kit.Place(stage, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(StageW, StageH));
            Kit.Img(stage, Color.black, false);
            stage.gameObject.AddComponent<RectMask2D>();

            for (int i = 0; i < 2; i++)
            {
                var r = Kit.RT("Bg" + i, stage); Kit.Stretch(r);
                bg[i] = r.gameObject.AddComponent<RawImage>();
                bg[i].raycastTarget = false; bg[i].color = new Color(1, 1, 1, 0);
            }
            var tr = Kit.RT("Tint", stage); Kit.Stretch(tr); tint = Kit.Img(tr, Color.clear, false);

            sD = MakeSlot("Douglas", "Sprites/spr_D", 0.58f);
            sA = MakeSlot("Alina", "Sprites/spr_A", 0.06f);
            sX = MakeSlot("Detective", "Sprites/spr_X0", 0.56f);

            // capa que recibe los clics para avanzar el diálogo
            var cc = Kit.RT("ClickToAdvance", stage); Kit.Stretch(cc); Kit.Img(cc, Color.clear, true);
            var ccb = cc.gameObject.AddComponent<Button>();
            ccb.transition = Selectable.Transition.None;
            ccb.navigation = new Navigation { mode = Navigation.Mode.None };
            ccb.onClick.AddListener(Adv);

            BuildDialogBox();
            BuildDoc();
            BuildChoices();
            BuildHud();

            BuildTitle(); BuildName(); BuildPause(); BuildLog(); BuildOptions(); BuildProfiles(); BuildCredits(); BuildEnd();

            var bo = Kit.RT("Brightness", stage); Kit.Stretch(bo); briOv = Kit.Img(bo, Color.clear, false);
        }

        Slot MakeSlot(string nm, string path, float left)
        {
            var r = Kit.RT(nm, stage);
            r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            var ri = r.gameObject.AddComponent<RawImage>();
            ri.raycastTarget = false; ri.texture = Tex(path); ri.color = new Color(1, 1, 1, 0);
            Vector2 d = Dim(path, ri.texture);
            float h = StageH * 1.18f;
            r.sizeDelta = new Vector2(h * d.x / d.y, h);
            return new Slot { img = ri, left = left };
        }

        void BuildDialogBox()
        {
            box = Kit.RT("DialogBox", stage);
            box.anchorMin = new Vector2(0, 0); box.anchorMax = new Vector2(1, 0); box.pivot = new Vector2(0.5f, 0);
            SetBoxHeight(280);
            Kit.Img(box, new Color(18 / 255f, 20 / 255f, 24 / 255f, 0.8f), false);
            var ol = box.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(Kit.Acc.r, Kit.Acc.g, Kit.Acc.b, 0.27f); ol.effectDistance = new Vector2(1.5f, -1.5f);

            // etiqueta con el nombre
            var nt = Kit.RT("NameTag", box);
            Kit.Place(nt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(38, 33), new Vector2(100, 46));
            Kit.Img(nt, new Color32(43, 28, 20, 255), false);
            var nol = nt.gameObject.AddComponent<Outline>();
            nol.effectColor = Kit.Acc; nol.effectDistance = new Vector2(1.5f, -1.5f);
            var hl = Kit.HBox(nt.gameObject, 0, TextAnchor.MiddleCenter);
            hl.padding = new RectOffset(27, 27, 5, 5);
            var csf = nt.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            nameTxt = Kit.Txt(nt, "", Kit.F(1.5f));
            nameTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            nameTag = nt.gameObject;

            // retrato circular
            var ring = Kit.RT("PortraitRing", box);
            Kit.Place(ring, new Vector2(0, 0), new Vector2(0, 0), new Vector2(31, 27), new Vector2(231, 231));
            var ri = Kit.Img(ring, Kit.Acc, false); ri.sprite = Kit.Circle();
            var mk = Kit.RT("Mask", ring); Kit.Stretch(mk, 5, 5, 5, 5);
            var mi = Kit.Img(mk, Color.white, false); mi.sprite = Kit.Circle();
            mk.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var pr = Kit.RT("Portrait", mk);
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 1); pr.pivot = new Vector2(0.5f, 1);
            pr.anchoredPosition = Vector2.zero; pr.sizeDelta = new Vector2(221, 221);
            por = pr.gameObject.AddComponent<RawImage>(); por.raycastTarget = false;
            portraitRing = ring.gameObject;

            txt = Kit.Txt(box, "", Kit.F(1.75f), TextAnchor.UpperLeft);
            txt.lineSpacing = 1.3f;
            Kit.Stretch(txt.rectTransform, 50, 35, 50, 42);

            var am = Kit.Txt(box, "▼", Kit.F(1.3f), TextAnchor.LowerRight);
            Kit.Place(am.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-31, 15), new Vector2(60, 40));
            advMark = am.gameObject;
            box.gameObject.SetActive(false);
        }

        void SetBoxHeight(float h)
        {
            box.offsetMin = new Vector2(96, 37.8f);
            box.offsetMax = new Vector2(-96, 37.8f + h);
        }

        void BuildDoc()
        {
            docRT = Kit.RT("Document", stage);
            Kit.Place(docRT, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 11), new Vector2(883, 400));
            docRT.localRotation = Quaternion.Euler(0, 0, -0.6f);
            Kit.Img(docRT, new Color32(233, 230, 220, 255), false);
            var sh = docRT.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = new Vector2(0, -19);
            docTxt = Kit.Txt(docRT, "", Kit.F(1.55f), TextAnchor.UpperLeft, -1, -1, false);
            docTxt.color = new Color32(35, 33, 29, 255); docTxt.lineSpacing = 1.2f;
            Kit.Stretch(docTxt.rectTransform, 58, 90, 58, 50);
            var ft = Kit.Txt(docRT, "— clic para continuar —", Kit.F(1.1f), TextAnchor.LowerCenter, -1, -1, false);
            ft.color = new Color(35 / 255f, 33 / 255f, 29 / 255f, 0.55f);
            Kit.Stretch(ft.rectTransform, 0, 25, 0, 0);
            docRT.gameObject.SetActive(false);
        }

        void BuildChoices()
        {
            choicesRoot = Kit.RT("Choices", stage);
            choicesRoot.anchorMin = new Vector2(0.12f, 0.5f); choicesRoot.anchorMax = new Vector2(0.88f, 0.5f);
            choicesRoot.pivot = new Vector2(0.5f, 0.38f);
            choicesRoot.offsetMin = Vector2.zero; choicesRoot.offsetMax = Vector2.zero;
            Kit.VBox(choicesRoot.gameObject, Kit.P(1.1f), TextAnchor.UpperCenter, true);
            var f = choicesRoot.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        void BuildHud()
        {
            var h = Kit.RT("HUD", stage);
            h.anchorMin = new Vector2(0, 1); h.anchorMax = new Vector2(1, 1); h.pivot = new Vector2(0.5f, 1);
            h.offsetMin = new Vector2(0, -72); h.offsetMax = Vector2.zero;
            Kit.Img(h, new Color(0, 0, 0, 0.55f), true);
            var hg = Kit.HBox(h.gameObject, Kit.P(1f), TextAnchor.MiddleLeft);
            hg.padding = new RectOffset(27, 27, 8, 8);
            chapTxt = Kit.Txt(h, "", Kit.F(1.25f), TextAnchor.MiddleLeft);
            chapTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            var sp = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            sp.transform.SetParent(h, false); sp.GetComponent<LayoutElement>().flexibleWidth = 1;
            clockTxt = Kit.Txt(h, "00:00", Kit.F(1.25f), TextAnchor.MiddleRight);
            clockTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            int fs = Kit.F(1.25f);
            Kit.Btn(h, "Historial", fs, 150, 52, LogOpen);
            Kit.Btn(h, "Guardar", fs, 140, 52, SaveGame);
            Kit.Btn(h, "Cargar", fs, 130, 52, () => LoadGame());
            Kit.Btn(h, "Menú", fs, 110, 52, Pause);
            hud = h.gameObject;
            hud.SetActive(false);

            var fl = Kit.Txt(stage, "", Kit.F(1.5f), TextAnchor.MiddleCenter);
            Kit.Place(fl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -115), new Vector2(700, 50));
            fl.gameObject.SetActive(false);
            flashTxt = fl;
        }
        Text flashTxt;
        float flashT;

        RectTransform Overlay(string nm, float alpha, int pad = 58)
        {
            var r = Kit.RT(nm, stage); Kit.Stretch(r);
            Kit.Img(r, new Color(8 / 255f, 9 / 255f, 11 / 255f, alpha), true);
            var v = Kit.VBox(r.gameObject, Kit.P(1.1f), TextAnchor.MiddleCenter, false);
            v.padding = new RectOffset(pad, pad, pad, pad);
            r.gameObject.SetActive(false);
            overlays.Add(r.gameObject);
            return r;
        }

        static void Menu(Transform p, string label, System.Action a) { Kit.Btn(p, label, Kit.F(1.9f), 576, 76, a); }

        void BuildTitle()
        {
            var o = Overlay("Title", 0.55f); ovTitle = o.gameObject;
            Kit.Txt(o, "ESPEJO ROTO", Kit.F(6), TextAnchor.MiddleCenter, 1500, 150);
            Menu(o, "Nueva partida", NewGame);
            bCont = Kit.Btn(o, "Continuar", Kit.F(1.9f), 576, 76, () => LoadGame());
            Menu(o, "Perfiles", ProfOpen);
            Menu(o, "Opciones", OptOpen);
            Menu(o, "Créditos", CredOpen);
            savedTxt = Kit.Txt(o, "", Kit.F(1.2f), TextAnchor.MiddleCenter, 800, 40);
        }

        void BuildName()
        {
            var o = Overlay("Name", 0.92f); ovName = o.gameObject;
            Kit.Txt(o, "Introduce tu nombre", Kit.F(2.6f), TextAnchor.MiddleCenter, 1000, 70);
            Kit.Txt(o, "Así te llamarán durante la investigación, inspector.", Kit.F(1.2f), TextAnchor.MiddleCenter, 1000, 40);

            var go = new GameObject("NameInput", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(o, false);
            Kit.Fix(go, 576, 80);
            var img = go.GetComponent<Image>(); img.color = new Color32(17, 17, 17, 255);
            var ol = go.AddComponent<Outline>(); ol.effectColor = Kit.Acc; ol.effectDistance = new Vector2(1.5f, -1.5f);
            var t = Kit.Txt(go.transform, "", Kit.F(2f)); Kit.Stretch(t.rectTransform, 12, 6, 12, 6); t.supportRichText = false;
            var ph = Kit.Txt(go.transform, "Inspector…", Kit.F(2f)); Kit.Stretch(ph.rectTransform, 12, 6, 12, 6);
            ph.fontStyle = FontStyle.Italic; ph.color = new Color(Kit.Acc.r, Kit.Acc.g, Kit.Acc.b, 0.4f);
            nameInput = go.AddComponent<InputField>();
            nameInput.targetGraphic = img; nameInput.textComponent = t; nameInput.placeholder = ph;
            nameInput.characterLimit = 16;
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            nameInput.onEndEdit.AddListener(s =>
            {
                if (ovName.activeSelf && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) StartGame();
            });
#endif

            Menu(o, "Comenzar", StartGame);
            Kit.Btn(o, "Volver", Kit.F(1.25f), 200, 56, ToTitle);
        }

        void BuildPause()
        {
            var o = Overlay("Pause", 0.92f); ovPause = o.gameObject;
            Kit.Txt(o, "Pausa", Kit.F(2.6f), TextAnchor.MiddleCenter, 1000, 70);
            Menu(o, "Reanudar", Resume);
            Menu(o, "Historial", LogOpen);
            Menu(o, "Perfiles", ProfOpen);
            Menu(o, "Ajustes", OptOpen);
            Menu(o, "Volver al inicio", ToTitle);
        }

        void BuildLog()
        {
            var o = Overlay("Log", 0.92f); ovLog = o.gameObject;
            Kit.Txt(o, "Historial", Kit.F(2.6f), TextAnchor.MiddleCenter, 1000, 70);
            var sv = Kit.RT("Scroll", o);
            Kit.Fix(sv.gameObject, 1536, 648);
            Kit.Img(sv, Color.clear, true);
            var vp = Kit.RT("Viewport", sv); Kit.Stretch(vp); vp.gameObject.AddComponent<RectMask2D>();
            logContent = Kit.RT("Content", vp);
            logContent.anchorMin = new Vector2(0, 1); logContent.anchorMax = new Vector2(1, 1);
            logContent.pivot = new Vector2(0.5f, 1); logContent.offsetMin = Vector2.zero; logContent.offsetMax = Vector2.zero;
            Kit.VBox(logContent.gameObject, 10, TextAnchor.UpperLeft, true);
            logContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            logScroll = sv.gameObject.AddComponent<ScrollRect>();
            logScroll.viewport = vp; logScroll.content = logContent;
            logScroll.horizontal = false; logScroll.vertical = true;
            logScroll.movementType = ScrollRect.MovementType.Clamped; logScroll.scrollSensitivity = 40;
            Kit.Btn(o, "Cerrar", Kit.F(1.25f), 200, 56, CloseOv);
        }

        void BuildOptions()
        {
            var o = Overlay("Options", 0.92f); ovOpt = o.gameObject;
            Kit.Txt(o, "Opciones", Kit.F(2.6f), TextAnchor.MiddleCenter, 1000, 70);
            var row = new GameObject("Row", typeof(RectTransform)); row.transform.SetParent(o, false);
            Kit.HBox(row, 20, TextAnchor.MiddleCenter);
            Kit.Fix(row, 700, 60);
            Kit.Txt(row.transform, "Brillo", Kit.F(1.4f), TextAnchor.MiddleLeft, 120, 50);
            Kit.MakeSlider(row.transform, 460, 50, 50, 130, 100, v => SetBrightness(v));
            Kit.Txt(o, "Color del texto", Kit.F(1.4f), TextAnchor.MiddleCenter, 700, 50);
            var sw = new GameObject("Swatches", typeof(RectTransform)); sw.transform.SetParent(o, false);
            Kit.HBox(sw, 19, TextAnchor.MiddleCenter); Kit.Fix(sw, 400, 64);
            string[] cols = { "#e8d9bf", "#9fd0e8", "#f2b36b", "#c9e6b0" };
            foreach (var hex in cols)
            {
                Color c; ColorUtility.TryParseHtmlString(hex, out c);
                var g = new GameObject("Swatch", typeof(RectTransform), typeof(Image), typeof(Button));
                g.transform.SetParent(sw.transform, false);
                Kit.Fix(g, 58, 58);
                var im = g.GetComponent<Image>(); im.sprite = Kit.Circle(); im.color = c;
                var cc = c;
                g.GetComponent<Button>().onClick.AddListener(() => Kit.SetAcc(cc));
            }
            Kit.Txt(o, "Volumen: pendiente, aún no hay audio.", Kit.F(1.2f), TextAnchor.MiddleCenter, 900, 40);
            Kit.Btn(o, "Cerrar", Kit.F(1.25f), 200, 56, CloseOv);
        }

        void SetBrightness(float v)
        {
            briOv.color = v < 100 ? new Color(0, 0, 0, (100 - v) / 100f) : new Color(1, 1, 1, (v - 100) / 100f * 0.5f);
        }

        void BuildProfiles()
        {
            var o = Overlay("Profiles", 0.92f, 30); ovProf = o.gameObject;
            Kit.Txt(o, "Perfiles", Kit.F(2.6f), TextAnchor.MiddleCenter, 1000, 60);
            var cards = new GameObject("Cards", typeof(RectTransform)); cards.transform.SetParent(o, false);
            Kit.HBox(cards, Kit.P(2f), TextAnchor.UpperCenter);

            Card(cards.transform, "Sprites/spr_D", Color.white, "Carlton Douglas",
                 "Hijo del fallecido. Te acompaña durante toda la historia… pero nada es lo que parece.", false);
            Card(cards.transform, "Sprites/spr_A", Color.white, "Alina",
                 "Amante del senderismo y prima del inspector. Su ayuda es clave para revelar la verdad.", false);
            Card(cards.transform, "Sprites/spr_X0", new Color32(42, 45, 51, 255), "El Detective",
                 "El inspector que guía la investigación: el personaje que controla el jugador.", true);

            var th = new GameObject("Thumbs", typeof(RectTransform)); th.transform.SetParent(o, false);
            Kit.HBox(th, Kit.P(1f), TextAnchor.MiddleCenter);
            string[,] bgs = { { "cabana", "Cabaña" }, { "cafe", "Café" }, { "inv", "Investigación" }, { "tarde", "Sendero (tarde)" },
                              { "noche", "Sendero (noche)" }, { "pueblo", "Pueblo" }, { "sala", "Interrogatorio" }, { "hospital", "Hospital" } };
            for (int i = 0; i < bgs.GetLength(0); i++)
            {
                var g = new GameObject("Thumb", typeof(RectTransform), typeof(RawImage));
                g.transform.SetParent(th.transform, false);
                Kit.Fix(g, 202, 113);
                var ri = g.GetComponent<RawImage>(); ri.texture = Tex("Backgrounds/" + bgs[i, 0]); ri.raycastTarget = false;
                var l = Kit.Txt(g.transform, bgs[i, 1], Kit.F(0.95f), TextAnchor.LowerLeft, -1, -1, false);
                l.color = Color.white; Kit.Stretch(l.rectTransform, 6, 4, 4, 4);
                l.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            }
            Kit.Btn(o, "Cerrar", Kit.F(1.25f), 200, 56, CloseOv);
        }

        void Card(Transform parent, string path, Color imgBg, string title, string desc, bool isDetective)
        {
            var c = new GameObject("Card", typeof(RectTransform), typeof(Image));
            c.transform.SetParent(parent, false);
            c.GetComponent<Image>().color = new Color32(21, 24, 28, 255);
            var ol = c.AddComponent<Outline>(); ol.effectColor = new Color(Kit.Acc.r, Kit.Acc.g, Kit.Acc.b, 0.27f);
            var v = Kit.VBox(c, 12, TextAnchor.UpperCenter, true); v.padding = new RectOffset(27, 27, 27, 27);
            Kit.Fix(c, 461, -1);

            var box0 = Kit.RT("ImageBox", c.transform); Kit.Fix(box0.gameObject, 407, 340);
            var bgi = Kit.Img(box0, imgBg, false);
            var ir = Kit.RT("Img", box0);
            ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 1); ir.pivot = new Vector2(0.5f, 1);
            var ri = ir.gameObject.AddComponent<RawImage>(); ri.texture = Tex(path); ri.raycastTarget = false;
            Vector2 d = Dim(path, ri.texture);
            float w = 340f * d.x / d.y, h = 340f;
            if (w > 407f) { h = 407f * d.y / d.x; w = 407f; }
            ir.anchoredPosition = Vector2.zero; ir.sizeDelta = new Vector2(w, h);

            var n = Kit.Txt(c.transform, title, Kit.F(1.25f), TextAnchor.MiddleCenter, -1, 30);
            n.fontStyle = FontStyle.Bold;
            var ds = Kit.Txt(c.transform, desc, Kit.F(1.1f), TextAnchor.UpperCenter, -1, 110);
            if (isDetective) { cX = ri; cXbg = bgi; cXn = n; cXd = ds; }
        }

        void PaintDet()
        {
            if (cX == null) return;
            cX.texture = Tex(seen ? "Sprites/spr_X1" : "Sprites/spr_X0");
            cXbg.color = seen ? Color.white : (Color)new Color32(42, 45, 51, 255);
            cXn.text = seen ? "El Inspector" : "El Detective";
            cXd.text = seen ? "El inspector que guió la investigación. Ahora ya conoces su rostro."
                            : "El inspector que guía la investigación: el personaje que controla el jugador.";
        }

        void BuildCredits()
        {
            var o = Overlay("Credits", 0.92f); ovCred = o.gameObject;
            Kit.Txt(o, "Créditos", Kit.F(2.6f), TextAnchor.MiddleCenter, 1000, 70);
            Kit.Txt(o, "Espejo Roto — primera versión jugable.\nEquipo de desarrollo: por completar.", Kit.F(1.7f), TextAnchor.MiddleCenter, 1000, 120);
            Kit.Btn(o, "Cerrar", Kit.F(1.25f), 200, 56, CloseOv);
        }

        void BuildEnd()
        {
            var o = Overlay("End", 0.92f); ovEnd = o.gameObject;
            // el detective revelado, a la derecha
            var rv = Kit.RT("Reveal", o);
            rv.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            float rh = StageH * 0.94f, rw = rh * 500f / 986f;
            Kit.Place(rv, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-StageW * 0.07f, 0), new Vector2(rw, rh));
            var gl = Kit.RT("Glow", rv); gl.anchorMin = new Vector2(-0.45f, 0); gl.anchorMax = new Vector2(1.45f, 0.94f);
            gl.offsetMin = Vector2.zero; gl.offsetMax = Vector2.zero;
            var gi = Kit.Img(gl, new Color(Kit.Acc.r, Kit.Acc.g, Kit.Acc.b, 0.26f), false); gi.sprite = Kit.Glow();
            var a = Kit.RT("RvA", rv); Kit.Stretch(a); rvA = a.gameObject.AddComponent<RawImage>(); rvA.texture = Tex("Sprites/spr_X0"); rvA.raycastTarget = false;
            var b = Kit.RT("RvB", rv); Kit.Stretch(b); rvB = b.gameObject.AddComponent<RawImage>(); rvB.texture = Tex("Sprites/spr_X1"); rvB.raycastTarget = false;

            // texto, a la izquierda (el original deja 40% libre a la derecha)
            var col = Kit.RT("Column", o);
            col.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            col.anchorMin = new Vector2(0, 0); col.anchorMax = new Vector2(0.6f, 1);
            col.offsetMin = Vector2.zero; col.offsetMax = Vector2.zero;
            var v = Kit.VBox(col.gameObject, Kit.P(1.1f), TextAnchor.MiddleCenter, false);
            v.padding = new RectOffset(58, 58, 58, 58);
            endT = Kit.Txt(col, "", Kit.F(4.5f), TextAnchor.MiddleCenter, 1000, 120);
            endP = Kit.Txt(col, "", Kit.F(1.7f), TextAnchor.MiddleCenter, 806, 100);
            rvCap = Kit.Txt(col, "", Kit.F(1.5f), TextAnchor.MiddleCenter, 768, 90);
            Menu(col, "Volver al inicio", ToTitle);
        }

        // =====================================================================
        //  Utilidades
        // =====================================================================
        Texture2D Tex(string path)
        {
            Texture2D t;
            if (texCache.TryGetValue(path, out t)) return t;
            t = Resources.Load<Texture2D>(path);
            if (t == null) Debug.LogWarning("Espejo Roto: no se encontró la imagen Resources/" + path);
            texCache[path] = t;
            return t;
        }

        static Vector2 Dim(string path, Texture t)
        {
            Vector2 v;
            if (Dims.TryGetValue(path, out v)) return v;
            return t != null ? new Vector2(t.width, t.height) : new Vector2(16, 9);
        }

        string Tx(string s) { return s.Replace("{n}", S.name); }
        bool HasFlag(string f) { return S.flags.Contains(f); }

        SaveData Fresh()
        {
            return new SaveData { node = firstId, name = "Inspector", bg = "cabana", tone = "cold", spr = "", chap = "" };
        }

        void Flash(string m)
        {
            flashTxt.text = m; flashTxt.gameObject.SetActive(true); flashT = 1.6f;
            flashTxt.transform.SetAsLastSibling();
        }

        // ---------------- aspecto (fondo / tinte / sprites) ----------------
        void SetBg(string key, bool snap)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (key == curBg && !snap) return;
            curBg = key;
            int on = bgFront == 0 ? 1 : 0;
            bgFront = on;
            bg[on].texture = Tex("Backgrounds/" + key);
            bgT[on] = 1; bgT[1 - on] = 0;
            if (snap) { bgA[on] = 1; bgA[1 - on] = 0; }
        }

        void SetTint(string tone, bool snap)
        {
            tintTarget = tone == "warm" ? TWarm : tone == "cold" ? TCold : Color.clear;
            if (snap) tintCur = tintTarget;
        }

        void SetSprites(string list, bool snap)
        {
            list = list ?? "";
            sD.on = list.Contains("D"); sA.on = list.Contains("A"); sX.on = list.Contains("X");
            if (snap) { sD.t = sD.on ? 1 : 0; sA.t = sA.on ? 1 : 0; sX.t = sX.on ? 1 : 0; }
        }

        void Look(bool snap) { SetBg(S.bg, snap); SetTint(S.tone, snap); SetSprites(S.spr, snap); }

        void AnimSlot(Slot s, float dt)
        {
            s.t = Mathf.MoveTowards(s.t, s.on ? 1f : 0f, dt / 0.6f);
            s.img.color = new Color(1, 1, 1, s.t);
            s.img.enabled = s.t > 0.001f;
            s.img.rectTransform.anchoredPosition = new Vector2(s.left * StageW + (1f - s.t) * Kit.P(3f), -StageH * 0.07f);
        }

        // =====================================================================
        //  Flujo de la historia
        // =====================================================================
        void Show(string id, bool quiet)
        {
            S.node = id;
            Node n = N[id]; cur = n;
            if (!string.IsNullOrEmpty(n.bg)) S.bg = n.bg;
            if (!string.IsNullOrEmpty(n.tone)) S.tone = n.tone;
            if (n.hasSpr) S.spr = n.spr;
            if (!string.IsNullOrEmpty(n.ch)) S.chap = n.ch;
            Look(false);
            chapTxt.text = S.chap ?? "";
            ClearChoices();

            string who = string.IsNullOrEmpty(n.who) ? "" : Tx(n.who);
            string pk = null;
            if (n.p == "D" || n.p == "A") pk = "Portraits/por_" + n.p + (n.e == 1 ? "1" : "0");
            nameTag.SetActive(who != "");
            nameTxt.text = who;
            portraitRing.SetActive(pk != null);
            if (pk != null)
            {
                por.texture = Tex(pk);
                Vector2 d = Dim(pk, por.texture);
                por.rectTransform.sizeDelta = new Vector2(221, 221f * d.y / d.x);
            }

            bool isDoc = !string.IsNullOrEmpty(n.doc);
            box.gameObject.SetActive(play && !isDoc);
            txt.fontStyle = who == "" ? FontStyle.Italic : FontStyle.Normal;
            txt.color = new Color(Kit.Acc.r, Kit.Acc.g, Kit.Acc.b, who == "" ? 0.92f : 1f);

            if (isDoc)
            {
                docRT.gameObject.SetActive(true);
                docTxt.text = n.doc;
                float ph = docTxt.preferredHeight;
                docRT.sizeDelta = new Vector2(883, ph + 140);
                Log("Documento", n.doc.Replace("\n\n", " ").Replace("\n", " "), quiet);
                typing = false; full = ""; txt.text = "";
                return;
            }

            docRT.gameObject.SetActive(false);
            full = Tx(n.text);
            Log(who, full, quiet);

            // la caja crece con el texto (el HTML original crece sola)
            float left = pk != null ? 288f : 50f;
            Kit.Stretch(txt.rectTransform, left, 35, 50, 42);
            txt.text = full;
            float need = txt.preferredHeight + 85f;
            SetBoxHeight(Mathf.Max(pk != null ? 290f : 260f, need));

            typed = 0; typeAcc = 0; typing = true;
            advMark.SetActive(false);
            txt.text = Reveal(full, 0);
        }

        void Log(string w, string t, bool quiet)
        {
            if (quiet && S.log.Count > 0)
            {
                var last = S.log[S.log.Count - 1];
                if (last.w == w && last.t == t) return;
            }
            S.log.Add(new LogEntry { w = w, t = t });
            if (S.log.Count > 200) S.log.RemoveAt(0);
        }

        static string Reveal(string s, int i)
        {
            i = Mathf.Clamp(i, 0, s.Length);
            return s.Substring(0, i) + "<color=#00000000>" + s.Substring(i) + "</color>";
        }

        void Done()
        {
            typing = false;
            txt.text = full;
            Node n = cur;
            Choice[] c = (!string.IsNullOrEmpty(n.ifFlag) && HasFlag(n.ifFlag)) ? null : n.choices;
            if (c != null && c.Length > 0)
            {
                foreach (var o in c) AddChoice(o);
                choicesActive = true;
            }
            else advMark.SetActive(true);
        }

        void AddChoice(Choice o)
        {
            var b = Kit.Btn(choicesRoot, o.t, Kit.F(1.7f), -1, 100, () =>
            {
                if (!string.IsNullOrEmpty(o.f) && !HasFlag(o.f)) S.flags.Add(o.f);
                S.log.Add(new LogEntry { w = Tx("Inspector {n}"), t = o.t });
                Show(o.go, false);
            });
            var t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
            Kit.Stretch(t.rectTransform, 38, 0, 38, 0);
        }

        void ClearChoices()
        {
            choicesActive = false;
            foreach (Transform c in choicesRoot) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
        }

        void Adv()
        {
            if (!play) return;
            if (typing) { Done(); return; }
            if (choicesActive) return;
            if (cur.isEnd) { ShowEnd(cur.endTitle, cur.endText); return; }
            if (!string.IsNullOrEmpty(cur.ifFlag) && HasFlag(cur.ifFlag)) { Show(cur.ifGo, false); return; }
            if (!string.IsNullOrEmpty(cur.next)) Show(cur.next, false);
        }

        void ShowEnd(string title, string text)
        {
            play = false;
            endT.text = title; endP.text = text;
            ovEnd.SetActive(true);
            rvCap.text = title.ToLower().Contains("malo")
                ? "El rostro tras la sombra: el inspector que no pudo contarla."
                : "El rostro tras la sombra: el inspector que descubrió la verdad.";
            seen = true; PlayerPrefs.SetInt(KReveal, 1); PlayerPrefs.Save(); PaintDet();
            endTimer = 0; endAct = true;
            rvA.color = Color.white; rvB.color = new Color(1, 1, 1, 0);
            rvCap.color = new Color(Kit.Acc.r, Kit.Acc.g, Kit.Acc.b, 0);
        }

        // =====================================================================
        //  Pantallas y acciones de menú
        // =====================================================================
        void CloseAll() { foreach (var o in overlays) o.SetActive(false); }

        bool OtherOverlay()
        {
            foreach (var o in overlays)
                if (o.activeSelf && o != ovPause && o != ovTitle && o != ovEnd) return true;
            return false;
        }

        bool AnyOverlay() { foreach (var o in overlays) if (o.activeSelf) return true; return false; }

        void OpenOv(GameObject o)
        {
            returnToPause = ovPause.activeSelf;
            foreach (var x in overlays) if (x != ovPause) x.SetActive(false);
            o.SetActive(true);
        }

        void CloseOv()
        {
            CloseAll();
            if (returnToPause) ovPause.SetActive(true);
            else if (!hud.activeSelf) ovTitle.SetActive(true);
            returnToPause = false;
        }

        void Enter()
        {
            play = true; endAct = false;
            hud.SetActive(true);
            CloseAll(); returnToPause = false;
            Look(true);
            Show(S.node, true);
        }

        void NewGame() { OpenOv(ovName); nameInput.text = ""; nameInput.ActivateInputField(); }

        void StartGame()
        {
            S = Fresh();
            string nm = (nameInput.text ?? "").Trim().Replace("<", "").Replace(">", "");
            S.name = nm.Length > 0 ? nm : "Inspector";
            Enter();
        }

        bool LoadGame()
        {
            string js = PlayerPrefs.GetString(KSave, "");
            if (string.IsNullOrEmpty(js)) return false;
            var s = JsonUtility.FromJson<SaveData>(js);
            if (s == null || string.IsNullOrEmpty(s.node) || !N.ContainsKey(s.node)) return false;
            if (s.flags == null) s.flags = new List<string>();
            if (s.log == null) s.log = new List<LogEntry>();
            S = s;
            Enter();
            return true;
        }

        void SaveGame()
        {
            PlayerPrefs.SetString(KSave, JsonUtility.ToJson(S));
            PlayerPrefs.Save();
            Flash("Partida guardada");
            RefreshTitle();
        }

        void Pause() { play = false; ovPause.SetActive(true); }
        void Resume() { ovPause.SetActive(false); play = true; }

        void LogOpen()
        {
            foreach (Transform c in logContent) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
            foreach (var l in S.log)
            {
                string head = string.IsNullOrEmpty(l.w) ? "" : "<color=#f59443>" + l.w + ":</color> ";
                Kit.Txt(logContent, head + l.t, Kit.F(1.5f), TextAnchor.UpperLeft);
            }
            OpenOv(ovLog);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(logContent);
            logScroll.verticalNormalizedPosition = 0f;
        }

        void ProfOpen() { PaintDet(); OpenOv(ovProf); }
        void OptOpen() { OpenOv(ovOpt); }
        void CredOpen() { OpenOv(ovCred); }

        void ToTitle()
        {
            play = false; endAct = false; typing = false;
            CloseAll(); returnToPause = false;
            ovTitle.SetActive(true);
            hud.SetActive(false); box.gameObject.SetActive(false); docRT.gameObject.SetActive(false);
            ClearChoices();
            S = Fresh();
            SetSprites("", true);
            SetBg("cabana", true);
            SetTint("cold", true);
            RefreshTitle();
            PaintDet();
        }

        void RefreshTitle()
        {
            string js = PlayerPrefs.GetString(KSave, "");
            bool has = !string.IsNullOrEmpty(js);
            bCont.interactable = has;
            savedTxt.text = "";
            if (has)
            {
                var s = JsonUtility.FromJson<SaveData>(js);
                savedTxt.text = "Partida guardada · " + (string.IsNullOrEmpty(s.chap) ? "Capítulo 1" : s.chap);
            }
        }

        // =====================================================================
        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < 2; i++)
            {
                bgA[i] = Mathf.MoveTowards(bgA[i], bgT[i], dt / 0.8f);
                bg[i].color = new Color(1, 1, 1, bgA[i]);
            }
            Vector4 tc = Vector4.MoveTowards(tintCur, tintTarget, dt * 0.6f);
            tintCur = tc; tint.color = tintCur;
            AnimSlot(sD, dt); AnimSlot(sA, dt); AnimSlot(sX, dt);

            if (play)
            {
                clockAcc += dt;
                while (clockAcc >= 1f) { clockAcc -= 1f; S.t++; }
                clockTxt.text = (S.t / 60).ToString("00") + ":" + (S.t % 60).ToString("00");
            }

            if (typing)
            {
                typeAcc += dt;
                bool changed = false;
                while (typeAcc >= 0.022f && typed < full.Length) { typed += 2; typeAcc -= 0.022f; changed = true; }
                if (typed >= full.Length) Done();
                else if (changed) txt.text = Reveal(full, typed);
            }

            if (advMark.activeSelf)
            {
                var t = advMark.GetComponent<Text>();
                var c = t.color; c.a = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6.28f); t.color = c;
            }

            if (flashT > 0) { flashT -= dt; if (flashT <= 0) flashTxt.gameObject.SetActive(false); }

            if (endAct)
            {
                endTimer += dt;
                float p = Mathf.Clamp01((endTimer - 0.9f) / 2.6f);
                rvA.color = new Color(1, 1, 1, 1 - p); rvB.color = new Color(1, 1, 1, p);
                var cc = rvCap.color; cc.a = Mathf.Clamp01((endTimer - 2.5f) / 1.8f) * 0.85f; rvCap.color = cc;
                if (endTimer > 6f) endAct = false;
            }

#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            if ((enter || Input.GetKeyDown(KeyCode.Space)) && !AnyOverlay()) Adv();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (OtherOverlay()) CloseOv();
                else if (ovPause.activeSelf) Resume();
                else if (play) Pause();
            }
#endif
        }
    }
}
