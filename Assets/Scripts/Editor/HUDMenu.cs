using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Tools > FPS > Add HUD To Scene: a GameHUD object you can customise (theme, sounds, objective).</summary>
public static class HUDMenu
{
    [MenuItem("Tools/FPS/Add HUD To Scene", priority = 10)]
    private static void AddHud()
    {
        GameHUD existing = Object.FindAnyObjectByType<GameHUD>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            EditorGUIUtility.PingObject(existing);
            return;
        }

        var go = new GameObject("HUD");
        Undo.RegisterCreatedObjectUndo(go, "Add HUD");
        go.AddComponent<GameHUD>();

        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player != null && player.GetComponent<PlayerHealth>() == null)
            Undo.AddComponent<PlayerHealth>(player.gameObject);

        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log("[HUD] HUD added. It builds itself when you press Play. Save the scene.", go);
    }
}
