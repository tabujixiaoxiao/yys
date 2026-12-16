// 汇总已装备灵印的属性，供编队预览和战斗装载使用。
using System.Collections.Generic;

public static class EquipmentStatCalculator
{
    public static int GetTotal(PlayerSaveData saveData, OwnedShikiData shiki, string statName)
    {
        if (saveData == null || shiki == null || string.IsNullOrEmpty(statName)) return 0;

        int total = 0;
        var setCounts = new Dictionary<string, int>();
        List<OwnedEquipmentData> equippedItems = PlayerSaveManager.GetEquippedItems(saveData, shiki.instanceId);
        for (int i = 0; i < equippedItems.Count; i++)
        {
            OwnedEquipmentData equipment = equippedItems[i];
            if (SameStat(equipment.mainStat, statName))
                total += EquipmentUpgradeRules.GetMainStatValue(equipment.mainStat, equipment.level);

            if (equipment.subStats != null)
            {
                for (int statIndex = 0; statIndex < equipment.subStats.Count; statIndex++)
                {
                    string subStat = equipment.subStats[statIndex];
                    if (SameStat(subStat, statName))
                        total += EquipmentUpgradeRules.GetSubStatValue(subStat, equipment.level);
                }
            }

            if (!string.IsNullOrEmpty(equipment.equipmentDataId))
            {
                setCounts.TryGetValue(equipment.equipmentDataId, out int count);
                setCounts[equipment.equipmentDataId] = count + 1;
            }
        }

        foreach (KeyValuePair<string, int> pair in setCounts)
        {
            EquipmentData template = EquipmentDataRepository.GetById(pair.Key);
            if (template == null) continue;
            if (pair.Value >= 2 && SameStat(template.twoPieceStat, statName)) total += template.twoPieceValue;
            if (pair.Value >= 4 && SameStat(template.fourPieceStat, statName)) total += template.fourPieceValue;
        }

        return total;
    }

    // 主要调用：EquipmentUpgradeRules.GetMainStatValue()。
    public static int GetValue(string stat, string wantedStat, int level)
    {
        return SameStat(stat, wantedStat) ? EquipmentUpgradeRules.GetMainStatValue(stat, level) : 0;
    }

    public static string GetLocalizedStat(string stat)
    {
        if (string.Equals(stat, "hp", System.StringComparison.OrdinalIgnoreCase)) return "生命";
        if (string.Equals(stat, "speed", System.StringComparison.OrdinalIgnoreCase)) return "速度";
        return string.IsNullOrEmpty(stat) ? "无" : stat;
    }

    static bool SameStat(string left, string right)
    {
        return !string.IsNullOrEmpty(left) && !string.IsNullOrEmpty(right) &&
               string.Equals(left, right, System.StringComparison.OrdinalIgnoreCase);
    }
}
