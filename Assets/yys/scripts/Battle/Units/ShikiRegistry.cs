// 按编号登记战场单位，提供从编号到角色组件的映射。
using System.Collections.Generic;
using UnityEngine;

public class ShikiRegistry : MonoBehaviour
{
    // 按战斗单位 ID 查找对应的角色组件。
    public static Dictionary<int, Shikimanager> shikiMap = new Dictionary<int, Shikimanager>();

    public static void Register(GameObject[] shikiObjects)
    {
        shikiMap.Clear();
        if (shikiObjects == null)
        {
            return;
        }

        // i：遍历 shikiObjects 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < shikiObjects.Length; i++)
        {
            // obj：正在处理的场景对象。
            GameObject obj = shikiObjects[i];
            if (obj == null)
            {
                continue;
            }

            // shikiManager：场景中管理该角色的组件。
            Shikimanager shikiManager = obj.GetComponent<Shikimanager>();
            if (shikiManager != null)
            {
                shikiMap[shikiManager.Id] = shikiManager;
            }
        }
    }

    void Awake()
    {
        if (whole_speed.arrobjes_pub == null || whole_speed.arrobjes_pub.Length == 0)
        {
            return;
        }

        Register(whole_speed.arrobjes_pub);
    }
}
