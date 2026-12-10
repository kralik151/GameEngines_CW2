using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "NightShift/Game Config")]
public class GameConfig : ScriptableObject
{
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard
    }

    [Header("Controls")]
    public bool leftHandedDefault;

    [Header("Procedural level")]
    [Min(1)] public int gridWidth = 40;
    [Min(1)] public int gridHeight = 40;
    [Min(0)] public int generatedEnemyCount = 5;

    [Header("Difficulty")]
    public Difficulty defaultDifficulty = Difficulty.Normal;
    [Min(0f)] public float easyChaseSpeedMultiplier = 0.8f;
    [Min(0f)] public float normalChaseSpeedMultiplier = 1f;
    [Min(0f)] public float hardChaseSpeedMultiplier = 1.25f;

    public float GetChaseSpeedMultiplier(Difficulty difficulty)
    {
        return difficulty switch
        {
            Difficulty.Easy => easyChaseSpeedMultiplier,
            Difficulty.Hard => hardChaseSpeedMultiplier,
            _ => normalChaseSpeedMultiplier
        };
    }
}
