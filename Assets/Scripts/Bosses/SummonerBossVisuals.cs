using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class SummonerBossVisuals : MonoBehaviour
{
    private enum VisualState
    {
        Idle,
        Walk,
        Attack,
        Summon,
        Death
    }

    [Header("Setup")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private string resourcesRoot = "Bosses/TheSummoner";

    [Header("FPS")]
    [SerializeField] private float idleFps = 8f;
    [SerializeField] private float walkFps = 10f;
    [SerializeField] private float attackFps = 14f;
    [SerializeField] private float summonFps = 12f;
    [SerializeField] private float deathFps = 10f;

    private readonly Dictionary<VisualState, Sprite[]> clips = new();
    private VisualState currentState;
    private float frameTimer;
    private int frameIndex;
    private bool looping = true;
    private bool loaded;
    private Vector3 initialScale = Vector3.one;

    public float AttackDuration => GetClipDuration(VisualState.Attack, attackFps);
    public float SummonDuration => GetClipDuration(VisualState.Summon, summonFps);
    public float DeathDuration => GetClipDuration(VisualState.Death, deathFps);

    private void Awake()
    {
        EnsureSetup();
        LoadClips();
        PlayIdle(true);
    }

    private void OnEnable()
    {
        EnsureSetup();
        LoadClips();

        if (!Application.isPlaying)
            ApplyPreviewSprite();
    }

    private void OnValidate()
    {
        EnsureSetup();
        loaded = false;
        clips.Clear();
        LoadClips();

        if (!Application.isPlaying)
            ApplyPreviewSprite();
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            ApplyPreviewSprite();
            return;
        }

        if (!loaded || spriteRenderer == null)
            return;

        Sprite[] currentClip = GetClip(currentState);
        if (currentClip == null || currentClip.Length <= 1)
            return;

        frameTimer += Time.deltaTime;
        float fps = Mathf.Max(0.01f, GetFps(currentState));
        float frameDuration = 1f / fps;

        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex++;

            if (frameIndex >= currentClip.Length)
            {
                if (looping)
                    frameIndex = 0;
                else
                    frameIndex = currentClip.Length - 1;
            }
        }

        spriteRenderer.sprite = currentClip[frameIndex];
    }

    public void PlayIdle(bool force = false) => SetState(VisualState.Idle, true, force);
    public void PlayWalk(bool force = false) => SetState(VisualState.Walk, true, force);
    public void PlayAttack(bool force = false) => SetState(VisualState.Attack, false, force);
    public void PlaySummon(bool force = false) => SetState(VisualState.Summon, false, force);
    public void PlayDeath(bool force = false) => SetState(VisualState.Death, false, force);

    public void SetFacing(bool facingRight)
    {
        if (spriteRenderer == null)
            return;

        Vector3 scale = initialScale;
        scale.x = facingRight ? Mathf.Abs(initialScale.x) : -Mathf.Abs(initialScale.x);
        spriteRenderer.transform.localScale = scale;
    }

    public bool IsNonLoopingAnimationFinished()
    {
        Sprite[] currentClip = GetClip(currentState);
        return !looping && currentClip != null && currentClip.Length > 0 && frameIndex >= currentClip.Length - 1;
    }

    private void SetState(VisualState state, bool shouldLoop, bool force)
    {
        if (!loaded)
            LoadClips();

        if (!force && currentState == state && looping == shouldLoop)
            return;

        currentState = state;
        looping = shouldLoop;
        frameIndex = 0;
        frameTimer = 0f;

        Sprite[] clip = GetClip(currentState);
        if (spriteRenderer != null && clip != null && clip.Length > 0)
            spriteRenderer.sprite = clip[0];
    }

    private void LoadClips()
    {
        if (loaded)
            return;

        clips[VisualState.Idle] = Resources.LoadAll<Sprite>($"{resourcesRoot}/idle");
        clips[VisualState.Walk] = Resources.LoadAll<Sprite>($"{resourcesRoot}/walk");
        clips[VisualState.Attack] = Resources.LoadAll<Sprite>($"{resourcesRoot}/attack");
        clips[VisualState.Summon] = Resources.LoadAll<Sprite>($"{resourcesRoot}/summon");
        clips[VisualState.Death] = Resources.LoadAll<Sprite>($"{resourcesRoot}/death");

        loaded = true;
    }

    private void EnsureSetup()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            initialScale = spriteRenderer.transform.localScale;
    }

    private void ApplyPreviewSprite()
    {
        if (spriteRenderer == null)
            return;

        Sprite[] idleClip = GetClip(VisualState.Idle);
        if (idleClip != null && idleClip.Length > 0)
            spriteRenderer.sprite = idleClip[0];
    }

    private Sprite[] GetClip(VisualState state)
    {
        clips.TryGetValue(state, out Sprite[] clip);
        return clip;
    }

    private float GetFps(VisualState state)
    {
        return state switch
        {
            VisualState.Walk => walkFps,
            VisualState.Attack => attackFps,
            VisualState.Summon => summonFps,
            VisualState.Death => deathFps,
            _ => idleFps,
        };
    }

    private float GetClipDuration(VisualState state, float fps)
    {
        Sprite[] clip = GetClip(state);
        if (clip == null || clip.Length == 0)
            return 0f;

        return clip.Length / Mathf.Max(0.01f, fps);
    }
}
