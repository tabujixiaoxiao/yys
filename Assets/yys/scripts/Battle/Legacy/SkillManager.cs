// 维护技能索引，提供技能加载、查找和重载入口。
using System.Collections.Generic;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    public static SkillManager Instance { get; private set; }

    public readonly Dictionary<string, SkillData> skillDict = new Dictionary<string, SkillData>();
    public readonly Dictionary<string, skill> skills = new Dictionary<string, skill>();
    public readonly List<SkillData> skillList = new List<SkillData>();

    public void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadAllSkills();
    }

    public int GetType(TargetType targetType)
    {
        switch (targetType)
        {
            case TargetType.Self:
                return 0;
            case TargetType.AllySingle:
                return 2;
            case TargetType.EnemySingle:
                return 1;
            default:
                return 3;
        }
    }

    // 主要调用：GameDataProvider.cs 中的 GameDataService.EnsureInitializedSync()、GameDataProvider.cs 中的 GameDataService.GetAllShikis()。
    public void LoadAllSkills()
    {
        skillDict.Clear();
        skillList.Clear();
        skills.Clear();

        if (!GameDataService.IsReady && !GameDataService.EnsureInitializedSync())
        {
            Debug.LogWarning("SkillManager: game data is not ready.");
            return;
        }

        IReadOnlyList<shikigamiDatas> shikis = GameDataService.GetAllShikis();
        for (int shikiIndex = 0; shikiIndex < shikis.Count; shikiIndex++)
        {
            SkillData[] configuredSkills = shikis[shikiIndex] != null ? shikis[shikiIndex].shikskill : null;
            if (configuredSkills == null) continue;

            for (int skillIndex = 0; skillIndex < configuredSkills.Length; skillIndex++)
            {
                SkillData data = configuredSkills[skillIndex];
                if (data == null || string.IsNullOrEmpty(data.skillId) || skillDict.ContainsKey(data.skillId))
                    continue;

                skillDict.Add(data.skillId, data);
                skillList.Add(data);
                skills.Add(data.skillId, new skill(data.skillName, GetType(data.targetType)));
            }
        }
    }

    public SkillData GetSkill(string skillId)
    {
        if (string.IsNullOrEmpty(skillId)) return null;
        skillDict.TryGetValue(skillId, out SkillData data);
        return data;
    }

    public List<SkillData> GetAllSkills() => new List<SkillData>(skillList);

    public Dictionary<string, SkillData> GetSkillDict() =>
        new Dictionary<string, SkillData>(skillDict);

    public void Reload() => LoadAllSkills();
}
