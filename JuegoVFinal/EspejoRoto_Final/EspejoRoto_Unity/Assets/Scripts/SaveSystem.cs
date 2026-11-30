using System;
using System.Collections.Generic;
using UnityEngine;

namespace EspejoRoto
{
    [Serializable]
    public class LogEntry
    {
        public string who;
        public string text;

        public LogEntry() { }

        public LogEntry(string who, string text)
        {
            this.who = who;
            this.text = text;
        }
    }

    /// <summary>Estado completo de una partida (equivale al objeto S del original).</summary>
    [Serializable]
    public class SaveData
    {
        public string node = StoryData.FirstNodeId;
        public string playerName = "Inspector";
        public List<string> flags = new List<string>();
        public int playSeconds;
        public List<LogEntry> log = new List<LogEntry>();
        public string background = StoryData.DefaultBackground;
        public string tone = StoryData.DefaultTone;
        public string sprites = "";
        public string chapter = "";
        public string music = "";
        public long timestamp;

        public bool HasFlag(string flag) => flags.Contains(flag);

        public void SetFlag(string flag)
        {
            if (!string.IsNullOrEmpty(flag) && !flags.Contains(flag)) flags.Add(flag);
        }

        public void AddLog(string who, string text)
        {
            log.Add(new LogEntry(who, text));
            if (log.Count > 200) log.RemoveAt(0);
        }

        public SaveData Clone() => JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(this));
    }

    [Serializable]
    public class SlotFile
    {
        public SaveData[] slots;
    }

    [Serializable]
    public class VolumePrefs
    {
        public float volume;
        public bool muted;
    }

    /// <summary>Persistencia en PlayerPrefs con formato JSON.</summary>
    public static class SaveSystem
    {
        public const int SlotCount = 3;
        private const string SlotsKey = "espejoRoto.v3.slots";
        private const string RevealKey = "espejoRoto.v2.reveal";
        private const string SpeedKey = "espejoRoto.texto";
        public const string MusicKey = "espejoRoto.audio";
        public const string TypeKey = "espejoRoto.sfx";

        // JsonUtility no guarda null: una ranura vacía es la que tiene timestamp 0.
        public static bool IsEmpty(SaveData slot) => slot == null || slot.timestamp <= 0 || StoryData.Get(slot.node) == null;

        public static SaveData[] ReadSlots()
        {
            var result = new SaveData[SlotCount];
            string json = PlayerPrefs.GetString(SlotsKey, "");
            if (string.IsNullOrEmpty(json)) return result;
            try
            {
                SlotFile file = JsonUtility.FromJson<SlotFile>(json);
                if (file?.slots == null) return result;
                for (int i = 0; i < SlotCount && i < file.slots.Length; i++)
                    result[i] = IsEmpty(file.slots[i]) ? null : file.slots[i];
            }
            catch (ArgumentException error)
            {
                Debug.LogWarning("[Espejo Roto] Guardado dañado: " + error.Message);
            }
            return result;
        }

        public static void WriteSlot(int index, SaveData state)
        {
            SaveData[] slots = ReadSlots();
            SaveData copy = state.Clone();
            copy.timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            slots[index] = copy;
            var file = new SlotFile { slots = new SaveData[SlotCount] };
            for (int i = 0; i < SlotCount; i++)
                file.slots[i] = slots[i] ?? new SaveData { timestamp = 0 };
            PlayerPrefs.SetString(SlotsKey, JsonUtility.ToJson(file));
            PlayerPrefs.Save();
        }

        /// <summary>Índice de la partida más reciente, o -1 si no hay ninguna.</summary>
        public static int LatestSlot(SaveData[] slots)
        {
            int best = -1;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] != null && (best < 0 || slots[i].timestamp > slots[best].timestamp)) best = i;
            return best;
        }

        public static bool RevealSeen
        {
            get => PlayerPrefs.GetInt(RevealKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(RevealKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>0 = lenta, 1 = normal, 2 = rápida.</summary>
        public static int TextSpeed
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(SpeedKey, 1), 0, 2);
            set
            {
                PlayerPrefs.SetInt(SpeedKey, Mathf.Clamp(value, 0, 2));
                PlayerPrefs.Save();
            }
        }

        public static VolumePrefs ReadVolume(string key, float defaultVolume)
        {
            var prefs = new VolumePrefs { volume = defaultVolume };
            string json = PlayerPrefs.GetString(key, "");
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, prefs);
            prefs.volume = Mathf.Clamp01(prefs.volume);
            return prefs;
        }

        public static void WriteVolume(string key, VolumePrefs prefs)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(prefs));
        }
    }
}
