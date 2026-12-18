using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewDialogue", menuName = "Dialogue/Linear Dialogue")]
public class DialogueData : ScriptableObject
{
    [Serializable]
    public struct DialogueLine
    {
        public string speakerName;
        [TextArea(2, 5)]
        public string sentence;
        public Sprite portrait; // Optional
    }

    [Header("Conversation Lines")]
    public List<DialogueLine> lines = new List<DialogueLine>();

    [Header("Optional Theme Styling")]
    public Color boxBackgroundColor = new Color(0.06f, 0.08f, 0.15f, 0.92f);
    public Color borderColor = new Color(0.35f, 0.45f, 0.65f, 1f);
}