// Level 4: the roofs of an old city at night. Boss: THE CHOIR ON THE ROOFTOPS. Six giants, one harmony, no mercy.
using System.Collections.Generic; using System.Linq; using UnityEngine; using Random = UnityEngine.Random;
public class Stage4 : Stage {
    const int Solo = 5; const float Breath = 34;
    static readonly string[] Who = { "Female_Adult_02", "Male_Adult_05", "Business_Female_01", "Chef_Female_01", "Medical_Male_01", "Male_Adult_01" };
    static readonly string[] Want = { "mattress", "goose", "propane", "umbrella", "anvil", "friend" };
    static readonly Vector3[] Feet = { new Vector3(-13, -4, 42), new Vector3(0, -4, 42), new Vector3(13, -4, 42), new Vector3(-7, 2, 52), new Vector3(20, 2, 52), new Vector3(7, 2, 52) };
    static readonly float[] Tall = { 14.5f, 15.2f, 14, 14.4f, 15.4f, 16.5f };
    /// One held note, sung by a real person, slowed to fit the giant. Together they make a chord.
    static readonly (string note, float pitch)[] Notes = { ("choir_c", 1f), ("choir_m", .75f), ("choir_c", .84f), ("choir_c", .75f), ("choir_m", .5f), ("choir_m", .63f) };

    class Shock { public float at; public Vector3 from; public bool big; }
    class Meal { public Flyer f; public float at; public int who; }
    readonly Ent[] singers = new Ent[6], mouths = new Ent[6]; readonly Rig[] rigs = new Rig[6]; readonly bool[] quiet = new bool[6]; readonly float[] quietAt = new float[6];
    readonly List<Ent> houses = new List<Ent>(); readonly List<Shock> shocks = new List<Shock>(); readonly List<Meal> meals = new List<Meal>(); readonly HashSet<int> leads = new HashSet<int>();
    Ent tie; int first, verses, eaten; float time, clock, breath, end, spit, honk, crash; bool breathed, sung, gifts, clapped; Vector3 soloAt;
    bool Finale => Enumerable.Range(0, 5).All(i => quiet[i]);
    int NeedFriends => N >= 4 ? 4 : N >= 2 ? 2 : 1;

