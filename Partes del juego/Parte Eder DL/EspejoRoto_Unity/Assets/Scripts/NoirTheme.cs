using System;
using UnityEngine;

namespace EspejoRoto
{
    /// <summary>Paleta tomada de las variables CSS del juego original.</summary>
    public static class NoirTheme
    {
        public const float Cqw = 19.2f;   // 1cqw del CSS en un lienzo de 1920 px

        public static readonly Color Background = Hex("#0c0e10");
        public static readonly Color Text = Hex("#e8d9bf");
        public static readonly Color Gold = Hex("#b8935a");
        public static readonly Color Gold2 = Hex("#dcbd80");
        public static readonly Color Steel = Hex("#5d646d");
        public static readonly Color Cold = Hex("#3f6f8f");
        public static readonly Color Ice = Hex("#8cc3ea");
        public static readonly Color Warm = Hex("#f59443");
        public static readonly Color PlateText = Hex("#f3e8d0");
        public static readonly Color ErrorText = Hex("#ff9a8a");
        public static readonly Color ErrorBorder = Hex("#e0533f");

        public static readonly Color ButtonTop = Hex("#1c222b");
        public static readonly Color ButtonBottom = Hex("#11161d");
        public static readonly Color ButtonHoverTop = Hex("#232d3a");
        public static readonly Color ButtonHoverBottom = Hex("#151b23");
        public static readonly Color PressedTop = Hex("#2a3c50");
        public static readonly Color PressedBottom = Hex("#172433");

        public static readonly string[] NarratorSwatches = { "#e8d9bf", "#9fd0e8", "#f2b36b", "#c9e6b0" };

        public static Color Hex(string hex, float alpha = 1f)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color color))
                throw new ArgumentException("Color no válido: " + hex);
            color.a *= alpha;
            return color;
        }

        public static Color Tint(string tone)
        {
            switch (tone)
            {
                case "warm": return new Color(245 / 255f, 148 / 255f, 67 / 255f, 0.14f);
                case "cold": return new Color(40 / 255f, 80 / 255f, 115 / 255f, 0.38f);
                default: return new Color(0f, 0f, 0f, 0f);
            }
        }

        public static string FormatTime(int seconds)
        {
            return (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }
    }

    [Serializable]
    public class KeyedSprite
    {
        public string key;
        public Sprite sprite;
    }

    [Serializable]
    public class PortraitSet
    {
        public string key;
        public Sprite[] expressions;
    }

    [Serializable]
    public class KeyedClip
    {
        public string key;
        public AudioClip clip;
    }
}
