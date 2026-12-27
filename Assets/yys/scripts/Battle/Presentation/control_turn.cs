// 控制当前行动单位脚下的旋转标记，战斗结束或单位阵亡时隐藏。
using UnityEngine;

public class myturn0 : MonoBehaviour
{
    // 决定行动间隔的速度。
    public float speed = 120f;
    // 控制当前流程是否继续的标记。
    public bool flag = true;
    // 负责显示行动标记的渲染组件。
    SpriteRenderer[] markerRenderers;

    void Update()
    {
        // currentManager：当前行动角色的管理组件。
        Shikimanager currentManager = BattleStateMachine.CurrentActor;
        if (skills_active.battleEnded || currentManager == null || !currentManager.IsAlive)
        {
            SetMarkerVisible(false);
            return;
        }

        SetMarkerVisible(true);
        // v：当前行动者的世界坐标，供标记跟随。
        Vector3 v = currentManager.transform.position;
        transform.position = new Vector3(v.x, v.y, v.z - 0.05f);
        // e：当前标记的局部欧拉角，修改后用于更新旋转。
        Vector3 e = transform.localEulerAngles;
        e.z += speed * Time.deltaTime;
        transform.localEulerAngles = e;
    }

    void SetMarkerVisible(bool value)
    {
        if (markerRenderers == null || markerRenderers.Length == 0)
        {
            markerRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        // i：遍历 markerRenderers 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < markerRenderers.Length; i++)
        {
            if (markerRenderers[i] != null)
            {
                markerRenderers[i].enabled = value;
            }
        }
    }
}
