using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Saves the Game view as a PNG for the store. Editor only, so it is never part of a build.</summary>
public static class ScreenshotTool
{
    private const string Folder = "Screenshots"; // next to Assets

    [MenuItem("Tools/Pyramid Stacker/Take Screenshot")]
    private static void Take()
    {
        Directory.CreateDirectory(Folder);
        string path = Path.Combine(Folder, "shot-" + DateTime.Now.ToString("HHmmss") + ".png");
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("Screenshot saved to " + path + " (" + Screen.width + " x " + Screen.height + ")");
    }

    [MenuItem("Tools/Pyramid Stacker/Take Screenshot", true)]
    private static bool CanTake()
    {
        return Application.isPlaying;
    }
}
