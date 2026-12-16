// 提供战斗配置工作台，用于查找和查看不同类型的资源。
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class BattleDataWorkbench : EditorWindow
{
    enum Tab { Shikigami, Skills, Buffs, Passives, Validation }

    Tab tab;
    string search = string.Empty;
    Vector2 listScroll;
    Vector2 detailScroll;
    UnityEngine.Object selected;
    List<BattleDataIssue> issues = new List<BattleDataIssue>();

    [MenuItem("YYS/Battle Data/Workbench")]
    static void Open()
    {
        GetWindow<BattleDataWorkbench>("Battle Data Workbench");
    }

    // 主要调用：BattleDataValidator.ValidateAll()、BattleDataMigrationUtility.PreviewMigration()。
    void OnGUI()
    {
        tab = (Tab)GUILayout.Toolbar((int)tab, Enum.GetNames(typeof(Tab)));
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        search = GUILayout.TextField(search, GUI.skin.FindStyle("ToolbarSearchTextField"));
        if (GUILayout.Button("Validate", EditorStyles.toolbarButton, GUILayout.Width(70f)))
        {
            issues = BattleDataValidator.ValidateAll();
            tab = Tab.Validation;
        }
        if (GUILayout.Button("Preview Migration", EditorStyles.toolbarButton, GUILayout.Width(120f))) BattleDataMigrationUtility.PreviewMigration();
        if (GUILayout.Button("Migrate", EditorStyles.toolbarButton, GUILayout.Width(70f))) BattleDataMigrationUtility.MigrateAll(true);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        DrawList();
        DrawDetails();
        EditorGUILayout.EndHorizontal();
    }

    // 主要调用：BattleDataValidator.cs 中的 BattleDataIssue.ToString()。
    void DrawList()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(Mathf.Max(220f, position.width * 0.32f)));
        listScroll = EditorGUILayout.BeginScrollView(listScroll);
        if (tab == Tab.Validation)
        {
            for (int i = 0; i < issues.Count; i++)
            {
                BattleDataIssue issue = issues[i];
                if (!Matches(issue.Asset == null ? issue.Message : issue.Asset.name)) continue;
                if (GUILayout.Button(issue.ToString(), EditorStyles.miniButton)) selected = issue.Asset;
            }
        }
        else
        {
            foreach (UnityEngine.Object asset in GetAssetsForTab())
            {
                if (asset != null && Matches(asset.name) && GUILayout.Button(asset.name, selected == asset ? EditorStyles.miniButtonMid : EditorStyles.miniButton))
                {
                    selected = asset;
                }
            }
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    void DrawDetails()
    {
        EditorGUILayout.BeginVertical();
        detailScroll = EditorGUILayout.BeginScrollView(detailScroll);
        if (selected == null)
        {
            EditorGUILayout.HelpBox("Select an asset to inspect it.", MessageType.Info);
        }
        else
        {
            EditorGUILayout.ObjectField("Asset", selected, selected.GetType(), false);
            Editor editor = Editor.CreateEditor(selected);
            editor.OnInspectorGUI();
            DestroyImmediate(editor);
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    // 主要调用：BattleDataMigrationUtility.FindAssets()。
    IEnumerable<UnityEngine.Object> GetAssetsForTab()
    {
        if (tab == Tab.Shikigami) return BattleDataMigrationUtility.FindAssets<shikigamiDatas>();
        if (tab == Tab.Skills) return BattleDataMigrationUtility.FindAssets<SkillData>();
        if (tab == Tab.Buffs) return BattleDataMigrationUtility.FindAssets<BuffData>();
        return BattleDataMigrationUtility.FindAssets<PassiveData>();
    }

    bool Matches(string value)
    {
        return string.IsNullOrEmpty(search) || (!string.IsNullOrEmpty(value) && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
    }
}
