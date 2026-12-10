using UnityEngine;

public class DataDisc : MonoBehaviour
{
    [SerializeField] private GameSession game;
    [SerializeField] private PlayerMotor player;
    [SerializeField, Min(0.1f)] private float pickupRadius = 1f;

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
        offset.y = 0f;
        if (offset.sqrMagnitude > pickupRadius * pickupRadius) return;

        collected = true;
        game.AddDataDisc();
        gameObject.SetActive(false);
    }
}
