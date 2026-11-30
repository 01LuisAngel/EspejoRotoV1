using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>Utilidades para construir la interfaz (uGUI) por código.</summary>
    public static class Kit
    {
        // En el HTML original 1cqw = 1% del ancho del escenario. En 1920x1080 eso son 19.2 px.
        public const float U = 19.2f;
        public static int F(float cqw) { return Mathf.RoundToInt(cqw * U); }
        public static float P(float cqw) { return cqw * U; }

        public static Font Fnt;
        public static Color Acc = new Color32(232, 217, 191, 255);
        public static readonly List<Text> Themed = new List<Text>();

        public static void LoadFont()
        {
            // Si pones una fuente en Assets/Resources/Fonts/SpecialElite (.ttf) se usará automáticamente.
            Fnt = Resources.Load<Font>("Fonts/SpecialElite");
            if (Fnt == null)
            {
#if UNITY_2022_2_OR_NEWER
                Fnt = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                Fnt = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            }
            if (Fnt == null) Fnt = Font.CreateDynamicFontFromOSFont("Arial", 16);
        }

        public static RectTransform RT(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform r, float l = 0, float b = 0, float rt = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rt, -t);
        }

        public static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = anchor; r.anchorMax = anchor; r.pivot = pivot;
            r.anchoredPosition = pos; r.sizeDelta = size;
        }

        public static Image Img(RectTransform r, Color c, bool ray = true)
        {
            var im = r.gameObject.AddComponent<Image>();
            im.color = c; im.raycastTarget = ray;
            return im;
        }

        public static LayoutElement Fix(GameObject g, float w = -1, float h = -1)
        {
            var le = g.GetComponent<LayoutElement>();
            if (le == null) le = g.AddComponent<LayoutElement>();
            if (w >= 0) le.preferredWidth = w;
            if (h >= 0) le.preferredHeight = h;
            return le;
        }

        public static Text Txt(Transform parent, string s, int size, TextAnchor a = TextAnchor.MiddleCenter,
                               float w = -1, float h = -1, bool themed = true)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Fnt; t.fontSize = size; t.alignment = a; t.text = s;
            t.color = Acc; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.15f;
            if (themed) Themed.Add(t);
            if (w >= 0 || h >= 0) Fix(go, w, h);
            return t;
        }

        public static void SetAcc(Color c)
        {
            Acc = c;
            foreach (var t in Themed)
                if (t != null) t.color = new Color(c.r, c.g, c.b, t.color.a);
        }

        public static Button Btn(Transform parent, string label, int fs, float w, float h, Action onClick)
        {
            var go = new GameObject("Btn " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.30f, 0.32f, 0.37f, 0.9f);
            var ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(Acc.r, Acc.g, Acc.b, 0.35f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var cb = b.colors;
            cb.normalColor = new Color(0.55f, 0.55f, 0.55f, 1f);
            cb.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            cb.pressedColor = new Color(0.4f, 0.4f, 0.4f, 1f);
            cb.disabledColor = new Color(0.3f, 0.3f, 0.3f, 0.6f);
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            b.onClick.AddListener(() =>
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                if (onClick != null) onClick();
            });

            var t = Txt(go.transform, label, fs);
            Stretch(t.rectTransform);
            Fix(go, w, h);
            return b;
        }

        public static VerticalLayoutGroup VBox(GameObject g, float spacing, TextAnchor a, bool expandW)
        {
            var v = g.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childAlignment = a;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = expandW; v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HBox(GameObject g, float spacing, TextAnchor a)
        {
            var hg = g.AddComponent<HorizontalLayoutGroup>();
            hg.spacing = spacing; hg.childAlignment = a;
            hg.childControlWidth = true; hg.childControlHeight = true;
            hg.childForceExpandWidth = false; hg.childForceExpandHeight = false;
            return hg;
        }

        static Sprite circle, glow;

        public static Sprite Circle()
        {
            if (circle != null) return circle;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float c = (n - 1) / 2f, r = n / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d) * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return circle;
        }

        public static Sprite Glow()
        {
            if (glow != null) return glow;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d); a *= a;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            glow = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return glow;
        }

        public static Slider MakeSlider(Transform parent, float w, float h, float min, float max, float val, Action<float> cb)
        {
            var go = new GameObject("Slider", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Fix(go, w, h);
            var root = (RectTransform)go.transform;

            var bgR = RT("Background", root);
            bgR.anchorMin = new Vector2(0, 0.4f); bgR.anchorMax = new Vector2(1, 0.6f);
            bgR.offsetMin = Vector2.zero; bgR.offsetMax = Vector2.zero;
            Img(bgR, new Color(0.2f, 0.2f, 0.22f, 1f), true);

            var fa = RT("Fill Area", root);
            fa.anchorMin = new Vector2(0, 0.4f); fa.anchorMax = new Vector2(1, 0.6f);
            fa.offsetMin = new Vector2(5, 0); fa.offsetMax = new Vector2(-15, 0);
            var fill = RT("Fill", fa);
            fill.anchorMin = new Vector2(0, 0); fill.anchorMax = new Vector2(0, 1);
            fill.sizeDelta = new Vector2(10, 0);
            Img(fill, Acc, false);

            var ha = RT("Handle Slide Area", root);
            Stretch(ha, 10, 0, 10, 0);
            var handle = RT("Handle", ha);
            handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1);
            handle.sizeDelta = new Vector2(26, 0);
            var hi = Img(handle, Color.white, true);

            var s = go.AddComponent<Slider>();
            s.fillRect = fill; s.handleRect = handle; s.targetGraphic = hi;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = min; s.maxValue = max; s.wholeNumbers = true; s.value = val;
            s.onValueChanged.AddListener(v => cb(v));
            return s;
        }
    }
}
