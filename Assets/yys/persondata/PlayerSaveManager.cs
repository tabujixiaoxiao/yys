using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 负责玩家存档的读取、保存、默认存档创建，以及常用的玩家数据修改接口。
public static class PlayerSaveManager
{
    const string SaveFileName = "player_save.json"; // 存档文件名。
    const int MaxTeamSize = 3; // 当前战斗场景只有 3 个我方槽位，所以队伍最多 3 人。

    // 存档完整路径。persistentDataPath 是 Unity 推荐的运行时可写目录。
    public static string SavePath
    {
        get { return Path.Combine(Application.persistentDataPath, SaveFileName); }
    }

    // 读取玩家存档；如果没有存档，就创建一份默认存档并保存。
    public static PlayerSaveData Load()
    {
        string savePath = SavePath; // 当前平台下的真实存档路径。
        if (!File.Exists(savePath))
        {
            PlayerSaveData defaultSave = CreateDefaultSave(); // 第一次启动时的默认玩家数据。
            Save(defaultSave);
            return defaultSave;
        }

        string json = File.ReadAllText(savePath); // 从磁盘读取 JSON 字符串。
        PlayerSaveData saveData = JsonUtility.FromJson<PlayerSaveData>(json); // 把 JSON 转回 C# 数据。
        if (saveData == null)
        {
            saveData = CreateDefaultSave(); // 存档损坏或为空时，用默认存档兜底。
            Save(saveData);
        }

        EnsureLists(saveData);
        return saveData;
    }

    // 保存玩家存档到 persistentDataPath/player_save.json。
    public static void Save(PlayerSaveData saveData)
    {
        if (saveData == null)
        {
            return;
        }

        EnsureLists(saveData);
        string directory = Path.GetDirectoryName(SavePath); // 存档所在文件夹。
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string json = JsonUtility.ToJson(saveData, true); // true 表示格式化输出，方便手动查看。
        File.WriteAllText(SavePath, json);
    }

    // 创建新玩家的默认存档：给金币和三只初始式神，并放入队伍。
    public static PlayerSaveData CreateDefaultSave()
    {
        PlayerSaveData saveData = new PlayerSaveData(); // 新建一份空存档。
        saveData.gold = 1000;

        saveData.ownedShikis.Add(CreateOwnedShiki("shiki_001", "4", 1));
        saveData.ownedShikis.Add(CreateOwnedShiki("shiki_002", "5", 1));
        saveData.ownedShikis.Add(CreateOwnedShiki("shiki_003", "6", 1));

        saveData.teamShikiInstanceIds.Add("shiki_001");
        saveData.teamShikiInstanceIds.Add("shiki_002");
        saveData.teamShikiInstanceIds.Add("shiki_003");
        return saveData;
    }

    // 给玩家新增一只式神，会立刻保存；如果 shikigamiId 不存在则返回 null。
    public static OwnedShikiData AddOwnedShiki(string shikigamiId, int level)
    {
        if (string.IsNullOrEmpty(shikigamiId) || ShikiDataRepository.GetById(shikigamiId) == null)
        {
            Debug.LogWarning("Cannot add shiki, missing shikigami data: " + shikigamiId);
            return null;
        }

        PlayerSaveData saveData = Load();
        OwnedShikiData ownedShiki = CreateOwnedShiki(GenerateShikiInstanceId(), shikigamiId, level);
        saveData.ownedShikis.Add(ownedShiki);
        Save(saveData);
        return ownedShiki;
    }

    // 给玩家新增一件装备，会立刻保存；第一版只记录装备 ID、等级、主属性和副属性。
    public static OwnedEquipmentData AddEquipment(string equipmentDataId, int level, string mainStat, List<string> subStats = null)
    {
        if (string.IsNullOrEmpty(equipmentDataId))
        {
            Debug.LogWarning("Cannot add equipment, equipmentDataId is empty.");
            return null;
        }

        PlayerSaveData saveData = Load();
        OwnedEquipmentData equipment = new OwnedEquipmentData();
        equipment.instanceId = GenerateEquipmentInstanceId();
        equipment.equipmentDataId = equipmentDataId;
        equipment.level = Mathf.Max(1, level);
        equipment.mainStat = string.IsNullOrEmpty(mainStat) ? "" : mainStat;
        equipment.subStats = subStats == null ? new List<string>() : new List<string>(subStats);

        saveData.ownedEquipments.Add(equipment);
        Save(saveData);
        return equipment;
    }

