// Save as Assets/PencilPipe/Scripts/PencilPipeSettings.cs
using UnityEngine;

// This stays in a NORMAL folder so the Processor can see it
public class PencilPipeSettings : ScriptableObject
{
    public string blenderExecutablePath = @"";
    public string pngOutputFolder = @"Renders";
    public string animationClipFolder = @"Animations";
    public string animationClipName = "AnimationClipName";
    public string customBlenderCachePath = @"Cache";    
    public int frameRate = 24;
}
