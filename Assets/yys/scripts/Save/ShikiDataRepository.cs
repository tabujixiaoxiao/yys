using System;
using System.Collections.Generic;
using UnityEngine;

public static class ShikiDataRepository
{
    static bool missingDataWarningShown;

    public static shikigamiDatas GetById(string shikigamiId)
    {
        EnsureLoaded();
        return GameDataService.GetShiki(shikigamiId);
    }

    public static List<shikigamiDatas> GetAll()
    {
        EnsureLoaded();
        List<shikigamiDatas> allShikis = new List<shikigamiDatas>(GameDataService.GetAllShikis());
        allShikis.Sort(CompareById);
        return allShikis;
    }

    public static void Reload()
    {
        GameDataService.Release();
        GameDataService.EnsureInitializedSync();
        missingDataWarningShown = false;
    }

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
        bool leftIsNumber = int.TryParse(left.shikigamiId, out int leftId);
        bool rightIsNumber = int.TryParse(right.shikigamiId, out int rightId);
        if (leftIsNumber && rightIsNumber) return leftId.CompareTo(rightId);
        if (leftIsNumber != rightIsNumber) return leftIsNumber ? -1 : 1;
        return string.Compare(left.shikigamiId, right.shikigamiId, StringComparison.Ordinal);
    }
}