    // 把一件装备穿到某只式神身上，会立刻保存；成功返回 true。
    public static bool EquipItem(string shikiInstanceId, string equipmentInstanceId)
    {
        PlayerSaveData saveData = Load();
        OwnedShikiData ownedShiki = FindOwnedShikiByInstanceId(saveData, shikiInstanceId);
        if (ownedShiki == null || !OwnsEquipment(saveData, equipmentInstanceId))
        {
            return false;
        }

        EnsureShikiLists(ownedShiki);
        if (!ownedShiki.equippedItemInstanceIds.Contains(equipmentInstanceId))
        {
            ownedShiki.equippedItemInstanceIds.Add(equipmentInstanceId);
        }

        Save(saveData);
        return true;
    }

    // 从某只式神身上卸下一件装备，会立刻保存；成功移除返回 true。
    public static bool UnequipItem(string shikiInstanceId, string equipmentInstanceId)
    {
        PlayerSaveData saveData = Load();
        OwnedShikiData ownedShiki = FindOwnedShikiByInstanceId(saveData, shikiInstanceId);
        if (ownedShiki == null || string.IsNullOrEmpty(equipmentInstanceId))
        {
            return false;
        }

        EnsureShikiLists(ownedShiki);
        bool removed = ownedShiki.equippedItemInstanceIds.Remove(equipmentInstanceId);
        if (removed)
        {
            Save(saveData);
        }

        return removed;
    }

    // 设置当前上阵队伍，会立刻保存；只保留玩家真实拥有的式神，最多 3 个。
    public static void SetTeam(List<string> shikiInstanceIds)
    {
        PlayerSaveData saveData = Load();
        saveData.teamShikiInstanceIds.Clear();
        if (shikiInstanceIds == null)
        {
            Save(saveData);
            return;
        }

        for (int i = 0; i < shikiInstanceIds.Count && saveData.teamShikiInstanceIds.Count < MaxTeamSize; i++)
        {
            string instanceId = shikiInstanceIds[i];
            if (OwnsShiki(saveData, instanceId) && !saveData.teamShikiInstanceIds.Contains(instanceId))
            {
                saveData.teamShikiInstanceIds.Add(instanceId);
            }
        }

        Save(saveData);
    }

    // 增加金币，会立刻保存；amount <= 0 时不处理。
    public static void AddGold(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        PlayerSaveData saveData = Load();
        saveData.gold += amount;
        Save(saveData);
    }

    // 尝试扣除金币，会立刻保存；金币不足返回 false 且不扣钱。
    public static bool SpendGold(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        PlayerSaveData saveData = Load();
        if (saveData.gold < amount)
        {
            return false;
        }

        saveData.gold -= amount;
        Save(saveData);
        return true;
    }

    // 根据 teamShikiInstanceIds，把当前上阵队伍转成 OwnedShikiData 列表。
    public static List<OwnedShikiData> GetTeamShikis(PlayerSaveData saveData)
    {
        EnsureLists(saveData);
        List<OwnedShikiData> team = new List<OwnedShikiData>(); // 返回给战斗加载器的队伍列表。
        if (saveData == null)
        {
            return team;
        }

        for (int i = 0; i < saveData.teamShikiInstanceIds.Count; i++)
        {
            OwnedShikiData ownedShiki = FindOwnedShikiByInstanceId(saveData, saveData.teamShikiInstanceIds[i]);
            if (ownedShiki != null)
            {
                team.Add(ownedShiki);
            }
        }

        return team;
    }

