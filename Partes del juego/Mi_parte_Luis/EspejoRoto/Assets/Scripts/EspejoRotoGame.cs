using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ESPEJO ROTO - prototipo jugable del Capítulo 1.
// No necesitas armar escena: pulsa Play en cualquier escena (incluso vacía) y el juego construye su propia UI.
namespace Espejo
{
    public class Choice
    {
        public string t, go, flag;
        public Choice(string t, string go, string flag = null) { this.t = t; this.go = go; this.flag = flag; }
    }

    public class Node
    {
        public string id, chap, bg, tone, spr, who, text, next;
        public int e;                    // expresión del retrato (0 o 1)
        public bool end;
        public Choice[] choices;
        public Func<bool, Choice[]> fn;  // opciones que dependen de la ruta (bool = ya preguntó cómo se encuentra)
    }

    [Serializable]
    public class SaveData
    {
        public string node = "i1", name = "Inspector", bg = "cabana", tone = "cold", spr = "", chap = "";
        public bool how;
        public float time;
        public List<string> log = new List<string>();
    }

    public static class Story
    {
        const string D = "Carlton Douglas", I = "Inspector {n}";
        static readonly string[] Mono =
        {
            "El día de hoy estaba muy feliz porque vería a mi padre después de mucho tiempo. Hace algunos años me mudé para ser más independiente y, por mi trabajo, no había podido visitar a mi familia hasta hace unos días, cuando mi padre me llamó porque quería mostrarme cómo había remodelado nuestra cabaña.",
            "Me sentí muy conmovido, él sonaba tan entusiasmado que no pude negarme y pedí permiso en mi trabajo. Tomé las llaves de mi auto y manejé un rato hasta llegar. Grité desde afuera esperando que saliera, pero no fue así. Me acerqué despacio y encontré la puerta abierta.",
            "Al entrar vi a mi padre sentado. Le hablé y no respondió… cuando estuve frente a él me di cuenta de que sí era él, pero no se movía, ya no respiraba. Estaba… estaba… muerto. Discúlpeme, fue una impresión muy fuerte para mí… necesito salir a tomar aire para procesarlo."
        };

        public static Dictionary<string, Node> Build()
        {
            var m = new Dictionary<string, Node>();
            void Add(Node n) { m[n.id] = n; }

            Add(new Node { id = "i1", chap = "Capítulo 1 · El asesinato", bg = "cabana", tone = "cold", spr = "X", text = "Se reportó un asesinato a las afueras de la ciudad, cerca de las montañas, en una de las cabañas, aproximadamente a las 3 pm.", next = "i2" });
            Add(new Node { id = "i2", text = "El cuerpo pertenecía a un hombre de 59 años, muerto dentro de la cabaña, aparentemente sin heridas de arma blanca.", next = "i3" });
            Add(new Node { id = "i3", text = "Causa de muerte: según la muestra forense, un infarto al corazón. El cuerpo sin vida fue encontrado por su hijo, que iba a visitarlo para salir a hacer senderismo.", next = "i4" });
            Add(new Node { id = "i4", text = "Ahora debes ir a hablar con el hijo del difunto para averiguar cómo sucedieron los hechos.", choices = new[] { new Choice("Tocar al personaje: Carlton Douglas", "d1") } });

            Add(new Node { id = "d1", bg = "pueblo", tone = "warm", spr = "D", who = D, e = 0, text = "Inspector {n}, supongo que estoy aquí para hacer mi declaración de lo que vi.", next = "d2" });
            Add(new Node { id = "d2", who = D, e = 0, text = "Adelante, puedes preguntar lo que quieras, te diré todo lo que vi… yo también quiero que mi padre descanse tranquilo.", choices = new[] { new Choice("Preguntarle a Douglas qué es lo que vio", "m1"), new Choice("Preguntarle primero cómo se encuentra", "how", "how") } });
            Add(new Node { id = "how", who = D, e = 1, text = "Pues no puedo decir que bien, pero tampoco que mal. Estoy en estado de shock, no sé cómo decirlo; aún no proceso cómo es que mi padre murió. Apenas hablamos hace dos días y hoy… él… ya no está.", choices = new[] { new Choice("Lo lamento mucho, es una verdadera tragedia, pero debo preguntarte: ¿qué es lo que viste?", "m1") } });

            Add(new Node { id = "m1", tone = "cold", who = D, e = 1, text = Mono[0], next = "m2" });
            Add(new Node { id = "m2", who = D, e = 1, text = Mono[1], next = "m3" });
            Add(new Node
            {
                id = "m3", who = D, e = 1, text = Mono[2],
                fn = how => how
                    ? new[] { new Choice("Comprendo, pero dígame, ¿cómo era la relación con su padre?", "rel"), new Choice("Concluir las preguntas y dejarlo ir", "bye") }
                    : new[] { new Choice("Permitirle salir un momento", "bye"), new Choice("Seguir preguntando", "rel") }
            });

            Add(new Node { id = "rel", tone = "warm", who = D, e = 0, text = "Era buena, siempre fuimos muy unidos. Él me enseñó a ser buena persona y a ir siempre por el buen camino; amaba mucho a mi madre y no tenía ningún enemigo. Usualmente le caía bien hasta a las personas con las que hacía negocios.", choices = new[] { new Choice("¿Nada más? ¿Jamás hubo algún socio que se molestara?", "soc"), new Choice("Terminar las preguntas", "f2") } });
            Add(new Node { id = "soc", who = D, e = 1, text = "Jamás, no que yo lo sepa.", choices = new[] { new Choice("Dejarlo ir", "f1") } });
            Add(new Node { id = "f1", who = I, text = "Puedes irte, lamento tu pérdida.", next = "bye" });
            Add(new Node { id = "f2", who = I, text = "Puedes irte, gracias.", next = "bye" });
            Add(new Node { id = "bye", tone = "warm", who = D, e = 0, text = "Gracias, inspector. Nos vemos; espero que mi declaración le sirva.", next = "c1" });

            Add(new Node { id = "c1", bg = "sala", tone = "cold", spr = "", text = "Cuando Douglas se fue, sentiste un poco de pena por él y supiste que debías encontrar la verdad. Después de leer el archivo de la muerte de su padre, algo no cuadraba: ¿alguien con una vida buena, que se llevaba bien con su familia, podría suicidarse…?", next = "c2" });
            Add(new Node { id = "c2", text = "Te quedas pensando y comienzas a armar tu espacio de investigación, con fotos y documentos de su familia, amigos y personas con las que trabajaba su padre…", end = true });
            return m;
        }
    }

