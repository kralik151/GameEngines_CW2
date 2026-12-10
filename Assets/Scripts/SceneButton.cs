using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class SceneButton : MonoBehaviour
{
#if UNITY_EDITOR
    [SerializeField] private SceneAsset sceneAsset;
#endif
    [SerializeField, HideInInspector] private string sceneName;

#if UNITY_EDITOR
    private void OnValidate()
    {
        sceneName = sceneAsset != null ? sceneAsset.name : string.Empty;
    }
#endif

    public void LoadScene()
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("SceneButton: no scene name was provided.", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"SceneButton: scene '{sceneName}' is not in Build Settings.", this);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
