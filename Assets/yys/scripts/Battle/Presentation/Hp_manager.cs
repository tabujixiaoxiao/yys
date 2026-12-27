// 更新血条的屏幕位置和可见性，阵亡单位的血条会被隐藏。
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Hp_manager : MonoBehaviour
{
    // 血条跟随的角色组件集合。
    public Shikimanager[] shikimanagers;
    // 计算血条投影位置的相机。
    public Camera cma1;
    // 显示位置相对跟随对象的偏移。
    public Vector3 offset = new Vector3(0, 2f, 0);
    // 用于显示血条的场景对象集合。
    public GameObject[] objes;

    void Start()
    {
        if (objes == null || shikimanagers == null || objes.Length != shikimanagers.Length)
        {
            Debug.LogError("objes 和 shikimanagers 数组长度不一致！");
            return;
        }

        // i：遍历 shikimanagers 时的下标，从当前位置取出本轮要处理的元素。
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

        // i：遍历 objes 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < objes.Length; i++)
        {
            if (objes[i] == null || shikimanagers[i] == null || shikimanagers[i].curhp == null)
            {
                continue;
            }

            // target：当前操作指向的目标。
            GameObject target = objes[i];
            // slider：同步进度的滑动条组件。
            Slider slider = shikimanagers[i].curhp;
            if (!shikimanagers[i].IsAlive)
            {
                slider.gameObject.SetActive(false);
                continue;
            }

            // screenPos：角色投影到屏幕的位置。
            Vector3 screenPos = cma1.WorldToScreenPoint(target.transform.position + offset);

            if (screenPos.z <= 0)
            {
                slider.gameObject.SetActive(false);
                continue;
            }

            slider.gameObject.SetActive(true);
            slider.transform.position = screenPos;
            slider.maxValue = shikimanagers[i].maxHP;
            // speed：决定行动间隔的速度。
            float speed = Mathf.Max(1f, shikimanagers[i].maxHP / 0.25f);
            slider.value = Mathf.MoveTowards(slider.value, shikimanagers[i].HP,
                speed * Time.unscaledDeltaTime);
        }
    }
}
