// 定制技能资源的检查器，支持添加、移动和移除效果。
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SkillData))]
public class SkillDataEditor : Editor
{
    SerializedProperty effectsProperty;

    void OnEnable()
    {
        effectsProperty = serializedObject.FindProperty("effects");
    }

    // 主要调用：BattleDataMigrationUtility.MigrateSkill()、SkillEffectData.GetSummary()。
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "effects");
        serializedObject.ApplyModifiedProperties();

        SkillData skill = (SkillData)target;
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Effect Pipeline", EditorStyles.boldLabel);
        if (!skill.HasEffectPipeline)
        {
            EditorGUILayout.HelpBox("No configured effects. Runtime uses legacy fields until migration.", MessageType.Info);
            if (GUILayout.Button("Migrate This Skill"))
            {
                BattleDataMigrationUtility.MigrateSkill(skill);
                AssetDatabase.SaveAssets();
            }
        }

        for (int i = 0; i < effectsProperty.arraySize; i++)
        {
            SerializedProperty element = effectsProperty.GetArrayElementAtIndex(i);
            SkillEffectData effect = element.objectReferenceValue as SkillEffectData;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(i + ". " + (effect == null ? "Missing Effect" : effect.GetSummary()), EditorStyles.boldLabel);
            GUI.enabled = i > 0;
            if (GUILayout.Button("Up", GUILayout.Width(42f))) Move(skill, i, i - 1);
            GUI.enabled = i < effectsProperty.arraySize - 1;
            if (GUILayout.Button("Down", GUILayout.Width(48f))) Move(skill, i, i + 1);
            GUI.enabled = effect != null;
            if (GUILayout.Button("Copy", GUILayout.Width(46f))) BattleDataMigrationUtility.DuplicateEffect(skill, effect);
            if (GUILayout.Button("Remove", GUILayout.Width(62f)) && EditorUtility.DisplayDialog("Remove Effect", "Delete this effect sub-asset?", "Delete", "Cancel"))
            {
                BattleDataMigrationUtility.RemoveEffect(skill, effect);
                GUIUtility.ExitGUI();
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();

            if (effect != null)
            {
                Editor effectEditor = CreateEditor(effect);
                effectEditor.OnInspectorGUI();
                DestroyImmediate(effectEditor);
            }
            EditorGUILayout.EndVertical();
        }

        if (GUILayout.Button("Add Effect"))
        {
            ShowAddMenu(skill);
        }
    }

    static void Move(SkillData skill, int from, int to)
    {
        Undo.RecordObject(skill, "Reorder Skill Effect");
        SkillEffectData value = skill.effects[from];
        skill.effects.RemoveAt(from);
        skill.effects.Insert(to, value);
        EditorUtility.SetDirty(skill);
    }

    static void ShowAddMenu(SkillData skill)
    {
        GenericMenu menu = new GenericMenu();
        menu.AddItem(new GUIContent("Damage"), false, () => Add<DamageEffectData>(skill, "Damage"));
        menu.AddItem(new GUIContent("Heal"), false, () => Add<HealEffectData>(skill, "Heal"));
        menu.AddItem(new GUIContent("Apply Buff"), false, () => Add<ApplyBuffEffectData>(skill, "Buff"));
        menu.AddItem(new GUIContent("Dispel"), false, () => Add<DispelEffectData>(skill, "Dispel"));
        menu.AddItem(new GUIContent("Shield"), false, () => Add<ShieldEffectData>(skill, "Shield"));
        menu.AddItem(new GUIContent("Turn Progress"), false, () => Add<TurnProgressEffectData>(skill, "TurnProgress"));
        menu.AddItem(new GUIContent("Speed"), false, () => Add<SpeedModifierEffectData>(skill, "Speed"));
        menu.ShowAsContext();
    }

    // 主要调用：BattleDataMigrationUtility.AddEffect()。
    static void Add<T>(SkillData skill, string suffix) where T : SkillEffectData
    {
        BattleDataMigrationUtility.AddEffect<T>(skill, suffix);
        AssetDatabase.SaveAssets();
        Selection.activeObject = skill;
    }
}
