using UnityEngine;

[ExecuteAlways]
// Provides the 2D sprite/collider layer used by units and the current-turn marker.
public class Circle2DVisual : MonoBehaviour
{
    const string VisualChildName = "UnitCircleVisual";

    public float radius = 0.5f;
    public Color allyColor = new Color(0.24f, 0.58f, 1f, 1f);
    public Color enemyColor = new Color(1f, 0.36f, 0.32f, 1f);
    public Color highlightColor = new Color(1f, 0.9f, 0.25f, 1f);
    public Color hitColor = new Color(1f, 1f, 1f, 1f);
    public Sprite circleSpriteAsset;

    static Sprite circleSprite;
    SpriteRenderer spriteRenderer;
    CircleCollider2D circleCollider;
    Color normalColor;
    bool highlighted;

    void OnEnable()
    {
        RefreshVisual(true);
    }

    void OnValidate()
    {
        radius = Mathf.Max(0.01f, radius);
        RefreshVisual(false);
    }

    void Awake()
    {
        RefreshVisual(true);
    }

    public void SetVisible(bool value)
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = value;
        }

        if (!value && Application.isPlaying)
        {
            CancelInvoke(nameof(ApplyColor));
        }

        circleCollider = GetComponent<CircleCollider2D>();
        if (circleCollider != null)
        {
            circleCollider.enabled = value;
        }
    }

    public void SetHighlighted(bool value)
    {
        highlighted = value;
        ApplyColor();
    }

    public void FlashHit()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        spriteRenderer.color = hitColor;
        if (Application.isPlaying)
        {
            CancelInvoke(nameof(ApplyColor));
            Invoke(nameof(ApplyColor), 0.12f);
        }
    }

    // curshiki 被存档加载器替换后，重新读取该式神的头像并刷新战场显示。
    public void RefreshFromShikiData()
    {
        RefreshVisual(true);
    }

    void RefreshVisual(bool allowAddComponents)
    {
        Hide3DRendering();
        Ensure2DComponents(allowAddComponents);
        ApplyColor();

        Shikimanager shiki = GetComponent<Shikimanager>();
        if (shiki != null && shiki.isDead)
        {
            SetVisible(false);
        }
    }

    void Hide3DRendering()
    {
        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.enabled = false;
        }
    }

    void Ensure2DComponents(bool allowAddComponents)
    {
        radius = Mathf.Max(0.01f, radius);

        spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        if (spriteRenderer == null && allowAddComponents)
        {
            GameObject visualObject = new GameObject(VisualChildName);
            visualObject.transform.SetParent(transform, false);
            visualObject.transform.localPosition = Vector3.zero;
            visualObject.transform.localRotation = Quaternion.identity;
            visualObject.transform.localScale = Vector3.one;
            spriteRenderer = visualObject.AddComponent<SpriteRenderer>();
        }

        if (spriteRenderer == null)
        {
            return;
        }

        spriteRenderer.gameObject.name = VisualChildName;
        spriteRenderer.transform.localPosition = Vector3.zero;
        spriteRenderer.transform.localRotation = Quaternion.identity;
        spriteRenderer.transform.localScale = Vector3.one;
        spriteRenderer.sprite = GetCircleSprite();
        NormalizeSpriteSize();
        spriteRenderer.sortingOrder = 0;

        if (GetComponent<Shikimanager>() == null)
        {
            circleCollider = GetComponent<CircleCollider2D>();
            if (circleCollider != null)
            {
                circleCollider.enabled = false;
            }
            return;
        }

        circleCollider = GetComponent<CircleCollider2D>();
        Collider existing3DCollider = GetComponent<Collider>();
        if (circleCollider == null && existing3DCollider != null)
        {
            existing3DCollider.enabled = true;
            return;
        }

        if (circleCollider == null && allowAddComponents)
        {
            circleCollider = gameObject.AddComponent<CircleCollider2D>();
        }

        if (circleCollider == null)
        {
            return;
        }

        circleCollider.radius = 0.5f;
        circleCollider.offset = Vector2.zero;
        circleCollider.enabled = true;
    }

    void ApplyColor()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        Shikimanager shiki = GetComponent<Shikimanager>();
        bool hasShikiIcon = shiki != null && shiki.curshiki != null && shiki.curshiki.icon != null;
        if (circleSpriteAsset != null || hasShikiIcon)
        {
            normalColor = Color.white;
        }
        else
        {
            normalColor = shiki == null ? highlightColor : shiki.friend ? allyColor : enemyColor;
        }

        spriteRenderer.color = highlighted ? highlightColor : normalColor;
    }

    // 不同头像的像素尺寸和 Pixels Per Unit 可能不同，统一缩放到战斗圆圈直径。
    void NormalizeSpriteSize()
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null)
        {
            return;
        }

        Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
        float largestSide = Mathf.Max(spriteSize.x, spriteSize.y);
        if (largestSide <= 0f)
        {
            return;
        }

        Shikimanager shiki = GetComponent<Shikimanager>();
        float diameterMultiplier = shiki == null ? 2f : 2.7f;
        float targetDiameter = radius * diameterMultiplier;
        float scale = targetDiameter / largestSide;
        spriteRenderer.transform.localScale = new Vector3(scale, scale, 1f);
    }

    Sprite GetCircleSprite()
    {
        Shikimanager shiki = GetComponent<Shikimanager>();
        if (shiki != null && shiki.curshiki != null && shiki.curshiki.icon != null)
        {
            return shiki.curshiki.icon;
        }

        if (circleSpriteAsset != null)
        {
            return circleSpriteAsset;
        }

        // 行动光环没有 Shikimanager，保留场景中绑定的环形图片，不能替换成单位头像。
        if (shiki == null && spriteRenderer != null && spriteRenderer.sprite != null)
        {
            return spriteRenderer.sprite;
        }

        if (circleSprite != null)
        {
            return circleSprite;
        }

        circleSprite = Resources.Load<Sprite>("UnitCircle");
        if (circleSprite != null)
        {
            return circleSprite;
        }

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Generated 2D Circle";
        texture.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float outerRadius = size * 0.48f;
        float innerRadius = size * 0.35f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = distance <= outerRadius ? 1f : 0f;
                Color pixel = distance <= innerRadius
                    ? new Color(1f, 1f, 1f, alpha)
                    : new Color(0.12f, 0.12f, 0.12f, alpha);
                texture.SetPixel(x, y, pixel);
            }
        }

        texture.Apply();
        circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return circleSprite;
    }
}
