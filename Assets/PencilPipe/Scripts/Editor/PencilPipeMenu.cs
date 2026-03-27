// Save as Assets/PencilPipe/Scripts/Editor/PencilPipeMenu.cs
using UnityEngine;
using UnityEditor;

public class PencilPipeMenu 
{
    [MenuItem("Tools/PencilPipe/Create Settings")]
    public static void CreateSettings()
    {
        PencilPipeSettings asset = ScriptableObject.CreateInstance<PencilPipeSettings>();
        
        // Ensure the directory exists first
        if (!AssetDatabase.IsValidFolder("Assets/PencilPipe"))
            AssetDatabase.CreateFolder("Assets", "PencilPipe");

        AssetDatabase.CreateAsset(asset, "Assets/PencilPipe/PencilPipeSettings.asset");
        AssetDatabase.SaveAssets();
        
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = asset;
    }
}
