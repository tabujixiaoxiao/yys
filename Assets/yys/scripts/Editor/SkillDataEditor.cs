// 定制技能资源的检查器，支持添加、移动和移除效果。
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SkillData))]
public class SkillDataEditor : Editor
{
    // 编辑器通过此序列化属性修改技能效果列表。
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

        // skill：本次使用的技能配置，决定消耗、目标和要执行的效果。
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

        // i：本轮遍历的下标。
        for (int i = 0; i < effectsProperty.arraySize; i++)
        {
            // element：当前编辑的列表元素。
            SerializedProperty element = effectsProperty.GetArrayElementAtIndex(i);
            // effect：当前要解析或记录的单项效果。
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
                // effectEditor：绘制单项效果配置的编辑器。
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
        // value：本次操作携带的数值，含义由所属事件或配置决定。
        SkillEffectData value = skill.effects[from];
        skill.effects.RemoveAt(from);
        skill.effects.Insert(to, value);
        EditorUtility.SetDirty(skill);
    }

    static void ShowAddMenu(SkillData skill)
    {
        // menu：用于选择效果类型的菜单。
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
