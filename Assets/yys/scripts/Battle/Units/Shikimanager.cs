// 管理战斗单位的生命、速度、死亡、复活与场景显示。
using UnityEngine;
using UnityEngine.UI;

public enum BattleSide
{
    Ally,
    Enemy
}

public class Shikimanager : MonoBehaviour
{
    public int Id;
    public shikigamiDatas curshiki;
    public bool friend;
    public BattleSide battleSide;
    public int stspeed;
    public float percent_turn;
    public int HP;
    public int maxHP;
    public Slider curhp;
    public bool isDead;

    public bool IsAlive
    {
        get { return !isDead; }
    }

    public int EffectiveSpeed
    {
        get
        {
            // 行动排序使用基础速度加上状态修正，最低速度为 1。
            BuffController buffController = GetComponent<BuffController>();
            int speedModifier = buffController == null ? 0 : buffController.GetSpeedModifier();
            return Mathf.Max(1, stspeed + speedModifier);
        }
    }

    // 写入生命值，并检查是否需要触发阵亡处理。
    public void SetHp(int hp)
    {
        HP = Mathf.Clamp(hp, 0, maxHP);
        if (curhp != null)
        {
            curhp.maxValue = maxHP;
            curhp.value = HP;
        }

        ApplyDeathIfNeeded();
    }

    // 负数扣血、正数治疗；以实际变化量驱动飘字并返回给结算器。
    // 涉及的调用：FloatingCombatTextController.Show()。
    public int ApplyHpChange(int amount)
    {
        if (amount == 0 || isDead)
        {
            return 0;
        }

        int beforeHp = HP;
        SetHp(HP + amount);
        int actualChange = HP - beforeHp;
        if (actualChange != 0)
        {
            FloatingCombatTextController.Show(this, actualChange);
        }

        return actualChange;
    }

    // 首次阵亡时隐藏单位表现、移除后续出手并记录死亡。
    // 涉及的调用：BattleRuntimeContext.RemoveUnit()、whole_speed.RemoveUnitFromTurnQueue()。
    public bool ApplyDeathIfNeeded()
    {
        if (isDead || HP > 0)
        {
            return false;
        }

        HP = 0;
        isDead = true;
        HideBattlePresentation();
        if (BattleRuntimeContext.Current != null)
        {
            BattleRuntimeContext.Current.RemoveUnit(Id);
        }
        else
        {
            whole_speed.RemoveUnitFromTurnQueue(Id);
        }
        BattleEventLog.Record(BattleEventType.UnitDefeated, null, this, null, 0, GetDisplayName());

        string message = GetDisplayName() + " 已阵亡";
        Debug.Log(message);
        BattleLogUI.Log(message);
        return true;
    }

    // 恢复阵亡单位的生命值与战场显示。
    // 涉及的调用：FloatingCombatTextController.Show()。
    public bool Revive(int hp)
    {
        if (!isDead || maxHP <= 0)
        {
            return false;
        }

        isDead = false;
        HP = Mathf.Clamp(hp, 1, maxHP);
        RestoreBattlePresentation();
        if (curhp != null)
        {
            curhp.maxValue = maxHP;
            curhp.value = HP;
        }
        FloatingCombatTextController.Show(this, HP);
        return true;
    }

    public string GetDisplayName()
    {
        if (curshiki != null && !string.IsNullOrEmpty(curshiki.shikigamiName))
        {
            return curshiki.shikigamiName;
        }

        return gameObject.name;
    }

    // 主要调用：Circle2DVisual.SetHighlighted()、Circle2DVisual.SetVisible()。
    void HideBattlePresentation()
    {
        Circle2DVisual visual = GetComponent<Circle2DVisual>();
        if (visual != null)
        {
            visual.SetHighlighted(false);
            visual.SetVisible(false);
        }

        SpriteRenderer[] spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].enabled = false;
            }
        }

        MeshRenderer[] meshRenderers = GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < meshRenderers.Length; i++)
        {
            if (meshRenderers[i] != null)
            {
                meshRenderers[i].enabled = false;
            }
        }

        Collider2D[] colliders2D = GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < colliders2D.Length; i++)
        {
            if (colliders2D[i] != null)
            {
                colliders2D[i].enabled = false;
            }
        }

        Collider[] colliders3D = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders3D.Length; i++)
        {
            if (colliders3D[i] != null)
            {
                colliders3D[i].enabled = false;
            }
        }

        if (curhp != null)
        {
            curhp.value = 0;
            curhp.gameObject.SetActive(false);
        }

        Canvas[] attachedCanvases = GetComponentsInChildren<Canvas>(true);
        for (int i = 0; i < attachedCanvases.Length; i++)
        {
            if (attachedCanvases[i] != null)
            {
                attachedCanvases[i].gameObject.SetActive(false);
            }
        }
    }

    // 主要调用：Circle2DVisual.SetVisible()。
    void RestoreBattlePresentation()
    {
        Circle2DVisual visual = GetComponent<Circle2DVisual>();
        visual?.SetVisible(true);

        SpriteRenderer[] spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < spriteRenderers.Length; i++) spriteRenderers[i].enabled = true;
        MeshRenderer[] meshRenderers = GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < meshRenderers.Length; i++) meshRenderers[i].enabled = true;
        Collider2D[] colliders2D = GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < colliders2D.Length; i++) colliders2D[i].enabled = true;
        Collider[] colliders3D = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders3D.Length; i++) colliders3D[i].enabled = true;
        if (curhp != null) curhp.gameObject.SetActive(true);
        Canvas[] attachedCanvases = GetComponentsInChildren<Canvas>(true);
        for (int i = 0; i < attachedCanvases.Length; i++) attachedCanvases[i].gameObject.SetActive(true);
    }
}
