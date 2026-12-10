using UnityEngine;
using UnityEngine.SceneManagement;

public class CameraTrigger : MonoBehaviour
{
    [SerializeField] private float reloadDelay = 0f;

    private bool reloadStarted;

    private void OnTriggerEnter(Collider other)
    {
        if (reloadStarted) return;

        PlayerMotor player = other.GetComponentInParent<PlayerMotor>();
        if (player == null) return;

        reloadStarted = true;
        if (reloadDelay <= 0f)
            ReloadCurrentLevel();
        else
            Invoke(nameof(ReloadCurrentLevel), reloadDelay);
    }

    private void ReloadCurrentLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
