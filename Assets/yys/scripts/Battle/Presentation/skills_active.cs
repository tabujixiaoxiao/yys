// 处理玩家技能点击、目标高亮和请求提交，把结算交给状态机。
using System.Collections.Generic;
using UnityEngine;
using Yys.Battle.Core;

public class skills_active : MonoBehaviour
{
    // 旧接口保留的当前技能信息。
    public skill curskill;
    // 检测玩家是否点击技能的区域。
    public RectTransform[] skillHotspots;

    // 是否处于选择目标的交互阶段。
    public static bool chosebool;
    // 旧版界面记录的技能操作状态。
    public static bool nowactskill;
    // 战斗结束后阻止继续接收点击的标志。
    public static bool battleEnded;
    // 玩家当前选择的技能槽下标。
    public static int curind;
    // 记录已完成行动的单位编号。
    public static int completedActorId = -1;
    // 当前显示给玩家的操作或结果提示。
    public static string statusText = "技能：未选择";

    // 界面上高亮的候选单位。
    static readonly List<GameObject> highlightedTargets = new List<GameObject>();
    // 最终放进行动请求的目标，可能只是高亮候选中的一部分。
    readonly List<Shikimanager> activeTargets = new List<Shikimanager>();
    // 绘制战斗提示的文字样式。
    GUIStyle statusLabelStyle;

    void Start()
    {
        ResetBattleState();
    }

    public static void ResetBattleState()
    {
        chosebool = false;
        nowactskill = false;
        battleEnded = false;
        completedActorId = -1;
        curind = 0;
        statusText = "技能：未选择";
        ClearStaticHighlights();
    }

