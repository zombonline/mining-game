using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using static ModifiedFloat;
using static PlayerStats;

public class PlayerMine : MonoBehaviour
{
    enum SwingState { Idle, Swinging, Cooldown }

    [Header("Swing")]
    [SerializeField] float swingSpeed = 400f;      
    [SerializeField] float maxStepDegrees = 3f;    
    [SerializeField] bool pierce = true;           
    [SerializeField] float originWidth = 0.2f;

    [Header("References")]
    [SerializeField] LayerMask blockSortingLayer;
    [SerializeField] Tilemap blockTilemap;
    [SerializeField] Transform aimTransform;
    [SerializeField] BlockWorld blockWorld;
    [SerializeField] Transform pickaxeHandle;

    [Header("Gizmos")]
    [SerializeField] bool drawGizmos = true;
    [SerializeField] float hitFlashDuration = 0.2f;


    public IReadOnlyCollection<Vector2Int> SwingPreview => previewCells;

    public event Action<IReadOnlyCollection<Vector2Int>> SwingPreviewChanged;

    public event Action<bool> heldStateChanged;

    // ---------------------------------------------------------------- state

    SwingState state = SwingState.Idle;
    int swingDir = 1;               
    float swingElapsedDegrees;      
    int nextSampleIndex;            
    float cooldownEndTime;
    bool held;

    readonly HashSet<Vector2Int> hitThisPass = new HashSet<Vector2Int>();
    readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[8];
    readonly List<Vector2Int> castScratch = new List<Vector2Int>();
    HashSet<Vector2Int> previewCells = new HashSet<Vector2Int>();
    HashSet<Vector2Int> previewScratch = new HashSet<Vector2Int>();
    ContactFilter2D filter;

    struct HitFlash { public Vector3 pos; public float time; }
    readonly List<HitFlash> recentHits = new List<HitFlash>();


    void Awake()
    {
        filter = new ContactFilter2D { useLayerMask = true, layerMask = blockSortingLayer, useTriggers = false };
    }

    void Start()
    {
        var penalty = SceneContext.Player.Stats.GetStat(StatKey.MoveSpeed)
            .AddModifier("Mining", 1f, ModifierType.Percent, source: SceneContext.Player.Stats.GetStat(StatKey.MoveSpeedMining));
        penalty.SetActive(false);
        heldStateChanged += penalty.SetActive;
    }

    void Update()
    {
        var heldThisFrame = Keyboard.current.spaceKey.isPressed;
        if (held != heldThisFrame)
            heldStateChanged?.Invoke(heldThisFrame);
        held = heldThisFrame;

        switch (state)
        {
            case SwingState.Idle:
                if (held) BeginSwing();
                break;

            case SwingState.Swinging:
                AdvanceSwing(Time.deltaTime);   
                break;

            case SwingState.Cooldown:
                if (Time.time >= cooldownEndTime)
                {
                    state = SwingState.Idle;
                    if (held) BeginSwing();     
                }
                break;
        }
    }


    void LateUpdate()
    {
        RefreshPreview();
    }

    float HalfArc => SceneContext.Player.Stats.GetStat(StatKey.PickaxeSwingArc).Value * 0.5f;
    float Reach => SceneContext.Player.Stats.GetStat(StatKey.PickaxeReach).Value;

    int SampleCount(float half) =>
        Mathf.Max(2, Mathf.CeilToInt(half * 2f / Mathf.Max(0.01f, maxStepDegrees)) + 1);

    static float SampleAngle(int i, int count, float half, int dir) =>
        Mathf.Lerp(-half * dir, half * dir, i / (float)(count - 1));

    float OriginOffsetAt(float angle, float half) =>
        half > 0f ? (angle / half) * -originWidth * 0.5f : 0f;

    Vector2 DirFromOffset(float angleOffset) =>
        Quaternion.AngleAxis(angleOffset, Vector3.forward) * aimTransform.up;

    Vector2 OriginAt(float angle, float half) =>
        (Vector2)transform.position + (Vector2)(aimTransform.right * OriginOffsetAt(angle, half));


    void RaycastCells(float angle, float half, ICollection<Vector2Int> into)
    {
        Vector2 dir = DirFromOffset(angle);
        Vector2 origin = OriginAt(angle, half);
        int count = Physics2D.Raycast(origin, dir, filter, hitBuffer, Reach);

        for (int i = 0; i < count; i++)
        {
            var hit = hitBuffer[i];
            Vector3 inside = hit.point - hit.normal * 0.01f;
            into.Add((Vector2Int)blockTilemap.WorldToCell(inside));

            if (!pierce) break;
        }
    }


