// 按编号登记战场单位，提供从编号到角色组件的映射。
using System.Collections.Generic;
using UnityEngine;

public class ShikiRegistry : MonoBehaviour
{
    public static Dictionary<int, Shikimanager> shikiMap = new Dictionary<int, Shikimanager>();

    public static void Register(GameObject[] shikiObjects)
    {
        shikiMap.Clear();
        if (shikiObjects == null)
        {
            return;
        }

        for (int i = 0; i < shikiObjects.Length; i++)
        {
            GameObject obj = shikiObjects[i];
            if (obj == null)
            {
                continue;
            }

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
