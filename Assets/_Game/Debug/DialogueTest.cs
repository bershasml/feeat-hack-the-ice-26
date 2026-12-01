using UnityEngine;
using Ulybograd.Features.Dialogue;

namespace Ulybograd.DebugTools
{
    public class DialogueTest : MonoBehaviour
    {
        [SerializeField] private DialogueConfig config;

        private void Start()
        {
            DialogueService dialogue = new DialogueService();

            dialogue.OnDialogueCompleted += OnCompleted;

            Debug.Log("Start: " + dialogue.TryStart(config));

            while (dialogue.IsActive)
            {
                DialogueLine line = dialogue.CurrentLine;

                Debug.Log(line.speaker + ": " + line.text);

                dialogue.Next();
            }

            Debug.Log("Active: " + dialogue.IsActive);

            dialogue.OnDialogueCompleted -= OnCompleted;
        }

        private void OnCompleted(DialogueConfig config)
        {
            Debug.Log("Completed: " + config.id);
            Debug.Log("Open case: " + config.investigationIdToStart);
        }
    }
}
