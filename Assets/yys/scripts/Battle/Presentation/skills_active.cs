// 处理玩家技能点击、目标高亮和请求提交，把结算交给状态机。
using System.Collections.Generic;
using UnityEngine;
using Yys.Battle.Core;

public class skills_active : MonoBehaviour
{
    public skill curskill;
    public RectTransform[] skillHotspots;

    public static bool chosebool;
    public static bool nowactskill;
    public static bool battleEnded;
    public static int curind;
    public static int completedActorId = -1;
    public static string statusText = "技能：未选择";

    static readonly List<GameObject> highlightedTargets = new List<GameObject>();
    readonly List<Shikimanager> activeTargets = new List<Shikimanager>();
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
            for (int i = 0; i < highlightedTargets.Count; i++)
            {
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

        SkillData selectedSkill = actor.curshiki.shikskill[index];
        if (selectedSkill == null)
        {
            statusText = "技能 " + (index + 1) + "：技能数据缺失";
            return;
        }

        int cost = BattleSkillRules.GetEffectiveCost(selectedSkill, index);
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
        Shikimanager actor = BattleStateMachine.CurrentActor;
        if (actor == null || actor.curshiki == null || actor.curshiki.shikskill == null ||
            curind < 0 || curind >= actor.curshiki.shikskill.Length)
        {
            statusText = "当前技能数据已失效";
            return;
        }

        SkillData selectedSkill = actor.curshiki.shikskill[curind];
        activeTargets.Clear();
        if (selectedSkill.TargetCount <= 1)
        {
            activeTargets.Add(clickedTarget);
        }
        else
        {
            activeTargets.Add(clickedTarget);
            for (int i = 0; i < highlightedTargets.Count && activeTargets.Count < selectedSkill.TargetCount; i++)
            {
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
        BattleSkillRequest request = new BattleSkillRequest(
            actor,
            selectedSkill,
            curind,
            activeTargets,
            BattleActionSource.Player);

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

        for (int i = 0; i < skillHotspots.Length; i++)
        {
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
        List<Shikimanager> targets = BattleSkillRules.GetEligibleTargets(actor, selectedSkill);
        for (int i = 0; i < targets.Count; i++)
        {
            Shikimanager target = targets[i];
            if (target == null)
            {
                continue;
            }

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
        Camera activeCamera = Camera.main;
        if (activeCamera == null)
        {
            return null;
        }

        Vector2 worldPoint = activeCamera.ScreenToWorldPoint(Input.mousePosition);
        Collider2D hit2D = Physics2D.OverlapPoint(worldPoint);
        if (hit2D != null)
        {
            Shikimanager target2D = hit2D.GetComponentInParent<Shikimanager>();
            if (target2D != null && highlightedTargets.Contains(target2D.gameObject))
            {
                return target2D;
            }
        }

        Ray ray = activeCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray);
        for (int i = 0; i < hits.Length; i++)
        {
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
        Shikimanager nearest = null;
        float nearestDistance = float.MaxValue;
        for (int i = 0; i < highlightedTargets.Count; i++)
        {
            GameObject targetObject = highlightedTargets[i];
            Shikimanager target = targetObject == null ? null : targetObject.GetComponent<Shikimanager>();
            if (target == null)
            {
                continue;
            }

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
        for (int i = 0; i < highlightedTargets.Count; i++)
        {
            GameObject target = highlightedTargets[i];
            if (target == null)
            {
                continue;
            }

            Circle2DVisual visual = target.GetComponent<Circle2DVisual>();
            if (visual != null)
            {
                visual.SetHighlighted(false);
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
