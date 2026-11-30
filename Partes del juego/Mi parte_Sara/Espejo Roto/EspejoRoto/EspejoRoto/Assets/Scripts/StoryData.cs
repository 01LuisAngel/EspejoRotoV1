using System;
using System.Collections.Generic;

namespace EspejoRoto
{
    [Serializable] public class Choice { public string t; public string go; public string f; }

    [Serializable]
    public class Node
    {
        public string id, who, p;
        public int e;
        public string text, doc, bg, tone;
        public bool hasSpr;          // true = este nodo cambia los sprites (spr puede ser "" = ninguno)
        public string spr, ch, next;
        public Choice[] choices;
        public string ifFlag, ifGo;  // si la bandera está activa, salta a ifGo
        public bool isEnd;
        public string endTitle, endText;
    }

    [Serializable] public class StoryFile { public Node[] nodes; }
    [Serializable] public class LogEntry { public string w; public string t; }

    [Serializable]
    public class SaveData
    {
        public string node, name, bg, tone, spr, chap;
        public int t;
        public List<string> flags = new List<string>();
        public List<LogEntry> log = new List<LogEntry>();
    }
}
