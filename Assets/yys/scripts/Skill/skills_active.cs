using System.Collections.Generic;
using UnityEngine;

// Handles skill button input, target selection, skill settlement, and battle log output.
public class skills_active : MonoBehaviour
{
    public skill curskill;
    public RectTransform[] skillHotspots;
    public static bool chosebool = false;
    public static bool nowactskill = false;
    public static bool battleEnded = false;
    public static int curind;
    public static int completedActorId = -1;
    public static string statusText = "技能：未选择";

    private static readonly List<GameObject> highlightedTargets = new List<GameObject>();
    private readonly List<GameObject> activeTargets = new List<GameObject>();

    public void Start()
    {
        ResetBattleState();
        ClearHighlights();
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
        GUI.Label(new Rect(20f, 52f, 560f, 32f), statusText);
    }

    void Update()
    {
        if (battleEnded)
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

        if (!chosebool)
        {
            return;
        }

        if (!Input.GetMouseButtonDown(0))
        {
            return;
        }

        Shikimanager targetManager = GetPointerTarget();
        if (targetManager == null)
        {
            statusText = "技能 " + (curind + 1) + "：请选择高亮目标";
            return;
        }

        if (!highlightedTargets.Contains(targetManager.gameObject))
        {
            statusText = "技能 " + (curind + 1) + "：目标不可选";
            return;
        }

        GameObject actor = GetCurrentActor();
        if (actor == null)
        {
            statusText = "技能 " + (curind + 1) + "：当前行动单位丢失";
            return;
        }

        ChooseTargets(actor, targetManager.gameObject);
        SettleSkill(actor);
        SpendSkillCost(actor);
        ClearHighlights();
        FlashTargets();
        if (!battleEnded)
        {
            CompleteAction(actor);
        }
    }

    public void clickskill(int index)
    {
        if (battleEnded)
        {
            statusText = "战斗已结束";
            return;
        }

        GameObject actor = GetCurrentActor();
        if (actor == null)
        {
            statusText = "技能：行动数据未就绪";
            return;
        }

        Shikimanager actorManager = actor.GetComponent<Shikimanager>();
        if (actorManager == null || !actorManager.IsAlive || actorManager.curshiki == null)
        {
            statusText = "技能：当前行动单位缺少式神数据";
            return;
        }

        if (actorManager.curshiki.shikskill == null || index < 0 || index >= actorManager.curshiki.shikskill.Length)
        {
            statusText = "技能 " + (index + 1) + "：技能槽缺失";
            return;
        }

        SkillData selectedSkill = actorManager.curshiki.shikskill[index];
        if (selectedSkill == null)
        {
            statusText = "技能 " + (index + 1) + "：技能数据缺失";
            return;
        }

        int skillCost = GetEffectiveSkillCost(selectedSkill, index);
        if (actorManager.friend && !firrturn_man.CanSpend(skillCost))
        {
            statusText = "技能 " + (index + 1) + "：鬼火不足（需要 " + skillCost +
                "，当前 " + firrturn_man.CurrentFire + "/" + firrturn_man.MaxFire + "）";
            BattleLogUI.Log(statusText);
            return;
        }

        curind = index;
        activeTargets.Clear();

        string targetRange = GetSkillRange(selectedSkill);
        if (targetRange == "Self")
        {
            activeTargets.Add(actor);
            SettleSkill(actor);
            SpendSkillCost(actor);
            ClearHighlights();
            FlashTargets();
            statusText = "技能 " + (curind + 1) + "：已对自身释放";
            if (!battleEnded)
            {
                CompleteAction(actor);
            }
            return;
        }

        chosebool = true;
        RefreshHighlights(actorManager.friend, targetRange);
    }

    GameObject GetCurrentActor()
    {
        if (whole_speed.arrobjes_pub == null || whole_speed.arrobjes_pub.Length == 0)
        {
            return null;
        }

        if (whole_speed.curturn < 0 || whole_speed.curturn >= whole_speed.arrobjes_pub.Length)
        {
            return null;
        }

        GameObject actor = whole_speed.arrobjes_pub[whole_speed.curturn];
        Shikimanager actorManager = actor == null ? null : actor.GetComponent<Shikimanager>();
        if (actorManager == null || !actorManager.IsAlive)
        {
            return null;
        }

        return actor;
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
            if (target2D != null && target2D.IsAlive)
            {
                return target2D;
            }
        }

