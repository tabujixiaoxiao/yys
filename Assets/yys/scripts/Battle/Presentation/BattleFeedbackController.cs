// 把技能、伤害、状态与鬼火事件转换为闪烁、震屏或音效。
using System.Collections;
using UnityEngine;
using Yys.Battle.Core;

public sealed class BattleFeedbackController : MonoBehaviour
{
    // 供静态入口定位当前组件的引用，使用前注意场景切换可能使对象失效。
    static BattleFeedbackController instance;
    // 伤害事件订阅句柄，重绑前用于退订。
    static System.IDisposable damageSubscription;
    // 技能反馈的订阅句柄。
    static System.IDisposable skillSubscription;
    // 状态反馈的订阅句柄。
    static System.IDisposable buffSubscription;
    // 鬼火反馈的订阅句柄。
    static System.IDisposable fireSubscription;
    // 播放战斗音效的组件。
    AudioSource audioSource;
    // 受击时播放的音频。
    AudioClip hitClip;
    // 施放技能时播放的音频。
    AudioClip skillClip;
    // 当前震屏协程的句柄，用于中止或替换。
    Coroutine shakeRoutine;
    // 重复利用受击特效对象的池。
    ComponentPool<SpriteRenderer> impactPool;
    // 受击特效使用的图片。
    static Sprite impactSprite;
    // 演示技能最近命中的回合。
    int showcaseHitTurn = -1;
    // 演示技能本轮的出手角色。
    int showcaseHitActor = -1;
    // 当前演示技能的命中序号。
    int showcaseHitIndex;

    // 当前对象池的创建、复用和归还统计。
    public static string PoolStatistics => instance?.impactPool == null
        ? "ImpactVfx: unavailable"
        : instance.impactPool.GetStatistics("ImpactVfx");
    // 池中借出尚未归还的对象数。
    public static int ActivePoolObjects => instance?.impactPool == null ? 0 : instance.impactPool.ActiveCount;

    public static void EnsureExists()
    {
        if (!Application.isPlaying) return;
        if (instance != null) return;
        instance = new GameObject("BattleFeedbackController").AddComponent<BattleFeedbackController>();
    }

    // 订阅战斗事件，数值层发布结果后再播放反馈。
    // 涉及的调用：BattleEventBus.Subscribe()。
    public static void InitializeEventSubscriptions()
    {
        if (!Application.isPlaying) return;
        EnsureExists();
        damageSubscription?.Dispose();
        skillSubscription?.Dispose();
        buffSubscription?.Dispose();
        fireSubscription?.Dispose();
        damageSubscription = BattleEventBus.Subscribe<AfterDamageEvent>(instance.OnAfterDamage);
        skillSubscription = BattleEventBus.Subscribe<SkillUsedEvent>(instance.OnSkillUsed);
        buffSubscription = BattleEventBus.Subscribe<BuffAddedEvent>(instance.OnBuffAdded);
        fireSubscription = BattleEventBus.Subscribe<FireChangedEvent>(instance.OnFireChanged);
    }

