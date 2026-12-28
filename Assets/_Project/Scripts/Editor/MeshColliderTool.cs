
using UnityEngine;
using UnityEditor;

public class MeshColliderTool : EditorWindow
{
    [MenuItem("Tools/Collision/Mesh Collider Generator")]
    public static void ShowWindow()
    {
        GetWindow<MeshColliderTool>("Collider Generator");
    }

    private void OnGUI()
    {
        GUILayout.Label("Mesh Collider Generator", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "Selecciona un objeto raíz en el Hierarchy. " +
            "La herramienta agregará Mesh Colliders a sus hijos " +
            "que tengan Mesh Filter.",
            MessageType.Info
        );

        if (GUILayout.Button("GENERAR MESH COLLIDERS"))
        {
            GenerateColliders();
        }
    }

    private void GenerateColliders()
    {
        GameObject selected = Selection.activeGameObject;

        if (selected == null)
        {
            Debug.LogWarning("Selecciona primero un objeto.");
            return;
        }

        MeshFilter[] meshes =
            selected.GetComponentsInChildren<MeshFilter>(true);

        int generated = 0;

        foreach (MeshFilter meshFilter in meshes)
        {
            if (meshFilter.sharedMesh == null)
                continue;

            if (meshFilter.GetComponent<Collider>() != null)
                continue;

            Undo.AddComponent<MeshCollider>(meshFilter.gameObject);

            generated++;
        }

        Debug.Log(
            "Proceso completado. Mesh Colliders generados: " + generated
        );
    }
}
