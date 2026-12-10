using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using SentinelAI = global::QuietHours.SentinelAI;

[CustomEditor(typeof(SentinelAI))]
public sealed class QuietHoursEditor : Editor
{
    private SerializedProperty patrolPointsProperty;
    private SerializedProperty patrolWaitTimesProperty;
    private SensorPreset sensorPreset;

    private void OnEnable()
    {
        patrolPointsProperty = serializedObject.FindProperty("patrolPoints");
        patrolWaitTimesProperty = serializedObject.FindProperty("patrolWaitTimes");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "patrolPoints", "patrolWaitTimes");
        EditorGUILayout.Space();
        DrawRouteInspector();
        EditorGUILayout.Space();
        DrawPresetControls();
        EditorGUILayout.Space();
        if (GUILayout.Button("Validate Patrol Route"))
            ValidateRoutes();
        serializedObject.ApplyModifiedProperties();
    }

    private void DrawRouteInspector()
    {
        EditorGUILayout.LabelField("Patrol Route", EditorStyles.boldLabel);
        for (int i = 0; i < patrolPointsProperty.arraySize; i++)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Waypoint {i + 1}", EditorStyles.boldLabel);
            if (GUILayout.Button("↑", GUILayout.Width(28f)) && i > 0)
                MoveWaypoint(i, i - 1);
            if (GUILayout.Button("↓", GUILayout.Width(28f)) && i < patrolPointsProperty.arraySize - 1)
                MoveWaypoint(i, i + 1);
            if (GUILayout.Button("×", GUILayout.Width(28f)))
            {
                RemoveWaypoint(i);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                break;
            }
            EditorGUILayout.EndHorizontal();

            SerializedProperty point = patrolPointsProperty.GetArrayElementAtIndex(i);
            EditorGUILayout.PropertyField(point, new GUIContent("Transform"));
            EnsureWaitArraySize();
            EditorGUILayout.PropertyField(patrolWaitTimesProperty.GetArrayElementAtIndex(i), new GUIContent("Wait (seconds)"));
            EditorGUILayout.EndVertical();
        }

        if (GUILayout.Button("Add Waypoint at Guard Position"))
            AddWaypoint(((SentinelAI)target).transform.position);
    }

    private void DrawPresetControls()
    {
        EditorGUILayout.LabelField("Sensor Preset", EditorStyles.boldLabel);
        sensorPreset = (SensorPreset)EditorGUILayout.ObjectField("Preset Asset", sensorPreset, typeof(SensorPreset), false);
        using (new EditorGUI.DisabledScope(sensorPreset == null))
        {
            if (GUILayout.Button("Apply Preset to Selected Guards"))
                ApplyPresetToSelection();
        }
    }

    private void OnSceneGUI()
    {
        SentinelAI guard = (SentinelAI)target;
        Transform guardTransform = guard.transform;
        serializedObject.Update();

        Handles.color = new Color(1f, 0.75f, 0.1f, 0.12f);
        Handles.DrawSolidArc(guardTransform.position + Vector3.up * guard.eyeHeight,
            Vector3.up, Quaternion.Euler(0f, -guard.fieldOfView * 0.5f, 0f) * guardTransform.forward,
            guard.fieldOfView, guard.sightRange);
        Handles.color = new Color(1f, 0.75f, 0.1f, 0.9f);
        Handles.DrawWireArc(guardTransform.position + Vector3.up * guard.eyeHeight,
            Vector3.up, Vector3.forward, 360f, guard.sightRange);
        Vector3 leftBoundary = Quaternion.Euler(0f, -guard.fieldOfView * 0.5f, 0f) * guardTransform.forward;
        Vector3 rightBoundary = Quaternion.Euler(0f, guard.fieldOfView * 0.5f, 0f) * guardTransform.forward;
        Handles.DrawLine(guardTransform.position + Vector3.up * guard.eyeHeight,
            guardTransform.position + Vector3.up * guard.eyeHeight + leftBoundary * guard.sightRange);
        Handles.DrawLine(guardTransform.position + Vector3.up * guard.eyeHeight,
            guardTransform.position + Vector3.up * guard.eyeHeight + rightBoundary * guard.sightRange);

        Handles.color = new Color(0.2f, 0.65f, 1f, 0.9f);
        Handles.DrawWireDisc(guard.transform.position, Vector3.up, guard.hearingRadius);

        for (int i = 0; i < patrolPointsProperty.arraySize; i++)
        {
            SerializedProperty pointProperty = patrolPointsProperty.GetArrayElementAtIndex(i);
            Transform point = pointProperty.objectReferenceValue as Transform;
            if (point == null) continue;

            Handles.color = Color.green;
            Handles.Label(point.position + Vector3.up * 0.25f, $"{i + 1}: {GetWaitTime(i):0.##}s");
            if (i < patrolPointsProperty.arraySize - 1)
            {
                Transform next = patrolPointsProperty.GetArrayElementAtIndex(i + 1).objectReferenceValue as Transform;
                if (next != null) Handles.DrawDottedLine(point.position, next.position, 4f);
            }

            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.PositionHandle(point.position, point.rotation);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(point, "Move Patrol Waypoint");
                point.position = moved;
                EditorUtility.SetDirty(point);
                PrefabUtility.RecordPrefabInstancePropertyModifications(point);
            }
        }

        if (GUI.changed)
            EditorUtility.SetDirty(guard);
        serializedObject.ApplyModifiedProperties();
    }

    private float GetWaitTime(int index)
    {
        return index < patrolWaitTimesProperty.arraySize
            ? patrolWaitTimesProperty.GetArrayElementAtIndex(index).floatValue
            : ((SentinelAI)target).patrolPause;
    }

    private void EnsureWaitArraySize()
    {
        while (patrolWaitTimesProperty.arraySize < patrolPointsProperty.arraySize)
        {
            int index = patrolWaitTimesProperty.arraySize;
            patrolWaitTimesProperty.InsertArrayElementAtIndex(index);
            patrolWaitTimesProperty.GetArrayElementAtIndex(index).floatValue = ((SentinelAI)target).patrolPause;
        }
        while (patrolWaitTimesProperty.arraySize > patrolPointsProperty.arraySize)
            patrolWaitTimesProperty.DeleteArrayElementAtIndex(patrolWaitTimesProperty.arraySize - 1);
    }

    private void AddWaypoint(Vector3 position)
    {
        SentinelAI guard = (SentinelAI)target;
        Undo.RecordObject(guard, "Add Patrol Waypoint");
        int index = patrolPointsProperty.arraySize;
        patrolPointsProperty.InsertArrayElementAtIndex(index);
        patrolPointsProperty.GetArrayElementAtIndex(index).objectReferenceValue = CreateWaypoint(guard, index, position);
        EnsureWaitArraySize();
        patrolWaitTimesProperty.GetArrayElementAtIndex(index).floatValue = guard.patrolPause;
        serializedObject.ApplyModifiedProperties();
        EditorUtility.SetDirty(guard);
        PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
    }

    private Transform CreateWaypoint(SentinelAI guard, int index, Vector3 position)
    {
        GameObject waypoint = new GameObject($"{guard.name}_Waypoint_{index + 1}");
        Undo.RegisterCreatedObjectUndo(waypoint, "Create Patrol Waypoint");
        waypoint.transform.position = position;
        waypoint.transform.SetParent(guard.transform, true);
        return waypoint.transform;
    }

    private void RemoveWaypoint(int index)
    {
        SentinelAI guard = (SentinelAI)target;
        Transform point = patrolPointsProperty.GetArrayElementAtIndex(index).objectReferenceValue as Transform;
        Undo.RecordObject(guard, "Remove Patrol Waypoint");
        patrolPointsProperty.DeleteArrayElementAtIndex(index);
        EnsureWaitArraySize();
        serializedObject.ApplyModifiedProperties();
        if (point != null) Undo.DestroyObjectImmediate(point.gameObject);
        EditorUtility.SetDirty(guard);
        PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
    }

    private void MoveWaypoint(int from, int to)
    {
        SentinelAI guard = (SentinelAI)target;
        Undo.RecordObject(guard, "Reorder Patrol Waypoint");
        patrolPointsProperty.MoveArrayElement(from, to);
        EnsureWaitArraySize();
        patrolWaitTimesProperty.MoveArrayElement(from, to);
        serializedObject.ApplyModifiedProperties();
        EditorUtility.SetDirty(guard);
        PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
    }

    private void ApplyPresetToSelection()
    {
        if (sensorPreset == null) return;
        foreach (Object selected in targets)
        {
            SentinelAI guard = selected as SentinelAI;
            if (guard == null) continue;
            Undo.RecordObject(guard, "Apply Sensor Preset");
            guard.perceptionEnabled = sensorPreset.perceptionEnabled;
            guard.fieldOfView = sensorPreset.fieldOfView;
            guard.sightRange = sensorPreset.sightRange;
            guard.hearingRadius = sensorPreset.hearingRadius;
            guard.senseInterval = sensorPreset.senseInterval;
            guard.sightMemory = sensorPreset.sightMemory;
            guard.catchDistance = sensorPreset.catchDistance;
            EditorUtility.SetDirty(guard);
        }
    }

    private void ValidateRoutes()
    {
        bool anyFailure = false;
        foreach (Object selected in targets)
        {
            SentinelAI guard = selected as SentinelAI;
            if (guard == null) continue;
            if (guard.patrolPoints == null || guard.patrolPoints.Length == 0)
            {
                Debug.LogError($"{guard.name}: no patrol route is assigned.", guard);
                anyFailure = true;
                continue;
            }

            if (NavMesh.CalculateTriangulation().vertices.Length == 0)
            {
                Debug.LogError($"{guard.name}: no NavMesh is loaded in the open scene. Bake/build it before validating routes.", guard);
                anyFailure = true;
                continue;
            }

            List<Vector3> sampledPoints = new List<Vector3>();
            NavMeshQueryFilter filter = new NavMeshQueryFilter
            {
                agentTypeID = GetAgentTypeId(guard),
                areaMask = GetAgentAreaMask(guard)
            };
            for (int i = 0; i < guard.patrolPoints.Length; i++)
            {
                Transform waypoint = guard.patrolPoints[i];
                if (waypoint == null)
                {
                    Debug.LogError($"{guard.name}: waypoint {i + 1} is missing.", guard);
                    anyFailure = true;
                    continue;
                }
                if (!NavMesh.SamplePosition(waypoint.position, out NavMeshHit hit, 1f, filter))
                {
                    Debug.LogError($"{guard.name}: waypoint {i + 1} is off the NavMesh.", waypoint);
                    anyFailure = true;
                    continue;
                }
                if (Mathf.Abs(hit.position.y - waypoint.position.y) > 1f)
                {
                    Debug.LogError($"{guard.name}: waypoint {i + 1} is vertically separated from the NavMesh.", waypoint);
                    anyFailure = true;
                    continue;
                }
                sampledPoints.Add(hit.position);
            }

            for (int i = 0; i < sampledPoints.Count; i++)
            {
                int nextIndex = (i + 1) % sampledPoints.Count;
                if (sampledPoints.Count < 2) break;
                NavMeshPath path = new NavMeshPath();
                if (!NavMesh.CalculatePath(sampledPoints[i], sampledPoints[nextIndex], filter, path)
                    || path.status != NavMeshPathStatus.PathComplete)
                {
                    Debug.LogError($"{guard.name}: route segment {i + 1} to {nextIndex + 1} is unreachable.", guard);
                    anyFailure = true;
                }
            }
        }

        if (!anyFailure) Debug.Log("Patrol route validation completed with no reported issues.");
    }

    private static int GetAgentTypeId(SentinelAI guard)
    {
        UnityEngine.AI.NavMeshAgent agent = guard.GetComponent<UnityEngine.AI.NavMeshAgent>();
        return agent != null ? agent.agentTypeID : 0;
    }

    private static int GetAgentAreaMask(SentinelAI guard)
    {
        UnityEngine.AI.NavMeshAgent agent = guard.GetComponent<UnityEngine.AI.NavMeshAgent>();
        return agent != null ? agent.areaMask : NavMesh.AllAreas;
    }
}

