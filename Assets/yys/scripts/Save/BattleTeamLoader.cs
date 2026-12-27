// 把玩家存档、灵印加成和关卡敌人配置填入战斗场景的单位槽位。
using System.Collections.Generic;
using UnityEngine;

public static class BattleTeamLoader
{
    // 每升一级获得的生命加成。
    const int HpPerLevel = 10;
    // 每升十级获得的速度加成。
    const int SpeedPerTenLevels = 1;

    // 按存档中的出战名单填充己方位置，并清理没有成员的槽。
    // 涉及的调用：PlayerSaveManager.Load()、PlayerSaveManager.GetTeamShikis()。
    public static void LoadPlayerTeamIntoBattle(GameObject[] battleUnits)
    {
        if (battleUnits == null || battleUnits.Length == 0)
        {
            return;
        }

        // saveData：本页或当前操作读取的玩家存档。
        PlayerSaveData saveData = PlayerSaveManager.Load();
        // 编队页保存的是实例 ID。GetTeamShikis 把 ID 还原为拥有的角色记录，ApplyOwnedShikiToSlot 再把角色和装备属性写进场景单位。
        // 跟踪人数不足的情况时看 ClearAllySlot，空位也要处理，否则场景预设的角色可能被当成出战成员。
        // teamShikis：按存档出战顺序还原的角色实例。
        List<OwnedShikiData> teamShikis = PlayerSaveManager.GetTeamShikis(saveData);
        // allySlots：场景中可填入玩家角色的位置。
        List<Shikimanager> allySlots = GetAllySlots(battleUnits);
        // teamIndex：当前要填入场景的队员在存档队伍里的位置。
        int teamIndex = 0;

        // i：遍历 allySlots 时的下标，从当前位置取出本轮要处理的元素。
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
        // stageData：选关页通过 BattleStageContext 留下的敌方配置来源。
        StageData stageData = BattleStageContext.SelectedStage;
        if (stageData == null)
        {
            Debug.Log("No stage selected; keeping enemy data configured in basic_scenes.");
            return;
        }

        // enemySlots：关卡敌人可使用的场景位置。
        List<Shikimanager> enemySlots = GetEnemySlots(battleUnits);
        if (enemySlots.Count != StageData.EnemyCount)
        {
            Debug.LogWarning("Stage " + stageData.stageId + " requires exactly 3 enemy slots, but found " + enemySlots.Count + ".");
            return;
        }

        // i：本轮遍历的下标。
        for (int i = 0; i < StageData.EnemyCount; i++)
        {
            // enemy：从关卡中取出的敌人配置。
            if (!stageData.TryGetEnemy(i, out StageEnemyConfig enemy))
            {
                Debug.LogWarning("Stage " + stageData.stageId + " enemy slot " + i + " is incomplete; keeping scene enemies unchanged.");
                return;
            }
        }

        // i：本轮遍历的下标。
        for (int i = 0; i < StageData.EnemyCount; i++)
        {
            // enemy：从关卡中取出的敌人配置。
            stageData.TryGetEnemy(i, out StageEnemyConfig enemy);
            ApplyStageEnemyToSlot(enemySlots[i], enemy);
        }
    }

    static List<Shikimanager> GetAllySlots(GameObject[] battleUnits)
    {
        // result：当前方法要返回或进一步检查的结果。
        List<Shikimanager> result = new List<Shikimanager>();
        if (battleUnits == null)
        {
            return result;
        }

        // i：遍历 battleUnits 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < battleUnits.Length; i++)
        {
            // unit：当前处理的战斗单位。
            GameObject unit = battleUnits[i];
            // manager：当前要读取或修改的管理组件。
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
        // result：当前方法要返回或进一步检查的结果。
        List<Shikimanager> result = new List<Shikimanager>();
        if (battleUnits == null)
        {
            return result;
        }

        // i：遍历 battleUnits 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < battleUnits.Length; i++)
        {
            // unit：当前处理的战斗单位。
            GameObject unit = battleUnits[i];
            // manager：当前要读取或修改的管理组件。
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

        // buffController：负责处理角色状态的组件。
        BuffController buffController = manager.GetComponent<BuffController>();
        if (buffController != null)
        {
            buffController.activeBuffs.Clear();
        }

        // visual：当前对象的显示组件。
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

        // shikiData：角色的基础配置。
        shikigamiDatas shikiData = ShikiDataRepository.GetById(ownedShiki.shikigamiId);
        if (shikiData == null)
        {
            Debug.LogWarning("Missing shikigami data: " + ownedShiki.shikigamiId);
            ClearAllySlot(manager);
            return;
        }

        // level：当前等级，用于计算成长属性。
        int level = Mathf.Max(1, ownedShiki.level);
        // equipmentHp：穿戴装备提供的总生命加成。
        int equipmentHp = EquipmentStatCalculator.GetTotal(saveData, ownedShiki, "hp");
        // equipmentSpeed：穿戴装备提供的总速度加成。
        int equipmentSpeed = EquipmentStatCalculator.GetTotal(saveData, ownedShiki, "speed");
        manager.curshiki = shikiData;
        manager.friend = true;
        manager.battleSide = BattleSide.Ally;
        manager.isDead = false;
        manager.stspeed = Mathf.Max(1, shikiData.stspeed + ((level - 1) / 10) * SpeedPerTenLevels + equipmentSpeed);
        manager.maxHP = Mathf.Max(1, shikiData.maxHP + (level - 1) * HpPerLevel + equipmentHp);
        manager.SetHp(manager.maxHP);

        // buffController：负责处理角色状态的组件。
        BuffController buffController = manager.GetComponent<BuffController>();
        if (buffController != null)
        {
            buffController.activeBuffs.Clear();
        }

        // visual：当前对象的显示组件。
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

        // buffController：负责处理角色状态的组件。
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
        // visual：当前对象的显示组件。
        Circle2DVisual visual = manager.GetComponent<Circle2DVisual>();
        if (visual != null)
        {
            visual.SetHighlighted(false);
            visual.SetVisible(enabled);
        }

        // spriteRenderers：随角色一起切换显示的图片渲染器。
        SpriteRenderer[] spriteRenderers = manager.GetComponentsInChildren<SpriteRenderer>(true);
        // i：遍历 spriteRenderers 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            spriteRenderers[i].enabled = enabled;
        }

        // meshRenderers：角色下的网格渲染器集合。
        MeshRenderer[] meshRenderers = manager.GetComponentsInChildren<MeshRenderer>(true);
        // i：遍历 meshRenderers 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < meshRenderers.Length; i++)
        {
            meshRenderers[i].enabled = enabled;
        }

        // colliders2D：角色下的二维碰撞组件。
        Collider2D[] colliders2D = manager.GetComponentsInChildren<Collider2D>(true);
        // i：遍历 colliders2D 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < colliders2D.Length; i++)
        {
            colliders2D[i].enabled = enabled;
        }

        // colliders3D：角色下的三维碰撞组件。
        Collider[] colliders3D = manager.GetComponentsInChildren<Collider>(true);
        // i：遍历 colliders3D 时的下标，从当前位置取出本轮要处理的元素。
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

        // total：逐项累加得到的总量。
        int total = 0;
        // i：遍历 ownedShiki.equippedItemInstanceIds 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < ownedShiki.equippedItemInstanceIds.Count; i++)
        {
            // equipment：正在查询或修改的装备。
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

            // statIndex：遍历 equipment.subStats 时的下标，从当前位置取出本轮要处理的元素。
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
