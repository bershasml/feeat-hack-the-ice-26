using System;
using UnityEngine;

namespace Ulybograd.Features.Dialogue
{
    [CreateAssetMenu(
        fileName = "Dialogue",
        menuName = "Game/Dialogue")]
    public class DialogueConfig : ScriptableObject
    {
        public string id;

        public DialogueLine[] lines;

        // Дело, открываемое после диалога
        public string investigationIdToStart;
    }

    [Serializable]
    public class DialogueLine
    {
        public string speaker;
        public Sprite portrait;

        [TextArea(2, 5)]
        public string text;
    }
}
