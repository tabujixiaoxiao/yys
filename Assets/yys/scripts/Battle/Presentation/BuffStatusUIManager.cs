// 监听状态变化，刷新每个单位对应的状态图标并回收旧图标。
using System.Collections.Generic;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

public class BuffStatusUIManager : MonoBehaviour
{
    // 供静态入口定位当前组件的引用，使用前注意场景切换可能使对象失效。
    static BuffStatusUIManager instance;
    sealed class BuffRow
    {
        // 本组对象的根节点。
        public RectTransform root;
        // 当前维护的图标集合。
        public readonly List<Image> icons = new List<Image>(8);
    }

    // Profiler 中记录状态图标刷新耗时的标记。
    static readonly ProfilerMarker RefreshMarker = new ProfilerMarker("YYS.UI.BuffStatus.Refresh");

    // 所有状态图标所属的界面层。
    public RectTransform statusLayer;
    // 创建状态图标时复制的模板。
    public Image iconTemplate;
    // 把战斗坐标换算到屏幕的相机。
    public Camera worldCamera;
    // 在世界坐标中相对角色的偏移量。
    public Vector3 worldOffset = new Vector3(0f, 1f, 0f);
    // 换算到屏幕后附加的显示偏移。
    public Vector2 screenOffset = new Vector2(0f, 46f);
    // 单个图标的显示尺寸。
    [Min(8f)] public float iconSize = 42f;
    // 相邻图标之间的间距。
    [Min(0f)] public float iconSpacing = 5f;
    // 初始化时提前创建的图标数量。
    [Min(1)] public int prewarmIconCount = 24;

    // 按单位维护的状态显示行。
    readonly Dictionary<BuffController, BuffRow> rows = new Dictionary<BuffController, BuffRow>();
    // 遍历时暂存待移除项，稍后集中删除。
    readonly List<BuffController> removalBuffer = new List<BuffController>();
    // 这一轮需要显示的状态列表。
    readonly List<ActiveBuff> visibleBuffs = new List<ActiveBuff>(8);
    // 记住已告警的缺失图标，避免重复输出。
    readonly HashSet<BuffData> missingIconWarnings = new HashSet<BuffData>();
    // 回收并复用状态图标的池。
    ComponentPool<Image> iconPool;
    // 当前对象池的创建、复用和归还统计。
    public static string PoolStatistics => instance?.iconPool == null
        ? "BuffIcon: unavailable"
        : instance.iconPool.GetStatistics("BuffIcon");
    // 池中借出尚未归还的对象数。
    public static int ActivePoolObjects => instance?.iconPool == null ? 0 : instance.iconPool.ActiveCount;

    void OnEnable()
    {
        instance = this;
        BuffController.BuffsChanged += HandleBuffsChanged;
    }

    void Start()
    {
        if (iconTemplate != null)
        {
            iconTemplate.gameObject.SetActive(false);
            iconPool = new ComponentPool<Image>(iconTemplate, statusLayer, prewarmIconCount);
        }
        // controllers：待处理的控制器集合。
        BuffController[] controllers = FindObjectsOfType<BuffController>();
        // i：遍历 controllers 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < controllers.Length; i++) RefreshController(controllers[i]);
    }

    void OnDisable()
    {
        if (instance == this) instance = null;
        BuffController.BuffsChanged -= HandleBuffsChanged;
        ClearAllRows();
    }

    void LateUpdate()
    {
        // cameraToUse：本次坐标转换选用的相机。
        Camera cameraToUse = worldCamera != null ? worldCamera : Camera.main;
        if (cameraToUse == null || statusLayer == null) return;

        removalBuffer.Clear();
        // pair：当前字典条目，Key 为查找键，Value 为对应对象。
        foreach (KeyValuePair<BuffController, BuffRow> pair in rows)
        {
            // controller：接收本次操作的控制组件。
            BuffController controller = pair.Key;
            // row：正在创建或更新的显示行。
            BuffRow row = pair.Value;
            if (controller == null || controller.owner == null)
            {
                removalBuffer.Add(controller);
                continue;
            }
            // owner：持有这项状态或被动的角色，可能与施加者不同。
            Shikimanager owner = controller.owner;
            if (!owner.IsAlive)
            {
                row.root.gameObject.SetActive(false);
                continue;
            }
            // screenPosition：从世界位置投影到屏幕上的位置。
            Vector3 screenPosition = cameraToUse.WorldToScreenPoint(owner.transform.position + worldOffset);
            // localPosition：换算到父节点坐标系中的位置。
            if (screenPosition.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(statusLayer, screenPosition, null, out Vector2 localPosition))
            {
                row.root.gameObject.SetActive(false);
                continue;
            }
            row.root.gameObject.SetActive(true);
            row.root.anchoredPosition = localPosition + screenOffset;
        }
        // i：遍历 removalBuffer 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < removalBuffer.Count; i++) RemoveRow(removalBuffer[i]);
    }

