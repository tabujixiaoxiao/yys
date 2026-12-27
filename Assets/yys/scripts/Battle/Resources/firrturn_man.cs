// 连接鬼火模型和界面，显示资源变化与回合恢复进度。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Yys.Battle.Core;

public class firrturn_man : MonoBehaviour
{
    // 默认开局鬼火。
    const int DefaultStartFire = 4;
    // 默认鬼火容量。
    const int DefaultMaxFire = 8;
    // 默认回火进度上限。
    const int DefaultTurnFireMax = 5;
    // 默认进度满时恢复的点数。
    const int DefaultTurnFireReward = 3;

    // 供静态入口定位当前组件的引用，使用前注意场景切换可能使对象失效。
    static firrturn_man instance;
    // 界面当前读取和监听的鬼火模型。
    BattleFireModel model;
    // 上次绘制的动画帧编号，避免重复换图。
    Sprite lastAnimationFrame;

    // 鬼火能累积的上限。
    public int maxFire = DefaultMaxFire;
    // 开局或重置时持有的鬼火点数。
    public int startFire = DefaultStartFire;
    // 回复鬼火需要累积的回合数。
    public int turnFireMax = DefaultTurnFireMax;
    // 每次进度满时计划补充的点数。
    public int turnFireReward = DefaultTurnFireReward;

    // 推进的回合数或进度。
    public int turns;
    // 旧版鬼火显示逻辑保留的整型标记。
    public int flag;
    // 当前显示或处理到的序号。
    public int curturn;
    // 当前可用的鬼火点数。
    public int currentFire;

    // 显示剩余鬼火的图标集合。
    public Image[] fireIcons;
    // 显示回火进度的图标集合。
    public Image[] turnFireIcons;
    // 按界面顺序保存的按钮集合。
    public everyfire[] btns;
    // 鬼火图标的起始位置。
    public Vector2 fireIconPosition = new Vector2(-240f, -402f);
    // 鬼火图标相对进度条的偏移。
    public Vector2 fireIconOffsetFromTurnFire = new Vector2(0f, 105f);
    // 相邻鬼火图标的距离。
    public float fireIconSpacing = 48f;
    // 数字相对鬼火图标的位置偏移。
    public Vector2 fireCountTextOffset = new Vector2(62f, -8f);
    // 回火进度条的界面位置。
    public Vector2 turnFireBarPosition = new Vector2(20f, -502f);
    // 是否额外显示剩余点数。
    public bool showFireCountText = false;
    // 点亮的鬼火是否播放动画。
    public bool animateLitFire = true;
    // 鬼火动画每秒切换的帧数。
    public float fireAnimationFps = 5f;

    // 运行时实际刷新的鬼火图标。
    readonly List<Image> runtimeFireIcons = new List<Image>();
    // 运行时实际刷新的进度图标。
    readonly List<Image> runtimeTurnFireIcons = new List<Image>();
    // 循环播放使用的鬼火图片序列。
    readonly List<Sprite> fireAnimationFrames = new List<Sprite>();
    // 显示当前鬼火数量的文本。
    Text fireCountText;
    // 可用鬼火的亮色。
    readonly Color litColor = Color.white;
    // 已消耗鬼火的暗色。
    readonly Color fireDimColor = new Color(1f, 1f, 1f, 0.22f);
    // 已累计进度的亮色。
    readonly Color turnLitColor = Color.white;
    // 尚未累计进度的底色。
    readonly Color turnDimColor = new Color(0.2f, 0.45f, 0.58f, 0.35f);

    // 当前可用的鬼火点数。
    public static int CurrentFire
    {
        get { return instance?.model == null ? 0 : instance.model.CurrentFire; }
    }

