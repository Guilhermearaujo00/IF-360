// Assets/Scripts/Debug/NPCBuildForensicTelemetry.cs
//
// Telemetria temporária para descobrir por que as pernas dos NPCs deformam só no .exe.
// - Sobe sozinho (RuntimeInitializeOnLoadMethod), não precisa colocar em cena.
// - Só roda em Development Build e no Editor (Debug.isDebugBuild).
// - Ao carregar a cena "Campus", registra no log os frames 1, 10, 120 e 600.
// - Todas as linhas começam com [FORENSE] para dar grep no Player.log / Editor.log.
// - Rode o MESMO script no Editor (Play Mode) e na build e compare os números.
//
// Remova o arquivo depois do diagnóstico.

using System;
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public class NPCBuildForensicTelemetry : MonoBehaviour
{
    const string TargetScene = "Campus";
    const string NpcPrefix = "NPC_";
    static readonly int[] CaptureFrames = { 1, 10, 120, 600 };

    // Ajuste para os nomes reais dos estados dos controllers (só para traduzir o hash em nome).
    static readonly string[] KnownStateNames = { "Idle", "Neutro", "Waving" };

    static readonly HumanBodyBones[] Bones =
    {
        HumanBodyBones.Hips,
        HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes,
        HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes
    };

    static string Inv(FormattableString s) { return s.ToString(CultureInfo.InvariantCulture); }
    static string V(Vector3 v) { return Inv($"({v.x:F3}, {v.y:F3}, {v.z:F3})"); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (!Debug.isDebugBuild) return;
        var go = new GameObject("~NPCBuildForensicTelemetry");
        DontDestroyOnLoad(go);
        go.AddComponent<NPCBuildForensicTelemetry>();
    }

    void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (SceneManager.GetActiveScene().name == TargetScene)
            StartCoroutine(CaptureRoutine());
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != TargetScene) return;
        StopAllCoroutines();
        StartCoroutine(CaptureRoutine());
    }

    IEnumerator CaptureRoutine()
    {
        int frame = 0, next = 0;
        while (next < CaptureFrames.Length)
        {
            yield return null;
            frame++;
            if (frame >= CaptureFrames[next])
            {
                Dump(CaptureFrames[next]);
                next++;
            }
        }
    }

    void Dump(int frame)
    {
        try
        {
            if (frame == CaptureFrames[0]) DumpEnvironment();

            int count = 0;
            foreach (var a in FindObjectsByType<Animator>(FindObjectsInactive.Include))
            {
                if (!a.name.StartsWith(NpcPrefix, StringComparison.Ordinal)) continue;
                count++;
                DumpNpc(frame, a);
            }
            Debug.Log(Inv($"[FORENSE] Frame {frame}: {count} NPCs inspecionados (t={Time.realtimeSinceStartup:F2}s)"));
        }
        catch (Exception e)
        {
            Debug.LogError("[FORENSE] falha na telemetria: " + e);
        }
    }

    static void DumpEnvironment()
    {
        var rp = GraphicsSettings.currentRenderPipeline;
        int q = QualitySettings.GetQualityLevel();
        Debug.Log(Inv($"[FORENSE] ENV unity={Application.unityVersion} platform={Application.platform} editor={Application.isEditor} dev={Debug.isDebugBuild} gfx={SystemInfo.graphicsDeviceType} gpu='{SystemInfo.graphicsDeviceName}' compute={SystemInfo.supportsComputeShaders} pipeline='{(rp != null ? rp.name : "Built-in")}' quality='{QualitySettings.names[q]}'#{q} skinWeights={QualitySettings.skinWeights} colorSpace={QualitySettings.activeColorSpace} timeScale={Time.timeScale:F2} fixedDt={Time.fixedDeltaTime:F4} targetFps={Application.targetFrameRate}"));
    }

    static string StateName(int hash)
    {
        foreach (var n in KnownStateNames)
            if (Animator.StringToHash(n) == hash) return n;
        return "?";
    }

    static void DumpNpc(int frame, Animator a)
    {
        var sb = new StringBuilder(2048);
        sb.AppendLine(Inv($"[FORENSE] F{frame} NPC={a.name} pos={V(a.transform.position)} scale={V(a.transform.lossyScale)}"));

        // ---------- Animator ----------
        var ctrl = a.runtimeAnimatorController;
        var av = a.avatar;
        sb.AppendLine(Inv($"  Animator: enabled={a.enabled} init={a.isInitialized} human={a.isHuman} boundPlayables={a.hasBoundPlayables} speed={a.speed:F2} cull={a.cullingMode} update={a.updateMode} rootMotion={a.applyRootMotion} hierarchy={a.hasTransformHierarchy} layers={a.layerCount}"));
        sb.AppendLine(Inv($"  Controller='{(ctrl != null ? ctrl.name : "NULL")}' Avatar='{(av != null ? av.name : "NULL")}' avValid={(av != null && av.isValid)} avHuman={(av != null && av.isHuman)}"));

        if (frame == CaptureFrames[0] && ctrl != null)
        {
            var clips = ctrl.animationClips;
            sb.AppendLine(Inv($"  Controller clips ({clips.Length}):"));
            foreach (var c in clips)
                sb.AppendLine(Inv($"    '{(c != null ? c.name : "NULL")}' legacy={(c != null && c.legacy)} humanMotion={(c != null && c.humanMotion)} len={(c != null ? c.length : 0f):F2} loop={(c != null && c.isLooping)}"));

            var ps = a.parameters;
            var psb = new StringBuilder();
            foreach (var p in ps) psb.Append(p.name).Append(':').Append(p.type).Append(' ');
            sb.AppendLine("  Parameters: " + psb);
        }

        if (a.isInitialized && ctrl != null)
        {
            for (int l = 0; l < a.layerCount; l++)
            {
                var st = a.GetCurrentAnimatorStateInfo(l);
                sb.AppendLine(Inv($"  Layer{l} '{a.GetLayerName(l)}' w={a.GetLayerWeight(l):F2} state={StateName(st.shortNameHash)}#{st.shortNameHash} norm={st.normalizedTime:F3} len={st.length:F3} speed={st.speed:F2} inTransition={a.IsInTransition(l)}"));
                var infos = a.GetCurrentAnimatorClipInfo(l);
                sb.AppendLine(Inv($"    activeClips={infos.Length}"));
                foreach (var ci in infos)
                {
                    var c = ci.clip;
                    sb.AppendLine(Inv($"    clip='{(c != null ? c.name : "NULL")}' w={ci.weight:F2} legacy={(c != null && c.legacy)} humanMotion={(c != null && c.humanMotion)}"));
                }
            }
        }

        // ---------- Ossos ----------
        if (a.isHuman)
        {
            foreach (var hb in Bones)
            {
                var t = a.GetBoneTransform(hb);
                if (t == null) { sb.AppendLine(Inv($"  Bone {hb}: NULL no Avatar")); continue; }
                sb.AppendLine(Inv($"  Bone {hb} ('{t.name}'): lpos={V(t.localPosition)} leuler={V(t.localEulerAngles)} lscale={V(t.localScale)} lossy={V(t.lossyScale)}"));
            }
        }
        else
        {
            sb.AppendLine("  (Animator não é humanoide: ossos não listados)");
        }

        // ---------- SkinnedMeshRenderer ----------
        foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            DumpSkinning(sb, a, smr);

        Debug.Log(sb.ToString());
    }

    static void DumpSkinning(StringBuilder sb, Animator a, SkinnedMeshRenderer smr)
    {
        var mesh = smr.sharedMesh;
        if (mesh == null) { sb.AppendLine(Inv($"  SMR '{smr.name}': sharedMesh=NULL")); return; }

        var bones = smr.bones;
        var bind = mesh.bindposes;
        int nullBones = 0;
        foreach (var b in bones) if (b == null) nullBones++;

        sb.AppendLine(Inv($"  SMR '{smr.name}': mesh='{mesh.name}' verts={mesh.vertexCount} readable={mesh.isReadable} bones={bones.Length} nullBones={nullBones} bindposes={bind.Length} quality={smr.quality} offscreen={smr.updateWhenOffscreen} rootBone='{(smr.rootBone != null ? smr.rootBone.name : "NULL")}'"));
        sb.AppendLine(Inv($"    localBounds size={V(smr.localBounds.size)} center={V(smr.localBounds.center)} | worldBounds size={V(smr.bounds.size)}"));

        foreach (var m in smr.sharedMaterials)
        {
            if (m == null) { sb.AppendLine("    material=NULL"); continue; }
            var sh = m.shader;
            sb.AppendLine(Inv($"    material='{m.name}' shader='{(sh != null ? sh.name : "NULL")}' supported={(sh != null && sh.isSupported)}"));
        }

        if (bones.Length != bind.Length || bones.Length == 0)
        {
            sb.AppendLine("    !! bones.Length != bindposes.Length (ou vazio)");
            return;
        }

        // Determinante das bindposes e da "matriz de skinning" relativa ao SMR.
        // delta = smr.worldToLocal * bone.localToWorld * bindpose  (≈ rígida => det ≈ 1)
        Matrix4x4 w2l = smr.transform.worldToLocalMatrix;
        float minBind = float.MaxValue, maxBind = float.MinValue;
        int negBind = 0, badDelta = 0;
        var bad = new StringBuilder();
        for (int i = 0; i < bones.Length; i++)
        {
            float db = bind[i].determinant;
            if (db < minBind) minBind = db;
            if (db > maxBind) maxBind = db;
            if (db <= 0f) negBind++;
            if (bones[i] == null) continue;
            float dd = (w2l * bones[i].localToWorldMatrix * bind[i]).determinant;
            if (float.IsNaN(dd) || Mathf.Abs(dd - 1f) > 0.05f)
            {
                badDelta++;
                if (badDelta <= 10) bad.Append(bones[i].name).Append('(').Append(dd.ToString("F3", CultureInfo.InvariantCulture)).Append(") ");
            }
        }
        sb.AppendLine(Inv($"    bindpose det: min={minBind:F6} max={maxBind:F6} nonPositive={negBind} | skinDelta det!=1: {badDelta} {bad}"));

        if (a.isHuman)
        {
            var pairs = new[]
            {
                (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg),
                (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg),
                (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot)
            };
            foreach (var pr in pairs)
            {
                var tp = a.GetBoneTransform(pr.Item1);
                var tc = a.GetBoneTransform(pr.Item2);
                if (tp == null || tc == null) continue;
                int ip = Array.IndexOf(bones, tp), ic = Array.IndexOf(bones, tc);
                if (ip < 0 || ic < 0)
                {
                    sb.AppendLine(Inv($"    leg {pr.Item1}->{pr.Item2}: osso FORA de smr.bones (ip={ip}, ic={ic})"));
                    continue;
                }
                Vector3 bp = bind[ip].inverse.GetColumn(3);
                Vector3 bc = bind[ic].inverse.GetColumn(3);
                float bindLen = Vector3.Distance(bp, bc);
                float runLen = Vector3.Distance(w2l.MultiplyPoint3x4(tp.position), w2l.MultiplyPoint3x4(tc.position));
                float ratio = bindLen > 1e-6f ? runLen / bindLen : float.NaN;
                float ddp = (w2l * tp.localToWorldMatrix * bind[ip]).determinant;
                sb.AppendLine(Inv($"    leg {pr.Item1}->{pr.Item2}: bindLen={bindLen:F4} runtimeLen={runLen:F4} ratio={ratio:F3} skinDet(parent)={ddp:F3}"));
            }
        }

        DumpBaked(sb, smr);
    }

    static void DumpBaked(StringBuilder sb, SkinnedMeshRenderer smr)
    {
        if (!smr.sharedMesh.isReadable) { sb.AppendLine("    BAKED: malha não legível"); return; }
        var baked = new Mesh();
        try
        {
            smr.BakeMesh(baked, true);
            var vs = baked.vertices;
            int nanInf = 0;
            float maxAbs = 0f;
            foreach (var v in vs)
            {
                if (float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
                    float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z)) { nanInf++; continue; }
                maxAbs = Mathf.Max(maxAbs, Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
            }
            sb.AppendLine(Inv($"    BAKED: verts={vs.Length} bounds.size={V(baked.bounds.size)} bounds.center={V(baked.bounds.center)} maxAbsCoord={maxAbs:F3} nanOrInf={nanInf}"));
        }
        catch (Exception e)
        {
            sb.AppendLine("    BAKED: falhou: " + e.Message);
        }
        finally
        {
            UnityEngine.Object.Destroy(baked);
        }
    }
}
