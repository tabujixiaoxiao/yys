using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Hp_follow : MonoBehaviour
{
    // Start is called before the first frame update
    [Header("References (ÒýÓÃ)")]
    public Transform target;
    public RectTransform canvasrect;
    public Camera worldcamera;  

    RectTransform barRect;

    void Awake()
    {
        barRect = GetComponent<RectTransform>();
        if (worldcamera == null)
        {
            worldcamera = whole_speed.arrcas[whole_speed.curturn];
        }
    }

     void LateUpdate()
    {
        worldcamera = whole_speed.arrcas[whole_speed.curturn];
        if (target == null || canvasrect == null || worldcamera == null)
        {
            return;
        }
        Vector3 screenpos = worldcamera.WorldToScreenPoint(target.position);
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
            return;
        }
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(

            canvasrect, screenpos, null, out localPoint
            );
        barRect.anchoredPosition = localPoint;


    }
}
