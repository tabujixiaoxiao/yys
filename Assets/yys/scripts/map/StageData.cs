// 定义关卡信息和敌方各位置的出战配置。
using System;
using UnityEngine;

[Serializable]
public class StageEnemyConfig
{
    public shikigamiDatas shikigami;
    [Min(1)] public int maxHP = 150;
    [Min(1)] public int speed = 10;
}

[CreateAssetMenu(fileName = "NewStage", menuName = "YYS/Stage Data")]
public class StageData : ScriptableObject
{
    public const int EnemyCount = 3;

    public string stageId;
    public string stageName;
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
        StageEnemyConfig[] result = new StageEnemyConfig[EnemyCount];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = new StageEnemyConfig();
        }
        return result;
    }
}
