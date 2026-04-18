// Assets/Scripts/Dialogue/DialogueManager.cs
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;
using RPG.Core;
using RPG.Quests;

namespace RPG.Dialogue
{
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        private readonly Dictionary<string, DialogueGraph> _graphDb = new();
        private DialogueGraph _current;
        private DialogueNode _currentNode;

        public bool IsActive => _current != null;

        // UI subscribes to these
        public event System.Action<DialogueNode, List<DialogueChoice>> OnNodeEntered;
        public event System.Action OnDialogueEnded;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAllDialogueData();
        }

        private void LoadAllDialogueData()
        {
            var files = Resources.LoadAll<TextAsset>("Data/Dialogue");
            foreach (var f in files)
            {
                var graph = JsonConvert.DeserializeObject<DialogueGraph>(f.text);
                if (graph != null) _graphDb[graph.id] = graph;
            }
        }

        public void StartDialogue(string graphId)
        {
            if (!_graphDb.TryGetValue(graphId, out var graph))
            {
                Debug.LogWarning($"[DialogueManager] Unknown graph: {graphId}");
                return;
            }
            _current = graph;
            EnterNode(graph.startNodeId);
        }

        public void Advance()
        {
            if (_currentNode == null) return;
            if (!string.IsNullOrEmpty(_currentNode.next))
                EnterNode(_currentNode.next);
            else
                EndDialogue();
        }

        public void ChooseOption(int index)
        {
            var visible = GetVisibleChoices();
            if (index < 0 || index >= visible.Count) return;

            var choice = visible[index];

            if (!string.IsNullOrEmpty(choice.setsFlag))
                GameStateService.Instance.SetFlag(choice.setsFlag, true);

            if (!string.IsNullOrEmpty(choice.nextNodeId))
                EnterNode(choice.nextNodeId);
            else
                EndDialogue();
        }

        private void EnterNode(string nodeId)
        {
            _currentNode = _current.nodes.FirstOrDefault(n => n.id == nodeId);
            if (_currentNode == null) { EndDialogue(); return; }

            FireNodeEvents(_currentNode);

            var choices = GetVisibleChoices();
            OnNodeEntered?.Invoke(_currentNode, choices);
        }

        private List<DialogueChoice> GetVisibleChoices()
        {
            if (_currentNode?.choices == null) return new();
            return _currentNode.choices
                .Where(c => string.IsNullOrEmpty(c.requiresFlag) ||
                            GameStateService.Instance.GetFlag(c.requiresFlag))
                .ToList();
        }

        private void FireNodeEvents(DialogueNode node)
        {
            foreach (var evt in node.events)
            {
                var parts = evt.Split(':');
                switch (parts[0])
                {
                    case "startQuest":
                        if (QuestManager.Instance != null)
                            QuestManager.Instance.TryStartQuest(parts[1]);
                        else
                            Debug.LogWarning($"[DialogueManager] QuestManager not found, can't start quest: {parts[1]}");
                        break;
                    case "setFlag":
                        GameStateService.Instance.SetFlag(parts[1], true);
                        break;
                    case "npcTalked":
                        EventBus.Raise(new NPCTalkedToEvent(parts[1]));
                        break;
                }
            }
        }

        private void EndDialogue()
        {
            _current = null;
            _currentNode = null;
            OnDialogueEnded?.Invoke();
        }
    }
}