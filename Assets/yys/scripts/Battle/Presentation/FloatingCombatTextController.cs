// 显示伤害和治疗飘字，更新位置并回收播放结束的文字组件。
using System.Collections.Generic;
using TMPro;
using Unity.Profiling;
using UnityEngine;

public class FloatingCombatTextController : MonoBehaviour
{
    struct ActiveText
    {
        // 要显示的文字或对应文本组件。
        public TMP_Text text;
        // 用于定位和调整尺寸的矩形区域。
        public RectTransform rect;
        // 这段流程的起始值。
        public Vector2 start;
        // 绘制或恢复显示时使用的颜色。
        public Color color;
        // 从本次处理开始已经过去的时间。
        public float elapsed;
    }

    // Profiler 中标记飘字每帧更新耗时。
    static readonly ProfilerMarker UpdateMarker = new ProfilerMarker("YYS.UI.FloatingText.Update");
    // 供静态入口定位当前组件的引用，使用前注意场景切换可能使对象失效。
    static FloatingCombatTextController instance;
    // 是否已经提示过缺少控制器。
    static bool missingControllerWarningShown;

    // 承载伤害和治疗飘字的界面层。
    public RectTransform textLayer;
    // 池中新建飘字时复制的模板。
    public TMP_Text textTemplate;
    // 把战斗坐标换算到屏幕的相机。
    public Camera worldCamera;
    // 扣血数字的颜色。
    public Color damageColor = new Color(0.92f, 0.2f, 0.16f, 1f);
    // 回血数字的颜色。
    public Color healColor = new Color(0.18f, 0.78f, 0.32f, 1f);
    // 本段表现持续的秒数。
    [Min(0.1f)] public float duration = 0.8f;
    // 飘字从起点向上移动的距离。
    [Min(0f)] public float riseDistance = 90f;
    // 让多条飘字左右错开的范围。
    [Min(0f)] public float horizontalScatter = 18f;
    // 飘字起点相对角色的高度。
    public float worldHeightOffset = 0.85f;
    // 初始化时预先放入池的对象数。
    [Min(1)] public int prewarmCount = 16;

    // 仍在播放的飘字记录。
    readonly List<ActiveText> activeTexts = new List<ActiveText>(16);
    // 负责借出和回收对象的对象池。
    ComponentPool<TMP_Text> pool;
    // 当前对象池的创建、复用和归还统计。
    public static string PoolStatistics => instance?.pool == null
        ? "FloatingText: unavailable"
        : instance.pool.GetStatistics("FloatingText");
    // 池中借出尚未归还的对象数。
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
            // delta：本次要应用的变化量。
            float delta = Time.unscaledDeltaTime;
            // safeDuration：限制最小值后的时长，避免计算进度时除零。
            float safeDuration = Mathf.Max(0.1f, duration);
            // i：从后往前遍历时使用的下标。
            for (int i = activeTexts.Count - 1; i >= 0; i--)
            {
                // active：当前生效或正在使用的项。
                ActiveText active = activeTexts[i];
                if (active.text == null)
                {
                    RemoveAtSwapBack(i);
                    continue;
                }
                active.elapsed += delta;
                // progress：当前进度值。
                float progress = Mathf.Clamp01(active.elapsed / safeDuration);
                // eased：应用缓动曲线后的进度。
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
        // cameraToUse：本次坐标转换选用的相机。
        Camera cameraToUse = worldCamera != null ? worldCamera : Camera.main;
        if (cameraToUse == null) return;
        // screenPosition：从世界位置投影到屏幕上的位置。
        Vector3 screenPosition = cameraToUse.WorldToScreenPoint(targetPosition + Vector3.up * worldHeightOffset);
        // localPosition：换算到父节点坐标系中的位置。
        if (screenPosition.z < 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(textLayer, screenPosition, null, out Vector2 localPosition)) return;

        // text：要显示的文字或对应文本组件。
        TMP_Text text = pool.Get(textLayer);
        text.SetText("{0}", Mathf.Abs(actualChange));
        // color：绘制或恢复显示时使用的颜色。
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
        // last：最后一项或上一次保留的值。
        int last = activeTexts.Count - 1;
        activeTexts[index] = activeTexts[last];
        activeTexts.RemoveAt(last);
    }
}
