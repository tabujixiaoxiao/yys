// 在编辑器配置 Addressables 分组、构建资源并验证资源生命周期。
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

[InitializeOnLoad]
public static class AddressablesProjectSetup
{
    const string GameDataGroupName = "GameData";
    const string VisualGroupName = "BattleVisuals";
    const string GameDataLabel = "game-data";
    const string VisualLabel = "battle-visual";

    static AddressablesProjectSetup()
    {
        EditorApplication.delayCall += Configure;
    }

    [MenuItem("YYS/Addressables/Configure Project")]
    public static void Configure()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            settings = AssetDatabase.LoadAssetAtPath<AddressableAssetSettings>(
                AddressableAssetSettingsDefaultObject.DefaultAssetPath);
            if (settings == null)
            {
                settings = AddressableAssetSettings.Create(
                    "Assets/AddressableAssetsData",
                    "AddressableAssetSettings",
                    true,
                    true);
            }

            AddressableAssetSettingsDefaultObject.Settings = settings;
        }

        settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;

        settings.AddLabel(GameDataLabel);
        settings.AddLabel(VisualLabel);
        AddressableAssetGroup gameDataGroup = GetOrCreateGroup(settings, GameDataGroupName);
        AddressableAssetGroup visualGroup = GetOrCreateGroup(settings, VisualGroupName);

        AddFolderAssets(settings, gameDataGroup, "Assets/yys/GameData", GameDataLabel);
        AddReferencedVisuals(settings, visualGroup);
        AddFolderAssets(settings, visualGroup, "Assets/yys/BattleVisuals", VisualLabel);

        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Debug.Log("Addressables configured: GameData and BattleVisuals groups are ready.");
    }

    [MenuItem("YYS/Addressables/Build Player Content %&a")]
    public static void BuildPlayerContent()
    {
        Configure();
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            settings = AssetDatabase.LoadAssetAtPath<AddressableAssetSettings>(
                AddressableAssetSettingsDefaultObject.DefaultAssetPath);
        }
        if (settings == null)
        {
            Debug.LogError("Addressables build aborted: project settings are unavailable.");
            return;
        }

        var input = new AddressablesDataBuilderInput(settings);
        AddressablesPlayerBuildResult result =
            settings.ActivePlayerDataBuilder.BuildData<AddressablesPlayerBuildResult>(input);
        if (!string.IsNullOrEmpty(result.Error))
        {
            Debug.LogError("Addressables content build failed: " + result.Error);
            return;
        }

        AssetDatabase.Refresh();
        Debug.LogFormat("Addressables content built successfully in {0:F2}s.", result.Duration);
    }

    [MenuItem("YYS/Validation/Validate Addressables Lifecycle %&l")]
    public static async void ValidateLifecycle()
    {
        await ValidateLifecycleInternal();
    }

    public static void ValidateLifecycleBatch()
    {
        bool passed = ValidateLifecycleSynchronously();
        EditorApplication.Exit(passed ? 0 : 1);
    }

    // 主要调用：GameDataProvider.cs 中的 GameDataService.Release()、GameDataProvider.cs 中的 GameDataService.EnsureInitializedSync()。
    static bool ValidateLifecycleSynchronously()
    {
        GameDataService.Release();
        try
        {
            for (int i = 0; i < 10; i++)
            {
                if (!GameDataService.EnsureInitializedSync() ||
                    !GameDataService.IsReady ||
                    GameDataService.ActiveHandleCount != 2)
                {
                    throw new System.InvalidOperationException(
                        "Synchronous Addressables initialization failed at cycle " + (i + 1) +
                        ", handles=" + GameDataService.ActiveHandleCount + ".");
                }

                GameDataService.Release();
                if (GameDataService.ActiveHandleCount != 0)
                    throw new System.InvalidOperationException("Addressables handles leaked at cycle " + (i + 1) + ".");
            }

            Debug.Log("Addressables batch lifecycle validation passed: 10 initialize/release cycles, 0 leaked handles.");
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError("Addressables batch lifecycle validation failed: " + exception);
            return false;
        }
        finally
        {
            GameDataService.Release();
        }
    }

    // 主要调用：GameDataProvider.cs 中的 GameDataService.Release()、GameDataProvider.cs 中的 GameDataService.InitializeAsync()。
    static async Task<bool> ValidateLifecycleInternal()
    {
        GameDataService.Release();
        try
        {
            for (int i = 0; i < 10; i++)
            {
                await GameDataService.InitializeAsync();
                if (!GameDataService.IsReady || GameDataService.ActiveHandleCount != 2)
                    throw new System.InvalidOperationException("Addressables initialization failed at cycle " + (i + 1) +
                        ", handles=" + GameDataService.ActiveHandleCount + ".");
                GameDataService.Release();
                if (GameDataService.ActiveHandleCount != 0)
                    throw new System.InvalidOperationException("Addressables handles leaked at cycle " + (i + 1) + ".");
            }

            await GameDataService.InitializeAsync();
            Sprite missing = await GameDataService.LoadSpriteAsync("BattleVisuals/DefinitelyMissingSprite");
            if (missing != null || GameDataService.ActiveHandleCount != 2)
                throw new System.InvalidOperationException("Failed visual load leaked an Addressables handle.");
            Debug.Log("Addressables lifecycle validation passed: 10 initialize/release cycles, 0 leaked handles, failure fallback clean.");
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError("Addressables lifecycle validation failed: " + exception);
            return false;
        }
        finally
        {
            GameDataService.Release();
        }
    }

    static AddressableAssetGroup GetOrCreateGroup(AddressableAssetSettings settings, string name)
    {
        AddressableAssetGroup group = settings.FindGroup(name);
        if (group != null) return group;
        group = settings.CreateGroup(name, false, false, true, null,
            typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
        BundledAssetGroupSchema schema = group.GetSchema<BundledAssetGroupSchema>();
        if (schema != null)
        {
            schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
            schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
        }
        return group;
    }

    static void AddFolderAssets(
        AddressableAssetSettings settings,
        AddressableAssetGroup group,
        string root,
        string label)
    {
        if (!AssetDatabase.IsValidFolder(root)) return;
        string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { root });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (AssetDatabase.IsValidFolder(path)) continue;
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guids[i], group, false, false);
            entry.address = BuildAddress(path, root);
            entry.SetLabel(label, true, true, false);
        }
    }

    // 主要调用：BattleDataMigrationUtility.FindAssets()。
    static void AddReferencedVisuals(AddressableAssetSettings settings, AddressableAssetGroup group)
    {
        HashSet<Object> visuals = new HashSet<Object>();
        foreach (shikigamiDatas shiki in BattleDataMigrationUtility.FindAssets<shikigamiDatas>())
        {
            if (shiki.icon != null) visuals.Add(shiki.icon);
            if (shiki.lihui != null) visuals.Add(shiki.lihui);
            if (shiki.shikskill == null) continue;
            for (int i = 0; i < shiki.shikskill.Length; i++)
                if (shiki.shikskill[i] != null && shiki.shikskill[i].icon != null) visuals.Add(shiki.shikskill[i].icon);
        }
        foreach (BuffData buff in BattleDataMigrationUtility.FindAssets<BuffData>())
            if (buff.icon != null) visuals.Add(buff.icon);

        foreach (Object visual in visuals)
        {
            string path = AssetDatabase.GetAssetPath(visual);
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) continue;
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group, false, false);
            entry.address = "Visual/" + guid;
            entry.SetLabel(VisualLabel, true, true, false);
        }
    }

    static string BuildAddress(string path, string root)
    {
        string relative = path.Substring(root.Length).TrimStart('/');
        string extension = Path.GetExtension(relative);
        return string.IsNullOrEmpty(extension) ? relative : relative.Substring(0, relative.Length - extension.Length);
    }
}
