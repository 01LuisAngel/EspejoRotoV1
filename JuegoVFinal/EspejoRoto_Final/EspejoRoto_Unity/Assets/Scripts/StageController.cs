using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EspejoRoto
{
    [Serializable]
    public class SpriteActor
    {
        public string key;                 // "D", "A" o "X"
        public RectTransform rect;
        public CanvasGroup group;
        [HideInInspector] public Vector2 home;
        [HideInInspector] public float progress;   // 0 = fuera de escena, 1 = en escena
        [HideInInspector] public bool visible;
    }

    /// <summary>Fondos con crossfade, tinte de escena y sprites animados.</summary>
    public class StageController : MonoBehaviour
    {
        public Image backgroundA;
        public Image backgroundB;
        public Image tint;
        public List<KeyedSprite> backgrounds = new List<KeyedSprite>();
        public SpriteActor[] actors;
        public float backgroundFade = 0.8f;
        public float tintFade = 1f;
        public float spriteFade = 0.6f;
        public float spriteSlide = 3f * NoirTheme.Cqw;

        private Image front;
        private Image back;
        private float mix = 1f;
        private string backgroundKey = "";
        private Color tintFrom;
        private Color tintTo;
        private float tintProgress = 1f;

        private void Awake()
        {
            front = backgroundA;
            back = backgroundB;
            SetAlpha(front, 1f);
            SetAlpha(back, 0f);
            tintFrom = tintTo = tint.color;
            foreach (SpriteActor actor in actors)
            {
                actor.home = actor.rect.anchoredPosition;
                Apply(actor);
            }
        }

        public Sprite FindBackground(string key)
        {
            KeyedSprite entry = backgrounds.Find(item => item.key == key);
            return entry?.sprite;
        }

        public void SetBackground(string key)
        {
            if (key == backgroundKey) return;
            Sprite sprite = FindBackground(key);
            if (sprite == null)
            {
                Debug.LogWarning("[Espejo Roto] Falta el fondo: " + key);
                return;
            }
            backgroundKey = key;
            Image next = back;
            back = front;
            front = next;
            front.sprite = sprite;
            // La imagen entrante va encima y la saliente queda opaca hasta terminar el cruce.
            front.rectTransform.SetAsLastSibling();
            SetAlpha(back, 1f);
            SetAlpha(front, 0f);
            mix = 0f;
        }

        public void SetTone(string tone)
        {
            Color target = NoirTheme.Tint(tone);
            if (target == tintTo) return;
            tintFrom = tint.color;
            // Un color transparente conserva el matiz para que el fundido no pase por negro.
            if (target.a <= 0f) target = new Color(tintFrom.r, tintFrom.g, tintFrom.b, 0f);
            if (tintFrom.a <= 0f) tintFrom = new Color(target.r, target.g, target.b, 0f);
            tintTo = target;
            tintProgress = 0f;
        }

        public void SetSprites(string list, bool instant = false)
        {
            foreach (SpriteActor actor in actors)
            {
                actor.visible = !string.IsNullOrEmpty(list) && list.Contains(actor.key);
                if (!instant) continue;
                actor.progress = actor.visible ? 1f : 0f;
                Apply(actor);
            }
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            if (mix < 1f)
            {
                mix = Mathf.Min(1f, mix + delta / backgroundFade);
                SetAlpha(front, Mathf.SmoothStep(0f, 1f, mix));
                if (mix >= 1f) SetAlpha(back, 0f);
            }
            if (tintProgress < 1f)
            {
                tintProgress = Mathf.Min(1f, tintProgress + delta / tintFade);
                tint.color = Color.Lerp(tintFrom, tintTo, Mathf.SmoothStep(0f, 1f, tintProgress));
            }
            foreach (SpriteActor actor in actors)
            {
                float target = actor.visible ? 1f : 0f;
                if (Mathf.Approximately(actor.progress, target)) continue;
                actor.progress = Mathf.MoveTowards(actor.progress, target, delta / spriteFade);
                Apply(actor);
            }
        }

        private void Apply(SpriteActor actor)
        {
            float eased = Mathf.SmoothStep(0f, 1f, actor.progress);
            actor.group.alpha = eased;
            actor.rect.anchoredPosition = actor.home + new Vector2((1f - eased) * spriteSlide, 0f);
        }

        private static void SetAlpha(Image image, float alpha)
        {
            Color color = image.color;
            color.a = alpha;
            image.color = color;
        }
    }
}
