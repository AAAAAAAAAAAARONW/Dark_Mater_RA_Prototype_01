using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Journey NEW > Solar System > Planet Air for the Journey: in the open scene, every
/// planet with air (CelestialBody_NEW) keeps it showing while small - widened to at least
/// MinPixels at the limb (Air When Small) rather than hidden until the planet is 24 pixels in
/// radius - and the giants' hazes are thicker and glow more when backlit, as Cassini saw
/// Saturn's. Meant for PC_Journey (and Vizlab_Journey): it will not run in a scene with the
/// credits in it, which keep the planets as they are. Undoable; save the scene to keep it.
/// </summary>
public static class PlanetAirMenu_NEW
{
    const string MenuPath = "Tools/Journey NEW/Solar System/Planet Air for the Journey";
    const float MinPixels = 2.5f;

    [MenuItem(MenuPath)]
    static void Apply()
    {
        if (Object.FindObjectOfType<CreditsRoll_NEW>() != null)
        {
            Debug.LogWarning("Journey NEW: this scene has the credits in it; their planets are left as they are. " +
                             "Open PC_Journey and run it there.");
            return;
        }

        int count = 0;
        foreach (CelestialBody_NEW body in Object.FindObjectsOfType<CelestialBody_NEW>())
        {
            var so = new SerializedObject(body);
            if (!so.FindProperty("atmosphere").boolValue) continue;
            so.FindProperty("airMinPixels").floatValue = MinPixels;
            switch (body.BodyKind)
            {
                case CelestialBody_NEW.Kind.GasGiant:
                    so.FindProperty("airStrength").floatValue = 0.55f;
                    so.FindProperty("backlight").floatValue = 2f;
                    break;
                case CelestialBody_NEW.Kind.IceGiant:
                    so.FindProperty("airStrength").floatValue = 0.7f;
                    so.FindProperty("backlight").floatValue = 1.6f;
                    break;
            }
            so.ApplyModifiedProperties();
            count++;
        }

        if (count == 0)
        {
            Debug.LogWarning("Journey NEW: no planet with air in the open scene; nothing changed.");
            return;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Journey NEW: air widened to " + MinPixels + " px when small on " + count +
                  " planets, the giants' hazes thicker. Save the scene to keep it.");
    }

    [MenuItem(MenuPath, true)]
    static bool CanApply() => !EditorApplication.isPlaying;
}
