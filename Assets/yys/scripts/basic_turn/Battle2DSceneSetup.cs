using UnityEngine;

[ExecuteAlways]
public class Battle2DSceneSetup : MonoBehaviour
{
    public Camera battleCamera;
    public GameObject ground;
    public GameObject[] units;
    public GameObject turnIndicator;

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
        GUI.Label(new Rect(20f, 20f, 420f, 32f), GetCurrentTurnText());
    }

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
            unit.transform.localScale = new Vector3(4f, 4f, 4f);

            Shikimanager shiki = unit.GetComponent<Shikimanager>();
            if (shiki != null)
            {
                shiki.friend = !upperRow;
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
            visual.SetHighlighted(false);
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

        visual.radius = 0.65f;
        turnIndicator.transform.localScale = new Vector3(4.7f, 4.7f, 1f);
    }

    string GetCurrentTurnText()
    {
        if (whole_speed.arrobjes_pub == null ||
            whole_speed.arrobjes_pub.Length == 0 ||
            whole_speed.curturn < 0 ||
            whole_speed.curturn >= whole_speed.arrobjes_pub.Length)
        {
            return "Turn: waiting";
        }

        GameObject current = whole_speed.arrobjes_pub[whole_speed.curturn];
        if (current == null)
        {
            return "Turn: unknown";
        }

        Shikimanager shiki = current.GetComponent<Shikimanager>();
        string side = shiki != null && shiki.friend ? "Ally" : "Enemy";
        return "Turn: " + side + " " + current.name;
    }
}
