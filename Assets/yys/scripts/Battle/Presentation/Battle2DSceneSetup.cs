// 配置战斗场景的二维相机、单位外观和行动标记。
using UnityEngine;

[ExecuteAlways]
public class Battle2DSceneSetup : MonoBehaviour
{
    public Camera battleCamera;
    public GameObject ground;
    public GameObject[] units;
    public GameObject turnIndicator;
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

        MeshRenderer groundRenderer = ground.GetComponent<MeshRenderer>();
        if (groundRenderer != null)
        {
            groundRenderer.enabled = false;
        }

        Collider[] groundColliders = ground.GetComponents<Collider>();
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

        for (int i = 0; i < units.Length; i++)
        {
            GameObject unit = units[i];
            if (unit == null)
            {
                continue;
            }

            int column = i % 3;
            bool upperRow = i >= 3;
            unit.transform.position = new Vector3((column - 1) * 4f, upperRow ? 3.6f : 0.8f, 0f);

            Shikimanager shiki = unit.GetComponent<Shikimanager>();
            if (shiki != null)
            {
                shiki.friend = !upperRow;
                shiki.battleSide = upperRow ? BattleSide.Enemy : BattleSide.Ally;
            }

            MeshRenderer meshRenderer = unit.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                meshRenderer.enabled = false;
            }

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

        MeshRenderer meshRenderer = turnIndicator.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.enabled = false;
        }

        Collider collider = turnIndicator.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }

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

        Shikimanager shiki = BattleStateMachine.CurrentActor;
        if (shiki == null || !shiki.IsAlive)
        {
            return "Turn: waiting";
        }

        string side = shiki.friend ? "Ally" : "Enemy";
        return "Turn: " + side + " " + shiki.gameObject.name;
    }
}