    void RefreshPreview()
    {
        previewScratch.Clear();

        float half = HalfArc;
        int count = SampleCount(half);


        for (int i = 0; i < count; i++)
        {
            castScratch.Clear();
            RaycastCells(SampleAngle(i, count, half, swingDir), half, castScratch);

            foreach (var cell in castScratch)
            {
                previewScratch.Add(cell);
            }
        }

        if (previewScratch.SetEquals(previewCells)) return;

        (previewCells, previewScratch) = (previewScratch, previewCells);
        SwingPreviewChanged?.Invoke(previewCells);
    }


    void BeginSwing()
    {
        state = SwingState.Swinging;
        swingElapsedDegrees = 0f;
        nextSampleIndex = 0;
        hitThisPass.Clear();

        AdvanceSwing(0f);   
    }

    void AdvanceSwing(float dt)
    {
        float half = HalfArc;
        float arc = half * 2f;
        int count = SampleCount(half);

        swingElapsedDegrees = Mathf.Min(swingElapsedDegrees + swingSpeed * dt, arc);
        float progress = arc > 0f ? swingElapsedDegrees / arc : 1f;
        bool finished = progress >= 1f;

        int lastIndex = finished ? count - 1 : Mathf.FloorToInt(progress * (count - 1));
        for (; nextSampleIndex <= lastIndex; nextSampleIndex++)
            CastSample(SampleAngle(nextSampleIndex, count, half, swingDir), half);

        float visualAngle = Mathf.Lerp(-half * swingDir, half * swingDir, progress);
        PositionHandle(visualAngle, half);

        if (finished)
        {
            swingDir = -swingDir;   // next swing goes the other way
            state = SwingState.Cooldown;
            cooldownEndTime = Time.time + SceneContext.Player.Stats.GetStat(StatKey.PickaxeCooldown).Value;
        }
    }

    void CastSample(float angle, float half)
    {
        castScratch.Clear();
        RaycastCells(angle, half, castScratch);

        foreach (var cell in castScratch)
        {
            if (!hitThisPass.Add(cell)) continue;

            blockWorld.Hit(cell, SceneContext.Player.Stats.GetStat(StatKey.PickaxeDamage).Value);
#if UNITY_EDITOR
            recentHits.RemoveAll(h => Time.time - h.time > hitFlashDuration);
            recentHits.Add(new HitFlash
            {
                pos = blockTilemap.GetCellCenterWorld((Vector3Int)cell),
                time = Time.time
            });
#endif
        }
    }

    void PositionHandle(float angle, float half)
    {
        Vector2 dir = DirFromOffset(angle);
        pickaxeHandle.position = OriginAt(angle, half);
        float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        pickaxeHandle.rotation = Quaternion.Euler(0f, 0f, deg - 90f);
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (!drawGizmos || aimTransform == null) return;

        Vector3 origin = transform.position;
        float half = HalfArc;
        float reach = Reach;

        Gizmos.color = new Color(1f, 1f, 1f, 0.35f);
        Vector3 prev = origin + (Vector3)(DirFromOffset(-half) * reach);
        Vector3 originLeft = origin + (aimTransform.right * -originWidth / 2);
        Vector3 originRight = origin + (aimTransform.right * originWidth / 2);
        Gizmos.DrawLine(originLeft, originRight);
        Gizmos.DrawLine(originRight, prev);

        const int segments = 24;
        for (int i = 1; i <= segments; i++)
        {
            float a = Mathf.Lerp(-half, half, i / (float)segments);
            Vector3 next = origin + (Vector3)(DirFromOffset(a) * reach);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
        Gizmos.DrawLine(originLeft, prev);

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, origin + aimTransform.up * reach);

        if (!Application.isPlaying) return;

        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.8f);
        foreach (var cell in previewCells)
            Gizmos.DrawWireCube(blockTilemap.GetCellCenterWorld((Vector3Int)cell), blockTilemap.cellSize * 0.8f);

        foreach (var h in recentHits)
        {
            float t = (Time.time - h.time) / hitFlashDuration;
            if (t > 1f) continue;
            Gizmos.color = new Color(1f, 0.6f, 0f, 1f - t);
            Gizmos.DrawWireCube(h.pos, blockTilemap.cellSize * 0.95f);
        }
    }
#endif
}
