using System.Collections.Generic;
using System.Linq;

namespace RPG.Quests
{
    /// <summary>
    /// Runtime wrapper around QuestData. Tracks live objective progress.
    /// Never serialize this — reconstruct from QuestData + saved progress dict.
    /// </summary>
    public class QuestInstance
    {
        public QuestData Data { get; }
        public QuestStatus Status { get; private set; } = QuestStatus.Active;

        // objectiveId -> current progress
        private readonly Dictionary<string, int> _progress = new();

        public QuestInstance(QuestData data)
        {
            Data = data;
            foreach (var obj in data.objectives)
                _progress[obj.id] = 0;
        }

        /// <summary>
        /// Advance an objective by type + target. Returns true if anything changed.
        /// </summary>
        public bool TryAdvanceObjective(ObjectiveType type, string target, int amount = 1)
        {
            bool changed = false;

            foreach (var obj in Data.objectives)
            {
                if (obj.type != type || obj.target != target) continue;
                if (_progress[obj.id] >= obj.count) continue;   // already done

                _progress[obj.id] = System.Math.Min(_progress[obj.id] + amount, obj.count);
                changed = true;
            }

            return changed;
        }

        public int GetProgress(string objectiveId) =>
            _progress.TryGetValue(objectiveId, out var v) ? v : 0;

        public bool IsObjectiveComplete(string objectiveId) =>
            _progress.TryGetValue(objectiveId, out var v) &&
            Data.objectives.First(o => o.id == objectiveId).count <= v;

        public bool AreAllObjectivesComplete() =>
            Data.objectives.All(o => IsObjectiveComplete(o.id));

        public void SetStatus(QuestStatus status) => Status = status;

        // Serialisable snapshot for save data
        public Dictionary<string, int> GetProgressSnapshot() => new(_progress);
        public void LoadProgressSnapshot(Dictionary<string, int> snapshot)
        {
            foreach (var kv in snapshot)
                if (_progress.ContainsKey(kv.Key))
                    _progress[kv.Key] = kv.Value;
        }
    }
}