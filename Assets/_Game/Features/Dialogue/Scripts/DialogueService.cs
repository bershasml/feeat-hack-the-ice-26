using System;

namespace Ulybograd.Features.Dialogue
{
    public class DialogueService
    {
        private DialogueConfig currentDialogue;
        private int currentIndex;

        public event Action OnDialogueChanged;
        public event Action<DialogueConfig> OnDialogueCompleted;

        public bool IsActive => currentDialogue != null;

        public int CurrentIndex => currentIndex;

        public int TotalLines =>
            IsActive ? currentDialogue.lines.Length : 0;

        public DialogueLine CurrentLine =>
            IsActive ? currentDialogue.lines[currentIndex] : null;

        public bool TryStart(DialogueConfig config)
        {
            if (IsActive || config == null ||
                config.lines == null || config.lines.Length == 0)
            {
                return false;
            }

            currentDialogue = config;
            currentIndex = 0;

            OnDialogueChanged?.Invoke();

            return true;
        }

        public void Next()
        {
            if (!IsActive)
            {
                return;
            }

            if (currentIndex + 1 < TotalLines)
            {
                currentIndex++;
                OnDialogueChanged?.Invoke();
            }
            else
            {
                Complete();
            }
        }

        private void Complete()
        {
            DialogueConfig completed = currentDialogue;

            currentDialogue = null;
            currentIndex = 0;

            OnDialogueCompleted?.Invoke(completed);
            OnDialogueChanged?.Invoke();
        }

        public void Cancel()
        {
            if (!IsActive)
            {
                return;
            }

            currentDialogue = null;
            currentIndex = 0;

            OnDialogueChanged?.Invoke();
        }
    }
}