    public class EspejoRotoGame : MonoBehaviour
    {
        const string SaveKey = "EspejoRoto.save";
        static readonly Color Acc = new Color(0.91f, 0.85f, 0.75f, 1f);
        static readonly Color Dark = new Color(0.07f, 0.08f, 0.1f, 0.88f);

        Dictionary<string, Node> story;
        Dictionary<string, Sprite> sp = new Dictionary<string, Sprite>();
        SaveData S = new SaveData();
        Node cur;
        Font font;

        Image bgImg, tintImg, brightImg, sprD, sprA, sprX, portrait;
        GameObject hud, box, choicesGO, arrow;
        GameObject pTitle, pName, pPause, pLog, pOpt, pProf, pCred, pEnd, openPanel;
        Text txtChap, txtClock, txtName, txtDlg, txtLog;
        Button bCont;
        InputField inName;
        string full = "";
        bool typing, inGame;
        float brightness = 1f, lastClock;
        Coroutine typer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (GameObject.Find("Espejo Roto") == null) new GameObject("Espejo Roto").AddComponent<EspejoRotoGame>();
        }

        // ---------- Arranque ----------
        void Awake()
        {
            story = Story.Build();
            font = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Courier", "Arial" }, 16);
            foreach (var n in new[] { "bg_cabana", "bg_sendero_tarde", "bg_sendero_noche", "bg_pueblo", "bg_sala", "bg_hospital", "char_douglas", "char_alina", "char_detective", "por_d1", "por_d2", "por_a1", "por_a2" })
                sp[n] = LoadSprite(n);

            if (Camera.main == null)
            {
                var c = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
                c.tag = "MainCamera"; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
            }
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                var t = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (t != null) es.AddComponent(t); else es.AddComponent<StandaloneInputModule>();
            }
            BuildUI();
            GoTitle();
        }

        Sprite LoadSprite(string n)
        {
            var s = Resources.Load<Sprite>("Espejo/" + n);
            if (s != null) return s;
            var t = Resources.Load<Texture2D>("Espejo/" + n);
            if (t == null) { Debug.LogWarning("Falta la imagen Resources/Espejo/" + n); return null; }
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        }

        // ---------- Helpers de UI ----------
        RectTransform R(string n, Transform p)
        {
            var g = new GameObject(n, typeof(RectTransform));
            g.transform.SetParent(p, false);
            return g.GetComponent<RectTransform>();
        }
        void Fill(RectTransform r, float x0 = 0, float y0 = 0, float x1 = 1, float y1 = 1)
        {
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
        Image Im(string n, Transform p, Color c, Sprite s = null, bool raycast = false)
        {
            var i = R(n, p).gameObject.AddComponent<Image>();
            i.sprite = s; i.color = c; i.raycastTarget = raycast;
            return i;
        }
        Text Tx(string n, Transform p, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft)
        {
            var t = R(n, p).gameObject.AddComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a;
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
        Button Bt(string label, Transform p, Vector2 pos, Vector2 size, UnityAction click, int fs = 26)
        {
            var r = R(label, p);
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = size; r.anchoredPosition = pos;
            var im = r.gameObject.AddComponent<Image>(); im.color = Color.white;
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = im;
            var cb = b.colors;
            cb.normalColor = Dark; cb.highlightedColor = new Color(0.33f, 0.27f, 0.2f, 0.95f);
            cb.pressedColor = new Color(0.5f, 0.4f, 0.28f, 1f); cb.disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
            b.colors = cb;
            b.onClick.AddListener(click);
            var t = Tx("t", r, label, fs, Acc, TextAnchor.MiddleCenter);
            Fill(t.rectTransform); t.rectTransform.offsetMin = new Vector2(12, 0); t.rectTransform.offsetMax = new Vector2(-12, 0);
            return b;
        }
        GameObject Panel(string n, Transform p, float alpha)
        {
            var im = Im(n, p, new Color(0.03f, 0.035f, 0.04f, alpha), null, true);
            Fill(im.rectTransform);
            im.gameObject.SetActive(false);
            return im.gameObject;
        }
        void Close() { HideAll(); openPanel = null; }

        // ---------- Construcción de la interfaz ----------
        void BuildUI()
        {
            var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var cv = cgo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay;
            var cs = cgo.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1366, 738); cs.matchWidthOrHeight = 0.5f;
            var root = cgo.transform;

            bgImg = Im("Fondo", root, Color.white, sp["bg_cabana"]); Fill(bgImg.rectTransform);
            tintImg = Im("Tinte", root, Color.clear); Fill(tintImg.rectTransform);
            sprD = Character(root, "char_douglas", 0.68f);
            sprA = Character(root, "char_alina", 0.30f);
            sprX = Character(root, "char_detective", 0.74f);

            // Capturador de clics para avanzar el diálogo
            var click = Im("Click", root, new Color(0, 0, 0, 0), null, true); Fill(click.rectTransform);
            click.gameObject.AddComponent<Button>().onClick.AddListener(Advance);

            // HUD
            hud = R("HUD", root).gameObject; Fill(hud.GetComponent<RectTransform>());
            var bar = Im("Barra", hud.transform, new Color(0, 0, 0, 0.55f)); Fill(bar.rectTransform, 0, 0.945f, 1, 1);
            txtChap = Tx("Cap", hud.transform, "", 20, Acc, TextAnchor.MiddleLeft); Fill(txtChap.rectTransform, 0.015f, 0.945f, 0.4f, 1);
            txtClock = Tx("Reloj", hud.transform, "00:00", 20, Acc, TextAnchor.MiddleRight); Fill(txtClock.rectTransform, 0.4f, 0.945f, 0.47f, 1);
            Bt("Menú", hud.transform, new Vector2(608, 349), new Vector2(120, 34), () => OpenPanel(pPause), 20);
            Bt("Cargar", hud.transform, new Vector2(482, 349), new Vector2(120, 34), LoadGame, 20);
            Bt("Guardar", hud.transform, new Vector2(356, 349), new Vector2(120, 34), SaveGame, 20);
            Bt("Historial", hud.transform, new Vector2(230, 349), new Vector2(120, 34), OpenLog, 20);

            // Caja de diálogo
            box = Im("Caja", root, new Color(0.07f, 0.08f, 0.1f, 0.82f)).gameObject; Fill(box.GetComponent<RectTransform>(), 0.05f, 0.035f, 0.95f, 0.285f);
            var nb = Im("NombreBg", box.transform, new Color(0.17f, 0.11f, 0.08f, 1));
            nb.rectTransform.anchorMin = new Vector2(0.03f, 1); nb.rectTransform.anchorMax = new Vector2(0.03f, 1);
            nb.rectTransform.pivot = new Vector2(0, 0.5f); nb.rectTransform.sizeDelta = new Vector2(330, 38); nb.rectTransform.anchoredPosition = Vector2.zero;
            txtName = Tx("Nombre", nb.transform, "", 26, Acc, TextAnchor.MiddleCenter); Fill(txtName.rectTransform);
            var pb = Im("RetratoBorde", box.transform, Acc);
            pb.rectTransform.anchorMin = pb.rectTransform.anchorMax = new Vector2(0, 0.5f); pb.rectTransform.pivot = new Vector2(0, 0.5f);
            pb.rectTransform.sizeDelta = new Vector2(150, 150); pb.rectTransform.anchoredPosition = new Vector2(20, 0);
            portrait = Im("Retrato", pb.transform, Color.white, sp["por_d1"]); Fill(portrait.rectTransform); portrait.rectTransform.offsetMin = new Vector2(4, 4); portrait.rectTransform.offsetMax = new Vector2(-4, -4);
            txtDlg = Tx("Texto", box.transform, "", 25, Acc); Fill(txtDlg.rectTransform, 0.02f, 0.06f, 0.98f, 0.9f);
            arrow = Tx("Flecha", box.transform, ">>", 22, Acc, TextAnchor.LowerRight).gameObject; Fill(arrow.GetComponent<RectTransform>(), 0.9f, 0.02f, 0.99f, 0.3f);

            // Opciones
            choicesGO = R("Opciones", root).gameObject;
            var cr = choicesGO.GetComponent<RectTransform>(); Fill(cr, 0.12f, 0.35f, 0.88f, 0.75f);
            var vl = choicesGO.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 16; vl.childAlignment = TextAnchor.MiddleCenter; vl.childControlWidth = vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;

            BuildPanels(root);

            brightImg = Im("Brillo", root, new Color(0, 0, 0, 0)); Fill(brightImg.rectTransform);
        }

        Image Character(Transform root, string key, float x)
        {
            var im = Im(key, root, Color.white, sp[key]);
            im.preserveAspect = true;
            var r = im.rectTransform; r.anchorMin = r.anchorMax = new Vector2(x, 0); r.pivot = new Vector2(0.5f, 0);
            float h = 880f, ratio = sp[key] != null ? sp[key].rect.width / sp[key].rect.height : 0.5f;
            r.sizeDelta = new Vector2(h * ratio, h); r.anchoredPosition = new Vector2(0, -190);
            im.gameObject.SetActive(false);
            return im;
        }

        void BuildPanels(Transform root)
        {
            // Título
            pTitle = Panel("Titulo", root, 0.55f);
            Label(pTitle, "ESPEJO ROTO", 96, 220);
            Bt("Nueva partida", pTitle.transform, new Vector2(0, 90), new Vector2(380, 54), () => OpenPanel(pName));
            bCont = Bt("Continuar", pTitle.transform, new Vector2(0, 25), new Vector2(380, 54), LoadGame);
            Bt("Perfiles", pTitle.transform, new Vector2(0, -40), new Vector2(380, 54), () => OpenPanel(pProf));
            Bt("Opciones", pTitle.transform, new Vector2(0, -105), new Vector2(380, 54), () => OpenPanel(pOpt));
            Bt("Créditos", pTitle.transform, new Vector2(0, -170), new Vector2(380, 54), () => OpenPanel(pCred));
            Bt("Salir", pTitle.transform, new Vector2(0, -235), new Vector2(380, 54), Quit);

            // Nombre
            pName = Panel("Nombre", root, 0.93f);
            Label(pName, "Introduce tu nombre", 40, 120);
            Label(pName, "Así te llamarán durante la investigación, inspector.", 20, 70);
            inName = MakeInput(pName.transform, new Vector2(0, -10), new Vector2(420, 60));
            Bt("Comenzar", pName.transform, new Vector2(0, -100), new Vector2(300, 54), StartNew);
            Bt("Volver", pName.transform, new Vector2(0, -170), new Vector2(300, 46), GoTitle, 22);

            // Pausa
            pPause = Panel("Pausa", root, 0.9f);
            Label(pPause, "Pausa", 48, 200);
            Bt("Reanudar", pPause.transform, new Vector2(0, 110), new Vector2(340, 52), Close);
            Bt("Historial", pPause.transform, new Vector2(0, 45), new Vector2(340, 52), OpenLog);
            Bt("Perfiles", pPause.transform, new Vector2(0, -20), new Vector2(340, 52), () => OpenPanel(pProf));
            Bt("Ajustes", pPause.transform, new Vector2(0, -85), new Vector2(340, 52), () => OpenPanel(pOpt));
            Bt("Volver al inicio", pPause.transform, new Vector2(0, -150), new Vector2(340, 52), GoTitle);

            // Historial
            pLog = Panel("Historial", root, 0.94f);
            Label(pLog, "Historial", 40, 320);
            txtLog = Tx("Log", pLog.transform, "", 20, Acc); Fill(txtLog.rectTransform, 0.08f, 0.14f, 0.92f, 0.86f);
            txtLog.verticalOverflow = VerticalWrapMode.Truncate;
            Bt("Cerrar", pLog.transform, new Vector2(0, -330), new Vector2(240, 44), () => CloseTo(pPause), 22);

            // Opciones
            pOpt = Panel("Opciones", root, 0.93f);
            Label(pOpt, "Opciones", 44, 160);
            var bl = Label(pOpt, "Brillo 100%", 30, 60);
            Bt("-", pOpt.transform, new Vector2(-170, 60), new Vector2(60, 50), () => { Bright(-0.1f, bl); });
            Bt("+", pOpt.transform, new Vector2(170, 60), new Vector2(60, 50), () => { Bright(0.1f, bl); });
            Label(pOpt, "Volumen: pendiente (aún no hay audio)", 20, -20);
            Bt("Cerrar", pOpt.transform, new Vector2(0, -120), new Vector2(240, 46), () => CloseTo(pPause), 22);

            // Perfiles
            pProf = Panel("Perfiles", root, 0.94f);
            Label(pProf, "Perfiles", 40, 330);
            Card(pProf.transform, -430, "por_d1", "Carlton Douglas", "Hijo del fallecido. Te acompaña durante toda la historia.", false);
            Card(pProf.transform, 0, "por_a1", "Alina", "Amante del senderismo. Una amistad inesperada que será clave en la investigación.", false);
            Card(pProf.transform, 430, "char_detective", "El Detective", "Solo aparece en los casos de mayor importancia.", true);
            string[] ks = { "bg_cabana", "bg_sendero_tarde", "bg_sendero_noche", "bg_pueblo", "bg_sala", "bg_hospital" };
            string[] ns = { "Cabaña", "Sendero tarde", "Sendero noche", "Pueblo", "Interrogatorio", "Hospital" };
            for (int i = 0; i < 6; i++)
            {
                var th = Im(ks[i], pProf.transform, Color.white, sp[ks[i]]);
                th.rectTransform.anchorMin = th.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                th.rectTransform.sizeDelta = new Vector2(160, 90); th.rectTransform.anchoredPosition = new Vector2(-425 + i * 170, -215);
                var l = Tx("n", th.transform, ns[i], 14, Acc, TextAnchor.LowerCenter); Fill(l.rectTransform);
            }
            Bt("Cerrar", pProf.transform, new Vector2(0, -320), new Vector2(240, 40), () => CloseTo(pPause), 22);

            // Créditos
            pCred = Panel("Creditos", root, 0.93f);
            Label(pCred, "Créditos", 44, 120);
            Label(pCred, "Espejo Roto - primera versión jugable\nEquipo de desarrollo: por completar", 26, 20);
            Bt("Cerrar", pCred.transform, new Vector2(0, -120), new Vector2(240, 46), () => CloseTo(pPause), 22);

            // Fin
            pEnd = Panel("Fin", root, 0.9f);
            Label(pEnd, "CONTINUARÁ…", 72, 100);
            Label(pEnd, "Fin del Capítulo 1: El asesinato", 28, 20);
            Bt("Volver al inicio", pEnd.transform, new Vector2(0, -90), new Vector2(340, 54), GoTitle);
        }

        Text Label(GameObject p, string s, int size, float y)
        {
            var t = Tx("L", p.transform, s, size, Acc, TextAnchor.MiddleCenter);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(1100, size * 2.2f); t.rectTransform.anchoredPosition = new Vector2(0, y);
            return t;
        }
        void Card(Transform p, float x, string img, string title, string desc, bool dark)
        {
            var bgc = Im("Card", p, new Color(0.08f, 0.09f, 0.11f, 1));
            bgc.rectTransform.anchorMin = bgc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bgc.rectTransform.sizeDelta = new Vector2(380, 320); bgc.rectTransform.anchoredPosition = new Vector2(x, 100);
            var pic = Im("Foto", bgc.transform, dark ? new Color(0.17f, 0.18f, 0.2f) : Color.white, null);
            pic.rectTransform.anchorMin = pic.rectTransform.anchorMax = new Vector2(0.5f, 1); pic.rectTransform.pivot = new Vector2(0.5f, 1);
            pic.rectTransform.sizeDelta = new Vector2(180, 190); pic.rectTransform.anchoredPosition = new Vector2(0, -10);
            var face = Im("Img", pic.transform, Color.white, sp[img]); face.preserveAspect = true; Fill(face.rectTransform);
            var t = Tx("t", bgc.transform, title, 26, Acc, TextAnchor.MiddleCenter); Fill(t.rectTransform, 0, 0.3f, 1, 0.38f);
            var d = Tx("d", bgc.transform, desc, 18, Acc, TextAnchor.UpperCenter); Fill(d.rectTransform, 0.05f, 0.02f, 0.95f, 0.3f);
        }
        InputField MakeInput(Transform p, Vector2 pos, Vector2 size)
        {
            var r = R("Input", p); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.sizeDelta = size; r.anchoredPosition = pos;
            var im = r.gameObject.AddComponent<Image>(); im.color = new Color(0.1f, 0.1f, 0.11f, 1);
            var inp = r.gameObject.AddComponent<InputField>(); inp.targetGraphic = im;
            var t = Tx("Texto", r, "", 30, Acc, TextAnchor.MiddleCenter); Fill(t.rectTransform); t.supportRichText = false;
            var ph = Tx("Placeholder", r, "Inspector…", 30, new Color(0.6f, 0.58f, 0.52f, 0.7f), TextAnchor.MiddleCenter); Fill(ph.rectTransform); ph.fontStyle = FontStyle.Italic;
            inp.textComponent = t; inp.placeholder = ph; inp.characterLimit = 16;
            return inp;
        }
        void Bright(float d, Text label)
        {
            brightness = Mathf.Clamp(brightness + d, 0.5f, 1f);
            brightImg.color = new Color(0, 0, 0, 1f - brightness);
            label.text = "Brillo " + Mathf.RoundToInt(brightness * 100) + "%";
        }

        // ---------- Paneles ----------
        void OpenPanel(GameObject p)
        {
            foreach (var x in new[] { pTitle, pName, pPause, pLog, pOpt, pProf, pCred, pEnd }) if (x != pTitle || p == pTitle) x.SetActive(x == p);
            if (p != pTitle && !inGame) pTitle.SetActive(true);
            openPanel = p;
            if (p == pName) { inName.text = ""; inName.ActivateInputField(); }
        }
        // Cierra un panel secundario y regresa a la pausa (si hay partida) o al título
        void CloseTo(GameObject pause)
        {
            if (inGame) { HideAll(); openPanel = null; }
            else OpenPanel(pTitle);
        }
        void HideAll() { foreach (var x in new[] { pTitle, pName, pPause, pLog, pOpt, pProf, pCred, pEnd }) x.SetActive(false); }

        void GoTitle()
        {
            inGame = false; typing = false;
            if (typer != null) StopCoroutine(typer);
            hud.SetActive(false); box.SetActive(false); choicesGO.SetActive(false);
            sprD.gameObject.SetActive(false); sprA.gameObject.SetActive(false); sprX.gameObject.SetActive(false);
            bgImg.sprite = sp["bg_cabana"]; tintImg.color = Tint("cold");
            bCont.interactable = PlayerPrefs.HasKey(SaveKey);
            OpenPanel(pTitle);
        }
        void OpenLog()
        {
            var lines = S.log.Count > 14 ? S.log.GetRange(S.log.Count - 14, 14) : S.log;
            txtLog.text = string.Join("\n\n", lines.ToArray());
            OpenPanel(pLog);
        }
        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Partida ----------
        void StartNew()
        {
            S = new SaveData();
            S.name = string.IsNullOrWhiteSpace(inName.text) ? "Inspector" : inName.text.Trim();
            EnterGame();
        }
        void EnterGame()
        {
            inGame = true; HideAll(); openPanel = null;
            hud.SetActive(true); box.SetActive(true);
            Show(S.node);
        }
        void SaveGame()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(S)); PlayerPrefs.Save();
            bCont.interactable = true;
        }
        void LoadGame()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return;
            S = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
            EnterGame();
        }

        Color Tint(string t)
        {
            switch (t)
            {
                case "warm": return new Color(0.96f, 0.58f, 0.26f, 0.14f);
                case "cold": return new Color(0.16f, 0.31f, 0.45f, 0.38f);
                default: return Color.clear;
            }
        }

        void ApplyLook()
        {
            bgImg.sprite = sp[S.bg];
            tintImg.color = Tint(S.tone);
            sprD.gameObject.SetActive(S.spr.Contains("D"));
            sprA.gameObject.SetActive(S.spr.Contains("A"));
            sprX.gameObject.SetActive(S.spr.Contains("X"));
        }

        void Show(string id)
        {
            S.node = id; cur = story[id];
            if (cur.bg != null) S.bg = cur.bg;
            if (cur.tone != null) S.tone = cur.tone;
            if (cur.spr != null) S.spr = cur.spr;
            if (cur.chap != null) S.chap = cur.chap;
            ApplyLook();
            txtChap.text = S.chap;
            ClearChoices();

            string who = cur.who == null ? "" : cur.who.Replace("{n}", S.name);
            txtName.transform.parent.gameObject.SetActive(who != "");
            txtName.text = who;
            bool isD = cur.who != null && cur.who.StartsWith("Carlton");
            portrait.transform.parent.gameObject.SetActive(isD);
            if (isD) portrait.sprite = sp[cur.e == 1 ? "por_d2" : "por_d1"];
            var tr = txtDlg.rectTransform; tr.anchorMin = new Vector2(isD ? 0.15f : 0.02f, 0.06f);
            tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
            txtDlg.fontStyle = who == "" ? FontStyle.Italic : FontStyle.Normal;

            full = cur.text.Replace("{n}", S.name);
            S.log.Add((who != "" ? who + ": " : "") + full);
            if (S.log.Count > 200) S.log.RemoveAt(0);
            if (typer != null) StopCoroutine(typer);
            typer = StartCoroutine(TypeRoutine());
        }

        IEnumerator TypeRoutine()
        {
            typing = true; arrow.SetActive(false); txtDlg.text = "";
            for (int i = 0; i < full.Length; i += 2)
            {
                txtDlg.text = full.Substring(0, i);
                yield return new WaitForSecondsRealtime(0.022f);
            }
            Finish();
        }

        void Finish()
        {
            if (typer != null) StopCoroutine(typer);
            typing = false; txtDlg.text = full;
            var ch = cur.fn != null ? cur.fn(S.how) : cur.choices;
            if (ch != null)
            {
                choicesGO.SetActive(true);
                foreach (var c in ch)
                {
                    var cc = c;
                    var b = Bt(cc.t, choicesGO.transform, Vector2.zero, new Vector2(100, 70), () => Pick(cc), 25);
                    b.gameObject.AddComponent<LayoutElement>().preferredHeight = 74;
                }
            }
            else arrow.SetActive(true);
        }

        void Pick(Choice c)
        {
            if (c.flag == "how") S.how = true;
            S.log.Add("Inspector " + S.name + ": " + c.t);
            Show(c.go);
        }

        void ClearChoices()
        {
            foreach (Transform t in choicesGO.transform) Destroy(t.gameObject);
            choicesGO.SetActive(false);
        }

        void Advance()
        {
            if (!inGame || openPanel != null) return;
            if (typing) { Finish(); return; }
            if (choicesGO.activeSelf) return;
            if (cur.end) { OpenPanel(pEnd); return; }
            if (cur.next != null) Show(cur.next);
        }

        void Update()
        {
            if (inGame && openPanel == null)
            {
                S.time += Time.unscaledDeltaTime;
                if (Time.unscaledTime - lastClock > 1f)
                {
                    lastClock = Time.unscaledTime;
                    int s = (int)S.time;
                    txtClock.text = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
                }
            }
        }

        void OnGUI()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown) return;
            if (openPanel == pName) { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) StartNew(); return; }
            if (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return) { Advance(); e.Use(); }
            else if (e.keyCode == KeyCode.Escape && inGame) { if (openPanel == pPause) Close(); else if (openPanel == null) OpenPanel(pPause); }
        }
    }
}
