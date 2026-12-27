// 汇总已装备灵印的属性，供编队预览和战斗装载使用。
using System.Collections.Generic;

public static class EquipmentStatCalculator
{
    public static int GetTotal(PlayerSaveData saveData, OwnedShikiData shiki, string statName)
    {
        if (saveData == null || shiki == null || string.IsNullOrEmpty(statName)) return 0;

        // total：逐项累加得到的总量。
        int total = 0;
        // setCounts：每种套装实际穿戴的件数。
        var setCounts = new Dictionary<string, int>();
        // equippedItems：角色各槽位已穿戴的装备。
        List<OwnedEquipmentData> equippedItems = PlayerSaveManager.GetEquippedItems(saveData, shiki.instanceId);
        // i：遍历 equippedItems 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < equippedItems.Count; i++)
        {
            // equipment：正在查询或修改的装备。
            OwnedEquipmentData equipment = equippedItems[i];
            if (SameStat(equipment.mainStat, statName))
                total += EquipmentUpgradeRules.GetMainStatValue(equipment.mainStat, equipment.level);

            if (equipment.subStats != null)
            {
                // statIndex：遍历 equipment.subStats 时的下标，从当前位置取出本轮要处理的元素。
                for (int statIndex = 0; statIndex < equipment.subStats.Count; statIndex++)
                {
                    // subStat：当前计算的单条副属性。
                    string subStat = equipment.subStats[statIndex];
                    if (SameStat(subStat, statName))
                        total += EquipmentUpgradeRules.GetSubStatValue(subStat, equipment.level);
                }
            }

            if (!string.IsNullOrEmpty(equipment.equipmentDataId))
            {
                // count：当前满足条件或需要处理的数量。
                setCounts.TryGetValue(equipment.equipmentDataId, out int count);
                setCounts[equipment.equipmentDataId] = count + 1;
            }
        }

        // pair：当前字典条目，Key 为查找键，Value 为对应对象。
        foreach (KeyValuePair<string, int> pair in setCounts)
        {
            // template：创建新对象时复制的模板。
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
