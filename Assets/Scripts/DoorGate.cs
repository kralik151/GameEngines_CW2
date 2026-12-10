using System.Collections;
using UnityEngine;

public class DoorGate : MonoBehaviour
{
    [SerializeField] private Collider blockingCollider;
    [SerializeField] private Transform doorVisual;
    [SerializeField] private GameSession game;
    [SerializeField, Min(0f)] private float openDistance = 2f;
    [SerializeField, Min(0f)] private float openDuration = 0.5f;

    private Vector3 closedPosition;
    private bool opened;
    private bool noticeShown;

    private void Awake()
    {
        if (game == null) game = GameSession.Instance;
        if (blockingCollider == null)
        {
            foreach (Collider candidate in GetComponentsInChildren<Collider>())
            {
                if (!candidate.isTrigger)
                {
                    blockingCollider = candidate;
                    break;
                }
            }
        }
        if (doorVisual == null && transform.childCount > 0) doorVisual = transform.GetChild(0);
        if (doorVisual != null) closedPosition = doorVisual.localPosition;
    }

    public void Configure(GameSession session)
    {
        game = session;
    }

    private void OnTriggerEnter(Collider other) => TryOpenFor(other);
    private void OnTriggerStay(Collider other) => TryOpenFor(other);

    private void TryOpenFor(Collider other)
    {
        if (opened || other.GetComponentInParent<PlayerMotor>() == null) return;
        if (game == null) game = GameSession.Instance;
        if (game == null) return;

        if (!game.HasLevelKey)
        {
            if (!noticeShown)
            {
                game.ShowNotice("You need the level key to open this door.");
                noticeShown = true;
            }
            return;
        }

        opened = true;
        if (blockingCollider != null) blockingCollider.enabled = false;
        StartCoroutine(OpenDoor());
    }

    private IEnumerator OpenDoor()
    {
        if (doorVisual == null || openDuration <= 0f)
        {
            if (doorVisual != null) doorVisual.localPosition = closedPosition + Vector3.up * openDistance;
            yield break;
        }

        Vector3 target = closedPosition + Vector3.up * openDistance;
        float elapsed = 0f;
        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            doorVisual.localPosition = Vector3.Lerp(closedPosition, target,
                Mathf.Clamp01(elapsed / openDuration));
            yield return null;
        }
        doorVisual.localPosition = target;
    }
}
