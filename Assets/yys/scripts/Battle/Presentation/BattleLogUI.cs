// 收集并显示面向玩家的战斗文字消息。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BattleLogUI : MonoBehaviour
{
    static BattleLogUI instance;
    static readonly Queue<string> pendingLogs = new Queue<string>();

    public RectTransform logRoot;
    public Text logText;
    public int maxLines = 8;
    public Vector2 panelSize = new Vector2(440f, 190f);

    readonly Queue<string> lines = new Queue<string>();

    void Awake()
    {
        instance = this;
        EnsureUI();

        while (pendingLogs.Count > 0)
        {
            AddLine(pendingLogs.Dequeue());
        }
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public static void Log(string message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return;
        }

        Debug.Log("[BattleLog] " + message);
        if (instance == null)
        {
            pendingLogs.Enqueue(message);
            return;
        }

        instance.AddLine(message);
    }

    void AddLine(string message)
    {
        lines.Enqueue(message);
        while (lines.Count > Mathf.Max(1, maxLines))
        {
            lines.Dequeue();
        }

        RefreshText();
    }

    void RefreshText()
    {
        if (logText == null)
        {
            return;
        }

        logText.text = string.Join("\n", lines.ToArray());
    }

    void EnsureUI()
    {
        if (logText != null)
        {
            return;
        }

        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("BattleLogCanvas");
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();
        }

        GameObject panelObject = new GameObject("BattleLogPanel");
        panelObject.transform.SetParent(canvas.transform, false);
        logRoot = panelObject.AddComponent<RectTransform>();
        logRoot.anchorMin = new Vector2(1f, 1f);
        logRoot.anchorMax = new Vector2(1f, 1f);
        logRoot.pivot = new Vector2(1f, 1f);
        logRoot.anchoredPosition = new Vector2(-18f, -18f);
        logRoot.sizeDelta = panelSize;

        Image panelImage = panelObject.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.42f);
        panelImage.raycastTarget = false;

        GameObject textObject = new GameObject("BattleLogText");
        textObject.transform.SetParent(panelObject.transform, false);
        RectTransform textTransform = textObject.AddComponent<RectTransform>();
        textTransform.anchorMin = Vector2.zero;
        textTransform.anchorMax = Vector2.one;
        textTransform.offsetMin = new Vector2(12f, 10f);
        textTransform.offsetMax = new Vector2(-12f, -10f);

        logText = textObject.AddComponent<Text>();
        logText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        logText.fontSize = 16;
        logText.alignment = TextAnchor.UpperLeft;
        logText.color = Color.white;
        logText.horizontalOverflow = HorizontalWrapMode.Wrap;
        logText.verticalOverflow = VerticalWrapMode.Truncate;
        logText.raycastTarget = false;
    }
}
