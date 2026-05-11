using System.Collections.Generic;
using UnityEngine;

public class skills_active : MonoBehaviour
{
    public skill curskill;
    public RectTransform[] skillHotspots;
    public static bool chosebool = false;
    public static bool nowactskill = false;
    public static int curind;
    public static string statusText = "Skill: none";

    private static readonly List<GameObject> highlightedTargets = new List<GameObject>();
    private readonly List<GameObject> activeTargets = new List<GameObject>();

    public void Start()
    {
        chosebool = false;
        nowactskill = false;
        statusText = "Skill: none";
        ClearHighlights();
    }

    void OnGUI()
    {
        GUI.Label(new Rect(20f, 52f, 560f, 32f), statusText);
    }

    void Update()
    {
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
            statusText = "Skill " + curind + ": click a highlighted unit";
            return;
        }

        if (!highlightedTargets.Contains(targetManager.gameObject))
        {
            statusText = "Skill " + curind + ": target not selectable";
            return;
        }

        GameObject actor = GetCurrentActor();
        if (actor == null)
        {
            statusText = "Skill " + curind + ": actor missing";
            return;
        }

        ChooseTargets(actor, targetManager.gameObject);
        SettleSkill(actor);
        ClearHighlights();
        FlashTargets();
        nowactskill = true;
    }

    public void clickskill(int index)
    {
        GameObject actor = GetCurrentActor();
        if (actor == null)
        {
            statusText = "Skill: turn data not ready";
            return;
        }

        Shikimanager actorManager = actor.GetComponent<Shikimanager>();
        if (actorManager == null || actorManager.curshiki == null)
        {
            statusText = "Skill: actor has no shiki data";
            return;
        }

        if (actorManager.curshiki.shikskill == null || index < 0 || index >= actorManager.curshiki.shikskill.Length)
        {
            statusText = "Skill " + index + ": missing slot";
            return;
        }

        SkillData selectedSkill = actorManager.curshiki.shikskill[index];
        if (selectedSkill == null)
        {
            statusText = "Skill " + index + ": missing data";
            return;
        }

        curind = index;
        activeTargets.Clear();

        string targetRange = GetSkillRange(selectedSkill);
        if (targetRange == "Self")
        {
            activeTargets.Add(actor);
            SettleSkill(actor);
            ClearHighlights();
            FlashTargets();
            statusText = "Skill " + curind + ": self used";
            nowactskill = true;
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

        return whole_speed.arrobjes_pub[whole_speed.curturn];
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
            if (target2D != null)
            {
                return target2D;
            }
        }

        Ray ray = activeCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray);
        for (int i = 0; i < hits.Length; i++)
        {
            Shikimanager target3D = hits[i].collider.GetComponentInParent<Shikimanager>();
            if (target3D != null)
            {
                return target3D;
            }
        }

        return GetNearestHighlightedTarget(worldPoint);
    }

    void SettleSkill(GameObject actor)
    {
        Shikimanager actorManager = actor.GetComponent<Shikimanager>();
        if (actorManager == null || actorManager.curshiki == null || actorManager.curshiki.shikskill == null)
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

        for (int i = 0; i < activeTargets.Count; i++)
        {
            GameObject target = activeTargets[i];
            if (target == null)
            {
                continue;
            }

            Shikimanager targetManager = target.GetComponent<Shikimanager>();
            if (targetManager == null)
            {
                continue;
            }

            if (selectedSkill.damage != 0)
            {
                SetHp(targetManager, Mathf.Max(targetManager.HP - selectedSkill.damage, 0));
            }

            if (selectedSkill.heal != 0)
            {
                SetHp(targetManager, Mathf.Min(targetManager.HP + selectedSkill.heal, targetManager.maxHP));
            }

            ApplySpecialEffects(targetManager, selectedSkill);
        }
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

    void ApplySpecialEffects(Shikimanager targetManager, SkillData selectedSkill)
    {
        if (targetManager == null)
        {
            return;
        }

        if (selectedSkill.speedBuffValue != 0)
        {
            targetManager.stspeed = Mathf.Max(1, targetManager.stspeed + selectedSkill.speedBuffValue);
            statusText = "Speed: " + targetManager.gameObject.name + " now " + targetManager.stspeed;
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
                statusText = "Turn bar: " + targetManager.gameObject.name + " " + curTurns[i].cur_percent;
                return;
            }
        }
    }

    void SetHp(Shikimanager targetManager, int hp)
    {
        targetManager.HP = hp;
        if (targetManager.curhp != null)
        {
            targetManager.curhp.maxValue = targetManager.maxHP;
            targetManager.curhp.value = targetManager.HP;
        }

        statusText = "Hit: " + targetManager.gameObject.name + " HP " + targetManager.HP + "/" + targetManager.maxHP;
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

        if (selectedSkill.counts <= 1)
        {
            if (clickedTarget != null)
            {
                activeTargets.Add(clickedTarget);
            }
            return;
        }

        for (int i = 0; i < highlightedTargets.Count; i++)
        {
            if (highlightedTargets[i] != null)
            {
                activeTargets.Add(highlightedTargets[i]);
            }
        }

        if (activeTargets.Count == 0 && clickedTarget != null)
        {
            activeTargets.Add(clickedTarget);
        }
    }

    void RefreshHighlights(bool actorIsFriend, string range)
    {
        ClearHighlightVisuals();
        if (whole_speed.arrobjes_pub == null)
        {
            statusText = "Skill " + curind + ": unit list missing";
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

        statusText = "Skill " + curind + ": " + highlightedTargets.Count + " selectable target(s)";
    }

    bool ShouldHighlight(GameObject target, bool actorIsFriend, string range)
    {
        Shikimanager targetManager = target.GetComponent<Shikimanager>();
        if (targetManager == null)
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

        if (!string.IsNullOrEmpty(selectedSkill.range))
        {
            return selectedSkill.range.Trim();
        }

        if (selectedSkill.targetType == TargetType.Self)
        {
            return "Self";
        }

        if (selectedSkill.targetType == TargetType.AllySingle ||
            selectedSkill.targetType == TargetType.Frinedsingle)
        {
            return "Friendly";
        }

        if (selectedSkill.targetType == TargetType.EnemySingle)
        {
            return "Enemy";
        }

        return "All";
    }

    Shikimanager GetNearestHighlightedTarget(Vector2 worldPoint)
    {
        Shikimanager nearestTarget = null;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < highlightedTargets.Count; i++)
        {
            GameObject target = highlightedTargets[i];
            if (target == null)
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
            if (target == null)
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

    void ClearHighlights()
    {
        chosebool = false;
        ClearHighlightVisuals();
    }

    void ClearHighlightVisuals()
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
