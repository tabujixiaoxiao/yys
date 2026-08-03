using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class PlayerSaveManager
{
    const string SaveFileName = "player_save.json";
    const int MaxTeamSize = 3;
    const string AutoOwnedPrefix = "shiki_auto_";

    public static string SavePath
    {
        get { return Path.Combine(Application.persistentDataPath, SaveFileName); }
    }

    public static PlayerSaveData Load()
    {
        string savePath = SavePath;
        if (!File.Exists(savePath))
        {
            PlayerSaveData defaultSave = CreateDefaultSave();
            Save(defaultSave);
            return defaultSave;
        }

        string json = File.ReadAllText(savePath);
        PlayerSaveData saveData = JsonUtility.FromJson<PlayerSaveData>(json);
        if (saveData == null)
        {
            saveData = CreateDefaultSave();
            Save(saveData);
            return saveData;
        }

        EnsureLists(saveData);
        if (EnsureAllSkillReadyShikisOwned(saveData))
        {
            Save(saveData);
        }

        return saveData;
    }

    public static void Save(PlayerSaveData saveData)
    {
        if (saveData == null)
        {
            return;
        }

        EnsureLists(saveData);
        string directory = Path.GetDirectoryName(SavePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string json = JsonUtility.ToJson(saveData, true);
        File.WriteAllText(SavePath, json);
    }

    public static PlayerSaveData CreateDefaultSave()
    {
        PlayerSaveData saveData = new PlayerSaveData();
        saveData.gold = 1000;
        EnsureLists(saveData);
        EnsureAllSkillReadyShikisOwned(saveData);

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

    static void EnsureShikiLists(OwnedShikiData ownedShiki)
    {
        if (ownedShiki != null && ownedShiki.equippedItemInstanceIds == null)
        {
            ownedShiki.equippedItemInstanceIds = new List<string>();
        }
    }

    static void EnsureEquipmentLists(OwnedEquipmentData equipment)
    {
        if (equipment != null && equipment.subStats == null)
        {
            equipment.subStats = new List<string>();
        }
    }
}
