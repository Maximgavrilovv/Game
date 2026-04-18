// Assets/Scripts/NPC.cs
using UnityEngine;
using RPG.Dialogue;

public class NPC : MonoBehaviour
{
    [SerializeField] private string dialogueGraphId = "dialogue_guard";
    [SerializeField] private string npcId = "npc_guard";

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            DialogueManager.Instance.StartDialogue(dialogueGraphId);
    }
}