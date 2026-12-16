// 把技能、伤害、状态与鬼火事件转换为闪烁、震屏或音效。
using System.Collections;
using UnityEngine;
using Yys.Battle.Core;

public sealed class BattleFeedbackController : MonoBehaviour
{
    static BattleFeedbackController instance;
    static System.IDisposable damageSubscription;
    static System.IDisposable skillSubscription;
    static System.IDisposable buffSubscription;
    static System.IDisposable fireSubscription;
    AudioSource audioSource;
    AudioClip hitClip;
    AudioClip skillClip;
    Coroutine shakeRoutine;
    ComponentPool<SpriteRenderer> impactPool;
    static Sprite impactSprite;
    int showcaseHitTurn = -1;
    int showcaseHitActor = -1;
    int showcaseHitIndex;

    public static string PoolStatistics => instance?.impactPool == null
        ? "ImpactVfx: unavailable"
        : instance.impactPool.GetStatistics("ImpactVfx");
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
        GameObject templateObject = new GameObject("ImpactVfxTemplate");
        templateObject.transform.SetParent(transform, false);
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
        int showcaseSkill = BattleSkillPresentation.IsShowcaseActor(battleEvent.Actor)
            ? BattleSkillPresentation.GetShowcaseSkillIndex(battleEvent.Skill)
            : -1;
        if (showcaseSkill >= 0)
        {
            float duration = showcaseSkill == 0 ? 0.30f : 0.54f;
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
        Vector3 startScale = target.localScale;
        float elapsed = 0f;
        while (elapsed < duration && target != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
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
        Camera cameraToShake = Camera.main;
        if (cameraToShake == null) yield break;
        Transform cameraTransform = cameraToShake.transform;
        Vector3 start = cameraTransform.localPosition;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float fade = 1f - Mathf.Clamp01(elapsed / duration);
            float x = Mathf.Sin(elapsed * 173f) * magnitude * fade;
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
        SpriteRenderer impact = impactPool.Get(transform);
        impact.transform.position = worldPosition;
        impact.transform.localScale = Vector3.one * 0.35f;
        float elapsed = 0f;
        const float duration = 0.24f;
        while (elapsed < duration && impact != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            impact.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1.25f, progress);
            impact.color = new Color(1f, 0.76f, 0.32f, 1f - progress);
            yield return null;
        }
        if (impact != null) impactPool.Release(impact);
    }

    static AudioClip CreateTone(string name, float frequency, float duration, float amplitude)
    {
        const int sampleRate = 22050;
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] samples = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float progress = (float)i / sampleCount;
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / sampleRate) * amplitude * (1f - progress);
        }
        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    static Sprite GetImpactSprite()
    {
        if (impactSprite != null) return impactSprite;
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "GeneratedImpactRing";
        Vector2 center = Vector2.one * ((size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float normalized = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                float alpha = Mathf.Clamp01(1f - Mathf.Abs(normalized - 0.72f) * 12f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply();
        impactSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
        return impactSprite;
    }
}
