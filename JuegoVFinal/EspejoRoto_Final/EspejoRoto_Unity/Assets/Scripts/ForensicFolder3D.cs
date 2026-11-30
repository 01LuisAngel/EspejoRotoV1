using UnityEngine;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>
    /// "Objeto obtenido": expediente forense en 3D que gira y flota, con halo, rayos y partículas.
    /// Sustituye al módulo Three.js. Se dibuja con una cámara propia sobre una RenderTexture.
    /// </summary>
    public class ForensicFolder3D : MonoBehaviour
    {
        public CanvasGroup group;
        public RectTransform view;
        public Camera folderCamera;
        public Transform pivot;
        public GameObject rigRoot;
        public RectTransform halo;
        public RectTransform rays;
        public Image[] motes;
        public Image[] sparks;

        public float spin = 0.65f;       // radianes por segundo
        public float bobAmplitude = 0.11f;
        public float bobSpeed = 1.6f;
        public float tilt = 0.12f;       // radianes hacia la cámara

        private const float PixelsPerUnit = 174f;
        private const float FadeSeconds = 0.7f;

        private struct Mote
        {
            public float angle, radius, height, rise, turn;
        }

        private struct Spark
        {
            public float time, duration, size;
        }

        private Mote[] moteData;
        private Spark[] sparkData;
        private bool visible;
        private float progress;
        private float intro;
        private float angle;
        private float elapsed;
        private Vector3 pivotHome;
        private bool prepared;

        private void Awake()
        {
            Prepare();
        }

        private void Prepare()
        {
            if (prepared) return;
            prepared = true;
            pivotHome = pivot.localPosition;
            moteData = new Mote[motes.Length];
            for (int i = 0; i < motes.Length; i++)
                moteData[i] = new Mote
                {
                    angle = Random.value * 6.283f,
                    radius = 1.2f + Random.value * 1.5f,
                    height = Random.value * 3.6f - 1.8f,
                    rise = 0.08f + Random.value * 0.22f,
                    turn = (Random.value - 0.5f) * 0.45f
                };
            sparkData = new Spark[sparks.Length];
            for (int i = 0; i < sparks.Length; i++)
            {
                sparkData[i] = new Spark { time = Random.value, duration = 0.9f + Random.value * 1.2f };
                Place(i);
            }
            group.alpha = 0f;
            SetRendering(false);
        }

        public void Toggle(bool on)
        {
            Prepare();
            if (on == visible) return;
            visible = on;
            if (!on) return;
            intro = 0f;
            SetRendering(true);
            Animate(0f);
        }

        private void SetRendering(bool on)
        {
            rigRoot.SetActive(on);
            folderCamera.enabled = on;
            view.gameObject.SetActive(on);
        }

        private void Update()
        {
            if (!visible && progress <= 0f) return;
            float delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            progress = Mathf.MoveTowards(progress, visible ? 1f : 0f, delta / FadeSeconds);
            group.alpha = progress;
            // Entrada con un ligero rebote, como la curva cubic-bezier(.2,.9,.3,1.2) del CSS.
            float back = 1f + 2.2f * Mathf.Pow(progress - 1f, 3f) + 1.2f * Mathf.Pow(progress - 1f, 2f);
            view.localScale = Vector3.one * Mathf.LerpUnclamped(0.92f, 1f, back);
            Animate(delta);
            if (!visible && progress <= 0f) SetRendering(false);
        }

        private void Animate(float delta)
        {
            elapsed += delta;
            intro = Mathf.Min(1f, intro + delta / 0.9f);
            float eased = 1f - Mathf.Pow(1f - intro, 3f);
            angle += delta * spin;

            float yaw = angle - (1f - eased) * Mathf.PI * 2f;
            pivot.localRotation = Quaternion.Euler(-tilt * Mathf.Rad2Deg, 0f, 0f)
                                  * Quaternion.Euler(0f, -yaw * Mathf.Rad2Deg, 0f);
            float bob = Mathf.Sin(elapsed * bobSpeed) * bobAmplitude;
            pivot.localPosition = pivotHome + new Vector3(0f, bob - (1f - eased) * 0.9f, 0f);
            pivot.localScale = Vector3.one * (0.35f + 0.65f * eased);

            rays.localRotation = Quaternion.Euler(0f, 0f, -elapsed * 360f / 38f);
            float pulse = 0.5f - 0.5f * Mathf.Cos(elapsed * Mathf.PI * 2f / 3.4f);
            halo.localScale = Vector3.one * (1f + 0.08f * pulse);

            for (int i = 0; i < motes.Length; i++)
            {
                Mote mote = moteData[i];
                mote.angle += mote.turn * delta;
                mote.height += mote.rise * delta;
                if (mote.height > 1.9f) mote.height = -1.9f;
                moteData[i] = mote;
                float depth = Mathf.Sin(mote.angle) * mote.radius * 0.55f;
                float perspective = 7.2f / (7.2f - depth);
                motes[i].rectTransform.anchoredPosition =
                    new Vector2(Mathf.Cos(mote.angle) * mote.radius, mote.height) * (PixelsPerUnit * perspective);
                motes[i].rectTransform.sizeDelta = Vector2.one * (15f * perspective);
            }

            for (int i = 0; i < sparks.Length; i++)
            {
                Spark spark = sparkData[i];
                spark.time += delta / spark.duration;
                sparkData[i] = spark;
                if (spark.time > 1f)
                {
                    sparkData[i].time = 0f;
                    Place(i);
                }
                float k = Mathf.Sin(Mathf.Clamp01(sparkData[i].time) * Mathf.PI);
                sparks[i].color = new Color(1f, 1f, 1f, k);
                sparks[i].rectTransform.sizeDelta = Vector2.one * (sparkData[i].size * (0.4f + 0.6f * k));
            }
        }

        private void Place(int index)
        {
            float a = Random.value * 6.283f;
            float r = 1.15f + Random.value * 0.95f;
            sparks[index].rectTransform.anchoredPosition =
                new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.9f) * PixelsPerUnit;
            sparkData[index].size = (0.16f + Random.value * 0.24f) * PixelsPerUnit;
        }
    }
}
