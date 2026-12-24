#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// The Boss@Sitting Clap.fbx иногда импортируется без клипа Sitting Clap
/// (настройки Animation не были применены). Этот скрипт один раз
/// восстанавливает клип и назначает его состоянию Clap в BossSit.controller.
/// </summary>
public static class BossClapFixer
{
    private const string ClapPath = "Assets/Characters/TheBoss/The Boss@Sitting Clap.fbx";
    private const string ControllerPath = "Assets/Characters/TheBoss/BossSit.controller";
    private const string ClipName = "Sitting Clap";
    private const string TakeName = "mixamo.com";
    private const int LastFrame = 195;
    private const string SessionKey = "CardWars.BossClapFixer.AutoFixAttempted";

    private static bool pendingAutoFix;

    [InitializeOnLoadMethod]
    private static void QueueAutoFix()
    {
        if (SessionState.GetBool(SessionKey, false))
            return;
        if (pendingAutoFix)
            return;

        pendingAutoFix = true;
        EditorApplication.update += WaitForEditMode;
    }

    private static void WaitForEditMode()
    {
        if (!pendingAutoFix)
        {
            EditorApplication.update -= WaitForEditMode;
            return;
        }

        // Не трогаем ассеты, пока Unity в Play Mode.
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        pendingAutoFix = false;
        EditorApplication.update -= WaitForEditMode;
        SessionState.SetBool(SessionKey, true);
        FixClapClip(false);
    }

    [MenuItem("CardWars/Tavern NPCs/Fix Boss Clap Clip")]
    public static void FixClapClipFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Boss Clap",
                "Выйди из Play Mode и запусти пункт меню ещё раз.", "OK");
            return;
        }

        SessionState.SetBool(SessionKey, true);
        FixClapClip(true);
    }

    private static void FixClapClip(bool showDialog)
    {
        ModelImporter importer = AssetImporter.GetAtPath(ClapPath) as ModelImporter;
        if (importer == null)
        {
            if (showDialog)
                EditorUtility.DisplayDialog("Boss Clap", "Не найден файл:\n" + ClapPath, "OK");
            return;
        }

        bool clipMissing = importer.clipAnimations == null || importer.clipAnimations.Length == 0;
        if (clipMissing)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.clipAnimations = new[]
            {
                new ModelImporterClipAnimation
                {
                    name = ClipName,
                    takeName = TakeName,
                    firstFrame = 0,
                    lastFrame = LastFrame,
                    loopTime = false
                }
            };
            importer.SaveAndReimport();
        }

        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(ClapPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => c.name == ClipName);

        bool repairedController = false;
        if (clip != null)
        {
            AnimatorController controller =
                AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);

            if (controller != null && controller.layers != null && controller.layers.Length > 0)
            {
                AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
                ChildAnimatorState[] states = stateMachine.states;

                for (int i = 0; i < states.Length; i++)
                {
                    if (states[i].state.name != "Clap")
                        continue;

                    if (states[i].state.motion != clip)
                    {
                        states[i].state.motion = clip;
                        EditorUtility.SetDirty(controller);
                        AssetDatabase.SaveAssetIfDirty(controller);
                        repairedController = true;
                    }
                    break;
                }
            }
        }

        if (clipMissing || repairedController)
        {
            Debug.Log("[BossClapFixer] Клип Sitting Clap восстановлен и назначен состоянию Clap.", null);
            if (showDialog)
                EditorUtility.DisplayDialog("Boss Clap",
                    clip != null ? "Клип Sitting Clap восстановлен." : "Не удалось создать клип — проверь FBX.", "OK");
        }
        else if (showDialog)
        {
            EditorUtility.DisplayDialog("Boss Clap", "Клип уже на месте, ничего менять не нужно.", "OK");
        }
    }
}
#endif
