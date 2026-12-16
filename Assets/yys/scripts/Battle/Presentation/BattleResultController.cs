// 检查双方存活情况，显示结算界面并处理重开、返回与通关记录。
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BattleResultController : MonoBehaviour
{
    static BattleResultController instance;
    public static bool SuppressPresentation { get; set; }

    public Shikimanager[] allyUnits;
    public Shikimanager[] enemyUnits;
    public string victorySpritePath = "BattleResult/victory_result";
    public string defeatSpritePath = "BattleResult/defeat_result";

    Canvas resultCanvas;
    Image resultImage;
    GameObject victoryRoot;
    GameObject defeatRoot;
    bool resolvedUnits;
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
        BattleResultController controller = GetInstance();
        if (controller != null)
        {
            controller.ShowResult(true);
        }
    }

    public static void ShowDefeat()
    {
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

        bool allyAlive = HasAliveUnit(allyUnits);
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
        int count = 0;
        for (int i = 0; i < allUnits.Length; i++)
        {
            if (allUnits[i] != null && allUnits[i].battleSide == side)
            {
                count++;
            }
        }

        Shikimanager[] result = new Shikimanager[count];
        int index = 0;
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
        Shikimanager[] result = new Shikimanager[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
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

        GameObject canvasObject = new GameObject("BattleResultCanvas");
        resultCanvas = canvasObject.AddComponent<Canvas>();
        resultCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        resultCanvas.sortingOrder = 5000;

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
        GameObject root = new GameObject(pageName);
        root.transform.SetParent(resultCanvas.transform, false);

        RectTransform rootRect = root.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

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
        GameObject buttonObject = new GameObject(buttonName);
        buttonObject.transform.SetParent(parent, false);

        RectTransform rectTransform = buttonObject.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(normalizedRect.xMin, normalizedRect.yMin);
        rectTransform.anchorMax = new Vector2(normalizedRect.xMax, normalizedRect.yMax);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.001f);
        image.raycastTarget = true;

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
