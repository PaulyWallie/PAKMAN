using UnityEngine;
using UnityEngine.UIElements;

public class UITKController : MonoBehaviour
{
    public static UITKController Instance { get; private set; }

    [Header("Panel Renderers")]
    [SerializeField] private PanelRenderer _hudRenderer;
    [SerializeField] private PanelRenderer _pauseRenderer;
    [SerializeField] private PanelRenderer _gameOverRenderer;
    [SerializeField] private PanelRenderer _dialogueBoxRenderer;

    private Label _coinLabel;
    private Label _skullLabel;
    private Label _livesLabel;
    private VisualElement _pauseRoot;
    private VisualElement _gameOverRoot;
    private VisualElement _dialogueBoxRoot;
    private VisualElement[] _hearts;
    private PauseScreen _pauseScreen;
    private GameOver _gameOver;
    private Button _resumeButton, _pauseLevelButton, _pauseQuitButton;
    private Button _restartButton, _gameLevelButton, _gameQuitButton;
    private bool _pauseVisible, _gameOverVisible, _dialogueVisible;

    public PanelRenderer DialogueBoxRenderer => _dialogueBoxRenderer;
    public VisualElement DialogueBoxRoot => _dialogueBoxRoot;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        _pauseScreen = GetComponent<PauseScreen>();
        _gameOver = GetComponent<GameOver>();
    }

    private void OnEnable()
    {
        if (_hudRenderer != null) _hudRenderer.RegisterUIReloadCallback(OnHUDReload);
        if (_pauseRenderer != null) _pauseRenderer.RegisterUIReloadCallback(OnPauseReload);
        if (_gameOverRenderer != null) _gameOverRenderer.RegisterUIReloadCallback(OnGameOverReload);
        if (_dialogueBoxRenderer != null) _dialogueBoxRenderer.RegisterUIReloadCallback(OnDialogueBoxReload);

        if (_pauseRenderer != null) _pauseRenderer.gameObject.SetActive(true);
        if (_gameOverRenderer != null) _gameOverRenderer.gameObject.SetActive(true);
        if (_dialogueBoxRenderer != null) _dialogueBoxRenderer.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (_hudRenderer != null) _hudRenderer.UnregisterUIReloadCallback(OnHUDReload);
        if (_pauseRenderer != null) _pauseRenderer.UnregisterUIReloadCallback(OnPauseReload);
        if (_gameOverRenderer != null) _gameOverRenderer.UnregisterUIReloadCallback(OnGameOverReload);
        if (_dialogueBoxRenderer != null) _dialogueBoxRenderer.UnregisterUIReloadCallback(OnDialogueBoxReload);

        UnbindPause();
        UnbindGameOver();
        _coinLabel = null;
        _skullLabel = null;
        _livesLabel = null;
        _hearts = null;
        _pauseRoot = null;
        _gameOverRoot = null;
        _dialogueBoxRoot = null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnHUDReload(PanelRenderer renderer, VisualElement root)
    {
        _coinLabel = root?.Q<Label>("coinLabel");
        _skullLabel = root?.Q<Label>("skullLabel");
        _livesLabel = root?.Q<Label>("livesLabel");
        if (root == null)
        {
            _hearts = null;
            return;
        }

        _hearts = new[]
        {
            root.Q<VisualElement>("heart1"),
            root.Q<VisualElement>("heart2"),
            root.Q<VisualElement>("heart3")
        };
        UpdateStats();
    }

    private void OnPauseReload(PanelRenderer renderer, VisualElement root)
    {
        UnbindPause();
        _pauseRoot = root;
        if (root == null) return;
        root.EnableInClassList("menu-hidden", !_pauseVisible);
        _resumeButton = root.Q<Button>("resumeButton");
        _pauseLevelButton = root.Q<Button>("levelSelectButton");
        _pauseQuitButton = root.Q<Button>("quitButton");
        if (_resumeButton != null) _resumeButton.clicked += Resume;
        if (_pauseLevelButton != null) _pauseLevelButton.clicked += PauseLevelSelect;
        if (_pauseQuitButton != null) _pauseQuitButton.clicked += PauseQuit;
    }

    private void OnGameOverReload(PanelRenderer renderer, VisualElement root)
    {
        UnbindGameOver();
        _gameOverRoot = root;
        if (root == null) return;
        root.EnableInClassList("menu-hidden", !_gameOverVisible);
        _restartButton = root.Q<Button>("restartButton");
        _gameLevelButton = root.Q<Button>("levelSelectButton");
        _gameQuitButton = root.Q<Button>("quitButton");
        if (_restartButton != null) _restartButton.clicked += Restart;
        if (_gameLevelButton != null) _gameLevelButton.clicked += GameLevelSelect;
        if (_gameQuitButton != null) _gameQuitButton.clicked += GameQuit;
    }

    private void OnDialogueBoxReload(PanelRenderer renderer, VisualElement root)
    {
        _dialogueBoxRoot = root;
        if (root == null) return;

        // Supports either your existing "menu-hidden" USS class or direct DisplayStyle toggling
        root.EnableInClassList("menu-hidden", !_dialogueVisible);
        var dialogueRoot = root.Q<VisualElement>("dialogue-root");
        if (dialogueRoot != null)
        {
            dialogueRoot.style.display = _dialogueVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    private void UnbindPause()
    {
        if (_resumeButton != null) _resumeButton.clicked -= Resume;
        if (_pauseLevelButton != null) _pauseLevelButton.clicked -= PauseLevelSelect;
        if (_pauseQuitButton != null) _pauseQuitButton.clicked -= PauseQuit;
        _resumeButton = _pauseLevelButton = _pauseQuitButton = null;
    }

    private void UnbindGameOver()
    {
        if (_restartButton != null) _restartButton.clicked -= Restart;
        if (_gameLevelButton != null) _gameLevelButton.clicked -= GameLevelSelect;
        if (_gameQuitButton != null) _gameQuitButton.clicked -= GameQuit;
        _restartButton = _gameLevelButton = _gameQuitButton = null;
    }

    private void Resume() { if (_pauseScreen != null) _pauseScreen.ResumeGame(); }
    private void PauseLevelSelect() { if (_pauseScreen != null) _pauseScreen.LevelSelect(); }
    private void PauseQuit() { if (_pauseScreen != null) _pauseScreen.QuitToMainMenu(); }
    private void Restart() { if (_gameOver != null) _gameOver.Restart(); }
    private void GameLevelSelect() { if (_gameOver != null) _gameOver.LevelSelect(); }
    private void GameQuit() { if (_gameOver != null) _gameOver.QuitToMainMenu(); }

    private void Update() => UpdateStats();

    private void UpdateStats()
    {
        if (_coinLabel != null)
        {
            _coinLabel.text = LevelStats.instance != null
                ? LevelStats.instance.coinsCollected.ToString()
                : "0";
        }

        var manager = LevelManager.Instance;
        if (_skullLabel != null)
        {
            _skullLabel.text = manager != null
                ? $"{manager.CollectedLevelSkulls} / {manager.TotalLevelSkulls}"
                : "0 / 0";
        }

        if (_livesLabel != null)
        {
            _livesLabel.text = manager != null
                ? $"× {manager.CurrentLives}"
                : "× 0";
        }

        if (PlayerHealthController.instance != null)
        {
            UpdateHearts(PlayerHealthController.instance.currentHealth);
        }
    }

    public void UpdateHearts(int currentHealth)
    {
        if (_hearts == null) return;

        for (int i = 0; i < _hearts.Length; i++)
        {
            if (_hearts[i] == null) continue;

            int units = Mathf.Clamp(currentHealth - i * 2, 0, 2);
            _hearts[i].EnableInClassList("heart-half", units == 1);
            _hearts[i].EnableInClassList("heart-empty", units == 0);
        }
    }

    public void ShowPauseMenu(bool show)
    {
        _pauseVisible = show;
        _pauseRoot?.EnableInClassList("menu-hidden", !show);
    }

    public void ShowGameOver(bool show)
    {
        _gameOverVisible = show;
        _gameOverRoot?.EnableInClassList("menu-hidden", !show);
    }

    public void ShowDialogueBox(bool show)
    {
        _dialogueVisible = show;
        if (_dialogueBoxRoot != null)
        {
            _dialogueBoxRoot.EnableInClassList("menu-hidden", !show);
            var dialogueRoot = _dialogueBoxRoot.Q<VisualElement>("dialogue-root");
            if (dialogueRoot != null)
            {
                dialogueRoot.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
