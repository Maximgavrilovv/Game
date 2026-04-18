// Assets/Scripts/Dialogue/DialogueData.cs
using System;
using System.Collections.Generic;

namespace RPG.Dialogue
{
    [Serializable]
    public class DialogueChoice
    {
        public string text;
        public string nextNodeId;
        public string requiresFlag;     // empty = always visible
        public string setsFlag;         // optional flag to set on choose
    }

    [Serializable]
    public class DialogueNode
    {
        public string id;
        public string speaker;
        public string textKey;          // key into strings_en.json
        public string text;             // fallback: inline text (easier for your friend to start with)
        public List<DialogueChoice> choices = new();
        public List<string> events = new();   // e.g. "startQuest:quest_tutorial"
        public string next;             // auto-advance if no choices
    }

    [Serializable]
    public class DialogueGraph
    {
        public string id;
        public string startNodeId;
        public List<DialogueNode> nodes = new();
    }
}