using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PanelInputBlocker : MonoBehaviour
{
    private static readonly HashSet<PanelInputBlocker> activePanels = new HashSet<PanelInputBlocker>();

    public static bool IsBlocking => activePanels.Count > 0;

    private void OnEnable()
    {
        activePanels.Add(this);
    }

    private void OnDisable()
    {
        activePanels.Remove(this);
    }

    private void OnDestroy()
    {
        activePanels.Remove(this);
    }
}
