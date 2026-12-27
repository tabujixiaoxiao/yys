// 收集并显示面向玩家的战斗文字消息。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BattleLogUI : MonoBehaviour
{
    // 供静态入口定位当前组件的引用，使用前注意场景切换可能使对象失效。
    static BattleLogUI instance;
    // 界面就绪前暂存的战斗消息。
    static readonly Queue<string> pendingLogs = new Queue<string>();

    // 战斗日志面板的根节点。
    public RectTransform logRoot;
    // 显示战斗日志的文本组件。
    public Text logText;
    // 日志窗口最多显示的行数。
    public int maxLines = 8;
    // 日志面板的宽高。
    public Vector2 panelSize = new Vector2(440f, 190f);

    // 当前保留的日志行。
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

        // canvas：承载当前界面控件的画布。
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            // canvasObject：承载画布组件的节点。
            GameObject canvasObject = new GameObject("BattleLogCanvas");
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();
        }

        // panelObject：面板所在的节点。
        GameObject panelObject = new GameObject("BattleLogPanel");
        panelObject.transform.SetParent(canvas.transform, false);
        logRoot = panelObject.AddComponent<RectTransform>();
        logRoot.anchorMin = new Vector2(1f, 1f);
        logRoot.anchorMax = new Vector2(1f, 1f);
        logRoot.pivot = new Vector2(1f, 1f);
        logRoot.anchoredPosition = new Vector2(-18f, -18f);
        logRoot.sizeDelta = panelSize;

        // panelImage：面板的背景图片。
        Image panelImage = panelObject.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.42f);
        panelImage.raycastTarget = false;

        // textObject：挂载文字组件的节点。
        GameObject textObject = new GameObject("BattleLogText");
        textObject.transform.SetParent(panelObject.transform, false);
        // textTransform：用于设置文字布局的变换组件。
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
