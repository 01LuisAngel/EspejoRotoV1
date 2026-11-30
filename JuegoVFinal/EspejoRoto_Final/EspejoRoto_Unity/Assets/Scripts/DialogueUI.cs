using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>Cuadro de diálogo, máquina de escribir, retratos, documentos y decisiones.</summary>
    public class DialogueUI : MonoBehaviour
    {
        [Header("Cuadro")]
        public GameObject boxRoot;
        public RectTransform box;
        public Image boxTopLine;

        [Header("Placa de nombre")]
        public RectTransform namePlate;
        public ChamferGraphic namePlateFrame;
        public Text nameText;

        [Header("Retrato")]
        public GameObject portraitFrame;
        public ChamferGraphic portraitBorder;
        public RectTransform portraitMask;
        public Image portraitImage;
        public List<PortraitSet> portraits = new List<PortraitSet>();

        [Header("Texto")]
        public Text bodyText;
        public Image narrationBar;
        public Text advanceArrow;

        [Header("Documento y decisiones")]
        public GameObject documentRoot;
        public Text documentText;
        public GameObject choicesRoot;
        public Button[] choiceButtons;
        public Text[] choiceLabels;

        [Header("Máquina de escribir (milisegundos por carácter)")]
        public float slowDelay = 55f;
        public float normalDelay = 30f;
        public float fastDelay = 12f;

        private const float MinBoxHeight = 259f;
        private const float PadTop = 44f;
        private const float PadBottom = 36f;
        private const float PadSide = 58f;
        private const float PadPortrait = 15.5f * NoirTheme.Cqw;
        private const float NarrationIndent = 33f;

        public Func<bool> CanType;
        public event Action TypingFinished;
        public event Action<char> CharacterTyped;

        public int SpeedIndex { get; set; } = 1;
        public bool IsTyping { get; private set; }
        public bool ChoicesVisible => choicesRoot.activeSelf;

        private string fullText = "";
        private int shown;
        private float timer;
        private float wait;
        private bool narration;
        private Color narratorColor;
        private bool initialized;

        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            narratorColor = NoirTheme.Text;
            Clear();
        }

        public void Clear()
        {
            IsTyping = false;
            fullText = "";
            bodyText.text = "";
            boxRoot.SetActive(false);
            documentRoot.SetActive(false);
            HideChoices();
        }

        public void SetNarratorColor(Color color)
        {
            narratorColor = color;
            if (narration) ApplyNarratorColor();
            foreach (Text label in choiceLabels) label.color = color;
        }

        private void ApplyNarratorColor()
        {
            bodyText.color = new Color(narratorColor.r, narratorColor.g, narratorColor.b, 0.9f);
        }

        public void ShowNode(StoryNode node, string speaker, string text)
        {
            HideChoices();
            ShowAdvanceArrow(false);

            if (node.IsDocument)
            {
                IsTyping = false;
                fullText = "";
                boxRoot.SetActive(false);
                documentRoot.SetActive(true);
                documentText.text = node.document;
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)documentRoot.transform);
                return;
            }

            documentRoot.SetActive(false);
            boxRoot.SetActive(true);
            narration = string.IsNullOrEmpty(speaker);

            CharacterStyle style = StoryData.StyleFor(node);
            Color accent = NoirTheme.Hex(style.accentHex);
            if (narration) ApplyNarratorColor();
            else bodyText.color = NoirTheme.Hex(style.textHex);
            boxTopLine.color = accent;

            namePlate.gameObject.SetActive(!narration);
            if (!narration)
            {
                nameText.color = NoirTheme.Hex(string.IsNullOrEmpty(style.textHex) ? "#f3e8d0" : style.textHex);
                nameText.text = "<color=#" + ColorUtility.ToHtmlStringRGB(accent) + "><size=22>◆</size></color>   "
                                + speaker.ToUpperInvariant();
                float width = nameText.preferredWidth + (1.6f + 2.4f) * NoirTheme.Cqw;
                namePlate.sizeDelta = new Vector2(width, namePlate.sizeDelta.y);
                namePlateFrame.SetBorder(accent, accent, NoirTheme.Hex("#7a6038"));
            }

            Sprite portrait = FindPortrait(node.portrait, node.expression);
            portraitFrame.SetActive(portrait != null);
            if (portrait != null)
            {
                portraitImage.sprite = portrait;
                FitPortrait(portrait);
                portraitBorder.SetBorder(accent, NoirTheme.Hex("#4a4f57"), accent);
            }

            float left = portrait != null ? PadPortrait : PadSide;
            narrationBar.gameObject.SetActive(narration);
            narrationBar.color = new Color(accent.r, accent.g, accent.b, 0.47f);
            narrationBar.rectTransform.anchoredPosition = new Vector2(left, -PadTop);
            if (narration) left += NarrationIndent;

            bodyText.fontStyle = narration ? FontStyle.Italic : FontStyle.Normal;
            bodyText.rectTransform.offsetMin = new Vector2(left, PadBottom);
            bodyText.rectTransform.offsetMax = new Vector2(-PadSide, -PadTop);

            FitBox(text, box.rect.width - left - PadSide);
            BeginTyping(text);
        }

        /// <summary>El cuadro crece cuando el texto no cabe (equivale a min-height del CSS).</summary>
        private void FitBox(string text, float width)
        {
            TextGenerationSettings settings = bodyText.GetGenerationSettings(new Vector2(width, 0f));
            float height = bodyText.cachedTextGeneratorForLayout.GetPreferredHeight(text, settings) / bodyText.pixelsPerUnit;
            float total = Mathf.Max(MinBoxHeight, height + PadTop + PadBottom + 12f);
            box.sizeDelta = new Vector2(box.sizeDelta.x, total);
            narrationBar.rectTransform.sizeDelta = new Vector2(narrationBar.rectTransform.sizeDelta.x, height);
        }

        private Sprite FindPortrait(string key, int expression)
        {
            if (string.IsNullOrEmpty(key)) return null;
            PortraitSet set = portraits.Find(item => item.key == key);
            if (set == null || set.expressions == null || set.expressions.Length == 0) return null;
            return set.expressions[Mathf.Clamp(expression, 0, set.expressions.Length - 1)];
        }

        /// <summary>object-fit:cover con object-position:top.</summary>
        private void FitPortrait(Sprite sprite)
        {
            Vector2 frame = portraitMask.rect.size;
            float scale = Mathf.Max(frame.x / sprite.rect.width, frame.y / sprite.rect.height);
            portraitImage.rectTransform.sizeDelta = new Vector2(sprite.rect.width, sprite.rect.height) * scale;
        }

        private void BeginTyping(string text)
        {
            fullText = text ?? "";
            shown = 0;
            timer = 0f;
            wait = CurrentDelay();
            IsTyping = true;
            Render();
        }

        private float CurrentDelay()
        {
            float milliseconds = SpeedIndex == 0 ? slowDelay : SpeedIndex == 2 ? fastDelay : normalDelay;
            return milliseconds / 1000f;
        }

        /// <summary>El texto pendiente va transparente para que las palabras no salten de línea.</summary>
        private void Render()
        {
            bodyText.text = shown >= fullText.Length
                ? fullText
                : fullText.Substring(0, shown) + "<color=#00000000>" + fullText.Substring(shown) + "</color>";
        }

        private void Update()
        {
            if (!IsTyping || (CanType != null && !CanType())) return;
            timer += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool changed = false;
            while (timer >= wait && shown < fullText.Length)
            {
                timer -= wait;
                char c = fullText[shown++];
                changed = true;
                CharacterTyped?.Invoke(c);
                int pause = ".!?…".IndexOf(c) >= 0 ? 6 : ",;:".IndexOf(c) >= 0 ? 3 : 1;
                wait = CurrentDelay() * pause;
            }
            if (changed) Render();
            if (shown >= fullText.Length) CompleteTyping();
        }

        public void CompleteTyping()
        {
            if (!IsTyping) return;
            IsTyping = false;
            shown = fullText.Length;
            Render();
            TypingFinished?.Invoke();
        }

        public void ShowAdvanceArrow(bool visible)
        {
            advanceArrow.gameObject.SetActive(visible);
        }

        public void ShowChoices(ChoiceData[] choices)
        {
            choicesRoot.SetActive(true);
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                bool used = i < choices.Length;
                choiceButtons[i].gameObject.SetActive(used);
                if (used) choiceLabels[i].text = "<color=#dcbd80>»</color>   " + choices[i].text;
            }
        }

        public void HideChoices()
        {
            choicesRoot.SetActive(false);
        }
    }
}
