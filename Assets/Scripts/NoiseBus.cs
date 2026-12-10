using System;
using UnityEngine;

public static class NoiseBus
{
    public static event Action<Vector3, float> NoiseEmitted;

    public static void Emit(Vector3 position, float hearingRadius)
    {
        NoiseEmitted?.Invoke(position, hearingRadius);
    }
}
