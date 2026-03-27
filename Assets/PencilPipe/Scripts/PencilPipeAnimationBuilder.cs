using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using System.Collections.Generic;
using System.IO;

public static class PencilPipeAnimationBuilder
{
    public static void BuildAnimation(string folderPath, string animName, PencilPipeSettings settings)
    {
        string[] fileEntries = Directory.GetFiles(folderPath, "*.png");
        if (fileEntries.Length == 0) return;

        List<Sprite> sprites = new List<Sprite>();
        foreach (string filePath in fileEntries)
        {
            string assetPath = "Assets" + filePath.Replace(Application.dataPath, "").Replace('\\', '/');
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (s != null) sprites.Add(s);
        }

        AnimationClip clip = new AnimationClip();
        clip.frameRate = settings.frameRate;

        EditorCurveBinding spriteBinding = new EditorCurveBinding();
        spriteBinding.type = typeof(SpriteRenderer);
        spriteBinding.path = ""; // Target the root object
        spriteBinding.propertyName = "m_Sprite";

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Count];

        for (int i = 0; i < sprites.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe();
            keyframes[i].time = i / clip.frameRate;
            keyframes[i].value = sprites[i];
        }

        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyframes);

        string savePath = "Assets/Animations/" + animName + ".anim";
        if (!Directory.Exists("Assets/Animations")) 
            Directory.CreateDirectory("Assets/Animations");
            
        AssetDatabase.CreateAsset(clip, savePath);

        string controllerPath = "Assets/Animations/" + animName + "_Controller.controller";
        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var state = controller.layers[0].stateMachine.AddState("Default_State", new Vector3(200, 0, 0));
        state.motion = clip;


        AssetDatabase.SaveAssets();
        Debug.Log($"<color=green>PencilPipe: Created Clip and Controller for {animName}!</color>");
    }
}
