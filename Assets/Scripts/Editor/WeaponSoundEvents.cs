using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Weapon animation sound events.
///
/// 1) Installs 'PlayWeaponSound' animation events into the demo weapon models' import settings
///    (M4 and Mark 23), timed from the animation curves (magazine / bolt / slide bones):
///      Draw, Holster, ReloadStart, MagOut, MagIn, BoltRelease, SlideRelease, Rattle.
///    Runs once automatically if a model has no such events yet; never overwrites your own edits.
///    Menu: Tools > FPS > Weapon Audio > Reinstall Default Sound Events (replaces the PlayWeaponSound events).
///    You can move / add events in the model's Inspector > Animation tab > Events.
///
/// 2) Adds every key used by a weapon's animations to its WeaponData "Animation Sounds" list, so adding
///    sounds is just dragging clips into the right slot.
/// </summary>
[InitializeOnLoad]
public static class WeaponSoundEvents
{
    public const string FunctionName = nameof(WeaponAnimationEvents.PlayWeaponSound);

    private readonly struct Cue
    {
        public readonly string Clip;
        public readonly float Frame; // frames from the clip start (30 fps source)
        public readonly string Key;
        public Cue(string clip, float frame, string key) { Clip = clip; Frame = frame; Key = key; }
    }

    // Timings read from the bone curves of each FBX (frame where the magazine leaves / seats, bolt moves...).
    private static readonly Dictionary<string, Cue[]> Presets = new Dictionary<string, Cue[]>
    {
        // Assets/Models/m4-fps-weapon-animations-pack-v1/source/M4.fbx
        ["a00f728937578fe4881e7ddb7e44ead6"] = new[]
        {
            new Cue("Draw", 1, "Draw"), new Cue("Draw", 13, "Rattle"),
            new Cue("Holster", 1, "Holster"),
            new Cue("Reload", 2, "ReloadStart"), new Cue("Reload", 26, "MagOut"),
            new Cue("Reload", 60, "MagIn"), new Cue("Reload", 76, "Rattle"),
            new Cue("Reload_Empty", 2, "ReloadStart"), new Cue("Reload_Empty", 27, "MagOut"),
            new Cue("Reload_Empty", 61, "MagIn"), new Cue("Reload_Empty", 79, "BoltRelease"),
            new Cue("Reload_Empty", 88, "Rattle"),
        },
        // Assets/Models/mark-23-animated-free/source/Mark23.fbx
        ["07336ce0ac103ac42a7cf452df4a194b"] = new[]
        {
            new Cue("Draw", 1, "Draw"), new Cue("Draw", 12, "Rattle"),
            new Cue("Hide", 1, "Holster"),
            new Cue("Reload", 2, "ReloadStart"), new Cue("Reload", 17, "MagOut"),
            new Cue("Reload", 68, "MagIn"), new Cue("Reload", 93, "SlideRelease"),
        },
    };

    private const string SessionKey = "FPS.WeaponSoundEvents.AutoChecked";

    static WeaponSoundEvents()
    {
        if (SessionState.GetBool(SessionKey, false)) return;
        SessionState.SetBool(SessionKey, true);
        EditorApplication.delayCall += AutoInstall;
    }

