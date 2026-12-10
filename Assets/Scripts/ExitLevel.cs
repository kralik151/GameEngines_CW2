using UnityEngine;
using System.Collections;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class ExitLevel : MonoBehaviour
{
#if UNITY_EDITOR
    [SerializeField] private SceneAsset nextSceneAsset;
#endif
    [SerializeField, HideInInspector] private string nextSceneName;
    [SerializeField] private GameSession game;
    [SerializeField] private Renderer scannerRenderer;
    [SerializeField] private Collider triggerCollider;
    [SerializeField, Min(0f)] private float feedbackDuration = 1f;

    private bool transitionStarted;
    private MaterialPropertyBlock propertyBlock;
    private Color originalScannerColor = Color.white;
    private int baseColorId;
    private int colorId;
    private bool hasBaseColor;
    private bool hasColor;
    private Coroutine feedbackRoutine;

#if UNITY_EDITOR
    private void OnValidate()
    {
        nextSceneName = nextSceneAsset != null ? nextSceneAsset.name : string.Empty;
    }
#endif

    private void Awake()
    {
        if (game == null) game = GameSession.Instance;
        if (scannerRenderer == null) scannerRenderer = GetComponentInChildren<Renderer>();
        if (triggerCollider == null)
        {
            foreach (Collider candidate in GetComponentsInChildren<Collider>(true))
            {
                if (candidate.isTrigger)
                {
                    triggerCollider = candidate;
                    break;
                }
            }
        }

        if (triggerCollider == null)
        {
            Debug.LogError("ExitLevel: assign a trigger collider with Is Trigger enabled.", this);
        }
        else
        {
            if (triggerCollider.gameObject != gameObject)
            {
                ElevatorTriggerRelay relay = triggerCollider.GetComponent<ElevatorTriggerRelay>();
                if (relay == null) relay = triggerCollider.gameObject.AddComponent<ElevatorTriggerRelay>();
                relay.Initialize(this);
            }

            if (triggerCollider.GetComponentInParent<Rigidbody>() == null)
            {
                Rigidbody body = triggerCollider.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
            }
        }

        propertyBlock = new MaterialPropertyBlock();
        baseColorId = Shader.PropertyToID("_BaseColor");
        colorId = Shader.PropertyToID("_Color");
        if (scannerRenderer != null && scannerRenderer.sharedMaterial != null)
        {
            Material material = scannerRenderer.sharedMaterial;
            hasBaseColor = material.HasProperty(baseColorId);
            hasColor = material.HasProperty(colorId);
            if (hasBaseColor) originalScannerColor = material.GetColor(baseColorId);
            else if (hasColor) originalScannerColor = material.GetColor(colorId);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleTriggerEnter(other);
    }

    public void HandleTriggerEnter(Collider other)
    {
        if (transitionStarted) return;

        PlayerMotor player = other.GetComponentInParent<PlayerMotor>();
        if (player == null) return;

        Debug.Log("ExitLevel: player entered elevator trigger.", this);

        if (game == null) game = GameSession.Instance;
        if (game == null)
        {
            Debug.LogError("ExitLevel: no GameSession was found.", this);
            return;
        }

        if (!game.HasDataDisc)
        {
            game.ShowNotice("You need the data disc to leave this level.");
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            feedbackRoutine = StartCoroutine(ShowFeedback(Color.red));
            return;
        }

        transitionStarted = true;
        if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
        feedbackRoutine = StartCoroutine(LoadNextLevel());
    }

    private IEnumerator ShowFeedback(Color color)
    {
        SetScannerColor(color);
        yield return new WaitForSeconds(feedbackDuration);
        RestoreScannerColor();
        feedbackRoutine = null;
    }

    private IEnumerator LoadNextLevel()
    {
        SetScannerColor(Color.green);
        yield return new WaitForSeconds(feedbackDuration);

        if (game == null || !game.LoadLevel(nextSceneName))
        {
            transitionStarted = false;
            RestoreScannerColor();
        }
        feedbackRoutine = null;
    }

    private void SetScannerColor(Color color)
    {
        if (scannerRenderer == null) return;

        scannerRenderer.GetPropertyBlock(propertyBlock);
        if (hasBaseColor) propertyBlock.SetColor(baseColorId, color);
        if (hasColor) propertyBlock.SetColor(colorId, color);
        scannerRenderer.SetPropertyBlock(propertyBlock);
    }

    private void RestoreScannerColor()
    {
        SetScannerColor(originalScannerColor);
    }
}
