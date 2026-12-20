using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.UIElements;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("Panel Renderer")]
    [SerializeField] private PanelRenderer _dialogueBoxRenderer;

    [Header("Settings")]
    [SerializeField] private float charactersPerSecond = 35f;
    [SerializeField] private bool lockPlayerDuringDialogue = true;

    [Header("Optional Auto-Play on Level Start")]
    [SerializeField] private DialogueData playOnStartDialogue;

    [Header("Optional Timeline Integration")]
    [SerializeField] private PlayableDirector linkedTimeline;

    [Header("Events")]
    public UnityEvent OnDialogueStarted;
    public UnityEvent OnDialogueFinished;

    private VisualElement _root;
    private VisualElement _box;
    private VisualElement _portrait;
    private Label _speakerLabel;
    private Label _bodyLabel;

    private readonly Queue<DialogueData.DialogueLine> _lineQueue = new Queue<DialogueData.DialogueLine>();
    private Coroutine _typingRoutine;
    private string _currentFullSentence;
    private bool _isTyping;
    private bool _isOpen;

    public bool IsDialogueActive => _isOpen;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        if (_dialogueBoxRenderer == null && UITKController.Instance != null)
            _dialogueBoxRenderer = UITKController.Instance.DialogueBoxRenderer;

        if (_dialogueBoxRenderer != null)
            _dialogueBoxRenderer.RegisterUIReloadCallback(OnDialogueReload);
    }

    private void OnDisable()
    {
        if (_dialogueBoxRenderer != null)
            _dialogueBoxRenderer.UnregisterUIReloadCallback(OnDialogueReload);

        _root = null;
        _box = null;
        _portrait = null;
        _speakerLabel = null;
        _bodyLabel = null;
    }

    private void OnDialogueReload(PanelRenderer renderer, VisualElement root)
    {
        if (root == null) return;

        _root = root.Q<VisualElement>("dialogue-root") ?? root;
        _box = root.Q<VisualElement>("dialogue-box");
        _portrait = root.Q<VisualElement>("portrait-image");
        _speakerLabel = root.Q<Label>("speaker-label");
        _bodyLabel = root.Q<Label>("body-label");

        SetVisible(_isOpen);
    }

    private void Start()
    {
        if (playOnStartDialogue != null)
        {
            StartDialogue(playOnStartDialogue);
        }
    }

    private void Update()
    {
        if (!_isOpen) return;

        bool advancePressed = (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                           || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        bool skipAllPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        if (skipAllPressed)
            SkipAll();
        else if (advancePressed)
            AdvanceOrCompleteLine();
    }

    public void StartDialogue(DialogueData data)
    {
        if (data == null || data.lines == null || data.lines.Count == 0) return;

        _lineQueue.Clear();
        foreach (var line in data.lines)
            _lineQueue.Enqueue(line);

        if (_box != null)
        {
            _box.style.backgroundColor = data.boxBackgroundColor;
            _box.style.borderTopColor = data.borderColor;
            _box.style.borderBottomColor = data.borderColor;
            _box.style.borderLeftColor = data.borderColor;
            _box.style.borderRightColor = data.borderColor;
        }

        _isOpen = true;
        SetVisible(true);

        if (lockPlayerDuringDialogue && PlayerController.Instance != null)
            PlayerController.Instance.SetEncounterLocked(true);

        if (linkedTimeline != null && linkedTimeline.state == PlayState.Playing)
            linkedTimeline.Pause();

        OnDialogueStarted?.Invoke();
        DisplayNextLine();
    }

    public void AdvanceOrCompleteLine()
    {
        if (!_isOpen) return;

        if (_isTyping)
        {
            if (_typingRoutine != null) StopCoroutine(_typingRoutine);
            if (_bodyLabel != null) _bodyLabel.text = _currentFullSentence;
            _isTyping = false;
        }
        else
        {
            DisplayNextLine();
        }
    }

    public void SkipAll()
    {
        if (!_isOpen) return;

        if (_typingRoutine != null) StopCoroutine(_typingRoutine);
        _lineQueue.Clear();
        EndDialogue();
    }

    private void DisplayNextLine()
    {
        if (_lineQueue.Count == 0)
        {
            EndDialogue();
            return;
        }

        DialogueData.DialogueLine nextLine = _lineQueue.Dequeue();
        if (_speakerLabel != null) _speakerLabel.text = nextLine.speakerName;
        _currentFullSentence = nextLine.sentence;

        if (_portrait != null)
        {
            if (nextLine.portrait != null)
            {
                _portrait.style.backgroundImage = new StyleBackground(nextLine.portrait);
                _portrait.style.display = DisplayStyle.Flex;
            }
            else
            {
                _portrait.style.display = DisplayStyle.None;
            }
        }

        if (_typingRoutine != null) StopCoroutine(_typingRoutine);
        _typingRoutine = StartCoroutine(TypeSentenceRoutine(_currentFullSentence));
    }

    private IEnumerator TypeSentenceRoutine(string sentence)
    {
        _isTyping = true;
        if (_bodyLabel != null) _bodyLabel.text = string.Empty;

        float delay = 1f / Mathf.Max(1f, charactersPerSecond);
        for (int i = 0; i < sentence.Length; i++)
        {
            if (_bodyLabel != null) _bodyLabel.text += sentence[i];
            yield return new WaitForSeconds(delay);
        }

        _isTyping = false;
    }

    private void EndDialogue()
    {
        _isOpen = false;
        _isTyping = false;
        SetVisible(false);

        if (lockPlayerDuringDialogue && PlayerController.Instance != null)
            PlayerController.Instance.SetEncounterLocked(false);

        if (linkedTimeline != null && linkedTimeline.state == PlayState.Paused)
            linkedTimeline.Resume();

        OnDialogueFinished?.Invoke();
    }

    private void SetVisible(bool visible)
    {
        if (UITKController.Instance != null)
            UITKController.Instance.ShowDialogueBox(visible);

        if (_root != null)
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
