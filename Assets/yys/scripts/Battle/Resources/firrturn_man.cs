// 连接鬼火模型和界面，显示资源变化与回合恢复进度。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Yys.Battle.Core;

public class firrturn_man : MonoBehaviour
{
    const int DefaultStartFire = 4;
    const int DefaultMaxFire = 8;
    const int DefaultTurnFireMax = 5;
    const int DefaultTurnFireReward = 3;

    static firrturn_man instance;
    BattleFireModel model;
    Sprite lastAnimationFrame;

    public int maxFire = DefaultMaxFire;
    public int startFire = DefaultStartFire;
    public int turnFireMax = DefaultTurnFireMax;
    public int turnFireReward = DefaultTurnFireReward;

    public int turns;
    public int flag;
    public int curturn;
    public int currentFire;

    public Image[] fireIcons;
    public Image[] turnFireIcons;
    public everyfire[] btns;
    public Vector2 fireIconPosition = new Vector2(-240f, -402f);
    public Vector2 fireIconOffsetFromTurnFire = new Vector2(0f, 105f);
    public float fireIconSpacing = 48f;
    public Vector2 fireCountTextOffset = new Vector2(62f, -8f);
    public Vector2 turnFireBarPosition = new Vector2(20f, -502f);
    public bool showFireCountText = false;
    public bool animateLitFire = true;
    public float fireAnimationFps = 5f;

    readonly List<Image> runtimeFireIcons = new List<Image>();
    readonly List<Image> runtimeTurnFireIcons = new List<Image>();
    readonly List<Sprite> fireAnimationFrames = new List<Sprite>();
    Text fireCountText;
    readonly Color litColor = Color.white;
    readonly Color fireDimColor = new Color(1f, 1f, 1f, 0.22f);
    readonly Color turnLitColor = Color.white;
    readonly Color turnDimColor = new Color(0.2f, 0.45f, 0.58f, 0.35f);

    public static int CurrentFire
    {
        get { return instance?.model == null ? 0 : instance.model.CurrentFire; }
    }

    public static int MaxFire
    {
        get { return instance?.model == null ? DefaultMaxFire : instance.model.MaxFire; }
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            enabled = false;
            return;
        }

