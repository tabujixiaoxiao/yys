using System;
using System.Collections.Generic;

public static class EquipmentDataRepository
{
    public static EquipmentData GetById(string equipmentId)
    {
        if (string.IsNullOrEmpty(equipmentId)) return null;
        EnsureLoaded();
        return GameDataService.GetEquipment(equipmentId);
    }

    public static List<EquipmentData> GetAll()
    {
        EnsureLoaded();
        var result = new List<EquipmentData>(GameDataService.GetAllEquipments());
        result.Sort((left, right) => string.Compare(left == null ? "" : left.equipmentId,
            right == null ? "" : right.equipmentId, StringComparison.Ordinal));
        return result;
    }

    static void EnsureLoaded()
    {
        if (!GameDataService.IsReady) GameDataService.EnsureInitializedSync();
    }
}
