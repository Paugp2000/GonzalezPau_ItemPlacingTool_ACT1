using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public class ItemPlacingTool : EditorWindow
{
    private static ItemPlacingTool window;
    private GameObject activePrefab;
    private Transform parentObject;
    private List<GameObject> spawnedObjects = new List<GameObject>();
    private GameObject lastSpawned;
    private bool isDragging = false;
    private Vector3 dragStartPos;
    private Quaternion dragStartRotation;

    [MenuItem("Tools/Prefab Placement Tool")]
    public static void ShowWindow()
    {
        window = GetWindow<ItemPlacingTool>("Prefab Placer");
        window.Show();
    }

    static ItemPlacingTool()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        Selection.selectionChanged += Repaint;
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        Selection.selectionChanged -= Repaint;
    }

    void OnGUI()
    {
        GUILayout.Label("Prefab Placement Tool", EditorStyles.boldLabel);

        // Selector de prefab
        activePrefab = (GameObject)EditorGUILayout.ObjectField("Prefab Actiu", activePrefab, typeof(GameObject), false);

        // Selector de parent
        parentObject = (Transform)EditorGUILayout.ObjectField("Parent Object", parentObject, typeof(Transform), true);

        GUILayout.Space(10);

        if (GUILayout.Button("Clear All Spawned", GUILayout.Height(30)))
        {
            ClearAllSpawned();
        }

        GUILayout.Space(5);

        EditorGUILayout.LabelField("Controls:");
        EditorGUILayout.LabelField("- Click esquerre: Col·locar prefab");
        EditorGUILayout.LabelField("- Drag: Rotar últim prefab");
        EditorGUILayout.LabelField("- Ctrl+Z: Desfer");
    }

    private static void OnSceneGUI(SceneView sceneView)
    {
        if (window == null || !window.activePrefab) return;

        Event e = Event.current;
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            // Click per col·locar
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                Undo.RecordObjects(window.spawnedObjects.ToArray(), "Place Prefab");
                window.PlacePrefab(hit.point);
                e.Use();
            }

            // Drag per rotar
            if (window.lastSpawned != null)
            {
                if (e.type == EventType.MouseDrag && e.button == 0)
                {
                    window.RotateLastPrefab(e.mousePosition);
                    SceneView.RepaintAll();
                }
                else if (e.type == EventType.MouseUp && e.button == 0)
                {
                    window.isDragging = false;
                    EditorUtility.SetDirty(window.lastSpawned);
                }
            }
        }

        // Visualització del punt de col·locació
        if (Physics.Raycast(ray, out hit))
        {
            Handles.color = Color.yellow;
            Handles.DrawWireDisc(hit.point, hit.normal, 0.5f);
            Handles.DrawLine(hit.point, hit.point + hit.normal * 2f);
        }
    }

    void PlacePrefab(Vector3 position)
    {
        if (!activePrefab) return;

        GameObject newInstance = (GameObject)PrefabUtility.InstantiatePrefab(activePrefab, parentObject);
        newInstance.transform.position = position;
        newInstance.transform.rotation = Quaternion.LookRotation(Vector3.up, GetSurfaceNormal(position));

        spawnedObjects.Add(newInstance);
        lastSpawned = newInstance;
        isDragging = true;

        EditorUtility.SetDirty(newInstance);
        Undo.RegisterCreatedObjectUndo(newInstance, "Place Prefab");
    }

    void RotateLastPrefab(Vector2 mousePos)
    {
        if (!lastSpawned || !isDragging) return;

        Ray ray = HandleUtility.GUIPointToWorldRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            Vector3 surfaceNormal = GetSurfaceNormal(hit.point);
            float angle = Vector3.SignedAngle(Vector3.forward, hit.point - lastSpawned.transform.position, surfaceNormal);
            lastSpawned.transform.rotation = Quaternion.LookRotation(Vector3.forward, surfaceNormal) * Quaternion.Euler(0, angle, 0);
        }
    }

    Vector3 GetSurfaceNormal(Vector3 position)
    {
        RaycastHit hit;
        Ray ray = new Ray(position + Vector3.up * 100, Vector3.down);
        if (Physics.Raycast(ray, out hit, 200f))
        {
            return hit.normal;
        }
        return Vector3.up;
    }

    void ClearAllSpawned()
    {
        Undo.RecordObjects(spawnedObjects.ToArray(), "Clear Spawned Prefabs");
        for (int i = spawnedObjects.Count - 1; i >= 0; i--)
        {
            if (spawnedObjects[i] != null)
                Undo.DestroyObjectImmediate(spawnedObjects[i]);
        }
        spawnedObjects.Clear();
        lastSpawned = null;
    }

    void OnDestroy()
    {
        ClearAllSpawned();
    }
}
