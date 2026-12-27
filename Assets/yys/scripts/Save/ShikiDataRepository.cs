// 封装式神模板的按编号查询、排序与重新加载。
using System;
using System.Collections.Generic;
using UnityEngine;

public static class ShikiDataRepository
{
    // 是否已报告过配置缺失，避免反复告警。
    static bool missingDataWarningShown;

    // 主要调用：GameDataProvider.cs 中的 GameDataService.GetShiki()。
    public static shikigamiDatas GetById(string shikigamiId)
    {
        EnsureLoaded();
        return GameDataService.GetShiki(shikigamiId);
    }

    // 主要调用：GameDataProvider.cs 中的 GameDataService.GetAllShikis()。
    public static List<shikigamiDatas> GetAll()
    {
        EnsureLoaded();
        // allShikis：可供查询的全部角色配置。
        List<shikigamiDatas> allShikis = new List<shikigamiDatas>(GameDataService.GetAllShikis());
        allShikis.Sort(CompareById);
        return allShikis;
    }

    // 主要调用：GameDataProvider.cs 中的 GameDataService.Release()、GameDataProvider.cs 中的 GameDataService.EnsureInitializedSync()。
    public static void Reload()
    {
        GameDataService.Release();
        GameDataService.EnsureInitializedSync();
        missingDataWarningShown = false;
    }

    // 主要调用：GameDataProvider.cs 中的 GameDataService.EnsureInitializedSync()。
    static void EnsureLoaded()
    {
        if (!GameDataService.IsReady && !GameDataService.EnsureInitializedSync() && !missingDataWarningShown)
        {
            Debug.LogError("Game data is not initialized. Enter gameplay through qiehuan_scenes so Addressables can preload.");
            missingDataWarningShown = true;
        }
    }

    static int CompareById(shikigamiDatas left, shikigamiDatas right)
    {
        if (left == null) return right == null ? 0 : 1;
        if (right == null) return -1;
        // leftIsNumber：左侧标识是否可解析成数字。
        // leftId：左侧标识解析后的值。
        bool leftIsNumber = int.TryParse(left.shikigamiId, out int leftId);
        // rightIsNumber：右侧标识是否可解析成数字。
        // rightId：右侧标识解析后的值。
        bool rightIsNumber = int.TryParse(right.shikigamiId, out int rightId);
        if (leftIsNumber && rightIsNumber) return leftId.CompareTo(rightId);
        if (leftIsNumber != rightIsNumber) return leftIsNumber ? -1 : 1;
        return string.Compare(left.shikigamiId, right.shikigamiId, StringComparison.Ordinal);
    }
}
