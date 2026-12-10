using UnityEngine;

public class ClosePanelButton : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private GameObject panelToOpen;

    public void ClosePanel()
    {
        if (panel == null)
        {
            Debug.LogError("ClosePanelButton: assign a panel in the Inspector.", this);
            return;
        }

        panel.SetActive(false);

        if (panelToOpen != null)
            panelToOpen.SetActive(true);
    }
}
