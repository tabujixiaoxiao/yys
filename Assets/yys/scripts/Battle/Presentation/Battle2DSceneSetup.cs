// 配置战斗场景的二维相机、单位外观和行动标记。
using UnityEngine;

[ExecuteAlways]
public class Battle2DSceneSetup : MonoBehaviour
{
    // 渲染战斗场景的相机。
    public Camera battleCamera;
    // 战斗场地的地面对象。
    public GameObject ground;
    // 参与当前流程的单位集合。
    public GameObject[] units;
    // 标识当前行动者的场景对象。
    public GameObject turnIndicator;
    // 绘制回合提示时使用的文字样式。
    GUIStyle turnLabelStyle;

    void OnEnable()
    {
        Apply();
    }

    void Awake()
    {
        Apply();
    }

    void OnValidate()
    {
        Apply();
    }

    void OnGUI()
    {
        if (turnLabelStyle == null)
        {
            turnLabelStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 13,
                normal = { textColor = new Color(0.96f, 0.92f, 0.8f, 1f) }
            };
        }
        GUI.Box(new Rect(16f, 14f, 250f, 26f), GetCurrentTurnText(), turnLabelStyle);
    }

    // 统一配置相机、地面、单位显示和行动标记。
    public void Apply()
    {
        ConfigureCamera();
        DisableGround();
        ConfigureUnits();
        ConfigureTurnIndicator();
    }

    void ConfigureCamera()
    {
        if (battleCamera == null)
        {
            battleCamera = Camera.main;
        }

        if (battleCamera == null)
        {
            return;
        }

        battleCamera.orthographic = true;
        battleCamera.orthographicSize = 4.8f;
        battleCamera.transform.position = new Vector3(0f, 2.2f, -10f);
        battleCamera.transform.rotation = Quaternion.identity;
    }

    void DisableGround()
    {
        if (ground == null)
        {
            return;
        }

        // groundRenderer：负责显示场地的渲染器。
        MeshRenderer groundRenderer = ground.GetComponent<MeshRenderer>();
        if (groundRenderer != null)
        {
            groundRenderer.enabled = false;
        }

        // groundColliders：地面挂载的碰撞组件。
        Collider[] groundColliders = ground.GetComponents<Collider>();
        // i：遍历 groundColliders 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < groundColliders.Length; i++)
        {
            groundColliders[i].enabled = false;
        }
    }

    // 主要调用：Circle2DVisual.SetHighlighted()、Circle2DVisual.SetVisible()。
    void ConfigureUnits()
    {
        if (units == null)
        {
            return;
        }

        // i：遍历 units 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < units.Length; i++)
        {
            // unit：当前处理的战斗单位。
            GameObject unit = units[i];
            if (unit == null)
            {
                continue;
            }

            // column：布局中的列号。
            int column = i % 3;
            // upperRow：当前单位是否放在上排。
            bool upperRow = i >= 3;
            unit.transform.position = new Vector3((column - 1) * 4f, upperRow ? 3.6f : 0.8f, 0f);

            // shiki：正在读取或显示的角色。
            Shikimanager shiki = unit.GetComponent<Shikimanager>();
            if (shiki != null)
            {
                shiki.friend = !upperRow;
                shiki.battleSide = upperRow ? BattleSide.Enemy : BattleSide.Ally;
            }

            // meshRenderer：显示三维网格的渲染组件。
            MeshRenderer meshRenderer = unit.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                meshRenderer.enabled = false;
            }

            // visual：当前对象的显示组件。
            Circle2DVisual visual = unit.GetComponent<Circle2DVisual>();
            if (visual == null)
            {
                visual = unit.AddComponent<Circle2DVisual>();
            }

            visual.radius = 0.5f;
            if (shiki != null && shiki.isDead)
            {
                visual.SetHighlighted(false);
                visual.SetVisible(false);
            }
            else
            {
                visual.SetHighlighted(false);
                visual.SetVisible(true);
            }
        }
    }

    void ConfigureTurnIndicator()
    {
        if (turnIndicator == null)
        {
            return;
        }

        // meshRenderer：显示三维网格的渲染组件。
        MeshRenderer meshRenderer = turnIndicator.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.enabled = false;
        }

        // collider：参与本次检测的碰撞组件。
        Collider collider = turnIndicator.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }

        // visual：当前对象的显示组件。
        Circle2DVisual visual = turnIndicator.GetComponent<Circle2DVisual>();
        if (visual == null)
        {
            visual = turnIndicator.AddComponent<Circle2DVisual>();
        }

        visual.radius = 0.22f;
        visual.highlightColor = new Color(1f, 0.9f, 0.25f, 0.45f);
    }

    string GetCurrentTurnText()
    {
        if (skills_active.battleEnded)
        {
            return skills_active.statusText;
        }

        // shiki：正在读取或显示的角色。
        Shikimanager shiki = BattleStateMachine.CurrentActor;
        if (shiki == null || !shiki.IsAlive)
        {
            return "Turn: waiting";
        }

        // side：当前单位所属阵营。
        string side = shiki.friend ? "Ally" : "Enemy";
        return "Turn: " + side + " " + shiki.gameObject.name;
    }
}
