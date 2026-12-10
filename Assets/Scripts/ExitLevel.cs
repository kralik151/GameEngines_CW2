using UnityEngine;

public class ExitLevel : MonoBehaviour
{
    [SerializeField] private string nextSceneName;
    [SerializeField] private GameSession game;

    private bool transitionStarted;

    private void Awake()
    {
        if (game == null) game = GameSession.Instance;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (transitionStarted) return;

        PlayerMotor player = other.GetComponentInParent<PlayerMotor>();
        if (player == null) return;

        if (game == null) game = GameSession.Instance;
        if (game == null)
        {
            Debug.LogError("ExitLevel: no GameSession was found.", this);
            return;
        }

        if (!game.HasLevelKey)
        {
            game.ShowNotice("You need the level key to leave this level.");
            return;
        }

        if (game.LoadLevel(nextSceneName))
            transitionStarted = true;
    }
}
