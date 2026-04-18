using System;
using System.Collections.Generic;

namespace RPG.Quests
{
    public enum ObjectiveType { Kill, Collect, TalkTo, ReachLocation, Custom }
    public enum QuestStatus { Locked, Available, Active, Completed, Failed }

    [Serializable]
    public class ObjectiveData
    {
        public string id;
        public ObjectiveType type;
        public string target;       // e.g. "enemy_wolf", "npc_barkeep"
        public string description;
        public int count = 1;
    }

    [Serializable]
    public class RewardData
    {
        public int experience;
        public int gold;
        public List<string> items = new();
    }

    [Serializable]
    public class QuestData
    {
        public string id;
        public string title;
        public string description;
        public List<ObjectiveData> objectives = new();
        public RewardData rewards;
        public List<string> prerequisiteFlags = new();
        public string completionFlag;           // written to GameStateService on completion
        public string failureFlag;              // optional, written on fail
    }
}