    // ---------- looks ----------
    static void Thing(Transform t, string what, bool solid, float glow) {
        switch (what) {
            case "mattress": G.Box(t, default, new Vector3(1.2f, 2.1f, .3f), "fabric_pattern_05@.8*#e8e0d0", solid, default, glow); G.Prim(PrimitiveType.Capsule, t, new Vector3(0, .75f, -.24f), new Vector3(.3f, .45f, .3f), "fabric_pattern_05@.6*#f2eee6", false, new Vector3(0, 0, 90), glow); break;
            case "umbrella": Shape.Lathe(t, default, default, "fabric_pattern_05@.3*#8a3a3c", Shape.Pts(1.15f, .45f, 1f, .72f, .7f, .95f, .35f, 1.08f, 0, 1.12f), 8, false, glow, true); G.Cyl(t, new Vector3(0, .2f, 0), .07f, 1.9f, "rusty_metal_02*#c9c1b8", solid); G.Cyl(t, new Vector3(0, -.75f, 0), .12f, .3f, "weathered_planks*#8a5a30", false); break;
            case "goose": Art.Animal(t, "Bird_Goose_White_01", default, 1.5f, new Vector3(0, 60, 0), solid); break;
            case "propane": Art.Model(t, "propane_tank", default, 1.7f, default, solid); break;
            case "anvil": { const string i = "rusty_metal_02*#8a8d92"; G.Box(t, new Vector3(0, .32f, 0), new Vector3(1.4f, .38f, .55f), i, solid, default, glow * .5f); G.Box(t, default, new Vector3(.6f, .44f, .4f), i, false, default, glow * .5f); G.Box(t, new Vector3(0, -.36f, 0), new Vector3(1.1f, .3f, .7f), i, solid, default, glow * .5f); G.Cone(t, new Vector3(1, .35f, 0), .38f, .65f, i, false, new Vector3(0, 0, -90), glow * .5f); break; }
            default: Art.Human(t, "Construction_Male_01", new Vector3(0, -.6f, 0), 1.8f, default, "m_wave_01"); break;
        }
    }
    /// Synced: jaw 0..1, sing 0..1 (loudness), lit, quiet, bow, rise 0..1 (the soloist's endless note)
    class Singer : View {
        public Rig rig; public Transform clue, throat, plug; public Light lamp; Sfx.Handle voice; public int who; public string want; float jaw, vol, down, bow, bulge, rise;
        public override void Tick(float dt) {
            bool q = e.Num("quiet") > 0; jaw = Mathf.Lerp(jaw, e.Num("jaw"), dt * 7); vol = Mathf.MoveTowards(vol, e.Num("sing"), dt * 1.6f); down = Mathf.MoveTowards(down, q ? 1 : 0, dt * .6f); rise = Mathf.Lerp(rise, e.Num("rise"), dt * 3);
            float b = e.Num("bow") > 0 ? 1 : 0; bow = Mathf.MoveTowards(bow, b * Mathf.Clamp01(.5f - Mathf.Cos(t * 1.1f) * .9f), dt * .7f); bulge = Mathf.MoveTowards(bulge, q && b == 0 && (want == "umbrella" || want == "mattress") ? 1 : 0, dt * 4);
            float bent = want == "anvil" ? down * (1 - b) : 0, breathe = Mathf.Sin(t * 1.3f) * 1.5f, sway = Mathf.Sin(t * .6f + e.id) * 3, shake = rise * Mathf.Sin(t * 43) * 1.2f;
            rig.Jaw(Mathf.Clamp01(jaw + (jaw > .5f ? Mathf.Sin(t * 31) * .06f : 0))); foreach (var s in new[] { "Spine", "Spine1", "Spine2" }) rig.Bend(s, new Vector3(bent * 24 + bow * 20 + breathe - jaw * 4, 0, sway * .4f + shake)); rig.Bend("Head", new Vector3((q && b == 0 ? down * 26 : 0) - jaw * 12 - rise * 10 + bow * 10, 0, sway));
            var T = rig.transform; for (int i = 0; i < 2; i++) { float s = i == 0 ? -1 : 1; var side = i == 0 ? "L " : "R "; rig.Aim(side + "UpperArm", T.rotation * Vector3.Lerp(new Vector3(s * .28f, -1, .25f), new Vector3(s * 1, -.1f, .5f), rise)); rig.Aim(side + "Forearm", T.rotation * Vector3.Lerp(new Vector3(-s * .55f, .2f, .75f), new Vector3(s * .5f, .8f, .4f), rise)); }
            var head = rig.Bone("Head"); if (!head) return; float k = rig.height / 1.8f; head.localScale = new Vector3(1 + bulge * .16f, 1 + bulge * .16f, 1 + bulge * .16f); throat.position = head.position + T.rotation * new Vector3(0, .05f, .07f) * k; throat.localScale = Vector3.one * Mathf.Max(.001f, jaw * .034f * k);
            lamp.transform.position = head.position + T.rotation * new Vector3(0, .02f, .5f) * k; bool lit = e.Num("lit") > 0; lamp.enabled = lit; lamp.intensity = 26 + jaw * 34 + Mathf.Sin(t * 5) * 3;
            Transform l = rig.Bone("L Hand"), r = rig.Bone("R Hand"); clue.gameObject.SetActive(!q && rise < .02f && b == 0); if (l && r) clue.position = (l.position + r.position) / 2 + T.rotation * new Vector3(0, .1f, .16f) * k; clue.rotation = T.rotation * Quaternion.Euler(0, Mathf.Sin(t * .9f) * 22 + 180, 0);
            plug.gameObject.SetActive(q && b == 0); plug.position = head.position + T.rotation * new Vector3(0, .055f, .15f) * k; plug.rotation = T.rotation * (want == "umbrella" ? Quaternion.Euler(-98, 0, 0) : Quaternion.Euler(0, 0, 90));
            if (vol > .01f && (voice == null || !voice.playing)) voice = Sfx.Loop(Notes[who].note, rig.Bone("Head"), 0, Notes[who].pitch); if (voice != null) { voice.volume = vol * 1.3f; voice.pitch = Notes[who].pitch * (1 + rise * .5f); if (vol <= .01f) { voice.Stop(); voice = null; } }
        }
    }
    /// Synced: w = 0 some windows lit, 1 all smashed, 2 everybody is up and at the window
    class House : View {
        public readonly List<Renderer> lit = new List<Renderer>(), dark = new List<Renderer>(); public readonly List<Vector3> panes = new List<Vector3>(); public Material on, off; float was;
        public override void Tick(float dt) {
            float w = e.Num("w"); if (w == was) return; was = w; foreach (var r in lit) r.sharedMaterial = w == 1 ? off : on; foreach (var r in dark) r.sharedMaterial = w == 2 ? on : off;
            if (w == 1) { for (int i = 0; i < panes.Count && i < 9; i++) Fx.Burst(panes[i], G.Hex("#cfe0ea"), 12, 6, .06f); Sfx.Play("glass", transform.position, 1); }
        }
    }
    class Wave : MonoBehaviour {
        public Vector3 a, b; public float secs, size; float t, n;
        void Update() { t += Time.deltaTime; float u = t / secs; if (u > 1.25f) { Destroy(gameObject); return; } if ((n -= Time.deltaTime) > 0) return; n = .045f; var p = Vector3.LerpUnclamped(a, b, u); var d = (b - a).normalized; var x = Vector3.Cross(Vector3.up, d).normalized; var y = Vector3.Cross(d, x); float r = (1.2f + u * 8) * size; int c = 16; for (int i = 0; i < c; i++) { float g = (i + u * 5) / c * 6.283f; Fx.Puff(p + (x * Mathf.Cos(g) + y * Mathf.Sin(g)) * r, G.Hex("#aeb4c4"), 1, 1 + u * 1.3f, .4f, .55f); } }
    }
    static void Gable(Transform t, Vector3 at, Vector3 s, string look) {
        float x = s.x / 2, z = s.z / 2; Vector3 a = new Vector3(-x, 0, -z), b = new Vector3(x, 0, -z), c = new Vector3(x, 0, z), d = new Vector3(-x, 0, z), p = new Vector3(-x, s.y, 0), q = new Vector3(x, s.y, 0), mid = Vector3.up * s.y * .4f; var v = new List<Vector3>(); var tr = new List<int>();
        void Tri(Vector3 i, Vector3 j, Vector3 k) { if (Vector3.Dot(Vector3.Cross(j - i, k - i), (i + j + k) / 3 - mid) < 0) { var h = j; j = k; k = h; } v.Add(i); v.Add(j); v.Add(k); int n = tr.Count; tr.Add(n); tr.Add(n + 1); tr.Add(n + 2); }
        Tri(a, b, q); Tri(a, q, p); Tri(d, c, q); Tri(d, q, p); Tri(a, d, p); Tri(b, c, q); Tri(a, b, c); Tri(a, c, d);
        var m = new Mesh(); m.SetVertices(v); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds(); var g = new GameObject("gable"); g.transform.SetParent(t, false); g.transform.localPosition = at; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Art.Mat(look); var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = m; mc.convex = true;
    }
    static void BuildHouse(Ent e) {
        var t = e.transform; float w = e.Num("x", 12), h = e.Num("h", 20), d = e.Num("z", 10); int seed = (int)e.Num("seed"); bool flat = e.Num("flat") > 0; var r = new System.Random(seed * 77 + 5); float R() => (float)r.NextDouble();
        string wall = new[] { "red_brick_03@3*#b5a59c", "brick_wall_001@3*#a89c92", "concrete_wall_008@4*#9a9690", "red_brick_03@3*#8c7c76" }[seed % 4], stone = "concrete_wall_008@2*#a39d93";
        var v = e.gameObject.AddComponent<House>(); v.on = Art.Mat(seed % 3 == 0 ? "#ffc27a" : "#ffb060", 2.2f); v.off = Art.Mat("#0c1016", 0, .85f);
        G.Box(t, new Vector3(0, -h / 2, 0), new Vector3(w, h, d), wall); G.Box(t, new Vector3(0, -.15f, 0), new Vector3(w + .6f, .35f, d + .6f), stone);
        if (flat) { G.Box(t, new Vector3(0, .06f, 0), new Vector3(w, .1f, d), "bitumen@3*#e0e0e0", false); foreach (var z in new[] { -d / 2, d / 2 }) G.Box(t, new Vector3(0, .3f, z), new Vector3(w + .3f, .6f, .35f), wall); } else Gable(t, Vector3.zero, new Vector3(w + .9f, 2.4f + d * .28f, d + .9f), "roof_slates_02@2.5*#8d94a0");
        for (int i = 0; i < (flat && e.Num("clear") > 0 ? 0 : 2); i++) { var c = new Vector3((i == 0 ? -.36f : .34f) * w, 0, (R() - .5f) * d * .3f); float ch = flat ? 2.4f : 4.4f + d * .15f; G.Box(t, c + Vector3.up * ch / 2, new Vector3(1.5f, ch, 1), wall); G.Box(t, c + Vector3.up * ch, new Vector3(1.75f, .25f, 1.25f), stone, false); for (int k = -1; k <= 1; k++) G.Cyl(t, c + new Vector3(k * .45f, ch + .5f, 0), .32f, .8f, "red_brick_03*#c08a6a", false); }
        void Window(Vector3 p, float yaw) { var q = Quaternion.Euler(0, yaw, 0); bool on = R() < .33f; var g = G.Box(t, p + q * Vector3.back * .03f, new Vector3(1.05f, 1.7f, .08f), "#0c1016", false, new Vector3(0, yaw, 0)).GetComponent<Renderer>(); g.sharedMaterial = on ? v.on : v.off; (on ? v.lit : v.dark).Add(g); G.Box(t, p + q * new Vector3(0, -.98f, -.12f), new Vector3(1.45f, .18f, .35f), stone, false, new Vector3(0, yaw, 0)); G.Box(t, p + q * new Vector3(0, 1, -.06f), new Vector3(1.45f, .26f, .2f), stone, false, new Vector3(0, yaw, 0)); G.Box(t, p + q * new Vector3(0, 0, -.09f), new Vector3(.07f, 1.7f, .06f), "weathered_planks*#3a332c", false, new Vector3(0, yaw, 0)); }
        int cols = Mathf.Max(2, Mathf.FloorToInt(w / 2.7f)), rows = Mathf.Min(5, Mathf.FloorToInt((h - 2) / 3.2f)), sides = Mathf.Max(1, Mathf.FloorToInt(d / 3.6f));
        for (int y = 0; y < rows; y++) { float yy = -2 - y * 3.2f; for (int x = 0; x < cols; x++) Window(new Vector3((x + .5f - cols / 2f) * w / cols, yy, -d / 2), 0); for (int x = 0; x < sides; x++) { float zz = (x + .5f - sides / 2f) * d / sides; Window(new Vector3(-w / 2, yy, zz), 90); Window(new Vector3(w / 2, yy, zz), -90); } if (y % 2 == 1) G.Box(t, new Vector3(0, yy + 1.55f, 0), new Vector3(w + .3f, .16f, d + .3f), stone, false); }
        // the windows become three panes of many: lit, dark, and dark ones that wake up at the end
        var all = new HashSet<Renderer>(v.lit.Concat(v.dark)); Shape.Bake(t, all); MeshFilter MF(Renderer x) => x.GetComponent<MeshFilter>(); const UnityEngine.Rendering.ShadowCastingMode no = UnityEngine.Rendering.ShadowCastingMode.Off;
        v.panes.AddRange(v.lit.Select(x => x.transform.position)); var late = v.dark.Where((x, i) => i % 4 != 0).ToList(); var never = v.dark.Where((x, i) => i % 4 == 0).ToList(); if (v.lit.Count > 0) { var one = Shape.Join(t, v.lit.Select(MF).ToList(), v.on, no); v.lit.Clear(); v.lit.Add(one); } v.dark.Clear(); if (late.Count > 0) v.dark.Add(Shape.Join(t, late.Select(MF).ToList(), v.off, no)); if (never.Count > 0) Shape.Join(t, never.Select(MF).ToList(), v.off, no);
    }
    static void BuildRoof(Ent e) {
        var t = e.transform; const string brick = "red_brick_03@3*#a8978d", cap = "concrete_wall_008@2*#aaa49a", iron = "rusty_metal_02*#6a6a6c";
        G.Box(t, new Vector3(0, -13, 0), new Vector3(26, 26, 26), brick); G.Box(t, new Vector3(0, .01f, 0), new Vector3(25.6f, .06f, 25.6f), "bitumen@3*#ffffff");
        for (int i = -2; i <= 2; i++) G.Box(t, new Vector3(i * 5, .045f, 0), new Vector3(.22f, .03f, 25), "bitumen@1*#5c5c60", false);
        for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90, 0); G.Box(t, q * new Vector3(0, .55f, 12.75f), new Vector3(26, 1.1f, .5f), brick, true, new Vector3(0, i * 90, 0)); G.Box(t, q * new Vector3(0, 1.15f, 12.75f), new Vector3(26.3f, .14f, .8f), cap, true, new Vector3(0, i * 90, 0)); }
        // stairwell, with the only door in the level
        G.Box(t, new Vector3(3, 1.6f, -11), new Vector3(4, 3.2f, 3), brick); G.Box(t, new Vector3(3, 3.3f, -11), new Vector3(4.5f, .25f, 3.5f), cap); G.Box(t, new Vector3(3, 1.15f, -9.47f), new Vector3(1.3f, 2.3f, .1f), "weathered_planks*#5a4a3c", false); Shape.Far(Art.Model(t, "Lantern_01", new Vector3(3, 2.75f, -9.3f), .5f, default, false), 3); Art.Lamp(t, new Vector3(3, 2.6f, -9), "#ffb265", 7, 13, true);
        // water tank on legs
        foreach (var x in new[] { -1.1f, 1.1f }) foreach (var z in new[] { -1.1f, 1.1f }) G.Box(t, new Vector3(-10 + x, 1.2f, -10 + z), new Vector3(.2f, 2.4f, .2f), iron); G.Box(t, new Vector3(-10, 2.45f, -10), new Vector3(3.2f, .15f, 3.2f), "weathered_planks*#6b5a48"); Shape.Lathe(t, new Vector3(-10, 2.5f, -10), default, "wooden_barrel@2*#8a7868", Shape.Pts(1.6f, 0, 1.6f, 3, 1.75f, 3, .1f, 4.3f, 0, 4.3f), 28, true); foreach (var y in new[] { 2.9f, 3.9f, 4.9f }) Shape.Lathe(t, new Vector3(-10, y, -10), default, iron, Shape.Pts(1.6f, -.06f, 1.66f, 0, 1.6f, .06f), 28);
        foreach (var c in new[] { new Vector3(11, 0, -10.6f), new Vector3(-11.4f, 0, 2) }) { G.Box(t, c + Vector3.up * 1.4f, new Vector3(1.3f, 2.8f, 2.4f), brick); G.Box(t, c + Vector3.up * 2.85f, new Vector3(1.6f, .22f, 2.7f), cap, false); for (int k = -1; k <= 1; k++) G.Cyl(t, c + new Vector3(0, 3.35f, k * .75f), .42f, .9f, "red_brick_03*#c08a6a", false); }
        foreach (var c in new[] { new Vector3(11, 0, 1), new Vector3(10.6f, 0, 7), new Vector3(-10.8f, 0, 8) }) { G.Cyl(t, c + Vector3.up * .45f, .5f, .9f, iron); Shape.Lathe(t, c + Vector3.up * .95f, default, iron, Shape.Pts(.5f, 0, .52f, .06f, .1f, .35f, 0, .36f), 18); }
        foreach (var x in new[] { -11.6f, 11.6f }) { Shape.Far(Art.Model(t, "street_lamp_01", new Vector3(x, 0, 11.4f), 4.2f, new Vector3(0, x > 0 ? 200 : 160, 0), false, true), 2); Art.Lamp(t, new Vector3(x * .96f, 3.7f, 11), "#ffb878", 6, 13); }
        Art.Model(t, "wooden_crate_02", new Vector3(8, 0, -11), 1.2f, new Vector3(0, 20, 0), true, true); Art.Model(t, "wooden_ladder", new Vector3(5.4f, 0, -10.6f), 3, default, false, true); Art.Model(t, "ArmChair_01", new Vector3(-6.6f, 0, -11), 1.2f, new Vector3(0, 25, 0), true, true); Shape.Bake(t);
    }
    public override void Kinds() {
        Kit.Kind("s4_roof", BuildRoof); Kit.Kind("s4_house", e => { BuildHouse(e); foreach (var r in e.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }); Kit.Kind("s4_mouth", e => { });
        Kit.Kind("s4_street", e => { var t = e.transform; G.Box(t, new Vector3(0, -26.5f, 40), new Vector3(420, 1, 420), "cobblestone_large_01@4*#77777c"); for (int i = 0; i < 26; i++) { var p = new Vector3((i % 2 == 0 ? -1 : 1) * 16.5f, -22, -60 + i * 8); G.Ball(t, p, .6f, "#ffc27a", false, 5); G.Cyl(t, p + Vector3.down * 2, .16f, 4, "rusty_metal_02*#444444", false); } foreach (var z in new[] { 14f, 32 }) Art.Lamp(t, new Vector3(0, -17, z), "#ff9d55", 30, 24); Shape.Bake(t); });
        Kit.Kind("s4_singer", e => {
            int i = (int)e.Num("i"); float k = Tall[i] / 1.8f; var rig = Art.Human(e.transform, Who[i], default, Tall[i], default, "m_idle_breathe_01"); rig.Hitboxes(); var v = e.gameObject.AddComponent<Singer>(); v.rig = rig; v.want = Want[i];
            v.clue = new GameObject("clue").transform; v.clue.SetParent(e.transform, false); v.clue.localScale = Vector3.one * k * .19f; Thing(v.clue, Want[i], false, .22f);
            v.plug = new GameObject("plug").transform; v.plug.SetParent(e.transform, false); if (Want[i] == "umbrella") { v.plug.localScale = Vector3.one * k * .16f; G.Cyl(v.plug, new Vector3(0, -.5f, 0), .08f, 1.6f, "rusty_metal_02*#c9c1b8", false); G.Cyl(v.plug, new Vector3(0, -1.3f, 0), .16f, .5f, "weathered_planks*#8a5a30", false); } else if (Want[i] == "mattress") { v.plug.localScale = Vector3.one * k * .055f; Thing(v.plug, "mattress", false, 0); }
            v.throat = G.Ball(e.transform, default, 1, "#ff9a40", false, 3).transform; v.lamp = Art.Lamp(e.transform, default, "#ffab50", 30, 15); v.lamp.enabled = false;
            v.who = i; });
        Kit.Kind("s4_tie", e => { var t = e.transform; const string c = "fabric_pattern_05@.6*#a02028"; G.Cone(t, new Vector3(-.5f, 0, 0), .95f, 1, c, false, new Vector3(0, 0, -90)); G.Cone(t, new Vector3(.5f, 0, 0), .95f, 1, c, false, new Vector3(0, 0, 90)); G.Ball(t, default, .42f, c, false); });
        Kit.Kind("s4_pot", e => { var t = e.transform; Shape.Lathe(t, Vector3.down * .7f, default, "red_brick_03*#c08a6a", Shape.Pts(0, 0, .5f, 0, .42f, .3f, .36f, 1.2f, .46f, 1.3f, .46f, 1.45f, .3f, 1.45f, .3f, .2f, 0, .2f), 20, true); e.gameObject.AddComponent<Stage1.Smoke>(); });
        Kit.Kind("s4_gift", e => { Thing(e.transform, e.Str("m"), true, 0); if (e.Str("m") == "umbrella") { var b = e.gameObject.AddComponent<BoxCollider>(); b.center = Vector3.up * .8f; b.size = new Vector3(1.5f, .4f, 1.5f); } });
        Kit.OnFx("s4_wave", (p, f, s) => { var w = new GameObject("wave").AddComponent<Wave>(); w.a = p; w.b = new Vector3(p.x * .1f, 2.5f, 1); w.secs = Mathf.Max(.3f, f); w.size = s == "big" ? 1.6f : 1; });
        Kit.OnFx("s4_flame", (p, f, s) => { for (int i = 0; i < 9; i++) Fx.Fire(p + new Vector3(0, i * .1f, -i * .9f), 5, 1 + i * .25f, 5); Fx.Light(p + Vector3.back * 3, "#ffa040", 80, 40); });
    }

    // ---------- the level ----------
    public override void Load() {
        first = verses = eaten = 0; wokeAt = 0; wave = 22; duet = 0; widow = -1; time = breath = end = spit = honk = crash = 0; clock = -5; breathed = sung = gifts = clapped = false; houses.Clear(); shocks.Clear(); meals.Clear(); leads.Clear(); tie = null; soloAt = Feet[Solo]; waterY = -16; splash = "#8b8378";
        Kit.Env("kloppenheim_02_puresky", 1.7f, "#b4c8f0", 34, 25, "#141c2c", 45, 230, .6f); 
        Kit.Spawn("s4_street", Vector3.zero, null, 0); Kit.Spawn("s4_roof", Vector3.zero, null, 0, "amb", "night:.35,wind:.2,owl*30:.3", "room", "street", "floor", "concrete"); Core.Cannon(new Vector3(0, 0, 4));
        Core.Item("mattress", new Vector3(7.5f, .4f, -3), 20); Core.Item("umbrella", new Vector3(8, 1, -7.5f)); Core.Item("goose", new Vector3(-4, 1, -8.5f)); Core.Item("propane", new Vector3(-7.5f, 1, -5)); Core.Item("anvil", new Vector3(-8, .6f, -1));
        // the two terraces the choir stands on
        Home(new Vector3(0, -4, 42), 0, 38, 22, 10, 1, true, true); Home(new Vector3(6, 2, 53), 0, 42, 28, 11, 2, true, true);
        // low roofs in the line of fire, then the city around
        for (int i = 0; i < 4; i++) Home(new Vector3(-27 + i * 18, -9 - i % 2 * 1.5f, 25), 0, 13, 15, 10, 3 + i, i == 2);
        for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++) Home(new Vector3(s * (31 + i % 2 * 5), i * 2.2f - 4 + (s > 0 ? 1.5f : 0), -14 + i * 18), s * 90, 14, 24 + i * 2, 11, 10 + i * 2 + s, (i + s) % 3 == 0);
        for (int i = 0; i < 6; i++) Home(new Vector3(-48 + i * 19, 7 + i * 5 % 7, 76 + i % 2 * 6), 0, 15, 32, 12, 24 + i, i == 3);
        for (int i = 0; i < 3; i++) Home(new Vector3(-20 + i * 20, -3 + i * 2, -29), 180, 16, 24, 11, 32 + i, i == 1);
        for (int i = 0; i < 6; i++) { quiet[i] = false; quietAt[i] = 0; int k = i; singers[i] = Kit.Spawn("s4_singer", Feet[i], Quaternion.Euler(0, Face(Feet[i]), 0), -1, "i", i); rigs[i] = singers[i].GetComponentInChildren<Rig>(); mouths[i] = Kit.Spawn("s4_mouth", Feet[i] + Vector3.up * Tall[i], null, -1); Core.Grab(mouths[i], 4.8f).enter = (w, f, it) => Eat(k, w, f, it); }
    }
    static float Face(Vector3 p) => Mathf.Atan2(-p.x, -p.z) * Mathf.Rad2Deg;
    void Home(Vector3 top, float yaw, float w, float h, float d, int seed, bool flat, bool clear = false) => houses.Add(Kit.Spawn("s4_house", top, Quaternion.Euler(0, yaw, 0), 0, "x", w, "h", h, "z", d, "seed", seed, "flat", flat ? 1 : 0, "clear", clear ? 1 : 0));

    float wokeAt, wave, duet; int widow = -1; static int Mate(int i) => i == 4 ? -1 : i ^ 1; // they sing in pairs: silence one and the other wakes him, unless they go too
     float Len => 7.1f + 2.5f * Core.Crowd; public override string Pest => "Goat_Brown_01";
    bool Open(int i) => i == Solo ? !Finale || clock > .8f : leads.Contains(i) && clock > -.5f && clock < (N > 2 ? 3.5f : 4.3f);
    public override bool BotJump(Player p) { foreach (var s in shocks) { float d = s.at - time; if (d > 0 && d < .3f && Mathf.Repeat(s.at * 3.7f + p.index * .37f, 1) < .75f) return true; } return false; }
    public override bool BotReady(float s) { int t = Target; if (t == Solo) return clock + s > 2; float c = clock + s; if (c > Len) c -= Len; return leads.Contains(t) && (c > .4f && c < 1.15f || c > 2.3f && c < 3.1f) && clock > -3; }
    public override void Slip() { if (Finale) { breath = Mathf.Min(breath + .25f, 1); return; } Wake(); }
    /// The last voice they silenced clears its throat and starts again.
    void Wake(int k = -1) { if (won || Finale || k < 0 && Time.time < wokeAt) return; if (k < 0) for (int i = 0; i < 5; i++) if (quiet[i] && (k < 0 || quietAt[i] > quietAt[k])) k = i; if (k < 0) return; wokeAt = Time.time + 25; quiet[k] = false; ((Grip)mouths[k].tag).on = true; singers[k].Set("quiet", 0); Kit.Fx("splash", mouths[k].pos, 1, "#b8c4c0"); Core.Big("burp", 0.6f, mouths[k].pos, 2); Core.Big("groan", 0.6f, mouths[k].pos, 1.4f); Kit.Quake(.4f); }
    // ---------- what goes in ----------
    bool Eat(int i, string what, Flyer f, Ent item) {
        if (won || quiet[i]) return false; var at = mouths[i].pos;
        if (!Open(i) && what != "friend") { if (time > spit) { spit = time + .6f; if (leads.Contains(i)) Core.Note("The mouth was shut. Get there while they are singing", mouths[i]); Core.Big("metal", 0.9f, at, 1.4f); Kit.Burst(at, "#f2ece0", 14); } if (f != null) { f.p.rb.linearVelocity = Lob(at, Core.basePos + new Vector3(0, 1, -5), 2.2f) * .7f; f.hit = true; f.still = 0; f.wait = 1; } return false; }
        if (i == Solo && what == "friend" && f != null) { Swallow(f); return true; }
        if (what != Want[i]) {
            if (f != null && what != "friend") return false; // the person behind it is judged next
            var back = Lob(at, Core.basePos + new Vector3(Random.Range(-6f, 6f), 1, -5), 2.2f); if (f != null) { f.p.rb.linearVelocity = back * .8f; f.hit = true; f.still = 0; f.wait = 1.3f; } else if (item && item.rb) item.rb.linearVelocity = back;
            if (time > spit) { spit = time + .6f; Kit.Sound("splat", at, 1.4f); Kit.Sound("pop", at, 1.4f); Kit.Puff(at, "#b9c0cc", 1.6f, 6); if (what != "friend") Core.Note($"Wrong one! This singer wants the {Core.Named(Want[i])}: look at what they hold", mouths[i]); } return false;
        }
        Hush(i); return true;
    }
    void Hush(int i) {
        bool open = singers[i].Num("jaw") > .5f; quiet[i] = true; quietAt[i] = time; ((Grip)mouths[i].tag).on = false; var at = mouths[i].pos; var s = singers[i]; s.Set("quiet", 1); s.Set("sing", 0); s.Set("jaw", 0); s.Set("lit", 0); leads.Clear(); verses = 0; clock = (open ? -2.5f : -1.5f) - 3.2f * Core.Crowd; if (Core.Crowd > 0 && i != Solo) Pots(mouths[Solo].pos); shocks.RemoveAll(x => !x.big); Kit.Quake(.35f);
        switch (Want[i]) {
            case "mattress": Core.Big("mumble", 0.6f, at, 2); Kit.Puff(at, "#e8e0d0", 2, 14); break;
            case "umbrella": Kit.Sound("boing", at, 1.5f); Core.Big("mumble", 0.6f, at, 1.6f); break;
            case "goose": Kit.Sound("honk", at, 2); honk = 1.2f; Kit.Burst(at, "#f2f2ee", 30); break;
            case "propane": Core.Big("gulp", 0.6f, at, 1.5f); crash = time + 1; break;
            case "anvil": Core.Big("gulp", 0.6f, at, 1.5f); Kit.Sound("ow", at, 2); break;
        }
        if (Finale) { clock = -5; breath = 0; eaten = 0; tie = Kit.Spawn("s4_tie", at, null, -1); Tie(); foreach (var h in houses) h.Set("w", 0); }
    }
    void Tie() { var g = Core.Grab(tie, 2.2f, 3.2f); g.latch = f => Kit.Sound("ow", tie.pos, 1.4f); g.done = f => { Core.Big("mumble", 0.6f, tie.pos, 1.8f); Count(); }; }
    void Swallow(Flyer f) {
        var at = mouths[Solo].pos; f.mode = Mode.Cling; f.grip = mouths[Solo]; f.hold = true; f.pin = Vector3.zero; f.t = 0; meals.Add(new Meal { f = f, at = time, who = Solo }); Core.Big("gulp", 0.6f, at, 2); Kit.Sound("ow", at, .7f); singers[Solo].Set("jaw", .1f);
        if (Finale) Count(); else { clock = Mathf.Min(clock, -5); foreach (var l in leads) singers[l].Set("jaw", 0); } // rude: the choir loses its place for a moment
    }
    void Count() {
        if (won || !Finale) return; eaten++; if (eaten < NeedFriends) { Core.Big("groan", 0.6f, mouths[Solo].pos, 1.4f); return; }
        quiet[Solo] = true; end = .01f; ((Grip)mouths[Solo].tag).on = false; if (tie && !tie.gone) ((Grip)tie.tag).on = false; var s = singers[Solo]; s.Set("sing", 0); s.Set("rise", 0); s.Set("jaw", 0); s.Set("lit", 0); shocks.Clear(); Win(17);
    }

    // ---------- the concert ----------
    void Send(Vector3 from, bool big) { float secs = big ? 1.1f : 1.7f; shocks.Add(new Shock { at = time + secs, from = from, big = big }); Kit.Fx("s4_wave", from, secs, big ? "big" : ""); Kit.Sound("whoosh", from, 1.2f); }
    static bool Sheltered(Player p, Vector3 from) {
        var d = from - p.pos; d.y = 0; foreach (var h in Physics.RaycastAll(p.pos + Vector3.down * .35f, d.normalized, 4.5f)) { var o = h.collider.GetComponentInParent<Ent>(); if (o && o.player == null) return true; } return false;
    }
    void Land(Shock s) {
        Kit.Quake(s.big ? .9f : .45f); Kit.Sound("boom", Core.basePos + Vector3.forward * 8, .7f); var d = Core.basePos - s.from; d.y = 0; d.Normalize();
        foreach (var p in Kit.players.ToList()) if (Core.F(p).mode == Mode.Deck && p.up && Core.F(p).heave == null && p.grounded && !Sheltered(p, s.from)) Core.Hurt(p, d * (s.big ? 9 : 6.5f) + Vector3.up * 5, s.big ? 2 : 1.4f);
    }
    void Pots(Vector3 from) {
        int n = 1 + N / 2; for (int i = 0; i < n; i++) { var a = from + new Vector3(Random.Range(-3f, 3f), 4, -5); var b = Kit.Spawn("s4_pot", a, Random.rotation, 20); b.rb.linearDamping = 0; b.rb.linearVelocity = Lob(a, Core.Aim(2.8f + i * .3f), 2.8f + i * .3f); b.rb.angularVelocity = Random.insideUnitSphere * 6; b.onHit = (o, sp, at) => { if (b.gone || o.kind == "s4_singer" || o.kind == "s4_pot") return; Core.Blast(at, 4, 9); Kit.Burst(at, "#a8705a", 24); b.Remove(); }; }
    }
    public override void Tick(float dt) {
        time += dt; clock += dt;
        for (int i = 0; i < 6; i++) { var p = i == Solo ? soloAt : Feet[i]; Kit.MoveTo(singers[i], p, Quaternion.Euler(0, Face(p), 0)); Stick(mouths[i], rigs[i], "Head", new Vector3(0, .5f, 2f)); }
        if (tie && !tie.gone) Stick(tie, rigs[Solo], "Neck", new Vector3(0, -.5f, 1.45f));
        foreach (var s in shocks.ToList()) if (time > s.at) { shocks.Remove(s); if (!won) Land(s); }
        foreach (var m in meals.ToList()) if (time - m.at > 1.5f) { meals.Remove(m); if (m.f.mode != Mode.Cling || !m.f.hold || !m.f.p.ent || m.f.p.ent.gone) continue; var at = mouths[m.who].pos; Kit.Sound("pop", at, 1.6f); Core.Big("burp", 0.6f, at, 1.2f); Kit.Fx("splash", at, 1, "#b8c4c0"); Core.Shake(m.f, Lob(at, Core.basePos + new Vector3(0, 2, -5), 2.2f) * .8f); }
        Afterwards(dt); if (end > 0) { Ending(dt); return; }
        if (Finale) Aria(dt); else Choir();
    }
    void Afterwards(float dt) {
        if (crash > 0 && time > crash) { crash = 0; var at = mouths[2].pos; Kit.Fx("s4_flame", at); Core.Big("burp", 0.6f, at, 2); singers[2].Set("jaw", 1); }
        if (quiet[2] && crash == 0 && time - quietAt[2] > 2.4f && end <= 0) singers[2].Set("jaw", 0);
        if (quiet[4] && time - quietAt[4] is var q && q > .8f && q - dt <= .8f) { Kit.Boom(Feet[4] + Vector3.back * 1.5f, 5, 0, 0); Core.Big("boom", 0.8f, Feet[4], .8f); Kit.Quake(.6f); }
        if (quiet[1] && end <= 0 && (honk -= dt) < 0) { honk = 1.8f; Kit.Sound("honk", mouths[1].pos, .8f); singers[1].Set("jaw", .55f); } else if (quiet[1] && honk < 1.5f) singers[1].Set("jaw", 0);
    }
    /// One verse: 0..1.4 breathe in, 1.4..3.8 sing (the wave leaves at 1.5), then a rest.
    void Choir() {
        var alive = Enumerable.Range(0, 5).Where(i => !quiet[i]).ToList(); if (widow >= 0) { duet -= Time.fixedDeltaTime; int m = Mate(widow); if (quiet[m] || !quiet[widow]) widow = -1; else { if (duet < 5 && duet + Time.fixedDeltaTime >= 5) { Kit.Fx("tell", mouths[m].pos); Core.Big("inhale", 0.6f, mouths[m].pos, 2.5f); } if (duet <= 0) { int k = widow; widow = -1; Wake(k); } } }
        float len = Len; if ((wave -= Time.fixedDeltaTime) < 0) { wave = Mathf.Max(11, 19 - quiet.Count(x => x) * 1.6f) - 3 * Core.Crowd; Core.Surge(3, "#6f6a66"); }
        bool Now(float t) => clock > t && clock - Time.fixedDeltaTime <= t; if (N > 1 && Now(len - 1) || N > 3 && (Now(4.6f) || Now(6.6f))) foreach (var i in leads) Pots(mouths[i].pos); // a busy crew gets flowerpots in the rests too
        if (clock > len) { clock = 0; if (++verses >= 4) { verses = 0; first++; leads.Clear(); } }
        if (leads.Count == 0) { int a = widow >= 0 ? Mate(widow) : alive[first % alive.Count]; leads.Add(a); int m = Mate(a); if (N >= 2 && m >= 0 && !quiet[m]) leads.Add(m); breathed = sung = false; }
        if (clock < 0 || clock < .2f) breathed = sung = false; bool inhale = clock > 0 && clock < 1.4f, sing = clock >= 1.4f && clock < 3.8f;
        for (int i = 0; i < 6; i++) { if (quiet[i]) continue; bool lead = leads.Contains(i), eating = i == Solo && meals.Count > 0; singers[i].Set("lit", lead ? 1 : 0); singers[i].Set("jaw", eating ? .1f : lead ? sing ? 1 : inhale ? .35f : .12f : sing ? .3f : .08f); singers[i].Set("sing", eating ? 0 : lead ? sing ? .5f : .1f : clock > -2 ? .1f : .05f); }
        if (inhale && !breathed) { breathed = true; foreach (var i in leads) Core.Big("inhale", 0.6f, mouths[i].pos, 1.5f); }
        if (sing && !sung) { sung = true; foreach (var x in Core.All.ToList()) if (x.mode == Mode.Fly && !x.hit && leads.Any(q => (x.p.pos - mouths[q].pos).magnitude < 11) && verses > 0) { Core.Swat(x); Core.Note("The first note blew you back. Get there a moment later, while the mouth is open", null); } // blown straight back out by the first note
            int n = 0; foreach (var i in leads) { if (n++ == 0) Send(mouths[i].pos, false); else Pots(mouths[i].pos); if (verses % 2 == 1 && quiet.Count(x => x) > 2) Pots(mouths[i].pos); } }
    }
    /// The soloist steps down to the front row and holds one note until every window in the city is gone.
    void Aria(float dt) {
        var s = singers[Solo]; soloAt = Vector3.MoveTowards(soloAt, new Vector3(6.5f, -4, 39.5f), dt * 4); s.Set("lit", 1); if (clock < 0) { s.Set("jaw", .3f); s.Set("sing", .06f); s.Set("rise", 0); breathed = false; return; }
        if (!breathed) { breathed = true; Core.Big("inhale", 0.6f, mouths[Solo].pos, 2.5f); foreach (var h in houses) h.Set("w", 0); eaten = 0; if (tie && !tie.gone) Tie(); sung = false; }
        if (clock < 1.6f) return; float old = breath; breath += dt / Breath; s.Set("jaw", meals.Count > 0 ? .15f : 1); s.Set("sing", meals.Count > 0 ? .1f : .35f + .4f * breath); s.Set("rise", Mathf.Round(Mathf.Clamp(breath, .03f, 1) * 50) / 50);
        int a = (int)(old * houses.Count), b = (int)(breath * houses.Count); for (int i = a; i < b && i < houses.Count; i++) { houses[houses.Count - 1 - i].Set("w", 1); Kit.Quake(.2f); }
        float gap = Mathf.Max(5, 8 - N * .4f) / Breath; if ((int)(old / gap) != (int)(breath / gap)) { Send(mouths[Solo].pos, false); Pots(mouths[Solo].pos); if ((int)(breath / gap) % 2 == 0) Core.Surge(2.6f, "#6f6a66"); }
        if (breath >= 1) { Send(mouths[Solo].pos, true); breath = 0; clock = -4; s.Set("sing", 0); Core.Big("groan", 0.6f, mouths[Solo].pos, 1.4f); } // out of air. The city glazes its windows and he tries again.
    }
    void Ending(float dt) {
        float old = end; end += dt; if (end < 4) return; // silence
        if (!clapped) { clapped = true; foreach (var x in singers) { x.Set("bow", 1); x.Set("jaw", 0); } }
        for (int i = 0; i < houses.Count; i++) { float at = 4 + i * .16f; if (old < at && end >= at) houses[i].Set("w", 2); }
        if ((int)(old / 1.7f) != (int)(end / 1.7f)) { var a = Random.value * 6.28f; Kit.Sound("applause", new Vector3(Mathf.Sin(a) * 40, 0, 25 + Mathf.Cos(a) * 40), Mathf.Min(1, (end - 3.5f) * .25f)); }
        if (end > 6.5f && !gifts) { gifts = true; for (int i = 0; i < 5; i++) { var from = mouths[i].pos + Vector3.back * 2; var g = Kit.Spawn("s4_gift", from, Random.rotation, 6, "m", Want[i]); g.rb.linearDamping = 0; g.rb.linearVelocity = Lob(from, Core.basePos + new Vector3(i * 3 - 6, 1, -5), 2.6f + i * .2f); g.rb.angularVelocity = Random.insideUnitSphere * 5; Kit.Sound("pop", from, 1.5f); Kit.Puff(from, "#c9cdd6", 1.6f, 6); } Kit.Sound("honk", mouths[1].pos, 1.4f); }
        if (end > 5 && Random.value < dt * 5) Kit.Burst(new Vector3(Random.Range(-12f, 12f), 9, Random.Range(-8f, 14f)), Random.value < .5f ? "#c83a48" : "#f0e6d8", 8); // roses
    }

    // ---------- bot ----------
    int Target { get { if (Core.Got != null) for (int i = 0; i < 5; i++) if (!quiet[i] && Want[i] == Core.Got) return i; for (int i = 0; i < 5; i++) if (!quiet[i]) { int l = leads.Count > 0 ? leads.Min() : i; return quiet[l] ? i : l; } return Solo; } }
    public override (string, Ent) Aim() { int t = Target; return t == Solo ? (NeedFriends > 1 ? $"The last singer wants people! Fly into his mouth, {Mathf.Max(0, NeedFriends - eaten)} more" : "The last singer wants a person! Fly into his mouth", mouths[Solo]) : ("Shut the singers up, one by one", mouths[t]); }
    public override (string, string) Load(string i) { int t = System.Array.IndexOf(Want, i); int left = quiet.Take(5).Count(x => !x); return ($"{(left == 5 ? "Each singer holds up what they want in their mouth. This one" : "Next! This singer")} wants the {Core.Named(i)}", "the open, glowing mouth"); }
    public override string UseOf(string i) { int t = System.Array.IndexOf(Want, i); return t >= 0 && t < 5 && !quiet[t] ? "a singer wants this" : "not needed any more"; }
    public override string State => $"quiet {string.Join("", quiet.Select(q => q ? 1 : 0))} breath {breath:0.0} eaten {eaten}";
    public override string BotItem() { int t = Target; return t == Solo ? null : Want[t]; }
    public override Vector3 BotAim(float s) { int t = Target; return mouths[t] ? mouths[t].pos : new Vector3(0, 7, 42); }
}