        Ray ray = activeCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray);
        for (int i = 0; i < hits.Length; i++)
        {
            Shikimanager target3D = hits[i].collider.GetComponentInParent<Shikimanager>();
            if (target3D != null && target3D.IsAlive)
            {
                return target3D;
            }
        }

        return GetNearestHighlightedTarget(worldPoint);
    }

    void SettleSkill(GameObject actor)
    {
        Shikimanager actorManager = actor.GetComponent<Shikimanager>();
        if (actorManager == null || !actorManager.IsAlive || actorManager.curshiki == null || actorManager.curshiki.shikskill == null)
        {
            return;
        }

        if (curind < 0 || curind >= actorManager.curshiki.shikskill.Length)
        {
            return;
        }

        SkillData selectedSkill = actorManager.curshiki.shikskill[curind];
        if (selectedSkill == null)
        {
            return;
        }

        BattleLogUI.Log(GetUnitDisplayName(actorManager) + " 使用 " + GetSkillDisplayName(selectedSkill));

        for (int i = 0; i < activeTargets.Count; i++)
        {
            GameObject target = activeTargets[i];
            if (target == null)
            {
                continue;
            }

            Shikimanager targetManager = target.GetComponent<Shikimanager>();
            if (targetManager == null || !targetManager.IsAlive)
            {
                continue;
            }

            int damageValue = selectedSkill.GetDamageValue();
            if (damageValue != 0)
            {
                int actualDamage = Mathf.Max(0, -targetManager.ApplyHpChange(-Mathf.Max(0, damageValue)));
                UpdateHpStatus(targetManager);
                if (actualDamage > 0)
                {
                    BattleLogUI.Log(GetUnitDisplayName(actorManager) + " 使用 " + GetSkillDisplayName(selectedSkill) +
                        "，对 " + GetUnitDisplayName(targetManager) + " 造成 " + actualDamage + " 点伤害");
                }

                if (!targetManager.IsAlive)
                {
                    continue;
                }
            }

            int healValue = selectedSkill.GetHealValue();
            if (healValue != 0 && targetManager.IsAlive)
            {
                int actualHeal = Mathf.Max(0, targetManager.ApplyHpChange(Mathf.Max(0, healValue)));
                UpdateHpStatus(targetManager);
                if (actualHeal > 0)
                {
                    BattleLogUI.Log(GetUnitDisplayName(actorManager) + " 使用 " + GetSkillDisplayName(selectedSkill) +
                        "，使 " + GetUnitDisplayName(targetManager) + " 恢复 " + actualHeal + " 点生命");
                }
            }

            if (targetManager.IsAlive)
            {
                ApplySpecialEffects(actorManager, targetManager, selectedSkill);
                ApplyBuffs(actorManager, targetManager, selectedSkill);
            }
        }

        ClearDeadTargets();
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
            if (hotspot == null)
            {
                continue;
            }

            if (RectTransformUtility.RectangleContainsScreenPoint(hotspot, Input.mousePosition, null))
            {
                clickskill(i);
                return true;
            }
        }

        return false;
    }

    void ApplySpecialEffects(Shikimanager actorManager, Shikimanager targetManager, SkillData selectedSkill)
    {
        if (targetManager == null)
        {
            return;
        }

        if (selectedSkill.speedBuffValue != 0)
        {
            int oldSpeed = targetManager.EffectiveSpeed;
            targetManager.stspeed = Mathf.Max(1, targetManager.stspeed + selectedSkill.speedBuffValue);
            whole_speed.RequestTurnQueueRebuild();
            statusText = "速度：" + targetManager.gameObject.name + " 当前 " + targetManager.EffectiveSpeed;
            BattleLogUI.Log(GetUnitDisplayName(actorManager) + " 使用 " + GetSkillDisplayName(selectedSkill) +
                "，使 " + GetUnitDisplayName(targetManager) + " 速度从 " + oldSpeed + " 变为 " + targetManager.EffectiveSpeed);
        }

        if (selectedSkill.pullBarPercent == 0 && selectedSkill.pushBarPercent == 0)
        {
            return;
        }

        List<Cur_Turn_Id> curTurns = whole_speed.cur_turns_ids;
        if (curTurns == null || curTurns.Count == 0)
        {
            return;
        }

        for (int i = 0; i < curTurns.Count; i++)
        {
            if (curTurns[i].turn_id == targetManager.Id)
            {
                float maxPercent = curTurns[0].cur_percent;
                float nextPercent = curTurns[i].cur_percent + selectedSkill.pullBarPercent - selectedSkill.pushBarPercent;
                curTurns[i].cur_percent = Mathf.Clamp(nextPercent, -999f, maxPercent + 1f);
                statusText = "行动条：" + targetManager.gameObject.name + " " + curTurns[i].cur_percent;
                if (selectedSkill.pullBarPercent != 0)
                {
                    BattleLogUI.Log(GetUnitDisplayName(actorManager) + " 使用 " + GetSkillDisplayName(selectedSkill) +
                        "，使 " + GetUnitDisplayName(targetManager) + " 行动条增加 " +
                        Mathf.RoundToInt(selectedSkill.pullBarPercent * 100f) + "%");
                }

                if (selectedSkill.pushBarPercent != 0)
                {
                    BattleLogUI.Log(GetUnitDisplayName(actorManager) + " 使用 " + GetSkillDisplayName(selectedSkill) +
                        "，使 " + GetUnitDisplayName(targetManager) + " 行动条减少 " +
                        Mathf.RoundToInt(selectedSkill.pushBarPercent * 100f) + "%");
                }
                return;
            }
        }
    }

    void UpdateHpStatus(Shikimanager targetManager)
    {
        if (targetManager == null)
        {
            return;
        }

        statusText = "生命：" + targetManager.gameObject.name + " " + targetManager.HP + "/" + targetManager.maxHP;
        if (targetManager.HP <= 0)
        {
            CheckBattleResult();
        }
    }

    void ApplyBuffs(Shikimanager actorManager, Shikimanager targetManager, SkillData selectedSkill)
    {
        // 技能的直接效果结算完后，再按技能配置尝试给目标附加 Buff。
        if (selectedSkill == null || selectedSkill.buffsToApply == null || selectedSkill.buffsToApply.Length == 0)
        {
            return;
        }

        float hitRate = Mathf.Clamp01(selectedSkill.buffHitRate);
        if (hitRate <= 0f)
        {
            return;
        }

        BuffController buffController = targetManager.GetComponent<BuffController>();
        if (buffController == null)
        {
            buffController = targetManager.gameObject.AddComponent<BuffController>();
        }

        for (int i = 0; i < selectedSkill.buffsToApply.Length; i++)
        {
            BuffData buffData = selectedSkill.buffsToApply[i];
            if (buffData == null)
            {
                continue;
            }

            if (hitRate < 1f && Random.value > hitRate)
            {
                BattleLogUI.Log(GetUnitDisplayName(actorManager) + " 的 " + GetSkillDisplayName(selectedSkill) +
                    " 未能附加 " + buffData.DisplayName);
                continue;
            }

            buffController.AddBuff(buffData, actorManager);
        }
    }

    void ChooseTargets(GameObject actor, GameObject clickedTarget)
    {
        activeTargets.Clear();
        Shikimanager actorManager = actor.GetComponent<Shikimanager>();
        if (actorManager == null || actorManager.curshiki == null || actorManager.curshiki.shikskill == null)
        {
            return;
        }

        SkillData selectedSkill = actorManager.curshiki.shikskill[curind];
        if (selectedSkill == null)
        {
            return;
        }

        if (selectedSkill.TargetCount <= 1)
        {
            if (IsSelectableUnit(clickedTarget))
            {
                activeTargets.Add(clickedTarget);
            }
            return;
        }

        for (int i = 0; i < highlightedTargets.Count; i++)
        {
            if (IsSelectableUnit(highlightedTargets[i]))
            {
                activeTargets.Add(highlightedTargets[i]);
            }
        }

        if (activeTargets.Count == 0 && IsSelectableUnit(clickedTarget))
        {
            activeTargets.Add(clickedTarget);
        }
    }

    void RefreshHighlights(bool actorIsFriend, string range)
    {
        ClearHighlightVisuals();
        if (whole_speed.arrobjes_pub == null)
        {
            statusText = "技能 " + (curind + 1) + "：单位列表缺失";
            return;
        }

        for (int i = 0; i < whole_speed.arrobjes_pub.Length; i++)
        {
            GameObject target = whole_speed.arrobjes_pub[i];
            if (target == null || !ShouldHighlight(target, actorIsFriend, range))
            {
                continue;
            }

            Circle2DVisual visual = target.GetComponent<Circle2DVisual>();
            if (visual != null)
            {
                visual.SetHighlighted(true);
            }

            highlightedTargets.Add(target);
        }

        statusText = "技能 " + (curind + 1) + "：可选目标 " + highlightedTargets.Count + " 个";
    }

    bool ShouldHighlight(GameObject target, bool actorIsFriend, string range)
    {
        Shikimanager targetManager = target.GetComponent<Shikimanager>();
        if (targetManager == null || !targetManager.IsAlive)
        {
            return false;
        }

        if (range == "All")
        {
            return true;
        }

        if (range == "Enemy")
        {
            return targetManager.friend != actorIsFriend;
        }

        if (range == "Friendly")
        {
            return targetManager.friend == actorIsFriend;
        }

        return false;
    }

    string GetSkillRange(SkillData selectedSkill)
    {
        if (selectedSkill == null)
        {
            return "Enemy";
        }

        return selectedSkill.GetRangeKey();
    }

    Shikimanager GetNearestHighlightedTarget(Vector2 worldPoint)
    {
        Shikimanager nearestTarget = null;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < highlightedTargets.Count; i++)
        {
            GameObject target = highlightedTargets[i];
            if (!IsSelectableUnit(target))
            {
                continue;
            }

            float distance = Vector2.Distance(worldPoint, target.transform.position);
            if (distance > 0.85f || distance >= nearestDistance)
            {
                continue;
            }

            nearestDistance = distance;
            nearestTarget = target.GetComponent<Shikimanager>();
        }

        return nearestTarget;
    }

    void FlashTargets()
    {
        for (int i = 0; i < activeTargets.Count; i++)
        {
            GameObject target = activeTargets[i];
            if (!IsSelectableUnit(target))
            {
                continue;
            }

            Circle2DVisual visual = target.GetComponent<Circle2DVisual>();
            if (visual != null)
            {
                visual.FlashHit();
            }
        }
    }

    string GetSkillDisplayName(SkillData selectedSkill)
    {
        if (selectedSkill == null)
        {
            return "未知技能";
        }

        return selectedSkill.DisplayName;
    }

    string GetUnitDisplayName(Shikimanager manager)
    {
        if (manager == null)
        {
            return "未知目标";
        }

        string side = manager.friend ? "我方" : "敌方";
        if (manager.curshiki != null && !string.IsNullOrEmpty(manager.curshiki.shikigamiName))
        {
            return side + manager.curshiki.shikigamiName;
        }

        return side + GetReadableIndex(manager.gameObject.name);
    }

    string GetReadableIndex(string objectName)
    {
        if (string.IsNullOrEmpty(objectName))
        {
            return "单位";
        }

        char last = objectName[objectName.Length - 1];
        if (last >= '0' && last <= '9')
        {
            int number = last - '0' + 1;
            if (number == 1)
            {
                return "一号";
            }
            if (number == 2)
            {
                return "二号";
            }
            if (number == 3)
            {
                return "三号";
            }
        }

        return objectName;
    }

    void CompleteAction(GameObject actor)
    {
        Shikimanager actorManager = actor == null ? null : actor.GetComponent<Shikimanager>();
        firrturn_man.NotifyActionCompleted(actorManager);
        completedActorId = actorManager == null ? -1 : actorManager.Id;
        nowactskill = true;
    }

    void SpendSkillCost(GameObject actor)
    {
        Shikimanager actorManager = actor == null ? null : actor.GetComponent<Shikimanager>();
        if (actorManager == null || !actorManager.friend || actorManager.curshiki == null || actorManager.curshiki.shikskill == null)
        {
            return;
        }

        if (curind < 0 || curind >= actorManager.curshiki.shikskill.Length)
        {
            return;
        }

        SkillData selectedSkill = actorManager.curshiki.shikskill[curind];
        int skillCost = GetEffectiveSkillCost(selectedSkill, curind);
        if (skillCost <= 0)
        {
            return;
        }

        if (firrturn_man.Spend(skillCost))
        {
            BattleLogUI.Log(GetUnitDisplayName(actorManager) + " 消耗鬼火 " + skillCost +
                "，剩余 " + firrturn_man.CurrentFire + "/" + firrturn_man.MaxFire);
        }
    }

    int GetEffectiveSkillCost(SkillData skill, int skillIndex)
    {
        if (skill == null || skillIndex <= 0)
        {
            return 0;
        }

        return Mathf.Max(0, skill.cost);
    }

    bool IsSelectableUnit(GameObject target)
    {
        if (target == null)
        {
            return false;
        }

        Shikimanager manager = target.GetComponent<Shikimanager>();
        return manager != null && manager.IsAlive;
    }

    void ClearDeadTargets()
    {
        for (int i = activeTargets.Count - 1; i >= 0; i--)
        {
            if (!IsSelectableUnit(activeTargets[i]))
            {
                activeTargets.RemoveAt(i);
            }
        }

        for (int i = highlightedTargets.Count - 1; i >= 0; i--)
        {
            if (!IsSelectableUnit(highlightedTargets[i]))
            {
                highlightedTargets.RemoveAt(i);
            }
        }
    }

    void CheckBattleResult()
    {
        if (battleEnded)
        {
            return;
        }

        if (BattleResultController.CheckBattleResult(out bool allyVictory))
        {
            EndBattle(allyVictory ? "我方胜利" : "敌方胜利");
        }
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

    void ClearHighlights()
    {
        chosebool = false;
        ClearHighlightVisuals();
    }

    void ClearHighlightVisuals()
    {
        ClearStaticHighlights();
    }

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
            }
        }

        highlightedTargets.Clear();
    }
}
