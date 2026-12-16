// 定义存档中的式神实例、灵印实例、出战名单和资源数据。
using System;
using System.Collections.Generic;

[Serializable]
public class PlayerSaveData
{
    public int saveVersion;
    public string lastSavedUtc;
    public int gold;
    public int equipmentSeedVersion;
    public int highestUnlockedStage = 1;
    public List<string> completedStageIds = new List<string>();
    public List<PlayerResourceData> resources = new List<PlayerResourceData>();
    public List<OwnedShikiData> ownedShikis = new List<OwnedShikiData>();
    public List<OwnedEquipmentData> ownedEquipments = new List<OwnedEquipmentData>();
    public List<string> teamShikiInstanceIds = new List<string>();
}

[Serializable]
public class PlayerResourceData
{
    public string resourceId;
    public int amount;
}

[Serializable]
public class OwnedShikiData
{
    public string instanceId;
    public string shikigamiId;
    public int level = 1;
    public int exp;
    public List<string> equippedItemInstanceIds = new List<string>();
}

[Serializable]
public class OwnedEquipmentData
{
    public string instanceId;
    public string equipmentDataId;
    public int level = 1;
    public int slotIndex = 1;
    public string mainStat;
    public List<string> subStats = new List<string>();
}
