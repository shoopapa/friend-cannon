// The contract between the cannon (Core.cs) and a level + boss (StageN.cs).
using System; using System.Collections.Generic; using System.Linq; using UnityEngine;

/// One level and its boss. Found by class name: Stage1 .. Stage5. Everything except Kinds() runs on the host only.
public abstract class Stage {
    public float waterY = -6;                    // below this a person has "missed": splash, and the rope hauls them home
    public string splash = "#9fb4ba";            // colour of the splash (water, snow, dust, cloud)
    public bool won; float wonAt; internal float began;
    public static int N => Core.Active;                              // difficulty: number of players who are actually doing something
    /// Everyone, once at start: Kit.Kind(...), Kit.OnFx(...), Sfx.Make(...). Prefix kind names with "s2_" etc.
    public virtual void Kinds() { }
    /// Kit.Env, scenery, deck, cannon (Core.Cannon(pos)), items (Core.Item), boss. Reset ALL your fields here (levels are replayed).
    public abstract void Load();
    public virtual void Tick(float dt) { }
    /// A fired thing hit something solid. what = "friend" or an item name. f = the flying person or null. target = what was hit.
    public virtual void Hit(string what, Flyer f, Ent item, Ent target, Vector3 at, float speed) { }
    // --- for the bot, so a level can be proven winnable ---
    // --- what the group is told (Core turns it into Kit.Goal) ---
    /// What to do now at the boss, and the thing to do it to. Changes with every step.
    public virtual (string text, Ent at) Aim() => ("", null);
    /// Why the item BotItem() asks for is needed ("The anvil breaks the glass of the lamp"), and where it goes ("the lamp").
    public virtual (string why, string where) Load(string item) => ("", "");
    /// What an item is good for on this level, for the tip when you look at it.
    public virtual string UseOf(string item) => "";
    public virtual string BotItem() => null;                         // item it should load next to itself (null = just a friend)
    public virtual bool BotReady(float secs) => true;               // is it a good moment to ARRIVE, secs from now? (open mouth, no guard)
    /// The crew failed to save someone the boss had caught: it wins something back.
    public virtual void Slip() { }
    public virtual string Pest => null;                              // the animal that spoils things on this deck
    public virtual Vector3 BotAim(float secs) => new Vector3(0, 5, 50); // where the thing to hit will be, secs from now
    /// Call once when the boss is beaten. secs of ending, then the next level.
    public void Win(float secs = 9) { if (won) return; won = true; wonAt = Time.time + secs; Debug.Log("BOSS BEATEN level " + Kit.level + " at " + (Time.time - began).ToString("0") + "s, crew " + N + ", knocked down " + Core.hurts + ", thrown " + Core.throws + ", caught " + Core.catches + ", gun wrecked " + Core.wrecks); }
    /// Keep a kinematic ent (a grip, a button) on a giant's bone. Call each Tick. off is in the bone owner's facing (rig.transform axes), metres.
    public static void Stick(Ent e, Rig rig, string bone, Vector3 off = default, Vector3 rot = default) { if (!e || e.gone || !rig) return; var b = rig.Bone(bone); if (b) Kit.MoveTo(e, b.position + rig.transform.rotation * off, rig.transform.rotation * Quaternion.Euler(rot)); }
    /// Velocity that lobs a normal (gravity 20) body from a to b in secs.
    public static Vector3 Lob(Vector3 a, Vector3 b, float secs) => (b - a) / secs + Vector3.up * 10 * secs;
    public virtual bool BotJump(Player p) => false;                 // is something about to hit that a jump clears?
    public virtual string State => "";
    float logAt; internal void After() { if (Kit.Test && won && Time.time > wonAt - 5 && Array.IndexOf(Environment.GetCommandLineArgs(), "-once") >= 0) Application.Quit(); if (Kit.Test && Time.time > logAt) { logAt = Time.time + 8; Debug.Log("  L" + Kit.level + " " + (Time.time - began).ToString("0") + "s " + State + " shots " + Core.shots + " down " + Core.hurts + " thrown " + Core.throws + " caught " + Core.catches + " wrecks " + Core.wrecks + " snuffed " + Core.snuffs + " | " + string.Join(" ", Core.All.Select(f => f.mode + (f.p.up ? "" : "*") + (f.p.hold ? "+" + f.p.hold.Str("m") : f.heave ? "@" + f.heave.kind : "")))); } if (won && Time.time > wonAt) { won = false; Kit.Next(Kit.level % 5 + 1); } }
}
/// Put on ent.tag. A place where flying people latch on, and/or a zone that reacts to anything fired into it.
public class Grip {
    public bool on = true; public float r = 2.5f;                    // catch radius in metres (be generous: 2.5 - 4)
    public Vector3 at;                                               // offset in the ent's own space
    public float need = 1.6f;                                        // seconds of hanging on and pulling (several people add up)
    public float work;                                               // progress so far, seconds
    public float shakeAt, shakeEvery = 3; public bool tell;          // it shudders (tell), then bucks: whoever is still pulling is thrown or caught
    public Action<Flyer> latch, done;                                // someone grabbed on / the job is finished (they're reeled home after done, unless you change f)
    public Action<Flyer, float> pull;                                // each tick while working; float = 0..1 progress
    /// Set this instead of done for a mouth/funnel/lamp: called once per fired person ("friend") or item ("anvil") that enters. Return true if it was swallowed/used up.
    public Func<string, Flyer, Ent, bool> enter;
    public bool person => enter == null;
}
public enum Mode { Deck, Barrel, Fly, Cling, Reel }
public class Flyer {
    public float awake = -99, seenYaw;
    public Player p; public Mode mode; public float t; public string gear = null; public Ent gearEnt; public Ent grip; public int rope; public bool hit; public float spin; public Ent heave; public Vector3 pin; public HashSet<Ent> seen = new HashSet<Ent>();
    public bool hold;                                                // set true (in latch/done) to stop the automatic reel-in, e.g. to ride something. Call Core.Reel(f) later.
    public float still, wait, caught; public bool jumped;            // caught: 0 free, else 0..1 how nearly the crew has hauled them loose
}
/// Shapes that primitives can't do. Runs on every machine (use inside Kit.Kind).
public static class Shape {
    /// Turned shape around the y axis. pts = (radius, y) from bottom to top; go back down on the inside for a hollow thing. Smooth around, crisp along.
    public static GameObject Lathe(Transform parent, Vector3 pos, Vector3 rot, string look, Vector2[] pts, int n = 32, bool solid = false, float glow = 0, bool twoSided = false) {
        var v = new List<Vector3>(); var no = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i + 1 < pts.Length; i++) { var a = pts[i]; var b = pts[i + 1]; var d = b - a; if (d.sqrMagnitude < 1e-8f) continue; var nn = new Vector2(d.y, -d.x).normalized; int k0 = v.Count;
            for (int k = 0; k <= n; k++) { float u = k * Mathf.PI * 2 / n; var c = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u)); v.Add(c * a.x + Vector3.up * a.y); v.Add(c * b.x + Vector3.up * b.y); var q = c * nn.x + Vector3.up * nn.y; no.Add(q); no.Add(q); }
            for (int k = 0; k < n; k++) { int o = k0 + k * 2; t.AddRange(new[] { o, o + 1, o + 2, o + 1, o + 3, o + 2 }); if (twoSided) t.AddRange(new[] { o, o + 2, o + 1, o + 1, o + 2, o + 3 }); } }
        var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(no); m.SetTriangles(t, 0); m.RecalculateBounds();
        var g = new GameObject("lathe"); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Art.Mat(look, glow); if (solid) { var c = g.AddComponent<MeshCollider>(); c.sharedMesh = m; c.convex = true; }
        g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localEulerAngles = rot; return g;
    }
    /// A coarser mesh for something seen from far away (n = how many times halved), without small-lamp shadows of its own if far.
    public static GameObject Far(GameObject o, int n, bool shadow = true) { foreach (var r in o.GetComponentsInChildren<MeshRenderer>()) { var ms = r.GetComponent<MeshFilter>()?.sharedMesh; r.forceMeshLod = (short)(Gfx.tier == 0 && ms ? Mathf.Clamp(n + 1, n, Mathf.Max(n, ms.lodCount - 1)) : n); if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } return o; }
    /// Fixed scenery made of hundreds of small boxes becomes one mesh per material. Colliders stay. Call it last in the kind builder. Leaves out: things in skip, big scans (they have their own detail levels), and anything with a script.
    public static void Bake(Transform root, HashSet<Renderer> skip = null) {
        var groups = new Dictionary<(Material, UnityEngine.Rendering.ShadowCastingMode, int), List<MeshFilter>>(); var inv = root.worldToLocalMatrix;
        foreach (var f in root.GetComponentsInChildren<MeshFilter>()) { var r = f.GetComponent<MeshRenderer>(); var m = f.sharedMesh; if (!r || !m || !m.isReadable || skip != null && skip.Contains(r) || m.subMeshCount != 1 || r.sharedMaterials.Length != 1 || m.vertexCount > 2500 || f.GetComponent<MonoBehaviour>() || r.bounds.size.magnitude > 300) continue; var c = inv.MultiplyPoint(r.bounds.center); var k = (r.sharedMaterial, r.shadowCastingMode, Mathf.RoundToInt(c.x / 60) * 1000 + Mathf.RoundToInt(c.z / 60)); if (!groups.TryGetValue(k, out var l)) groups[k] = l = new List<MeshFilter>(); l.Add(f); }
        foreach (var g in groups) { if (g.Value.Count < 2) continue; Join(root, g.Value, g.Key.Item1, g.Key.Item2); }
    }
    /// Joins these into one renderer (and removes theirs).
    public static MeshRenderer Join(Transform root, List<MeshFilter> l, Material mat, UnityEngine.Rendering.ShadowCastingMode sh) { var inv = root.worldToLocalMatrix; var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(l.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = inv * f.transform.localToWorldMatrix }).ToArray(), true, true); m.RecalculateBounds(); m.UploadMeshData(true); var o = new GameObject("baked"); o.transform.SetParent(root, false); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = sh; foreach (var f in l) { UnityEngine.Object.Destroy(f.GetComponent<MeshRenderer>()); UnityEngine.Object.Destroy(f); } return r; }
    /// A flat patch with a ragged, natural outline: a puddle, trodden snow. rise = how much it bulges.
    public static GameObject Patch(Transform t, Vector3 p, float w, float l, string look, int seed, float rise = 0, float gloss = -1) {
        const int n = 40; var v = new List<Vector3>(); var u = new List<Vector2>(); var tr = new List<int>(); v.Add(Vector3.up * rise); u.Add(default); for (int ring = 1; ring <= 3; ring++) for (int i = 0; i < n; i++) { float a = i * 6.2832f / n, c = Mathf.Cos(a), s = Mathf.Sin(a), k = (.45f + Mathf.PerlinNoise(c * 1.1f + seed * 7.3f, s * 1.1f + 20) * .75f + (Mathf.PerlinNoise(c * 3.5f + seed * 3.1f, s * 3.5f + 50) - .5f) * .35f) * ring / 3f; v.Add(new Vector3(c * w * .5f * k, rise * (1 - ring * ring / 9f), s * l * .5f * k)); u.Add(new Vector2(c * w * .5f * k, s * l * .5f * k)); int o = 1 + (ring - 1) * n, q = o + (i + 1) % n; if (ring == 1) tr.AddRange(new[] { 0, q, o + i }); else tr.AddRange(new[] { o + i - n, q - n, q, o + i - n, q, o + i }); }
        var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds(); var g = new GameObject("patch"); g.transform.SetParent(t, false); g.transform.localPosition = p; g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = gloss >= 0 ? Art.Mat(look, 0, gloss) : Art.Mat(look); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
    }
    /// Three real barrels standing together.
    public static void Barrels(Transform t, Vector3 p, float yaw) { var q = Quaternion.Euler(0, yaw, 0); foreach (var a in new[] { new Vector3(-.55f, 0, 0), new Vector3(.6f, 0, .15f), new Vector3(.05f, 0, -.95f) }) Far(Art.Model(t, "wine_barrel_01", p + q * a, 1.25f, new Vector3(0, yaw + a.x * 90, 0), true, true), 1); }
    public static Vector2[] Pts(params float[] f) { var r = new Vector2[f.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(f[i * 2], f[i * 2 + 1]); return r; }
    /// Animated, sky-reflecting water, 900 m wide. chop 0.3 = pond, 1.5 = angry sea. Give it to a FIXED ent.
    public static GameObject Water(Transform parent, float y, string deep = "#0b1a1d", float chop = 1, float speed = 1) {
        var g = G.Prim(PrimitiveType.Quad, parent, new Vector3(0, y, 0), Vector3.one * 900, "#101820", false, new Vector3(90, 0, 0)); var m = new Material(Resources.Load<Shader>("Water")); m.SetColor("_Deep", G.Hex(deep)); m.SetFloat("_Chop", chop); m.SetFloat("_Speed", speed); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.AddComponent<WaterView>().m = m; return g;
    }
    class WaterView : MonoBehaviour { public Material m; void Update() { var s = RenderSettings.skybox; if (!s) return; m.SetTexture("_Sky", s.GetTexture("_Tex")); m.SetFloat("_Exp", s.GetFloat("_Exp")); m.SetFloat("_Rot", s.GetFloat("_Rot")); } }
}
