// 封装灵印模板的按编号查找和批量读取。
using System;
using System.Collections.Generic;

public static class EquipmentDataRepository
{
    // 主要调用：GameDataProvider.cs 中的 GameDataService.GetEquipment()。
    public static EquipmentData GetById(string equipmentId)
    {
        if (string.IsNullOrEmpty(equipmentId)) return null;
        EnsureLoaded();
        return GameDataService.GetEquipment(equipmentId);
    }

    // 主要调用：GameDataProvider.cs 中的 GameDataService.GetAllEquipments()。
    public static List<EquipmentData> GetAll()
    {
        EnsureLoaded();
        var result = new List<EquipmentData>(GameDataService.GetAllEquipments());
        result.Sort((left, right) => string.Compare(left == null ? "" : left.equipmentId,
            right == null ? "" : right.equipmentId, StringComparison.Ordinal));
        return result;
    }

    // 主要调用：GameDataProvider.cs 中的 GameDataService.EnsureInitializedSync()。
    static void EnsureLoaded()
    {
        if (!GameDataService.IsReady) GameDataService.EnsureInitializedSync();
    }
}