    void OnGUI()
    {
        if (statusLabelStyle == null)
        {
            statusLabelStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 13,
                normal = { textColor = new Color(0.96f, 0.92f, 0.8f, 1f) }
            };
        }
        GUI.Box(new Rect(16f, 44f, 360f, 26f), statusText, statusLabelStyle);
    }

    void Update()
    {
        if (battleEnded || !BattleStateMachine.CanAcceptPlayerInput)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0) && TryClickSkillHotspot())
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            clickskill(0);
        }
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            clickskill(1);
        }
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            clickskill(2);
        }

        if (chosebool && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
        {
            // i：遍历 highlightedTargets 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < highlightedTargets.Count; i++)
            {
                // highlighted：当前是否以高亮状态显示。
                Shikimanager highlighted = highlightedTargets[i] == null
                    ? null
                    : highlightedTargets[i].GetComponent<Shikimanager>();
                if (highlighted == null) continue;
                SubmitSelectedSkill(highlighted);
                return;
            }
        }

        if (!chosebool || !Input.GetMouseButtonDown(0))
        {
            return;
        }

        // target：当前操作指向的目标。
        Shikimanager target = GetPointerTarget();
        if (target == null)
        {
            statusText = "技能 " + (curind + 1) + "：请选择高亮目标";
            return;
        }

        if (!highlightedTargets.Contains(target.gameObject))
        {
            statusText = "技能 " + (curind + 1) + "：目标不可选";
            return;
        }

        SubmitSelectedSkill(target);
    }

    // 接收技能按钮传来的索引，检查费用和范围，决定直接提交还是等待选目标。
    // 涉及的调用：BattleSkillRules.GetEffectiveCost()、BattleFireModel.CanSpend()。
    public void clickskill(int index)
    {
        if (battleEnded)
        {
            statusText = "战斗已结束";
            return;
        }

        if (!BattleStateMachine.CanAcceptPlayerInput)
        {
            statusText = "当前不是玩家操作阶段";
            return;
        }

        // actor：本次行动的发起角色，用来确定技能归属和所属阵营。
        Shikimanager actor = BattleStateMachine.CurrentActor;
        if (actor == null || !actor.IsAlive || !actor.friend || actor.curshiki == null)
        {
            statusText = "技能：当前行动单位无效";
            return;
        }

        if (actor.curshiki.shikskill == null || index < 0 || index >= actor.curshiki.shikskill.Length)
        {
            statusText = "技能 " + (index + 1) + "：技能槽缺失";
            return;
        }

        // selectedSkill：玩家当前技能槽对应的配置。
        SkillData selectedSkill = actor.curshiki.shikskill[index];
        if (selectedSkill == null)
        {
            statusText = "技能 " + (index + 1) + "：技能数据缺失";
            return;
        }

        // 从状态机的 PlayerInput 跟到这里。按钮传入的是技能槽下标，先取当前行动者该槽的配置，再预查鬼火。
        // 此时玩家还可以改选技能，所以 CanSpend 只判断余额，真正的 TrySpend 在 SkillEffectResolver 中执行。
        // cost：施放技能要消耗的鬼火。
        int cost = BattleSkillRules.GetEffectiveCost(selectedSkill, index);
        // fire：当前使用的鬼火模型。
        BattleFireModel fire = BattleRuntimeContext.Current?.Fire;
        if (fire == null || !fire.CanSpend(cost))
        {
            statusText = "技能 " + (index + 1) + "：鬼火不足（需要 " + cost +
                "，当前 " + (fire == null ? 0 : fire.CurrentFire) + "/" +
                (fire == null ? 0 : fire.MaxFire) + "）";
            BattleLogUI.Log(statusText);
            return;
        }

        curind = index;
        activeTargets.Clear();
        ClearStaticHighlights();

        // 自身技能已经知道目标，可以直接提交。其他技能先高亮候选单位并切到 TargetSelect，这次点击的处理就结束了。
        // 下一次选择目标时，从本脚本 Update 里的 SubmitSelectedSkill 继续读。等待期间状态机不会替玩家自动选人。
        if (selectedSkill.GetRangeKey() == "Self")
        {
            activeTargets.Add(actor);
            SubmitRequest(actor, selectedSkill);
            return;
        }

        chosebool = true;
        RefreshHighlights(actor, selectedSkill);
        BattleStateMachine.BeginTargetSelection();
    }

    // 用当前行动者、技能和已选目标构造请求，转交 SubmitRequest。
    void SubmitSelectedSkill(Shikimanager clickedTarget)
    {
        // actor：本次行动的发起角色，用来确定技能归属和所属阵营。
        Shikimanager actor = BattleStateMachine.CurrentActor;
        if (actor == null || actor.curshiki == null || actor.curshiki.shikskill == null ||
            curind < 0 || curind >= actor.curshiki.shikskill.Length)
        {
            statusText = "当前技能数据已失效";
            return;
        }

        // selectedSkill：玩家当前技能槽对应的配置。
        SkillData selectedSkill = actor.curshiki.shikskill[curind];
        activeTargets.Clear();
        // 每次都从本次点击的单位开始组装目标。多目标技能也只需点一次，后续按高亮列表补齐，跳过空对象和已选成员，最多取 TargetCount 个。
        if (selectedSkill.TargetCount <= 1)
        {
            activeTargets.Add(clickedTarget);
        }
        else
        {
            activeTargets.Add(clickedTarget);
            // i：遍历 highlightedTargets 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < highlightedTargets.Count && activeTargets.Count < selectedSkill.TargetCount; i++)
            {
                // target：当前操作指向的目标。
                Shikimanager target = highlightedTargets[i] == null
                    ? null
                    : highlightedTargets[i].GetComponent<Shikimanager>();
                if (target != null && !activeTargets.Contains(target))
                {
                    activeTargets.Add(target);
                }
            }
        }

        SubmitRequest(actor, selectedSkill);
    }

    // 将玩家选择交给状态机校验；输入层不直接改目标生命。
    // 涉及的调用：BattleStateMachine.SubmitPlayerAction()。
    void SubmitRequest(Shikimanager actor, SkillData selectedSkill)
    {
        // request：本次操作携带的请求数据。
        BattleSkillRequest request = new BattleSkillRequest(
            actor,
            selectedSkill,
            curind,
            activeTargets,
            BattleActionSource.Player);

        // error：调用失败时返回的具体原因。
        if (!BattleStateMachine.SubmitPlayerAction(request, out string error))
        {
            statusText = "技能提交失败：" + error;
            BattleLogUI.Log(statusText);
            return;
        }

        statusText = actor.GetDisplayName() + " 使用 " + selectedSkill.DisplayName;
        chosebool = false;
        ClearStaticHighlights();
        activeTargets.Clear();
    }

    bool TryClickSkillHotspot()
    {
        if (skillHotspots == null)
        {
            return false;
        }

        // i：遍历 skillHotspots 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < skillHotspots.Length; i++)
        {
            // hotspot：响应点击的区域。
            RectTransform hotspot = skillHotspots[i];
            if (hotspot != null && RectTransformUtility.RectangleContainsScreenPoint(hotspot, Input.mousePosition, null))
            {
                clickskill(i);
                return true;
            }
        }

        return false;
    }

    // 按当前技能的合法目标刷新战场高亮。
    // 涉及的调用：BattleSkillRules.GetEligibleTargets()、Circle2DVisual.SetVisible()。
    void RefreshHighlights(Shikimanager actor, SkillData selectedSkill)
    {
        // targets：这一轮选出的目标列表，后续按列表逐个处理。
        List<Shikimanager> targets = BattleSkillRules.GetEligibleTargets(actor, selectedSkill);
        // i：遍历 targets 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < targets.Count; i++)
        {
            // target：当前操作指向的目标。
            Shikimanager target = targets[i];
            if (target == null)
            {
                continue;
            }

            // visual：当前对象的显示组件。
            Circle2DVisual visual = target.GetComponent<Circle2DVisual>();
            if (visual != null)
            {
                if (!target.IsAlive)
                {
                    visual.SetVisible(true);
                }
                visual.SetHighlighted(true);
            }
            highlightedTargets.Add(target.gameObject);
        }

        statusText = "技能 " + (curind + 1) + "：可选目标 " + highlightedTargets.Count + " 个";
    }

    Shikimanager GetPointerTarget()
    {
        // activeCamera：用来把点击位置投影到场景的相机。
        Camera activeCamera = Camera.main;
        if (activeCamera == null)
        {
            return null;
        }

        // worldPoint：鼠标位置换算到世界坐标后的点。
        Vector2 worldPoint = activeCamera.ScreenToWorldPoint(Input.mousePosition);
        // hit2D：二维碰撞检测的结果。
        Collider2D hit2D = Physics2D.OverlapPoint(worldPoint);
        if (hit2D != null)
        {
            // target2D：通过二维碰撞找到的角色。
            Shikimanager target2D = hit2D.GetComponentInParent<Shikimanager>();
            if (target2D != null && highlightedTargets.Contains(target2D.gameObject))
            {
                return target2D;
            }
        }

        // ray：从相机穿过点击位置发出的检测射线。
        Ray ray = activeCamera.ScreenPointToRay(Input.mousePosition);
        // hits：本次多段效果的命中次数。
        RaycastHit[] hits = Physics.RaycastAll(ray);
        // i：遍历 hits 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < hits.Length; i++)
        {
            // target3D：通过三维检测找到的角色。
            Shikimanager target3D = hits[i].collider.GetComponentInParent<Shikimanager>();
            if (target3D != null && highlightedTargets.Contains(target3D.gameObject))
            {
                return target3D;
            }
        }

        return GetNearestHighlightedTarget(worldPoint);
    }

    Shikimanager GetNearestHighlightedTarget(Vector2 worldPoint)
    {
        // nearest：到目前为止最靠近点击点的候选角色。
        Shikimanager nearest = null;
        // nearestDistance：当前最短距离，用来比较下一个候选。
        float nearestDistance = float.MaxValue;
        // i：遍历 highlightedTargets 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < highlightedTargets.Count; i++)
        {
            // targetObject：当前候选目标的场景节点。
            GameObject targetObject = highlightedTargets[i];
            // target：当前操作指向的目标。
            Shikimanager target = targetObject == null ? null : targetObject.GetComponent<Shikimanager>();
            if (target == null)
            {
                continue;
            }

            // distance：当前点到参照点的距离。
            float distance = Vector2.Distance(worldPoint, target.transform.position);
            if (distance <= 0.85f && distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = target;
            }
        }

        return nearest;
    }

    public static void EndBattle(string message)
    {
        battleEnded = true;
        chosebool = false;
        nowactskill = false;
        completedActorId = -1;
        statusText = message;
        ClearStaticHighlights();
        Debug.Log(message);
        BattleLogUI.Log(message);
    }

    // 主要调用：Circle2DVisual.SetHighlighted()、Circle2DVisual.SetVisible()。
    static void ClearStaticHighlights()
    {
        // i：遍历 highlightedTargets 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < highlightedTargets.Count; i++)
        {
            // target：当前操作指向的目标。
            GameObject target = highlightedTargets[i];
            if (target == null)
            {
                continue;
            }

            // visual：当前对象的显示组件。
            Circle2DVisual visual = target.GetComponent<Circle2DVisual>();
            if (visual != null)
            {
                visual.SetHighlighted(false);
                // unit：当前处理的战斗单位。
                Shikimanager unit = target.GetComponent<Shikimanager>();
                if (unit != null && !unit.IsAlive)
                {
                    visual.SetVisible(false);
                }
            }
        }

        highlightedTargets.Clear();
    }
}
