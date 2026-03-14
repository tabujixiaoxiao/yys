using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShikiRegistry : MonoBehaviour
{

    public static Dictionary<int, Shikimanager> shikiMap = new Dictionary<int, Shikimanager>();
    void Awake()
    {
        shikiMap.Clear();
        for (int i = 0; i < whole_speed.arrobjes_pub.Length; i++)
        {
            GameObject obj = whole_speed.arrobjes_pub[i];
            Shikimanager shikiManager = obj.GetComponent<Shikimanager>();
            if (shikiManager != null)
            {
                shikiMap[shikiManager.Id] = shikiManager;
            }
        }
    }
}