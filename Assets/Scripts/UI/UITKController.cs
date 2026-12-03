using UnityEngine;
using UnityEngine.UIElements;

public class UITKController : MonoBehaviour
{
    public static UITKController instance;

    [Header("Panel Renderers")]
    [SerializeField] private PanelRenderer _hudRenderer;
    [SerializeField] private PanelRenderer _pauseRenderer;
    [SerializeField] private PanelRenderer _gameOverRenderer;
    [Header("HUD Icons")]
    [SerializeField] private Sprite _playerIcon;
    [SerializeField] private Sprite _heartIcon;
    [SerializeField] private Sprite _coinIcon;
    [SerializeField] private Sprite _levelSkullIcon;

    private Label coinLabel, skullLabel, livesLabel;
    private VisualElement _pauseRoot, _gameOverRoot;
    private VisualElement[] hearts;
    private PauseScreen _pauseScreen;
    private GameOver _gameOver;
    private Button _resumeButton, _pauseLevelButton, _pauseQuitButton;
    private Button _restartButton, _gameLevelButton, _gameQuitButton;
    private bool _pauseVisible, _gameOverVisible;

    private void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
        _pauseScreen = GetComponent<PauseScreen>();
        _gameOver = GetComponent<GameOver>();
    }

    private void OnEnable()
    {

        if (_hudRenderer != null) _hudRenderer.RegisterUIReloadCallback(OnHUDReload);
        if (_pauseRenderer != null) _pauseRenderer.RegisterUIReloadCallback(OnPauseReload);
        if (_gameOverRenderer != null) _gameOverRenderer.RegisterUIReloadCallback(OnGameOverReload);
        if (_pauseRenderer != null) _pauseRenderer.gameObject.SetActive(true);
        if (_gameOverRenderer != null) _gameOverRenderer.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (_hudRenderer != null) _hudRenderer.UnregisterUIReloadCallback(OnHUDReload);
        if (_pauseRenderer != null) _pauseRenderer.UnregisterUIReloadCallback(OnPauseReload);
        if (_gameOverRenderer != null) _gameOverRenderer.UnregisterUIReloadCallback(OnGameOverReload);
        UnbindPause();
        UnbindGameOver();
        coinLabel = skullLabel = livesLabel = null;
        hearts = null;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void OnHUDReload(PanelRenderer renderer, VisualElement root)
    {
        coinLabel = root?.Q<Label>("coinLabel");
        skullLabel = root?.Q<Label>("skullLabel");
        livesLabel = root?.Q<Label>("livesLabel");
        if (root == null) { hearts = null; return; }
        SetIcon(root, "playerLivesIcon", _playerIcon);
        SetIcon(root, "coinIcon", _coinIcon);
        SetIcon(root, "levelSkullIcon", _levelSkullIcon);
        hearts = new[] { root.Q<VisualElement>("heart1"), root.Q<VisualElement>("heart2"), root.Q<VisualElement>("heart3") };
        foreach (var heart in hearts)
            if (heart != null) heart.Query<Image>().ForEach(image => image.sprite = _heartIcon);
        UpdateStats();
    }

    private static void SetIcon(VisualElement root, string name, Sprite sprite)
    {
        var image = root.Q<Image>(name);
        if (image != null) image.sprite = sprite;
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
        if (coinLabel != null) coinLabel.text = $"{(LevelStats.instance != null ? LevelStats.instance.coinsCollected : 0)}";
        var manager = LevelManager.Instance;
        if (skullLabel != null) skullLabel.text = manager != null ? $"{manager.CollectedLevelSkulls} / {manager.TotalLevelSkulls}" : "0 / 0";
        if (livesLabel != null && manager != null) livesLabel.text = $"× {manager.CurrentLives}";
        if (PlayerHealthController.instance != null) UpdateHearts(PlayerHealthController.instance.currentHealth);
    }

    public void UpdateHearts(int currentHealth)
    {
        if (hearts == null) return;
        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;
            int units = Mathf.Clamp(currentHealth - i * 2, 0, 2);
            hearts[i].EnableInClassList("heart-half", units == 1);
            hearts[i].EnableInClassList("heart-empty", units == 0);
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
}
