using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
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
        if (skills_active.battleEnded ||
            whole_speed.arrobjes_pub == null ||
            whole_speed.arrobjes_pub.Length == 0 ||
            whole_speed.curturn < 0 ||
            whole_speed.curturn >= whole_speed.arrobjes_pub.Length ||
            whole_speed.arrobjes_pub[whole_speed.curturn] == null)
        {
            SetMarkerVisible(false);
            return;
        }

        GameObject currentActor = whole_speed.arrobjes_pub[whole_speed.curturn];
        Shikimanager currentManager = currentActor.GetComponent<Shikimanager>();
        if (currentManager == null || !currentManager.IsAlive)
        {
            SetMarkerVisible(false);
            return;
        }

        SetMarkerVisible(true);
        Vector3 v = currentActor.transform.position;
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
