using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drop this on any bone. Every bone below it in the hierarchy gets spring/jiggle physics.
/// Works on top of Animator animation (it adds secondary motion after the animation is applied).
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(10000)]
public class JiggleBones : MonoBehaviour
{
    [Header("Scope")]
    [Tooltip("If true, this bone itself also rotates (it still stays fixed in position). If false, only its children jiggle.")]
    public bool includeRoot = true;

    [Tooltip("Bones (and everything below them) that should NOT jiggle.")]
    public List<Transform> ignoredBones = new List<Transform>();

    [Tooltip("Optional virtual tip for the last bone of a chain, in that bone's local space. " +
             "Lets the final bone rotate too (e.g. (0, 0.1, 0)). Leave at zero to disable.")]
    public Vector3 endBoneOffset = Vector3.zero;

    [Header("Motion")]
    [Range(0f, 1f)] [Tooltip("How quickly motion is lost. Higher = settles faster.")]
    public float damping = 0.12f;

    [Range(0f, 1f)] [Tooltip("How strongly bones are pulled back to their animated pose. Higher = snappier.")]
    public float elasticity = 0.15f;

    [Range(0f, 1f)] [Tooltip("How far bones may stray from their rest pose. 1 = rigid, 0 = very loose.")]
    public float stiffness = 0.2f;

    [Range(0f, 1f)] [Tooltip("How much bones lag behind when this object moves. 0 = no lag, 1 = max lag.")]
    public float inertia = 0.7f;

    [Header("Forces")]
    public Vector3 gravity = Vector3.zero;
    [Tooltip("Constant extra force, e.g. wind (world space).")]
    public Vector3 force = Vector3.zero;

    [Header("Misc")]
    [Tooltip("If the root moves further than this in one frame, the simulation resets (teleport handling).")]
    public float teleportDistance = 5f;

    class Particle
    {
        public Transform t;                 // null for virtual end particle
        public int parent = -1;
        public int firstChild = -1;
        public Vector3 pos, oldPos, vel;
        public Vector3 initLocalPos;
        public Quaternion initLocalRot = Quaternion.identity;
        public Quaternion lastLocalRot = Quaternion.identity;
        public Quaternion baseRot = Quaternion.identity; // rotation before this bone aims at its child
        public Quaternion rot = Quaternion.identity;     // final rotation after aiming
    }

    readonly List<Particle> particles = new List<Particle>();
    Vector3 lastRootPos;

    void OnEnable()
    {
        Rebuild();
    }

    void OnDisable()
    {
        RestorePose();
    }

    [ContextMenu("Rebuild")]
    public void Rebuild()
    {
        RestorePose();
        particles.Clear();

        if (includeRoot)
        {
            AddRecursive(transform, -1);
        }
        else
        {
            foreach (Transform child in transform)
                if (!IsIgnored(child)) AddRecursive(child, -1);
        }

        lastRootPos = transform.position;
    }

    void RestorePose()
    {
        for (int i = 0; i < particles.Count; i++)
        {
            var p = particles[i];
            if (p.t != null) p.t.localRotation = p.initLocalRot;
        }
    }

    bool IsIgnored(Transform t)
    {
        return ignoredBones != null && ignoredBones.Contains(t);
    }

    int AddRecursive(Transform t, int parent)
    {
        var p = new Particle
        {
            t = t,
            parent = parent,
            initLocalPos = t.localPosition,
            initLocalRot = t.localRotation,
            lastLocalRot = t.localRotation,
            pos = t.position,
            oldPos = t.position,
            baseRot = t.rotation,
            rot = t.rotation
        };

        int idx = particles.Count;
        particles.Add(p);
        if (parent >= 0 && particles[parent].firstChild < 0)
            particles[parent].firstChild = idx;

        bool hasChild = false;
        foreach (Transform child in t)
        {
            if (IsIgnored(child)) continue;
            hasChild = true;
            AddRecursive(child, idx);
        }

        if (!hasChild && endBoneOffset != Vector3.zero)
        {
            var tip = new Particle
            {
                t = null,
                parent = idx,
                initLocalPos = endBoneOffset,
                pos = t.TransformPoint(endBoneOffset),
                oldPos = t.TransformPoint(endBoneOffset)
            };
            int tipIdx = particles.Count;
            particles.Add(tip);
            p.firstChild = tipIdx;
        }

        return idx;
    }

