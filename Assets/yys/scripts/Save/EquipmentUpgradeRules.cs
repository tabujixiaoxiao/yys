// 限制灵印等级并计算强化后的主属性和副属性。
using System;
using UnityEngine;

public static class EquipmentUpgradeRules
{
    public const int MinLevel = 1;
    public const int MaxLevel = 15;

    public static int ClampLevel(int level) => Mathf.Clamp(level, MinLevel, MaxLevel);

    public static bool IsMaxLevel(int level) => ClampLevel(level) >= MaxLevel;

    public static int GetMainStatValue(string stat, int level)
    {
        int normalizedLevel = ClampLevel(level);
        if (SameStat(stat, "hp")) return 20 + (normalizedLevel - 1) * 8;
        if (SameStat(stat, "speed")) return 1 + (normalizedLevel - 1) / 3;
        return 0;
    }

    public static int GetSubStatValue(string stat, int level)
    {
        int normalizedLevel = ClampLevel(level);
        if (SameStat(stat, "hp")) return 8 + (normalizedLevel - 1) * 4;
        if (SameStat(stat, "speed")) return 1 + (normalizedLevel - 1) / 5;
        return 0;
    }

    static bool SameStat(string left, string right) =>
        !string.IsNullOrEmpty(left) && string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
