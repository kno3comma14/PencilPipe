// Save as Assets/PencilPipe/Scripts/PencilPipeProcessor.cs
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Diagnostics;
using UnityEngine.InputSystem;

public class PencilPipeProcessor : AssetPostprocessor
{
    
    
    private static bool HasAnimation(string blendPath, string blenderExe)
    {
        string pythonCmd = @"
import bpy

# 1. Check traditional 3D/Transform actions
has_actions = any(len(a.fcurves) > 0 for a in bpy.data.actions)

# 2. Check internal Grease Pencil frame-by-frame data
has_gp_frames = False
for gp in bpy.data.grease_pencils:
    for layer in gp.layers:
        if len(layer.frames) > 1: # More than 1 frame usually indicates animation
            has_gp_frames = True
            break

# Final validation
print('ANIM_FOUND' if (has_actions or has_gp_frames) else 'STATIC')";
        
        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = blenderExe,
            Arguments = $"-b \"{blendPath}\" --python-expr \"{pythonCmd}\"",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using (Process process = Process.Start(startInfo))
        {
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return output.Contains("ANIM_FOUND");
        }
    }

    private static string SelectRenderTempPath(PencilPipeSettings settings)
    {
        string result = "";
        bool valueSolved = false;

        if (!valueSolved && !string.IsNullOrEmpty(settings.customBlenderCachePath))
        {
            result = settings.customBlenderCachePath;
            valueSolved = true;
        } 
            
        if (!valueSolved && !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("PENCILPIPE_CACHE")))
        {
            string studioPath = System.Environment.GetEnvironmentVariable("PENCILPIPE_CACHE");
            result = studioPath;
            valueSolved = true;
        }

        if (!valueSolved)
        {
            result = Path.Combine(Path.GetTempPath(), "PencilPipe_Cache");
            valueSolved = true;
        }
        
        return result;
    }

    private static void RunBlenderRender(string assetPath, PencilPipeSettings settings)
    {
        string fullBlendPath = Path.GetFullPath(assetPath);
        string renderTempPath = SelectRenderTempPath(settings);
        string outputDir = Path.GetFullPath(settings.pngOutputFolder);

        if (!Directory.Exists(outputDir)) Directory.CreateDirectory(outputDir);

        string arguments = $"-b \"{fullBlendPath}\" -o \"{renderTempPath}/frame_####\" -a";

        Process blender_process = new Process();
        
        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = settings.blenderExecutablePath,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        blender_process.StartInfo = startInfo;

        blender_process.Start();

        EditorApplication.update += () =>
        {
            if (blender_process.HasExited)
            {
                string assetFileName = Path.GetFileNameWithoutExtension(assetPath);
                string targetFolder = Path.Combine(outputDir, assetFileName);

                if (!Directory.Exists(targetFolder)) Directory.CreateDirectory(targetFolder);

                EditorUtility.ClearProgressBar();
                EditorApplication.update -= EditorApplication.update;
                UnityEngine.Debug.Log("<color=green>PencilPipe: Render Success to temp folder. Copying to output folder.</color>");
                
                string[] files = Directory.GetFiles(renderTempPath);
                AssetDatabase.StartAssetEditing();
                foreach (string file in files)
                {
                    string fileName = Path.GetFileName(file);
                    string outputFilePath = Path.Combine(targetFolder, fileName);
                    if (File.Exists(outputFilePath)) File.Delete(outputFilePath);
                    File.Move(file, outputFilePath);
                    UnityEngine.Debug.Log($"PencilPipe: Copied {file} to {outputFilePath}");
                }
                AssetDatabase.StopAssetEditing();
                AssetDatabase.ImportAsset(Path.Combine(settings.pngOutputFolder, assetFileName));
                PencilPipeAnimationBuilder.BuildAnimation(targetFolder, assetFileName, settings);
            } 
            else 
            {     
                EditorUtility.DisplayProgressBar("PencilPipe", "PencilPipe: Rendering in Blender", blender_process.BasePriority / 100f);
            }
            
        };
    }
    
    static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        PencilPipeSettings settings = AssetDatabase.LoadAssetAtPath<PencilPipeSettings>("Assets/PencilPipe/PencilPipeSettings.asset");
        
        if (settings == null) {
            UnityEngine.Debug.LogWarning("PencilPipe: Settings file not found at Assets/PencilPipe/PencilPipeSettings.asset");
            return;
        }

        foreach (string str in importedAssets)
        {
            string fullBlendPath = Path.GetFullPath(str);
            bool hasAnimation = HasAnimation(fullBlendPath, settings.blenderExecutablePath);
            if (str.ToLower().EndsWith(".blend") && hasAnimation)
            {
                UnityEngine.Debug.Log($"PencilPipe: Processing {str} using path {settings.blenderExecutablePath}");
                RunBlenderRender(str, settings);
            }
        }
    }
}
