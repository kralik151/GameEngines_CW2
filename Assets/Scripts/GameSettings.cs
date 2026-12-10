using UnityEngine;
using UnityEngine.InputSystem;

public class GameSettings : MonoBehaviour
{
    public static GameSettings Instance { get; private set; }

    [SerializeField] private GameConfig config;

    public bool LeftHandedMode { get; private set; }
    public GameConfig.Difficulty Difficulty { get; private set; }
    public int GridWidth { get; private set; }
    public int GridHeight { get; private set; }
    public int GeneratedEnemyCount { get; private set; }

    public Key ForwardKey => LeftHandedMode ? Key.O : Key.W;
    public Key BackwardKey => LeftHandedMode ? Key.L : Key.S;
    public Key TurnLeftKey => LeftHandedMode ? Key.K : Key.A;
    public Key TurnRightKey => LeftHandedMode ? Key.Semicolon : Key.D;

    private const string LeftHandedKey = "NightShift.LeftHanded";
    private const string DifficultyKey = "NightShift.Difficulty";
    private const string GridWidthKey = "NightShift.GridWidth";
    private const string GridHeightKey = "NightShift.GridHeight";
    private const string EnemyCountKey = "NightShift.EnemyCount";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadSettings();
    }

    public void SetLeftHandedMode(bool enabled)
    {
        LeftHandedMode = enabled;
        PlayerPrefs.SetInt(LeftHandedKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetDifficulty(GameConfig.Difficulty difficulty)
    {
        Difficulty = difficulty;
        PlayerPrefs.SetInt(DifficultyKey, (int)difficulty);
        PlayerPrefs.Save();
    }

    public void SetDifficultyIndex(int index)
    {
        int maxIndex = System.Enum.GetValues(typeof(GameConfig.Difficulty)).Length - 1;
        SetDifficulty((GameConfig.Difficulty)Mathf.Clamp(index, 0, maxIndex));
    }

    public void SetGridSize(int width, int height)
    {
        GridWidth = Mathf.Max(1, width);
        GridHeight = Mathf.Max(1, height);
        PlayerPrefs.SetInt(GridWidthKey, GridWidth);
        PlayerPrefs.SetInt(GridHeightKey, GridHeight);
        PlayerPrefs.Save();
    }

    public void SetGeneratedEnemyCount(int count)
    {
        GeneratedEnemyCount = Mathf.Max(0, count);
        PlayerPrefs.SetInt(EnemyCountKey, GeneratedEnemyCount);
        PlayerPrefs.Save();
    }

    public float GetChaseSpeed(float baseSpeed)
    {
        return baseSpeed * (config != null ? config.GetChaseSpeedMultiplier(Difficulty) : 1f);
    }

    public void ResetToDefaults()
    {
        ApplyDefaults();
        PlayerPrefs.DeleteKey(LeftHandedKey);
        PlayerPrefs.DeleteKey(DifficultyKey);
        PlayerPrefs.DeleteKey(GridWidthKey);
        PlayerPrefs.DeleteKey(GridHeightKey);
        PlayerPrefs.DeleteKey(EnemyCountKey);
        PlayerPrefs.Save();
    }

    private void LoadSettings()
    {
        ApplyDefaults();

        if (PlayerPrefs.HasKey(LeftHandedKey))
            LeftHandedMode = PlayerPrefs.GetInt(LeftHandedKey) != 0;
        if (PlayerPrefs.HasKey(DifficultyKey))
            Difficulty = (GameConfig.Difficulty)Mathf.Clamp(
                PlayerPrefs.GetInt(DifficultyKey), 0, System.Enum.GetValues(typeof(GameConfig.Difficulty)).Length - 1);
        if (PlayerPrefs.HasKey(GridWidthKey))
            GridWidth = Mathf.Max(1, PlayerPrefs.GetInt(GridWidthKey));
        if (PlayerPrefs.HasKey(GridHeightKey))
            GridHeight = Mathf.Max(1, PlayerPrefs.GetInt(GridHeightKey));
        if (PlayerPrefs.HasKey(EnemyCountKey))
            GeneratedEnemyCount = Mathf.Max(0, PlayerPrefs.GetInt(EnemyCountKey));
    }

    private void ApplyDefaults()
    {
        LeftHandedMode = config != null && config.leftHandedDefault;
        Difficulty = config != null ? config.defaultDifficulty : GameConfig.Difficulty.Normal;
        GridWidth = config != null ? Mathf.Max(1, config.gridWidth) : 40;
        GridHeight = config != null ? Mathf.Max(1, config.gridHeight) : 40;
        GeneratedEnemyCount = config != null ? Mathf.Max(0, config.generatedEnemyCount) : 5;
    }
}
