// 显示伤害和治疗飘字，更新位置并回收播放结束的文字组件。
using System.Collections.Generic;
using TMPro;
using Unity.Profiling;
using UnityEngine;

public class FloatingCombatTextController : MonoBehaviour
{
    struct ActiveText
    {
        public TMP_Text text;
        public RectTransform rect;
        public Vector2 start;
        public Color color;
        public float elapsed;
    }

    static readonly ProfilerMarker UpdateMarker = new ProfilerMarker("YYS.UI.FloatingText.Update");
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
    [Min(1)] public int prewarmCount = 16;

    readonly List<ActiveText> activeTexts = new List<ActiveText>(16);
    ComponentPool<TMP_Text> pool;
    public static string PoolStatistics => instance?.pool == null
        ? "FloatingText: unavailable"
        : instance.pool.GetStatistics("FloatingText");
    public static int ActivePoolObjects => instance?.pool == null ? 0 : instance.pool.ActiveCount;

    void Awake()
    {
        instance = this;
        missingControllerWarningShown = false;
        if (textTemplate != null)
        {
            textTemplate.gameObject.SetActive(false);
            pool = new ComponentPool<TMP_Text>(textTemplate, textLayer, prewarmCount);
        }
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // 每帧更新飘字，达到显示时长后归还对象池。
    // 涉及的调用：ComponentPool.Release()。
    void Update()
    {
        using (UpdateMarker.Auto())
        {
            float delta = Time.unscaledDeltaTime;
            float safeDuration = Mathf.Max(0.1f, duration);
            for (int i = activeTexts.Count - 1; i >= 0; i--)
            {
                ActiveText active = activeTexts[i];
                if (active.text == null)
                {
                    RemoveAtSwapBack(i);
                    continue;
                }
                active.elapsed += delta;
                float progress = Mathf.Clamp01(active.elapsed / safeDuration);
                float eased = 1f - (1f - progress) * (1f - progress);
                active.rect.anchoredPosition = active.start + Vector2.up * riseDistance * eased;
                active.text.color = new Color(active.color.r, active.color.g, active.color.b, 1f - progress);
                activeTexts[i] = active;
                if (progress >= 1f)
                {
                    pool.Release(active.text);
                    RemoveAtSwapBack(i);
                }
            }
        }
    }

    public static void Show(Shikimanager target, int actualChange)
    {
        if (target == null || actualChange == 0) return;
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

    // 从组件池取得用于显示本次数字的文字组件。
    // 涉及的调用：ComponentPool.Get()。
    void CreateText(Vector3 targetPosition, int actualChange)
    {
        if (textLayer == null || textTemplate == null || pool == null) return;
        Camera cameraToUse = worldCamera != null ? worldCamera : Camera.main;
        if (cameraToUse == null) return;
        Vector3 screenPosition = cameraToUse.WorldToScreenPoint(targetPosition + Vector3.up * worldHeightOffset);
        if (screenPosition.z < 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(textLayer, screenPosition, null, out Vector2 localPosition)) return;

        TMP_Text text = pool.Get(textLayer);
        text.SetText("{0}", Mathf.Abs(actualChange));
        Color color = actualChange < 0 ? damageColor : healColor;
        text.color = color;
        text.raycastTarget = false;
        localPosition.x += Random.Range(-horizontalScatter, horizontalScatter);
        text.rectTransform.anchoredPosition = localPosition;
        activeTexts.Add(new ActiveText
        {
            text = text,
            rect = text.rectTransform,
            start = localPosition,
            color = color,
            elapsed = 0f
        });
    }

    void RemoveAtSwapBack(int index)
    {
        int last = activeTexts.Count - 1;
        activeTexts[index] = activeTexts[last];
        activeTexts.RemoveAt(last);
    }
}