    void Awake()
    {
        instance = this;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0.18f;
        hitClip = CreateTone("BattleHit", 110f, 0.07f, 0.22f);
        skillClip = CreateTone("BattleSkill", 440f, 0.09f, 0.16f);
        // templateObject：供后续复制的模板节点。
        GameObject templateObject = new GameObject("ImpactVfxTemplate");
        templateObject.transform.SetParent(transform, false);
        // template：创建新对象时复制的模板。
        SpriteRenderer template = templateObject.AddComponent<SpriteRenderer>();
        template.sprite = GetImpactSprite();
        template.sortingOrder = 20;
        template.color = new Color(1f, 0.76f, 0.32f, 0f);
        impactPool = new ComponentPool<SpriteRenderer>(template, transform, 12);
        templateObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance != this) return;
        damageSubscription?.Dispose();
        skillSubscription?.Dispose();
        buffSubscription?.Dispose();
        fireSubscription?.Dispose();
        instance = null;
    }

    // 根据伤害结果播放受击表现，不重新扣血。
    // 涉及的调用：BattleSkillPresentation.IsShowcaseActor()、BattleSkillPresentation.GetShowcaseSkillIndex()。
    void OnAfterDamage(AfterDamageEvent battleEvent)
    {
        if (!Application.isPlaying) return;
        if (battleEvent == null || battleEvent.FinalDamage <= 0 || battleEvent.Effect?.Target == null) return;
        if (BattleSkillPresentation.IsShowcaseActor(battleEvent.Effect.Source) &&
            BattleSkillPresentation.GetShowcaseSkillIndex(battleEvent.Effect.SkillSource) == 1)
        {
            if (showcaseHitTurn != BattleEventLog.TurnNumber || showcaseHitActor != battleEvent.Effect.Source.Id)
            {
                showcaseHitTurn = BattleEventLog.TurnNumber;
                showcaseHitActor = battleEvent.Effect.Source.Id;
                showcaseHitIndex = 0;
            }
            // delay：开始下一段表现前等待的时间。
            float delay = showcaseHitIndex++ * 0.18f;
            StartCoroutine(PlayShowcaseHit(battleEvent.Effect.Target, delay));
            return;
        }
        battleEvent.Effect.Target.GetComponent<Circle2DVisual>()?.FlashHit();
        StartCoroutine(PlayImpact(battleEvent.Effect.Target.transform.position));
        audioSource.PlayOneShot(hitClip);
        if (shakeRoutine != null) StopCoroutine(shakeRoutine);
        shakeRoutine = StartCoroutine(ShakeCamera(0.11f, 0.045f));
    }

    // 主要调用：BattleSkillPresentation.IsShowcaseActor()、BattleSkillPresentation.GetShowcaseSkillIndex()。
    void OnSkillUsed(SkillUsedEvent battleEvent)
    {
        if (!Application.isPlaying) return;
        if (battleEvent?.Actor == null) return;
        audioSource.PlayOneShot(skillClip);
        // showcaseSkill：需要播放专属表现的技能。
        int showcaseSkill = BattleSkillPresentation.IsShowcaseActor(battleEvent.Actor)
            ? BattleSkillPresentation.GetShowcaseSkillIndex(battleEvent.Skill)
            : -1;
        if (showcaseSkill >= 0)
        {
            // duration：本段表现持续的秒数。
            float duration = showcaseSkill == 0 ? 0.30f : 0.54f;
            // scale：当前应用的缩放比例。
            float scale = showcaseSkill == 2 ? 1.12f : 1.09f;
            StartCoroutine(Pulse(battleEvent.Actor.transform, duration, scale));
            if (showcaseSkill == 2 && battleEvent.PrimaryTarget != null)
                StartCoroutine(Pulse(battleEvent.PrimaryTarget.transform, 0.48f, 1.08f));
            return;
        }
        StartCoroutine(Pulse(battleEvent.Actor.transform, 0.16f, 1.06f));
    }

    void OnBuffAdded(BuffAddedEvent battleEvent)
    {
        if (!Application.isPlaying) return;
        if (battleEvent?.Target != null) StartCoroutine(Pulse(battleEvent.Target.transform, 0.18f, 1.035f));
    }

    void OnFireChanged(FireChangedEvent battleEvent)
    {
        if (!Application.isPlaying) return;
        if (battleEvent?.Effect?.Source != null)
            StartCoroutine(Pulse(battleEvent.Effect.Source.transform, 0.13f, 1.025f));
    }

    IEnumerator Pulse(Transform target, float duration, float peakScale)
    {
        if (target == null) yield break;
        // startScale：播放动画前保存的缩放值。
        Vector3 startScale = target.localScale;
        // elapsed：从本次处理开始已经过去的时间。
        float elapsed = 0f;
        while (elapsed < duration && target != null)
        {
            elapsed += Time.unscaledDeltaTime;
            // progress：当前进度值。
            float progress = Mathf.Clamp01(elapsed / duration);
            // wave：计算动画或声音变化的波形。
            float wave = Mathf.Sin(progress * Mathf.PI);
            target.localScale = startScale * Mathf.Lerp(1f, peakScale, wave);
            yield return null;
        }
        if (target != null) target.localScale = startScale;
    }

    // 主要调用：Circle2DVisual.FlashHit()。
    IEnumerator PlayShowcaseHit(Shikimanager target, float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        if (target == null) yield break;
        target.GetComponent<Circle2DVisual>()?.FlashHit();
        StartCoroutine(PlayImpact(target.transform.position));
        audioSource.PlayOneShot(hitClip);
        if (shakeRoutine != null) StopCoroutine(shakeRoutine);
        shakeRoutine = StartCoroutine(ShakeCamera(0.10f, 0.035f));
    }

    IEnumerator ShakeCamera(float duration, float magnitude)
    {
        // cameraToShake：本次要产生震动效果的相机。
        Camera cameraToShake = Camera.main;
        if (cameraToShake == null) yield break;
        // cameraTransform：用于调整和恢复相机位置的组件。
        Transform cameraTransform = cameraToShake.transform;
        // start：这段流程的起始值。
        Vector3 start = cameraTransform.localPosition;
        // elapsed：从本次处理开始已经过去的时间。
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            // fade：随时间衰减的系数。
            float fade = 1f - Mathf.Clamp01(elapsed / duration);
            // x：当前点的横向分量。
            float x = Mathf.Sin(elapsed * 173f) * magnitude * fade;
            // y：当前点的纵向分量。
            float y = Mathf.Cos(elapsed * 137f) * magnitude * fade;
            cameraTransform.localPosition = start + new Vector3(x, y, 0f);
            yield return null;
        }
        cameraTransform.localPosition = start;
        shakeRoutine = null;
    }

    // 主要调用：ComponentPool.Get()、ComponentPool.Release()。
    IEnumerator PlayImpact(Vector3 worldPosition)
    {
        if (impactPool == null) yield break;
        // impact：本次取出的命中特效对象。
        SpriteRenderer impact = impactPool.Get(transform);
        impact.transform.position = worldPosition;
        impact.transform.localScale = Vector3.one * 0.35f;
        // elapsed：从本次处理开始已经过去的时间。
        float elapsed = 0f;
        // duration：本段表现持续的秒数。
        const float duration = 0.24f;
        while (elapsed < duration && impact != null)
        {
            elapsed += Time.unscaledDeltaTime;
            // progress：当前进度值。
            float progress = Mathf.Clamp01(elapsed / duration);
            impact.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1.25f, progress);
            impact.color = new Color(1f, 0.76f, 0.32f, 1f - progress);
            yield return null;
        }
        if (impact != null) impactPool.Release(impact);
    }

    static AudioClip CreateTone(string name, float frequency, float duration, float amplitude)
    {
        // sampleRate：音频每秒采样次数。
        const int sampleRate = 22050;
        // sampleCount：生成这段音频需要的采样点数量。
        // duration：本段表现持续的秒数。
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        // samples：写入音频片段的采样数据。
        float[] samples = new float[sampleCount];
        // i：本轮遍历的下标。
        for (int i = 0; i < sampleCount; i++)
        {
            // progress：当前进度值。
            float progress = (float)i / sampleCount;
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / sampleRate) * amplitude * (1f - progress);
        }
        // clip：准备播放的音频片段。
        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    static Sprite GetImpactSprite()
    {
        if (impactSprite != null) return impactSprite;
        // size：当前计算或使用的尺寸。
        const int size = 64;
        // texture：绘制图案使用的纹理。
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "GeneratedImpactRing";
        // center：用于计算相对位置的中心点。
        Vector2 center = Vector2.one * ((size - 1) * 0.5f);
        // y：当前点的纵向分量。
        for (int y = 0; y < size; y++)
        {
            // x：当前点的横向分量。
            for (int x = 0; x < size; x++)
            {
                // normalized：换算到统一范围后的数值。
                float normalized = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                // alpha：像素或控件的不透明度。
                float alpha = Mathf.Clamp01(1f - Mathf.Abs(normalized - 0.72f) * 12f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply();
        impactSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
        return impactSprite;
    }
}
