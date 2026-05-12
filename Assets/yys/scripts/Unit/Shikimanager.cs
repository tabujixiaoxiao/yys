using System.Collections;
using System.Collections.Generic;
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

    public bool ApplyDeathIfNeeded()
    {
        if (isDead || HP > 0)
        {
            return false;
        }

        HP = 0;
        isDead = true;
        HideBattlePresentation();
        whole_speed.RemoveUnitFromTurnQueue(Id);

        string message = GetDisplayName() + " 已死亡";
        Debug.Log(message);
        BattleLogUI.Log(message);
        return true;
    }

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

    string GetDisplayName()
    {
        if (curshiki != null && !string.IsNullOrEmpty(curshiki.shikigamiName))
        {
            return curshiki.shikigamiName;
        }

        return gameObject.name;
    }
}
