using System.Collections;
using TMPro;
using UnityEngine;

// 在屏幕空间 Canvas 上生成伤害和治疗数字，并负责上浮、淡出和销毁。
public class FloatingCombatTextController : MonoBehaviour
{
    static FloatingCombatTextController instance;
    static bool missingControllerWarningShown;

    public RectTransform textLayer;
    public TMP_Text textTemplate;
    public Camera worldCamera;
    public Color damageColor = new Color(0.92f, 0.2f, 0.16f, 1f);
    public Color healColor = new Color(0.18f, 0.78f, 0.32f, 1f);
    [Min(0.1f)] public float duration = 0.8f;
    [Min(0f)] public float riseDistance = 90f;
    [Min(0f)] public float horizontalScatter = 18f;
    public float worldHeightOffset = 0.85f;

    void Awake()
    {
        instance = this;
        missingControllerWarningShown = false;
        if (textTemplate != null)
        {
            textTemplate.gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    // actualChange 小于 0 是伤害，大于 0 是治疗；文字只显示绝对值，不显示正负号。
    public static void Show(Shikimanager target, int actualChange)
    {
        if (target == null || actualChange == 0)
        {
            return;
        }

        if (instance == null)
        {
            if (!missingControllerWarningShown)
            {
                Debug.LogWarning("场景缺少 FloatingCombatTextController，无法显示战斗飘字。");
                missingControllerWarningShown = true;
            }
            return;
        }

        instance.CreateText(target.transform.position, actualChange);
    }

    void CreateText(Vector3 targetPosition, int actualChange)
    {
        if (textLayer == null || textTemplate == null)
        {
            Debug.LogWarning("FloatingCombatTextController 缺少 Text Layer 或 Text Template 引用。");
            return;
        }

        Camera cameraToUse = worldCamera != null ? worldCamera : Camera.main;
        if (cameraToUse == null)
        {
            Debug.LogWarning("FloatingCombatTextController 找不到战斗相机。");
            return;
        }

        Vector3 screenPosition = cameraToUse.WorldToScreenPoint(targetPosition + Vector3.up * worldHeightOffset);
        if (screenPosition.z < 0f ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(textLayer, screenPosition, null, out Vector2 localPosition))
        {
            return;
        }

        TMP_Text text = Instantiate(textTemplate, textLayer);
        text.gameObject.SetActive(true);
        text.text = Mathf.Abs(actualChange).ToString();
        text.color = actualChange < 0 ? damageColor : healColor;
        text.raycastTarget = false;

        RectTransform rectTransform = text.rectTransform;
        localPosition.x += Random.Range(-horizontalScatter, horizontalScatter);
        rectTransform.anchoredPosition = localPosition;
        StartCoroutine(AnimateAndDestroy(text, rectTransform, localPosition));
    }

    IEnumerator AnimateAndDestroy(TMP_Text text, RectTransform rectTransform, Vector2 startPosition)
    {
        float elapsed = 0f;
        Color baseColor = text.color;
        float safeDuration = Mathf.Max(0.1f, duration);

        while (elapsed < safeDuration && text != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / safeDuration);
            float easedProgress = 1f - (1f - progress) * (1f - progress);
            rectTransform.anchoredPosition = startPosition + Vector2.up * riseDistance * easedProgress;
            text.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - progress);
            yield return null;
        }

        if (text != null)
        {
            Destroy(text.gameObject);
        }
    }
}
