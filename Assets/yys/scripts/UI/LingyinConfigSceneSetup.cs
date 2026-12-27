// 创建灵印界面，处理式神选择、六个槽位、穿脱、强化及属性对比。
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LingyinConfigSceneSetup : MonoBehaviour
{
    // 灵印页面展示的槽位数。
    const int SlotCount = 6;

    // 深色文字使用的墨色。
    static readonly Color Ink = new Color(0.22f, 0.12f, 0.08f, 1f);
    // 界面的棕色配色。
    static readonly Color Brown = new Color(0.43f, 0.22f, 0.13f, 1f);
    // 用于突出选中或重要信息的金色。
    static readonly Color Gold = new Color(0.76f, 0.45f, 0.18f, 1f);
    // 用于强调的珊瑚色。
    static readonly Color Coral = new Color(0.77f, 0.29f, 0.19f, 1f);
    // 浅色面板使用的奶油色。
    static readonly Color Cream = new Color(1f, 0.965f, 0.88f, 0.94f);
    // 弱化背景使用的浅色。
    static readonly Color Pale = new Color(0.96f, 0.86f, 0.68f, 0.86f);

    // 切换当前角色的按钮集合。
    readonly Dictionary<string, Button> characterButtons = new Dictionary<string, Button>();
    // 按槽位顺序排列的按钮。
    readonly Dictionary<int, Button> slotButtons = new Dictionary<int, Button>();
    // 各槽位当前显示的装备图片。
    readonly Dictionary<int, Image> slotIcons = new Dictionary<int, Image>();
    // 各槽位显示的装备等级。
    readonly Dictionary<int, Text> slotLevels = new Dictionary<int, Text>();

    // 界面创建文字时使用的字体。
    Font uiFont;
    // 进入灵印页时接收的跨场景参数，包括初始角色、切换限制和返回场景。
    LingyinSceneRequest request;
    // 本页或当前操作读取的玩家存档。
    PlayerSaveData saveData;
    // 当前查看或调整装备的角色实例。
    OwnedShikiData selectedShiki;
    // 当前查看或准备操作的装备。
    OwnedEquipmentData selectedEquipment;
    // 玩家选中的装备槽位。
    int selectedSlot = 1;

    // 查看角色和装备的主页面。
    RectTransform basePage;
    // 强化装备时显示的页面。
    RectTransform upgradePage;
    // 角色切换栏的内容节点。
    RectTransform characterStripContent;
    // 放置背包装备条目的容器。
    RectTransform inventoryContent;
    // 展开和收起的装备列表面板。
    GameObject inventoryDrawer;
    // 确认穿戴或强化的弹窗。
    GameObject equipmentActionDialog;
    // 当前角色的立绘组件。
    Image portraitImage;
    // 详情区的装备图标。
    Image detailIcon;
    // 显示当前角色名字。
    Text characterNameText;
    // 显示计算后的角色属性。
    Text characterStatsText;
    // 显示已穿戴的件数。
    Text equippedCountText;
    // 显示已激活的套装效果。
    Text setSummaryText;
    // 详情区的标题。
    Text detailTitleText;
    // 详情区的属性说明。
    Text detailBodyText;
    // 背包抽屉的标题。
    Text drawerTitleText;
    // 当前显示给玩家的操作或结果提示。
    Text statusText;
    // 打开装备选择面板的按钮。
    Button selectEquipmentButton;
    // 操作弹窗中的装备图标。
    Image actionIcon;
    // 操作弹窗的标题。
    Text actionTitleText;
    // 操作弹窗的属性详情。
    Text actionBodyText;
    // 展示换装前后的属性差异。
    Text actionComparisonText;
    // 主操作按钮的动态文字。
    Text actionPrimaryLabel;
    // 强化入口的按钮文字。
    Text actionUpgradeLabel;
    // 执行穿戴等当前主操作的按钮。
    Button actionPrimaryButton;
    // 打开强化页面的按钮。
    Button actionUpgradeButton;

    // 强化页正在处理的装备图标。
    Image upgradeIcon;
    // 强化页的装备名称。
    Text upgradeTitleText;
    // 强化页的等级显示。
    Text upgradeLevelText;
    // 强化前的属性显示。
    Text upgradeCurrentText;
    // 下一等级预览栏的标题。
    Text upgradeNextLabelText;
    // 下一级属性的预览文字。
    Text upgradeNextText;
    // 本次强化进度的提示。
    Text upgradeProgressText;
    // 强化确认按钮的文字。
    Text upgradeActionLabel;
    // 确认执行一次强化的按钮。
    Button upgradeActionButton;
    // 退出强化页的按钮。
    Button upgradeBackButton;
    // 强化动画播放期间用于限制重复操作。
    bool isUpgradeAnimating;

    sealed class EquipmentUpgradeSnapshot
    {
        // 当前等级，用于计算成长属性。
        public int Level;
        // 装备的主属性。
        public string MainStat;
        // 主属性对应的数值。
        public int MainValue;
        // 装备的副属性列表。
        public readonly List<string> SubStats = new List<string>();
        // 与副属性逐项对应的数值。
        public readonly List<int> SubValues = new List<int>();
    }

    // 主要调用：LingyinSceneContext.Consume()、PlayerSaveManager.Load()。
    void Awake()
    {
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        request = LingyinSceneContext.Consume();
        EnsureCamera();
        EnsureEventSystem();
        saveData = PlayerSaveManager.Load();
        BuildUi();
        SelectInitialCharacter();
        RefreshAll();
    }

    void BuildUi()
    {
        // canvas：承载当前界面控件的画布。
        Canvas canvas = CreateCanvas();
        // root：本组对象的根节点。
        RectTransform root = canvas.GetComponent<RectTransform>();
        basePage = CreateRect("LingyinLoadoutPage", root);
        Stretch(basePage, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // background：界面背景节点或图片。
        Image background = CreateImage("WeaponPanelBackground", basePage, Color.white);
        Stretch(background.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        background.sprite = Resources.Load<Sprite>("ShikisUI/weapon_panel");
        background.type = Image.Type.Simple;

        // title：本区域展示的标题。
        Text title = CreateText("Title", basePage, "灵印配置", 38, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(145f, -74f), new Vector2(280f, 54f));

        // backLabel：返回按钮的说明文字。
        string backLabel = request.ReturnSceneName == "Shikis" ? "返回式神" : "返回主界面";
        // backButton：退出当前页面的按钮。
        Button backButton = CreateButton("BackButton", basePage, backLabel, new Color(0.42f, 0.22f, 0.14f, 0.94f), 18);
        SetRect(backButton.GetComponent<RectTransform>(), Vector2.one, Vector2.one, Vector2.one, new Vector2(-82f, -62f), new Vector2(150f, 46f));
        backButton.onClick.AddListener(ReturnToPreviousScene);

        BuildCharacterStrip(basePage);
        BuildCharacterSummary(basePage);
        BuildEquipmentDetail(basePage);
        BuildInventoryDrawer(basePage);
        BuildSixSlots(basePage);
        BuildEquipmentActionDialog(root);
        BuildUpgradePage(root);

        statusText = CreateText("Status", basePage, "", 18, FontStyle.Bold, TextAnchor.MiddleCenter, Coral);
        SetRect(statusText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(560f, 132f), new Vector2(620f, 34f));
    }

    void BuildCharacterStrip(RectTransform parent)
    {
        // strip：横向排列角色的区域。
        RectTransform strip = CreatePanel("CharacterStrip", parent, new Color(1f, 0.95f, 0.84f, 0.54f));
        SetRect(strip, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(150f, 32f), new Vector2(820f, 90f));
        strip.gameObject.SetActive(!request.LockCharacter);
        if (request.LockCharacter) return;

        characterStripContent = CreateHorizontalScrollContent("OwnedShikiStrip", strip);
        BuildCharacterButtons();
    }

    // 主要调用：ShikiDataRepository.GetById()。
    void BuildCharacterButtons()
    {
        characterButtons.Clear();
        if (saveData == null || saveData.ownedShikis == null || characterStripContent == null) return;

        // i：遍历 saveData.ownedShikis 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            // owned：当前读取的玩家持有实例。
            OwnedShikiData owned = saveData.ownedShikis[i];
            // data：当前处理的配置或数据对象。
            shikigamiDatas data = owned == null ? null : ShikiDataRepository.GetById(owned.shikigamiId);
            if (owned == null || data == null) continue;

            // button：本轮创建或绑定的按钮。
            Button button = CreateButton("Shiki_" + owned.instanceId, characterStripContent, "", new Color(1f, 0.93f, 0.8f, 0.92f));
            // layout：控制子节点排列的布局组件。
            LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 74f;
            layout.preferredHeight = 74f;
            // icon：界面展示该配置时使用的图标。
            Image icon = CreateImage("Icon", button.GetComponent<RectTransform>(), Color.white);
            Stretch(icon.rectTransform, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));
            icon.sprite = data.icon;
            icon.preserveAspect = true;
            // id：用于查找当前对象的标识。
            string id = owned.instanceId;
            button.onClick.AddListener(() => SelectCharacter(id));
            characterButtons[id] = button;
        }
    }

    void BuildCharacterSummary(RectTransform parent)
    {
        // portraitFrame：立绘外框。
        RectTransform portraitFrame = CreatePanel("PortraitFrame", parent, new Color(1f, 0.95f, 0.85f, 0.25f));
        SetRect(portraitFrame, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(165f, 154f), new Vector2(355f, 660f));
        portraitFrame.gameObject.AddComponent<RectMask2D>();
        portraitImage = CreateImage("Portrait", portraitFrame, Color.white);
        Stretch(portraitImage.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        portraitImage.preserveAspect = true;

        characterNameText = CreateText("CharacterName", parent, "", 31, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
        SetRect(characterNameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(530f, -125f), new Vector2(450f, 48f));

        characterStatsText = CreateText("CharacterStats", parent, "", 20, FontStyle.Bold, TextAnchor.UpperLeft, Brown);
        SetRect(characterStatsText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(530f, -182f), new Vector2(440f, 90f));

        equippedCountText = CreateText("EquippedCount", parent, "", 21, FontStyle.Bold, TextAnchor.MiddleLeft, Coral);
        SetRect(equippedCountText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(530f, -274f), new Vector2(440f, 36f));

        setSummaryText = CreateText("SetSummary", parent, "", 18, FontStyle.Normal, TextAnchor.UpperLeft, Brown);
        SetRect(setSummaryText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(530f, -318f), new Vector2(450f, 104f));
    }

    void BuildEquipmentDetail(RectTransform parent)
    {
        // detail：展示属性详情的区域。
        RectTransform detail = CreatePanel("EquipmentDetail", parent, new Color(1f, 0.93f, 0.78f, 0.77f));
        SetRect(detail, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(500f, 170f), new Vector2(485f, 350f));

        detailIcon = CreateImage("EquipmentIcon", detail, new Color(1f, 1f, 1f, 0.15f));
        SetRect(detailIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(124f, 124f));
        detailIcon.preserveAspect = true;

        detailTitleText = CreateText("DetailTitle", detail, "选择一个灵印", 23, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
        SetRect(detailTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(158f, -16f), new Vector2(-176f, 42f));
        detailBodyText = CreateText("DetailBody", detail, "点击右侧槽位查看该位置灵印", 17, FontStyle.Normal, TextAnchor.UpperLeft, Brown);
        SetRect(detailBodyText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(158f, -62f), new Vector2(-176f, -124f));

        selectEquipmentButton = CreateButton("OpenInventoryButton", detail, "选择 / 更换灵印", new Color(0.52f, 0.35f, 0.19f, 1f), 20);
        SetRect(selectEquipmentButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(230f, 48f));
        selectEquipmentButton.onClick.AddListener(OpenInventoryDrawer);
    }

    void BuildInventoryDrawer(RectTransform parent)
    {
        // drawer：展开装备列表的抽屉面板。
        RectTransform drawer = CreatePanel("InventoryDrawer", parent, new Color(1f, 0.965f, 0.88f, 0.985f));
        SetRect(drawer, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(485f, 130f), new Vector2(520f, 610f));
        inventoryDrawer = drawer.gameObject;

        drawerTitleText = CreateText("DrawerTitle", drawer, "1号位灵印", 25, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
        SetRect(drawerTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(22f, -18f), new Vector2(-92f, 44f));
        // close：点击后关闭抽屉并返回穿戴界面的按钮。
        Button close = CreateButton("CloseDrawer", drawer, "返回穿戴", new Color(0.42f, 0.25f, 0.17f, 0.95f), 16);
        SetRect(close.GetComponent<RectTransform>(), Vector2.one, Vector2.one, Vector2.one, new Vector2(-18f, -18f), new Vector2(102f, 40f));
        close.onClick.AddListener(CloseInventoryToLoadout);

        inventoryContent = CreateGridScrollContent("InventoryScroll", drawer, new Vector2(18f, 72f), new Vector2(-18f, -18f));
        inventoryDrawer.SetActive(false);
    }

    void BuildEquipmentActionDialog(RectTransform root)
    {
        // blocker：阻挡点击穿透到下层的节点。
        Image blocker = CreateImage("EquipmentActionDialog", root, new Color(0.16f, 0.09f, 0.05f, 0.48f));
        Stretch(blocker.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        equipmentActionDialog = blocker.gameObject;

        // panel：当前构建的界面面板。
        RectTransform panel = CreatePanel("ActionPanel", blocker.rectTransform, new Color(1f, 0.965f, 0.88f, 0.995f));
        SetRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 570f));

        // heading：当前区域的标题文字。
        Text heading = CreateText("Heading", panel, "灵印操作", 31, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
        SetRect(heading.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(34f, -24f), new Vector2(-68f, 48f));

        actionIcon = CreateImage("EquipmentIcon", panel, Color.white);
        SetRect(actionIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(38f, -92f), new Vector2(220f, 220f));
        actionIcon.preserveAspect = true;

        actionTitleText = CreateText("EquipmentTitle", panel, "", 27, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
        SetRect(actionTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(286f, -88f), new Vector2(-326f, 48f));
        actionBodyText = CreateText("EquipmentStats", panel, "", 20, FontStyle.Normal, TextAnchor.UpperLeft, Brown);
        SetRect(actionBodyText.rectTransform, new Vector2(0f, 0.48f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(286f, -144f), new Vector2(-326f, -176f));

        actionComparisonText = CreateText("SlotComparison", panel, "", 18, FontStyle.Normal, TextAnchor.UpperLeft, Brown);
        SetRect(actionComparisonText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.46f), new Vector2(0f, 1f), new Vector2(38f, -10f), new Vector2(-76f, -88f));

        actionPrimaryButton = CreateButton("PrimaryAction", panel, "安装", Coral, 21);
        SetRect(actionPrimaryButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(45f, 28f), new Vector2(190f, 54f));
        actionPrimaryButton.onClick.AddListener(PerformPrimaryEquipmentAction);
        actionPrimaryLabel = actionPrimaryButton.GetComponentInChildren<Text>();

        actionUpgradeButton = CreateButton("UpgradeAction", panel, "强化", Gold, 21);
        SetRect(actionUpgradeButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(190f, 54f));
        actionUpgradeButton.onClick.AddListener(OpenUpgradePage);
        actionUpgradeLabel = actionUpgradeButton.GetComponentInChildren<Text>();

        // returnButton：回到上一页的按钮。
        Button returnButton = CreateButton("ReturnToInventory", panel, "返回背包", new Color(0.42f, 0.28f, 0.2f, 1f), 20);
        SetRect(returnButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-45f, 28f), new Vector2(190f, 54f));
        returnButton.onClick.AddListener(CloseEquipmentActionDialog);

        equipmentActionDialog.SetActive(false);
    }

    void BuildSixSlots(RectTransform parent)
    {
        // slotTitle：当前槽位的说明文字。
        Text slotTitle = CreateText("SlotTitle", parent, "六个灵印位置", 25, FontStyle.Bold, TextAnchor.MiddleCenter, Ink);
        SetRect(slotTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1068f, -70f), new Vector2(430f, 46f));

        // centers：各个槽位的中心坐标。
        Vector2[] centers =
        {
            new Vector2(1171f, 715f), new Vector2(1394f, 715f),
            new Vector2(1171f, 487f), new Vector2(1394f, 487f),
            new Vector2(1171f, 260f), new Vector2(1394f, 260f)
        };

        // slot：当前装备或角色槽位。
        for (int slot = 1; slot <= SlotCount; slot++)
        {
            // capturedSlot：给点击回调单独保留这一轮的槽位编号，避免循环结束后读到变化的索引。
            int capturedSlot = slot;
            // button：本轮创建或绑定的按钮。
            Button button = CreateButton("EquipmentSlot_" + slot, parent, "", new Color(1f, 0.9f, 0.7f, 0.04f));
            SetRect(button.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), centers[slot - 1], new Vector2(172f, 172f));

            // icon：界面展示该配置时使用的图标。
            Image icon = CreateImage("Icon", button.GetComponent<RectTransform>(), new Color(1f, 1f, 1f, 0f));
            SetRect(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(146f, 146f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            // number：解析出的编号。
            Text number = CreateText("SlotNumber", button.GetComponent<RectTransform>(), slot + "号位", 16, FontStyle.Bold, TextAnchor.UpperLeft, Brown);
            Stretch(number.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 6f), new Vector2(-8f, -6f));
            number.raycastTarget = false;
            // level：当前等级，用于计算成长属性。
            Text level = CreateText("Level", button.GetComponent<RectTransform>(), "空", 17, FontStyle.Bold, TextAnchor.LowerRight, Coral);
            Stretch(level.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 6f), new Vector2(-9f, -8f));
            level.raycastTarget = false;

            button.onClick.AddListener(() => SelectSlot(capturedSlot));
            slotButtons[slot] = button;
            slotIcons[slot] = icon;
            slotLevels[slot] = level;
        }
    }

    void BuildUpgradePage(RectTransform root)
    {
        upgradePage = CreateRect("EquipmentUpgradePage", root);
        Stretch(upgradePage, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        // background：界面背景节点或图片。
        Image background = upgradePage.gameObject.AddComponent<Image>();
        background.sprite = Resources.Load<Sprite>("ShikisUI/weapon_panel");
        background.color = Color.white;

        // veil：弹窗下方的遮罩层。
        Image veil = CreateImage("LightVeil", upgradePage, new Color(1f, 0.96f, 0.87f, 0.72f));
        Stretch(veil.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // title：本区域展示的标题。
        Text title = CreateText("PageTitle", upgradePage, "灵印强化", 44, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -86f), new Vector2(300f, 56f));
        upgradeBackButton = CreateButton("BackToLoadout", upgradePage, "返回穿戴", new Color(0.42f, 0.22f, 0.14f, 0.94f), 22);
        SetRect(upgradeBackButton.GetComponent<RectTransform>(), Vector2.one, Vector2.one, Vector2.one, new Vector2(-82f, -64f), new Vector2(142f, 48f));
        upgradeBackButton.onClick.AddListener(CloseUpgradePage);

        // artFrame：放置装备图片的边框。
        RectTransform artFrame = CreatePanel("UpgradeArtFrame", upgradePage, new Color(1f, 0.91f, 0.72f, 0.75f));
        SetRect(artFrame, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(210f, 210f), new Vector2(470f, 560f));
        upgradeIcon = CreateImage("UpgradeIcon", artFrame, Color.white);
        SetRect(upgradeIcon.rectTransform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330f, 330f));
        upgradeIcon.preserveAspect = true;

        upgradeTitleText = CreateText("UpgradeName", artFrame, "", 34, FontStyle.Bold, TextAnchor.MiddleCenter, Ink);
        SetRect(upgradeTitleText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(-30f, 54f));
        upgradeLevelText = CreateText("UpgradeLevel", artFrame, "", 28, FontStyle.Bold, TextAnchor.MiddleCenter, Coral);
        SetRect(upgradeLevelText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(-30f, 44f));

        // stats：汇总后用于展示的属性。
        RectTransform stats = CreatePanel("UpgradeStats", upgradePage, Cream);
        SetRect(stats, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(760f, 210f), new Vector2(650f, 560f));
        // currentLabel：当前选项显示的文字。
        Text currentLabel = CreateText("CurrentLabel", stats, "当前属性", 28, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
        SetRect(currentLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -36f), new Vector2(250f, 40f));
        upgradeCurrentText = CreateText("CurrentStats", stats, "", 25, FontStyle.Normal, TextAnchor.UpperLeft, Brown);
        SetRect(upgradeCurrentText.rectTransform, new Vector2(0f, 0.48f), new Vector2(0.48f, 1f), new Vector2(0f, 1f), new Vector2(34f, -92f), new Vector2(-46f, -112f));

        upgradeNextLabelText = CreateText("NextLabel", stats, "下一级预览", 28, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
        SetRect(upgradeNextLabelText.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(18f, -36f), new Vector2(-40f, 40f));
        upgradeNextText = CreateText("NextStats", stats, "", 25, FontStyle.Normal, TextAnchor.UpperLeft, Coral);
        SetRect(upgradeNextText.rectTransform, new Vector2(0.5f, 0.48f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(18f, -92f), new Vector2(-40f, -112f));

        upgradeProgressText = CreateText("Progress", stats, "", 24, FontStyle.Bold, TextAnchor.MiddleCenter, Brown);
        SetRect(upgradeProgressText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 132f), new Vector2(-70f, 46f));
        upgradeActionButton = CreateButton("UpgradeAction", stats, "强化 +1（免费）", Coral, 25);
        SetRect(upgradeActionButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(280f, 64f));
        upgradeActionButton.onClick.AddListener(UpgradeSelected);
        upgradeActionLabel = upgradeActionButton.GetComponentInChildren<Text>();
        upgradePage.gameObject.SetActive(false);
    }

    // 主要调用：PlayerSaveManager.FindOwnedShikiByInstanceId()。
    void SelectInitialCharacter()
    {
        // initialId：进入页面时优先选择的实例编号。
        string initialId = request.SelectedShikiInstanceId;
        if (!string.IsNullOrEmpty(initialId))
            selectedShiki = PlayerSaveManager.FindOwnedShikiByInstanceId(saveData, initialId);

        if (selectedShiki == null && saveData != null && saveData.ownedShikis != null)
        {
            // i：遍历 saveData.ownedShikis 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < saveData.ownedShikis.Count; i++)
            {
                if (saveData.ownedShikis[i] == null) continue;
                selectedShiki = saveData.ownedShikis[i];
                break;
            }
        }

        if (request.LockCharacter && selectedShiki == null)
            Debug.LogWarning("LingyinConfigSceneSetup: requested shiki instance was not found.");

        selectedEquipment = FindEquippedInSlot(selectedSlot);
    }

    // 主要调用：PlayerSaveManager.FindOwnedShikiByInstanceId()。
    void SelectCharacter(string instanceId)
    {
        if (request.LockCharacter) return;
        selectedShiki = PlayerSaveManager.FindOwnedShikiByInstanceId(saveData, instanceId);
        selectedSlot = 1;
        selectedEquipment = FindEquippedInSlot(selectedSlot);
        if (inventoryDrawer != null) inventoryDrawer.SetActive(false);
        if (equipmentActionDialog != null) equipmentActionDialog.SetActive(false);
        RefreshAll();
    }

    void SelectSlot(int slot)
    {
        selectedSlot = Mathf.Clamp(slot, 1, SlotCount);
        selectedEquipment = FindEquippedInSlot(selectedSlot);
        RefreshSlots();
        RefreshDetail();
        OpenInventoryDrawer();
    }

    // 主要调用：PlayerSaveManager.FindEquipment()。
    void SelectEquipment(string instanceId)
    {
        selectedEquipment = PlayerSaveManager.FindEquipment(saveData, instanceId);
        if (selectedEquipment != null) selectedSlot = selectedEquipment.slotIndex;
        RefreshSlots();
        RefreshDetail();
        OpenEquipmentActionDialog();
    }

    void OpenInventoryDrawer()
    {
        if (inventoryDrawer == null) return;
        if (equipmentActionDialog != null) equipmentActionDialog.SetActive(false);
        inventoryDrawer.SetActive(true);
        inventoryDrawer.transform.SetAsLastSibling();
        RefreshInventory();
    }

    void CloseInventoryToLoadout()
    {
        if (equipmentActionDialog != null) equipmentActionDialog.SetActive(false);
        if (inventoryDrawer != null) inventoryDrawer.SetActive(false);
        selectedEquipment = FindEquippedInSlot(selectedSlot);
        RefreshAll();
    }

    void OpenEquipmentActionDialog()
    {
        if (selectedEquipment == null || equipmentActionDialog == null) return;
        equipmentActionDialog.SetActive(true);
        equipmentActionDialog.transform.SetAsLastSibling();
        RefreshEquipmentActionDialog();
    }

    void CloseEquipmentActionDialog()
    {
        if (equipmentActionDialog != null) equipmentActionDialog.SetActive(false);
        if (inventoryDrawer != null && inventoryDrawer.activeSelf)
        {
            inventoryDrawer.transform.SetAsLastSibling();
            RefreshInventory();
        }
    }

    void PerformPrimaryEquipmentAction()
    {
        if (selectedEquipment == null || selectedShiki == null) return;
        if (IsEquippedBySelectedShiki(selectedEquipment.instanceId)) UnequipSelected();
        else EquipSelected();
    }

    // 将选中的灵印装到当前式神，再刷新选择和属性。
    // 涉及的调用：PlayerSaveManager.EquipItem()。
    void EquipSelected()
    {
        if (selectedShiki == null || selectedEquipment == null) return;
        if (!PlayerSaveManager.EquipItem(selectedShiki.instanceId, selectedEquipment.instanceId))
        {
            SetStatus("装备失败，请检查存档");
            return;
        }

        ReloadSelection();
        ReturnToLoadoutAfterAction("已装备到 " + selectedSlot + " 号位");
    }

    // 卸下当前角色的灵印并刷新显示。
    // 涉及的调用：PlayerSaveManager.UnequipItem()。
    void UnequipSelected()
    {
        if (selectedShiki == null || selectedEquipment == null) return;
        if (!IsEquippedBySelectedShiki(selectedEquipment.instanceId))
        {
            SetStatus("该灵印未装备在当前式神身上");
            return;
        }

        if (!PlayerSaveManager.UnequipItem(selectedShiki.instanceId, selectedEquipment.instanceId)) return;
        ReloadSelection();
        ReturnToLoadoutAfterAction("已卸下灵印");
    }

    void ReturnToLoadoutAfterAction(string message)
    {
        if (equipmentActionDialog != null) equipmentActionDialog.SetActive(false);
        if (inventoryDrawer != null) inventoryDrawer.SetActive(false);
        selectedEquipment = FindEquippedInSlot(selectedSlot);
        RefreshAll();
        SetStatus(message);
    }

    void OpenUpgradePage()
    {
        if (selectedEquipment == null)
        {
            SetStatus("请先选择要强化的灵印");
            return;
        }

        upgradePage.gameObject.SetActive(true);
        upgradePage.SetAsLastSibling();
        RefreshUpgradePage();
    }

    void CloseUpgradePage()
    {
        if (isUpgradeAnimating) return;
        upgradePage.gameObject.SetActive(false);
        ReturnToLoadoutAfterAction("");
    }

    // 记录强化前的属性，尝试升级并展示前后差值。
    // 涉及的调用：PlayerSaveManager.TryUpgradeEquipment()、PlayerSaveManager.Load()。
    void UpgradeSelected()
    {
        if (selectedEquipment == null || isUpgradeAnimating) return;
        isUpgradeAnimating = true;
        upgradeActionButton.interactable = false;
        upgradeBackButton.interactable = false;

        // before：操作前保留的值。
        EquipmentUpgradeSnapshot before = CaptureUpgradeSnapshot(selectedEquipment);
        // equipmentId：装备配置编号。
        string equipmentId = selectedEquipment.instanceId;
        if (!PlayerSaveManager.TryUpgradeEquipment(equipmentId))
        {
            isUpgradeAnimating = false;
            upgradeBackButton.interactable = true;
            SetStatus("灵印已满级或不存在");
            RefreshUpgradePage();
            return;
        }

        saveData = PlayerSaveManager.Load();
        selectedEquipment = PlayerSaveManager.FindEquipment(saveData, equipmentId);
        selectedShiki = selectedShiki == null ? null : PlayerSaveManager.FindOwnedShikiByInstanceId(saveData, selectedShiki.instanceId);
        // after：操作完成后得到的值。
        EquipmentUpgradeSnapshot after = CaptureUpgradeSnapshot(selectedEquipment);
        StartCoroutine(PlayUpgradeAnimation(before, after));
    }

    IEnumerator PlayUpgradeAnimation(EquipmentUpgradeSnapshot before, EquipmentUpgradeSnapshot after)
    {
        // iconRect：图标的布局范围。
        RectTransform iconRect = upgradeIcon.rectTransform;
        // originalScale：动画结束时要恢复的初始缩放。
        Vector3 originalScale = Vector3.one;
        // originalColor：动画结束时要恢复的初始颜色。
        Color originalColor = Color.white;
        upgradeCurrentText.text = BuildSnapshotStats(before);
        upgradeNextLabelText.text = "强化结果";
        upgradeNextText.text = BuildComparisonStats(before, after, 0f);
        upgradeLevelText.text = "+" + before.Level + " → +" + after.Level;
        upgradeProgressText.text = "强化成功  +" + before.Level + " → +" + after.Level;
        upgradeActionLabel.text = "强化中...";

        // elapsed：从本次处理开始已经过去的时间。
        float elapsed = 0f;
        // introDuration：进入动画持续的秒数。
        const float introDuration = 0.15f;
        while (elapsed < introDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            // progress：当前进度值。
            float progress = Mathf.Clamp01(elapsed / introDuration);
            // eased：应用缓动曲线后的进度。
            float eased = SmoothStep(progress);
            iconRect.localScale = Vector3.Lerp(originalScale, Vector3.one * 1.08f, eased);
            upgradeIcon.color = Color.Lerp(originalColor, new Color(1f, 0.88f, 0.55f, 1f), eased);
            yield return null;
        }

        elapsed = 0f;
        // comparisonDuration：展示属性对比的秒数。
        const float comparisonDuration = 0.6f;
        while (elapsed < comparisonDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            // progress：当前进度值。
            float progress = Mathf.Clamp01(elapsed / comparisonDuration);
            upgradeNextText.text = BuildComparisonStats(before, after, SmoothStep(progress));
            yield return null;
        }

        upgradeNextText.text = BuildComparisonStats(before, after, 1f);
        elapsed = 0f;
        // outroDuration：退出动画持续的秒数。
        const float outroDuration = 0.15f;
        while (elapsed < outroDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            // progress：当前进度值。
            float progress = Mathf.Clamp01(elapsed / outroDuration);
            // eased：应用缓动曲线后的进度。
            float eased = SmoothStep(progress);
            iconRect.localScale = Vector3.Lerp(Vector3.one * 1.08f, originalScale, eased);
            upgradeIcon.color = Color.Lerp(new Color(1f, 0.88f, 0.55f, 1f), originalColor, eased);
            yield return null;
        }

        ResetUpgradeAnimationVisuals();
        SetStatus("强化成功，当前 +" + after.Level);
        RefreshUpgradePage();
        RefreshSlots();
        RefreshCharacterSummary();
        RefreshDetail();
    }

    // 主要调用：EquipmentUpgradeRules.ClampLevel()、EquipmentUpgradeRules.GetMainStatValue()。
    EquipmentUpgradeSnapshot CaptureUpgradeSnapshot(OwnedEquipmentData equipment)
    {
        // snapshot：当前时刻复制出的数据，后续遍历以此为准。
        var snapshot = new EquipmentUpgradeSnapshot
        {
            Level = EquipmentUpgradeRules.ClampLevel(equipment.level),
            MainStat = equipment.mainStat
        };
        snapshot.MainValue = EquipmentUpgradeRules.GetMainStatValue(snapshot.MainStat, snapshot.Level);
        if (equipment.subStats == null) return snapshot;

        // i：遍历 equipment.subStats 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < equipment.subStats.Count; i++)
        {
            // stat：当前计算的属性类型。
            string stat = equipment.subStats[i];
            snapshot.SubStats.Add(stat);
            snapshot.SubValues.Add(EquipmentUpgradeRules.GetSubStatValue(stat, snapshot.Level));
        }
        return snapshot;
    }

    // 主要调用：EquipmentStatCalculator.GetLocalizedStat()。
    string BuildSnapshotStats(EquipmentUpgradeSnapshot snapshot)
    {
        // builder：逐段拼接界面文字的缓冲区。
        var builder = new StringBuilder();
        builder.Append("主属性  ").Append(EquipmentStatCalculator.GetLocalizedStat(snapshot.MainStat)).Append(" +").Append(snapshot.MainValue);
        // i：遍历 snapshot.SubStats 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < snapshot.SubStats.Count; i++)
        {
            builder.Append("\n副属性  ").Append(EquipmentStatCalculator.GetLocalizedStat(snapshot.SubStats[i])).Append(" +").Append(snapshot.SubValues[i]);
        }
        return builder.ToString();
    }

    string BuildComparisonStats(EquipmentUpgradeSnapshot before, EquipmentUpgradeSnapshot after, float progress)
    {
        // builder：逐段拼接界面文字的缓冲区。
        var builder = new StringBuilder();
        AppendComparisonLine(builder, "主属性", before.MainStat, before.MainValue, after.MainValue, progress);
        // count：当前满足条件或需要处理的数量。
        int count = Mathf.Min(before.SubStats.Count, after.SubStats.Count);
        // i：本轮遍历的下标。
        for (int i = 0; i < count; i++)
        {
            builder.Append('\n');
            AppendComparisonLine(builder, "副属性", before.SubStats[i], before.SubValues[i], after.SubValues[i], progress);
        }
        return builder.ToString();
    }

    // 主要调用：EquipmentStatCalculator.GetLocalizedStat()。
    static void AppendComparisonLine(StringBuilder builder, string label, string stat, int oldValue, int newValue, float progress)
    {
        builder.Append(label).Append("  ").Append(EquipmentStatCalculator.GetLocalizedStat(stat)).Append(" +");
        if (oldValue == newValue)
        {
            builder.Append(newValue);
            return;
        }

        // displayedValue：最终向玩家展示的数值。
        int displayedValue = Mathf.RoundToInt(Mathf.Lerp(oldValue, newValue, progress));
        builder.Append(oldValue).Append(" → +").Append(displayedValue);
    }

    static float SmoothStep(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }

    void ResetUpgradeAnimationVisuals()
    {
        isUpgradeAnimating = false;
        if (upgradeIcon != null)
        {
            upgradeIcon.rectTransform.localScale = Vector3.one;
            upgradeIcon.color = Color.white;
        }
        if (upgradeBackButton != null) upgradeBackButton.interactable = true;
    }

    void OnDisable()
    {
        ResetUpgradeAnimationVisuals();
    }

    // 主要调用：PlayerSaveManager.Load()、PlayerSaveManager.FindOwnedShikiByInstanceId()。
    void ReloadSelection()
    {
        // shikiId：要查找的角色编号。
        string shikiId = selectedShiki == null ? "" : selectedShiki.instanceId;
        // equipmentId：装备配置编号。
        string equipmentId = selectedEquipment == null ? "" : selectedEquipment.instanceId;
        saveData = PlayerSaveManager.Load();
        selectedShiki = PlayerSaveManager.FindOwnedShikiByInstanceId(saveData, shikiId);
        selectedEquipment = PlayerSaveManager.FindEquipment(saveData, equipmentId);
    }

    void RefreshAll()
    {
        RefreshCharacterButtons();
        RefreshCharacterSummary();
        RefreshSlots();
        RefreshInventory();
        RefreshDetail();
        if (equipmentActionDialog != null && equipmentActionDialog.activeSelf) RefreshEquipmentActionDialog();
    }

    void RefreshCharacterButtons()
    {
        // pair：当前字典条目，Key 为查找键，Value 为对应对象。
        foreach (KeyValuePair<string, Button> pair in characterButtons)
        {
            // selected：当前选中的项或选中状态。
            bool selected = selectedShiki != null && pair.Key == selectedShiki.instanceId;
            SetButtonColor(pair.Value, selected ? new Color(0.92f, 0.65f, 0.42f, 1f) : new Color(1f, 0.93f, 0.8f, 0.92f));
        }
    }

    // 主要调用：ShikiDataRepository.GetById()、EquipmentStatCalculator.GetTotal()。
    void RefreshCharacterSummary()
    {
        if (selectedShiki == null)
        {
            characterNameText.text = "没有可配置的式神";
            characterStatsText.text = "";
            equippedCountText.text = "已装备 0/6";
            setSummaryText.text = "套装效果（2件/4件）：无";
            portraitImage.sprite = null;
            return;
        }

        // data：当前处理的配置或数据对象。
        shikigamiDatas data = ShikiDataRepository.GetById(selectedShiki.shikigamiId);
        // displayName：供界面和日志使用的名称。
        string displayName = data == null || string.IsNullOrEmpty(data.shikigamiName) ? selectedShiki.shikigamiId : data.shikigamiName;
        characterNameText.text = displayName + "  Lv." + Mathf.Max(1, selectedShiki.level) + (request.LockCharacter ? "  ·  专属配置" : "");
        portraitImage.sprite = data == null ? null : (data.lihui != null ? data.lihui : data.icon);

        // hpBonus：装备增加的生命值。
        int hpBonus = EquipmentStatCalculator.GetTotal(saveData, selectedShiki, "hp");
        // speedBonus：装备增加的速度。
        int speedBonus = EquipmentStatCalculator.GetTotal(saveData, selectedShiki, "speed");
        // baseHp：计入加成前的生命值。
        int baseHp = data == null ? 0 : data.maxHP;
        // baseSpeed：计入加成前的速度。
        int baseSpeed = data == null ? 0 : data.stspeed;
        characterStatsText.text = "生命  " + baseHp + "  + " + hpBonus + "\n速度  " + baseSpeed + "  + " + speedBonus;

        // equipped：已穿戴的物品或其绑定情况。
        List<OwnedEquipmentData> equipped = PlayerSaveManager.GetEquippedItems(saveData, selectedShiki.instanceId);
        equippedCountText.text = "已装备 " + equipped.Count + "/6";
        setSummaryText.text = BuildSetSummary(equipped);
    }

    // 主要调用：EquipmentDataRepository.GetById()。
    void RefreshSlots()
    {
        // slot：当前装备或角色槽位。
        for (int slot = 1; slot <= SlotCount; slot++)
        {
            // equipment：正在查询或修改的装备。
            OwnedEquipmentData equipment = FindEquippedInSlot(slot);
            // template：创建新对象时复制的模板。
            EquipmentData template = equipment == null ? null : EquipmentDataRepository.GetById(equipment.equipmentDataId);
            // icon：界面展示该配置时使用的图标。
            Image icon = slotIcons[slot];
            icon.sprite = template == null ? null : template.icon;
            icon.color = icon.sprite == null ? new Color(1f, 1f, 1f, 0f) : Color.white;
            slotLevels[slot].text = equipment == null ? "空" : "+" + equipment.level;
            SetButtonColor(slotButtons[slot], slot == selectedSlot ? new Color(0.95f, 0.62f, 0.3f, 0.2f) : new Color(1f, 0.9f, 0.7f, 0.04f));
        }
    }

    // 主要调用：EquipmentDataRepository.GetById()。
    void RefreshInventory()
    {
        if (inventoryContent == null) return;
        ClearChildren(inventoryContent);
        if (drawerTitleText != null) drawerTitleText.text = selectedSlot + "号位灵印";
        if (saveData == null || saveData.ownedEquipments == null) return;

        // i：遍历 saveData.ownedEquipments 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < saveData.ownedEquipments.Count; i++)
        {
            // equipment：正在查询或修改的装备。
            OwnedEquipmentData equipment = saveData.ownedEquipments[i];
            if (equipment == null || equipment.slotIndex != selectedSlot) continue;
            // template：创建新对象时复制的模板。
            EquipmentData template = EquipmentDataRepository.GetById(equipment.equipmentDataId);
            // item：当前循环或池操作处理的对象。
            Button item = CreateButton("Equipment_" + equipment.instanceId, inventoryContent, "", new Color(1f, 0.91f, 0.76f, 0.94f));

            // icon：界面展示该配置时使用的图标。
            Image icon = CreateImage("Icon", item.GetComponent<RectTransform>(), Color.white);
            SetRect(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(44f, 0f), new Vector2(70f, 70f));
            icon.sprite = template == null ? null : template.icon;
            icon.preserveAspect = true;
            // name：用于标识或显示对象的名称。
            string name = GetEquipmentName(equipment, template);
            // label：当前控件显示的文字。
            Text label = CreateText("Label", item.GetComponent<RectTransform>(), name + "  +" + equipment.level + "\n" + BuildShortStat(equipment), 16, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(86f, 6f), new Vector2(-8f, -6f));
            // id：用于查找当前对象的标识。
            string id = equipment.instanceId;
            item.onClick.AddListener(() => SelectEquipment(id));

            if (IsEquippedByAnyShiki(id))
            {
                // badge：用于标明状态的角标。
                Text badge = CreateText("OwnerBadge", item.GetComponent<RectTransform>(), "已装备", 13, FontStyle.Bold, TextAnchor.UpperRight, Coral);
                Stretch(badge.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 4f), new Vector2(-7f, -4f));
            }
        }
    }

    // 主要调用：EquipmentDataRepository.GetById()。
    void RefreshDetail()
    {
        if (selectedEquipment == null)
        {
            detailTitleText.text = selectedSlot + "号位 · 空";
            detailBodyText.text = "打开背包选择该位置的灵印。\n每个式神可装备六件，套装按 2/4 件触发。";
            detailIcon.sprite = null;
            detailIcon.color = new Color(1f, 1f, 1f, 0.12f);
            selectEquipmentButton.interactable = selectedShiki != null;
            selectEquipmentButton.GetComponentInChildren<Text>().text = "选择灵印";
            return;
        }

        // template：创建新对象时复制的模板。
        EquipmentData template = EquipmentDataRepository.GetById(selectedEquipment.equipmentDataId);
        detailTitleText.text = GetEquipmentName(selectedEquipment, template) + "  +" + selectedEquipment.level;
        detailIcon.sprite = template == null ? null : template.icon;
        detailIcon.color = detailIcon.sprite == null ? new Color(1f, 1f, 1f, 0.12f) : Color.white;
        detailBodyText.text = selectedEquipment.slotIndex + "号位\n" + BuildDetailedStats(selectedEquipment, selectedEquipment.level) + "\n所属：" + GetEquipmentOwnerName(selectedEquipment.instanceId);
        selectEquipmentButton.interactable = selectedShiki != null;
        selectEquipmentButton.GetComponentInChildren<Text>().text = "选择 / 更换灵印";
    }

    // 主要调用：EquipmentDataRepository.GetById()、EquipmentUpgradeRules.IsMaxLevel()。
    void RefreshEquipmentActionDialog()
    {
        if (selectedEquipment == null || selectedShiki == null) return;

        // template：创建新对象时复制的模板。
        EquipmentData template = EquipmentDataRepository.GetById(selectedEquipment.equipmentDataId);
        actionIcon.sprite = template == null ? null : template.icon;
        actionIcon.color = actionIcon.sprite == null ? new Color(1f, 1f, 1f, 0.12f) : Color.white;
        actionTitleText.text = GetEquipmentName(selectedEquipment, template) + "  +" + selectedEquipment.level;
        actionBodyText.text = selectedEquipment.slotIndex + "号位\n" + BuildDetailedStats(selectedEquipment, selectedEquipment.level) +
                              "\n当前所属：" + GetEquipmentOwnerName(selectedEquipment.instanceId);

        // currentSlotEquipment：角色当前槽位已经穿戴的装备。
        OwnedEquipmentData currentSlotEquipment = FindEquippedInSlot(selectedSlot);
        // equippedByCurrent：这件装备是否由当前角色穿戴。
        bool equippedByCurrent = IsEquippedBySelectedShiki(selectedEquipment.instanceId);
        // ownerName：已穿戴这件装备的角色名称。
        string ownerName = GetEquipmentOwnerName(selectedEquipment.instanceId);
        // comparison：比较两项后得到的排序依据。
        var comparison = new StringBuilder();
        if (equippedByCurrent)
        {
            comparison.Append("当前状态：已装备在该式神的 ").Append(selectedSlot).Append(" 号位。\n可选择卸下，或进入强化页面。");
            actionPrimaryLabel.text = "卸下";
        }
        else
        {
            if (currentSlotEquipment == null)
            {
                comparison.Append("当前 ").Append(selectedSlot).Append(" 号位：空\n安装后：")
                          .Append(GetEquipmentName(selectedEquipment, template)).Append("  +").Append(selectedEquipment.level);
                actionPrimaryLabel.text = ownerName == "未装备" ? "安装" : "转移安装";
            }
            else
            {
                // currentTemplate：当前装备使用的基础模板。
                EquipmentData currentTemplate = EquipmentDataRepository.GetById(currentSlotEquipment.equipmentDataId);
                comparison.Append("当前：").Append(GetEquipmentName(currentSlotEquipment, currentTemplate)).Append("  +").Append(currentSlotEquipment.level)
                          .Append("\n替换为：").Append(GetEquipmentName(selectedEquipment, template)).Append("  +").Append(selectedEquipment.level);
                actionPrimaryLabel.text = "替换安装";
            }

            if (ownerName != "未装备")
                comparison.Append("\n该灵印当前由 ").Append(ownerName).Append(" 装备，确认后会自动转移。");
        }

        actionComparisonText.text = comparison.ToString();
        actionPrimaryButton.interactable = true;
        // maxLevel：允许的最高等级。
        bool maxLevel = EquipmentUpgradeRules.IsMaxLevel(selectedEquipment.level);
        actionUpgradeButton.interactable = !maxLevel;
        actionUpgradeLabel.text = maxLevel ? "已满级" : "强化";
    }

    // 主要调用：EquipmentDataRepository.GetById()、EquipmentUpgradeRules.ClampLevel()。
    void RefreshUpgradePage()
    {
        if (selectedEquipment == null)
        {
            upgradePage.gameObject.SetActive(false);
            return;
        }

        // template：创建新对象时复制的模板。
        EquipmentData template = EquipmentDataRepository.GetById(selectedEquipment.equipmentDataId);
        // level：当前等级，用于计算成长属性。
        int level = EquipmentUpgradeRules.ClampLevel(selectedEquipment.level);
        // max：本次计算允许的上限。
        bool max = EquipmentUpgradeRules.IsMaxLevel(level);
        // nextLevel：预览强化后的等级。
        int nextLevel = max ? level : level + 1;
        upgradeIcon.sprite = template == null ? null : template.icon;
        upgradeTitleText.text = GetEquipmentName(selectedEquipment, template) + " · " + selectedEquipment.slotIndex + "号位";
        upgradeLevelText.text = "+" + level;
        upgradeCurrentText.text = BuildDetailedStats(selectedEquipment, level);
        upgradeNextLabelText.text = "下一级预览";
        upgradeNextText.text = max ? "所有属性已达到当前上限" : BuildDetailedStats(selectedEquipment, nextLevel);
        upgradeProgressText.text = "强化进度  +" + level + " / +" + EquipmentUpgradeRules.MaxLevel;
        upgradeActionButton.interactable = !max;
        upgradeActionLabel.text = max ? "已满级" : "强化 +1（免费）";
    }

    // 主要调用：EquipmentStatCalculator.GetLocalizedStat()、EquipmentUpgradeRules.GetMainStatValue()。
    string BuildDetailedStats(OwnedEquipmentData equipment, int level)
    {
        // builder：逐段拼接界面文字的缓冲区。
        var builder = new StringBuilder();
        // mainName：装备主属性的显示名称。
        string mainName = EquipmentStatCalculator.GetLocalizedStat(equipment.mainStat);
        builder.Append("主属性  ").Append(mainName).Append(" +").Append(EquipmentUpgradeRules.GetMainStatValue(equipment.mainStat, level));
        if (equipment.subStats != null)
        {
            // i：遍历 equipment.subStats 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < equipment.subStats.Count; i++)
            {
                // stat：当前计算的属性类型。
                string stat = equipment.subStats[i];
                builder.Append("\n副属性  ").Append(EquipmentStatCalculator.GetLocalizedStat(stat)).Append(" +").Append(EquipmentUpgradeRules.GetSubStatValue(stat, level));
            }
        }
        return builder.ToString();
    }

    // 主要调用：EquipmentStatCalculator.GetLocalizedStat()、EquipmentUpgradeRules.GetMainStatValue()。
    string BuildShortStat(OwnedEquipmentData equipment)
    {
        return EquipmentStatCalculator.GetLocalizedStat(equipment.mainStat) + " +" + EquipmentUpgradeRules.GetMainStatValue(equipment.mainStat, equipment.level);
    }

    // 主要调用：EquipmentDataRepository.GetById()。
    string BuildSetSummary(List<OwnedEquipmentData> equipped)
    {
        // counts：技能配置中的数量参数。
        var counts = new Dictionary<string, int>();
        // i：遍历 equipped 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < equipped.Count; i++)
        {
            // id：用于查找当前对象的标识。
            string id = equipped[i].equipmentDataId;
            if (string.IsNullOrEmpty(id)) continue;
            // count：当前满足条件或需要处理的数量。
            counts.TryGetValue(id, out int count);
            counts[id] = count + 1;
        }

        // builder：逐段拼接界面文字的缓冲区。
        var builder = new StringBuilder("套装效果（2件/4件）");
        if (counts.Count == 0) return builder.Append("\n暂无激活套装").ToString();
        // pair：当前字典条目，Key 为查找键，Value 为对应对象。
        foreach (KeyValuePair<string, int> pair in counts)
        {
            // data：当前处理的配置或数据对象。
            EquipmentData data = EquipmentDataRepository.GetById(pair.Key);
            // name：用于标识或显示对象的名称。
            string name = data == null || string.IsNullOrEmpty(data.setName) ? pair.Key : data.setName;
            builder.Append("\n").Append(name).Append("  ").Append(pair.Value).Append("件");
            if (pair.Value >= 4) builder.Append("  ·  2件/4件已激活");
            else if (pair.Value >= 2) builder.Append("  ·  2件已激活");
            else builder.Append("  ·  未激活");
        }
        return builder.ToString();
    }

    // 主要调用：PlayerSaveManager.GetEquippedItems()。
    OwnedEquipmentData FindEquippedInSlot(int slot)
    {
        if (selectedShiki == null) return null;
        // equipped：已穿戴的物品或其绑定情况。
        List<OwnedEquipmentData> equipped = PlayerSaveManager.GetEquippedItems(saveData, selectedShiki.instanceId);
        // i：遍历 equipped 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < equipped.Count; i++)
            if (equipped[i].slotIndex == slot) return equipped[i];
        return null;
    }

    bool IsEquippedBySelectedShiki(string equipmentId)
    {
        return selectedShiki != null && selectedShiki.equippedItemInstanceIds != null && selectedShiki.equippedItemInstanceIds.Contains(equipmentId);
    }

    bool IsEquippedByAnyShiki(string equipmentId)
    {
        if (saveData == null || saveData.ownedShikis == null) return false;
        // i：遍历 saveData.ownedShikis 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            // shiki：正在读取或显示的角色。
            OwnedShikiData shiki = saveData.ownedShikis[i];
            if (shiki != null && shiki.equippedItemInstanceIds != null && shiki.equippedItemInstanceIds.Contains(equipmentId)) return true;
        }
        return false;
    }

    // 主要调用：ShikiDataRepository.GetById()。
    string GetEquipmentOwnerName(string equipmentId)
    {
        if (saveData == null || saveData.ownedShikis == null) return "未装备";
        // i：遍历 saveData.ownedShikis 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            // shiki：正在读取或显示的角色。
            OwnedShikiData shiki = saveData.ownedShikis[i];
            if (shiki == null || shiki.equippedItemInstanceIds == null || !shiki.equippedItemInstanceIds.Contains(equipmentId)) continue;
            // data：当前处理的配置或数据对象。
            shikigamiDatas data = ShikiDataRepository.GetById(shiki.shikigamiId);
            return data == null || string.IsNullOrEmpty(data.shikigamiName) ? shiki.shikigamiId : data.shikigamiName;
        }
        return "未装备";
    }

    static string GetEquipmentName(OwnedEquipmentData equipment, EquipmentData template)
    {
        if (template != null && !string.IsNullOrEmpty(template.displayName)) return template.displayName;
        return equipment == null || string.IsNullOrEmpty(equipment.equipmentDataId) ? "灵印" : equipment.equipmentDataId;
    }

    void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }

    // 主要调用：SceneManager.LoadScene()。
    void ReturnToPreviousScene()
    {
        curvalue.nextSceneName = string.IsNullOrEmpty(request.ReturnSceneName) ? "main_scenes" : request.ReturnSceneName;
        SceneManager.LoadScene("qiehuan_scenes");
    }

    Canvas CreateCanvas()
    {
        // canvasObject：承载画布组件的节点。
        GameObject canvasObject = new GameObject("LingyinRuntimeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        // canvas：承载当前界面控件的画布。
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        // scaler：按屏幕分辨率缩放界面的组件。
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1680f, 945f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    void EnsureCamera()
    {
        if (Camera.main != null) return;
        // cameraObject：挂载界面相机的节点。
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        cameraObject.GetComponent<Camera>().backgroundColor = Color.black;
    }

    void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    RectTransform CreateRect(string name, Transform parent)
    {
        // rect：用于定位和调整尺寸的矩形区域。
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    RectTransform CreatePanel(string name, Transform parent, Color color)
    {
        // image：当前操作的图片组件。
        Image image = CreateImage(name, parent, color);
        return image.rectTransform;
    }

    Image CreateImage(string name, Transform parent, Color color)
    {
        // obj：正在处理的场景对象。
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        // image：当前操作的图片组件。
        Image image = obj.GetComponent<Image>();
        image.color = color;
        return image;
    }

    Text CreateText(string name, Transform parent, string value, int size, FontStyle style, TextAnchor alignment, Color color)
    {
        // obj：正在处理的场景对象。
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        obj.transform.SetParent(parent, false);
        // text：要显示的文字或对应文本组件。
        Text text = obj.GetComponent<Text>();
        text.font = uiFont;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    // 主要调用：YysUiThemeSettings.cs 中的 YysUiTheme.ApplyButton()。
    Button CreateButton(string name, Transform parent, string label, Color color, int fontSize = 18)
    {
        // obj：正在处理的场景对象。
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        // image：当前操作的图片组件。
        Image image = obj.GetComponent<Image>();
        image.color = color;
        // button：本轮创建或绑定的按钮。
        Button button = obj.GetComponent<Button>();
        YysUiTheme.ApplyButton(button, color);
        if (!string.IsNullOrEmpty(label))
        {
            // text：要显示的文字或对应文本组件。
            Text text = CreateText("Label", obj.transform, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            Stretch(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(5f, 3f), new Vector2(-5f, -3f));
        }
        return button;
    }

    RectTransform CreateHorizontalScrollContent(string name, RectTransform parent)
    {
        // viewport：滚动区域中实际可见的窗口。
        RectTransform viewport = CreateRect(name + "Viewport", parent);
        Stretch(viewport, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));
        viewport.gameObject.AddComponent<RectMask2D>();
        // content：放置滚动条目的内容节点。
        RectTransform content = CreateRect(name + "Content", viewport);
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.sizeDelta = Vector2.zero;
        // layout：控制子节点排列的布局组件。
        HorizontalLayoutGroup layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        // fitter：让容器尺寸跟随内容变化的组件。
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        // scroll：滚动视图的当前位置。
        ScrollRect scroll = parent.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = true;
        scroll.vertical = false;
        return content;
    }

    RectTransform CreateGridScrollContent(string name, RectTransform parent, Vector2 offsetMin, Vector2 offsetMax)
    {
        // viewport：滚动区域中实际可见的窗口。
        RectTransform viewport = CreateRect(name + "Viewport", parent);
        Stretch(viewport, Vector2.zero, Vector2.one, offsetMin, offsetMax);
        viewport.gameObject.AddComponent<RectMask2D>();
        // content：放置滚动条目的内容节点。
        RectTransform content = CreateRect(name + "Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        // grid：控制条目按行列排列的组件。
        GridLayoutGroup grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(226f, 88f);
        grid.spacing = new Vector2(10f, 10f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.UpperLeft;
        // fitter：让容器尺寸跟随内容变化的组件。
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        // scroll：滚动视图的当前位置。
        ScrollRect scroll = parent.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        return content;
    }

    static void ClearChildren(Transform parent)
    {
        // i：从后往前遍历时使用的下标。
        for (int i = parent.childCount - 1; i >= 0; i--) Destroy(parent.GetChild(i).gameObject);
    }

    static void SetButtonColor(Button button, Color color)
    {
        if (button == null) return;
        // image：当前操作的图片组件。
        Image image = button.GetComponent<Image>();
        if (image != null) image.color = color;
    }

    static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
