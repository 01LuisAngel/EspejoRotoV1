using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// Novela visual "Espejo Roto" (versión 2). Toda la interfaz se construye por código:
    /// basta con que este componente exista en la escena (o se crea solo al dar Play).
    public class EspejoGame : MonoBehaviour
    {
        public float charDelay = 0.013f;

        // ---------- datos / estado ----------
        readonly Dictionary<string, SceneData> scenes = new Dictionary<string, SceneData>();
        readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        readonly List<string> clues = new List<string>();
        readonly List<string> history = new List<string>();
        string playerName = "Inspector";
        SceneData cur; int idx; bool typing, inGame, soundOn; string full, curBg = "";
        Coroutine typeCo, tickCo, chapCo;

        // ---------- UI ----------
        Font font;
        Image bgA, bgB, sD, sI, sA, box, avatar, firma;
        Text capLbl, placeLbl, nameLbl, bodyLbl, hintLbl, clueBtnLbl, soundLbl1, soundLbl2, chapLbl, panelText, nameFieldTxt;
        RectTransform choices, scrollRt;
        GameObject title, nameOv, panel; Image panelImg, titleBg; CanvasGroup chapGroup;
        InputField nameInput; ScrollRect scroll;
        AudioSource music, sfx; AudioClip drone, tickA, tickB;

        static readonly Color Gold = new Color(.79f, .66f, .42f);
        static readonly Color BoxCol = new Color(.03f, .04f, .06f, .93f);
        static readonly Color Paper = new Color(.91f, .89f, .81f);
        static readonly Color Cold = new Color(1f, .55f, .55f);
        static readonly Color Dim = new Color(.45f, .45f, .45f, 1f);

        static readonly Dictionary<string, string> Place = new Dictionary<string, string> {
            {"pueblo","El pueblo"},{"cabana","La cabaña"},{"cafe","El café"},{"sala","Sala de interrogatorio"},
            {"sdia","El sendero"},{"snoche","El sendero, de noche"},{"carretera","La carretera"},
            {"cuarto","Cuarto de investigación de Douglas"},{"hospital","Hospital psiquiátrico"},{"menu",""} };

        static readonly Dictionary<char, string[]> Ficha = new Dictionary<char, string[]> {
            {'D', new[]{"Carlton Douglas","douglas_feliz",
              "22 años · 1.80 m · 70 kg. Piel blanco pálido «alabastro» con un poco de pecas, cabello castaño (flow haircut), ojos azules, lentes ovalados y reloj.\n\nProviene de una familia unida y amorosa. Después de cumplir 20 años se mudó para ser más independiente; con su trabajo dejó de visitar a sus padres.\n\nSe viste formal pero con su lado juvenil. Reservado, alegre, espontáneo y cálido con su familia y amigos. Todos lo llaman «Douglas»; las personas mayores, «joven».\n\nLe gusta leer y hacer hike, algo que aprendió de su padre."}},
            {'A', new[]{"Alina Lecr","alina_a",
              "20 años · 1.70 m · 56 kg. Piel blanco/rosa, cabello castaño largo con ondas, ojos cafés.\n\nFamilia unida, pero perdió a su madre y su padre trabaja todo el tiempo. Tiene un primo que es inspector.\n\nPacífica y libre, sensata, amigable y carismática; siempre habla con sinceridad y ayuda sin esperar nada. Su debilidad: es muy curiosa. Quienes la rodean la llaman «Ali».\n\nAma el senderismo: la relaja y la mantiene fuera de la comunicación."}},
            {'I', new[]{"Inspector","inspector_head",
              "26 años · 1.85 m · 74 kg. Piel beige claro con subtonos dorados, cabello castaño (twist curtain), ojos verdes.\n\nViene de una familia donde casi todos han sido inspectores; su prima es Alina.\n\nAudaz, decidido y responsable; se toma el trabajo con mucha seriedad. Siempre de gabardina y trajes oscuros o cafés. Inspector nuevo pero talentoso: en el trabajo lo llaman «el joven talento»."}}
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindObjectOfType<EspejoGame>() == null) new GameObject("EspejoGame").AddComponent<EspejoGame>();
        }

        void Start()
        {
            var ta = Resources.Load<TextAsset>("Story/story");
            if (ta == null) { Debug.LogError("Falta Assets/Resources/Story/story.json"); return; }
            foreach (var s in JsonUtility.FromJson<StoryData>(ta.text).scenes) scenes[s.id] = s;
            BuildUI(); BuildAudio();
            ShowMenu();
        }

        // ===================== FLUJO =====================
        void StartGame()
        {
            history.Clear(); clues.Clear(); UpdateClues();
            capLbl.text = "ESPEJO ROTO"; inGame = true; title.SetActive(false);
            Go("start");
        }

        void ShowMenu()
        {
            inGame = false; if (typeCo != null) StopCoroutine(typeCo);
            sD.gameObject.SetActive(false); sI.gameObject.SetActive(false); sA.gameObject.SetActive(false);
            ClearChoices(); bodyLbl.text = ""; nameLbl.text = ""; avatar.gameObject.SetActive(false); SetDocMode(false);
            placeLbl.text = ""; capLbl.text = "ESPEJO ROTO";
            titleBg.sprite = GetSprite("Backgrounds/menu");
            title.SetActive(true);
        }

        void Go(string id)
        {
            if (!scenes.TryGetValue(id, out cur)) { Debug.LogError("Escena inexistente: " + id); return; }
            idx = 0; ClearChoices();
            SetBackground(cur.bg);
            string pl; placeLbl.text = Place.TryGetValue(cur.bg, out pl) ? pl : "";
            if (!string.IsNullOrEmpty(cur.chapter)) { capLbl.text = cur.chapter; if (chapCo != null) StopCoroutine(chapCo); chapCo = StartCoroutine(ChapterCard(cur.chapter)); }
            sD.gameObject.SetActive(true); sD.color = cur.mood == 1 ? Cold : Color.white;
            sI.gameObject.SetActive(cur.noI != 1); sI.color = Color.white;
            sA.gameObject.SetActive(false);
            if (!string.IsNullOrEmpty(cur.clue) && !clues.Contains(cur.clue)) { clues.Add(cur.clue); UpdateClues(); }
            if (cur.tic == 1) { if (tickCo != null) StopCoroutine(tickCo); tickCo = StartCoroutine(Ticks()); }
            ShowLine();
        }

        void ShowLine()
        {
            ClearChoices();
            if (idx >= cur.lines.Count)
            {
                if (!string.IsNullOrEmpty(cur.end)) { ShowEnding(); return; }
                if (!string.IsNullOrEmpty(cur.next)) { Go(cur.next); return; }
                ShowChoices(); return;
            }
            var l = cur.lines[idx];
            bool doc = l.who == "F";
            // Alina aparece en cuanto se la menciona o habla.
            if (l.who == "A" || l.who == "X" || l.text.Contains("Alina")) sA.gameObject.SetActive(true);
            Highlight(l.who);
            SetDocMode(doc);
            hintLbl.enabled = false;

            if (typeCo != null) StopCoroutine(typeCo);
            if (doc)
            {
                var parts = l.text.Split(new[] { "::" }, 2, System.StringSplitOptions.None);
                string body = parts.Length > 1 ? parts[1] : "";
                bool sig = body.Contains("[[firma]]"); body = body.Replace("[[firma]]", "");
                nameLbl.text = ""; full = "<b>" + parts[0] + "</b>\n\n" + body;
                bodyLbl.text = full; bodyLbl.fontSize = 28; typing = false; hintLbl.enabled = true;
                firma.gameObject.SetActive(sig);
                history.Add("Documento: " + parts[0]);
                return;
            }
            string who = SpeakerName(l.who);
            nameLbl.text = who; full = l.text.Replace("{n}", playerName);
            string av = AvatarKey(l.who);
            avatar.gameObject.SetActive(av != null);
            if (av != null) avatar.sprite = GetSprite("Characters/" + av);
            int n = full.Length; bodyLbl.fontSize = n < 200 ? 36 : n < 420 ? 31 : n < 700 ? 26 : 22;
            history.Add((who.Length > 0 ? who + ": " : "") + full);
            typeCo = StartCoroutine(Type(full));
        }

        IEnumerator Type(string t)
        {
            typing = true; bodyLbl.text = ""; var w = new WaitForSeconds(charDelay);
            for (int i = 1; i <= t.Length; i++) { bodyLbl.text = t.Substring(0, i); yield return w; }
            typing = false; hintLbl.enabled = true;
        }

        void Advance()
        {
            if (!inGame || cur == null || panel.activeSelf || nameOv.activeSelf || choices.childCount > 0) return;
            if (typing) { if (typeCo != null) StopCoroutine(typeCo); bodyLbl.text = full; typing = false; hintLbl.enabled = true; return; }
            idx++; ShowLine();
        }

        void ShowChoices()
        {
            hintLbl.enabled = false;
            foreach (var c in cur.choices) { var nx = c.next; Btn(choices, c.label, () => Go(nx), 34); }
        }

        void ShowEnding()
        {
            SetDocMode(false); avatar.gameObject.SetActive(false); nameLbl.text = "";
            bodyLbl.fontSize = 40; bodyLbl.alignment = TextAnchor.MiddleCenter; bodyLbl.color = Gold;
            bodyLbl.text = cur.end + "  ·  Pistas reunidas: " + clues.Count; hintLbl.enabled = false;
            Btn(choices, "Volver a jugar", StartGame, 34);
            Btn(choices, "Menú principal", ShowMenu, 34);
        }

        void ClearChoices()
        {
            for (int i = choices.childCount - 1; i >= 0; i--) { var t = choices.GetChild(i); t.SetParent(null); Destroy(t.gameObject); }
        }

        string SpeakerName(string w) { switch (w) { case "D": return "Douglas"; case "A": return "Alina"; case "X": return "XX"; case "T": return playerName; default: return ""; } }
        string AvatarKey(string w)
        {
            bool c = cur.mood == 1;
            switch (w) { case "D": return c ? "douglas_frio" : "douglas_feliz"; case "A": return c ? "alina_b" : "alina_a"; case "X": return "alina_a"; case "T": return "inspector_head"; default: return null; }
        }

        void Highlight(string w)
        {
            Image sp = w == "D" ? sD : w == "T" ? sI : (w == "A" || w == "X") ? sA : null;
            Color dBase = cur.mood == 1 ? Cold : Color.white;
            sD.color = (sp == null || sp == sD) ? dBase : dBase * Dim;
            sI.color = (sp == null || sp == sI) ? Color.white : Dim;
            sA.color = (sp == null || sp == sA) ? Color.white : Dim;
        }

        void SetDocMode(bool doc)
        {
            box.color = doc ? Paper : BoxCol;
            bodyLbl.color = doc ? new Color(.16f, .14f, .09f) : new Color(.92f, .9f, .87f);
            bodyLbl.alignment = TextAnchor.UpperLeft;
            var rt = box.rectTransform;
            rt.anchorMax = new Vector2(.98f, doc ? .68f : .29f);
            if (doc) avatar.gameObject.SetActive(false);
            if (!doc) firma.gameObject.SetActive(false);
            nameLbl.gameObject.SetActive(!doc);
        }

        // ===================== FONDOS / SPRITES =====================
        Sprite GetSprite(string path)
        {
            Sprite s; if (cache.TryGetValue(path, out s)) return s;
            var t = Resources.Load<Texture2D>(path);
            if (t == null) { Debug.LogWarning("No se encontró " + path); return null; }
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f));
            cache[path] = s; return s;
        }

        void SetBackground(string key)
        {
            if (key == curBg) return; curBg = key;
            var tmp = bgA; bgA = bgB; bgB = tmp;           // bgA = nuevo, bgB = anterior
            bgA.sprite = GetSprite("Backgrounds/" + key);
            bgB.transform.SetSiblingIndex(0); bgA.transform.SetSiblingIndex(1);
            StartCoroutine(Fade(bgA, .8f));
        }

        IEnumerator Fade(Image img, float t)
        {
            float e = 0; var c = img.color; c.a = 0; img.color = c;
            while (e < t) { e += Time.deltaTime; c.a = Mathf.Clamp01(e / t); img.color = c; yield return null; }
            c.a = 1; img.color = c;
        }

        IEnumerator ChapterCard(string text)
        {
            chapLbl.text = text; float e = 0;
            while (e < .6f) { e += Time.deltaTime; chapGroup.alpha = e / .6f; yield return null; }
            yield return new WaitForSeconds(1.4f);
            while (e > 0) { e -= Time.deltaTime; chapGroup.alpha = Mathf.Clamp01(e / .6f); yield return null; }
            chapGroup.alpha = 0;
        }

        // ===================== AUDIO (se genera por código) =====================
        void BuildAudio()
        {
            music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.volume = .35f; music.playOnAwake = false;
            sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false;
            int sr = 44100, n = sr * 8; var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr, trem = .75f + .25f * Mathf.Sin(2 * Mathf.PI * t / 8f);
                d[i] = (Mathf.Sin(2 * Mathf.PI * 55 * t) * .5f + Mathf.Sin(2 * Mathf.PI * 82 * t) * .3f + Mathf.Sin(2 * Mathf.PI * 110 * t) * .2f) * .3f * trem;
            }
            drone = AudioClip.Create("drone", n, 1, sr, false); drone.SetData(d, 0); music.clip = drone;
            tickA = Tick(1500); tickB = Tick(1100);
        }

        static AudioClip Tick(float f)
        {
            int sr = 44100, n = (int)(sr * .08f); var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)sr; d[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 70f) * .5f; }
            var c = AudioClip.Create("tick", n, 1, sr, false); c.SetData(d, 0); return c;
        }

        IEnumerator Ticks()
        {
            for (int i = 0; i < 9; i++) { if (soundOn) sfx.PlayOneShot(i % 2 == 0 ? tickA : tickB); yield return new WaitForSeconds(.9f); }
        }

        void ToggleSound()
        {
            soundOn = !soundOn; if (soundOn) music.Play(); else music.Stop();
            string t = "Sonido: " + (soundOn ? "sí" : "no"); soundLbl1.text = t; soundLbl2.text = t;
        }

        // ===================== PANELES =====================
        void UpdateClues() { if (clueBtnLbl != null) clueBtnLbl.text = "Pistas (" + clues.Count + ")"; }

        void OpenPanel(string text, Sprite portrait = null)
        {
            panelText.text = text; panelImg.gameObject.SetActive(portrait != null); if (portrait != null) panelImg.sprite = portrait;
            scrollRt.anchorMin = new Vector2(portrait != null ? .31f : .04f, .14f);
            panel.SetActive(true); scroll.verticalNormalizedPosition = 1f;
        }

        void OpenFicha(char k)
        {
            var f = Ficha[k]; OpenPanel("<b>" + f[0] + "</b>\n\n" + f[2], GetSprite("Characters/" + f[1]));
        }

        void OpenHistory()
        {
            OpenPanel("<b>Historial</b>\n\n" + (history.Count == 0 ? "Aún no hay nada en el historial." : string.Join("\n\n", history.GetRange(Mathf.Max(0, history.Count - 80), Mathf.Min(80, history.Count)))));
            scroll.verticalNormalizedPosition = 0f;
        }

        void OpenClues()
        {
            OpenPanel("<b>Pistas</b>\n\n" + (clues.Count == 0 ? "Aún no reúnes pistas." : "• " + string.Join("\n\n• ", clues)));
        }

        // ===================== CONSTRUCCIÓN DE LA INTERFAZ =====================
        void BuildUI()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (FindObjectOfType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
            var root = cgo.transform;

            bgA = Img("FondoA", root, Color.black); Stretch(bgA.rectTransform); bgA.raycastTarget = false;
            bgB = Img("FondoB", root, Color.black); Stretch(bgB.rectTransform); bgB.raycastTarget = false;

            var catcher = Img("Clic", root, new Color(0, 0, 0, 0)); Stretch(catcher.rectTransform); OnClick(catcher.gameObject, Advance);

            sD = Sprite_("Douglas", root, "Characters/douglas", .02f, .20f); OnClick(sD.gameObject, () => OpenFicha('D'));
            sI = Sprite_("Inspector", root, "Characters/inspector", .34f, .52f); OnClick(sI.gameObject, () => OpenFicha('I'));
            sA = Sprite_("Alina", root, "Characters/alina", .80f, .98f); OnClick(sA.gameObject, () => OpenFicha('A'));

            capLbl = Txt("Capitulo", root, 34, TextAnchor.UpperLeft, Gold, FontStyle.Bold); A(capLbl.rectTransform, .015f, .93f, .55f, .99f); capLbl.raycastTarget = false;
            placeLbl = Txt("Lugar", root, 28, TextAnchor.UpperLeft, new Color(1, 1, 1, .75f), FontStyle.Italic); A(placeLbl.rectTransform, .015f, .89f, .55f, .93f); placeLbl.raycastTarget = false;

            // HUD (arriba a la derecha)
            var hud = R("Hud", root); A(hud, .50f, .925f, .985f, .99f);
            var h = hud.gameObject.AddComponent<HorizontalLayoutGroup>(); h.childAlignment = TextAnchor.UpperRight; h.spacing = 10;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            HudBtn(hud, "Historial", OpenHistory, 150);
            clueBtnLbl = HudBtn(hud, "Pistas (0)", OpenClues, 150);
            soundLbl1 = HudBtn(hud, "Sonido: no", ToggleSound, 190);
            HudBtn(hud, "Menú", ShowMenu, 110);

            // Caja de diálogo
            box = Img("Caja", root, BoxCol); A(box.rectTransform, .02f, .02f, .98f, .29f); OnClick(box.gameObject, Advance);
            avatar = Img("Avatar", box.transform, Color.white); A(avatar.rectTransform, .01f, .08f, .10f, .92f); avatar.preserveAspect = true; avatar.raycastTarget = false;
            nameLbl = Txt("Nombre", box.transform, 36, TextAnchor.UpperLeft, Gold, FontStyle.Bold); A(nameLbl.rectTransform, .115f, .74f, .8f, .97f); nameLbl.raycastTarget = false;
            bodyLbl = Txt("Texto", box.transform, 34, TextAnchor.UpperLeft, Color.white); A(bodyLbl.rectTransform, .115f, .06f, .975f, .76f); bodyLbl.raycastTarget = false;
            bodyLbl.verticalOverflow = VerticalWrapMode.Truncate;
            hintLbl = Txt("Siguiente", box.transform, 40, TextAnchor.LowerRight, Gold, FontStyle.Bold); A(hintLbl.rectTransform, .92f, 0f, .995f, .22f); hintLbl.text = ">"; hintLbl.raycastTarget = false;
            firma = Img("Firma", box.transform, Color.white); A(firma.rectTransform, .60f, .03f, .90f, .22f); firma.preserveAspect = true; firma.raycastTarget = false;
            firma.sprite = GetSprite("Characters/firma"); firma.gameObject.SetActive(false);

            // Opciones
            var ch = R("Opciones", root); choices = ch; A(ch, .2f, .31f, .8f, .64f);
            var v = ch.gameObject.AddComponent<VerticalLayoutGroup>(); v.childAlignment = TextAnchor.LowerCenter; v.spacing = 14;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;

            // Tarjeta de capítulo
            var cp = R("Capitulo", root); Stretch(cp); chapGroup = cp.gameObject.AddComponent<CanvasGroup>(); chapGroup.alpha = 0; chapGroup.blocksRaycasts = false; chapGroup.interactable = false;
            var cpBg = Img("Velo", cp, new Color(0, 0, 0, .55f)); Stretch(cpBg.rectTransform); cpBg.raycastTarget = false;
            chapLbl = Txt("Texto", cp, 80, TextAnchor.MiddleCenter, Gold, FontStyle.Bold); Stretch(chapLbl.rectTransform); chapLbl.raycastTarget = false;

            // Panel (fichas, historial, pistas)
            panel = Panel(root, "Panel", new Color(0, 0, 0, .85f));
            var card = Img("Tarjeta", panel.transform, new Color(.06f, .075f, .1f)); A(card.rectTransform, .18f, .08f, .82f, .92f);
            panelImg = Img("Retrato", card.transform, Color.white); A(panelImg.rectTransform, .04f, .14f, .28f, .88f); panelImg.preserveAspect = true; panelImg.raycastTarget = false;
            scrollRt = R("Scroll", card); A(scrollRt, .04f, .14f, .96f, .90f);
            scroll = scrollRt.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 35;
            var vp = Img("Viewport", scrollRt, new Color(0, 0, 0, .01f)); Stretch(vp.rectTransform); vp.gameObject.AddComponent<RectMask2D>();
            panelText = Txt("Contenido", vp.transform, 32, TextAnchor.UpperLeft, Color.white);
            var prt = panelText.rectTransform; prt.anchorMin = new Vector2(0, 1); prt.anchorMax = new Vector2(1, 1); prt.pivot = new Vector2(.5f, 1); prt.offsetMin = prt.offsetMax = Vector2.zero;
            panelText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = vp.rectTransform; scroll.content = prt;
            var close = Btn(card.transform, "Cerrar", () => panel.SetActive(false), 32); Destroy(close.GetComponent<LayoutElement>());
            A(close.GetComponent<RectTransform>(), .38f, .03f, .62f, .11f);
            panel.SetActive(false);

            // Pantalla de nombre
            nameOv = Panel(root, "Nombre", new Color(0, 0, 0, .9f));
            var nt = Txt("T", nameOv.transform, 60, TextAnchor.MiddleCenter, Gold, FontStyle.Bold); nt.text = "Inspector"; A(nt.rectTransform, .1f, .66f, .9f, .82f);
            var ns = Txt("S", nameOv.transform, 32, TextAnchor.MiddleCenter, Color.white, FontStyle.Italic);
            ns.text = "Asumes el rol del inspector que guía los hilos desde las sombras.\n¿Cómo te llamas?"; A(ns.rectTransform, .15f, .48f, .85f, .66f);
            var fb = Img("Campo", nameOv.transform, new Color(.1f, .12f, .16f)); A(fb.rectTransform, .35f, .36f, .65f, .45f);
            nameInput = fb.gameObject.AddComponent<InputField>();
            nameFieldTxt = Txt("Texto", fb.transform, 38, TextAnchor.MiddleCenter, Color.white); Stretch(nameFieldTxt.rectTransform);
            var ph = Txt("Placeholder", fb.transform, 38, TextAnchor.MiddleCenter, new Color(1, 1, 1, .35f), FontStyle.Italic); Stretch(ph.rectTransform); ph.text = "Nombre del jugador";
            nameInput.textComponent = nameFieldTxt; nameInput.placeholder = ph; nameInput.characterLimit = 20;
            var ok = Btn(nameOv.transform, "Comenzar", () => { playerName = string.IsNullOrWhiteSpace(nameInput.text) ? "Inspector" : nameInput.text.Trim(); nameOv.SetActive(false); StartGame(); }, 36);
            Destroy(ok.GetComponent<LayoutElement>()); A(ok.GetComponent<RectTransform>(), .4f, .22f, .6f, .32f);
            nameOv.SetActive(false);

            // Pantalla de inicio (fondo de interfaz)
            title = Panel(root, "Inicio", Color.white); titleBg = title.GetComponent<Image>();
            var vel = Img("Velo", title.transform, new Color(0, 0, 0, .25f)); Stretch(vel.rectTransform); vel.raycastTarget = false;
            var th = Txt("Titulo", title.transform, 120, TextAnchor.MiddleCenter, new Color(.93f, .95f, .98f), FontStyle.Bold); th.text = "ESPEJO ROTO"; A(th.rectTransform, .05f, .62f, .95f, .84f); th.raycastTarget = false;
            var tp = Txt("Lema", title.transform, 34, TextAnchor.MiddleCenter, Color.white, FontStyle.Italic); tp.text = "«¿Y si la persona en la que más confías fuera solo el reflejo de una mentira?»"; A(tp.rectTransform, .15f, .5f, .85f, .62f); tp.raycastTarget = false;
            var col = R("Botones", title.transform); A(col, .38f, .16f, .62f, .48f);
            var tv = col.gameObject.AddComponent<VerticalLayoutGroup>(); tv.spacing = 16; tv.childControlWidth = true; tv.childControlHeight = true; tv.childForceExpandWidth = true; tv.childForceExpandHeight = false;
            Btn(col, "Inicio", () => { nameOv.SetActive(true); nameInput.text = playerName == "Inspector" ? "" : playerName; }, 40);
            Btn(col, "Historial", OpenHistory, 40);
            var sb = Btn(col, "Sonido: no", ToggleSound, 40); soundLbl2 = sb.GetComponentInChildren<Text>();
            title.transform.SetAsLastSibling(); nameOv.transform.SetAsLastSibling(); panel.transform.SetAsLastSibling();
        }

        // ---------- helpers ----------
        RectTransform R(string n, Transform p) { var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(p, false); return go.GetComponent<RectTransform>(); }
        Image Img(string n, Transform p, Color c) { var r = R(n, p); var i = r.gameObject.AddComponent<Image>(); i.color = c; return i; }
        GameObject Panel(Transform p, string n, Color c) { var i = Img(n, p, c); Stretch(i.rectTransform); return i.gameObject; }

        Image Sprite_(string n, Transform p, string path, float x0, float x1)
        {
            var i = Img(n, p, Color.white); i.sprite = GetSprite(path); i.preserveAspect = true; A(i.rectTransform, x0, .31f, x1, .93f); i.gameObject.SetActive(false); return i;
        }

        Text Txt(string n, Transform p, int size, TextAnchor a, Color c, FontStyle st = FontStyle.Normal)
        {
            var r = R(n, p); var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = a; t.color = c; t.fontStyle = st;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }

        GameObject Btn(Transform p, string label, UnityAction a, int size)
        {
            var img = Img("Boton", p, new Color(.09f, .11f, .16f, .95f));
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(a);
            var cs = b.colors; cs.highlightedColor = new Color(.7f, .72f, .85f); cs.pressedColor = new Color(.5f, .52f, .62f); b.colors = cs;
            var le = img.gameObject.AddComponent<LayoutElement>(); le.minHeight = 86; le.preferredHeight = 86;
            var t = Txt("Texto", img.transform, size, TextAnchor.MiddleCenter, Color.white); t.text = label; Stretch(t.rectTransform); t.raycastTarget = false;
            return img.gameObject;
        }

        Text HudBtn(Transform p, string label, UnityAction a, float w)
        {
            var b = Btn(p, label, a, 28); var le = b.GetComponent<LayoutElement>(); le.minHeight = 0; le.preferredHeight = -1; le.preferredWidth = w;
            return b.GetComponentInChildren<Text>();
        }

        static void OnClick(GameObject go, UnityAction a)
        {
            var b = go.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(a);
        }

        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        static void A(RectTransform r, float x0, float y0, float x1, float y1) { r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1); r.offsetMin = r.offsetMax = Vector2.zero; }
    }
}
