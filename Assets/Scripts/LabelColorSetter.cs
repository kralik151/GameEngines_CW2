using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class LabelColorSetter : MonoBehaviour
{
    private static readonly Color LabelColor = new Color32(0xA8, 0x98, 0x85, 0xFF);
    private TMP_Text label;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
        ApplyColor();
    }

    public void ApplyColor()
    {
        if (label == null) label = GetComponent<TMP_Text>();
        label.color = LabelColor;
    }
}
