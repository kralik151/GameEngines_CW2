using UnityEngine;

[CreateAssetMenu(fileName = "SensorPreset", menuName = "NightShift/Sensor Preset")]
public sealed class SensorPreset : ScriptableObject
{
    public bool perceptionEnabled = true;
    [Range(0f, 360f)] public float fieldOfView = 100f;
    [Min(0f)] public float sightRange = 8.5f;
    [Min(0f)] public float hearingRadius = 12f;
    [Min(0f)] public float senseInterval = 0.12f;
    [Min(0f)] public float sightMemory = 1.25f;
    [Min(0f)] public float catchDistance = 0.9f;
}
