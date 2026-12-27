// 创建式神头像列表，切换角色立绘并打开对应的灵印配置。
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class ShikisSceneSetup : MonoBehaviour
{
    // 头像按钮默认间距。
    const float DefaultAvatarSpacing = 120f;

    // 承载当前界面控件的画布。
    [Header("Scene References")]
    public Canvas canvas;
    // 角色页面的背景。
    public GameObject shikisBackground;
    // 角色页面可展开的装备面板。
    public GameObject weaponPanel;
    // 展开装备面板的按钮。
    public Button openWeaponPanelButton;
    // 关闭装备面板的按钮。
    public Button closeWeaponPanelButton;
    // 放置各个角色头像的父节点。
    public Transform avatarListParent;
    // 复制生成头像按钮的模板。
    public Button avatarButtonTemplate;
    // 显示选中角色立绘的组件。
    public Image selectedPortraitImage;

    // 当前选中角色的基础配置。
    shikigamiDatas selectedShikiData;

    void Awake()
    {
        ConfigureCanvas();
        BindButtons();
        BuildAvatarButtons();
        HideWeaponPanel();
        WarnMissingReferences();
    }

    void ConfigureCanvas()
    {
        if (canvas == null)
        {
            Debug.LogWarning("ShikisSceneSetup: canvas is not assigned.");
            return;
        }

        // scaler：按屏幕分辨率缩放界面的组件。
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            return;
        }

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1680f, 945f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    void BindButtons()
    {
        if (openWeaponPanelButton != null)
        {
            openWeaponPanelButton.onClick.RemoveAllListeners();
            openWeaponPanelButton.onClick.AddListener(ShowWeaponPanel);
        }

        if (closeWeaponPanelButton != null)
        {
            closeWeaponPanelButton.onClick.RemoveAllListeners();
            closeWeaponPanelButton.onClick.AddListener(HideWeaponPanel);
        }
    }

    // 主要调用：ShikiDataRepository.GetAll()。
    void BuildAvatarButtons()
    {
        if (avatarListParent == null || avatarButtonTemplate == null)
        {
            return;
        }

        ClearGeneratedAvatarButtons();
        avatarButtonTemplate.gameObject.SetActive(false);

        // allShikis：可供查询的全部角色配置。
        List<shikigamiDatas> allShikis = ShikiDataRepository.GetAll();
        if (allShikis.Count == 0)
        {
            Debug.LogWarning("ShikisSceneSetup: no shikigami data was found in Resources.");
            ClearPortrait();
            return;
        }

        // selectedFirstValidShiki：是否已完成首次有效角色的默认选中。
        bool selectedFirstValidShiki = false;
        // visibleIndex：跳过不可用项后的显示序号。
        int visibleIndex = 0;
        // i：遍历 allShikis 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < allShikis.Count; i++)
        {
            // shikiData：角色的基础配置。
            shikigamiDatas shikiData = allShikis[i];
            if (shikiData == null)
            {
                continue;
            }

            // avatarButton：点击切换角色的头像按钮。
            Button avatarButton = CreateAvatarButton(shikiData, visibleIndex);
            if (avatarButton == null)
            {
                continue;
            }

            if (!selectedFirstValidShiki)
            {
                SelectShiki(shikiData);
                selectedFirstValidShiki = true;
            }

            visibleIndex++;
        }

        if (!selectedFirstValidShiki)
        {
            ClearPortrait();
        }
    }

    void ClearGeneratedAvatarButtons()
    {
        // i：从后往前遍历时使用的下标。
        for (int i = avatarListParent.childCount - 1; i >= 0; i--)
        {
            // child：当前遍历的子节点。
            Transform child = avatarListParent.GetChild(i);
            if (child == avatarButtonTemplate.transform)
            {
                continue;
            }

            Destroy(child.gameObject);
        }
    }

    Button CreateAvatarButton(shikigamiDatas shikiData, int visibleIndex)
    {
        // avatarButton：点击切换角色的头像按钮。
        Button avatarButton = Instantiate(avatarButtonTemplate, avatarListParent);
        avatarButton.name = "AvatarButton_" + shikiData.shikigamiId;
        avatarButton.gameObject.SetActive(true);
        avatarButton.onClick.RemoveAllListeners();
        avatarButton.onClick.AddListener(() => SelectShiki(shikiData));

        // avatarImage：头像按钮上的角色图标。
        Image avatarImage = avatarButton.GetComponent<Image>();
        if (avatarImage != null)
        {
            avatarImage.sprite = shikiData.icon;
            avatarImage.preserveAspect = true;
        }

        if (shikiData.icon == null)
        {
            Debug.LogWarning("ShikisSceneSetup: missing icon for shiki: " + shikiData.shikigamiName);
        }

        PositionAvatarButton(avatarButton, visibleIndex);
        return avatarButton;
    }

    void PositionAvatarButton(Button avatarButton, int visibleIndex)
    {
        if (avatarListParent.GetComponent<LayoutGroup>() != null)
        {
            return;
        }

        // rectTransform：用于设置锚点、尺寸和坐标的组件。
        RectTransform rectTransform = avatarButton.GetComponent<RectTransform>();
        if (rectTransform == null)
        {
            return;
        }

        rectTransform.anchorMin = new Vector2(0.5f, 1f);
        rectTransform.anchorMax = new Vector2(0.5f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 1f);
        rectTransform.anchoredPosition = new Vector2(0f, -visibleIndex * DefaultAvatarSpacing);
    }

    void SelectShiki(shikigamiDatas shikiData)
    {
        if (shikiData == null)
        {
            return;
        }

        selectedShikiData = shikiData;
        if (selectedPortraitImage == null) return;

        // portrait：选中角色的立绘。
        Sprite portrait = shikiData.lihui != null ? shikiData.lihui : shikiData.icon;
        selectedPortraitImage.sprite = portrait;
        FitPortraitToViewport(portrait);

        if (shikiData.lihui == null)
        {
            Debug.LogWarning("ShikisSceneSetup: missing portrait for shiki, using icon instead: " + shikiData.shikigamiName);
        }
    }

    // 按原比例缩放立绘以覆盖裁切区域，超出部分由视口裁掉。
    void FitPortraitToViewport(Sprite portrait)
    {
        if (selectedPortraitImage == null)
        {
            return;
        }

        // fitter：让容器尺寸跟随内容变化的组件。
        AspectRatioFitter fitter = selectedPortraitImage.GetComponent<AspectRatioFitter>();
        if (fitter == null || portrait == null || portrait.rect.height <= 0f)
        {
            selectedPortraitImage.preserveAspect = true;
            return;
        }

        selectedPortraitImage.preserveAspect = false;
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = portrait.rect.width / portrait.rect.height;
    }

    void ClearPortrait()
    {
        selectedShikiData = null;
        if (selectedPortraitImage != null)
        {
            selectedPortraitImage.sprite = null;
        }
    }

    void WarnMissingReferences()
    {
        if (shikisBackground == null)
        {
            Debug.LogWarning("ShikisSceneSetup: shikisBackground is not assigned.");
        }

        if (weaponPanel == null)
        {
            Debug.LogWarning("ShikisSceneSetup: weaponPanel is not assigned.");
        }

        if (openWeaponPanelButton == null)
        {
            Debug.LogWarning("ShikisSceneSetup: openWeaponPanelButton is not assigned.");
        }

        if (closeWeaponPanelButton == null)
        {
            Debug.LogWarning("ShikisSceneSetup: closeWeaponPanelButton is not assigned.");
        }

        if (avatarListParent == null)
        {
            Debug.LogWarning("ShikisSceneSetup: avatarListParent is not assigned.");
        }

        if (avatarButtonTemplate == null)
        {
            Debug.LogWarning("ShikisSceneSetup: avatarButtonTemplate is not assigned.");
        }

        if (selectedPortraitImage == null)
        {
            Debug.LogWarning("ShikisSceneSetup: selectedPortraitImage is not assigned.");
        }
    }

    // 将当前式神和返回信息传给灵印页。
    // 涉及的调用：PlayerSaveManager.Load()、PlayerSaveManager.FindFirstOwnedShikiByShikigamiId()。
    public void ShowWeaponPanel()
    {
        if (selectedShikiData == null)
        {
            Debug.LogWarning("ShikisSceneSetup: select a shiki before opening Lingyin setup.");
            return;
        }

        // saveData：本页或当前操作读取的玩家存档。
        PlayerSaveData saveData = PlayerSaveManager.Load();
        // ownedShiki：玩家拥有的某个角色实例。
        OwnedShikiData ownedShiki = PlayerSaveManager.FindFirstOwnedShikiByShikigamiId(
            saveData,
            selectedShikiData.shikigamiId);
        if (ownedShiki == null)
        {
            Debug.LogWarning("ShikisSceneSetup: the selected shiki is not owned: " + selectedShikiData.shikigamiId);
            return;
        }

        LingyinSceneContext.OpenFromShikis(ownedShiki.instanceId);
        curvalue.nextSceneName = "lingyin_scenes";
        SceneManager.LoadScene("qiehuan_scenes");
    }

    public void HideWeaponPanel()
    {
        if (weaponPanel != null)
        {
            weaponPanel.SetActive(false);
        }

        if (openWeaponPanelButton != null)
        {
            openWeaponPanelButton.gameObject.SetActive(true);
        }
    }
}
