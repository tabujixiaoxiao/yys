// 定义存档中的式神实例、灵印实例、出战名单和资源数据。
using System;
using System.Collections.Generic;

[Serializable]
public class PlayerSaveData
{
    // 存档的数据格式版本。
    public int saveVersion;
    // 最近保存的 UTC 时间。
    public string lastSavedUtc;
    // 玩家持有的金币数量。
    public int gold;
    // 决定是否需要补充初始装备的版本号。
    public int equipmentSeedVersion;
    // 已解锁的最高关卡。
    public int highestUnlockedStage = 1;
    // 已经通关的关卡编号集合。
    public List<string> completedStageIds = new List<string>();
    // 存档记录的资源数量表。
    public List<PlayerResourceData> resources = new List<PlayerResourceData>();
    // 账号拥有的角色实例。
    public List<OwnedShikiData> ownedShikis = new List<OwnedShikiData>();
    // 账号拥有的装备实例。
    public List<OwnedEquipmentData> ownedEquipments = new List<OwnedEquipmentData>();
    // 按出战顺序保存的角色实例 ID。
    public List<string> teamShikiInstanceIds = new List<string>();
}

[Serializable]
public class PlayerResourceData
{
    // 用于查找资源种类的编号。
    public string resourceId;
    // 这项配置或操作使用的数量。
    public int amount;
}

[Serializable]
public class OwnedShikiData
{
    // 存档中区分同配置不同个体的标识，用来恢复编队和装备穿戴关系。
    public string instanceId;
    // 角色配置 ID，同配置的多个实例可以共用。
    public string shikigamiId;
    // 当前等级，用于计算成长属性。
    public int level = 1;
    // 当前累计的经验值。
    public int exp;
    // 按装备槽保存的已穿戴物品实例 ID。
    public List<string> equippedItemInstanceIds = new List<string>();
}

[Serializable]
public class OwnedEquipmentData
{
    // 存档中区分同配置不同个体的标识，用来恢复编队和装备穿戴关系。
    public string instanceId;
    // 指向基础装备配置的编号。
    public string equipmentDataId;
    // 当前等级，用于计算成长属性。
    public int level = 1;
    // 装备所在的槽位下标。
    public int slotIndex = 1;
    // 装备的主属性。
    public string mainStat;
    // 装备的副属性列表。
    public List<string> subStats = new List<string>();
}
