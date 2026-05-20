using UnityEngine;
using UnityEngine.UI;

public class ShikisSceneSetup : MonoBehaviour
{
    const float DefaultAvatarSpacing = 120f;

    [Header("Scene References")]
    public Canvas canvas;
    public GameObject shikisBackground;
    public GameObject weaponPanel;
    public Button openWeaponPanelButton;
    public Button closeWeaponPanelButton;
    public Transform avatarListParent;
    public Button avatarButtonTemplate;
    public Image selectedPortraitImage;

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

    void BuildAvatarButtons()
    {
        if (avatarListParent == null || avatarButtonTemplate == null)
        {
            return;
        }

        ClearGeneratedAvatarButtons();
        avatarButtonTemplate.gameObject.SetActive(false);

        PlayerSaveData saveData = PlayerSaveManager.Load();
        if (saveData == null || saveData.ownedShikis == null || saveData.ownedShikis.Count == 0)
        {
            Debug.LogWarning("ShikisSceneSetup: player has no owned shikis to show.");
            ClearPortrait();
            return;
        }

        bool selectedFirstValidShiki = false;
        int visibleIndex = 0;
        for (int i = 0; i < saveData.ownedShikis.Count; i++)
        {
            OwnedShikiData ownedShiki = saveData.ownedShikis[i];
            if (ownedShiki == null)
            {
                continue;
            }

            shikigamiDatas shikiData = ShikiDataRepository.GetById(ownedShiki.shikigamiId);
            if (shikiData == null)
            {
                Debug.LogWarning("ShikisSceneSetup: missing shiki data: " + ownedShiki.shikigamiId);
                continue;
            }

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
        for (int i = avatarListParent.childCount - 1; i >= 0; i--)
        {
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
        Button avatarButton = Instantiate(avatarButtonTemplate, avatarListParent);
        avatarButton.name = "AvatarButton_" + shikiData.shikigamiId;
        avatarButton.gameObject.SetActive(true);
        avatarButton.onClick.RemoveAllListeners();
        avatarButton.onClick.AddListener(() => SelectShiki(shikiData));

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
        if (selectedPortraitImage == null || shikiData == null)
        {
            return;
        }

        Sprite portrait = shikiData.lihui != null ? shikiData.lihui : shikiData.icon;
        selectedPortraitImage.sprite = portrait;
        selectedPortraitImage.preserveAspect = true;

        if (shikiData.lihui == null)
        {
            Debug.LogWarning("ShikisSceneSetup: missing portrait for shiki, using icon instead: " + shikiData.shikigamiName);
        }
    }

    void ClearPortrait()
    {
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

    public void ShowWeaponPanel()
    {
        if (weaponPanel == null)
        {
            Debug.LogWarning("ShikisSceneSetup: weaponPanel is not assigned.");
            return;
        }

        weaponPanel.SetActive(true);
        weaponPanel.transform.SetAsLastSibling();
        if (openWeaponPanelButton != null)
        {
            openWeaponPanelButton.gameObject.SetActive(false);
        }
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
