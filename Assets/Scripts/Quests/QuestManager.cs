using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;  // or use Unity's JsonUtility if you prefer no dependency
using RPG.Core;         // your EventBus + GameStateService namespace

namespace RPG.Quests
{
    /// <summary>
    /// Singleton manager. Place on a persistent GameObject in your bootstrap scene.
    /// Subscribes to EventBus for gameplay events that advance objectives.
    /// Call TryStartQuest() from DialogueManager or world triggers.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        [SerializeField] private string questDataPath = "Data/Quests";  // Resources subfolder

        private readonly Dictionary<string, QuestData> _questDb = new();
        private readonly Dictionary<string, QuestInstance> _active = new();
        private readonly HashSet<string> _completed = new();
        private readonly HashSet<string> _failed = new();

        public static QuestManager Instance { get; private set; }

        // ── Lifecycle ──────────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAllQuestData();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Subscribe<ItemCollectedEvent>(OnItemCollected);
            EventBus.Subscribe<NPCTalkedToEvent>(OnNPCTalkedTo);
            EventBus.Subscribe<LocationReachedEvent>(OnLocationReached);
            EventBus.Subscribe<CustomObjectiveEvent>(OnCustomObjective);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Unsubscribe<ItemCollectedEvent>(OnItemCollected);
            EventBus.Unsubscribe<NPCTalkedToEvent>(OnNPCTalkedTo);
            EventBus.Unsubscribe<LocationReachedEvent>(OnLocationReached);
            EventBus.Unsubscribe<CustomObjectiveEvent>(OnCustomObjective);
        }

        // ── Data loading ───────────────────────────────────────────────────────

        private void LoadAllQuestData()
        {
            var files = Resources.LoadAll<TextAsset>(questDataPath);
            foreach (var file in files)
            {
                var data = JsonConvert.DeserializeObject<QuestData>(file.text);
                if (data != null)
                    _questDb[data.id] = data;
            }
            Debug.Log($"[QuestManager] Loaded {_questDb.Count} quests.");
        }

        // ── Public API ─────────────────────────────────────────────────────────

        /// <summary>Called by DialogueManager or world triggers.</summary>
        public bool TryStartQuest(string questId)
        {
            if (!_questDb.TryGetValue(questId, out var data))
            {
                Debug.LogWarning($"[QuestManager] Unknown quest id: {questId}");
                return false;
            }

            if (_active.ContainsKey(questId) || _completed.Contains(questId))
                return false;

            // Check prerequisite flags
            foreach (var flag in data.prerequisiteFlags)
                if (!GameStateService.Instance.GetFlag(flag)) return false;

            var instance = new QuestInstance(data);
            _active[questId] = instance;

            EventBus.Raise(new QuestStartedEvent(questId));
            Debug.Log($"[QuestManager] Started: {data.title}");
            return true;
        }

        public bool TryFailQuest(string questId)
        {
            if (!_active.TryGetValue(questId, out var instance)) return false;

            instance.SetStatus(QuestStatus.Failed);
            _active.Remove(questId);
            _failed.Add(questId);

            if (!string.IsNullOrEmpty(instance.Data.failureFlag))
                GameStateService.Instance.SetFlag(instance.Data.failureFlag, true);

            EventBus.Raise(new QuestFailedEvent(questId));
            return true;
        }

        public QuestStatus GetStatus(string questId)
        {
            if (_completed.Contains(questId)) return QuestStatus.Completed;
            if (_failed.Contains(questId)) return QuestStatus.Failed;
            if (_active.ContainsKey(questId)) return QuestStatus.Active;

            if (_questDb.TryGetValue(questId, out var data))
            {
                bool prereqsMet = data.prerequisiteFlags
                    .All(f => GameStateService.Instance.GetFlag(f));
                return prereqsMet ? QuestStatus.Available : QuestStatus.Locked;
            }

            return QuestStatus.Locked;
        }

        public IReadOnlyList<QuestInstance> GetActiveQuests() =>
            _active.Values.ToList();

        public bool IsComplete(string questId) => _completed.Contains(questId);

        // ── Save / Load ────────────────────────────────────────────────────────

        public QuestSaveData GetSaveData() => new()
        {
            completedIds = _completed.ToList(),
            failedIds = _failed.ToList(),
            activeProgress = _active.ToDictionary(
                kv => kv.Key,
                kv => kv.Value.GetProgressSnapshot())
        };

        public void LoadSaveData(QuestSaveData save)
        {
            _completed.UnionWith(save.completedIds);
            _failed.UnionWith(save.failedIds);

            foreach (var kv in save.activeProgress)
            {
                if (!_questDb.TryGetValue(kv.Key, out var data)) continue;
                var instance = new QuestInstance(data);
                instance.LoadProgressSnapshot(kv.Value);
                _active[kv.Key] = instance;
            }
        }

        // ── Internal objective advancement ─────────────────────────────────────

        private void AdvanceObjectives(ObjectiveType type, string target, int amount = 1)
        {
            // Iterate over copy — completion may remove from _active
            foreach (var instance in _active.Values.ToList())
            {
                if (!instance.TryAdvanceObjective(type, target, amount)) continue;

                // Fire granular update events for each affected objective
                foreach (var obj in instance.Data.objectives
                    .Where(o => o.type == type && o.target == target))
                {
                    int current = instance.GetProgress(obj.id);

                    EventBus.Raise(new ObjectiveUpdatedEvent(
                        instance.Data.id, obj.id, current, obj.count));

                    if (instance.IsObjectiveComplete(obj.id))
                        EventBus.Raise(new ObjectiveCompletedEvent(
                            instance.Data.id, obj.id));
                }

                if (instance.AreAllObjectivesComplete())
                    CompleteQuest(instance);
            }
        }

        private void CompleteQuest(QuestInstance instance)
        {
            var id = instance.Data.id;
            instance.SetStatus(QuestStatus.Completed);
            _active.Remove(id);
            _completed.Add(id);

            if (!string.IsNullOrEmpty(instance.Data.completionFlag))
                GameStateService.Instance.SetFlag(instance.Data.completionFlag, true);

            EventBus.Raise(new QuestCompletedEvent(id, instance.Data.rewards));
            Debug.Log($"[QuestManager] Completed: {instance.Data.title}");
        }

        // ── EventBus handlers ──────────────────────────────────────────────────

        private void OnEnemyKilled(EnemyKilledEvent e) =>
            AdvanceObjectives(ObjectiveType.Kill, e.EnemyId);

        private void OnItemCollected(ItemCollectedEvent e) =>
            AdvanceObjectives(ObjectiveType.Collect, e.ItemId, e.Amount);

        private void OnNPCTalkedTo(NPCTalkedToEvent e) =>
            AdvanceObjectives(ObjectiveType.TalkTo, e.NpcId);

        private void OnLocationReached(LocationReachedEvent e) =>
            AdvanceObjectives(ObjectiveType.ReachLocation, e.ZoneId);

        private void OnCustomObjective(CustomObjectiveEvent e) =>
            AdvanceObjectives(ObjectiveType.Custom, e.ObjectiveTarget, e.Amount);
    }

    // Save data struct — serialize this with your save system
    [System.Serializable]
    public class QuestSaveData
    {
        public List<string> completedIds = new();
        public List<string> failedIds = new();
        public Dictionary<string, Dictionary<string, int>> activeProgress = new();
    }
}