        instance = this;
        CreateModel();
        BindModelToContext();
        BuildUiReferences();
        RefreshUi();
    }

    void Start()
    {
        BindModelToContext();
        BuildUiReferences();
        RefreshUi();
    }

    void OnDestroy()
    {
        if (model != null)
        {
            model.Changed -= OnModelChanged;
        }

        if (instance == this)
        {
            instance = null;
        }
    }

    void Update()
    {
        curturn = whole_speed.curturn;
        RefreshAnimatedFireFrame();
    }

    // 主要调用：BattleFireModel.CanSpend()。
    public static bool CanSpend(int cost)
    {
        return cost <= 0 || (instance?.model != null && instance.model.CanSpend(cost));
    }

    // 主要调用：BattleFireModel.TrySpend()。
    public static bool Spend(int cost)
    {
        return cost <= 0 || (instance?.model != null && instance.model.TrySpend(cost));
    }

    // 主要调用：BattleRuntimeContext.NotifyActionCompleted()。
    public static void NotifyActionCompleted(Shikimanager actor)
    {
        if (actor == null || !actor.friend)
        {
            return;
        }

        if (BattleRuntimeContext.Current != null)
        {
            BattleRuntimeContext.Current.NotifyActionCompleted(actor);
            return;
        }

        instance?.AdvanceTurnFireFallback(actor);
    }

    void CreateModel()
    {
        maxFire = Mathf.Max(1, maxFire <= 0 ? DefaultMaxFire : maxFire);
        startFire = Mathf.Clamp(startFire <= 0 ? DefaultStartFire : startFire, 0, maxFire);
        turnFireMax = Mathf.Max(1, turnFireMax <= 0 ? DefaultTurnFireMax : turnFireMax);
        turnFireReward = Mathf.Max(0, turnFireReward <= 0 ? DefaultTurnFireReward : turnFireReward);
        model = new BattleFireModel(startFire, maxFire, turnFireMax, turnFireReward);
        model.Changed += OnModelChanged;
        flag = 0;
        OnModelChanged();
    }

    // 把界面持有的鬼火模型绑定到本局，使显示和付费读取同一份数据。
    // 涉及的调用：BattleRuntimeContext.SetFireModel()。
    void BindModelToContext()
    {
        BattleRuntimeContext.Current?.SetFireModel(model);
    }

    void OnModelChanged()
    {
        if (model == null)
        {
            return;
        }

        currentFire = model.CurrentFire;
        turns = model.TurnProgress;
        RefreshUi();
    }

    // 主要调用：BattleFireModel.CompleteAllyTurn()。
    void AdvanceTurnFireFallback(Shikimanager actor)
    {
        if (model == null)
        {
            return;
        }

        flag = 1;
        int recovered = model.CompleteAllyTurn();
        if (recovered > 0)
        {
            BattleLogUI.Log("鬼火恢复 +" + recovered + "，当前 " + model.CurrentFire + "/" + model.MaxFire);
            BattleEventLog.Record(BattleEventType.FireRecovered, actor: actor, value: recovered,
                details: model.CurrentFire + "/" + model.MaxFire);
        }
    }

    void BuildUiReferences()
    {
        runtimeFireIcons.Clear();
        runtimeTurnFireIcons.Clear();

        if (fireIcons != null && fireIcons.Length > 0)
        {
            runtimeFireIcons.AddRange(fireIcons);
        }
        else
        {
            AddSceneImagesByName(runtimeFireIcons, "fireact");
        }

        if (turnFireIcons != null && turnFireIcons.Length > 0)
        {
            runtimeTurnFireIcons.AddRange(turnFireIcons);
        }
        else
        {
            AddSceneImagesByName(runtimeTurnFireIcons, "turn_fire");
        }

        SortNamedImages(runtimeFireIcons);
        SortNamedImages(runtimeTurnFireIcons);
        CacheFireAnimationFrames();
        LayoutFireIconsAboveTurnBar();
    }

    void AddSceneImagesByName(List<Image> result, string prefix)
    {
        RectTransform[] rectTransforms = FindObjectsOfType<RectTransform>(true);
        for (int i = 0; i < rectTransforms.Length; i++)
        {
            RectTransform rectTransform = rectTransforms[i];
            if (rectTransform == null || !rectTransform.name.StartsWith(prefix))
            {
                continue;
            }

            Image image = rectTransform.GetComponent<Image>();
            if (image != null && !result.Contains(image))
            {
                result.Add(image);
            }
        }
    }

    void SortNamedImages(List<Image> images)
    {
        images.RemoveAll(image => image == null);
        images.Sort((left, right) => GetNameIndex(left.name).CompareTo(GetNameIndex(right.name)));
    }

    void CacheFireAnimationFrames()
    {
        if (fireAnimationFrames.Count > 0)
        {
            return;
        }

        for (int i = 0; i < runtimeFireIcons.Count; i++)
        {
            Image image = runtimeFireIcons[i];
            if (image != null && image.sprite != null && !fireAnimationFrames.Contains(image.sprite))
            {
                fireAnimationFrames.Add(image.sprite);
            }
        }
    }

    int GetNameIndex(string objectName)
    {
        if (string.IsNullOrEmpty(objectName))
        {
            return 0;
        }

        int open = objectName.LastIndexOf('(');
        int close = objectName.LastIndexOf(')');
        if (open >= 0 && close > open && int.TryParse(objectName.Substring(open + 1, close - open - 1), out int indexedName))
        {
            return indexedName;
        }

        int digitStart = objectName.Length;
        while (digitStart > 0 && char.IsDigit(objectName[digitStart - 1]))
        {
            digitStart--;
        }

        if (digitStart < objectName.Length && int.TryParse(objectName.Substring(digitStart), out int trailingNumber))
        {
            return trailingNumber;
        }

        return 0;
    }

    void LayoutFireIconsAboveTurnBar()
    {
        if (runtimeFireIcons.Count == 0)
        {
            return;
        }

        Transform targetParent = GetTurnFireParent();
        EnsureFireIconCount(targetParent);
        for (int i = 0; i < runtimeFireIcons.Count; i++)
        {
            Image image = runtimeFireIcons[i];
            if (image == null)
            {
                continue;
            }

            RectTransform rectTransform = image.rectTransform;
            if (targetParent != null && rectTransform.parent != targetParent)
            {
                rectTransform.SetParent(targetParent, false);
            }

            rectTransform.anchoredPosition = GetFireIconPosition(i);
            rectTransform.sizeDelta = new Vector2(70f, 100f);
            rectTransform.SetAsLastSibling();
        }

        if (showFireCountText)
        {
            EnsureFireCountText(targetParent, GetFireIconPosition(Mathf.Min(currentFire, runtimeFireIcons.Count) - 1));
        }
    }

    void EnsureFireIconCount(Transform parent)
    {
        if (runtimeFireIcons.Count == 0 || parent == null)
        {
            return;
        }

        Image template = runtimeFireIcons[0];
        for (int i = runtimeFireIcons.Count; i < maxFire; i++)
        {
            Image clone = Instantiate(template, parent);
            clone.name = "fireact" + i;
            clone.sprite = template.sprite;
            runtimeFireIcons.Add(clone);
        }
    }

    Transform GetTurnFireParent()
    {
        if (runtimeTurnFireIcons.Count > 0 && runtimeTurnFireIcons[0] != null)
        {
            return runtimeTurnFireIcons[0].rectTransform.parent;
        }

        return null;
    }

    Vector2 GetFireIconPosition(int index)
    {
        if (runtimeTurnFireIcons.Count > 0)
        {
            return GetTurnFireCenter() + fireIconOffsetFromTurnFire + GetCenteredFireOffset(index);
        }

        return fireIconPosition + GetCenteredFireOffset(index);
    }

    Vector2 GetTurnFireCenter()
    {
        Vector2 total = Vector2.zero;
        int count = 0;
        for (int i = 0; i < runtimeTurnFireIcons.Count; i++)
        {
            if (runtimeTurnFireIcons[i] == null)
            {
                continue;
            }

            total += runtimeTurnFireIcons[i].rectTransform.anchoredPosition;
            count++;
        }

        return count > 0 ? total / count : turnFireBarPosition;
    }

    Vector2 GetCenteredFireOffset(int index)
    {
        int fireCount = Mathf.Max(1, maxFire);
        float startX = -((fireCount - 1) * fireIconSpacing) * 0.5f;
        return new Vector2(startX + index * fireIconSpacing, 0f);
    }

    void EnsureFireCountText(Transform parent, Vector2 firePosition)
    {
        if (fireCountText != null || parent == null)
        {
            if (fireCountText != null)
            {
                fireCountText.rectTransform.anchoredPosition = firePosition + fireCountTextOffset;
            }
            return;
        }

        GameObject textObject = new GameObject("fire_count_text", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);

        RectTransform rectTransform = textObject.GetComponent<RectTransform>();
        rectTransform.anchoredPosition = firePosition + fireCountTextOffset;
        rectTransform.sizeDelta = new Vector2(90f, 36f);

        fireCountText = textObject.GetComponent<Text>();
        fireCountText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        fireCountText.fontSize = 24;
        fireCountText.fontStyle = FontStyle.Bold;
        fireCountText.alignment = TextAnchor.MiddleLeft;
        fireCountText.color = Color.white;
        fireCountText.raycastTarget = false;
    }

    void LayoutIcons(List<Image> images, Vector2 center, float spacing, Vector2 size)
    {
        if (images.Count == 0)
        {
            return;
        }

        float startX = -((images.Count - 1) * spacing) * 0.5f;
        for (int i = 0; i < images.Count; i++)
        {
            RectTransform rectTransform = images[i] == null ? null : images[i].rectTransform;
            if (rectTransform == null)
            {
                continue;
            }

            rectTransform.anchoredPosition = center + new Vector2(startX + i * spacing, 0f);
            rectTransform.sizeDelta = size;
        }
    }

    void RefreshUi()
    {
        Sprite litFireFrame = GetCurrentFireAnimationFrame();
        lastAnimationFrame = litFireFrame;
        Sprite dimFireFrame = fireAnimationFrames.Count > 0 ? fireAnimationFrames[0] : null;

        for (int i = 0; i < runtimeFireIcons.Count; i++)
        {
            Image image = runtimeFireIcons[i];
            if (image == null)
            {
                continue;
            }

            image.enabled = true;
            bool isLit = i < currentFire;
            if (isLit && litFireFrame != null)
            {
                image.sprite = litFireFrame;
            }
            else if (!isLit && dimFireFrame != null)
            {
                image.sprite = dimFireFrame;
            }

            image.color = isLit ? litColor : fireDimColor;
        }

        if (fireCountText != null)
        {
            fireCountText.enabled = showFireCountText;
            fireCountText.text = currentFire + "/" + maxFire;
        }

        for (int i = 0; i < runtimeTurnFireIcons.Count; i++)
        {
            Image image = runtimeTurnFireIcons[i];
            if (image == null)
            {
                continue;
            }

            image.enabled = true;
            image.color = i < turns ? turnLitColor : turnDimColor;
        }

        if (btns == null)
        {
            return;
        }

        for (int i = 0; i < btns.Length; i++)
        {
            if (btns[i] != null)
            {
                btns[i].able = i < currentFire;
            }
        }
    }

    void RefreshAnimatedFireFrame()
    {
        if (!animateLitFire || currentFire <= 0)
        {
            return;
        }

        Sprite frame = GetCurrentFireAnimationFrame();
        if (frame == null || frame == lastAnimationFrame)
        {
            return;
        }

        lastAnimationFrame = frame;
        int litCount = Mathf.Min(currentFire, runtimeFireIcons.Count);
        for (int i = 0; i < litCount; i++)
        {
            if (runtimeFireIcons[i] != null)
            {
                runtimeFireIcons[i].sprite = frame;
            }
        }
    }

    Sprite GetCurrentFireAnimationFrame()
    {
        if (!animateLitFire || fireAnimationFrames.Count == 0)
        {
            return fireAnimationFrames.Count > 0 ? fireAnimationFrames[0] : null;
        }

        if (fireAnimationFrames.Count == 1)
        {
            return fireAnimationFrames[0];
        }

        float fps = Mathf.Max(0.1f, fireAnimationFps);
        int pingPongLength = fireAnimationFrames.Count * 2 - 2;
        int pingPongIndex = Mathf.FloorToInt(Time.time * fps) % pingPongLength;
        int frameIndex = pingPongIndex < fireAnimationFrames.Count
            ? pingPongIndex
            : pingPongLength - pingPongIndex;
        return fireAnimationFrames[frameIndex];
    }
}
