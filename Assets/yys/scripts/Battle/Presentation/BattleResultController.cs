// 检查双方存活情况，显示结算界面并处理重开、返回与通关记录。
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BattleResultController : MonoBehaviour
{
    // 供静态入口定位当前组件的引用，使用前注意场景切换可能使对象失效。
    static BattleResultController instance;
    // 是否跳过结算界面展示，供自动验证使用。
    public static bool SuppressPresentation { get; set; }

    // 判断我方是否全灭时检查的单位。
    public Shikimanager[] allyUnits;
    // 判断敌方是否全灭时检查的单位。
    public Shikimanager[] enemyUnits;
    // 加载胜利图片的资源路径。
    public string victorySpritePath = "BattleResult/victory_result";
    // 加载失败结算图片的资源路径。
    public string defeatSpritePath = "BattleResult/defeat_result";

    // 承载结算页面的画布。
    Canvas resultCanvas;
    // 用于展示结算图片的组件。
    Image resultImage;
    // 胜利页的根节点。
    GameObject victoryRoot;
    // 失败页的根节点。
    GameObject defeatRoot;
    // 是否已找到双方的场景单位。
    bool resolvedUnits;
    // 这一局是否已写入过通关进度，防止重复保存。
    bool victoryProgressSaved;

    void Awake()
    {
        instance = this;
        ResolveUnits();
        if (!SuppressPresentation)
        {
            EnsureResultUI();
            HideResults();
        }
    }

    // 主要调用：GameDataProvider.cs 中的 GameDataService.ReleaseSprite()。
    void OnDestroy()
    {
        GameDataService.ReleaseSprite(victorySpritePath);
        GameDataService.ReleaseSprite(defeatSpritePath);
        if (instance == this)
        {
            instance = null;
        }
    }

    public static bool CheckBattleResult()
    {
        return CheckBattleResult(out _);
    }

    public static bool CheckBattleResult(out bool allyVictory)
    {
        // controller：接收本次操作的控制组件。
        BattleResultController controller = GetInstance();
        if (controller == null)
        {
            Debug.LogWarning("BattleResultController missing: cannot show battle result page.");
            allyVictory = false;
            return false;
        }

        return controller.CheckResultInternal(out allyVictory);
    }

    public static void ShowVictory()
    {
        // controller：接收本次操作的控制组件。
        BattleResultController controller = GetInstance();
        if (controller != null)
        {
            controller.ShowResult(true);
        }
    }

    public static void ShowDefeat()
    {
        // controller：接收本次操作的控制组件。
        BattleResultController controller = GetInstance();
        if (controller != null)
        {
            controller.ShowResult(false);
        }
    }

    static BattleResultController GetInstance()
    {
        if (instance != null)
        {
            return instance;
        }

        instance = FindObjectOfType<BattleResultController>();
        return instance;
    }

    // 根据双方是否还有存活单位决定是否显示结算页。
    bool CheckResultInternal(out bool allyVictory)
    {
        ResolveUnits();
        allyVictory = false;

        // 这里检查整队还有没有存活单位。先判断敌方全灭，再判断我方全灭，所以若两边同时全灭并走到这里，会先命中我方胜利分支。
        // ShowResult 负责显示结果，返回 true 通知状态机结束战斗。两边都有人存活时返回 false，继续取下一位行动者。
        // allyAlive：我方是否至少还有一名存活角色。
        bool allyAlive = HasAliveUnit(allyUnits);
        // enemyAlive：敌方是否至少还有一名存活角色。
        bool enemyAlive = HasAliveUnit(enemyUnits);

        if (!enemyAlive)
        {
            allyVictory = true;
            ShowResult(true);
            return true;
        }

        if (!allyAlive)
        {
            ShowResult(false);
            return true;
        }

        return false;
    }

    // 根据胜负切换界面，胜利时记录已完成的关卡。
    // 涉及的调用：PlayerSaveManager.MarkStageCompleted()。
    void ShowResult(bool victory)
    {
        // 沿着选关时保存的 SelectedStage 找回关卡 ID。只有胜利且有关卡数据才记录通关，标记用于防止同一控制器重复写入。
        // 结果页的 RestartBattle 重新加载当前战斗场景，从 whole_speed.Awake 重新开始。ReturnToMainViaTransition 则经由过渡页返回主界面。
        if (victory && !victoryProgressSaved && BattleStageContext.SelectedStage != null)
        {
            victoryProgressSaved = true;
            PlayerSaveManager.MarkStageCompleted(BattleStageContext.SelectedStage.stageId);
        }
        if (SuppressPresentation)
        {
            Debug.Log(victory ? "Ally victory" : "Enemy victory");
            return;
        }
        EnsureResultUI();
        if (resultCanvas != null)
        {
            resultCanvas.gameObject.SetActive(true);
        }

        if (victoryRoot != null)
        {
            victoryRoot.SetActive(victory);
        }

        if (defeatRoot != null)
        {
            defeatRoot.SetActive(!victory);
        }

        Debug.Log(victory ? "我方胜利" : "敌方胜利");
    }

    void HideResults()
    {
        if (resultCanvas != null)
        {
            resultCanvas.gameObject.SetActive(false);
        }
    }

    void ResolveUnits()
    {
        ApplyConfiguredSides();

        if (resolvedUnits && HasAnyUnit(allyUnits) && HasAnyUnit(enemyUnits))
        {
            return;
        }

        // allUnits：本次查找到的全部参战单位。
        Shikimanager[] allUnits = FindObjectsOfType<Shikimanager>(true);
        if (!HasAnyUnit(allyUnits))
        {
            allyUnits = FilterUnits(allUnits, BattleSide.Ally);
        }

        if (!HasAnyUnit(enemyUnits))
        {
            enemyUnits = FilterUnits(allUnits, BattleSide.Enemy);
        }

        if (!HasAnyUnit(allyUnits) || !HasAnyUnit(enemyUnits))
        {
            ResolveUnitsBySceneNames(allUnits);
        }

        resolvedUnits = true;
    }

    void ApplyConfiguredSides()
    {
        ApplySide(allyUnits, BattleSide.Ally);
        ApplySide(enemyUnits, BattleSide.Enemy);
    }

    void ApplySide(Shikimanager[] units, BattleSide side)
    {
        if (units == null)
        {
            return;
        }

        // i：遍历 units 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < units.Length; i++)
        {
            if (units[i] == null)
            {
                continue;
            }

            units[i].battleSide = side;
            units[i].friend = side == BattleSide.Ally;
        }
    }

    Shikimanager[] FilterUnits(Shikimanager[] allUnits, BattleSide side)
    {
        // count：当前满足条件或需要处理的数量。
        int count = 0;
        // i：遍历 allUnits 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < allUnits.Length; i++)
        {
            if (allUnits[i] != null && allUnits[i].battleSide == side)
            {
                count++;
            }
        }

        // result：当前方法要返回或进一步检查的结果。
        Shikimanager[] result = new Shikimanager[count];
        // index：当前项在集合中的位置。
        int index = 0;
        // i：遍历 allUnits 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < allUnits.Length; i++)
        {
            if (allUnits[i] != null && allUnits[i].battleSide == side)
            {
                result[index] = allUnits[i];
                index++;
            }
        }

        return result;
    }

    void ResolveUnitsBySceneNames(Shikimanager[] allUnits)
    {
        allyUnits = FindNamedUnits(allUnits, new string[] { "mycube0", "mycube1", "mycube2" }, BattleSide.Ally);
        enemyUnits = FindNamedUnits(allUnits, new string[] { "oppo0", "oppo1", "oppo2" }, BattleSide.Enemy);
    }

    Shikimanager[] FindNamedUnits(Shikimanager[] allUnits, string[] names, BattleSide side)
    {
        // result：当前方法要返回或进一步检查的结果。
        Shikimanager[] result = new Shikimanager[names.Length];
        // i：遍历 names 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < names.Length; i++)
        {
            // j：遍历 allUnits 时的下标，从当前位置取出本轮要处理的元素。
            for (int j = 0; j < allUnits.Length; j++)
            {
                if (allUnits[j] != null && allUnits[j].gameObject.name == names[i])
                {
                    allUnits[j].battleSide = side;
                    allUnits[j].friend = side == BattleSide.Ally;
                    result[i] = allUnits[j];
                    break;
                }
            }
        }

        return result;
    }

    bool HasAliveUnit(Shikimanager[] units)
    {
        if (units == null)
        {
            return false;
        }

        // i：遍历 units 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < units.Length; i++)
        {
            if (units[i] != null && units[i].IsAlive)
            {
                return true;
            }
        }

        return false;
    }

    bool HasAnyUnit(Shikimanager[] units)
    {
        if (units == null)
        {
            return false;
        }

        // i：遍历 units 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < units.Length; i++)
        {
            if (units[i] != null)
            {
                return true;
            }
        }

        return false;
    }

    void EnsureResultUI()
    {
        if (resultCanvas != null)
        {
            return;
        }

        // canvasObject：承载画布组件的节点。
        GameObject canvasObject = new GameObject("BattleResultCanvas");
        resultCanvas = canvasObject.AddComponent<Canvas>();
        resultCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        resultCanvas.sortingOrder = 5000;

        // scaler：按屏幕分辨率缩放界面的组件。
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1680f, 945f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        victoryRoot = CreateResultPage("VictoryResultPage", null);
        defeatRoot = CreateResultPage("DefeatResultPage", null);
        LoadResultSpriteAsync(victorySpritePath, victoryRoot.GetComponent<Image>());
        LoadResultSpriteAsync(defeatSpritePath, defeatRoot.GetComponent<Image>());
        victoryRoot.SetActive(false);
        defeatRoot.SetActive(false);
    }

    GameObject CreateResultPage(string pageName, Sprite resultSprite)
    {
        // root：本组对象的根节点。
        GameObject root = new GameObject(pageName);
        root.transform.SetParent(resultCanvas.transform, false);

        // rootRect：根节点的布局区域。
        RectTransform rootRect = root.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        // pageImage：页面显示的图片。
        Image pageImage = root.AddComponent<Image>();
        pageImage.sprite = resultSprite;
        pageImage.preserveAspect = false;
        pageImage.raycastTarget = false;

        CreateTransparentButton(root.transform, "RestartButton", new Rect(0.26f, 0.055f, 0.47f, 0.16f), RestartBattle);
        CreateTransparentButton(root.transform, "ReturnButton", new Rect(0.53f, 0.055f, 0.75f, 0.16f), ReturnToMainViaTransition);
        return root;
    }

    // 主要调用：GameDataProvider.cs 中的 GameDataService.LoadSpriteAsync()。
    async void LoadResultSpriteAsync(string path, Image destination)
    {
        // sprite：本次加载或显示的图片资源。
        Sprite sprite = await GameDataService.LoadSpriteAsync(path);
        if (sprite == null)
        {
            sprite = Resources.Load<Sprite>(path);
            if (sprite == null) Debug.LogWarning("Result sprite failed to load: " + path);
        }
        if (destination != null) destination.sprite = sprite;
    }

    void CreateTransparentButton(Transform parent, string buttonName, Rect normalizedRect, UnityEngine.Events.UnityAction action)
    {
        // buttonObject：挂载按钮的场景节点。
        GameObject buttonObject = new GameObject(buttonName);
        buttonObject.transform.SetParent(parent, false);

        // rectTransform：用于设置锚点、尺寸和坐标的组件。
        RectTransform rectTransform = buttonObject.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(normalizedRect.xMin, normalizedRect.yMin);
        rectTransform.anchorMax = new Vector2(normalizedRect.xMax, normalizedRect.yMax);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        // image：当前操作的图片组件。
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.001f);
        image.raycastTarget = true;

        // button：本轮创建或绑定的按钮。
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
    }

    // 清除旧的战斗状态后重新加载当前场景。
    // 涉及的调用：skills_active.ResetBattleState()、whole_speed.ResetBattleState()。
    void RestartBattle()
    {
        skills_active.ResetBattleState();
        whole_speed.ResetBattleState();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // 重置战斗状态，通过过场切回主菜单。
    // 涉及的调用：skills_active.ResetBattleState()、whole_speed.ResetBattleState()。
    void ReturnToMainViaTransition()
    {
        skills_active.ResetBattleState();
        whole_speed.ResetBattleState();
        curvalue.nextSceneName = "main_scenes";
        SceneManager.LoadScene("qiehuan_scenes");
    }
}
