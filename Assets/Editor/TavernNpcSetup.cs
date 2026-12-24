#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Меню для быстрой замены персонажей у NPC из сцены на моделей из
/// пакета Hodaart Low Poly Character Collection 3.
/// Меню: CardWars -> Tavern NPCs -> Replace Characters With Hodaart.
/// </summary>
public static class TavernNpcSetup
{
    private const string PackRoot = "Assets/Hodaart/HodaartLowPolyCharacterCollection3";
    private const string ControllerPath = "Assets/Characters/Animations/TavernNPC.controller";

    [MenuItem("CardWars/Tavern NPCs/Replace Characters With Hodaart")]
    public static void SetupHodaartCharacters()
    {
        // Во время Play Mode изменения сцены не сохраняются, а Undo/SceneManager
        // кидают исключения — поэтому просто просим выйти из Play Mode.
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Tavern NPC",
                "Выйди из Play Mode (кнопка Play должна быть выключена) и запусти меню ещё раз.\n" +
                "Изменения сцены во время Play Mode не сохраняются.", "OK");
            return;
        }

        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (controller == null)
        {
            EditorUtility.DisplayDialog("Tavern NPC", "Не найден контроллер:\n" + ControllerPath, "OK");
            return;
        }

        var prefabs = new List<GameObject>();
        for (int i = 1; i <= 10; i++)
        {
            var path = $"{PackRoot}/Prefabs/Character {i:00}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                prefabs.Add(prefab);
        }

        if (prefabs.Count == 0)
        {
            EditorUtility.DisplayDialog("Tavern NPC", "Не найдены префабы в " + PackRoot + "/Prefabs", "OK");
            return;
        }

        var npcs = Object.FindObjectsByType<NPCMove>(FindObjectsInactive.Include)
            .Select(n => n.gameObject)
            .Distinct()
            .OrderBy(g => g.name)
            .ToList();

        foreach (var animation in Object.FindObjectsByType<NPCAnimation>(FindObjectsInactive.Include))
        {
            if (!npcs.Contains(animation.gameObject))
                npcs.Add(animation.gameObject);
        }

        if (npcs.Count == 0)
        {
            EditorUtility.DisplayDialog("Tavern NPC", "В открытой сцене нет объектов с NPCMove или NPCAnimation.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Replace Characters With Hodaart");
        int undoGroup = Undo.GetCurrentGroup();

        for (int i = 0; i < npcs.Count; i++)
        {
            var root = npcs[i];
            Undo.RegisterCompleteObjectUndo(root, "Setup Tavern NPC");

            // Удаляем старую модель (в том числе сломанный missing prefab).
            for (int c = root.transform.childCount - 1; c >= 0; c--)
                Undo.DestroyObjectImmediate(root.transform.GetChild(c).gameObject);

            var prefab = prefabs[i % prefabs.Count];
            var character = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            character.name = prefab.name;
            character.transform.localPosition = Vector3.zero;
            character.transform.localRotation = Quaternion.identity;
            character.transform.localScale = Vector3.one;
            PrefabUtility.RecordPrefabInstancePropertyModifications(character.transform);

            var animator = character.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            }
            else
            {
                Debug.LogWarning($"[TavernNpcSetup] У префаба {prefab.name} нет Animator.", prefab);
            }

            var agent = root.GetComponent<NavMeshAgent>();
            if (agent == null)
                Undo.AddComponent<NavMeshAgent>(root);

            var move = root.GetComponent<NPCMove>();
            if (move == null)
                move = Undo.AddComponent<NPCMove>(root);
            Undo.RecordObject(move, "Setup Tavern NPC");
            // Больше паузы, чтобы NPC успевал постоять и оглядеться.
            move.minWait = 3f;
            move.maxWait = 7f;
            EditorUtility.SetDirty(move);

            var npcAnimation = root.GetComponent<NPCAnimation>();
            if (npcAnimation == null)
                npcAnimation = Undo.AddComponent<NPCAnimation>(root);

            var so = new SerializedObject(npcAnimation);
            SetFloat(so, "walkAnimationSpeed", 1f);
            SetFloat(so, "movingThreshold", 0.1f);
            SetBool(so, "lookAround", true);
            SetFloat(so, "lookYaw", 50f);
            SetFloat(so, "lookTurnSpeed", 110f);
            SetFloat(so, "lookDelayMin", 1f);
            SetFloat(so, "lookDelayMax", 2.5f);
            SetFloat(so, "lookTorsoShare", 0.25f);
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(root);
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        Undo.CollapseUndoOperations(undoGroup);
        Selection.objects = npcs.Cast<Object>().ToArray();
        Debug.Log($"[TavernNpcSetup] Готово: {npcs.Count} NPC. Персонажи: " +
                  string.Join(", ", npcs.Select((n, i) => n.name + " -> " + prefabs[i % prefabs.Count].name)) +
                  ". Сохрани сцену (Ctrl+S).");
    }

    private static void SetFloat(SerializedObject so, string propertyName, float value)
    {
        var p = so.FindProperty(propertyName);
        if (p != null)
            p.floatValue = value;
    }

    private static void SetBool(SerializedObject so, string propertyName, bool value)
    {
        var p = so.FindProperty(propertyName);
        if (p != null)
            p.boolValue = value;
    }
}
#endif
