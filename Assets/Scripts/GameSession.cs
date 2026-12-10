using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    public static GameSession GetOrCreateInstance()
    {
        if (Instance != null) return Instance;

        GameSession existing = FindObjectOfType<GameSession>();
        if (existing != null) return existing;

        GameObject sessionObject = new GameObject("GameSession");
        return sessionObject.AddComponent<GameSession>();
    }

    public bool IsPlaying = true;
    public bool HasDataDisc { get; private set; }
    public bool HasLevelKey { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public void AddLevelKey()
    {
        HasLevelKey = true;
        ShowNotice("Level key collected.");
    }

    public void AddDataDisc()
    {
        HasDataDisc = true;
        ShowNotice("Data disc collected.");
    }

    public void BeginLevel()
    {
        IsPlaying = true;
        HasDataDisc = false;
        HasLevelKey = false;
    }

    public bool LoadLevel(string sceneName)
    {
        if (!HasDataDisc)
        {
            ShowNotice("You need the data disc.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("GameSession: no scene name was provided.", this);
            return false;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"GameSession: scene '{sceneName}' is not in Build Settings.", this);
            return false;
        }

        SceneManager.LoadScene(sceneName);
        return true;
    }

    public void ShowNotice(string message)
    {
        Debug.Log(message, this);
    }

    public void CatchPlayer()
    {
        if (!IsPlaying) return;

        IsPlaying = false;
        ShowNotice("You were caught. Resetting the level.");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        IsPlaying = true;
        HasDataDisc = false;
        HasLevelKey = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }
}
