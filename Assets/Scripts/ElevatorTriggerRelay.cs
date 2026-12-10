using UnityEngine;

[DisallowMultipleComponent]
public class ElevatorTriggerRelay : MonoBehaviour
{
    private ExitLevel exitLevel;

    public void Initialize(ExitLevel target)
    {
        exitLevel = target;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (exitLevel == null) exitLevel = GetComponentInParent<ExitLevel>();
        if (exitLevel != null) exitLevel.HandleTriggerEnter(other);
    }
}
