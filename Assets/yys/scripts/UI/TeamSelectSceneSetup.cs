// 生成可选式神列表，管理出战顺序和数量，将确认后的编队带入战斗。
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TeamSelectSceneSetup : MonoBehaviour
{
    // 允许出战的最大人数。
    const int MaxTeamSize = 3;
    // 每升一级获得的生命加成。
    const int HpPerLevel = 10;
    // 每升十级获得的速度加成。
    const int SpeedPerTenLevels = 1;

    // 编队页的主要文字颜色。
    static readonly Color InkColor = new Color(0.13f, 0.18f, 0.19f, 1f);
    // 次要提示文字的颜色。
    static readonly Color MutedInkColor = new Color(0.25f, 0.31f, 0.31f, 1f);
    // 未选择的角色卡片底色。
    static readonly Color CardColor = new Color(0.97f, 0.94f, 0.84f, 0.94f);
    // 入队后的卡片底色。
    static readonly Color SelectedCardColor = new Color(0.96f, 0.79f, 0.63f, 0.98f);

    // 按点击顺序记录本次出战角色，确认时复制到存档。
    readonly List<string> selectedInstanceIds = new List<string>();
    // 账号拥有的角色实例。
    readonly List<OwnedShikiData> ownedShikis = new List<OwnedShikiData>();
    // 各角色对应的选择按钮。
    readonly Dictionary<string, Button> shikiButtons = new Dictionary<string, Button>();

    // 编队页使用的背景图片。
    [Header("Visuals")]
    [SerializeField] Sprite backgroundSprite;

    // 显示已选人数和队伍上限。
    TMP_Text selectedCountText;
    // 当前显示给玩家的操作或结果提示。
    TMP_Text statusText;
    // 确认队伍并进入战斗的按钮。
    Button startButton;
    // 本页或当前操作读取的玩家存档。
    PlayerSaveData saveData;

    // 读取玩家拥有的式神，准备编队界面与初始选择。
    // 涉及的调用：PlayerSaveManager.Load()。
    void Awake()
    {
        EnsureEventSystem();
        // 【主线 4 · 编队】从存档恢复拥有的角色。跟踪某个角色时看 instanceId，同一角色配置的不同实例可以有不同的装备。
        // LoadDefaultSelection 恢复原队伍，ToggleSelection 改动本页的 selectedInstanceIds，RefreshUi 再把选中状态显示出来。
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

        // i：遍历 saveData.ownedShikis 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            // ownedShiki：玩家拥有的某个角色实例。
            OwnedShikiData ownedShiki = saveData.ownedShikis[i];
            if (ownedShiki == null || string.IsNullOrEmpty(ownedShiki.instanceId))
            {
                continue;
            }

            // shikiData：角色的基础配置。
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
        // canvas：承载当前界面控件的画布。
        Canvas canvas = CreateCanvas();
        // root：本组对象的根节点。
        RectTransform root = canvas.GetComponent<RectTransform>();

        // background：界面背景节点或图片。
        Image background = CreateImage("Background", root, new Color(0.82f, 0.87f, 0.81f, 1f));
        background.sprite = backgroundSprite;
        background.raycastTarget = false;
        Stretch(background.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        if (backgroundSprite != null)
        {
            // fitter：让容器尺寸跟随内容变化的组件。
            AspectRatioFitter fitter = background.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = Mathf.Max(0.01f, backgroundSprite.rect.width / backgroundSprite.rect.height);
        }

        // backgroundWash：覆盖在背景上的色层。
        Image backgroundWash = CreateImage("BackgroundWash", root, new Color(1f, 0.96f, 0.88f, 0.1f));
        backgroundWash.raycastTarget = false;
        Stretch(backgroundWash.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // headerWash：标题区的底色层。
        Image headerWash = CreateImage("HeaderWash", root, new Color(0.97f, 0.94f, 0.86f, 0.82f));
        headerWash.raycastTarget = false;
        SetRect(headerWash.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 132f));

        // title：本区域展示的标题。
        TMP_Text title = CreateText("Title", root, "\u9009\u62e9\u51fa\u6218\u5f0f\u795e", 38,
            FontStyle.Bold, TextAnchor.MiddleLeft, InkColor);
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(48f, -42f), new Vector2(520f, 58f));

        // stageName：编队页显示的关卡名称。
        string stageName = BattleStageContext.SelectedStage == null
            ? "\u672a\u9009\u62e9\u5173\u5361"
            : BattleStageContext.SelectedStage.stageName;
        if (string.IsNullOrEmpty(stageName) && BattleStageContext.SelectedStage != null)
        {
            stageName = BattleStageContext.SelectedStage.stageId;
        }

        // stageText：当前关卡的说明文字。
        TMP_Text stageText = CreateText("StageText", root, "\u5173\u5361\uff1a" + stageName, 24,
            FontStyle.Normal, TextAnchor.MiddleLeft, MutedInkColor);
        SetRect(stageText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(50f, -96f), new Vector2(620f, 42f));

        selectedCountText = CreateText("SelectedCount", root, "0/3", 28,
            FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.5f, 0.2f, 0.13f, 1f));
        SetRect(selectedCountText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(1f, 1f), new Vector2(-56f, -50f), new Vector2(240f, 50f));

        // footerWash：底部操作区的底色层。
        Image footerWash = CreateImage("FooterWash", root, new Color(0.97f, 0.94f, 0.86f, 0.76f));
        footerWash.raycastTarget = false;
        SetRect(footerWash.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 132f));

        statusText = CreateText("StatusText", root, string.Empty, 22,
            FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.48f, 0.2f, 0.12f, 1f));
        SetRect(statusText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(-96f, 42f));

        // listPanel：容纳出战候选列表的面板。
        RectTransform listPanel = CreatePanel("ListPanel", root, new Color(0.96f, 0.93f, 0.85f, 0.76f));
        Stretch(listPanel, new Vector2(0f, 0f), new Vector2(1f, 1f),
            new Vector2(48f, 168f), new Vector2(-48f, -148f));
        // panelShadow：列表面板的阴影。
        Shadow panelShadow = listPanel.gameObject.AddComponent<Shadow>();
        panelShadow.effectColor = new Color(0.13f, 0.18f, 0.18f, 0.22f);
        panelShadow.effectDistance = new Vector2(0f, -4f);

        // scrollRect：控制拖动和滚动的组件。
        ScrollRect scrollRect = listPanel.gameObject.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.12f;
        scrollRect.scrollSensitivity = 42f;

        // viewportImage：可见窗口使用的底图。
        Image viewportImage = CreateImage("Viewport", listPanel, new Color(1f, 1f, 1f, 0.01f));
        // viewport：滚动区域中实际可见的窗口。
        RectTransform viewport = viewportImage.rectTransform;
        Stretch(viewport, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-18f, -10f));
        // viewportMask：裁剪超出可见区域内容的遮罩。
        Mask viewportMask = viewportImage.gameObject.AddComponent<Mask>();
        viewportMask.showMaskGraphic = false;

        // listContent：滚动时移动的条目容器。
        RectTransform listContent = CreatePanel("ListContent", viewport, Color.clear);
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = new Vector2(1f, 1f);
        listContent.pivot = new Vector2(0.5f, 1f);
        listContent.anchoredPosition = Vector2.zero;
        listContent.sizeDelta = Vector2.zero;

        // layout：控制子节点排列的布局组件。
        GridLayoutGroup layout = listContent.gameObject.AddComponent<GridLayoutGroup>();
        layout.padding = new RectOffset(22, 22, 22, 22);
        layout.spacing = new Vector2(16f, 12f);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 2;
        layout.cellSize = new Vector2(730f, 94f);

        // contentFitter：使列表高度随条目数量调整的组件。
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
            // emptyText：没有可选角色时显示的提示。
            TMP_Text emptyText = CreateText("EmptyText", listContent, "\u5f53\u524d\u6ca1\u6709\u53ef\u51fa\u6218\u89d2\u8272", 28,
                FontStyle.Bold, TextAnchor.MiddleCenter, InkColor);
            // emptyLayout：空列表提示占用的布局空间。
            LayoutElement emptyLayout = emptyText.gameObject.AddComponent<LayoutElement>();
            emptyLayout.preferredHeight = 160f;
        }
        else
        {
            // i：遍历 ownedShikis 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < ownedShikis.Count; i++)
            {
                CreateShikiButton(listContent, ownedShikis[i]);
            }
        }

        // backButton：退出当前页面的按钮。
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
        // shikiData：角色的基础配置。
        shikigamiDatas shikiData = ShikiDataRepository.GetById(ownedShiki.shikigamiId);
        // button：本轮创建或绑定的按钮。
        Button button = CreateButton("Shiki_" + ownedShiki.instanceId, parent, string.Empty, CardColor);
        // layoutElement：向父布局报告条目尺寸的组件。
        LayoutElement layoutElement = button.gameObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = 94f;
        layoutElement.minHeight = 94f;
        layoutElement.flexibleWidth = 1f;

        // rect：用于定位和调整尺寸的矩形区域。
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(730f, 94f);
        // cardShadow：角色卡片的阴影。
        Shadow cardShadow = button.gameObject.AddComponent<Shadow>();
        cardShadow.effectColor = new Color(0.12f, 0.16f, 0.16f, 0.17f);
        cardShadow.effectDistance = new Vector2(0f, -2f);
        // cardOutline：角色卡片的外框。
        Outline cardOutline = button.gameObject.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0.55f, 0.39f, 0.2f, 0.38f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

        // accent：强调当前卡片的色彩。
        Image accent = CreateImage("SelectedAccent", rect, new Color(0.95f, 0.72f, 0.31f, 1f));
        Stretch(accent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(6f, 0f));
        accent.raycastTarget = false;
        accent.gameObject.SetActive(false);

        // icon：界面展示该配置时使用的图标。
        Image icon = CreateImage("Icon", rect, Color.white);
        SetRect(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(72f, 72f));
        icon.sprite = shikiData.icon;
        icon.color = Color.white;
        icon.preserveAspect = true;

        // displayName：供界面和日志使用的名称。
        string displayName = string.IsNullOrEmpty(shikiData.shikigamiName)
            ? shikiData.shikigamiId
            : shikiData.shikigamiName;
        // level：当前等级，用于计算成长属性。
        int level = Mathf.Max(1, ownedShiki.level);
        // hp：当前生命值。
        int hp = shikiData.maxHP + (level - 1) * HpPerLevel +
            EquipmentStatCalculator.GetTotal(saveData, ownedShiki, "hp");
        // speed：决定行动间隔的速度。
        int speed = shikiData.stspeed + ((level - 1) / 10) * SpeedPerTenLevels +
            EquipmentStatCalculator.GetTotal(saveData, ownedShiki, "speed");
        // label：当前控件显示的文字。
        TMP_Text label = CreateText("Label", rect,
            displayName + "  Lv." + level + "\nHP " + hp + "   Speed " + Mathf.Max(1, speed),
            22, FontStyle.Bold, TextAnchor.MiddleLeft, InkColor);
        Stretch(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
            new Vector2(148f, 12f), new Vector2(-170f, -12f));

        // selectedMark：表示已加入队伍的标识。
        TMP_Text selectedMark = CreateText("SelectedMark", rect, string.Empty, 26,
            FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.55f, 0.18f, 0.1f, 1f));
        SetRect(selectedMark.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f), new Vector2(-78f, 0f), new Vector2(104f, 44f));

        // instanceId：区分同一配置下不同个体的唯一编号。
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

        // i：遍历 saveData.teamShikiInstanceIds 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < saveData.teamShikiInstanceIds.Count && selectedInstanceIds.Count < MaxTeamSize; i++)
        {
            // instanceId：区分同一配置下不同个体的唯一编号。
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
            // startImage：出战按钮的底图。
            Image startImage = startButton.GetComponent<Image>();
            if (startImage != null)
            {
                startImage.color = startButton.interactable
                    ? new Color(0.72f, 0.25f, 0.14f, 1f)
                    : new Color(0.48f, 0.48f, 0.43f, 0.86f);
            }
        }

        // pair：当前字典条目，Key 为查找键，Value 为对应对象。
        foreach (KeyValuePair<string, Button> pair in shikiButtons)
        {
            // selected：当前选中的项或选中状态。
            bool selected = selectedInstanceIds.Contains(pair.Key);
            // image：当前操作的图片组件。
            Image image = pair.Value.GetComponent<Image>();
            if (image != null)
            {
                image.color = selected ? SelectedCardColor : CardColor;
            }

            // labelTransform：文字所在的布局节点。
            Transform labelTransform = pair.Value.transform.Find("Label");
            // label：当前控件显示的文字。
            TMP_Text label = labelTransform == null ? null : labelTransform.GetComponent<TMP_Text>();
            if (label != null)
            {
                label.color = InkColor;
            }

            // markTransform：选中标记所在的布局节点。
            Transform markTransform = pair.Value.transform.Find("SelectedMark");
            // markText：选中标记显示的文字。
            TMP_Text markText = markTransform == null ? null : markTransform.GetComponent<TMP_Text>();
            if (markText != null)
            {
                markText.text = selected ? "\u5df2\u9009" : string.Empty;
            }

            // accent：强调当前卡片的色彩。
            Transform accent = pair.Value.transform.Find("SelectedAccent");
            if (accent != null)
            {
                accent.gameObject.SetActive(selected);
            }

            // outline：加强边缘辨识度的描边。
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

        // 到这里才提交本次编队。复制列表后交给存档管理器，战斗场景会重新读取队伍，不需要持有本页的按钮或角色卡片。
        // 下一站是 basic_scenes，进入后从 whole_speed.Awake 继续读。玩家队伍和此前选择的关卡会在那里汇合。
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
        // canvasObject：承载画布组件的节点。
        GameObject canvasObject = new GameObject("TeamSelectCanvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        // canvas：承载当前界面控件的画布。
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // scaler：按屏幕分辨率缩放界面的组件。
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
        // scrollbarObject：挂载滚动条的节点。
        GameObject scrollbarObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        // scrollbarRect：滚动条的布局区域。
        RectTransform scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
        scrollbarRect.SetParent(parent, false);
        Stretch(scrollbarRect, new Vector2(1f, 0f), new Vector2(1f, 1f),
            new Vector2(-12f, 18f), new Vector2(-6f, -18f));
        scrollbarObject.GetComponent<Image>().color = new Color(0.24f, 0.31f, 0.3f, 0.16f);

        // slidingArea：滑块可以移动的范围。
        GameObject slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
        // slidingRect：滑动区域的矩形布局。
        RectTransform slidingRect = slidingArea.GetComponent<RectTransform>();
        slidingRect.SetParent(scrollbarRect, false);
        Stretch(slidingRect, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        // handle：可沿轨道拖动的滚动条滑块图片。
        Image handle = CreateImage("Handle", slidingRect, new Color(0.55f, 0.3f, 0.2f, 0.78f));
        Stretch(handle.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        // scrollbar：用于改变列表可见位置的滚动条。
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
        // gameObject：承载当前控件的游戏对象。
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        // rectTransform：用于设置锚点、尺寸和坐标的组件。
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        // image：当前操作的图片组件。
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        return image;
    }

    TMP_Text CreateText(string name, RectTransform parent, string text, int fontSize,
        FontStyle fontStyle, TextAnchor alignment, Color color)
    {
        // gameObject：承载当前控件的游戏对象。
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        // rectTransform：用于设置锚点、尺寸和坐标的组件。
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        // label：当前控件显示的文字。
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
        // gameObject：承载当前控件的游戏对象。
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        // rectTransform：用于设置锚点、尺寸和坐标的组件。
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        gameObject.GetComponent<Image>().color = color;

        // button：本轮创建或绑定的按钮。
        Button button = gameObject.GetComponent<Button>();
        button.transition = Selectable.Transition.ColorTint;
        YysUiTheme.ApplyButton(button, color);

        if (!string.IsNullOrEmpty(text))
        {
            // label：当前控件显示的文字。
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
