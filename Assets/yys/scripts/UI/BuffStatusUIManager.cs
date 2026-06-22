using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 在屏幕空间 Canvas 上显示每个战斗单位当前拥有的 Buff 图标和剩余回合。
public class BuffStatusUIManager : MonoBehaviour
{
    class BuffRow
    {
        public RectTransform root;
        public readonly List<GameObject> icons = new List<GameObject>();
    }

    public RectTransform statusLayer;
    public Image iconTemplate;
    public Camera worldCamera;
    public Vector3 worldOffset = new Vector3(0f, 1f, 0f);
    public Vector2 screenOffset = new Vector2(0f, 46f);
    [Min(8f)] public float iconSize = 42f;
    [Min(0f)] public float iconSpacing = 5f;

    readonly Dictionary<BuffController, BuffRow> rows = new Dictionary<BuffController, BuffRow>();
    readonly List<BuffController> removalBuffer = new List<BuffController>();
    readonly HashSet<BuffData> missingIconWarnings = new HashSet<BuffData>();

    void OnEnable()
    {
        BuffController.BuffsChanged += HandleBuffsChanged;
    }

    void Start()
    {
        if (iconTemplate != null)
        {
            iconTemplate.gameObject.SetActive(false);
        }

        BuffController[] existingControllers = FindObjectsOfType<BuffController>();
        for (int i = 0; i < existingControllers.Length; i++)
        {
            RefreshController(existingControllers[i]);
        }
    }

    void OnDisable()
    {
        BuffController.BuffsChanged -= HandleBuffsChanged;
        ClearAllRows();
    }

    void LateUpdate()
    {
        Camera cameraToUse = worldCamera != null ? worldCamera : Camera.main;
        if (cameraToUse == null || statusLayer == null)
        {
            return;
        }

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
            if (screenPosition.z <= 0f ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(statusLayer, screenPosition, null, out Vector2 localPosition))
            {
                row.root.gameObject.SetActive(false);
                continue;
            }

            row.root.gameObject.SetActive(true);
            row.root.anchoredPosition = localPosition + screenOffset;
        }

        for (int i = 0; i < removalBuffer.Count; i++)
        {
            RemoveRow(removalBuffer[i]);
        }
    }

    void HandleBuffsChanged(BuffController controller)
    {
        RefreshController(controller);
    }

    void RefreshController(BuffController controller)
    {
        if (controller == null || controller.owner == null || statusLayer == null || iconTemplate == null)
        {
            RemoveRow(controller);
            return;
        }

        List<ActiveBuff> visibleBuffs = new List<ActiveBuff>();
        IReadOnlyList<ActiveBuff> activeBuffs = controller.ActiveBuffs;
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null || buff.data == null)
            {
                continue;
            }

            if (buff.data.icon == null)
            {
                if (missingIconWarnings.Add(buff.data))
                {
                    Debug.LogWarning("Buff " + buff.DisplayName + " 没有绑定图标，状态仍会正常生效。");
                }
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
            Image icon = Instantiate(iconTemplate, row.root);
            icon.gameObject.name = "BuffIcon_" + buff.data.name;
            icon.gameObject.SetActive(true);
            icon.sprite = buff.data.icon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(iconSize, iconSize);
            iconRect.anchoredPosition = new Vector2(startX + i * step, 0f);

            TMP_Text remainingText = icon.GetComponentInChildren<TMP_Text>(true);
            if (remainingText != null)
            {
                remainingText.text = Mathf.Max(0, buff.remainingTurns).ToString();
                remainingText.raycastTarget = false;
            }

            row.icons.Add(icon.gameObject);
        }
    }

    BuffRow CreateRow(BuffController controller)
    {
        GameObject rowObject = new GameObject("BuffRow_" + controller.owner.gameObject.name, typeof(RectTransform));
        RectTransform rowRect = rowObject.GetComponent<RectTransform>();
        rowRect.SetParent(statusLayer, false);
        rowRect.anchorMin = new Vector2(0.5f, 0.5f);
        rowRect.anchorMax = new Vector2(0.5f, 0.5f);
        rowRect.pivot = new Vector2(0.5f, 0.5f);
        rowRect.sizeDelta = Vector2.zero;
        return new BuffRow { root = rowRect };
    }

    void ClearIcons(BuffRow row)
    {
        for (int i = 0; i < row.icons.Count; i++)
        {
            if (row.icons[i] != null)
            {
                Destroy(row.icons[i]);
            }
        }
        row.icons.Clear();
    }

    void RemoveRow(BuffController controller)
    {
        if (ReferenceEquals(controller, null) || !rows.TryGetValue(controller, out BuffRow row))
        {
            return;
        }

        rows.Remove(controller);
        if (row.root != null)
        {
            Destroy(row.root.gameObject);
        }
    }

    void ClearAllRows()
    {
        foreach (BuffRow row in rows.Values)
        {
            if (row.root != null)
            {
                Destroy(row.root.gameObject);
            }
        }
        rows.Clear();
    }
}
