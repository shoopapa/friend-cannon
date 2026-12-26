// Level 3: a frozen lake at dusk. Boss: THE PILOT. He is a man. He believes he is an aeroplane.
using System.Collections.Generic; using System.Linq; using UnityEngine; using Random = UnityEngine.Random;
public class Stage3 : Stage {
    const float Ice = -3, H = 20; static readonly Vector3 Halt = new Vector3(0, 2.2f, 48), EarAt = new Vector3(-1.33f, 8.5f, -.27f), FaceAt = new Vector3(0, 8.8f, 2.7f);
    public override string Pest => "Bird_Goose_Grey_01"; float wave, off; readonly Ent[] cuffs = new Ent[2]; readonly float[] pinned = new float[2]; readonly Flyer[] pinner = new Flyer[2]; bool Folded => pinned[0] > 0 && pinned[1] > 0; float folded;
    public override bool BotReady(float s) { if (mode == M.Crash) return false; if (mode == M.Kneel) return true; float k = DiveK(ph + s * Rate); return k < .05f; } float Rate => 1 + told * .13f;
    static readonly Vector3[] CuffAt = { new Vector3(-6.6f, 5.2f, 1), new Vector3(6.6f, 5.2f, 1) };
    enum M { Fly, Crash, Kneel, End }
    M mode; Ent pilot, ear, face, goose; int told; float ph, mt, low, cool, wind, engine, nextSay, remark, earBack; int line, dived; bool cracked, stopped; Vector3 from, dir; Quaternion q;
    static readonly string[] Lines = { "Sir.", "Sir, please.", "You are a man.", "You have knees.", "Where is your propeller.", "That noise is your mouth.", "You have a mother." };
    static readonly string[] Denials = { "Negative. I am an aeroplane.", "Then who is flying me?", "Mayday. Mayday. I have knees." };

