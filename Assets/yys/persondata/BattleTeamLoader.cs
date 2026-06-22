using System.Collections.Generic;
using UnityEngine;

// 把玩家存档里的队伍数据写入战斗场景里的我方 Shikimanager。
public static class BattleTeamLoader
{
    const int HpPerLevel = 10; // 每升 1 级增加的生命值。
    const int SpeedPerTenLevels = 1; // 每 10 级增加的速度值。

    // 从玩家存档读取队伍，并按顺序填进 battleUnits 中的我方槽位。
    public static void LoadPlayerTeamIntoBattle(GameObject[] battleUnits)
    {
        if (battleUnits == null || battleUnits.Length == 0)
        {
            return;
        }

        PlayerSaveData saveData = PlayerSaveManager.Load(); // 当前玩家存档。
        List<OwnedShikiData> teamShikis = PlayerSaveManager.GetTeamShikis(saveData); // 当前上阵队伍。
        int teamIndex = 0; // 当前要写入的队伍成员下标。

        for (int i = 0; i < battleUnits.Length && teamIndex < teamShikis.Count; i++)
        {
            Shikimanager manager = battleUnits[i] == null ? null : battleUnits[i].GetComponent<Shikimanager>(); // 当前战斗单位。
            if (manager == null || !IsAllySlot(manager, battleUnits[i]))
            {
                continue;
            }

            ApplyOwnedShikiToSlot(manager, teamShikis[teamIndex], saveData);
            teamIndex++;
        }
    }

    // 把地图选择关卡中的三个敌人依次写入 oppo0、oppo1、oppo2。
    public static void LoadSelectedStageEnemies(GameObject[] battleUnits)
    {
        StageData stageData = BattleStageContext.SelectedStage;
        if (stageData == null)
        {
            Debug.Log("No stage selected; keeping enemy data configured in basic_scenes.");
            return;
        }

        List<Shikimanager> enemySlots = GetEnemySlots(battleUnits);
        if (enemySlots.Count != StageData.EnemyCount)
        {
            Debug.LogWarning("Stage " + stageData.stageId + " requires exactly 3 enemy slots, but found " + enemySlots.Count + ".");
            return;
        }

        for (int i = 0; i < StageData.EnemyCount; i++)
        {
            if (!stageData.TryGetEnemy(i, out StageEnemyConfig enemy))
            {
                Debug.LogWarning("Stage " + stageData.stageId + " enemy slot " + i + " is incomplete; keeping scene enemies unchanged.");
                return;
            }
        }

        for (int i = 0; i < StageData.EnemyCount; i++)
        {
            stageData.TryGetEnemy(i, out StageEnemyConfig enemy);
            ApplyStageEnemyToSlot(enemySlots[i], enemy);
        }
    }

    static List<Shikimanager> GetEnemySlots(GameObject[] battleUnits)
    {
        List<Shikimanager> result = new List<Shikimanager>();
        if (battleUnits == null)
        {
            return result;
        }

        for (int i = 0; i < battleUnits.Length; i++)
        {
            GameObject unit = battleUnits[i];
            Shikimanager manager = unit == null ? null : unit.GetComponent<Shikimanager>();
            if (manager != null && unit.name.StartsWith("oppo"))
            {
                result.Add(manager);
            }
        }

        result.Sort((left, right) => string.CompareOrdinal(left.gameObject.name, right.gameObject.name));
        return result;
    }

    static void ApplyStageEnemyToSlot(Shikimanager manager, StageEnemyConfig enemy)
    {
        manager.curshiki = enemy.shikigami;
        manager.friend = false;
        manager.battleSide = BattleSide.Enemy;
        manager.isDead = false;
        manager.stspeed = Mathf.Max(1, enemy.speed);
        manager.maxHP = Mathf.Max(1, enemy.maxHP);
        manager.SetHp(manager.maxHP);

        BuffController buffController = manager.GetComponent<BuffController>();
        if (buffController != null)
        {
            buffController.activeBuffs.Clear();
        }

        Circle2DVisual visual = manager.GetComponent<Circle2DVisual>();
        if (visual != null)
        {
            visual.RefreshFromShikiData();
            visual.SetVisible(true);
        }
    }

