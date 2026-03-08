using System.Collections.Generic;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    public static SkillManager Instance { get; private set; }

    public readonly Dictionary<string, SkillData> skillDict = new Dictionary<string, SkillData>();
    public readonly Dictionary<string, skill> skills = new Dictionary<string, skill>();
    public readonly List<SkillData> skillList = new List<SkillData>();

    public const string SkillDataPath = "GameData/SkillData";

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

    public int GetType(TargetType t1)
    {
        switch (t1)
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
    public void LoadAllSkills()
    {
        skillDict.Clear();
        skillList.Clear();

        SkillData[] allSkills = Resources.LoadAll<SkillData>(SkillDataPath);

        if (allSkills == null || allSkills.Length == 0)
        {
            Debug.LogWarning($"SkillManager: 在 Resources/{SkillDataPath} 下没有读取到任何 SkillData");
            return;
        }

        foreach (SkillData skill in allSkills)
        {
            if (skill == null)
                continue;

            if (string.IsNullOrEmpty(skill.skillId))
            {
                Debug.LogWarning($"SkillManager: SkillData {skill.name} 的 skillId 为空，已跳过");
                continue;
            }
            
            if (skillDict.ContainsKey(skill.skillId))
            {
                Debug.LogWarning($"SkillManager: 发现重复 skillId -> {skill.skillId}，后面的数据将被跳过");
                continue;
            }

            skillDict.Add(skill.skillId, skill);
            skillList.Add(skill);
            skills.Add(skill.skillId,new skill(skill.skillName, GetType(skill.targetType)));
        }

        Debug.Log($"SkillManager: 成功加载 {skillList.Count} 个技能数据");
    }

    public SkillData GetSkill(string skillId)
    {
        if (string.IsNullOrEmpty(skillId))
        {
            Debug.LogWarning("SkillManager.GetSkill: skillId 为空");
            return null;
        }

        if (skillDict.TryGetValue(skillId, out SkillData skill))
        {
            return skill;
        }

        Debug.LogWarning($"SkillManager.GetSkill: 未找到 skillId = {skillId}");
        return null;
    }


    public List<SkillData> GetAllSkills()
    {
        return new List<SkillData>(skillList);
    }

    public Dictionary<string, SkillData> GetSkillDict()
    {
        return new Dictionary<string, SkillData>(skillDict);
    }

    public void Reload()
    {
        LoadAllSkills();
    }
}