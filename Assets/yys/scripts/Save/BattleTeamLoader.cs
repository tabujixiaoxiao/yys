// 把玩家存档、灵印加成和关卡敌人配置填入战斗场景的单位槽位。
using System.Collections.Generic;
using UnityEngine;

public static class BattleTeamLoader
{
    const int HpPerLevel = 10;
    const int SpeedPerTenLevels = 1;

    // 按存档中的出战名单填充己方位置，并清理没有成员的槽。
    // 涉及的调用：PlayerSaveManager.Load()、PlayerSaveManager.GetTeamShikis()。
    public static void LoadPlayerTeamIntoBattle(GameObject[] battleUnits)
    {
        if (battleUnits == null || battleUnits.Length == 0)
        {
            return;
        }

        PlayerSaveData saveData = PlayerSaveManager.Load();
        List<OwnedShikiData> teamShikis = PlayerSaveManager.GetTeamShikis(saveData);
        List<Shikimanager> allySlots = GetAllySlots(battleUnits);
        int teamIndex = 0;

        for (int i = 0; i < allySlots.Count; i++)
        {
            if (teamIndex < teamShikis.Count)
            {
                ApplyOwnedShikiToSlot(allySlots[i], teamShikis[teamIndex], saveData);
                teamIndex++;
            }
            else
            {
                ClearAllySlot(allySlots[i]);
            }
        }
    }

    // 从当前关卡读取敌方配置，依次填入战斗场景。
    // 涉及的调用：StageData.TryGetEnemy()。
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

    static List<Shikimanager> GetAllySlots(GameObject[] battleUnits)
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
            if (manager != null && IsAllySlot(manager, unit))
            {
                result.Add(manager);
            }
        }

        result.Sort((left, right) => string.CompareOrdinal(left.gameObject.name, right.gameObject.name));
        return result;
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

    // 主要调用：Shikimanager.SetHp()、Circle2DVisual.RefreshFromShikiData()。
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

    static bool IsAllySlot(Shikimanager manager, GameObject unitObject)
    {
        if (manager.friend || manager.battleSide == BattleSide.Ally)
        {
            return true;
        }

        return unitObject != null && unitObject.name.StartsWith("mycube");
    }

    // 读取式神模板和已装备灵印的加成，把计算后的属性写入场上单位。
    // 涉及的调用：ShikiDataRepository.GetById()、EquipmentStatCalculator.GetTotal()。
    static void ApplyOwnedShikiToSlot(Shikimanager manager, OwnedShikiData ownedShiki, PlayerSaveData saveData)
    {
        if (manager == null || ownedShiki == null)
        {
            return;
        }

        shikigamiDatas shikiData = ShikiDataRepository.GetById(ownedShiki.shikigamiId);
        if (shikiData == null)
        {
            Debug.LogWarning("Missing shikigami data: " + ownedShiki.shikigamiId);
            ClearAllySlot(manager);
            return;
        }

        int level = Mathf.Max(1, ownedShiki.level);
        int equipmentHp = EquipmentStatCalculator.GetTotal(saveData, ownedShiki, "hp");
        int equipmentSpeed = EquipmentStatCalculator.GetTotal(saveData, ownedShiki, "speed");
        manager.curshiki = shikiData;
        manager.friend = true;
        manager.battleSide = BattleSide.Ally;
        manager.isDead = false;
        manager.stspeed = Mathf.Max(1, shikiData.stspeed + ((level - 1) / 10) * SpeedPerTenLevels + equipmentSpeed);
        manager.maxHP = Mathf.Max(1, shikiData.maxHP + (level - 1) * HpPerLevel + equipmentHp);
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

        SetSlotPresentationEnabled(manager, true);
    }

    static void ClearAllySlot(Shikimanager manager)
    {
        if (manager == null)
        {
            return;
        }

        manager.curshiki = null;
        manager.friend = true;
        manager.battleSide = BattleSide.Ally;
        manager.stspeed = 1;
        manager.maxHP = 1;
        manager.HP = 0;
        manager.isDead = true;

        BuffController buffController = manager.GetComponent<BuffController>();
        if (buffController != null)
        {
            buffController.activeBuffs.Clear();
        }

        SetSlotPresentationEnabled(manager, false);
    }

    // 主要调用：Circle2DVisual.SetHighlighted()、Circle2DVisual.SetVisible()。
    static void SetSlotPresentationEnabled(Shikimanager manager, bool enabled)
    {
        Circle2DVisual visual = manager.GetComponent<Circle2DVisual>();
        if (visual != null)
        {
            visual.SetHighlighted(false);
            visual.SetVisible(enabled);
        }

        SpriteRenderer[] spriteRenderers = manager.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            spriteRenderers[i].enabled = enabled;
        }

        MeshRenderer[] meshRenderers = manager.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < meshRenderers.Length; i++)
        {
            meshRenderers[i].enabled = enabled;
        }

        Collider2D[] colliders2D = manager.GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < colliders2D.Length; i++)
        {
            colliders2D[i].enabled = enabled;
        }

        Collider[] colliders3D = manager.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders3D.Length; i++)
        {
            colliders3D[i].enabled = enabled;
        }

        if (manager.curhp != null)
        {
            manager.curhp.gameObject.SetActive(enabled);
            if (!enabled)
            {
                manager.curhp.value = 0;
            }
        }
    }

    // 主要调用：PlayerSaveManager.FindEquipment()。
    static int GetEquipmentStat(PlayerSaveData saveData, OwnedShikiData ownedShiki, string statName)
    {
        if (ownedShiki.equippedItemInstanceIds == null || string.IsNullOrEmpty(statName))
        {
            return 0;
        }

        int total = 0;
        for (int i = 0; i < ownedShiki.equippedItemInstanceIds.Count; i++)
        {
            OwnedEquipmentData equipment = PlayerSaveManager.FindEquipment(saveData, ownedShiki.equippedItemInstanceIds[i]);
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