    // 根据式神实例 ID，在玩家拥有的式神列表里找一只式神。
    public static OwnedShikiData FindOwnedShikiByInstanceId(PlayerSaveData saveData, string instanceId)
    {
        EnsureLists(saveData);
        if (saveData == null || string.IsNullOrEmpty(instanceId))
        {
            return null;
        }

        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            OwnedShikiData ownedShiki = saveData.ownedShikis[i]; // 当前遍历到的式神实例。
            if (ownedShiki != null && ownedShiki.instanceId == instanceId)
            {
                EnsureShikiLists(ownedShiki);
                return ownedShiki;
            }
        }

        return null;
    }

    // 根据装备实例 ID，在玩家背包里找某一件装备。
    public static OwnedEquipmentData FindEquipment(PlayerSaveData saveData, string equipmentInstanceId)
    {
        EnsureLists(saveData);
        if (saveData == null || string.IsNullOrEmpty(equipmentInstanceId))
        {
            return null;
        }

        for (int i = 0; i < saveData.ownedEquipments.Count; i++)
        {
            OwnedEquipmentData equipment = saveData.ownedEquipments[i]; // 当前遍历到的装备实例。
            if (equipment != null && equipment.instanceId == equipmentInstanceId)
            {
                EnsureEquipmentLists(equipment);
                return equipment;
            }
        }

        return null;
    }

    // 创建一只玩家拥有的式神实例。
    static OwnedShikiData CreateOwnedShiki(string instanceId, string shikigamiId, int level)
    {
        OwnedShikiData ownedShiki = new OwnedShikiData(); // 玩家拥有的单只式神数据。
        ownedShiki.instanceId = instanceId;
        ownedShiki.shikigamiId = shikigamiId;
        ownedShiki.level = Mathf.Max(1, level);
        ownedShiki.exp = 0;
        ownedShiki.equippedItemInstanceIds = new List<string>();
        return ownedShiki;
    }

    // 判断玩家是否拥有某只式神实例。
    static bool OwnsShiki(PlayerSaveData saveData, string instanceId)
    {
        return FindOwnedShikiByInstanceId(saveData, instanceId) != null;
    }

    // 判断玩家是否拥有某件装备实例。
    static bool OwnsEquipment(PlayerSaveData saveData, string equipmentInstanceId)
    {
        return FindEquipment(saveData, equipmentInstanceId) != null;
    }

    // 生成式神实例 ID。
    static string GenerateShikiInstanceId()
    {
        return "shiki_" + Guid.NewGuid().ToString("N");
    }

    // 生成装备实例 ID。
    static string GenerateEquipmentInstanceId()
    {
        return "equip_" + Guid.NewGuid().ToString("N");
    }

    // 保证 PlayerSaveData 的 List 字段不为 null。
    static void EnsureLists(PlayerSaveData saveData)
    {
        if (saveData == null)
        {
            return;
        }

        if (saveData.ownedShikis == null)
        {
            saveData.ownedShikis = new List<OwnedShikiData>();
        }

        if (saveData.ownedEquipments == null)
        {
            saveData.ownedEquipments = new List<OwnedEquipmentData>();
        }

        if (saveData.teamShikiInstanceIds == null)
        {
            saveData.teamShikiInstanceIds = new List<string>();
        }

        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            EnsureShikiLists(saveData.ownedShikis[i]);
        }

        for (int i = 0; i < saveData.ownedEquipments.Count; i++)
        {
            EnsureEquipmentLists(saveData.ownedEquipments[i]);
        }
    }

    // 保证单只式神的装备列表不为 null。
    static void EnsureShikiLists(OwnedShikiData ownedShiki)
    {
        if (ownedShiki != null && ownedShiki.equippedItemInstanceIds == null)
        {
            ownedShiki.equippedItemInstanceIds = new List<string>();
        }
    }

    // 保证单件装备的副属性列表不为 null。
    static void EnsureEquipmentLists(OwnedEquipmentData equipment)
    {
        if (equipment != null && equipment.subStats == null)
        {
            equipment.subStats = new List<string>();
        }
    }
}
