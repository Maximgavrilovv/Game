// Assets/Scripts/UI/DialogueUI.cs
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RPG.Dialogue;

namespace RPG.UI
{
    /// <summary>
    /// Drop the DialoguePanel prefab into any scene.
    /// It self-wires to DialogueManager — no manual linking needed.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panel;

        [Header("Content")]
        [SerializeField] private TextMeshProUGUI speakerText;
        [SerializeField] private TextMeshProUGUI bodyText;

        [Header("Choices")]
        [SerializeField] private Transform choiceContainer;
        [SerializeField] private Button choiceButtonPrefab;

        [Header("Advance (no choices)")]
        [SerializeField] private Button advanceButton;

        private readonly List<Button> _choiceButtons = new();

        private void OnEnable()
        {
            //DialogueManager.Instance.OnNodeEntered += Show;
            //DialogueManager.Instance.OnDialogueEnded += Hide;
        }

        private void OnDisable()
        {
            if (DialogueManager.Instance == null) return;
            DialogueManager.Instance.OnNodeEntered -= Show;
            DialogueManager.Instance.OnDialogueEnded -= Hide;
        }

        private void Start()
        {
            Debug.Log("DialogueManager instance: " + DialogueManager.Instance);
            panel.SetActive(false);

            // Move subscriptions here, not OnEnable
            DialogueManager.Instance.OnNodeEntered += Show;
            DialogueManager.Instance.OnDialogueEnded += Hide;

            advanceButton.onClick.AddListener(() => DialogueManager.Instance.Advance());

            // TEMP: test dialogue immediately on start
            Invoke(nameof(TestDialogue), 0.5f);
        }

        // TEMP: remove this after testing
        private void TestDialogue()
        {
            DialogueManager.Instance.StartDialogue("dialogue_guard");
        }

        private void OnDestroy()   // use OnDestroy instead of OnDisable for cleanup
        {
            if (DialogueManager.Instance == null) return;
            DialogueManager.Instance.OnNodeEntered -= Show;
            DialogueManager.Instance.OnDialogueEnded -= Hide;
        }

        private void Show(DialogueNode node, List<DialogueChoice> choices)
        {
            panel.SetActive(true);
            speakerText.text = node.speaker;
            bodyText.text = node.text;

            foreach (var b in _choiceButtons)
            {
                b.onClick.RemoveAllListeners();  // ← clear listeners before destroy
                Destroy(b.gameObject);
            }
            _choiceButtons.Clear();

            bool hasChoices = choices.Count > 0;
            advanceButton.gameObject.SetActive(!hasChoices);
            choiceContainer.gameObject.SetActive(hasChoices);

            for (int i = 0; i < choices.Count; i++)
            {
                int captured = i;
                var btn = Instantiate(choiceButtonPrefab, choiceContainer);
                btn.GetComponentInChildren<TextMeshProUGUI>().text = choices[i].text;
                btn.onClick.RemoveAllListeners();  // ← safety clear on fresh instance too
                btn.onClick.AddListener(() =>
                    DialogueManager.Instance.ChooseOption(captured));
                _choiceButtons.Add(btn);
            }
        }

        private void Hide()
        {
            panel.SetActive(false);
        }
    }
}