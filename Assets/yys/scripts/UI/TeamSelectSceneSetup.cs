using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TeamSelectSceneSetup : MonoBehaviour
{
    const int MaxTeamSize = 3;
    const int HpPerLevel = 10;
    const int SpeedPerTenLevels = 1;

    readonly List<string> selectedInstanceIds = new List<string>();
    readonly List<OwnedShikiData> ownedShikis = new List<OwnedShikiData>();
    readonly Dictionary<string, Button> shikiButtons = new Dictionary<string, Button>();

    Text selectedCountText;
    Text statusText;
    Button startButton;
    Font uiFont;
    PlayerSaveData saveData;

    void Awake()
    {
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null)
        {
            Debug.LogWarning("TeamSelectSceneSetup: built-in UI font was not found.");
        }
        EnsureEventSystem();
        saveData = PlayerSaveManager.Load();
        BuildOwnedShikiList();
        BuildUi();
        LoadDefaultSelection();
        RefreshUi();
    }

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

        Image background = CreateImage("Background", root, new Color(0.08f, 0.09f, 0.11f, 1f));
        Stretch(background.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Text title = CreateText("Title", root, "选择出战式神", 38, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -42f), new Vector2(520f, 58f));

        string stageName = BattleStageContext.SelectedStage == null ? "未选择关卡" : BattleStageContext.SelectedStage.stageName;
        if (string.IsNullOrEmpty(stageName) && BattleStageContext.SelectedStage != null)
        {
            stageName = BattleStageContext.SelectedStage.stageId;
        }

        Text stageText = CreateText("StageText", root, "关卡：" + stageName, 24, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.82f, 0.86f, 0.9f, 1f));
        SetRect(stageText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, -96f), new Vector2(620f, 42f));

        selectedCountText = CreateText("SelectedCount", root, "0/3", 28, FontStyle.Bold, TextAnchor.MiddleRight, Color.white);
        SetRect(selectedCountText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -50f), new Vector2(240f, 50f));

        statusText = CreateText("StatusText", root, "", 22, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.45f, 1f));
        SetRect(statusText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(-96f, 42f));

        RectTransform listContent = CreatePanel("ListContent", root, new Color(0.13f, 0.15f, 0.18f, 0.96f));
        Stretch(listContent, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(48f, 168f), new Vector2(-48f, -148f));

        GridLayoutGroup layout = listContent.gameObject.AddComponent<GridLayoutGroup>();
        layout.padding = new RectOffset(22, 22, 22, 22);
        layout.spacing = new Vector2(16f, 12f);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 2;
        layout.cellSize = new Vector2(740f, 94f);
        shikiButtons.Clear();
        if (ownedShikis.Count == 0)
        {
            Text emptyText = CreateText("EmptyText", listContent, "当前没有可出战角色", 28, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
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

        Button backButton = CreateButton("BackButton", root, "返回地图", new Color(0.28f, 0.31f, 0.36f, 1f));
        SetRect(backButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(50f, 46f), new Vector2(190f, 56f));
        backButton.onClick.AddListener(ReturnToMap);

        startButton = CreateButton("StartButton", root, "开始战斗", new Color(0.76f, 0.28f, 0.18f, 1f));
        SetRect(startButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-50f, 46f), new Vector2(220f, 62f));
        startButton.onClick.AddListener(StartBattle);
    }

    void CreateShikiButton(RectTransform parent, OwnedShikiData ownedShiki)
    {
        shikigamiDatas shikiData = ShikiDataRepository.GetById(ownedShiki.shikigamiId);
        Button button = CreateButton("Shiki_" + ownedShiki.instanceId, parent, "", new Color(0.2f, 0.23f, 0.27f, 1f));
        LayoutElement layoutElement = button.gameObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = 94f;
        layoutElement.minHeight = 94f;
        layoutElement.flexibleWidth = 1f;

        RectTransform rect = button.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(740f, 94f);
        Image icon = CreateImage("Icon", rect, new Color(0.08f, 0.09f, 0.1f, 1f));
        SetRect(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(72f, 72f));
        icon.sprite = shikiData.icon;
        icon.color = Color.white;
        icon.preserveAspect = true;

        string displayName = string.IsNullOrEmpty(shikiData.shikigamiName) ? shikiData.shikigamiId : shikiData.shikigamiName;
        int level = Mathf.Max(1, ownedShiki.level);
        int hp = shikiData.maxHP + (level - 1) * HpPerLevel + GetEquipmentStat(ownedShiki, "hp");
        int speed = shikiData.stspeed + ((level - 1) / 10) * SpeedPerTenLevels + GetEquipmentStat(ownedShiki, "speed");
        Text label = CreateText("Label", rect, displayName + "  Lv." + level + "\nHP " + hp + "   Speed " + Mathf.Max(1, speed), 22, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
        Stretch(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(148f, 12f), new Vector2(-170f, -12f));

        Text selectedMark = CreateText("SelectedMark", rect, "", 28, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        SetRect(selectedMark.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-78f, 0f), new Vector2(98f, 44f));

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
            if (!string.IsNullOrEmpty(instanceId) && shikiButtons.ContainsKey(instanceId) && !selectedInstanceIds.Contains(instanceId))
            {
                selectedInstanceIds.Add(instanceId);
            }
        }
    }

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
            SetStatus("最多选择 3 个角色");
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
        }

        foreach (KeyValuePair<string, Button> pair in shikiButtons)
        {
            bool selected = selectedInstanceIds.Contains(pair.Key);
            Image image = pair.Value.GetComponent<Image>();
            if (image != null)
            {
                image.color = selected ? new Color(0.42f, 0.32f, 0.16f, 1f) : new Color(0.2f, 0.23f, 0.27f, 1f);
            }

            Transform mark = pair.Value.transform.Find("SelectedMark");
            Text markText = mark == null ? null : mark.GetComponent<Text>();
            if (markText != null)
            {
                markText.text = selected ? "已选" : "";
            }
        }

        if (selectedInstanceIds.Count == 0)
        {
            SetStatus(ownedShikis.Count == 0 ? "没有可出战角色" : "请选择至少 1 个角色");
        }
        else
        {
            SetStatus("确认后会保存为默认队伍");
        }
    }

    void StartBattle()
    {
        if (selectedInstanceIds.Count == 0)
        {
            SetStatus("请选择至少 1 个角色");
            return;
        }

        PlayerSaveManager.SetTeam(new List<string>(selectedInstanceIds));
        curvalue.nextSceneName = "basic_scenes";
        SceneManager.LoadScene("qiehuan_scenes");
    }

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

    int GetEquipmentStat(OwnedShikiData ownedShiki, string statName)
    {
        if (saveData == null || ownedShiki == null || ownedShiki.equippedItemInstanceIds == null || string.IsNullOrEmpty(statName))
        {
            return 0;
        }

        int total = 0;
        for (int i = 0; i < ownedShiki.equippedItemInstanceIds.Count; i++)
        {
            OwnedEquipmentData equipment = PlayerSaveManager.FindEquipment(saveData, ownedShiki.equippedItemInstanceIds[i]);
            if (equipment == null)
            {
                continue;
            }

            total += GetStatValue(equipment.mainStat, statName, equipment.level);
            if (equipment.subStats == null)
            {
                continue;
            }

            for (int statIndex = 0; statIndex < equipment.subStats.Count; statIndex++)
            {
                total += GetStatValue(equipment.subStats[statIndex], statName, Mathf.Max(1, equipment.level / 2));
            }
        }

        return total;
    }

    int GetStatValue(string stat, string wantedStat, int level)
    {
        if (string.IsNullOrEmpty(stat) || stat.ToLowerInvariant() != wantedStat)
        {
            return 0;
        }

        if (wantedStat == "hp")
        {
            return Mathf.Max(1, level) * 20;
        }

        if (wantedStat == "speed")
        {
            return Mathf.Max(1, level);
        }

        return 0;
    }

    Canvas CreateCanvas()
    {
        GameObject canvasObject = new GameObject("TeamSelectCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    RectTransform CreatePanel(string name, RectTransform parent, Color color)
    {
        Image image = CreateImage(name, parent, color);
        return image.rectTransform;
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

    Text CreateText(string name, RectTransform parent, string text, int fontSize, FontStyle fontStyle, TextAnchor alignment, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);

        Text label = gameObject.GetComponent<Text>();
        label.font = uiFont;
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.alignment = alignment;
        label.color = color;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        return label;
    }

    Button CreateButton(string name, RectTransform parent, string text, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);

        Image image = gameObject.GetComponent<Image>();
        image.color = color;

        Button button = gameObject.GetComponent<Button>();
        button.transition = Selectable.Transition.None;

        if (!string.IsNullOrEmpty(text))
        {
            Text label = CreateText("Text", rectTransform, text, 24, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        return button;
    }

    void Stretch(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = offsetMin;
        rectTransform.offsetMax = offsetMax;
    }

    void SetRect(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;
    }
}
