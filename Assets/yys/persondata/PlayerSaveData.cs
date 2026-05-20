using System;
using System.Collections.Generic;

// 玩家存档的总数据结构，会被 JsonUtility 转成 player_save.json。
[Serializable]
public class PlayerSaveData
{
    public int gold; // 玩家金币数量。
    public List<OwnedShikiData> ownedShikis = new List<OwnedShikiData>(); // 玩家拥有的所有式神实例。
    public List<OwnedEquipmentData> ownedEquipments = new List<OwnedEquipmentData>(); // 玩家拥有的所有装备实例。
    public List<string> teamShikiInstanceIds = new List<string>(); // 当前上阵队伍，存 ownedShikis 里的 instanceId。
}

// 玩家拥有的某一只式神。同名式神可以有多只，所以用 instanceId 区分。
[Serializable]
public class OwnedShikiData
{
    public string instanceId; // 这只式神的唯一实例 ID，比如 shiki_xxx。
    public string shikigamiId; // 指向固定配置 shikigamiDatas.shikigamiId，比如大天狗是 1。
    public int level = 1; // 这只式神的等级。
    public int exp; // 这只式神当前经验值。
    public List<string> equippedItemInstanceIds = new List<string>(); // 这只式神装备的装备实例 ID 列表。
}

// 玩家拥有的某一件装备。装备模板以后可以再用 equipmentDataId 去查。
[Serializable]
public class OwnedEquipmentData
{
    public string instanceId; // 这件装备的唯一实例 ID，比如 equip_xxx。
    public string equipmentDataId; // 指向装备模板 ID，比如 poshi。
    public int level = 1; // 装备强化等级。
    public string mainStat; // 主属性名字，比如 hp、speed。
    public List<string> subStats = new List<string>(); // 副属性名字列表，比如 hp、speed。
}
