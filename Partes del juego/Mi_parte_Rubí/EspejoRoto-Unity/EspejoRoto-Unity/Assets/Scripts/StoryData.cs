using System;
using System.Collections.Generic;

namespace EspejoRoto
{
    // Clases que se leen desde Resources/Story/story.json (JsonUtility).
    [Serializable] public class Line { public string who; public string text; }
    [Serializable] public class Choice { public string label; public string next; }

    [Serializable]
    public class SceneData
    {
        public string id, bg, chapter, clue, end, next;
        public int mood; // 1 = Douglas con aura sospechosa / gesto frío
        public int noI;  // 1 = el inspector no aparece en la escena
        public int tic;  // 1 = suena el tic-tac del reloj
        public List<Line> lines = new List<Line>();
        public List<Choice> choices = new List<Choice>();
    }

    [Serializable]
    public class StoryData { public List<SceneData> scenes = new List<SceneData>(); }
}