    // 鬼火能累积的上限。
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
        // recovered：受鬼火上限限制后实际增加的点数，可能小于配置的奖励。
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
        // rectTransforms：待定位的界面矩形集合。
        RectTransform[] rectTransforms = FindObjectsOfType<RectTransform>(true);
        // i：遍历 rectTransforms 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < rectTransforms.Length; i++)
        {
            // rectTransform：用于设置锚点、尺寸和坐标的组件。
            RectTransform rectTransform = rectTransforms[i];
            if (rectTransform == null || !rectTransform.name.StartsWith(prefix))
            {
                continue;
            }

            // image：当前操作的图片组件。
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

        // i：遍历 runtimeFireIcons 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < runtimeFireIcons.Count; i++)
        {
            // image：当前操作的图片组件。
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

        // open：名称中左括号的位置。
        int open = objectName.LastIndexOf('(');
        // close：名称中右括号的位置。
        int close = objectName.LastIndexOf(')');
        // indexedName：带序号的名称。
        if (open >= 0 && close > open && int.TryParse(objectName.Substring(open + 1, close - open - 1), out int indexedName))
        {
            return indexedName;
        }

        // digitStart：名称末尾数字开始的位置。
        int digitStart = objectName.Length;
        while (digitStart > 0 && char.IsDigit(objectName[digitStart - 1]))
        {
            digitStart--;
        }

        // trailingNumber：从名称末尾解析的序号。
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

        // targetParent：新节点要挂载到的父容器。
        Transform targetParent = GetTurnFireParent();
        EnsureFireIconCount(targetParent);
        // i：遍历 runtimeFireIcons 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < runtimeFireIcons.Count; i++)
        {
            // image：当前操作的图片组件。
            Image image = runtimeFireIcons[i];
            if (image == null)
            {
                continue;
            }

            // rectTransform：用于设置锚点、尺寸和坐标的组件。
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

        // template：创建新对象时复制的模板。
        Image template = runtimeFireIcons[0];
        // i：本轮遍历的下标。
        for (int i = runtimeFireIcons.Count; i < maxFire; i++)
        {
            // clone：从模板复制出来的新对象。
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
        // total：逐项累加得到的总量。
        Vector2 total = Vector2.zero;
        // count：当前满足条件或需要处理的数量。
        int count = 0;
        // i：遍历 runtimeTurnFireIcons 时的下标，从当前位置取出本轮要处理的元素。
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
        // fireCount：当前要显示的鬼火点数。
        int fireCount = Mathf.Max(1, maxFire);
        // startX：横向排列的起点。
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

        // textObject：挂载文字组件的节点。
        GameObject textObject = new GameObject("fire_count_text", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);

        // rectTransform：用于设置锚点、尺寸和坐标的组件。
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

        // startX：横向排列的起点。
        float startX = -((images.Count - 1) * spacing) * 0.5f;
        // i：遍历 images 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < images.Count; i++)
        {
            // rectTransform：用于设置锚点、尺寸和坐标的组件。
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
        // litFireFrame：鬼火点亮时的图像。
        Sprite litFireFrame = GetCurrentFireAnimationFrame();
        lastAnimationFrame = litFireFrame;
        // dimFireFrame：鬼火未点亮时的图像。
        Sprite dimFireFrame = fireAnimationFrames.Count > 0 ? fireAnimationFrames[0] : null;

        // i：遍历 runtimeFireIcons 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < runtimeFireIcons.Count; i++)
        {
            // image：当前操作的图片组件。
            Image image = runtimeFireIcons[i];
            if (image == null)
            {
                continue;
            }

            image.enabled = true;
            // isLit：该格鬼火现在是否应点亮。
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

        // i：遍历 runtimeTurnFireIcons 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < runtimeTurnFireIcons.Count; i++)
        {
            // image：当前操作的图片组件。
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

        // i：遍历 btns 时的下标，从当前位置取出本轮要处理的元素。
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

        // frame：本次更新用到的帧。
        Sprite frame = GetCurrentFireAnimationFrame();
        if (frame == null || frame == lastAnimationFrame)
        {
            return;
        }

        lastAnimationFrame = frame;
        // litCount：需要点亮的格子数量。
        int litCount = Mathf.Min(currentFire, runtimeFireIcons.Count);
        // i：本轮遍历的下标。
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

        // fps：每秒播放的动画帧数。
        float fps = Mathf.Max(0.1f, fireAnimationFps);
        // pingPongLength：动画往返一次经过的帧数。
        int pingPongLength = fireAnimationFrames.Count * 2 - 2;
        // pingPongIndex：当前在往返周期中的位置。
        // fps：每秒播放的动画帧数。
        int pingPongIndex = Mathf.FloorToInt(Time.time * fps) % pingPongLength;
        // frameIndex：最终用于取图的帧下标。
        int frameIndex = pingPongIndex < fireAnimationFrames.Count
            ? pingPongIndex
            : pingPongLength - pingPongIndex;
        return fireAnimationFrames[frameIndex];
    }
}
