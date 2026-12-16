// 负责 JSON 存档读写、备份、迁移，以及编队和灵印操作。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class PlayerSaveManager
{
    const string SaveFileName = "player_save.json";
    const int CurrentSaveVersion = 2;
    const int MaxTeamSize = 3;
    const int MaxEquipmentSlots = 6;
    const int CurrentEquipmentSeedVersion = 1;
    const string AutoOwnedPrefix = "shiki_auto_";

    public static string SavePath
    {
        get { return Path.Combine(Application.persistentDataPath, SaveFileName); }
    }

    public static string BackupPath => SavePath + ".bak";

    public static bool TryDeserialize(string json, out PlayerSaveData saveData, out string error)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException("Save JSON is empty.");
            saveData = JsonUtility.FromJson<PlayerSaveData>(json);
            if (saveData == null) throw new InvalidDataException("Save JSON could not be parsed.");
            Migrate(saveData);
            EnsureLists(saveData);
            error = null;
            return true;
        }
        catch (Exception exception)
        {
            saveData = null;
            error = exception.Message;
            return false;
        }
    }

    // 首次启动创建存档；已有文件读取失败时保留损坏文件并尝试恢复备份。
    public static PlayerSaveData Load()
    {
        string savePath = SavePath;
        if (!File.Exists(savePath))
        {
            PlayerSaveData defaultSave = CreateDefaultSave();
            Save(defaultSave);
            return defaultSave;
        }

        PlayerSaveData saveData;
        try
        {
            saveData = ReadSave(savePath);
        }
        catch (Exception exception)
        {
            PreserveCorruptSave(savePath, exception);
            try
            {
                saveData = File.Exists(BackupPath) ? ReadSave(BackupPath) : null;
                if (saveData != null) Debug.LogWarning("Recovered player save from backup.");
            }
            catch (Exception backupException)
            {
                Debug.LogError("Backup save recovery failed: " + backupException.Message);
                saveData = null;
            }
        }

        if (saveData == null)
        {
            saveData = CreateDefaultSave();
            Save(saveData);
            return saveData;
        }

        bool changed = Migrate(saveData);
        changed |= EnsureAllSkillReadyShikisOwned(saveData);
        changed |= EnsureStarterEquipments(saveData);
        changed |= NormalizeEquipmentLevels(saveData);
        if (changed) Save(saveData);

        return saveData;
    }

    // 先把 JSON 写入临时文件，再替换主文件并保留备份。
    public static void Save(PlayerSaveData saveData)
    {
        if (saveData == null)
        {
            return;
        }

        EnsureLists(saveData);
        saveData.saveVersion = CurrentSaveVersion;
        saveData.lastSavedUtc = DateTime.UtcNow.ToString("O");
        string directory = Path.GetDirectoryName(SavePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string json = JsonUtility.ToJson(saveData, true);
        string temporaryPath = SavePath + ".tmp";
        File.WriteAllText(temporaryPath, json);
        try
        {
            if (File.Exists(SavePath))
                File.Replace(temporaryPath, SavePath, BackupPath, true);
            else
                File.Move(temporaryPath, SavePath);
        }
        catch
        {
            if (File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true);
            File.Copy(temporaryPath, SavePath, true);
            File.Delete(temporaryPath);
        }
    }

    // 构造首次进入游戏使用的存档与初始出战队伍。
    public static PlayerSaveData CreateDefaultSave()
    {
        PlayerSaveData saveData = new PlayerSaveData();
        saveData.saveVersion = CurrentSaveVersion;
        saveData.gold = 1000;
        EnsureLists(saveData);
        EnsureAllSkillReadyShikisOwned(saveData);
        EnsureStarterEquipments(saveData);

        for (int i = 0; i < saveData.ownedShikis.Count && saveData.teamShikiInstanceIds.Count < MaxTeamSize; i++)
        {
            OwnedShikiData ownedShiki = saveData.ownedShikis[i];
            if (ownedShiki != null && !string.IsNullOrEmpty(ownedShiki.instanceId))
            {
                saveData.teamShikiInstanceIds.Add(ownedShiki.instanceId);
            }
        }

        return saveData;
    }

    // 主要调用：ShikiDataRepository.GetById()。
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

    public static OwnedEquipmentData AddEquipment(string equipmentDataId, int level, string mainStat, List<string> subStats = null)
    {
        return AddEquipment(equipmentDataId, 1, level, mainStat, subStats);
    }

    // 主要调用：EquipmentUpgradeRules.ClampLevel()。
    public static OwnedEquipmentData AddEquipment(string equipmentDataId, int slotIndex, int level, string mainStat, List<string> subStats = null)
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
        equipment.level = EquipmentUpgradeRules.ClampLevel(level);
        equipment.slotIndex = Mathf.Clamp(slotIndex, 1, MaxEquipmentSlots);
        equipment.mainStat = string.IsNullOrEmpty(mainStat) ? "" : mainStat;
        equipment.subStats = subStats == null ? new List<string>() : new List<string>(subStats);

        saveData.ownedEquipments.Add(equipment);
        Save(saveData);
        return equipment;
    }

    // 更新灵印所属的角色和槽位，并持久化装备变更。
    public static bool EquipItem(string shikiInstanceId, string equipmentInstanceId)
    {
        PlayerSaveData saveData = Load();
        OwnedShikiData ownedShiki = FindOwnedShikiByInstanceId(saveData, shikiInstanceId);
        OwnedEquipmentData equipment = FindEquipment(saveData, equipmentInstanceId);
        if (ownedShiki == null || equipment == null)
        {
            return false;
        }

        EnsureShikiLists(ownedShiki);
        for (int shikiIndex = 0; shikiIndex < saveData.ownedShikis.Count; shikiIndex++)
        {
            OwnedShikiData candidate = saveData.ownedShikis[shikiIndex];
            if (candidate == null) continue;
            EnsureShikiLists(candidate);
            candidate.equippedItemInstanceIds.Remove(equipmentInstanceId);
        }

        for (int i = ownedShiki.equippedItemInstanceIds.Count - 1; i >= 0; i--)
        {
            OwnedEquipmentData equipped = FindEquipment(saveData, ownedShiki.equippedItemInstanceIds[i]);
            if (equipped == null || equipped.slotIndex == equipment.slotIndex)
                ownedShiki.equippedItemInstanceIds.RemoveAt(i);
        }

        if (!ownedShiki.equippedItemInstanceIds.Contains(equipmentInstanceId))
        {
            ownedShiki.equippedItemInstanceIds.Add(equipmentInstanceId);
        }

        Save(saveData);
        return true;
    }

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

    // 检查强化条件，通过后更新灵印等级与存档。
    // 涉及的调用：EquipmentUpgradeRules.IsMaxLevel()、EquipmentUpgradeRules.ClampLevel()。
    public static bool TryUpgradeEquipment(string equipmentInstanceId)
    {
        PlayerSaveData saveData = Load();
        OwnedEquipmentData equipment = FindEquipment(saveData, equipmentInstanceId);
        if (equipment == null || EquipmentUpgradeRules.IsMaxLevel(equipment.level))
        {
            return false;
        }

        equipment.level = EquipmentUpgradeRules.ClampLevel(equipment.level + 1);
        Save(saveData);
        return true;
    }

    // 校验出战实例编号并保存名单，供下一次战斗装载。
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

    public static void MarkStageCompleted(string stageId)
    {
        if (string.IsNullOrWhiteSpace(stageId)) return;
        PlayerSaveData saveData = Load();
        if (!saveData.completedStageIds.Contains(stageId)) saveData.completedStageIds.Add(stageId);
        if (int.TryParse(stageId, out int stageNumber))
            saveData.highestUnlockedStage = Mathf.Max(saveData.highestUnlockedStage, stageNumber + 1);
        Save(saveData);
    }

    public static int GetResourceAmount(string resourceId)
    {
        PlayerSaveData saveData = Load();
        PlayerResourceData resource = FindResource(saveData, resourceId);
        return resource == null ? 0 : resource.amount;
    }

    public static void AddResource(string resourceId, int amount)
    {
        if (string.IsNullOrWhiteSpace(resourceId) || amount <= 0) return;
        PlayerSaveData saveData = Load();
        PlayerResourceData resource = FindResource(saveData, resourceId);
        if (resource == null)
        {
            resource = new PlayerResourceData { resourceId = resourceId };
            saveData.resources.Add(resource);
        }
        resource.amount = Mathf.Max(0, resource.amount + amount);
        Save(saveData);
    }

    public static bool SpendResource(string resourceId, int amount)
    {
        if (amount <= 0) return true;
        PlayerSaveData saveData = Load();
        PlayerResourceData resource = FindResource(saveData, resourceId);
        if (resource == null || resource.amount < amount) return false;
        resource.amount -= amount;
        Save(saveData);
        return true;
    }

    // 用编队中的实例编号查找玩家持有的式神。
    public static List<OwnedShikiData> GetTeamShikis(PlayerSaveData saveData)
    {
        EnsureLists(saveData);
        List<OwnedShikiData> team = new List<OwnedShikiData>();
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

    public static OwnedShikiData FindOwnedShikiByInstanceId(PlayerSaveData saveData, string instanceId)
    {
        EnsureLists(saveData);
        if (saveData == null || string.IsNullOrEmpty(instanceId))
        {
            return null;
        }

        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            OwnedShikiData ownedShiki = saveData.ownedShikis[i];
            if (ownedShiki != null && ownedShiki.instanceId == instanceId)
            {
                EnsureShikiLists(ownedShiki);
                return ownedShiki;
            }
        }

        return null;
    }

    public static OwnedShikiData FindFirstOwnedShikiByShikigamiId(PlayerSaveData saveData, string shikigamiId)
    {
        return FindOwnedShikiByShikigamiId(saveData, shikigamiId);
    }

    public static OwnedEquipmentData FindEquipment(PlayerSaveData saveData, string equipmentInstanceId)
    {
        EnsureLists(saveData);
        if (saveData == null || string.IsNullOrEmpty(equipmentInstanceId))
        {
            return null;
        }

        for (int i = 0; i < saveData.ownedEquipments.Count; i++)
        {
            OwnedEquipmentData equipment = saveData.ownedEquipments[i];
            if (equipment != null && equipment.instanceId == equipmentInstanceId)
            {
                EnsureEquipmentLists(equipment);
                return equipment;
            }
        }

        return null;
    }

    public static List<OwnedEquipmentData> GetEquippedItems(string shikiInstanceId)
    {
        PlayerSaveData saveData = Load();
        return GetEquippedItems(saveData, shikiInstanceId);
    }

    public static List<OwnedEquipmentData> GetEquippedItems(PlayerSaveData saveData, string shikiInstanceId)
    {
        var equippedItems = new List<OwnedEquipmentData>();
        OwnedShikiData ownedShiki = FindOwnedShikiByInstanceId(saveData, shikiInstanceId);
        if (ownedShiki == null || ownedShiki.equippedItemInstanceIds == null)
        {
            return equippedItems;
        }

        for (int i = 0; i < ownedShiki.equippedItemInstanceIds.Count; i++)
        {
            OwnedEquipmentData equipment = FindEquipment(saveData, ownedShiki.equippedItemInstanceIds[i]);
            if (equipment != null)
            {
                equippedItems.Add(equipment);
            }
        }

        equippedItems.Sort((left, right) => left.slotIndex.CompareTo(right.slotIndex));
        return equippedItems;
    }

    // 主要调用：ShikiDataRepository.GetAll()。
    static bool EnsureAllSkillReadyShikisOwned(PlayerSaveData saveData)
    {
        EnsureLists(saveData);
        if (saveData == null)
        {
            return false;
        }

        bool changed = false;
        List<shikigamiDatas> allShikis = ShikiDataRepository.GetAll();
        for (int i = 0; i < allShikis.Count; i++)
        {
            shikigamiDatas shikiData = allShikis[i];
            if (!HasUsableSkills(shikiData) || FindOwnedShikiByShikigamiId(saveData, shikiData.shikigamiId) != null)
            {
                continue;
            }

            saveData.ownedShikis.Add(CreateOwnedShiki(AutoOwnedPrefix + shikiData.shikigamiId, shikiData.shikigamiId, 1));
            changed = true;
        }

        return changed;
    }

    static bool HasUsableSkills(shikigamiDatas shikiData)
    {
        if (shikiData == null || string.IsNullOrEmpty(shikiData.shikigamiId) || shikiData.shikskill == null)
        {
            return false;
        }

        for (int i = 0; i < shikiData.shikskill.Length; i++)
        {
            if (shikiData.shikskill[i] != null)
            {
                return true;
            }
        }

        return false;
    }

    static OwnedShikiData FindOwnedShikiByShikigamiId(PlayerSaveData saveData, string shikigamiId)
    {
        EnsureLists(saveData);
        if (saveData == null || string.IsNullOrEmpty(shikigamiId))
        {
            return null;
        }

        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            OwnedShikiData ownedShiki = saveData.ownedShikis[i];
            if (ownedShiki != null && ownedShiki.shikigamiId == shikigamiId)
            {
                EnsureShikiLists(ownedShiki);
                return ownedShiki;
            }
        }

        return null;
    }

    static OwnedShikiData CreateOwnedShiki(string instanceId, string shikigamiId, int level)
    {
        OwnedShikiData ownedShiki = new OwnedShikiData();
        ownedShiki.instanceId = instanceId;
        ownedShiki.shikigamiId = shikigamiId;
        ownedShiki.level = Mathf.Max(1, level);
        ownedShiki.exp = 0;
        ownedShiki.equippedItemInstanceIds = new List<string>();
        return ownedShiki;
    }

    static bool OwnsShiki(PlayerSaveData saveData, string instanceId)
    {
        return FindOwnedShikiByInstanceId(saveData, instanceId) != null;
    }

    static bool OwnsEquipment(PlayerSaveData saveData, string equipmentInstanceId)
    {
        return FindEquipment(saveData, equipmentInstanceId) != null;
    }

    static string GenerateShikiInstanceId()
    {
        return "shiki_" + Guid.NewGuid().ToString("N");
    }

    static string GenerateEquipmentInstanceId()
    {
        return "equip_" + Guid.NewGuid().ToString("N");
    }

    static bool EnsureStarterEquipments(PlayerSaveData saveData)
    {
        EnsureLists(saveData);
        if (saveData == null || saveData.equipmentSeedVersion >= CurrentEquipmentSeedVersion) return false;

        AddStarterSet(saveData, "mountain_guard", "hp", "speed");
        AddStarterSet(saveData, "wind_bell", "speed", "hp");
        saveData.equipmentSeedVersion = CurrentEquipmentSeedVersion;
        return true;
    }

    static PlayerSaveData ReadSave(string path)
    {
        string json = File.ReadAllText(path);
        if (!TryDeserialize(json, out PlayerSaveData saveData, out string error))
            throw new InvalidDataException(error);
        return saveData;
    }

    static void PreserveCorruptSave(string path, Exception exception)
    {
        Debug.LogError("Player save is damaged: " + exception.Message);
        if (!File.Exists(path)) return;
        try
        {
            string directory = Path.GetDirectoryName(path);
            string fileName = "player_save.corrupt." + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".json";
            File.Copy(path, Path.Combine(directory ?? string.Empty, fileName), true);
        }
        catch (Exception copyException)
        {
            Debug.LogError("Could not preserve damaged save: " + copyException.Message);
        }
    }

    static bool Migrate(PlayerSaveData saveData)
    {
        if (saveData == null) return false;
        bool changed = false;
        EnsureLists(saveData);
        if (saveData.saveVersion < 1)
        {
            saveData.highestUnlockedStage = Mathf.Max(1, saveData.highestUnlockedStage);
            saveData.saveVersion = 1;
            changed = true;
        }
        if (saveData.saveVersion < 2)
        {
            if (saveData.completedStageIds == null) saveData.completedStageIds = new List<string>();
            if (saveData.resources == null) saveData.resources = new List<PlayerResourceData>();
            saveData.saveVersion = 2;
            changed = true;
        }
        if (saveData.saveVersion > CurrentSaveVersion)
            Debug.LogWarning("Save version " + saveData.saveVersion + " is newer than supported version " + CurrentSaveVersion + ".");
        return changed;
    }

    static PlayerResourceData FindResource(PlayerSaveData saveData, string resourceId)
    {
        if (saveData?.resources == null || string.IsNullOrWhiteSpace(resourceId)) return null;
        for (int i = 0; i < saveData.resources.Count; i++)
            if (saveData.resources[i] != null && saveData.resources[i].resourceId == resourceId)
                return saveData.resources[i];
        return null;
    }

    static void AddStarterSet(PlayerSaveData saveData, string equipmentDataId, string mainStat, string subStat)
    {
        for (int slot = 1; slot <= MaxEquipmentSlots; slot++)
        {
            var equipment = new OwnedEquipmentData
            {
                instanceId = GenerateEquipmentInstanceId(),
                equipmentDataId = equipmentDataId,
                slotIndex = slot,
                level = 1,
                mainStat = slot == 2 ? "speed" : mainStat,
                subStats = new List<string> { subStat }
            };
            saveData.ownedEquipments.Add(equipment);
        }
    }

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

        if (saveData.completedStageIds == null) saveData.completedStageIds = new List<string>();
        if (saveData.resources == null) saveData.resources = new List<PlayerResourceData>();
        saveData.highestUnlockedStage = Mathf.Max(1, saveData.highestUnlockedStage);

        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            EnsureShikiLists(saveData.ownedShikis[i]);
        }

        for (int i = 0; i < saveData.ownedEquipments.Count; i++)
        {
            EnsureEquipmentLists(saveData.ownedEquipments[i]);
        }
    }

    static void EnsureShikiLists(OwnedShikiData ownedShiki)
    {
        if (ownedShiki != null && ownedShiki.equippedItemInstanceIds == null)
        {
            ownedShiki.equippedItemInstanceIds = new List<string>();
        }
    }

    static void EnsureEquipmentLists(OwnedEquipmentData equipment)
    {
        if (equipment == null) return;
        equipment.slotIndex = Mathf.Clamp(equipment.slotIndex, 1, MaxEquipmentSlots);
        if (equipment.subStats == null)
        {
            equipment.subStats = new List<string>();
        }
    }

    // 主要调用：EquipmentUpgradeRules.ClampLevel()。
    static bool NormalizeEquipmentLevels(PlayerSaveData saveData)
    {
        if (saveData == null || saveData.ownedEquipments == null) return false;
        bool changed = false;
        for (int i = 0; i < saveData.ownedEquipments.Count; i++)
        {
            OwnedEquipmentData equipment = saveData.ownedEquipments[i];
            if (equipment == null) continue;
            int normalized = EquipmentUpgradeRules.ClampLevel(equipment.level);
            if (normalized == equipment.level) continue;
            equipment.level = normalized;
            changed = true;
        }
        return changed;
    }
}