    void HandleBuffsChanged(BuffController controller)
    {
        RefreshController(controller);
    }

    // 同步指定角色的状态图标，复用已有显示组件。
    // 涉及的调用：ComponentPool.Get()。
    void RefreshController(BuffController controller)
    {
        using (RefreshMarker.Auto())
        {
            if (controller == null || controller.owner == null || statusLayer == null || iconTemplate == null || iconPool == null)
            {
                RemoveRow(controller);
                return;
            }

            visibleBuffs.Clear();
            // activeBuffs：角色身上尚未移除的状态实例。
            IReadOnlyList<ActiveBuff> activeBuffs = controller.ActiveBuffs;
            // i：遍历 activeBuffs 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < activeBuffs.Count; i++)
            {
                // buff：本次处理的状态或状态配置。
                ActiveBuff buff = activeBuffs[i];
                if (buff == null || buff.data == null) continue;
                if (buff.data.icon == null)
                {
                    if (missingIconWarnings.Add(buff.data)) Debug.LogWarning("Buff " + buff.DisplayName + " 没有绑定图标。");
                    continue;
                }
                visibleBuffs.Add(buff);
            }

            if (visibleBuffs.Count == 0)
            {
                RemoveRow(controller);
                return;
            }
            // row：正在创建或更新的显示行。
            if (!rows.TryGetValue(controller, out BuffRow row))
            {
                row = CreateRow(controller);
                rows.Add(controller, row);
            }

            ClearIcons(row);
            // step：相邻两项之间的步长。
            float step = iconSize + iconSpacing;
            // startX：横向排列的起点。
            float startX = -step * (visibleBuffs.Count - 1) * 0.5f;
            // i：遍历 visibleBuffs 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < visibleBuffs.Count; i++)
            {
                // buff：本次处理的状态或状态配置。
                ActiveBuff buff = visibleBuffs[i];
                // icon：界面展示该配置时使用的图标。
                Image icon = iconPool.Get(row.root);
                icon.gameObject.name = "BuffIcon_" + buff.data.name;
                icon.sprite = buff.data.icon;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                // rect：用于定位和调整尺寸的矩形区域。
                RectTransform rect = icon.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(iconSize, iconSize);
                rect.anchoredPosition = new Vector2(startX + i * step, 0f);
                // remaining：图标里用于显示状态剩余回合数的文字组件。
                TMP_Text remaining = icon.GetComponentInChildren<TMP_Text>(true);
                if (remaining != null)
                {
                    remaining.SetText("{0}", Mathf.Max(0, buff.remainingTurns));
                    remaining.raycastTarget = false;
                }
                row.icons.Add(icon);
            }
        }
    }

    BuffRow CreateRow(BuffController controller)
    {
        // rowObject：容纳一整行内容的节点。
        GameObject rowObject = new GameObject("BuffRow_" + controller.owner.gameObject.name, typeof(RectTransform));
        // rect：用于定位和调整尺寸的矩形区域。
        RectTransform rect = rowObject.GetComponent<RectTransform>();
        rect.SetParent(statusLayer, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.zero;
        return new BuffRow { root = rect };
    }

    // 主要调用：ComponentPool.Release()。
    void ClearIcons(BuffRow row)
    {
        // i：遍历 row.icons 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < row.icons.Count; i++) iconPool.Release(row.icons[i]);
        row.icons.Clear();
    }

    void RemoveRow(BuffController controller)
    {
        // row：正在创建或更新的显示行。
        if (ReferenceEquals(controller, null) || !rows.TryGetValue(controller, out BuffRow row)) return;
        rows.Remove(controller);
        ClearIcons(row);
        if (row.root != null) Destroy(row.root.gameObject);
    }

    void ClearAllRows()
    {
        // row：正在创建或更新的显示行。
        foreach (BuffRow row in rows.Values)
        {
            ClearIcons(row);
            if (row.root != null) Destroy(row.root.gameObject);
        }
        rows.Clear();
    }
}
