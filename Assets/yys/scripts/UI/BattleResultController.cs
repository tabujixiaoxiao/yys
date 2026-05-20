using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BattleResultController : MonoBehaviour
{
    static BattleResultController instance;

    public Shikimanager[] allyUnits;
    public Shikimanager[] enemyUnits;
    public string victorySpritePath = "BattleResult/victory_result";
    public string defeatSpritePath = "BattleResult/defeat_result";

    Canvas resultCanvas;
    Image resultImage;
    GameObject victoryRoot;
    GameObject defeatRoot;
    bool resolvedUnits;

    void Awake()
    {
        instance = this;
        ResolveUnits();
        EnsureResultUI();
        HideResults();
    }

    void OnDestroy()
    {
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

    void ShowResult(bool victory)
    {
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

        victoryRoot = CreateResultPage("VictoryResultPage", LoadResultSprite(victorySpritePath));
        defeatRoot = CreateResultPage("DefeatResultPage", LoadResultSprite(defeatSpritePath));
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

        resultImage = root.AddComponent<Image>();
        resultImage.sprite = resultSprite;
        resultImage.preserveAspect = false;
        resultImage.raycastTarget = false;
        if (resultSprite == null)
        {
            Debug.LogWarning(pageName + " sprite missing. Check Resources path.");
        }

        CreateTransparentButton(root.transform, "RestartButton", new Rect(0.26f, 0.055f, 0.47f, 0.16f), RestartBattle);
        CreateTransparentButton(root.transform, "ReturnButton", new Rect(0.53f, 0.055f, 0.75f, 0.16f), ReturnToMainViaTransition);
        return root;
    }

    Sprite LoadResultSprite(string path)
    {
        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogWarning("Result sprite not found: Resources/" + path);
        }

        return sprite;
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

    void RestartBattle()
    {
        skills_active.ResetBattleState();
        whole_speed.ResetBattleState();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void ReturnToMainViaTransition()
    {
        skills_active.ResetBattleState();
        whole_speed.ResetBattleState();
        curvalue.nextSceneName = "main_scenes";
        SceneManager.LoadScene("qiehuan_scenes");
    }
}
