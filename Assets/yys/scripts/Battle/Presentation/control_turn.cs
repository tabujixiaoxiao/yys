using UnityEngine;

// Moves and rotates the visible marker around the current acting unit.
public class myturn0 : MonoBehaviour
{
    public float speed = 120f;
    public bool flag = true;
    SpriteRenderer[] markerRenderers;

    // Update is called once per frame
    void Update()
    {
        Shikimanager currentManager = BattleStateMachine.CurrentActor;
        if (skills_active.battleEnded || currentManager == null || !currentManager.IsAlive)
        {
            SetMarkerVisible(false);
            return;
        }

        SetMarkerVisible(true);
        Vector3 v = currentManager.transform.position;
        transform.position = new Vector3(v.x, v.y, v.z - 0.05f);
        Vector3 e = transform.localEulerAngles;
        e.z += speed * Time.deltaTime;
        transform.localEulerAngles = e;
    }

    void SetMarkerVisible(bool value)
    {
        if (markerRenderers == null || markerRenderers.Length == 0)
        {
            markerRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        for (int i = 0; i < markerRenderers.Length; i++)
        {
            if (markerRenderers[i] != null)
            {
                markerRenderers[i].enabled = value;
            }
        }
    }
}
