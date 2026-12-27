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
    // 用于查找当前对象的标识。
    public int Id;
    // 场景单位当前绑定的角色配置。
    public shikigamiDatas curshiki;
    // 是否为我方单位，影响选敌和鬼火归属。
    public bool friend;
    // 单位所属的战斗阵营。
    public BattleSide battleSide;
    // 计算状态修正前的基础速度。
    public int stspeed;
    // 兼容旧行动条的进度值。
    public float percent_turn;
    // 当前生命值。
    public int HP;
    // 角色生命值上限。
    public int maxHP;
    // 把角色当前生命同步到画面的 Slider 血条组件。
    public Slider curhp;
    // 是否已进入死亡状态。
    public bool isDead;

    // 该单位是否仍然存活。
    public bool IsAlive
    {
        get { return !isDead; }
    }

    // 把速度状态修正计入后用于排期的速度。
    public int EffectiveSpeed
    {
        get
        {
            // 行动排序使用基础速度加上状态修正，最低速度为 1。
            // buffController：负责处理角色状态的组件。
            BuffController buffController = GetComponent<BuffController>();
            // speedModifier：状态对基础速度的合计修正。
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

        // beforeHp：本次变化前的生命值。
        int beforeHp = HP;
        SetHp(HP + amount);
        // actualChange：限制到合法生命范围后的实际增减量。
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

        // message：用于反馈结果或失败原因的文字。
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
        // visual：当前对象的显示组件。
        Circle2DVisual visual = GetComponent<Circle2DVisual>();
        if (visual != null)
        {
            visual.SetHighlighted(false);
            visual.SetVisible(false);
        }

        // spriteRenderers：随角色一起切换显示的图片渲染器。
        SpriteRenderer[] spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        // i：遍历 spriteRenderers 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].enabled = false;
            }
        }

        // meshRenderers：角色下的网格渲染器集合。
        MeshRenderer[] meshRenderers = GetComponentsInChildren<MeshRenderer>(true);
        // i：遍历 meshRenderers 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < meshRenderers.Length; i++)
        {
            if (meshRenderers[i] != null)
            {
                meshRenderers[i].enabled = false;
            }
        }

        // colliders2D：角色下的二维碰撞组件。
        Collider2D[] colliders2D = GetComponentsInChildren<Collider2D>(true);
        // i：遍历 colliders2D 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < colliders2D.Length; i++)
        {
            if (colliders2D[i] != null)
            {
                colliders2D[i].enabled = false;
            }
        }

        // colliders3D：角色下的三维碰撞组件。
        Collider[] colliders3D = GetComponentsInChildren<Collider>(true);
        // i：遍历 colliders3D 时的下标，从当前位置取出本轮要处理的元素。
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

        // attachedCanvases：挂在角色下的画布集合。
        Canvas[] attachedCanvases = GetComponentsInChildren<Canvas>(true);
        // i：遍历 attachedCanvases 时的下标，从当前位置取出本轮要处理的元素。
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
        // visual：当前对象的显示组件。
        Circle2DVisual visual = GetComponent<Circle2DVisual>();
        visual?.SetVisible(true);

        // spriteRenderers：随角色一起切换显示的图片渲染器。
        SpriteRenderer[] spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        // i：遍历 spriteRenderers 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < spriteRenderers.Length; i++) spriteRenderers[i].enabled = true;
        // meshRenderers：角色下的网格渲染器集合。
        MeshRenderer[] meshRenderers = GetComponentsInChildren<MeshRenderer>(true);
        // i：遍历 meshRenderers 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < meshRenderers.Length; i++) meshRenderers[i].enabled = true;
        // colliders2D：角色下的二维碰撞组件。
        Collider2D[] colliders2D = GetComponentsInChildren<Collider2D>(true);
        // i：遍历 colliders2D 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < colliders2D.Length; i++) colliders2D[i].enabled = true;
        // colliders3D：角色下的三维碰撞组件。
        Collider[] colliders3D = GetComponentsInChildren<Collider>(true);
        // i：遍历 colliders3D 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < colliders3D.Length; i++) colliders3D[i].enabled = true;
        if (curhp != null) curhp.gameObject.SetActive(true);
        // attachedCanvases：挂在角色下的画布集合。
        Canvas[] attachedCanvases = GetComponentsInChildren<Canvas>(true);
        // i：遍历 attachedCanvases 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < attachedCanvases.Length; i++) attachedCanvases[i].gameObject.SetActive(true);
    }
}