    // 判断一个战斗单位是不是我方槽位，兼容 friend、battleSide 和 mycube 命名。
    static bool IsAllySlot(Shikimanager manager, GameObject unitObject)
    {
        if (manager.friend || manager.battleSide == BattleSide.Ally)
        {
            return true;
        }

        return unitObject != null && unitObject.name.StartsWith("mycube");
    }

    // 把玩家拥有的某只式神数据，应用到场景里的一个 Shikimanager 槽位上。
    static void ApplyOwnedShikiToSlot(Shikimanager manager, OwnedShikiData ownedShiki, PlayerSaveData saveData)
    {
        if (manager == null || ownedShiki == null)
        {
            return;
        }

        shikigamiDatas shikiData = ShikiDataRepository.GetById(ownedShiki.shikigamiId); // 固定式神配置。
        if (shikiData == null)
        {
            Debug.LogWarning("Missing shikigami data: " + ownedShiki.shikigamiId);
            return;
        }

        int level = Mathf.Max(1, ownedShiki.level); // 玩家这只式神的等级，最低为 1。
        int equipmentHp = GetEquipmentStat(saveData, ownedShiki, "hp"); // 装备提供的生命加成。
        int equipmentSpeed = GetEquipmentStat(saveData, ownedShiki, "speed"); // 装备提供的速度加成。

        manager.curshiki = shikiData;
        manager.friend = true;
        manager.battleSide = BattleSide.Ally;
        manager.isDead = false;
        manager.stspeed = Mathf.Max(1, shikiData.stspeed + ((level - 1) / 10) * SpeedPerTenLevels + equipmentSpeed);
        manager.maxHP = Mathf.Max(1, shikiData.maxHP + (level - 1) * HpPerLevel + equipmentHp);
        manager.SetHp(manager.maxHP);

        Circle2DVisual visual = manager.GetComponent<Circle2DVisual>();
        if (visual != null)
        {
            visual.RefreshFromShikiData();
        }
    }

    // 统计某只式神已装备物品提供的某个属性总加成。
    static int GetEquipmentStat(PlayerSaveData saveData, OwnedShikiData ownedShiki, string statName)
    {
        if (ownedShiki.equippedItemInstanceIds == null || string.IsNullOrEmpty(statName))
        {
            return 0;
        }

        int total = 0; // 累加出来的装备属性总值。
        for (int i = 0; i < ownedShiki.equippedItemInstanceIds.Count; i++)
        {
            OwnedEquipmentData equipment = PlayerSaveManager.FindEquipment(saveData, ownedShiki.equippedItemInstanceIds[i]); // 当前装备。
            if (equipment == null)
            {
                continue;
            }

            total += GetStatValue(equipment.mainStat, statName, equipment.level);
            if (equipment.subStats == null)
            {
                continue;
            }

            for (int statIndex = 0; statIndex < equipment.subStats.Count; statIndex++)
            {
                total += GetStatValue(equipment.subStats[statIndex], statName, Mathf.Max(1, equipment.level / 2));
            }
        }

        return total;
    }

    // 把装备属性名字和等级换算成具体数值；第一版只支持 hp 和 speed。
    static int GetStatValue(string stat, string wantedStat, int level)
    {
        if (string.IsNullOrEmpty(stat) || stat.ToLowerInvariant() != wantedStat)
        {
            return 0;
        }

        if (wantedStat == "hp")
        {
            return Mathf.Max(1, level) * 20;
        }

        if (wantedStat == "speed")
        {
            return Mathf.Max(1, level);
        }

        return 0;
    }
}
