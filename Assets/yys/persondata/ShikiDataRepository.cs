using System.Collections.Generic;
using UnityEngine;

// 固定式神配置查询表：用 shikigamiId 找 Resources 里的 shikigamiDatas.asset。
public static class ShikiDataRepository
{
    const string ShikiResourcePath = "GameData/ShikigamiData/Shikis"; // Resources 下的式神配置目录。
    static Dictionary<string, shikigamiDatas> shikiById; // shikigamiId -> 式神配置 asset 的缓存表。

    // 根据 shikigamiId 获取式神配置，例如 "1" -> 大天狗配置。
    public static shikigamiDatas GetById(string shikigamiId)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(shikigamiId))
        {
            return null;
        }

        shikiById.TryGetValue(shikigamiId, out shikigamiDatas shikiData);
        return shikiData;
    }

    // 清空并重新加载配置缓存，通常调试时才会用到。
    public static void Reload()
    {
        shikiById = null;
        EnsureLoaded();
    }

    // 第一次查询时懒加载所有式神配置，并缓存成字典。
    static void EnsureLoaded()
    {
        if (shikiById != null)
        {
            return;
        }

        shikiById = new Dictionary<string, shikigamiDatas>();
        shikigamiDatas[] allShikis = Resources.LoadAll<shikigamiDatas>(ShikiResourcePath); // 目录下所有式神配置。
        for (int i = 0; i < allShikis.Length; i++)
        {
            shikigamiDatas shikiData = allShikis[i]; // 当前遍历到的式神配置。
            if (shikiData == null || string.IsNullOrEmpty(shikiData.shikigamiId))
            {
                continue;
            }

            shikiById[shikiData.shikigamiId] = shikiData;
        }
    }
}