    // ---------- looks ----------
    class PilotView : View {
        public Rig rig; float c, puff, arms = 1, kneel; int was = -1; static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        public override void Tick(float dt) {
            int m = (int)e.Num("m"); if (m != was) { was = m; c = 0; } c += dt; float told = e.Num("told"), w = e.Num("wind"); var T = rig.transform; var R = T.right; var U = T.up; var F = T.forward;
            float sit = m == 3 ? S(8.5f, 10.5f, c) * (1 - S(15, 17, c)) : 0, walk = m == 3 ? S(15, 17, c) : 0; kneel = m == 2 ? Mathf.MoveTowards(kneel, 1, dt * .8f) : m == 3 ? 1 - S(8.5f, 10.5f, c) : 0; arms = m == 3 ? 1 - S(5, 8.5f, c) : 1;
            rig.Play(walk > .4f ? "m_walk_neutral" : "m_idle_breathe_01", .6f, walk > .4f ? .5f : 1);
            for (int i = 0; i < 2; i++) { float s = i == 0 ? -1 : 1; var side = i == 0 ? "L " : "R "; float wob = Mathf.Sin(t * (2 + told * 2.5f) + i * (told > 0 ? 2 : 0)) * (.02f + told * .06f) + (m == 2 ? Mathf.Sin(t * 23) * .03f : 0);
                var wing = R * s + U * wob; var down = -U + R * s * .16f + F * .12f; var up = Vector3.Slerp(down, wing, arms); var fore = up;
                if (sit > 0) { up = Vector3.Slerp(up, F * .75f - U * .45f + R * s * .1f, sit); fore = Vector3.Slerp(fore, U * .8f + F * .25f - R * s * .35f, sit); }
                if (m == 2 && (((int)e.Num("pin") >> i & 1) == 1 || e.Num("fold") > 0)) { up = down; fore = down; }
                else if (i == 1 && m == 2 && w > 0) { up = U + R * .5f - F * .4f; fore = U - F * .3f; }
                if (i == 1 && m == 3 && c > 18.5f) { up = U * .8f + R * .7f; fore = U + R * Mathf.Sin(t * 6) * .55f; }
                if (walk > .4f && !(i == 1 && c > 18.5f)) { rig.Free(side + "UpperArm"); rig.Free(side + "Forearm"); } else { rig.Aim(side + "UpperArm", up); rig.Aim(side + "Forearm", fore); }
                rig.Bend(side + "Thigh", new Vector3(-88 * sit + (m < 2 ? 4 : 0), 0, s * sit * 8)); rig.Bend(side + "Calf", new Vector3(90 * kneel + 50 * sit, 0, 0)); rig.Bend(side + "Foot", new Vector3((m < 2 ? 55 : 0) + kneel * 50, 0, 0)); }
            // the head: forward in flight, at the goose, at one arm, at the other, in his hands, back over his shoulder
            var head = m < 2 ? new Vector3(-42, 0, 0) : m == 2 ? new Vector3(-6 + Mathf.Sin(t * 20) * 1.5f, Mathf.Sin(t * .8f) * 12, 0) : c < 3 ? new Vector3(-6, Mathf.Sin(c * 3) * 28, 0) : c < 4.2f ? new Vector3(5, -62, 0) : c < 5.6f ? new Vector3(5, 62, 0) : c < 8.5f ? new Vector3(28, 0, 0) : c < 15 ? new Vector3(34 + Mathf.Sin(t * 9) * 4, 0, 0) : c > 18.5f ? new Vector3(0, 58, 0) : new Vector3(14, 0, 0);
            h = Vector3.Lerp(h, head, dt * 4); rig.Bend("Head", h * .6f); rig.Bend("Neck", h * .4f); rig.Bend("Spine1", new Vector3(sit * (24 + Mathf.Sin(t * 9) * 3) + (m == 2 && w > 0 ? -14 : 0), 0, 0)); rig.Jaw(m == 0 || m == 2 ? .22f + .16f * Mathf.Sin(t * 38) : m == 1 ? .9f : c < 5 ? .5f : sit > .5f ? .35f + .2f * Mathf.Sin(t * 9) : .03f);
            if (m == 0 && (puff -= dt) < 0) { puff = .07f; foreach (var n in new[] { "L Hand", "R Hand" }) { var b = rig.Bone(n); if (b) Fx.Puff(b.position, G.Hex("#eef2f8"), 1, .9f, .15f, 3.2f); } if (told > 0 && Random.value < .22f * told) { var b = rig.Bone("Head"); if (b) Fx.Puff(b.position + U * 1.2f, G.Hex("#4a4a4e"), 2, 1.3f, 1, 2); } }
        } Vector3 h;
    }
    class Snow : View { float n; public override void Tick(float dt) { if (!Kit.cam) return; n += dt * (e.Num("heavy") > 0 ? 70 : 26); var c = Kit.cam.transform; while (n > 1) { n--; var r = Random.insideUnitSphere * 13; Fx.Puff(c.position + c.forward * 13 + r, G.Hex("#f4f8ff"), 1, .09f, .9f, 2.6f); } } }
    static void Drift(Transform t, Vector3 p, Vector3 s, float yaw = 0) => G.Prim(PrimitiveType.Sphere, t, p, s, "snow_02@3", false, new Vector3(0, yaw, 0));
    static GameObject Land(Transform t) {
        const int n = 170; const float S = 620; var v = new Vector3[n * n]; var tr = new List<int>(); for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { float X = (x / (n - 1f) - .5f) * S, Z = (z / (n - 1f) - .5f) * S + 40; float r = new Vector2(X * 1.1f, Z - 45).magnitude + (Mathf.PerlinNoise(X * .02f + 50, Z * .02f + 50) - .5f) * 45, k = Mathf.Max(0, r - 88); float y = Ice - 2.5f + Mathf.Min(k * .16f, 5) + Mathf.Min(1, Mathf.Max(0, k - 25) / 100) * 24 * (.4f + Mathf.PerlinNoise(X * .013f + 9, Z * .013f + 31) * 1.3f) + (k > 0 ? Mathf.PerlinNoise(X * .07f + 9, Z * .07f) * 2 * Mathf.Min(1, k / 20) : 0); v[z * n + x] = new Vector3(X, y, Z); if (x < n - 1 && z < n - 1) { int i = z * n + x; tr.AddRange(new[] { i, i + n, i + 1, i + 1, i + n, i + n + 1 }); } }
        var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.vertices = v; m.triangles = tr.ToArray(); m.RecalculateNormals(); m.RecalculateBounds(); var g = new GameObject("snowland"); g.transform.SetParent(t, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Art.Mat("snow_field_aerial@45", 0); return g;
    }
    public override void Kinds() {
        Kit.Kind("s3_pilot", e => { var r = Art.Human(e.transform, "Pilot_Male_01", new Vector3(0, -H / 2, 0), H, default, "m_idle_breathe_01"); r.Hitboxes(); e.gameObject.AddComponent<PilotView>().rig = r; });
        // the radio headset: warm light = grab here
        Kit.Kind("s3_ear", e => { var t = e.transform; Shape.Lathe(t, default, new Vector3(0, 0, 90), "rusty_metal_02*#4a4c50", Shape.Pts(0, -.2f, .75f, -.2f, .9f, 0, .85f, .25f, .5f, .4f, 0, .42f), 28); Shape.Lathe(t, default, new Vector3(0, 0, 90), "green_metal_rust*#e0b060", Shape.Pts(.86f, -.06f, 1.02f, 0, .86f, .06f), 28); G.Ball(t, new Vector3(-.5f, 0, 0), .35f, "#ffb45a", false).GetComponent<Renderer>().sharedMaterial = Art.Mat("#ffb45a", 9); Art.Lamp(t, new Vector3(-1.5f, 0, .4f), "#ffab50", 26, 16); });
        Kit.Kind("s3_face", e => Art.Lamp(e.transform, new Vector3(0, 0, 2.2f), "#ffab50", 22, 15)); Kit.Kind("s3_goose", e => { Art.Animal(e.transform, "Bird_Goose_White_01", default, 1.5f); Art.Lamp(e.transform, Vector3.up * 2, "#ffe2b8", 5, 8); });
        Kit.Kind("s3_case", e => { var t = e.transform; G.Box(t, default, new Vector3(1.7f, 1.15f, .5f), "denim_fabric*#8a5030"); foreach (var x in new[] { -.55f, .55f }) G.Box(t, new Vector3(x, 0, 0), new Vector3(.14f, 1.19f, .54f), "weathered_planks*#3c2418", false); G.Box(t, new Vector3(0, .68f, 0), new Vector3(.5f, .1f, .1f), "weathered_planks*#3c2418", false); foreach (var x in new[] { -.17f, .2f }) G.Box(t, new Vector3(x, .58f, 0), new Vector3(.08f, .2f, .08f), "green_metal_rust*#e0b060", false); Art.Lamp(t, Vector3.up, "#ff4a30", 6, 8); });
        Kit.Kind("s3_slab", e => { var t = e.transform; G.Box(t, default, new Vector3(2.4f, .5f, 1.8f), "snow_02*#a8c4d4"); G.Box(t, new Vector3(.3f, .1f, .2f), new Vector3(1.7f, .55f, 1.9f), "snow_02*#c4dae6", false, new Vector3(0, 34, 0)); e.gameObject.AddComponent<SlabTrail>(); });
        Kit.Kind("s3_crack", e => { var t = e.transform; var r = new System.Random(9); for (int i = 0; i < 30; i++) { float a = i / 30f * 6.283f, d = 7 + (float)r.NextDouble() * 5; float s = 1.6f + (float)r.NextDouble() * 2.6f; G.Box(t, new Vector3(Mathf.Sin(a) * d, .1f, Mathf.Cos(a) * d), new Vector3(s * 1.3f, .5f, s), "snow_02*#a9c3d2", false, new Vector3(-12 - (float)r.NextDouble() * 32, a * Mathf.Rad2Deg, r.Next(-14, 14))); } for (int i = 0; i < 14; i++) Drift(t, new Vector3(r.Next(-11, 11), 0, 4 + r.Next(0, 9)), new Vector3(5, 1.8f, 4), i * 40); });
        Kit.Kind("s3_deck", e => { var t = e.transform; G.Box(t, new Vector3(0, -3.2f, 0), new Vector3(25, 5.6f, 25), "castle_wall_slates@4"); G.Box(t, new Vector3(0, -.2f, 0), new Vector3(26, .4f, 26), "weathered_planks@3*#8a7866"); var r = new System.Random(3);
            for (int s = -1; s <= 1; s += 2) { for (int i = 0; i < 7; i++) G.Box(t, new Vector3(s * 12.7f, .6f, -12 + i * 4), new Vector3(.28f, 1.3f, .28f), "weathered_planks*#6b5a48"); G.Box(t, new Vector3(s * 12.7f, 1.15f, 0), new Vector3(.16f, .2f, 25), "weathered_planks*#6b5a48"); G.Box(t, new Vector3(s * 12.7f, 1.28f, 0), new Vector3(.22f, .08f, 25), "snow_02", false); for (int i = 0; i < 8; i++) Drift(t, new Vector3(s * (12 + (float)r.NextDouble()), -.05f, -12 + i * 3.4f), new Vector3(2.4f, .7f + (float)r.NextDouble() * .6f, 4.2f), i * 9); }
            G.Box(t, new Vector3(0, .9f, -12.7f), new Vector3(25.6f, 1.8f, .4f), "weathered_planks@2*#6b5a48"); G.Box(t, new Vector3(0, 1.85f, -12.7f), new Vector3(25.8f, .14f, .6f), "snow_02", false); for (int i = 0; i < 9; i++) Drift(t, new Vector3(-12 + i * 3, 0, -12.2f), new Vector3(4, 1.5f, 1.9f)); for (int i = 0; i < 9; i++) Shape.Patch(t, new Vector3(r.Next(-10, 11), .012f, r.Next(-11, 12)), 2.6f + r.Next(0, 4), 2.4f + r.Next(0, 3), "snow_02@2", i, .07f);
            foreach (var p in new[] { new Vector3(-11.6f, 0, 11.4f), new Vector3(11.6f, 0, 11.4f), new Vector3(-11.6f, 0, -10.6f), new Vector3(11.6f, 0, -10.6f) }) { Shape.Far(Art.Model(t, "street_lamp_01", p, 4.6f, default, false, true), 2); Art.Lamp(t, p * .95f + Vector3.up * 4, "#ffb878", 9, 15, p.x > 0 && p.z < 0); }
            Shape.Barrels(t, new Vector3(10, 0, -9), 40); Art.Model(t, "wooden_crate_02", new Vector3(-10.4f, 0, -10.2f), 1.5f, new Vector3(0, 15, 0), true, true); for (int i = 0; i < 18; i++) { float a = i / 18f * 6.283f; Drift(t, new Vector3(Mathf.Sin(a) * 16.5f, Ice - .3f, Mathf.Cos(a) * 16.5f), new Vector3(9, 2.6f + (float)r.NextDouble() * 1.6f, 6), a * Mathf.Rad2Deg); } Shape.Bake(t); });
        Kit.Kind("s3_lake", e => { var t = e.transform; Shape.Water(t, Ice, "#0d1a22", .08f, 0); Land(t); var r = new System.Random(12); for (int i = 0; i < 46; i++) { float a = (float)r.NextDouble() * 6.283f, d = 20 + (float)r.NextDouble() * 62; var p = new Vector3(Mathf.Sin(a) * d, Ice, 45 + Mathf.Cos(a) * d); if (p.z < 17 && Mathf.Abs(p.x) < 18) continue; if (i % 3 == 0) Drift(t, p, new Vector3(7 + r.Next(0, 8), .5f + (float)r.NextDouble() * .8f, 3 + r.Next(0, 4)), r.Next(0, 180)); else G.Box(t, p, new Vector3(2 + r.Next(0, 4), .3f, 1.5f + r.Next(0, 3)), "snow_02*#b4cad6", false, new Vector3(r.Next(-16, 16), r.Next(0, 180), r.Next(-10, 10))); }
            for (int i = 0; i < 0; i++) { float a = (i / 11f) * 6.283f + .2f; var p = new Vector3(Mathf.Sin(a) * 125, Ice - 3, 45 + Mathf.Cos(a) * 130); Shape.Far(Art.Model(t, "boulder_01", p, 52, new Vector3(0, i * 67, 0), false, true), 3, false); Drift(t, p * .88f + new Vector3(0, 0, 5), new Vector3(46, 13, 24), a * Mathf.Rad2Deg); }
            for (int i = 0; i < 10; i++) { float a = i * .63f + .3f; var p = new Vector3(Mathf.Sin(a) * 74, Ice - 1, 45 + Mathf.Cos(a) * 72); if (p.z < 5 && Mathf.Abs(p.x) < 25) continue; Shape.Far(Art.Model(t, "boulder_01", p, 7 + i % 4 * 2, new Vector3(0, i * 71, 0), false, true), 4); Drift(t, p, new Vector3(13, 3, 10), i * 40); }
            Shape.Far(Art.Model(t, "dutch_ship_large_01", new Vector3(-29, Ice - 1.6f, 32), 16, new Vector3(5, 38, 11), false, true), 3); Drift(t, new Vector3(-29, Ice, 30), new Vector3(15, 2, 8), 38); Art.Lamp(t, new Vector3(-26, 1, 29), "#ffa860", 9, 18); Shape.Far(Art.Model(t, "dutch_ship_large_01", new Vector3(48, Ice - 3, 98), 46, new Vector3(0, 65, 7), false, true), 2, false); Drift(t, new Vector3(48, Ice, 93), new Vector3(48, 5, 15), 10); Art.Lamp(t, new Vector3(42, 7, 86), "#ffa860", 30, 30); Shape.Bake(t); e.gameObject.AddComponent<Snow>(); });
    }
    class SlabTrail : View { float n; public override void Tick(float dt) { if ((n -= dt) < 0) { n = .08f; Fx.Puff(transform.position, G.Hex("#eaf1f8"), 1, .9f, .5f, 1.2f); } } }

    // ---------- where he is: pure functions of time, so the bot can lead him ----------
    static float DiveK(float t) { float a = t * .5f; int lap = Mathf.FloorToInt(a / (2 * Mathf.PI)); if (lap % 2 != 1) return 0; float d = Mathf.Abs(a - lap * 2 * Mathf.PI - Mathf.PI) / 1.7f; return d >= 1 ? 0 : Mathf.Pow(Mathf.Cos(d * Mathf.PI / 2), 2); }
    Vector3 FlyPos(float t) { float a = t * .5f, b = DiveK(t); var p = new Vector3(Mathf.Sin(a) * 24 + Mathf.Sin(t * 1.7f) * low * .8f, 16.5f - low * 1.3f + Mathf.Sin(a * 1.3f) * 2.4f + Mathf.Sin(t * 2.1f) * low * .6f, 50 + Mathf.Cos(a) * 11); p.z -= 35 * b; p.y = Mathf.Lerp(p.y, 11.5f, b); return p; }
    Vector3 CrashPos(float t) { var touch = new Vector3(Mathf.Clamp(from.x * .5f, -12, 12), Ice + 1.7f, 64); if (t < 2.6f) { float u = t / 2.6f; var p = Vector3.Lerp(from, touch, u); p.y = Mathf.Lerp(from.y, touch.y, u * u) + Mathf.Sin(u * 3.1416f) * 2.5f; return p; } float s = Mathf.Clamp01((t - 2.6f) / 2.2f); s = 1 - (1 - s) * (1 - s); var end = new Vector3(Halt.x, Ice + 1.7f, Halt.z); return Vector3.Lerp(Vector3.Lerp(touch, end, s), Halt, Mathf.SmoothStep(0, 1, (t - 5.4f) / 1.4f)); }
    Quaternion Prone(System.Func<float, Vector3> f, float t) { var d = f(t + .06f) - f(t - .06f); if (d.sqrMagnitude > 1e-3f) dir = d.normalized; var acc = (f(t + .3f) + f(t - .3f) - 2 * f(t)) / .09f; acc.y = 0; var up = Vector3.up * 11 + Vector3.ClampMagnitude(acc, 14); up = Vector3.ProjectOnPlane(up, dir).normalized; return Quaternion.LookRotation(-up, dir); }
    static Quaternion Facing => Quaternion.Euler(0, 180, 0);

    public override void Slip() { if (mode == M.Fly && told > 0 && !won) { told--; pilot.Set("told", told); SayHim("As I was saying. An aeroplane."); } }
    // ---------- on the ice: both wings have to come down at the same time before he can see the goose ----------
    void Ear() { var g = Core.Grab(ear, 4, 2.9f); g.shakeEvery = 2.6f - 1.2f * Core.Crowd; g.latch = f => { Kit.Say(told == 0 ? "Sir." : "Sir. Again.", ear.pos + Vector3.up * 1.6f, .7f); Kit.Sound("mumble", ear.pos); nextSay = Time.time + .9f; }; g.pull = (f, k) => { if (Time.time < nextSay) return; nextSay = Time.time + 1.1f; line = line % (Lines.Length - 1) + 1; Kit.Say(Lines[line], ear.pos + Vector3.up * 1.6f, .7f); Kit.Sound("mumble", ear.pos, 1.2f); }; g.done = f => Tell(); }
    void Cuff(int i) { var h = Kit.Spawn("s3_ear", new Vector3(0, -40, 48), null, -1); cuffs[i] = h; h.Set("mark", "sleeve"); var g = Core.Grab(h, 4.2f, 2.1f); g.shakeEvery = 3; g.latch = f => { Kit.Say("Let go of my wing.", pilot.pos + Vector3.up * 10, 1.5f); }; g.done = f => { pinned[i] = 60; pinner[i] = f; Core.Big("groan", 0.6f, h.pos, 1.5f); Kit.Quake(.3f); if (Folded) Fold(); }; }
    void Fold() { folded = 60; pilot.Set("fold", 1); ((Grip)face.tag).on = true; SayHim("Who has taken my wings."); Kit.Quake(.7f); foreach (var f in pinner) if (f != null && f.mode == Mode.Cling) Core.Reel(f); }
    void Unpin(int i) { pinned[i] = 0; if (pinner[i] != null && pinner[i].mode == Mode.Cling && pinner[i].hold) { pinner[i].hold = false; Core.Shake(pinner[i], new Vector3(0, 12, -16)); } pinner[i] = null; if (cuffs[i]) { var g = (Grip)cuffs[i].tag; g.work = 0; g.on = true; } Kit.Sound("whoosh", pilot.pos, 1.5f); }
    void TakeOff() { for (int i = 0; i < 2; i++) { if (pinned[i] > 0) Unpin(i); foreach (var x in Core.All.ToList()) if (x.mode == Mode.Cling && x.grip == cuffs[i]) Core.Shake(x, new Vector3(0, 12, -16)); if (cuffs[i]) cuffs[i].Remove(); } ((Grip)face.tag).on = false; Kit.MoveTo(face, new Vector3(0, -40, 48)); mode = M.Fly; told = 2; Core.Note("Too slow, he took off again! Tell him once more", null); pilot.Set("told", 2); pilot.Set("m", 0); pilot.Set("wind", 0); wind = 0; cracked = stopped = false; earBack = 2; ear = Kit.Spawn("s3_ear", pilot.pos, null, -1); Ear(); ((Grip)ear.tag).on = false; ph = Mathf.PI * 4 - .4f; cool = 4; SayHim("Wheels up."); Core.Big("propeller", 0.8f, pilot.pos, 2); Kit.Quake(.8f); }
    public override void Load() {
        junk.Clear(); sob = 0; mode = M.Fly; told = line = 0; dived = -1; ph = mt = low = wind = engine = nextSay = remark = earBack = 0; cool = 9; cracked = stopped = false; goose = null; from = Vector3.zero; dir = Vector3.right; q = Quaternion.identity; waterY = Ice; splash = "#f2f7fc";
        Kit.Env("winter_lake_01", 2.1f, "#ffcfa0", 17, 48, "#8493a4", 60, 340, .55f, 0); 
        lake = Kit.Spawn("s3_lake", Vector3.zero, null, 0); Kit.Spawn("s3_deck", Vector3.zero, null, 0, "amb", "wind:.55", "room", "mountains", "floor", "wood"); Core.Cannon(new Vector3(0, 0, 3.5f));
        Core.Item("goose", new Vector3(-5, 1, -8), 150); Core.Item("umbrella", new Vector3(7, 1, -7));
        pilot = Kit.Spawn("s3_pilot", FlyPos(0), Prone(FlyPos, 0), -1, "m", 0); ear = Kit.Spawn("s3_ear", FlyPos(0), null, -1); face = Kit.Spawn("s3_face", new Vector3(0, -40, 48), null, -1);
        wave = 20; off = 0; folded = 0; for (int i = 0; i < 2; i++) { cuffs[i] = null; pinned[i] = 0; pinner[i] = null; } Ear();
        var z = Core.Grab(face, 6); z.on = false; z.enter = Face;
    }
    Ent lake; void SayHim(string s, float size = 3) { Kit.Say(s, pilot.pos + Vector3.up * 8, size * .6f); Core.Big("groan", 0.6f, pilot.pos, 1.2f); }
    void Tell() {
        told++; pilot.Set("told", told); SayHim(Denials[Mathf.Min(told, 3) - 1]); Core.Big("cough", 0.65f, pilot.pos, 1.8f); Kit.Puff(ear.pos, "#55565a", 3, 12); cool = 5; earBack = 3.5f + 2.5f * Core.Crowd; if (told < 3) return;
        from = FlyPos(ph); mode = M.Crash; pilot.Set("loop", ""); mt = 0; pilot.Set("m", 1); Core.Big("propeller", 0.8f, pilot.pos, 2);
    }
    bool Face(string what, Flyer f, Ent item) {
        if (mode != M.Kneel) return false; if (what != "goose") { Remark(what); if (what != "friend") Core.Note("That doesn't convince him. Show him a real bird: the goose", face); return false; }
        mode = M.End; mt = 0; ((Grip)face.tag).on = false; pilot.Set("wind", 0); pilot.Set("loop", ""); pilot.Set("m", 3); lake.Set("heavy", 1); goose = Kit.Spawn("s3_goose", face.pos + Vector3.back * 3, null, -1); Kit.MoveTo(face, new Vector3(0, -40, 48)); Kit.Sound("honk", goose.pos, 2); Kit.Puff(goose.pos, "#ffffff", 1.5f, 10); Kit.Say("...", pilot.pos + Vector3.up * 9, 2.2f); Win(28); return true;
    }
    void Remark(string what) { if (Time.time < remark || mode == M.End) return; remark = Time.time + 2.2f; switch (what) { case "anvil": SayHim("Turbulence."); break; case "mattress": SayHim("Soft cloud."); break; case "umbrella": SayHim("Parachutes are for passengers."); break; case "propane": SayHim("Ah. Fuel."); break; case "keg": SayHim("Not while flying."); break; case "goose": SayHim("A colleague."); break; default: SayHim(mode == M.Kneel ? "That one cannot fly either." : "Bird strike."); break; } }
    public override void Hit(string what, Flyer f, Ent item, Ent target, Vector3 at, float speed) { if (target == pilot && pilot) { Remark(what); Kit.Sound("ow", at, 1.6f); } }

    void Throw(string kind, Vector3 a, float secs) {
        var to = Core.Aim(secs); var b = Kit.Spawn(kind, a, Random.rotation, 30); b.rb.linearDamping = 0; b.rb.linearVelocity = Lob(a, to, secs); b.rb.angularVelocity = Random.insideUnitSphere * 4;
        b.onHit = (o, s, at) => { if (o == pilot || o.kind == kind || b.gone) return; Core.Blast(at, 5, 10); if (kind == "s3_slab") { Kit.Fx("splash", at, 1, splash); Core.Big("ice", 0.6f, at, .8f); } else { Kit.Burst(at, "#e8e0d0", 22); Kit.Burst(at, "#7a3a3a", 14); } b.Remove(); }; junk.Add((b, Time.time + 7));
    }
    readonly List<(Ent e, float end)> junk = new List<(Ent, float)>();
    public override void Tick(float dt) {
        mt += dt; if (mode == M.Fly || mode == M.Kneel) if ((wave -= dt) < 0) { wave = Mathf.Max(11, 20 - told * 2 - N * .5f); Core.Surge(3, "#f2f7fc"); }
        for (int i = junk.Count - 1; i >= 0; i--) { var j = junk[i]; if (!j.e || j.e.gone) junk.RemoveAt(i); else if (Time.time > j.end || j.e.pos.y < Ice - .5f) { Kit.Fx("splash", j.e.pos, 1, splash); j.e.Remove(); junk.RemoveAt(i); } }
        switch (mode) { case M.Fly: Flying(dt); break; case M.Crash: Crashing(dt); break; case M.Kneel: Kneeling(dt); break; default: Ending(dt); break; }
    }
    /// The noise is his mouth, but he does it very well. Rougher every time he is told.
    void Engine(float dt, float vol) { if ((engine -= dt) > 0) return; engine = .3f; bool gap = told > 0 && Random.value < told * .1f; pilot.Set("loop", "engine:" + Kit.S(gap ? .1f : Mathf.Round(Mathf.Min(1, vol * .55f) * 10) / 10) + ":" + Kit.S(.95f - told * .12f)); }
    void Flying(float dt) {
        ph += dt * Rate; low = Mathf.MoveTowards(low, told, dt * .4f); var p = FlyPos(ph); q = Prone(FlyPos, ph); Kit.MoveTo(pilot, p, q); Kit.MoveTo(ear, p + q * EarAt, q); float k = DiveK(ph); Engine(dt, 1 + k);
        var g = (Grip)ear.tag; if (!g.on && (earBack -= dt) < 0) { g.work = 0; g.need = 2.9f; g.on = true; Kit.Sound("pop", ear.pos, 1.2f); }
        int lap = Mathf.FloorToInt(ph * .5f / (2 * Mathf.PI)); if (k > .08f && dived != lap) { dived = lap; Core.Big("propeller", 0.8f, p, 2); SayHim("Cleared to land."); Core.Note("He is flying right over the deck! Get out from under him, or hold on to the cannon", pilot, 5); }
        if (k > .75f) { foreach (var x in Kit.players.ToList()) if (Core.F(x).mode == Mode.Deck && x.up && x.grounded && Core.F(x).heave == null && Mathf.Abs(x.pos.x - p.x) < 4) { Core.Hurt(x, new Vector3(dir.x * 9, 6, Random.Range(-4f, 1f)), 1.8f); Kit.Sound("whoosh", x.pos, 1.2f); } if (Random.value < dt * 14) Kit.Puff(new Vector3(p.x, .4f, Random.Range(-9f, 9f)), "#f2f7fc", 2.2f, 4); }
        cool -= dt; if (cool < 0 && k <= 0) { cool = Mathf.Max(2.6f, 6 - N * .35f - told * .7f) * (1 - .35f * Core.Crowd); Kit.Say("Your luggage.", p + Vector3.down * 3, 1.5f); Kit.Sound("whoosh", p, 1.4f); int n = 1 + (N + told) / 2; for (int i = 0; i < n; i++) Throw("s3_case", p + Vector3.down * 4 + dir * (i * 3 - 3), 2.7f + i * .3f); }
    }
    void Crashing(float dt) {
        var p = CrashPos(mt); if (mt < 4.6f) q = Quaternion.Slerp(q, Prone(CrashPos, mt), dt * 5); else if (mt > 5.4f) { if (!stopped) { stopped = true; pilot.Set("m", 2); SayHim("Perfect landing."); } q = Quaternion.Slerp(q, Facing, dt * 4); } Kit.MoveTo(pilot, p, q); Kit.MoveTo(ear, p + q * EarAt, q);
        if (mt > 2.6f && !cracked) { cracked = true; Kit.Quake(1.1f); Core.Big("ice", 0.6f, p, 2); Core.Big("boom", 0.7f, p, 1); for (int i = 0; i < 5; i++) Kit.Fx("splash", p + new Vector3(i * 3 - 6, 0, Random.Range(-3, 3)), 1, splash); }
        if (mt > 2.6f && mt < 4.8f && Random.value < dt * 16) { Kit.Fx("splash", p + new Vector3(Random.Range(-6f, 6f), -1, Random.Range(-3f, 3f)), 1, splash); Kit.Quake(.4f); }
        if (mt > 7) { mode = M.Kneel; mt = 0; cool = 3; off = 0; folded = 0; ear.Remove(); Cuff(0); Cuff(1); var c = new Vector3(Halt.x, Ice, Halt.z); if (!Kit.ents.Values.Any(x => x.kind == "s3_crack" && !x.gone)) Kit.Spawn("s3_crack", c, null, 0); Core.Big("ice", 0.6f, c, 1.6f); }
    }
    static Vector3 KneelPos(float t) => Halt + new Vector3(Mathf.Sin(t * .5f) * 1.2f, Mathf.Abs(Mathf.Sin(t * 1.1f)) * .35f, 0);
    void Kneeling(float dt) {
        var p = KneelPos(mt); Kit.MoveTo(pilot, p, Facing * Quaternion.Euler(0, 0, Mathf.Sin(mt * .5f) * 4)); Kit.MoveTo(face, p + Facing * FaceAt, Facing); Engine(dt, 1.4f); if (Random.value < dt * 3) Kit.Puff(new Vector3(p.x + Random.Range(-7f, 7f), Ice + .5f, p.z + 2), "#f2f7fc", 2.5f, 4);
        for (int i = 0; i < 2; i++) { var c = CuffAt[i]; if (pinned[i] > 0 || folded > 0) c = new Vector3(c.x * .5f, 0, 3.5f); if (cuffs[i]) Kit.MoveTo(cuffs[i], p + Facing * c, Facing); if (folded <= 0 && pinned[i] > 0 && (pinned[i] -= dt) <= 0) Unpin(i); }
        pilot.Set("pin", (pinned[0] > 0 ? 1 : 0) + (pinned[1] > 0 ? 2 : 0));
        if (folded > 0) { if ((folded -= dt) <= 0) { pilot.Set("fold", 0); ((Grip)face.tag).on = false; Unpin(0); Unpin(1); SayHim("Ah. There they are."); } } else { if (!Core.All.Any(x => x.mode == Mode.Cling)) off += dt; if (off > 85 && off - dt <= 85) SayHim("Runway clear."); if (off > 90) { pilot.Set("pin", 0); TakeOff(); return; } if (off > 83) Kit.Quake(.15f); }
        if (mt % 11 < dt) SayHim(Random.value < .5f ? "Requesting take-off." : "Have you ever seen anything fly? Like this.", 2.5f);
        cool -= dt; if (cool < 1.1f && wind == 0) { wind = 1; pilot.Set("wind", 1); Core.Big("groan", 0.6f, p, 1.6f); Core.Big("ice", 0.6f, p, .8f); } if (cool < 0) { cool = Mathf.Max(2.8f, 5.5f - N * .3f) * (1 - .2f * Core.Crowd); wind = 0; pilot.Set("wind", 0); int n = 1 + N / 2; for (int i = 0; i < n; i++) Throw("s3_slab", p + new Vector3(-4 + i * 2.6f, 9, -4), 2.5f + i * .3f); }
    }
    static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
    float sob;
    void Ending(float dt) {
        // kneel, sit down on the ice, get up, turn round, walk home
        float sit = Ice + 1.5f, stand = Ice + H / 2; var p = Halt; p.y = Mathf.Lerp(Mathf.Lerp(Halt.y, sit, S(8.5f, 10.5f, mt)), stand, S(15, 17, mt)); p.z += Mathf.Max(0, mt - 17) * 4.2f; Kit.MoveTo(pilot, p, Quaternion.Euler(0, 180 * (1 - S(15.4f, 17.6f, mt)), 0));
        if (goose && !goose.gone) { float a = mt * 1.9f, r = 5 + Mathf.Max(0, mt - 5) * 2.5f; Vector3 At(float x) => new Vector3(Mathf.Sin(x * 1.9f) * (5 + Mathf.Max(0, x - 5) * 2.5f), 8.5f + Mathf.Max(0, x - 5) * 1.8f + Mathf.Sin(x * 3) * .5f, Halt.z - 1 - Mathf.Cos(x * 1.9f) * (5 + Mathf.Max(0, x - 5) * 1.5f)); var g = At(mt); Kit.MoveTo(goose, g, Quaternion.LookRotation(At(mt + .1f) - g)); if (Random.value < dt * .8f) Kit.Sound("honk", g, 1.3f); if (mt > 19) goose.Remove(); }
        void Once(float at, System.Action go) { if (mt >= at && mt - dt < at) go(); }
        Once(3, () => Kit.Say("It flaps.", p + Vector3.up * 9, 3)); Once(6, () => { Kit.Say("I do not flap.", p + Vector3.up * 9, 1.7f); Core.Big("cough", 0.65f, p, 1.6f); }); Once(10.3f, () => { Kit.Quake(.5f); Kit.Fx("splash", new Vector3(p.x, Ice, p.z), 1, splash); Kit.Sound("land", p, 2); }); Once(15.5f, () => Core.Big("inhale", 0.6f, p, 2)); Once(18.6f, () => { Kit.Say("I will walk.", p + Vector3.up * 11, 1.7f); Kit.Sound("cheer", Kit.spawn, 1); });
        if (mt > 10.3f && mt < 15 && (sob -= dt) < 0) { sob = 1.15f; Core.Big("cry", 0.6f, p, 2); } if (mt > 17 && (sob -= dt) < 0) { sob = 1.2f; Kit.Sound("land", p, 1.2f); Kit.Puff(new Vector3(p.x, Ice + .2f, p.z), "#f2f7fc", 1.8f, 6); Kit.Quake(.12f); }
    }

    // ---------- bot ----------
    public override (string, Ent) Aim() => mode == M.Fly ? (told == 0 ? "The Pilot thinks he is a plane. Fly to the glowing headphone on his ear and tell him he is not" : told == 1 ? "He doesn't believe you. Tell him again at the glowing headphone, 2 more times" : "He has his doubts now. Tell him once more at the glowing headphone", ear) : mode == M.Crash ? ("He is coming down!", pilot) : mode == M.Kneel && folded <= 0 ? (pinned[0] > 0 || pinned[1] > 0 ? "One arm is down. Pull the other sleeve down too" : "He wants to take off again. Pull down both his sleeves", cuffs[pinned[0] > 0 ? 1 : 0]) : ("Show him the goose", face);
    public override (string, string) Load(string i) => ("Now show him what a real bird looks like. Bring the goose", "his face");
    public override string UseOf(string i) => i == "goose" ? "a real bird, for the end" : "makes you glide";
    public override string State => $"{mode} told {told} pins {pinned[0]:0},{pinned[1]:0} fold {folded:0} off {off:0}";
    public override string BotItem() => mode == M.Fly || mode == M.Kneel && (folded < 5) ? null : "goose";
    public override Vector3 BotAim(float s) {
        if (mode == M.Fly) return FlyPos(ph + s * Rate) + Prone2(ph + s * Rate) * EarAt; if (mode == M.Kneel) { int w = pinned[0] > 0 ? 1 : 0; return KneelPos(mt + s) + Facing * (folded > 0 ? FaceAt : CuffAt[w]); } return Halt + Facing * FaceAt;
    }
    Quaternion Prone2(float t) { var keep = dir; var r = Prone(FlyPos, t); dir = keep; return r; }
}