internal static class SensorPresetExamples
{
    [MenuItem("Assets/Create/NightShift/Create Example Sensor Presets")]
    private static void CreateExamples()
    {
        const string folder = "Assets/GuardSensorPresets";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "GuardSensorPresets");

        CreatePreset(folder, "Rookie", 65f, 5f, 4f, 0.3f, 0.8f);
        CreatePreset(folder, "Veteran", 120f, 12f, 12f, 0.1f, 2f);
        CreatePreset(folder, "Camera", 90f, 10f, 0f, 0.15f, 1.5f, false);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Created Rookie, Veteran, and Camera sensor presets in Assets/GuardSensorPresets.");
    }

    private static void CreatePreset(string folder, string presetName, float fov, float sight, float hearing,
        float interval, float memory, bool perceptionEnabled = true)
    {
        string path = $"{folder}/{presetName}.asset";
        if (AssetDatabase.LoadAssetAtPath<SensorPreset>(path) != null) return;

        SensorPreset preset = ScriptableObject.CreateInstance<SensorPreset>();
        preset.name = presetName;
        preset.fieldOfView = fov;
        preset.sightRange = sight;
        preset.hearingRadius = hearing;
        preset.senseInterval = interval;
        preset.sightMemory = memory;
        preset.perceptionEnabled = perceptionEnabled;
        AssetDatabase.CreateAsset(preset, path);
    }
}
