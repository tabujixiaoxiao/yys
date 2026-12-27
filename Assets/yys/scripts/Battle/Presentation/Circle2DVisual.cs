// 配置单位和行动标记的二维精灵、碰撞体、高亮与受击闪烁。
using UnityEngine;

[ExecuteAlways]
public class Circle2DVisual : MonoBehaviour
{
    // 定位圆形表现子节点的名称。
    const string VisualChildName = "UnitCircleVisual";

    // 圆形显示或检测区域的半径。
    public float radius = 0.5f;
    // 我方单位的默认颜色。
    public Color allyColor = new Color(0.24f, 0.58f, 1f, 1f);
    // 敌方单位的默认颜色。
    public Color enemyColor = new Color(1f, 0.36f, 0.32f, 1f);
    // 可选中时的强调色。
    public Color highlightColor = new Color(1f, 0.9f, 0.25f, 1f);
    // 受到攻击时短暂显示的颜色。
    public Color hitColor = new Color(1f, 1f, 1f, 1f);
    // 可在编辑器中指定的圆形图片资源。
    public Sprite circleSpriteAsset;

    // 绘制圆形时实际使用的图片。
    static Sprite circleSprite;
    // 负责显示角色图片的渲染组件。
    SpriteRenderer spriteRenderer;
    // 检测鼠标命中范围的圆形碰撞组件。
    CircleCollider2D circleCollider;
    // 取消高亮或受击效果后恢复的颜色。
    Color normalColor;
    // 当前是否以高亮状态显示。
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

    // 出战槽位换成新式神后，重新读取它的头像并刷新画面。
    public void RefreshFromShikiData()
    {
        RefreshVisual(true);
    }

    void RefreshVisual(bool allowAddComponents)
    {
        Hide3DRendering();
        Ensure2DComponents(allowAddComponents);
        ApplyColor();

        // shiki：正在读取或显示的角色。
        Shikimanager shiki = GetComponent<Shikimanager>();
        if (shiki != null && shiki.isDead)
        {
            SetVisible(false);
        }
    }

    void Hide3DRendering()
    {
        // meshRenderer：显示三维网格的渲染组件。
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
            // visualObject：承载显示组件的节点。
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
        // existing3DCollider：场景里原本存在的三维碰撞组件。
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

        // shiki：正在读取或显示的角色。
        Shikimanager shiki = GetComponent<Shikimanager>();
        // hasShikiIcon：是否有可用的角色图标。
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

    // 根据精灵实际尺寸缩放，使不同头像适配同一个战斗圆圈。
    void NormalizeSpriteSize()
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null)
        {
            return;
        }

        // spriteSize：原始图片的尺寸。
        Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
        // largestSide：宽高中较大的一边，用作缩放基准。
        float largestSide = Mathf.Max(spriteSize.x, spriteSize.y);
        if (largestSide <= 0f)
        {
            return;
        }

        // shiki：正在读取或显示的角色。
        Shikimanager shiki = GetComponent<Shikimanager>();
        // diameterMultiplier：调整圆形直径使用的倍率。
        float diameterMultiplier = shiki == null ? 2f : 2.7f;
        // targetDiameter：希望显示出来的直径。
        float targetDiameter = radius * diameterMultiplier;
        // scale：当前应用的缩放比例。
        float scale = targetDiameter / largestSide;
        spriteRenderer.transform.localScale = new Vector3(scale, scale, 1f);
    }

    Sprite GetCircleSprite()
    {
        // shiki：正在读取或显示的角色。
        Shikimanager shiki = GetComponent<Shikimanager>();
        if (shiki != null && shiki.curshiki != null && shiki.curshiki.icon != null)
        {
            return shiki.curshiki.icon;
        }

        if (circleSpriteAsset != null)
        {
            return circleSpriteAsset;
        }

        // 没有绑定式神的行动光环使用场景原有的环形精灵。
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

        // size：当前计算或使用的尺寸。
        const int size = 64;
        // texture：绘制图案使用的纹理。
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Generated 2D Circle";
        texture.filterMode = FilterMode.Bilinear;

        // center：用于计算相对位置的中心点。
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        // outerRadius：圆环外缘半径。
        float outerRadius = size * 0.48f;
        // innerRadius：圆环内缘半径。
        float innerRadius = size * 0.35f;
        // y：当前点的纵向分量。
        for (int y = 0; y < size; y++)
        {
            // x：当前点的横向分量。
            for (int x = 0; x < size; x++)
            {
                // distance：当前点到参照点的距离。
                float distance = Vector2.Distance(new Vector2(x, y), center);
                // alpha：像素或控件的不透明度。
                float alpha = distance <= outerRadius ? 1f : 0f;
                // pixel：本次写入的像素。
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