    private static void AutoInstall()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        int installed = InstallAll(overwrite: false);
        if (installed > 0)
            Debug.Log($"[Weapon Audio] Added PlayWeaponSound animation events to {installed} weapon model(s). " +
                      "Drop your clips into each WeaponData > Animation Sounds.");
    }

    [MenuItem("Tools/FPS/Weapon Audio/Reinstall Default Sound Events", priority = 40)]
    private static void ReinstallMenu()
    {
        if (!EditorUtility.DisplayDialog("Weapon Audio",
                "Replace the PlayWeaponSound events of the demo weapon models with the default ones?\n" +
                "Other animation events are kept.", "Replace", "Cancel")) return;
        int installed = InstallAll(overwrite: true);
        Debug.Log($"[Weapon Audio] Default sound events installed on {installed} model(s).");
    }

    [MenuItem("Tools/FPS/Weapon Audio/Add Sound Keys To All Weapons", priority = 41)]
    private static void SyncAllMenu()
    {
        int changed = SyncAllWeaponData();
        Debug.Log($"[Weapon Audio] Sound keys synced ({changed} WeaponData asset(s) updated).");
    }

    // ------------------------------------------------------------------ Install

    private static int InstallAll(bool overwrite)
    {
        int installed = 0;
        foreach (KeyValuePair<string, Cue[]> preset in Presets)
        {
            string path = AssetDatabase.GUIDToAssetPath(preset.Key);
            if (string.IsNullOrEmpty(path)) continue;
            if (Install(path, preset.Value, overwrite)) installed++;
        }
        if (installed > 0) SyncAllWeaponData();
        return installed;
    }

    private static bool Install(string modelPath, Cue[] cues, bool overwrite)
    {
        if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter importer)) return false;

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
        if (clips == null || clips.Length == 0) return false;

        bool hasOurs = clips.Any(c => c.events != null && c.events.Any(e => e.functionName == FunctionName));
        if (hasOurs && !overwrite) return false;

        // Remember which controller states use this model's clips, to re-link them if a reimport breaks a reference.
        List<(AnimatorState state, string clipName)> users = FindStatesUsing(modelPath);

        bool changed = false;
        foreach (ModelImporterClipAnimation clip in clips)
        {
            Cue[] clipCues = cues.Where(c => c.Clip == clip.name).ToArray();
            if (clipCues.Length == 0) continue;

            float frames = Mathf.Max(1f, clip.lastFrame - clip.firstFrame);
            var events = new List<AnimationEvent>();
            if (clip.events != null) events.AddRange(clip.events.Where(e => e.functionName != FunctionName));
            foreach (Cue cue in clipCues)
            {
                events.Add(new AnimationEvent
                {
                    functionName = FunctionName,
                    stringParameter = cue.Key,
                    time = Mathf.Clamp01(cue.Frame / frames) // import settings use normalized time
                });
            }
            clip.events = events.OrderBy(e => e.time).ToArray();
            changed = true;
        }
        if (!changed) return false;

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        RelinkStates(modelPath, users);
        return true;
    }

    private static List<(AnimatorState, string)> FindStatesUsing(string modelPath)
    {
        var result = new List<(AnimatorState, string)>();
        foreach (string guid in AssetDatabase.FindAssets("t:AnimatorController"))
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(guid));
            if (controller == null) continue;
            foreach (AnimatorState state in AllStates(controller))
                if (state.motion is AnimationClip clip && AssetDatabase.GetAssetPath(clip) == modelPath)
                    result.Add((state, clip.name));
        }
        return result;
    }

    private static void RelinkStates(string modelPath, List<(AnimatorState state, string clipName)> users)
    {
        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
                                             .Where(c => !c.name.StartsWith("__preview__")).ToArray();
        foreach ((AnimatorState state, string clipName) in users)
        {
            if (state == null || state.motion != null) continue;
            AnimationClip clip = clips.FirstOrDefault(c => c.name == clipName);
            if (clip == null) continue;
            state.motion = clip;
            EditorUtility.SetDirty(state);
            Debug.Log($"[Weapon Audio] Re-linked state '{state.name}' to clip '{clipName}'.");
        }
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ WeaponData keys

    /// <summary>Adds missing keys used by the weapon's animations. Returns true if the asset changed.</summary>
    public static bool SyncKeys(WeaponData data)
    {
        if (data == null) return false;
        if (data.animationSounds == null) data.animationSounds = new List<WeaponSoundCue>();

        bool changed = false;
        foreach (string key in KeysUsedBy(data).Keys)
        {
            if (data.GetSoundCue(key) != null) continue;
            if (!changed) Undo.RecordObject(data, "Add Weapon Sound Keys");
            data.animationSounds.Add(new WeaponSoundCue(key));
            changed = true;
        }
        if (changed) EditorUtility.SetDirty(data);
        return changed;
    }

    /// <summary>Sound keys used by the weapon's animator clips, with "clip @ time" descriptions.</summary>
    public static SortedDictionary<string, List<string>> KeysUsedBy(WeaponData data)
    {
        var keys = new SortedDictionary<string, List<string>>();
        Animator animator = data != null && data.viewModelPrefab != null
            ? (data.viewModelPrefab.Animator != null ? data.viewModelPrefab.Animator
                                                    : data.viewModelPrefab.GetComponentInChildren<Animator>(true))
            : null;
        RuntimeAnimatorController controller = animator != null ? animator.runtimeAnimatorController : null;
        if (controller == null) return keys;

        foreach (AnimationClip clip in controller.animationClips.Distinct())
        {
            if (clip == null) continue;
            foreach (AnimationEvent e in AnimationUtility.GetAnimationEvents(clip))
            {
                if (e.functionName != FunctionName || string.IsNullOrEmpty(e.stringParameter)) continue;
                if (!keys.TryGetValue(e.stringParameter, out List<string> uses))
                    keys[e.stringParameter] = uses = new List<string>();
                uses.Add($"{clip.name} @ {e.time:0.00}s");
            }
        }
        return keys;
    }

    private static int SyncAllWeaponData()
    {
        int changed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:WeaponData"))
        {
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>(AssetDatabase.GUIDToAssetPath(guid));
            if (SyncKeys(data)) changed++;
        }
        if (changed > 0) AssetDatabase.SaveAssets();
        return changed;
    }

    private static IEnumerable<AnimatorState> AllStates(AnimatorController controller)
    {
        foreach (AnimatorControllerLayer layer in controller.layers)
            foreach (AnimatorState s in AllStates(layer.stateMachine))
                yield return s;
    }

    private static IEnumerable<AnimatorState> AllStates(AnimatorStateMachine machine)
    {
        if (machine == null) yield break;
        foreach (ChildAnimatorState child in machine.states) yield return child.state;
        foreach (ChildAnimatorStateMachine sub in machine.stateMachines)
            foreach (AnimatorState s in AllStates(sub.stateMachine))
                yield return s;
    }
}
