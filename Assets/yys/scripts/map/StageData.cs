// 定义关卡信息和敌方各位置的出战配置。
using System;
using UnityEngine;

[Serializable]
public class StageEnemyConfig
{
    // 单位使用的角色配置。
    public shikigamiDatas shikigami;
    // 角色生命值上限。
    [Min(1)] public int maxHP = 150;
    // 决定行动间隔的速度。
    [Min(1)] public int speed = 10;
}

[CreateAssetMenu(fileName = "NewStage", menuName = "YYS/Stage Data")]
public class StageData : ScriptableObject
{
    // 关卡中的敌人数量。
    public const int EnemyCount = 3;

    // 用于定位关卡配置的编号。
    public string stageId;
    // 编队页显示的关卡名称。
    public string stageName;
    // 关卡为各敌方槽位配置的角色。
    public StageEnemyConfig[] enemies = CreateDefaultEnemies();

    public bool TryGetEnemy(int index, out StageEnemyConfig enemy)
    {
        enemy = null;
        if (enemies == null || index < 0 || index >= enemies.Length)
        {
            return false;
        }

        enemy = enemies[index];
        return enemy != null && enemy.shikigami != null && enemy.maxHP > 0 && enemy.speed > 0;
    }

    void OnValidate()
    {
        if (enemies == null)
        {
            enemies = CreateDefaultEnemies();
            return;
        }

        if (enemies.Length != EnemyCount)
        {
            Array.Resize(ref enemies, EnemyCount);
        }

        // i：遍历 enemies 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null)
            {
                enemies[i] = new StageEnemyConfig();
            }
        }
    }

    static StageEnemyConfig[] CreateDefaultEnemies()
    {
        // result：当前方法要返回或进一步检查的结果。
        StageEnemyConfig[] result = new StageEnemyConfig[EnemyCount];
        // i：遍历 result 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = new StageEnemyConfig();
        }
        return result;
    }
}
