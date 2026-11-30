using System;
using System.Collections.Generic;
using UnityEngine;

namespace EspejoRoto
{
    // Datos del guion. Se cargan desde Assets/Resources/story.json
    // (exportado tal cual del HTML original: 168 nodos, 6 puntos de decisión, 2 finales).
    [Serializable]
    public class Choice
    {
        public string text;
        public string go;    // id del nodo destino
        public string flag;  // bandera que se activa al elegir (puede estar vacía)
    }

    [Serializable]
    public class Node
    {
        public string id;
        public string who;      // nombre que se muestra ("" = narrador). Admite {n}
        public string portrait; // "D" Douglas, "A" Alina, "T"/"" sin retrato
        public int emotion;     // 0 / 1 -> variante del retrato
        public string text;
        public string doc;      // si no está vacío, se muestra como documento
        public string bg;       // clave de fondo (vacío = sin cambio)
        public string tone;     // warm / cold (vacío = sin cambio)
        public string spr;      // sprites visibles: "D", "A", "DA", "X", ""
        public bool hasSpr;     // true si este nodo cambia los sprites
        public string chapter;
        public string next;
        public List<Choice> choices;
        public string ifFlag;   // si esta bandera está activa, salta a ifGo
        public string ifGo;
        public bool isEnd;
        public string endTitle;
        public string endText;
    }

    [Serializable]
    public class StoryFile
    {
        public string start;
        public List<Node> nodes;
    }

    public class Story
    {
        public readonly Dictionary<string, Node> Nodes = new Dictionary<string, Node>();
        public string Start = "n0";

        public static Story Load()
        {
            TextAsset ta = Resources.Load<TextAsset>("story");
            if (ta == null) { Debug.LogError("Espejo Roto: falta Assets/Resources/story.json"); return new Story(); }
            StoryFile f = JsonUtility.FromJson<StoryFile>(ta.text);
            Story s = new Story();
            s.Start = f.start;
            foreach (Node n in f.nodes) s.Nodes[n.id] = n;
            return s;
        }
    }

    // ---------- Guardado ----------
    [Serializable]
    public class LogEntry { public string w; public string t; }

    [Serializable]
    public class SaveData
    {
        public bool valid;
        public string node = "n0";
        public string name = "Inspector";
        public string bg = "cabana";
        public string tone = "cold";
        public string spr = "";
        public string chap = "";
        public int t;
        public long ts;
        public List<string> flags = new List<string>();
        public List<LogEntry> log = new List<LogEntry>();

        public SaveData Clone() { return JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(this)); }
    }

    [Serializable]
    public class SlotFile { public SaveData[] slots; }
}
