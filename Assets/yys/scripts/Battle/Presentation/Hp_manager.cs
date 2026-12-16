// 更新血条的屏幕位置和可见性，阵亡单位的血条会被隐藏。
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Hp_manager : MonoBehaviour
{
    public Shikimanager[] shikimanagers;
    public Camera cma1;
    public Vector3 offset = new Vector3(0, 2f, 0);
    public GameObject[] objes;

    void Start()
    {
        if (objes == null || shikimanagers == null || objes.Length != shikimanagers.Length)
        {
            Debug.LogError("objes 和 shikimanagers 数组长度不一致！");
            return;
        }

        for (int i = 0; i < shikimanagers.Length; i++)
        {
            if (shikimanagers[i] != null && shikimanagers[i].curhp != null)
            {
                shikimanagers[i].curhp.maxValue = shikimanagers[i].maxHP;
                shikimanagers[i].curhp.value = shikimanagers[i].HP;
            }
        }
    }

    void LateUpdate()
    {
        if (objes == null || shikimanagers == null || objes.Length != shikimanagers.Length)
        {
            return;
        }

        if (cma1 == null)
        {
            cma1 = Camera.main;
        }

        if (cma1 == null)
        {
            return;
        }

        for (int i = 0; i < objes.Length; i++)
        {
            if (objes[i] == null || shikimanagers[i] == null || shikimanagers[i].curhp == null)
            {
                continue;
            }

            GameObject target = objes[i];
            Slider slider = shikimanagers[i].curhp;
            if (!shikimanagers[i].IsAlive)
            {
                slider.gameObject.SetActive(false);
                continue;
            }

            Vector3 screenPos = cma1.WorldToScreenPoint(target.transform.position + offset);

            if (screenPos.z <= 0)
            {
                slider.gameObject.SetActive(false);
                continue;
            }

            slider.gameObject.SetActive(true);
            slider.transform.position = screenPos;
            slider.maxValue = shikimanagers[i].maxHP;
            float speed = Mathf.Max(1f, shikimanagers[i].maxHP / 0.25f);
            slider.value = Mathf.MoveTowards(slider.value, shikimanagers[i].HP,
                speed * Time.unscaledDeltaTime);
        }
    }
}
