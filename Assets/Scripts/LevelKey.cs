using UnityEngine;

public class LevelKey : MonoBehaviour
{
    public GameSession game;
    public PlayerMotor player;
    public float pickupRadius = 1f;
    private bool collected;

    private void Awake()
    {
        if (player == null) player = FindObjectOfType<PlayerMotor>();
    }

    private void Update()
    {
        if (game == null) game = GameSession.Instance;
        if (collected || game == null || player == null || !game.IsPlaying) return;
        transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
        Vector3 offset = player.transform.position - transform.position;
        offset.y = 0f; // This single-floor game checks horizontal proximity.
        if (offset.sqrMagnitude > pickupRadius * pickupRadius) return;
        collected = true; // Mark first so it can never award twice.
        game.AddLevelKey();
        gameObject.SetActive(false);
    }
}
