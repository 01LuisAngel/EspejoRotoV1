using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>
    /// Novela visual "Espejo Roto" (port del HTML). Toda la interfaz se construye por código
    /// sobre un Canvas, así que basta con tener este componente en cualquier escena.
    /// </summary>
    public class EspejoRotoGame : MonoBehaviour
    {
        // ------------------------------------------------------------ constantes
        const float W = 1920f, H = 1080f;
        const string KeySlots = "espejoRoto.v3.slots";
        const string KeyReveal = "espejoRoto.v2.reveal";
        const int SlotCount = 3;

        static readonly Color Acc0 = new Color(0.91f, 0.85f, 0.75f);
        static readonly Color Gold = new Color(0.72f, 0.58f, 0.35f);
        static readonly Color Gold2 = new Color(0.86f, 0.74f, 0.50f);
        static readonly Color Warm = new Color(0.96f, 0.58f, 0.26f);
        static readonly Color Ice = new Color(0.55f, 0.76f, 0.92f);

        // fondo (clave del guion) -> archivo en Resources/Art/Backgrounds
        static readonly Dictionary<string, string> BgFile = new Dictionary<string, string> {
            {"cabana","cabana"},{"cafe","cafe"},{"inv","investigacion"},{"tarde","sendero_tarde"},
            {"noche","sendero_noche"},{"pueblo","pueblo"},{"sala","sala"},{"hospital","hospital"}
        };
        static readonly string[][] BgNames = {
            new[]{"cabana","Cabaña"}, new[]{"cafe","Café"}, new[]{"inv","Investigación"},
            new[]{"tarde","Sendero (tarde)"}, new[]{"noche","Sendero (noche)"},
            new[]{"pueblo","Pueblo"}, new[]{"sala","Interrogatorio"}, new[]{"hospital","Hospital"}
        };

        // ------------------------------------------------------------ estado
        Story story;
        SaveData S;
        Node cur;
        bool play, typing;
        string full = "";
        Coroutine typeCo;
        string openRet;           // desde dónde se abrió una pantalla: title / pause / game
        string slotMode = "save";
        bool seenReveal;
        Color textColor = Acc0;
        float clockAcc;

        // ------------------------------------------------------------ UI
        Font font;
        Transform root;
        readonly Dictionary<string, GameObject> ov = new Dictionary<string, GameObject>();
        readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();

        CanvasGroup bgA, bgB; RawImage bgAImg, bgBImg; bool bgFlip; string curBg = "";
        Image tint; Color tintTarget = Color.clear;
        CanvasGroup sprD, sprA, sprX;
        GameObject hud, box, docPanel, choicesPanel, clickCatcher;
        Text chapText, clockText, nameText, bodyText, advText, docText, savedText, slotTitle, logText;
        RawImage portrait; RectTransform bodyRT, nameRT;
        Image brightness;
        Button[] titleBtns, pauseBtns;
        Button contBtn, loadBtn;
        RectTransform slotBox; ScrollRect logScroll;
        InputField nameInput;
        Text endTitle, endText, endCap; RawImage revA, revB; CanvasGroup capGroup;
        RawImage cardD, cardA, cardX; Text cardXName, cardXDesc;
        GameObject titleRoot, pauseRoot;
        RectTransform stageRT, canvasRT;
        float sprD_t, sprA_t, sprX_t; int lastEnterFrame = -10;

        // ============================================================ ciclo de vida
        void Awake()
        {
            story = Story.Load();
            font = LoadFont();
            try { seenReveal = PlayerPrefs.GetInt(KeyReveal, 0) == 1; } catch (Exception) { }
            EnsureEventSystem();
            BuildUI();
            S = Fresh();
            SetBg("cabana", true);
            tint.color = ToneColor("cold"); tintTarget = tint.color;
            Refresh();
            ShowOnly("title");
            FocusFirst(titleBtns);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // escala el escenario 16:9 para que quepa en cualquier proporción de pantalla
            float sc = Mathf.Min(canvasRT.rect.width / W, canvasRT.rect.height / H);
            if (sc > 0f) stageRT.localScale = new Vector3(sc, sc, 1f);

            sprD.alpha = Mathf.MoveTowards(sprD.alpha, sprD_t, dt / 0.6f);
            sprA.alpha = Mathf.MoveTowards(sprA.alpha, sprA_t, dt / 0.6f);
            sprX.alpha = Mathf.MoveTowards(sprX.alpha, sprX_t, dt / 0.6f);

            // reloj de partida
            if (play) { clockAcc += dt; if (clockAcc >= 1f) { int s = (int)clockAcc; clockAcc -= s; S.t += s; clockText.text = MmSs(S.t); } }

            // transiciones suaves
            bgA.alpha = Mathf.MoveTowards(bgA.alpha, bgFlip ? 0f : 1f, dt / 0.8f);
            bgB.alpha = Mathf.MoveTowards(bgB.alpha, bgFlip ? 1f : 0f, dt / 0.8f);
            tint.color = Color.Lerp(tint.color, tintTarget, dt * 3f);

            // teclado
            if (Kb.Esc()) { Esc(); return; }
            EventSystem es = EventSystem.current;
            bool inInput = nameInput != null && nameInput.isFocused;
            if (play && !inInput)
            {
                if (es != null && es.currentSelectedGameObject != null) es.SetSelectedGameObject(null);
                if (Kb.Advance() && Time.frameCount - lastEnterFrame > 1) Adv();
            }
            else if (!play && es != null && es.currentSelectedGameObject == null && !inInput)
            {
                if (IsOn("title")) FocusFirst(titleBtns);
                else if (IsOn("pause")) FocusFirst(pauseBtns);
            }
        }

        // ============================================================ utilidades de UI
        static Font LoadFont()
        {
            Font f = Resources.Load<Font>("Fonts/Main"); // opcional: suelta aquí tu .ttf
            if (f != null) return f;
#if UNITY_2022_2_OR_NEWER
            f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            f = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 16);
            return f;
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindObjectOfType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        static GameObject NewUI(string n, Transform p)
        {
            GameObject go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(p, false);
            return go;
        }

        static RectTransform Anchor(GameObject go, float x0, float y0, float x1, float y1)
        {
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
            return r;
        }

        static RectTransform Stretch(GameObject go) { return Anchor(go, 0, 0, 1, 1); }

        static Color C(float r, float g, float b, float a = 1f) { return new Color(r, g, b, a); }

        Image Img(Transform p, string n, Color c, bool raycast = false)
        {
            GameObject go = NewUI(n, p);
            Image i = go.AddComponent<Image>(); i.color = c; i.raycastTarget = raycast;
            return i;
        }

        RawImage Raw(Transform p, string n, Texture t)
        {
            GameObject go = NewUI(n, p);
            RawImage r = go.AddComponent<RawImage>(); r.texture = t; r.raycastTarget = false;
            return r;
        }

        Text Txt(Transform p, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, string n = "Text")
        {
            GameObject go = NewUI(n, p);
            Text t = go.AddComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true; t.raycastTarget = false;
            return t;
        }

        static LayoutElement LE(GameObject go, float h, float w = -1)
        {
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = h; if (w > 0) le.preferredWidth = w;
            return le;
        }

        /// Columna vertical centrada (menús, listas).
        RectTransform Column(Transform p, float x0, float y0, float x1, float y1, float spacing, TextAnchor al = TextAnchor.MiddleCenter)
        {
            GameObject go = NewUI("Column", p);
            RectTransform r = Anchor(go, x0, y0, x1, y1);
            VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childAlignment = al;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return r;
        }

        Button Btn(Transform p, string label, int size, UnityAction a, float h = 64)
        {
            GameObject go = NewUI("Btn_" + label, p);
            Image img = go.AddComponent<Image>(); img.color = Color.white;
            Button b = go.AddComponent<Button>(); b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.normalColor = C(.10f, .13f, .17f, .96f); cb.highlightedColor = C(.18f, .26f, .36f, 1f);
            cb.pressedColor = C(.26f, .36f, .48f, 1f); cb.selectedColor = cb.highlightedColor;
            cb.disabledColor = C(.10f, .13f, .17f, .40f); cb.colorMultiplier = 1f; cb.fadeDuration = 0.1f;
            b.colors = cb;
            Image stripe = Img(go.transform, "Stripe", Gold);
            RectTransform sr = stripe.rectTransform; sr.anchorMin = new Vector2(0, 0); sr.anchorMax = new Vector2(0, 1);
            sr.pivot = new Vector2(0, .5f); sr.sizeDelta = new Vector2(5, 0); sr.anchoredPosition = Vector2.zero;
            Text t = Txt(go.transform, label, size, Acc0, TextAnchor.MiddleCenter, "Label");
            Stretch(t.gameObject);
            if (a != null) b.onClick.AddListener(a);
            LE(go, h);
            return b;
        }

        /// Botón de solo texto (menú del título).
        Button TextBtn(Transform p, string label, int size, UnityAction a, float h = 54)
        {
            GameObject go = NewUI("TBtn_" + label, p);
            Image hit = go.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            Button b = go.AddComponent<Button>();
            Text t = Txt(go.transform, label, size, Color.white, TextAnchor.MiddleCenter, "Label");
            Stretch(t.gameObject);
            b.targetGraphic = t;
            ColorBlock cb = b.colors;
            cb.normalColor = C(.80f, .82f, .81f); cb.highlightedColor = C(1f, .90f, .87f);
            cb.pressedColor = C(1f, .70f, .62f); cb.selectedColor = cb.highlightedColor;
            cb.disabledColor = C(1f, 1f, 1f, .33f); cb.fadeDuration = 0.12f;
            b.colors = cb;
            b.onClick.AddListener(a);
            LE(go, h);
            return b;
        }

        /// Botón de la pantalla de pausa (placa metálica).
        Button PlateBtn(Transform p, string label, UnityAction a, float h)
        {
            Button b = Btn(p, label, 36, a, h);
            return b;
        }

        Texture2D Tex(string path)
        {
            Texture2D t;
            if (texCache.TryGetValue(path, out t)) return t;
            t = Resources.Load<Texture2D>(path);
            if (t == null) Debug.LogWarning("Espejo Roto: no se encontró la textura " + path);
            texCache[path] = t;
            return t;
        }

        GameObject Overlay(string id, Color bg)
        {
            GameObject go = NewUI("Overlay_" + id, root);
            Stretch(go);
            Image i = go.AddComponent<Image>(); i.color = bg; i.raycastTarget = true;
            go.SetActive(false);
            ov[id] = go;
            return go;
        }

        Text Heading(Transform p, string s, float h = 80, int size = 56)
        {
            Text t = Txt(p, s, size, Gold2);
            LE(t.gameObject, h);
            return t;
        }

        Text Small(Transform p, string s, float h = 40, int size = 26)
        {
            Text t = Txt(p, s, size, new Color(Acc0.r, Acc0.g, Acc0.b, .75f));
            LE(t.gameObject, h);
            return t;
        }

        // ============================================================ construcción de la interfaz
        void BuildUI()
        {
            GameObject cgo = new GameObject("EspejoRoto_Canvas", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            Canvas canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            CanvasScaler cs = cgo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(W, H); cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; cs.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            // marco 16:9 (se ajusta con barras negras si la pantalla es de otra proporción)
            GameObject black = NewUI("Black", cgo.transform); Stretch(black);
            black.AddComponent<Image>().color = Color.black;
            GameObject stage = NewUI("Stage", cgo.transform);
            stageRT = stage.GetComponent<RectTransform>();
            stageRT.anchorMin = stageRT.anchorMax = stageRT.pivot = new Vector2(.5f, .5f);
            stageRT.sizeDelta = new Vector2(W, H); stageRT.anchoredPosition = Vector2.zero;
            canvasRT = cgo.GetComponent<RectTransform>();
            stage.AddComponent<RectMask2D>();
            root = stage.transform;

            // fondos
            GameObject ga = NewUI("BG_A", root); Stretch(ga); bgA = ga.AddComponent<CanvasGroup>(); bgA.blocksRaycasts = false;
            bgAImg = ga.AddComponent<RawImage>(); bgAImg.raycastTarget = false;
            GameObject gb = NewUI("BG_B", root); Stretch(gb); bgB = gb.AddComponent<CanvasGroup>(); bgB.blocksRaycasts = false; bgB.alpha = 0;
            bgBImg = gb.AddComponent<RawImage>(); bgBImg.raycastTarget = false;
            tint = Img(root, "Tint", Color.clear); Stretch(tint.gameObject);

            // sprites de personajes (misma colocación que el HTML: top 7 %, alto 118 %)
            sprD = SpriteLayer("Douglas", "Art/Sprites/douglas", 0.58f);
            sprA = SpriteLayer("Alina", "Art/Sprites/alina", 0.06f);
            sprX = SpriteLayer("Detective", "Art/Sprites/detective_sombra", 0.56f);

            // clic para avanzar
            clickCatcher = NewUI("ClickCatcher", root); Stretch(clickCatcher);
            clickCatcher.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            Button cc = clickCatcher.AddComponent<Button>(); cc.transition = Selectable.Transition.None;
            cc.onClick.AddListener(Adv);
            cc.navigation = new Navigation { mode = Navigation.Mode.None };

            BuildDocument();
            BuildDialogueBox();
            BuildChoices();
            BuildHud();
            BuildTitle();
            BuildPause();
            BuildNameScreen();
            BuildSlots();
            BuildSimpleScreens();
            BuildEnd();

            brightness = Img(root, "Brightness", Color.clear);
            Stretch(brightness.gameObject);
        }

        CanvasGroup SpriteLayer(string n, string path, float left)
        {
            Texture2D t = Tex(path);
            GameObject go = NewUI("Sprite_" + n, root);
            RawImage r = go.AddComponent<RawImage>(); r.texture = t; r.raycastTarget = false;
            RectTransform rt = go.GetComponent<RectTransform>();
            float h = H * 1.18f, w = t != null ? h * t.width / t.height : h * 0.5f;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(left * W, -H * 0.07f);
            CanvasGroup g = go.AddComponent<CanvasGroup>(); g.alpha = 0; g.blocksRaycasts = false;
            return g;
        }

        void BuildDocument()
        {
            docPanel = NewUI("Documento", root);
            RectTransform r = Anchor(docPanel, 0.27f, 0.08f, 0.73f, 0.92f);
            Image paper = docPanel.AddComponent<Image>(); paper.color = new Color(0.91f, 0.90f, 0.86f); paper.raycastTarget = false;
            docPanel.transform.localRotation = Quaternion.Euler(0, 0, -0.6f);
            GameObject tg = NewUI("Texto", docPanel.transform);
            Anchor(tg, 0.06f, 0.12f, 0.94f, 0.94f);
            docText = tg.AddComponent<Text>();
            docText.font = font; docText.fontSize = 34; docText.color = C(.14f, .13f, .11f);
            docText.alignment = TextAnchor.UpperLeft; docText.raycastTarget = false;
            docText.resizeTextForBestFit = true; docText.resizeTextMinSize = 20; docText.resizeTextMaxSize = 34;
            Text hint = Txt(docPanel.transform, "— clic para continuar —", 24, C(.14f, .13f, .11f, .55f));
            Anchor(hint.gameObject, 0, 0.02f, 1, 0.09f);
            docPanel.SetActive(false);
        }

        void BuildDialogueBox()
        {
            box = NewUI("CajaDialogo", root);
            Anchor(box, 0.05f, 0.035f, 0.95f, 0.31f);
            Image bi = box.AddComponent<Image>(); bi.color = C(.04f, .06f, .08f, .88f); bi.raycastTarget = false;
            Image topLine = Img(box.transform, "Linea", C(.72f, .58f, .35f, .6f));
            Anchor(topLine.gameObject, 0, 1, 1, 1).sizeDelta = new Vector2(0, 2);
            RectTransform tl = topLine.rectTransform; tl.anchorMin = new Vector2(0, 1); tl.anchorMax = new Vector2(1, 1); tl.pivot = new Vector2(.5f, 1); tl.sizeDelta = new Vector2(0, 2); tl.anchoredPosition = Vector2.zero;

            GameObject pg = NewUI("Retrato", box.transform);
            RectTransform prt = pg.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0, 0.5f); prt.anchorMax = new Vector2(0, 0.5f); prt.pivot = new Vector2(0, 0.5f);
            prt.sizeDelta = new Vector2(150, 206); prt.anchoredPosition = new Vector2(36, 0);
            Image frame = pg.AddComponent<Image>(); frame.color = Gold; frame.raycastTarget = false;
            portrait = Raw(pg.transform, "Img", null);
            RectTransform pr = Stretch(portrait.gameObject); pr.offsetMin = new Vector2(3, 3); pr.offsetMax = new Vector2(-3, -3);
            portraitFrame = pg;

            nameText = Txt(box.transform, "", 34, Gold2, TextAnchor.MiddleLeft, "Nombre");
            nameRT = Anchor(nameText.gameObject, 0.03f, 0.74f, 0.9f, 0.97f);
            nameText.fontStyle = FontStyle.Bold;

            bodyText = Txt(box.transform, "", 34, textColor, TextAnchor.UpperLeft, "Texto");
            bodyRT = Anchor(bodyText.gameObject, 0.03f, 0.08f, 0.97f, 0.74f);
            bodyText.resizeTextForBestFit = true; bodyText.resizeTextMinSize = 20; bodyText.resizeTextMaxSize = 34;
            bodyText.verticalOverflow = VerticalWrapMode.Truncate;

            advText = Txt(box.transform, "»", 36, Gold2, TextAnchor.LowerRight, "Avanzar");
            Anchor(advText.gameObject, 0.9f, 0.04f, 0.985f, 0.3f);
            box.SetActive(false);
        }
        GameObject portraitFrame;

        void BuildChoices()
        {
            RectTransform col = Column(root, 0.22f, 0.33f, 0.78f, 0.62f, 14, TextAnchor.LowerCenter);
            choicesPanel = col.gameObject;
        }

        void BuildHud()
        {
            hud = NewUI("HUD", root);
            RectTransform r = Anchor(hud, 0, 1, 1, 1); r.pivot = new Vector2(.5f, 1); r.sizeDelta = new Vector2(0, 64); r.anchoredPosition = Vector2.zero;
            Image bg = hud.AddComponent<Image>(); bg.color = C(0, 0, 0, .55f); bg.raycastTarget = false;
            chapText = Txt(hud.transform, "", 30, Gold2, TextAnchor.MiddleLeft, "Capitulo");
            Anchor(chapText.gameObject, 0.015f, 0, 0.5f, 1);
            clockText = Txt(hud.transform, "00:00", 28, Acc0, TextAnchor.MiddleRight, "Reloj");
            Anchor(clockText.gameObject, 0.40f, 0, 0.60f, 1);
            string[] labels = { "Historial", "Guardar", "Cargar", "Menú" };
            UnityAction[] acts = { LogOpen, () => SlotsOpen("save"), () => SlotsOpen("load"), Pause };
            for (int i = 0; i < 4; i++)
            {
                Button b = Btn(hud.transform, labels[i], 26, acts[i], 48);
                Destroy(b.GetComponent<LayoutElement>());
                RectTransform br = b.GetComponent<RectTransform>();
                br.anchorMin = br.anchorMax = new Vector2(0.60f + i * 0.09f, 0.5f);
                br.pivot = new Vector2(0, .5f); br.sizeDelta = new Vector2(176, 46); br.anchoredPosition = Vector2.zero;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            hud.SetActive(false);
        }

        void BuildTitle()
        {
            titleRoot = Overlay("title", Color.black);
            Raw(titleRoot.transform, "Fondo", Tex("Art/UI/titulo")); Stretch(titleRoot.transform.Find("Fondo").gameObject);
            RectTransform col = Column(titleRoot.transform, 0.35f, 0.05f, 0.65f, 0.37f, 4, TextAnchor.UpperCenter);
            titleBtns = new Button[6];
            titleBtns[0] = TextBtn(col, "Nueva partida", 38, () => Open("name"));
            contBtn = titleBtns[1] = TextBtn(col, "Continuar", 38, Continue);
            loadBtn = titleBtns[2] = TextBtn(col, "Cargar partida", 38, () => SlotsOpen("load"));
            titleBtns[3] = TextBtn(col, "Opciones", 38, () => Open("opt"));
            titleBtns[4] = TextBtn(col, "Créditos", 38, () => Open("cred"));
            titleBtns[5] = TextBtn(col, "Salir", 38, () => Open("exit"));
            savedText = Txt(titleRoot.transform, "", 24, new Color(Acc0.r, Acc0.g, Acc0.b, .7f), TextAnchor.LowerLeft, "Guardada");
            Anchor(savedText.gameObject, 0.02f, 0.015f, 0.5f, 0.06f);
        }

        void BuildPause()
        {
            pauseRoot = Overlay("pause", C(.012f, .016f, .024f, .82f));
            GameObject pz = NewUI("Panel", pauseRoot.transform);
            RectTransform pr = pz.GetComponent<RectTransform>();
            float ph = H * 0.96f, pw = ph * 1031f / 1526f;
            pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(.5f, .5f); pr.sizeDelta = new Vector2(pw, ph);
            Raw(pz.transform, "Arte", Tex("Art/UI/menu_pausa")); Stretch(pz.transform.Find("Arte").gameObject);
            // 7 botones: alto 5.1 % y separación 1.45 % del panel (como en el HTML)
            RectTransform col = Column(pz.transform, 0.126f, 0.312f, 0.582f, 0.756f, ph * 0.0145f, TextAnchor.UpperCenter);
            string[] n = { "Reanudar", "Guardar", "Recargar", "Historial", "Perfiles", "Ajustes", "Menú principal" };
            UnityAction[] a = { Resume, () => SlotsOpen("save"), () => SlotsOpen("load"), LogOpen, () => Open("prof"), () => Open("opt"), ToTitle };
            pauseBtns = new Button[7];
            for (int i = 0; i < 7; i++) pauseBtns[i] = PlateBtn(col, n[i], a[i], ph * 0.051f);
        }

        void BuildNameScreen()
        {
            GameObject o = Overlay("name", C(.02f, .03f, .04f, .94f));
            RectTransform col = Column(o.transform, 0.3f, 0.25f, 0.7f, 0.75f, 22);
            Heading(col, "Introduce tu nombre");
            Small(col, "Así te llamarán durante la investigación, inspector.");
            GameObject ig = NewUI("InputName", col);
            Image bg = ig.AddComponent<Image>(); bg.color = C(.08f, .10f, .14f);
            nameInput = ig.AddComponent<InputField>(); nameInput.targetGraphic = bg;
            Text txt = Txt(ig.transform, "", 34, Acc0, TextAnchor.MiddleLeft, "Text");
            RectTransform tr = Stretch(txt.gameObject); tr.offsetMin = new Vector2(18, 4); tr.offsetMax = new Vector2(-18, -4);
            txt.raycastTarget = true; txt.supportRichText = false;
            Text ph = Txt(ig.transform, "Inspector…", 34, new Color(Acc0.r, Acc0.g, Acc0.b, .4f), TextAnchor.MiddleLeft, "Placeholder");
            RectTransform pr = Stretch(ph.gameObject); pr.offsetMin = new Vector2(18, 4); pr.offsetMax = new Vector2(-18, -4);
            ph.fontStyle = FontStyle.Italic;
            nameInput.textComponent = txt; nameInput.placeholder = ph; nameInput.characterLimit = 16;
            nameInput.onEndEdit.AddListener(s => { if (IsOn("name") && Kb.Submit()) StartNew(); });
            LE(ig, 70);
            Btn(col, "Comenzar", 34, StartNew, 66);
            Btn(col, "Volver", 30, ToTitle, 60);
        }

        void BuildSlots()
        {
            GameObject o = Overlay("slots", C(.02f, .03f, .04f, .94f));
            RectTransform col = Column(o.transform, 0.2f, 0.12f, 0.8f, 0.88f, 18);
            slotTitle = Heading(col, "Guardar partida");
            GameObject sb = NewUI("Slots", col);
            slotBox = sb.GetComponent<RectTransform>();
            VerticalLayoutGroup v = sb.AddComponent<VerticalLayoutGroup>();
            v.spacing = 16; v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            LE(sb, 3 * 130 + 2 * 16);
            Btn(col, "Volver", 30, Back, 60);
        }

        void BuildSimpleScreens()
        {
            // Salir
            GameObject ex = Overlay("exit", C(.02f, .03f, .04f, .94f));
            RectTransform c1 = Column(ex.transform, 0.3f, 0.3f, 0.7f, 0.7f, 20);
            Heading(c1, "¿Salir del juego?"); Small(c1, "Tu progreso guardado se conserva.");
            Btn(c1, "Sí, salir", 34, QuitYes, 66); Btn(c1, "Cancelar", 30, Back, 60);

            // Despedida
            GameObject by = Overlay("bye", C(.02f, .03f, .04f, .98f));
            RectTransform c2 = Column(by.transform, 0.3f, 0.3f, 0.7f, 0.7f, 20);
            Heading(c2, "Gracias por jugar"); Small(c2, "Ya puedes cerrar esta ventana.");
            Btn(c2, "Volver al inicio", 30, ToTitle, 60);

            // Historial
            GameObject lg = Overlay("log", C(.02f, .03f, .04f, .94f));
            RectTransform c3 = Column(lg.transform, 0.1f, 0.06f, 0.9f, 0.94f, 16);
            Heading(c3, "Historial", 70);
            GameObject sv = NewUI("Scroll", c3);
            Image svBg = sv.AddComponent<Image>(); svBg.color = C(0, 0, 0, .35f);
            logScroll = sv.AddComponent<ScrollRect>();
            LE(sv, 760);
            GameObject vp = NewUI("Viewport", sv.transform); Stretch(vp); vp.AddComponent<RectMask2D>();
            GameObject content = NewUI("Content", vp.transform);
            RectTransform cr = content.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0, 1); cr.anchorMax = new Vector2(1, 1); cr.pivot = new Vector2(.5f, 1); cr.offsetMin = new Vector2(24, 0); cr.offsetMax = new Vector2(-24, 0);
            logText = content.AddComponent<Text>();
            logText.font = font; logText.fontSize = 28; logText.color = Acc0; logText.alignment = TextAnchor.UpperLeft; logText.supportRichText = true; logText.raycastTarget = false;
            ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>(); csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            logScroll.viewport = vp.GetComponent<RectTransform>(); logScroll.content = cr; logScroll.horizontal = false; logScroll.scrollSensitivity = 40;
            Btn(c3, "Cerrar", 30, Back, 60);

            // Opciones
            GameObject op = Overlay("opt", C(.02f, .03f, .04f, .94f));
            RectTransform c4 = Column(op.transform, 0.3f, 0.2f, 0.7f, 0.8f, 22);
            Heading(c4, "Opciones");
            Small(c4, "Brillo");
            Slider sl = MakeSlider(c4, 50, 130, 100);
            sl.onValueChanged.AddListener(v => { brightness.color = v < 100f ? new Color(0, 0, 0, (100f - v) / 100f) : new Color(1, 1, 1, (v - 100f) / 100f * 0.25f); });
            Small(c4, "Color del texto");
            GameObject sw = NewUI("Colores", c4);
            HorizontalLayoutGroup hl = sw.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 24; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = false; hl.childControlHeight = false; LE(sw, 64);
            Color[] cols = { C(.91f, .85f, .75f), C(.62f, .82f, .91f), C(.95f, .70f, .42f), C(.79f, .90f, .69f) };
            foreach (Color cl in cols)
            {
                Color cc = cl;
                GameObject s = NewUI("Color", sw.transform);
                s.GetComponent<RectTransform>().sizeDelta = new Vector2(58, 58);
                Image si = s.AddComponent<Image>(); si.color = cc;
                Button sb = s.AddComponent<Button>(); sb.targetGraphic = si;
                sb.onClick.AddListener(() => { textColor = cc; bodyText.color = cc; });
            }
            Small(c4, "Volumen: pendiente, aún no hay audio.", 40, 24);
            Btn(c4, "Cerrar", 30, Back, 60);

            // Perfiles
            GameObject pf = Overlay("prof", C(.02f, .03f, .04f, .95f));
            RectTransform c5 = Column(pf.transform, 0.04f, 0.04f, 0.96f, 0.96f, 14);
            Heading(c5, "Perfiles", 64);
            GameObject cards = NewUI("Cards", c5);
            HorizontalLayoutGroup h5 = cards.AddComponent<HorizontalLayoutGroup>(); h5.spacing = 36; h5.childAlignment = TextAnchor.UpperCenter;
            h5.childControlWidth = true; h5.childControlHeight = true; h5.childForceExpandWidth = false; h5.childForceExpandHeight = true;
            LE(cards, 640);
            cardD = Card(cards.transform, "Carlton Douglas", "Hijo del fallecido. Te acompaña durante toda la historia… pero nada es lo que parece.", "Art/Sprites/douglas", out Text _, out Text _, false);
            cardA = Card(cards.transform, "Alina", "Amante del senderismo y prima del inspector. Su ayuda es clave para revelar la verdad.", "Art/Sprites/alina", out Text _, out Text _, false);
            cardX = Card(cards.transform, "El Detective", "", "Art/Sprites/detective_sombra", out cardXName, out cardXDesc, true);
            GameObject th = NewUI("Miniaturas", c5);
            HorizontalLayoutGroup h6 = th.AddComponent<HorizontalLayoutGroup>(); h6.spacing = 14; h6.childAlignment = TextAnchor.MiddleCenter;
            h6.childControlWidth = false; h6.childControlHeight = false; LE(th, 130);
            foreach (string[] b in BgNames)
            {
                GameObject t = NewUI("Thumb", th.transform);
                t.GetComponent<RectTransform>().sizeDelta = new Vector2(210, 118);
                RawImage ri = t.AddComponent<RawImage>(); ri.texture = Tex("Art/Backgrounds/" + BgFile[b[0]]); ri.raycastTarget = false;
                Text lb = Txt(t.transform, b[1], 20, Color.white, TextAnchor.LowerLeft);
                Stretch(lb.gameObject).offsetMin = new Vector2(6, 4);
                lb.gameObject.AddComponent<Shadow>();
            }
            Btn(c5, "Cerrar", 30, Back, 56);

            // Créditos
            GameObject cr2 = Overlay("cred", C(.02f, .03f, .04f, .94f));
            RectTransform c6 = Column(cr2.transform, 0.3f, 0.3f, 0.7f, 0.7f, 20);
            Heading(c6, "Créditos");
            Text p = Txt(c6, "Espejo Roto — primera versión jugable.\nEquipo de desarrollo: por completar.", 30, Acc0); LE(p.gameObject, 110);
            Btn(c6, "Cerrar", 30, Back, 60);
        }

        RawImage Card(Transform parent, string title, string desc, string spritePath, out Text nameOut, out Text descOut, bool dark)
        {
            GameObject c = NewUI("Card", parent);
            Image bg = c.AddComponent<Image>(); bg.color = C(.08f, .10f, .13f, .95f);
            LE(c, 640, 470);
            VerticalLayoutGroup v = c.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(18, 18, 18, 18); v.spacing = 10; v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false; v.childAlignment = TextAnchor.UpperCenter;
            GameObject pic = NewUI("Foto", c.transform);
            Image pbg = pic.AddComponent<Image>(); pbg.color = dark ? C(.16f, .18f, .20f) : C(.94f, .94f, .94f);
            LE(pic, 330);
            RawImage ri = Raw(pic.transform, "Img", Tex(spritePath));
            Stretch(ri.gameObject).offsetMin = new Vector2(6, 6);
            AspectRatioFitter af = ri.gameObject.AddComponent<AspectRatioFitter>();
            Texture2D t = Tex(spritePath);
            af.aspectMode = AspectRatioFitter.AspectMode.FitInParent; af.aspectRatio = t != null ? (float)t.width / t.height : .5f;
            nameOut = Txt(c.transform, title, 34, Acc0); nameOut.fontStyle = FontStyle.Bold; LE(nameOut.gameObject, 46);
            descOut = Txt(c.transform, desc, 24, new Color(Acc0.r, Acc0.g, Acc0.b, .9f), TextAnchor.UpperCenter); LE(descOut.gameObject, 130);
            return ri;
        }

        Slider MakeSlider(Transform parent, float min, float max, float value)
        {
            GameObject go = NewUI("Slider", parent);
            LE(go, 40);
            Image bg = Img(go.transform, "Fondo", C(.2f, .24f, .30f), true); Anchor(bg.gameObject, 0, .35f, 1, .65f);
            GameObject area = NewUI("HandleArea", go.transform); RectTransform ar = Stretch(area); ar.offsetMin = new Vector2(14, 0); ar.offsetMax = new Vector2(-14, 0);
            Image handle = Img(area.transform, "Handle", Gold2, true);
            RectTransform hr = handle.rectTransform; hr.anchorMin = new Vector2(0, 0); hr.anchorMax = new Vector2(0, 1); hr.sizeDelta = new Vector2(28, 0);
            Slider s = go.AddComponent<Slider>();
            s.targetGraphic = handle; s.handleRect = hr; s.direction = Slider.Direction.LeftToRight;
            s.minValue = min; s.maxValue = max; s.wholeNumbers = true; s.value = value;
            return s;
        }

        void BuildEnd()
        {
            GameObject e = Overlay("end", C(.01f, .015f, .02f, .97f));
            // revelado del detective
            GameObject rv = NewUI("Reveal", e.transform);
            RectTransform rr = rv.GetComponent<RectTransform>();
            float rh = H * 0.94f, rw = rh * 500f / 986f;
            rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(1, 0); rr.anchoredPosition = new Vector2(-W * 0.07f, 0); rr.sizeDelta = new Vector2(rw, rh);
            revA = Raw(rv.transform, "Sombra", Tex("Art/Sprites/detective_sombra")); Stretch(revA.gameObject);
            revB = Raw(rv.transform, "Revelado", Tex("Art/Sprites/detective_revelado")); Stretch(revB.gameObject);
            revB.color = new Color(1, 1, 1, 0);

            RectTransform col = Column(e.transform, 0.06f, 0.2f, 0.58f, 0.8f, 28);
            endTitle = Txt(col, "", 86, Gold2); LE(endTitle.gameObject, 130);
            endText = Txt(col, "", 40, Acc0); LE(endText.gameObject, 140);
            endCap = Txt(col, "", 30, new Color(Acc0.r, Acc0.g, Acc0.b, .85f)); LE(endCap.gameObject, 110);
            capGroup = endCap.gameObject.AddComponent<CanvasGroup>(); capGroup.alpha = 0;
            Btn(col, "Volver al inicio", 32, ToTitle, 66);
        }

        // ============================================================ aspecto: fondos, tono, sprites
        Color ToneColor(string t)
        {
            if (t == "warm") return C(245f / 255f, 148f / 255f, 67f / 255f, .14f);
            if (t == "cold") return C(40f / 255f, 80f / 255f, 115f / 255f, .38f);
            return Color.clear;
        }

        void SetBg(string key, bool instant = false)
        {
            if (key == curBg && !instant) return;
            curBg = key;
            string file; if (!BgFile.TryGetValue(key, out file)) return;
            Texture2D t = Tex("Art/Backgrounds/" + file);
            bgFlip = !bgFlip;
            RawImage on = bgFlip ? bgBImg : bgAImg;
            on.texture = t;
            if (instant) { bgA.alpha = bgFlip ? 0 : 1; bgB.alpha = bgFlip ? 1 : 0; }
        }

        void SetSprites(string l)
        {
            l = l ?? "";
            sprD_t = l.Contains("D") ? 1f : 0f; sprA_t = l.Contains("A") ? 1f : 0f; sprX_t = l.Contains("X") ? 1f : 0f;
        }

        void Look()
        {
            SetBg(S.bg);
            tintTarget = ToneColor(S.tone);
            SetSprites(S.spr);
        }

        // ============================================================ flujo de la historia
        SaveData Fresh() { SaveData s = new SaveData(); s.valid = true; s.node = story.Start; return s; }

        string Tx(string s) { return string.IsNullOrEmpty(s) ? "" : s.Replace("{n}", S.name); }
        static string MmSs(int t) { return (t / 60).ToString("00") + ":" + (t % 60).ToString("00"); }

        void Show(string id)
        {
            Node n;
            if (!story.Nodes.TryGetValue(id, out n)) { Debug.LogError("Nodo inexistente: " + id); return; }
            S.node = id; cur = n;
            if (!string.IsNullOrEmpty(n.bg)) S.bg = n.bg;
            if (!string.IsNullOrEmpty(n.tone)) S.tone = n.tone;
            if (n.hasSpr) S.spr = n.spr ?? "";
            if (!string.IsNullOrEmpty(n.chapter)) S.chap = n.chapter;
            Look();
            chapText.text = S.chap ?? "";
            ClearChoices();

            string who = Tx(n.who);
            Texture2D pk = null;
            if (n.portrait == "D") pk = Tex("Art/Portraits/douglas_" + (n.emotion == 1 ? 1 : 0));
            else if (n.portrait == "A") pk = Tex("Art/Portraits/alina_" + (n.emotion == 1 ? 1 : 0));
            nameText.gameObject.SetActive(who != "");
            nameText.text = who;
            portraitFrame.SetActive(pk != null);
            if (pk != null) portrait.texture = pk;
            bodyRT.offsetMin = new Vector2(pk != null ? 210 : 0, bodyRT.offsetMin.y);
            nameRT.offsetMin = new Vector2(pk != null ? 210 : 0, nameRT.offsetMin.y);
            bool isDoc = !string.IsNullOrEmpty(n.doc);
            box.SetActive(!isDoc);
            docPanel.SetActive(isDoc);
            if (isDoc) docText.text = n.doc;

            full = Tx(n.text);
            S.log.Add(new LogEntry { w = isDoc ? "Documento" : who, t = isDoc ? n.doc.Replace("\n", " ") : full });
            if (S.log.Count > 200) S.log.RemoveAt(0);
            if (isDoc) { if (typeCo != null) StopCoroutine(typeCo); typing = false; full = ""; bodyText.text = ""; advText.gameObject.SetActive(false); return; }
            bodyText.color = textColor;
            Type();
        }

        void Type()
        {
            if (typeCo != null) StopCoroutine(typeCo);
            typeCo = StartCoroutine(TypeRoutine());
        }

        IEnumerator TypeRoutine()
        {
            typing = true; advText.gameObject.SetActive(false); bodyText.text = "";
            int i = 0;
            while (i < full.Length)
            {
                i = Mathf.Min(full.Length, i + 2);
                bodyText.text = full.Substring(0, i);
                yield return new WaitForSecondsRealtime(0.022f);
            }
            Done();
        }

        void Done()
        {
            if (typeCo != null) { StopCoroutine(typeCo); typeCo = null; }
            typing = false; bodyText.text = full;
            Node n = cur;
            bool skip = !string.IsNullOrEmpty(n.ifFlag) && S.flags.Contains(n.ifFlag);
            if (!skip && n.choices != null && n.choices.Count > 0)
            {
                foreach (Choice o in n.choices)
                {
                    Choice oo = o;
                    Btn(choicesPanel.transform, oo.text, 32, () => Pick(oo), 72);
                }
            }
            else advText.gameObject.SetActive(true);
        }

        void Pick(Choice o)
        {
            if (!string.IsNullOrEmpty(o.flag) && !S.flags.Contains(o.flag)) S.flags.Add(o.flag);
            S.log.Add(new LogEntry { w = "Inspector " + S.name, t = o.text });
            Show(o.go);
        }

        void ClearChoices()
        {
            for (int i = choicesPanel.transform.childCount - 1; i >= 0; i--) Destroy(choicesPanel.transform.GetChild(i).gameObject);
        }

        void Adv()
        {
            if (!play || cur == null) return;
            if (typing) { Done(); return; }
            if (choicesPanel.transform.childCount > 0) return;
            if (cur.isEnd) { ShowEnd(cur); return; }
            if (!string.IsNullOrEmpty(cur.ifFlag) && S.flags.Contains(cur.ifFlag)) { Show(cur.ifGo); return; }
            if (!string.IsNullOrEmpty(cur.next)) Show(cur.next);
        }

        void ShowEnd(Node n)
        {
            play = false;
            endTitle.text = n.endTitle; endText.text = n.endText;
            bool bad = n.endTitle.ToLower().Contains("malo");
            endCap.text = bad ? "El rostro tras la sombra: el inspector que no pudo contarla."
                              : "El rostro tras la sombra: el inspector que descubrió la verdad.";
            seenReveal = true;
            try { PlayerPrefs.SetInt(KeyReveal, 1); PlayerPrefs.Save(); } catch (Exception) { }
            PaintDetective();
            revA.color = Color.white; revB.color = new Color(1, 1, 1, 0); capGroup.alpha = 0;
            ShowOnly("end");
            StartCoroutine(RevealRoutine());
        }

        IEnumerator RevealRoutine()
        {
            yield return new WaitForSecondsRealtime(0.9f);
            float t = 0;
            while (t < 2.6f)
            {
                t += Time.unscaledDeltaTime; float k = Mathf.Clamp01(t / 2.6f);
                revB.color = new Color(1, 1, 1, k); revA.color = new Color(1, 1, 1, 1 - k);
                capGroup.alpha = Mathf.Clamp01((t - 1.6f) / 1.8f) * .85f;
                yield return null;
            }
            revB.color = Color.white; revA.color = new Color(1, 1, 1, 0);
        }

        void PaintDetective()
        {
            cardX.texture = Tex(seenReveal ? "Art/Sprites/detective_revelado" : "Art/Sprites/detective_sombra");
            cardXName.text = seenReveal ? "El Inspector" : "El Detective";
            cardXDesc.text = seenReveal ? "El inspector que guió la investigación. Ahora ya conoces su rostro."
                                        : "El inspector que guía la investigación: el personaje que controla el jugador.";
        }

        void Enter()
        {
            openRet = null; play = true; clockAcc = 0; lastEnterFrame = Time.frameCount;
            hud.SetActive(true); HideAll();
            clockText.text = MmSs(S.t);
            Look();
            Show(S.node);
        }

        // ============================================================ pantallas y menús
        bool IsOn(string id) { GameObject g; return ov.TryGetValue(id, out g) && g.activeSelf; }
        void HideAll() { foreach (GameObject g in ov.Values) g.SetActive(false); }
        void ShowOnly(string id) { HideAll(); ov[id].SetActive(true); }

        void Open(string id)
        {
            if (openRet == null)
            {
                openRet = IsOn("title") ? "title" : IsOn("pause") ? "pause" : "game";
                if (openRet == "game") play = false;
            }
            ShowOnly(id);
            if (id == "name") { nameInput.text = ""; nameInput.ActivateInputField(); }
            if (id == "prof") PaintDetective();
        }

        void Back()
        {
            string r = openRet; openRet = null; HideAll();
            if (r == "title" || !hud.activeSelf) { ShowOnly("title"); Refresh(); FocusFirst(titleBtns); }
            else if (r == "pause") { ShowOnly("pause"); FocusFirst(pauseBtns); }
            else play = true;
        }

        void Esc()
        {
            if (IsOn("name") || IsOn("slots") || IsOn("exit") || IsOn("bye") || IsOn("log") || IsOn("opt") || IsOn("prof") || IsOn("cred")) { Back(); return; }
            if (IsOn("pause")) { Resume(); return; }
            if (IsOn("title") || IsOn("end")) return;
            if (hud.activeSelf && play) Pause();
        }

        void Pause()
        {
            play = false; openRet = null; ShowOnly("pause"); FocusFirst(pauseBtns);
        }

        void Resume() { HideAll(); play = true; }

        void ToTitle()
        {
            openRet = null; play = false; HideAll();
            hud.SetActive(false); box.SetActive(false); docPanel.SetActive(false); ClearChoices();
            if (typeCo != null) { StopCoroutine(typeCo); typeCo = null; }
            typing = false; S = Fresh(); curBg = ""; SetBg("cabana", true);
            sprD.alpha = sprA.alpha = sprX.alpha = 0; sprD_t = sprA_t = sprX_t = 0;
            tint.color = tintTarget = ToneColor("cold");
            ShowOnly("title"); Refresh(); FocusFirst(titleBtns);
        }

        void StartNew()
        {
            S = Fresh();
            string nm = nameInput.text.Trim();
            S.name = nm.Length > 0 ? nm : "Inspector";
            Enter();
        }

        void Continue()
        {
            int i = Latest(); if (i < 0) return;
            S = ReadSlots()[i].Clone(); Enter();
        }

        void QuitYes()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            StartCoroutine(ByeLater());
        }
        IEnumerator ByeLater() { yield return new WaitForSecondsRealtime(0.15f); Open("bye"); }

        void FocusFirst(Button[] list)
        {
            EventSystem es = EventSystem.current; if (es == null || list == null) return;
            foreach (Button b in list) if (b != null && b.interactable && b.gameObject.activeInHierarchy) { es.SetSelectedGameObject(b.gameObject); return; }
        }

        void Refresh()
        {
            SaveData[] a = ReadSlots(); int i = Latest();
            bool any = i >= 0;
            contBtn.interactable = any; loadBtn.interactable = any;
            savedText.text = any ? "Partida guardada · " + (string.IsNullOrEmpty(a[i].chap) ? "Capítulo 1" : a[i].chap) : "";
            PaintDetective();
        }

        // ============================================================ historial
        void LogOpen()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int from = Mathf.Max(0, S.log.Count - 40);
            for (int i = from; i < S.log.Count; i++)
            {
                LogEntry l = S.log[i];
                if (!string.IsNullOrEmpty(l.w)) sb.Append("<color=#f59443>").Append(l.w).Append(":</color> ");
                sb.Append(l.t).Append("\n\n");
            }
            logText.text = sb.ToString();
            Open("log");
            StartCoroutine(ScrollBottom());
        }
        IEnumerator ScrollBottom() { yield return null; Canvas.ForceUpdateCanvases(); yield return null; logScroll.verticalNormalizedPosition = 0f; }

        // ============================================================ guardado
        SaveData[] ReadSlots()
        {
            SaveData[] a = null;
            try
            {
                string j = PlayerPrefs.GetString(KeySlots, "");
                if (!string.IsNullOrEmpty(j)) { SlotFile f = JsonUtility.FromJson<SlotFile>(j); if (f != null) a = f.slots; }
            }
            catch (Exception) { }
            if (a == null || a.Length != SlotCount)
            {
                SaveData[] b = new SaveData[SlotCount];
                for (int i = 0; i < SlotCount; i++) b[i] = (a != null && i < a.Length && a[i] != null) ? a[i] : new SaveData();
                a = b;
            }
            for (int i = 0; i < SlotCount; i++) if (a[i] == null) a[i] = new SaveData();
            return a;
        }

        bool WriteSlots(SaveData[] a)
        {
            try { SlotFile f = new SlotFile(); f.slots = a; PlayerPrefs.SetString(KeySlots, JsonUtility.ToJson(f)); PlayerPrefs.Save(); return true; }
            catch (Exception) { return false; }
        }

        int Latest()
        {
            SaveData[] a = ReadSlots(); int b = -1;
            for (int i = 0; i < a.Length; i++) if (a[i].valid && (b < 0 || a[i].ts > a[b].ts)) b = i;
            return b;
        }

        void SlotsOpen(string mode)
        {
            slotMode = mode;
            slotTitle.text = mode == "save" ? "Guardar partida" : "Cargar partida";
            SlotsRender();
            Open("slots");
        }

        void SlotsRender()
        {
            for (int i = slotBox.childCount - 1; i >= 0; i--) Destroy(slotBox.GetChild(i).gameObject);
            SaveData[] a = ReadSlots();
            for (int i = 0; i < a.Length; i++)
            {
                int idx = i; SaveData s = a[i];
                string label;
                if (!s.valid) label = "Ranura " + (i + 1) + "\n<size=24>— Vacía —</size>";
                else
                {
                    string d = s.ts > 1 ? DateTimeOffset.FromUnixTimeMilliseconds(s.ts).LocalDateTime.ToString("dd/MM/yy HH:mm") : "";
                    label = "RANURA " + (i + 1) + "   <size=22>" + d + "</size>\n<size=26>" + (string.IsNullOrEmpty(s.chap) ? "Capítulo 1" : s.chap) + " · " + s.name + " · " + MmSs(s.t) + "</size>";
                }
                Button b = Btn(slotBox, label, 32, () => SlotGo(idx), 130);
                if (slotMode == "load" && !s.valid) b.interactable = false;
            }
        }

        void SlotGo(int i)
        {
            if (slotMode == "save")
            {
                SaveData[] a = ReadSlots();
                SaveData c = S.Clone(); c.ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); c.valid = true;
                a[i] = c;
                Flash(WriteSlots(a) ? "Partida guardada · Ranura " + (i + 1) : "No se pudo guardar");
                SlotsRender(); Refresh();
            }
            else
            {
                SaveData s = ReadSlots()[i]; if (!s.valid) return;
                S = s.Clone(); Enter();
            }
        }

        void Flash(string m)
        {
            GameObject go = NewUI("Aviso", root);
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(.5f, 1); r.pivot = new Vector2(.5f, 1); r.anchoredPosition = new Vector2(0, -110); r.sizeDelta = new Vector2(760, 70);
            Image bg = go.AddComponent<Image>(); bg.color = C(.04f, .06f, .08f, .95f); bg.raycastTarget = false;
            Text t = Txt(go.transform, m, 30, Acc0); Stretch(t.gameObject);
            Destroy(go, 1.7f);
        }
    }

    // ---------------------------------------------------------------- entrada (Input clásico o Input System)
    static class Kb
    {
        public static bool Esc()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var k = UnityEngine.InputSystem.Keyboard.current; return k != null && k.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
        public static bool Advance()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var k = UnityEngine.InputSystem.Keyboard.current;
            return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
        }
        public static bool Submit()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var k = UnityEngine.InputSystem.Keyboard.current; return k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
        }
    }

    // ---------------------------------------------------------------- arranque automático
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
#if UNITY_2023_1_OR_NEWER
            bool exists = UnityEngine.Object.FindFirstObjectByType<EspejoRotoGame>() != null;
            bool cam = UnityEngine.Object.FindFirstObjectByType<Camera>() != null;
#else
            bool exists = UnityEngine.Object.FindObjectOfType<EspejoRotoGame>() != null;
            bool cam = UnityEngine.Object.FindObjectOfType<Camera>() != null;
#endif
            if (!exists) new GameObject("EspejoRoto").AddComponent<EspejoRotoGame>();
            if (!cam)
            {
                GameObject c = new GameObject("Main Camera"); c.tag = "MainCamera";
                Camera cm = c.AddComponent<Camera>(); cm.clearFlags = CameraClearFlags.SolidColor; cm.backgroundColor = Color.black;
            }
        }
    }
}