    void LateUpdate()
    {
        if (particles.Count == 0) return;

        float dt = Mathf.Min(Time.deltaTime, 1f / 20f);
        if (dt <= 1e-5f) return;

        // 1) If the animator (or anything else) didn't touch a bone this frame,
        //    put it back to its original pose so our own rotation doesn't accumulate.
        for (int i = 0; i < particles.Count; i++)
        {
            var p = particles[i];
            if (p.t == null) continue;
            if (Quaternion.Dot(p.t.localRotation, p.lastLocalRot) > 0.999999f)
                p.t.localRotation = p.initLocalRot;
        }

        Vector3 rootMove = transform.position - lastRootPos;
        lastRootPos = transform.position;
        if (rootMove.sqrMagnitude > teleportDistance * teleportDistance)
        {
            ResetSimulation();
            rootMove = Vector3.zero;
        }

        float dampFactor = Mathf.Pow(1f - damping, dt * 60f);
        float springT = 1f - Mathf.Pow(1f - elasticity, dt * 60f);
        Vector3 accel = gravity + force;

        // 2) Simulate (parents are always processed before children)
        for (int i = 0; i < particles.Count; i++)
        {
            var p = particles[i];

            if (p.parent < 0)
            {
                // Anchor: follows the animation exactly
                p.pos = p.t.position;
                p.oldPos = p.pos;
                p.vel = Vector3.zero;
                p.baseRot = p.t.rotation;
                p.rot = p.baseRot;
                continue;
            }

            var par = particles[p.parent];
            Vector3 off = Vector3.Scale(p.initLocalPos, par.t.lossyScale);
            float len = off.magnitude;

            if (len < 1e-6f)
            {
                p.pos = par.pos;
                p.oldPos = p.pos;
                p.baseRot = par.rot * (p.t != null ? p.t.localRotation : Quaternion.identity);
                p.rot = p.baseRot;
                continue;
            }

            Vector3 rest = par.pos + par.baseRot * off;

            // Inertia: how much of the root's movement the bone follows right away
            p.pos += rootMove * (1f - inertia);
            p.oldPos = p.pos;

            // Integrate
            p.vel *= dampFactor;
            p.vel += accel * dt;
            p.pos += p.vel * dt;

            // Spring back toward the animated pose
            p.pos += (rest - p.pos) * springT;

            // Stiffness: limit how far from rest the bone can go
            float maxDist = len * (1f - stiffness) * 2f;
            Vector3 d = p.pos - rest;
            if (d.sqrMagnitude > maxDist * maxDist)
                p.pos = rest + d.normalized * maxDist;

            // Keep bone length constant
            Vector3 dir = p.pos - par.pos;
            if (dir.sqrMagnitude < 1e-12f) dir = rest - par.pos;
            p.pos = par.pos + dir.normalized * len;

            p.vel = (p.pos - p.oldPos) / dt;

            // Rotate the parent so it points at this particle (first child only)
            if (par.firstChild == i)
            {
                Vector3 from = par.baseRot * off;
                Vector3 to = p.pos - par.pos;
                par.rot = Quaternion.FromToRotation(from, to) * par.baseRot;
            }

            p.baseRot = par.rot * (p.t != null ? p.t.localRotation : Quaternion.identity);
            p.rot = p.baseRot;
        }

        // 3) Apply rotations (parents first)
        for (int i = 0; i < particles.Count; i++)
        {
            var p = particles[i];
            if (p.t == null) continue;
            p.t.rotation = p.rot;
            p.lastLocalRot = p.t.localRotation;
        }
    }

    void ResetSimulation()
    {
        for (int i = 0; i < particles.Count; i++)
        {
            var p = particles[i];
            if (p.t != null) p.pos = p.t.position;
            else if (p.parent >= 0 && particles[p.parent].t != null)
                p.pos = particles[p.parent].t.TransformPoint(p.initLocalPos);
            p.oldPos = p.pos;
            p.vel = Vector3.zero;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 1f);
        if (includeRoot) DrawBones(transform);
        else foreach (Transform c in transform) if (!IsIgnored(c)) DrawBones(c);
    }

    void DrawBones(Transform t)
    {
        Gizmos.DrawWireSphere(t.position, 0.01f);
        bool hasChild = false;
        foreach (Transform c in t)
        {
            if (IsIgnored(c)) continue;
            hasChild = true;
            Gizmos.DrawLine(t.position, c.position);
            DrawBones(c);
        }
        if (!hasChild && endBoneOffset != Vector3.zero)
            Gizmos.DrawLine(t.position, t.TransformPoint(endBoneOffset));
    }
}
