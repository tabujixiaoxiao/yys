// 监听状态变化，刷新每个单位对应的状态图标并回收旧图标。
using System.Collections.Generic;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

public class BuffStatusUIManager : MonoBehaviour
{
    static BuffStatusUIManager instance;
    sealed class BuffRow
    {
        public RectTransform root;
        public readonly List<Image> icons = new List<Image>(8);
    }

    static readonly ProfilerMarker RefreshMarker = new ProfilerMarker("YYS.UI.BuffStatus.Refresh");

    public RectTransform statusLayer;
    public Image iconTemplate;
    public Camera worldCamera;
    public Vector3 worldOffset = new Vector3(0f, 1f, 0f);
    public Vector2 screenOffset = new Vector2(0f, 46f);
    [Min(8f)] public float iconSize = 42f;
    [Min(0f)] public float iconSpacing = 5f;
    [Min(1)] public int prewarmIconCount = 24;

    readonly Dictionary<BuffController, BuffRow> rows = new Dictionary<BuffController, BuffRow>();
    readonly List<BuffController> removalBuffer = new List<BuffController>();
    readonly List<ActiveBuff> visibleBuffs = new List<ActiveBuff>(8);
    readonly HashSet<BuffData> missingIconWarnings = new HashSet<BuffData>();
    ComponentPool<Image> iconPool;
    public static string PoolStatistics => instance?.iconPool == null
        ? "BuffIcon: unavailable"
        : instance.iconPool.GetStatistics("BuffIcon");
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
        BuffController[] controllers = FindObjectsOfType<BuffController>();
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
        Camera cameraToUse = worldCamera != null ? worldCamera : Camera.main;
        if (cameraToUse == null || statusLayer == null) return;

        removalBuffer.Clear();
        foreach (KeyValuePair<BuffController, BuffRow> pair in rows)
        {
            BuffController controller = pair.Key;
            BuffRow row = pair.Value;
            if (controller == null || controller.owner == null)
            {
                removalBuffer.Add(controller);
                continue;
            }
            Shikimanager owner = controller.owner;
            if (!owner.IsAlive)
            {
                row.root.gameObject.SetActive(false);
                continue;
            }
            Vector3 screenPosition = cameraToUse.WorldToScreenPoint(owner.transform.position + worldOffset);
            if (screenPosition.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(statusLayer, screenPosition, null, out Vector2 localPosition))
            {
                row.root.gameObject.SetActive(false);
                continue;
            }
            row.root.gameObject.SetActive(true);
            row.root.anchoredPosition = localPosition + screenOffset;
        }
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
            IReadOnlyList<ActiveBuff> activeBuffs = controller.ActiveBuffs;
            for (int i = 0; i < activeBuffs.Count; i++)
            {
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
            if (!rows.TryGetValue(controller, out BuffRow row))
            {
                row = CreateRow(controller);
                rows.Add(controller, row);
            }

            ClearIcons(row);
            float step = iconSize + iconSpacing;
            float startX = -step * (visibleBuffs.Count - 1) * 0.5f;
            for (int i = 0; i < visibleBuffs.Count; i++)
            {
                ActiveBuff buff = visibleBuffs[i];
                Image icon = iconPool.Get(row.root);
                icon.gameObject.name = "BuffIcon_" + buff.data.name;
                icon.sprite = buff.data.icon;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                RectTransform rect = icon.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(iconSize, iconSize);
                rect.anchoredPosition = new Vector2(startX + i * step, 0f);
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
        GameObject rowObject = new GameObject("BuffRow_" + controller.owner.gameObject.name, typeof(RectTransform));
        RectTransform rect = rowObject.GetComponent<RectTransform>();
        rect.SetParent(statusLayer, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.zero;
        return new BuffRow { root = rect };
    }

    // 主要调用：ComponentPool.Release()。
    void ClearIcons(BuffRow row)
    {
        for (int i = 0; i < row.icons.Count; i++) iconPool.Release(row.icons[i]);
        row.icons.Clear();
    }

    void RemoveRow(BuffController controller)
    {
        if (ReferenceEquals(controller, null) || !rows.TryGetValue(controller, out BuffRow row)) return;
        rows.Remove(controller);
        ClearIcons(row);
        if (row.root != null) Destroy(row.root.gameObject);
    }

    void ClearAllRows()
    {
        foreach (BuffRow row in rows.Values)
        {
            ClearIcons(row);
            if (row.root != null) Destroy(row.root.gameObject);
        }
        rows.Clear();
    }
}
