// 生成可选式神列表，管理出战顺序和数量，将确认后的编队带入战斗。
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TeamSelectSceneSetup : MonoBehaviour
{
    const int MaxTeamSize = 3;
    const int HpPerLevel = 10;
    const int SpeedPerTenLevels = 1;

    static readonly Color InkColor = new Color(0.13f, 0.18f, 0.19f, 1f);
    static readonly Color MutedInkColor = new Color(0.25f, 0.31f, 0.31f, 1f);
    static readonly Color CardColor = new Color(0.97f, 0.94f, 0.84f, 0.94f);
    static readonly Color SelectedCardColor = new Color(0.96f, 0.79f, 0.63f, 0.98f);

    readonly List<string> selectedInstanceIds = new List<string>();
    readonly List<OwnedShikiData> ownedShikis = new List<OwnedShikiData>();
    readonly Dictionary<string, Button> shikiButtons = new Dictionary<string, Button>();

    [Header("Visuals")]
    [SerializeField] Sprite backgroundSprite;

    TMP_Text selectedCountText;
    TMP_Text statusText;
    Button startButton;
    PlayerSaveData saveData;

    // 读取玩家拥有的式神，准备编队界面与初始选择。
    // 涉及的调用：PlayerSaveManager.Load()。
    void Awake()
    {
        EnsureEventSystem();
        saveData = PlayerSaveManager.Load();
        BuildOwnedShikiList();
        BuildUi();
        LoadDefaultSelection();
        RefreshUi();
    }

    // 主要调用：ShikiDataRepository.GetById()。
    void BuildOwnedShikiList()
    {
        ownedShikis.Clear();
        if (saveData == null || saveData.ownedShikis == null)
        {
            Debug.LogWarning("TeamSelectSceneSetup: player save has no owned shikis.");
            return;
        }

        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            OwnedShikiData ownedShiki = saveData.ownedShikis[i];
            if (ownedShiki == null || string.IsNullOrEmpty(ownedShiki.instanceId))
            {
                continue;
            }

            shikigamiDatas shikiData = ShikiDataRepository.GetById(ownedShiki.shikigamiId);
            if (shikiData == null)
            {
                Debug.LogWarning("TeamSelectSceneSetup: missing shikigami data: " + ownedShiki.shikigamiId);
                continue;
            }

            ownedShikis.Add(ownedShiki);
        }
    }

    void BuildUi()
    {
        Canvas canvas = CreateCanvas();
        RectTransform root = canvas.GetComponent<RectTransform>();

        Image background = CreateImage("Background", root, new Color(0.82f, 0.87f, 0.81f, 1f));
        background.sprite = backgroundSprite;
        background.raycastTarget = false;
        Stretch(background.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        if (backgroundSprite != null)
        {
            AspectRatioFitter fitter = background.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = Mathf.Max(0.01f, backgroundSprite.rect.width / backgroundSprite.rect.height);
        }

        Image backgroundWash = CreateImage("BackgroundWash", root, new Color(1f, 0.96f, 0.88f, 0.1f));
        backgroundWash.raycastTarget = false;
        Stretch(backgroundWash.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Image headerWash = CreateImage("HeaderWash", root, new Color(0.97f, 0.94f, 0.86f, 0.82f));
        headerWash.raycastTarget = false;
        SetRect(headerWash.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 132f));

        TMP_Text title = CreateText("Title", root, "\u9009\u62e9\u51fa\u6218\u5f0f\u795e", 38,
            FontStyle.Bold, TextAnchor.MiddleLeft, InkColor);
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(48f, -42f), new Vector2(520f, 58f));

        string stageName = BattleStageContext.SelectedStage == null
            ? "\u672a\u9009\u62e9\u5173\u5361"
            : BattleStageContext.SelectedStage.stageName;
        if (string.IsNullOrEmpty(stageName) && BattleStageContext.SelectedStage != null)
        {
            stageName = BattleStageContext.SelectedStage.stageId;
        }

        TMP_Text stageText = CreateText("StageText", root, "\u5173\u5361\uff1a" + stageName, 24,
            FontStyle.Normal, TextAnchor.MiddleLeft, MutedInkColor);
        SetRect(stageText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(50f, -96f), new Vector2(620f, 42f));

        selectedCountText = CreateText("SelectedCount", root, "0/3", 28,
            FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.5f, 0.2f, 0.13f, 1f));
        SetRect(selectedCountText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(1f, 1f), new Vector2(-56f, -50f), new Vector2(240f, 50f));

        Image footerWash = CreateImage("FooterWash", root, new Color(0.97f, 0.94f, 0.86f, 0.76f));
        footerWash.raycastTarget = false;
        SetRect(footerWash.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 132f));

        statusText = CreateText("StatusText", root, string.Empty, 22,
            FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.48f, 0.2f, 0.12f, 1f));
        SetRect(statusText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(-96f, 42f));

        RectTransform listPanel = CreatePanel("ListPanel", root, new Color(0.96f, 0.93f, 0.85f, 0.76f));
        Stretch(listPanel, new Vector2(0f, 0f), new Vector2(1f, 1f),
            new Vector2(48f, 168f), new Vector2(-48f, -148f));
        Shadow panelShadow = listPanel.gameObject.AddComponent<Shadow>();
        panelShadow.effectColor = new Color(0.13f, 0.18f, 0.18f, 0.22f);
        panelShadow.effectDistance = new Vector2(0f, -4f);

        ScrollRect scrollRect = listPanel.gameObject.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.12f;
        scrollRect.scrollSensitivity = 42f;

        Image viewportImage = CreateImage("Viewport", listPanel, new Color(1f, 1f, 1f, 0.01f));
        RectTransform viewport = viewportImage.rectTransform;
        Stretch(viewport, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-18f, -10f));
        Mask viewportMask = viewportImage.gameObject.AddComponent<Mask>();
        viewportMask.showMaskGraphic = false;

        RectTransform listContent = CreatePanel("ListContent", viewport, Color.clear);
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = new Vector2(1f, 1f);
        listContent.pivot = new Vector2(0.5f, 1f);
        listContent.anchoredPosition = Vector2.zero;
        listContent.sizeDelta = Vector2.zero;

        GridLayoutGroup layout = listContent.gameObject.AddComponent<GridLayoutGroup>();
        layout.padding = new RectOffset(22, 22, 22, 22);
        layout.spacing = new Vector2(16f, 12f);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 2;
        layout.cellSize = new Vector2(730f, 94f);

        ContentSizeFitter contentFitter = listContent.gameObject.AddComponent<ContentSizeFitter>();
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scrollRect.viewport = viewport;
        scrollRect.content = listContent;
        scrollRect.verticalScrollbar = CreateScrollbar("Scrollbar", listPanel);
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        scrollRect.verticalNormalizedPosition = 1f;

        shikiButtons.Clear();
        if (ownedShikis.Count == 0)
        {
            TMP_Text emptyText = CreateText("EmptyText", listContent, "\u5f53\u524d\u6ca1\u6709\u53ef\u51fa\u6218\u89d2\u8272", 28,
                FontStyle.Bold, TextAnchor.MiddleCenter, InkColor);
            LayoutElement emptyLayout = emptyText.gameObject.AddComponent<LayoutElement>();
            emptyLayout.preferredHeight = 160f;
        }
        else
        {
            for (int i = 0; i < ownedShikis.Count; i++)
            {
                CreateShikiButton(listContent, ownedShikis[i]);
            }
        }

        Button backButton = CreateButton("BackButton", root, "\u8fd4\u56de\u5730\u56fe",
            new Color(0.31f, 0.42f, 0.43f, 0.98f));
        SetRect(backButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(0f, 0f), new Vector2(50f, 46f), new Vector2(190f, 56f));
        backButton.onClick.AddListener(ReturnToMap);

        startButton = CreateButton("StartButton", root, "\u5f00\u59cb\u6218\u6597",
            new Color(0.72f, 0.25f, 0.14f, 1f));
        SetRect(startButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(1f, 0f), new Vector2(-50f, 46f), new Vector2(220f, 62f));
        startButton.onClick.AddListener(StartBattle);
    }

    // 主要调用：ShikiDataRepository.GetById()、EquipmentStatCalculator.GetTotal()。
    void CreateShikiButton(RectTransform parent, OwnedShikiData ownedShiki)
    {
        shikigamiDatas shikiData = ShikiDataRepository.GetById(ownedShiki.shikigamiId);
        Button button = CreateButton("Shiki_" + ownedShiki.instanceId, parent, string.Empty, CardColor);
        LayoutElement layoutElement = button.gameObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = 94f;
        layoutElement.minHeight = 94f;
        layoutElement.flexibleWidth = 1f;

        RectTransform rect = button.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(730f, 94f);
        Shadow cardShadow = button.gameObject.AddComponent<Shadow>();
        cardShadow.effectColor = new Color(0.12f, 0.16f, 0.16f, 0.17f);
        cardShadow.effectDistance = new Vector2(0f, -2f);
        Outline cardOutline = button.gameObject.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0.55f, 0.39f, 0.2f, 0.38f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Image accent = CreateImage("SelectedAccent", rect, new Color(0.95f, 0.72f, 0.31f, 1f));
        Stretch(accent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(6f, 0f));
        accent.raycastTarget = false;
        accent.gameObject.SetActive(false);

        Image icon = CreateImage("Icon", rect, Color.white);
        SetRect(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(72f, 72f));
        icon.sprite = shikiData.icon;
        icon.color = Color.white;
        icon.preserveAspect = true;

        string displayName = string.IsNullOrEmpty(shikiData.shikigamiName)
            ? shikiData.shikigamiId
            : shikiData.shikigamiName;
        int level = Mathf.Max(1, ownedShiki.level);
        int hp = shikiData.maxHP + (level - 1) * HpPerLevel +
            EquipmentStatCalculator.GetTotal(saveData, ownedShiki, "hp");
        int speed = shikiData.stspeed + ((level - 1) / 10) * SpeedPerTenLevels +
            EquipmentStatCalculator.GetTotal(saveData, ownedShiki, "speed");
        TMP_Text label = CreateText("Label", rect,
            displayName + "  Lv." + level + "\nHP " + hp + "   Speed " + Mathf.Max(1, speed),
            22, FontStyle.Bold, TextAnchor.MiddleLeft, InkColor);
        Stretch(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
            new Vector2(148f, 12f), new Vector2(-170f, -12f));

        TMP_Text selectedMark = CreateText("SelectedMark", rect, string.Empty, 26,
            FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.55f, 0.18f, 0.1f, 1f));
        SetRect(selectedMark.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f), new Vector2(-78f, 0f), new Vector2(104f, 44f));

        string instanceId = ownedShiki.instanceId;
        button.onClick.AddListener(() => ToggleSelection(instanceId));
        shikiButtons[instanceId] = button;
    }

    void LoadDefaultSelection()
    {
        selectedInstanceIds.Clear();
        if (saveData == null || saveData.teamShikiInstanceIds == null)
        {
            return;
        }

        for (int i = 0; i < saveData.teamShikiInstanceIds.Count && selectedInstanceIds.Count < MaxTeamSize; i++)
        {
            string instanceId = saveData.teamShikiInstanceIds[i];
            if (!string.IsNullOrEmpty(instanceId) && shikiButtons.ContainsKey(instanceId) &&
                !selectedInstanceIds.Contains(instanceId))
            {
                selectedInstanceIds.Add(instanceId);
            }
        }
    }

    // 已选角色再次点击时移除，否则在未满三人时加入队伍。
    void ToggleSelection(string instanceId)
    {
        if (selectedInstanceIds.Contains(instanceId))
        {
            selectedInstanceIds.Remove(instanceId);
            RefreshUi();
            return;
        }

        if (selectedInstanceIds.Count >= MaxTeamSize)
        {
            SetStatus("\u6700\u591a\u9009\u62e9 3 \u4e2a\u89d2\u8272");
            return;
        }

        selectedInstanceIds.Add(instanceId);
        RefreshUi();
    }

    void RefreshUi()
    {
        if (selectedCountText != null)
        {
            selectedCountText.text = selectedInstanceIds.Count + "/" + MaxTeamSize;
        }

        if (startButton != null)
        {
            startButton.interactable = selectedInstanceIds.Count > 0;
            Image startImage = startButton.GetComponent<Image>();
            if (startImage != null)
            {
                startImage.color = startButton.interactable
                    ? new Color(0.72f, 0.25f, 0.14f, 1f)
                    : new Color(0.48f, 0.48f, 0.43f, 0.86f);
            }
        }

        foreach (KeyValuePair<string, Button> pair in shikiButtons)
        {
            bool selected = selectedInstanceIds.Contains(pair.Key);
            Image image = pair.Value.GetComponent<Image>();
            if (image != null)
            {
                image.color = selected ? SelectedCardColor : CardColor;
            }

            Transform labelTransform = pair.Value.transform.Find("Label");
            TMP_Text label = labelTransform == null ? null : labelTransform.GetComponent<TMP_Text>();
            if (label != null)
            {
                label.color = InkColor;
            }

            Transform markTransform = pair.Value.transform.Find("SelectedMark");
            TMP_Text markText = markTransform == null ? null : markTransform.GetComponent<TMP_Text>();
            if (markText != null)
            {
                markText.text = selected ? "\u5df2\u9009" : string.Empty;
            }

            Transform accent = pair.Value.transform.Find("SelectedAccent");
            if (accent != null)
            {
                accent.gameObject.SetActive(selected);
            }

            Outline outline = pair.Value.GetComponent<Outline>();
            if (outline != null)
            {
                outline.effectColor = selected
                    ? new Color(0.78f, 0.47f, 0.16f, 0.95f)
                    : new Color(0.55f, 0.39f, 0.2f, 0.34f);
                outline.effectDistance = selected ? new Vector2(2.5f, -2.5f) : new Vector2(1.5f, -1.5f);
            }
        }

        if (selectedInstanceIds.Count == 0)
        {
            SetStatus(ownedShikis.Count == 0
                ? "\u6ca1\u6709\u53ef\u51fa\u6218\u89d2\u8272"
                : "\u8bf7\u9009\u62e9\u81f3\u5c11 1 \u4e2a\u89d2\u8272");
        }
        else
        {
            SetStatus("\u786e\u8ba4\u540e\u4f1a\u4fdd\u5b58\u4e3a\u9ed8\u8ba4\u961f\u4f0d");
        }
    }

    // 队伍非空时保存出战实例编号，再把 basic_scenes 设为过场目标。
    // 涉及的调用：PlayerSaveManager.SetTeam()、SceneManager.LoadScene()。
    void StartBattle()
    {
        if (selectedInstanceIds.Count == 0)
        {
            SetStatus("\u8bf7\u9009\u62e9\u81f3\u5c11 1 \u4e2a\u89d2\u8272");
            return;
        }

        PlayerSaveManager.SetTeam(new List<string>(selectedInstanceIds));
        curvalue.nextSceneName = "basic_scenes";
        SceneManager.LoadScene("qiehuan_scenes");
    }

    // 主要调用：BattleStageContext.Clear()、SceneManager.LoadScene()。
    void ReturnToMap()
    {
        BattleStageContext.Clear();
        SceneManager.LoadScene("map_scenes");
    }

    void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    Canvas CreateCanvas()
    {
        GameObject canvasObject = new GameObject("TeamSelectCanvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1680f, 945f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    Scrollbar CreateScrollbar(string name, RectTransform parent)
    {
        GameObject scrollbarObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        RectTransform scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
        scrollbarRect.SetParent(parent, false);
        Stretch(scrollbarRect, new Vector2(1f, 0f), new Vector2(1f, 1f),
            new Vector2(-12f, 18f), new Vector2(-6f, -18f));
        scrollbarObject.GetComponent<Image>().color = new Color(0.24f, 0.31f, 0.3f, 0.16f);

        GameObject slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
        RectTransform slidingRect = slidingArea.GetComponent<RectTransform>();
        slidingRect.SetParent(scrollbarRect, false);
        Stretch(slidingRect, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        Image handle = CreateImage("Handle", slidingRect, new Color(0.55f, 0.3f, 0.2f, 0.78f));
        Stretch(handle.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Scrollbar scrollbar = scrollbarObject.GetComponent<Scrollbar>();
        scrollbar.handleRect = handle.rectTransform;
        scrollbar.targetGraphic = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.size = 0.35f;
        return scrollbar;
    }

    RectTransform CreatePanel(string name, RectTransform parent, Color color)
    {
        return CreateImage(name, parent, color).rectTransform;
    }

    Image CreateImage(string name, RectTransform parent, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        return image;
    }

    TMP_Text CreateText(string name, RectTransform parent, string text, int fontSize,
        FontStyle fontStyle, TextAnchor alignment, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        TMP_Text label = gameObject.GetComponent<TMP_Text>();
        if (YysUiTheme.Current != null && YysUiTheme.Current.tmpFont != null)
        {
            label.font = YysUiTheme.Current.tmpFont;
        }
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle == FontStyle.Bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = ToTmpAlignment(alignment);
        label.color = color;
        label.enableWordWrapping = true;
        label.overflowMode = TextOverflowModes.Truncate;
        return label;
    }

    static TextAlignmentOptions ToTmpAlignment(TextAnchor alignment)
    {
        switch (alignment)
        {
            case TextAnchor.MiddleLeft: return TextAlignmentOptions.MidlineLeft;
            case TextAnchor.MiddleRight: return TextAlignmentOptions.MidlineRight;
            case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
            default: return TextAlignmentOptions.Center;
        }
    }

    // 主要调用：YysUiThemeSettings.cs 中的 YysUiTheme.ApplyButton()。
    Button CreateButton(string name, RectTransform parent, string text, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        gameObject.GetComponent<Image>().color = color;

        Button button = gameObject.GetComponent<Button>();
        button.transition = Selectable.Transition.ColorTint;
        YysUiTheme.ApplyButton(button, color);

        if (!string.IsNullOrEmpty(text))
        {
            TMP_Text label = CreateText("Text", rectTransform, text, 24,
                FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }
        return button;
    }

    void Stretch(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = offsetMin;
        rectTransform.offsetMax = offsetMax;
    }

    void SetRect(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;
    }
}
