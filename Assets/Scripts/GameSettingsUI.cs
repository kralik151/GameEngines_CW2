using UnityEngine;

public class GameSettingsUI : MonoBehaviour
{
    public void SetLeftHandedMode(bool enabled)
    {
        GameSettings settings = GetSettings();
        if (settings != null) settings.SetLeftHandedMode(enabled);
    }

    public void SetDifficultyIndex(int index)
    {
        GameSettings settings = GetSettings();
        if (settings != null) settings.SetDifficultyIndex(index);
    }

    public void SetGridSize(int width, int height)
    {
        GameSettings settings = GetSettings();
        if (settings != null) settings.SetGridSize(width, height);
    }

    public void SetGeneratedEnemyCount(int count)
    {
        GameSettings settings = GetSettings();
        if (settings != null) settings.SetGeneratedEnemyCount(count);
    }

    public void ResetToDefaults()
    {
        GameSettings settings = GetSettings();
        if (settings != null) settings.ResetToDefaults();
    }

    private GameSettings GetSettings()
    {
        if (GameSettings.Instance != null) return GameSettings.Instance;

        GameSettings sceneSettings = FindObjectOfType<GameSettings>();
        if (sceneSettings != null) return sceneSettings;

        GameObject settingsObject = new GameObject("GameSettings");
        return settingsObject.AddComponent<GameSettings>();
    }
}
