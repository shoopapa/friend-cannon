// Level 2: a flooded quarry in cold rain. Boss: THE WEATHERMAN. His suit is a storm and the buttons hold it in.
using System.Collections.Generic; using System.Linq; using UnityEngine; using Random = UnityEngine.Random;
public class Stage2 : Stage {
    const float Tall = 23; const int Buttons = 4; // rain, wind, hail, lightning
    Ent man, rain, zone, brolly; Rig rig; readonly List<Ent> buttons = new List<Ent>(); readonly List<float> turn = new List<float>(); readonly List<(float at, System.Action go)> later = new List<(float, System.Action)>();
    int off, casts, flinches; float time, hailCool, boltCool, gustT, suckT, flinchCool, calm, sink; bool sucking, sheltered; float gust;
    static readonly (string bone, Vector3 off)[] Spots = { ("Spine", new Vector3(.6f, 0, 2.5f)), ("Spine1", new Vector3(-.6f, .3f, 2.65f)), ("Spine2", new Vector3(.65f, .3f, 2.65f)), ("Spine2", new Vector3(-.65f, 2, 2.4f)) };

    float wave, warm, sew; bool guard, told; const float Cycle = 11;
    public override string Pest => "Bird_Duck_Male_01"; float rage = -99; /* two or more players: after each button he crosses his arms and hails for a while */ bool Shut(float t) => t < rage && t > rage - 8 * Core.Crowd || t > 10 && (off < Buttons ? t % Cycle > 8 : t % Cycle > 8.2f); public override bool BotReady(float s) => !Shut(time + s) && !Shut(time + s + .3f);
    /// He finds a button and sews it back on: that weather is his again.
    public override void Slip() { if (off <= 0 || off >= Buttons || won) return; int i = buttons.FindIndex(x => !x || x.gone); if (i < 0) return; off--; sew = 0; Core.Note("He sewed a button back on. Don't let him rest", null); man.Set("off", off); buttons[i] = MakeButton(i); turn[i] = 0; Core.Big("metal", 0.8f, man.pos + Vector3.up * 14, 2); Core.Big("groan", 0.55f, man.pos + Vector3.up * 14, 1); if (off < 1) rain.Set("rain", 1); if (off < 2) { rain.Set("wind", 0); gustT = 0; } }
    Ent MakeButton(int k) { var b = Kit.Spawn("s2_button", new Vector3(0, -30, 46), Quaternion.Euler(0, 180, 0), -1); Kit.Scale(b, 1.3f); var g = Core.Grab(b, 3.4f, 2.7f); g.latch = f => { Core.Big("metal", 0.8f, b.pos, .8f); Kit.Sound("ow", b.pos); }; g.pull = (f, u) => turn[k] = u; g.done = f => Unbutton(k); return b; }
    /// Arms across the chest: anything flying at him is slapped away.
    void Guard(float dt) {
        bool pre = Shut(time + .9f); if (pre && !told) { told = true; Core.Big("groan", 0.55f, man.pos + Vector3.up * 14, 1.6f); man.Set("guard", 1); } bool g = Shut(time); if (!pre) told = false; if (g != guard) { guard = g; if (!g) man.Set("guard", 0); else foreach (var x in Core.All.ToList()) if (x.mode == Mode.Cling && x.caught <= 0 && Random.value < .5f + .1f * Core.Crowd && off < Buttons) Core.Catch(x); }
        if (guard) { var c = man.pos + Vector3.up * 15 + Vector3.back * 3; foreach (var x in Core.All.ToList()) if (x.mode == Mode.Fly && !x.hit && (x.p.pos - c).magnitude < 9) { Core.Swat(x); Core.Note("He slaps you away while his arms are crossed. Fire when he opens them", man); man.Set("flinch", ++flinches); } }
    }
    class ManView : View {
        public Rig rig; public Light[] inner; float n, shut, drip, cold, cast, seenCast, flinch, seenFlinch, happy, suck, flash;
        public override void Tick(float dt) {
            var T = rig.transform; Vector3 W(float x, float y, float z) => T.rotation * new Vector3(x, y, z); int left = Buttons - (int)e.Num("off"); bool storm = left > 0;
            if (e.Num("cast") != seenCast) { seenCast = e.Num("cast"); cast = 1; } if (e.Num("flinch") != seenFlinch) { seenFlinch = e.Num("flinch"); flinch = 1; } cast = Mathf.MoveTowards(cast, 0, dt * .6f); flinch = Mathf.MoveTowards(flinch, 0, dt * .9f);
            cold = Mathf.MoveTowards(cold, storm || e.Num("happy") > 0 ? 0 : 1, dt * .6f); happy = Mathf.MoveTowards(happy, e.Num("happy"), dt * .5f); suck = Mathf.MoveTowards(suck, e.Num("suck"), dt * 1.4f);
            float sh = cold * (1 - happy) * Mathf.Sin(t * 41) * 1.6f, br = Mathf.Sin(t * 1.1f) * 2, sigh = happy * Mathf.Sin(t * .9f) * 4;
            rig.Bend("Spine", new Vector3(cold * 7 + br * .5f - suck * 8, sh, 0)); rig.Bend("Spine1", new Vector3(cold * 7 + br * .5f - suck * 8 - sigh * .5f, flinch * 12 * Mathf.Sin(t * 20), 0)); rig.Bend("Head", new Vector3(cold * 26 * (1 - suck) - suck * 14 + flinch * 12 - happy * 6, sh * 2 + (storm ? Mathf.Sin(t * .5f) * 14 : 0), happy * Mathf.Sin(t * 1.5f) * 6));
            rig.Jaw(Mathf.Max(suck, flinch * .7f, cast * .4f, cold * (.12f + .1f * Mathf.Sin(t * 38)), happy * .2f));
            float ease = Mathf.Sin(cast * Mathf.PI); shut = Mathf.MoveTowards(shut, e.Num("guard"), dt * 2.2f);
            for (int i = 0; i < 2; i++) { float s = i == 0 ? -1 : 1; string side = i == 0 ? "L " : "R ";
                var up = Vector3.Slerp(W(s * .55f, -.8f, .1f), W(s * .6f, .75f, .35f), ease); var fore = Vector3.Slerp(W(s * .15f, -.95f, .3f), W(s * .2f, .9f, .4f), ease); // proud, then conducting the weather
                up = Vector3.Slerp(up, W(s * .22f, -.7f, .7f), cold); fore = Vector3.Slerp(fore, W(-s * .8f, .15f, .55f), cold); // hugging himself
                if (i == 1) { up = Vector3.Slerp(up, W(.75f, .55f, .35f), Mathf.Max(suck, happy)); fore = Vector3.Slerp(fore, W(-.1f, 1, .15f), Mathf.Max(suck, happy)); }
                else if (happy > 0) { up = Vector3.Slerp(up, W(-.9f, .35f, .3f), happy); fore = Vector3.Slerp(fore, W(-.2f + Mathf.Sin(t * 5) * .5f, 1, .2f), happy); }
                up = Vector3.Slerp(up, W(s * .3f, -.55f, .8f), shut); fore = Vector3.Slerp(fore, W(-s * .95f, .25f, .35f), shut);
                rig.Aim(side + "UpperArm", up + W(0, 0, sh * .01f)); rig.Aim(side + "Forearm", fore); }
            if ((flash -= dt) < 0) { flash = Random.Range(.05f, .5f); foreach (var l in inner) l.intensity = storm && Random.value < .45f ? Random.Range(20, 75) * left / 4f : storm ? 3 : 0; }
            if (e.Num("warm") > 0 && Random.value < dt * 30) Fx.Fire(rig.Bone("L Hand").position + Vector3.up * .7f, 2, 1.8f, 3);
            if (storm && (n -= dt) < 0) { n = .05f + (4 - left) * .035f; string[] at = { "L UpperArm", "R UpperArm", "Spine2", "Spine1", "L Forearm", "R Forearm" }; var b = rig.Bone(at[Random.Range(0, at.Length)]); var p = b.position - T.forward * .5f; Fx.Puff(p, G.Hex(Random.value < .5f ? "#2a3138" : "#505b66"), 1, 5f, 1.1f, 2.2f); }
            if ((drip -= dt) < 0) { drip = .16f; var b = rig.Bone(Random.value < .5f ? "L UpperArm" : "R UpperArm"); if (happy < .5f) Fx.Burst(b.position + Random.insideUnitSphere, G.Hex("#8fa1ac"), 2, 1.2f, .05f);
                if (suck > .3f) { var mouth = rig.Bone("Head").position + T.forward * 1.5f; for (int i = 0; i < 3; i++) { float u = Random.value; Fx.Puff(mouth + (W(Random.Range(-14f, 14f), Random.Range(-2f, 14f), 26)) * u, G.Hex("#56616b"), 1, .5f + u * 4, .5f, .7f); } } }
        }
    }
    class RainView : View {
        Transform root; GameObject a, b; const float H = 24;
        static GameObject Sheet(Transform p, int seed) {
            var r = new System.Random(seed); float R() => (float)r.NextDouble(); var v = new List<Vector3>(); var tr = new List<int>();
            for (int i = 0; i < 1100; i++) { var c = new Vector3((R() - .5f) * 44, R() * H, (R() - .5f) * 44); if (c.x * c.x + c.z * c.z < 14) continue; /* a drop right in front of your nose is a white pole */ var s = Quaternion.Euler(0, R() * 360, 0) * Vector3.right * .004f; float l = .45f + R() * .5f; for (int k = 0; k < 2; k++) { int o = v.Count; var h = c + Vector3.up * k * H; v.Add(h - s); v.Add(h + s); v.Add(h + s + Vector3.up * l); v.Add(h - s + Vector3.up * l); tr.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2, o, o + 1, o + 2, o, o + 2, o + 3 }); } }
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetTriangles(tr, 0); m.SetNormals(v.Select(_ => Vector3.up).ToList()); m.bounds = new Bounds(Vector3.up * H, Vector3.one * 100); var g = new GameObject("rain"); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = Art.Mat("#aab8c2", .55f); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
        }
        public void Build() { root = new GameObject("rainroot").transform; root.SetParent(transform, false); a = Sheet(root, 3); b = Sheet(root, 8); }
        float lean, plop; public override void Tick(float dt) {
            float r = e.Num("rain", 1); a.SetActive(r > 0); b.SetActive(r > 1); if (r <= 0) return; lean = Mathf.Lerp(lean, e.Num("wind"), dt * 2); root.position = Kit.cam.transform.position + Vector3.down * 16; root.rotation = Quaternion.Euler(0, 0, lean * 2);
            a.transform.localPosition = Vector3.down * (t * 19 % H); b.transform.localPosition = Vector3.down * ((t * 23 + 7) % H);
            if ((plop -= dt) < 0) { plop = r > 1 ? .04f : .1f; Fx.Puff(new Vector3(Random.Range(-12f, 12f), .05f, Random.Range(-12f, 12f)), G.Hex("#a8b4bb"), 1, .22f, .3f, .3f); }
        }
    }
    class WarnView : View { public Light l; float n; public override void Tick(float dt) { l.intensity = (4 + t * 22) * (.6f + .4f * Mathf.Sin(t * (20 + t * 30))); if ((n -= dt) < 0) { n = .07f; Fx.Burst(transform.position + Random.insideUnitSphere * .8f, G.Hex("#cfe0ff"), 2, 3, .035f); Fx.Puff(transform.position + Vector3.up * .3f, G.Hex("#8ea2c4"), 1, 1.2f, 1.5f, .6f); } } }
    class BrollyView : View { public Transform canopy; public override void Tick(float dt) { float u = Mathf.Clamp01((t - .4f) * 1.6f), o = u >= 1 ? 1 + Mathf.Sin((t - 1) * 11) * .08f * Mathf.Exp(-(t - 1) * 2.5f) : u * u; canopy.localScale = new Vector3(Mathf.Lerp(.08f, 1, o), Mathf.Lerp(1.7f, 1, o), Mathf.Lerp(.08f, 1, o)); } }

    static void Terrace(Transform t, Vector3 a, Vector3 b, Vector3 back, int seed) {
        var r = new System.Random(seed); float R() => (float)r.NextDouble(); var d = b - a; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; int n = Mathf.CeilToInt(d.magnitude / 15);
        int m = Mathf.CeilToInt(d.magnitude / 24); for (int s = 0; s < 2; s++) for (int i = 0; i < m; i++) Shape.Far(Art.Model(t, "boulder_01", Vector3.Lerp(a, b, (i + .3f + s * .4f) / m) + back * (12 + s * 20) + Vector3.up * (-12 + s * 9), 46 + R() * 14, new Vector3(R() * 12 - 6, R() * 360, 0), false, true), 3, false);
        for (int s = 0; s < 1; s++) for (int i = 0; i < n; i++) { float h = 11 + R() * 2.5f; var p = Vector3.Lerp(a, b, (i + .5f) / n) + back * (s * 8 + 9 + R() * 4) + Vector3.up * (-9 + s * 10 + h / 2); G.Box(t, p, new Vector3(20, h, d.magnitude / n + 4), "cliff_side@11*#c9ccca", false, new Vector3(R() * 3, yaw + R() * 10 - 5, 0)); if (R() < .5f) Shape.Far(Art.Model(t, "boulder_01", p + Vector3.up * h / 2 - back * 8, 2.5f + R() * 4, new Vector3(0, R() * 360, 0), false), 4); }
    }
    static void Button(Transform t) {
        const string brass = "green_metal_rust*#ecc068"; Shape.Lathe(t, default, new Vector3(90, 0, 0), brass, Shape.Pts(0, -.14f, .56f, -.14f, .66f, -.04f, .66f, .1f, .58f, .18f, .5f, .17f, .44f, .08f, 0, .06f), 40);
        for (int i = 0; i < 4; i++) { var p = Quaternion.Euler(0, 0, i * 90 + 45) * Vector3.up * .19f; G.Cyl(t, p + Vector3.forward * .075f, .13f, .05f, "bitumen*#222222", false, new Vector3(90, 0, 0)); }
        G.Box(t, new Vector3(0, 0, .11f), new Vector3(.36f, .05f, .05f), "fabric_pattern_05@.2*#4a4a50", false, new Vector3(0, 0, 45)); G.Box(t, new Vector3(0, 0, .12f), new Vector3(.36f, .05f, .05f), "fabric_pattern_05@.2*#4a4a50", false, new Vector3(0, 0, -45));
        G.Cyl(t, new Vector3(0, 0, -.55f), .2f, .9f, "rusty_metal_02*#9a8a6a", false, new Vector3(90, 0, 0));
    }
    public override void Kinds() {
        Kit.Kind("s2_quarry", e => { var t = e.transform; Shape.Water(t, -3, "#142120", .4f);
            Terrace(t, new Vector3(-46, 0, -30), new Vector3(-46, 0, 100), Vector3.left, 1); Terrace(t, new Vector3(46, 0, -30), new Vector3(46, 0, 100), Vector3.right, 2); Terrace(t, new Vector3(-56, 0, 92), new Vector3(56, 0, 92), Vector3.forward, 3); Terrace(t, new Vector3(-56, 0, -26), new Vector3(56, 0, -26), Vector3.back, 4);
            for (int i = 0; i < 5; i++) Shape.Far(Art.Model(t, "boulder_01", new Vector3(-60 + i * 30, -6, 100 + i % 2 * 8), 40, new Vector3(0, i * 53, 0), false, true), 2, false);
            for (int i = 0; i < 16; i++) { float s = i % 2 == 0 ? -1 : 1; Shape.Far(Art.Model(t, "boulder_01", new Vector3(s * (38 + i % 3 * 2.5f), -4.5f, -8 + i * 6.3f), 4 + i % 4 * 1.7f, new Vector3(i * 9, i * 71, 0), false), 4); }
            for (int i = 0; i < 5; i++) Art.Lamp(t, new Vector3(i % 2 == 0 ? -36 : 36, 6 + i * 2, 20 + i * 15), "#ffb676", 14, 22); Shape.Bake(t); });
        Kit.Kind("s2_jetty", e => { var t = e.transform; const string wet = "concrete_floor_worn_02@4*#a3a8aa", rust = "rusty_metal_02*#8a6a54";
            G.Box(t, new Vector3(0, -6, 0), new Vector3(24, 12, 24), "concrete_wall_008@4*#85898a"); G.Box(t, new Vector3(0, .01f, 0), new Vector3(23.8f, .05f, 23.8f), wet, false); G.Box(t, new Vector3(0, -6.05f, -18), new Vector3(46, 12, 12.4f), "quarry_wall@6*#8a8b88");
            for (int i = 0; i < 6; i++) Shape.Patch(t, new Vector3(-9.5f + i * 7.3f % 19, .045f, -10 + i * 4.7f % 20), 2.2f + i % 3 * 1.3f, 1.8f + i % 2 * 1.6f, "#262b2c", i + 3, 0, .78f);
            for (int s = -1; s <= 1; s += 2) { for (int i = 0; i < 5; i++) if (i != 2) Shape.Far(Art.Model(t, "concrete_road_barrier", new Vector3(s * 11.4f, 0, -9 + i * 4.6f), 3, new Vector3(0, 90, 0), true, true), 4); G.Box(t, new Vector3(s * 8.4f, .16f, 11.7f), new Vector3(7, .32f, .45f), "weathered_planks*#5b5248"); }
            for (int i = 0; i < 6; i++) Art.Model(t, "old_tyre", new Vector3(-10 + i * 4, -1.3f, 12.15f), 1.3f, new Vector3(0, i % 2 * 9, 0), false);
            foreach (var x in new[] { -10.6f, 10.6f }) Shape.Lathe(t, new Vector3(x, 0, 10.4f), default, rust, Shape.Pts(.42f, 0, .4f, .1f, .24f, .18f, .22f, .55f, .38f, .68f, .38f, .8f, 0, .84f), 20, true);
            Shape.Far(Art.Model(t, "overhead_crane", new Vector3(-13, 0, -17), 11, new Vector3(0, 20, 0), true, true), 2); Art.Model(t, "Barrel_01", new Vector3(10, 0, -10.6f), 1.2f, default, true, true); Art.Model(t, "Barrel_01", new Vector3(9, 0, -11.2f), 1.2f, new Vector3(0, 70, 0), true, true); Art.Model(t, "wooden_crate_02", new Vector3(-10, 0, -9.6f), 1.5f, new Vector3(0, 14, 0), true, true); Art.Model(t, "wooden_crate_02", new Vector3(-9.9f, 0, -11.4f), 1.2f, new Vector3(0, 50, 0), true, true);
            G.Box(t, new Vector3(12, 1.8f, -18.5f), new Vector3(7, 3.6f, 5), "corrugated_iron_02@2*#7f8a88"); G.Box(t, new Vector3(12, 3.75f, -18.2f), new Vector3(7.8f, .15f, 6.4f), "corrugated_iron_02@2*#6d5a4c", true, new Vector3(5, 0, 0)); G.Box(t, new Vector3(11, 1.15f, -15.95f), new Vector3(1.1f, 2.3f, .1f), "weathered_planks*#53483c"); Art.Lamp(t, new Vector3(11, 2.9f, -15.3f), "#ffb870", 9, 12);
            foreach (var x in new[] { -11f, 11f }) { Shape.Far(Art.Model(t, "street_lamp_02", new Vector3(x, 0, -11.8f), 5.5f, new Vector3(0, x > 0 ? 180 : 0, 0), false, true), 2); Art.Lamp(t, new Vector3(x * .92f, 4.7f, -11), "#ffbd82", 14, 18, x > 0); }
            foreach (var x in new[] { -6f, 6f }) { Shape.Far(Art.Model(t, "Lantern_01", new Vector3(x, .32f, 11.7f), .55f, default, false, true), 3); Art.Lamp(t, new Vector3(x, .9f, 11.3f), "#ffae60", 4, 7); } Shape.Bake(t); });
        Kit.Kind("s2_man", e => { var r = Art.Human(e.transform, "Business_Male_01", default, Tall, default, "m_idle_breathe_01"); r.Hitboxes(); var v = e.gameObject.AddComponent<ManView>(); v.rig = r; v.inner = new[] { Art.Lamp(e.transform, new Vector3(-2.4f, 13, 1.8f), "#bcd0ff", 0, 12), Art.Lamp(e.transform, new Vector3(2.4f, 12, 1.8f), "#d6e2ff", 0, 12), Art.Lamp(e.transform, new Vector3(0, 9.5f, 2.6f), "#a9c2ff", 0, 11) }; });
        Kit.Kind("s2_button", e => { Button(e.transform); Art.Lamp(e.transform, new Vector3(0, 0, 1.3f), "#ffab50", 12, 6); });
        Kit.Kind("s2_loose", e => { Button(e.transform); var c = e.gameObject.AddComponent<SphereCollider>(); c.radius = .6f; });
        Kit.Kind("s2_spot", e => { Art.Lamp(e.transform, new Vector3(0, 2, 2), "#ffab50", 26, 16); });
        Kit.Kind("s2_hail", e => { G.Ball(e.transform, default, .95f, "snow_02*#cfe0ea"); G.Ball(e.transform, new Vector3(.22f, .12f, 0), .7f, "snow_02*#b9d0de", false); });
        Kit.Kind("s2_warn", e => { var v = e.gameObject.AddComponent<WarnView>(); v.l = Art.Lamp(e.transform, Vector3.up * .6f, "#bcd2ff", 4, 9); });
        Kit.Kind("s2_rain", e => e.gameObject.AddComponent<RainView>().Build());
        Kit.Kind("s2_brolly", e => { var t = e.transform; G.Cyl(t, new Vector3(0, 3, 0), .28f, 11, "rusty_metal_02*#99918a", false); G.Cyl(t, new Vector3(0, -2.6f, 0), .5f, 1.8f, "weathered_planks*#5a3a20", false); var c = new GameObject("canopy").transform; c.SetParent(t, false); c.localPosition = Vector3.up * 5.4f; Shape.Lathe(c, default, default, "fabric_pattern_05@1.5*#3a3f4c", Shape.Pts(8, 0, 7.1f, 1.4f, 5.2f, 2.5f, 2.7f, 3.2f, 0, 3.4f), 10, false, 0, true); for (int i = 0; i < 10; i++) { var q = Quaternion.Euler(0, i * 36, 0); G.Cyl(c, q * new Vector3(0, 1.55f, 4), .09f, 8.5f, "rusty_metal_02*#77736c", false, new Vector3(90 + 22, i * 36, 0)); } e.gameObject.AddComponent<BrollyView>().canopy = c; });
    }
    Ent ground;
    public override void Load() {
        off = casts = flinches = 0; rage = -99; time = suckT = flinchCool = calm = sink = gust = gustT = 0; hailCool = 9; boltCool = 3; sucking = sheltered = false; brolly = null; buttons.Clear(); turn.Clear(); later.Clear(); waterY = -3; splash = "#8d9c9c";
        Kit.Env("quarry_cloudy", 2.2f, "#d5e0ea", 36, 40, "#68747b", 25, 240, .75f); 
        ground = Kit.Spawn("s2_quarry", Vector3.zero, null, 0, "amb", "rain:.4,wind:.25,thunder*22:.4", "room", "mountains", "floor", "gravel"); Kit.Spawn("s2_jetty", Vector3.zero, null, 0); rain = Kit.Spawn("s2_rain", Vector3.zero, null, 0, "rain", 1); Core.Cannon(new Vector3(0, 0, 3.5f));
        Core.Item("umbrella", new Vector3(7, 1, -8)); Core.Item("goose", new Vector3(-4.5f, 1, -10), 150); Core.Item("propane", new Vector3(-7.5f, 1, -6.5f));
        man = Kit.Spawn("s2_man", new Vector3(0, -8.5f, 48), Quaternion.Euler(0, 180, 0), -1); rig = man.GetComponentInChildren<Rig>();
        for (int i = 0; i < Buttons; i++) { turn.Add(0); buttons.Add(MakeButton(i)); } wave = 17; warm = sew = 0; guard = told = false;
        zone = null;
    }
    void Unbutton(int k) {
        if (won) return; var b = buttons[k]; var at = b.pos; off++; sew = 0; man.Set("off", off); if (Core.Crowd > 0) { rage = time + 1.2f + 8 * Core.Crowd; hailCool = 1.4f; Core.Note("That made him angry! Dodge the hail and wait until he opens his arms", man, 5); } var l = Kit.Spawn("s2_loose", at + Vector3.back * 2, b.transform.rotation, 25); l.rb.linearVelocity = new Vector3(Random.Range(-5f, 5f), 9, -9); l.rb.angularVelocity = Random.insideUnitSphere * 12; b.Remove();
        Kit.Puff(at + Vector3.back, "#2b333b", 5, 22); Kit.Fx("lightning", at + Vector3.up * 9); Kit.Sound("whoosh", at, 1.5f); Core.Big("groan", 0.55f, at, 1.5f); Kit.Quake(.4f); man.Set("flinch", ++flinches);
        if (off == 1) rain.Set("rain", 2); if (off == 2) gustT = 0; if (off == 3) hailCool = 2; if (off >= Buttons) { suckT = 0; zone = Kit.Spawn("s2_spot", at, null, -1); var g = Core.Grab(zone, 5.2f); g.enter = Offer; Kit.Env("quarry_cloudy", 1.1f, "#c9d6e2", 35, 30, "#5d6971", 25, 230, .7f); Core.Big("inhale", 0.55f, at, 2); }
        else hailCool = Mathf.Min(hailCool, 5);
    }
    bool Offer(string what, Flyer f, Ent item) {
        if (won || sheltered) return false; if (what == "propane" && warm <= 0) { warm = 1; Kit.Boom(zone.pos + Vector3.back * 2, 5, 0, 0); man.Set("flinch", ++flinches); man.Set("warm", 1); Core.Big("inhale", 0.55f, zone.pos, 2); Kit.Say("...warm.", zone.pos + Vector3.up * 5, 2); return true; } if (what != "umbrella" || warm <= 0) { Refuse(what, zone.pos); Core.Note(what == "umbrella" ? "He is shivering too much to hold it. Warm him up with the gas bottle first" : "He doesn't want that. Bring him the " + Core.Named(BotItem()), zone); return false; }
        sheltered = true; sucking = false; man.Set("suck", 0); man.Set("happy", 1); ((Grip)zone.tag).on = false; zone.Remove(); later.Clear(); foreach (var e in Kit.ents.Values.ToList()) if (e.kind == "s2_warn" || e.kind == "s2_hail") e.Remove();
        brolly = Kit.Spawn("s2_brolly", rig.Bone("R Hand").position, null, -1); Kit.Scale(brolly, 1.3f); Kit.Sound("pop", brolly.pos, 2); Kit.Sound("whoosh", brolly.pos, 1.5f); Kit.Quake(.3f); foreach (var x in Core.All.ToList()) if (x.mode == Mode.Cling) Core.Reel(x); return true;
    }
    void Refuse(string what, Vector3 at) {
        if (!man || sheltered || flinchCool > 0) return; flinchCool = 1; man.Set("flinch", ++flinches);
        Kit.Sound(what == "goose" ? "honk" : what == "mattress" ? "boing" : "splat", at, 1.4f); if (what != "friend") Core.Big("groan", 0.55f, man.pos + Vector3.up * 14, 1.1f); Kit.Fx("splash", at, 1, splash);
    }
    public override void Hit(string what, Flyer f, Ent item, Ent target, Vector3 at, float speed) { if (target == man && what != "friend") Refuse(what, at); }
    void Hail(int n) {
        man.Set("cast", ++casts); Core.Big("groan", 0.55f, man.pos + Vector3.up * 14, 1);
        later.Add((time + .9f, () => { for (int i = 0; i < n; i++) { var from = man.pos + new Vector3(Random.Range(-5f, 5f), Tall + 2, -3); var to = Core.Aim(2.4f + i * .22f); Kit.Puff(from, "#3a444e", 2.5f, 5); var b = Kit.Spawn("s2_hail", from, Random.rotation, 12); b.rb.linearDamping = 0; b.rb.linearVelocity = Lob(from, to, 2.4f + i * .22f);
                b.onHit = (o, s, p) => { if (b.gone || o == man || o.kind == "s2_hail") return; Core.Blast(p, 3.4f, 9); Kit.Burst(p, "#dcebf2", 22); Kit.Sound("splat", p, .8f); b.Remove(); }; } Kit.Sound("whoosh", man.pos + Vector3.up * 14, 1.2f); }));
    }
    void Bolt() {
        var up = Core.All.Where(f => f.mode == Mode.Deck && f.p.up).OrderByDescending(f => f.p.pos.y + (f.p.hold && f.p.hold.tag is Item i ? i.name == "umbrella" ? 4 : 1 : 0) + Random.value * .8f).FirstOrDefault(); // the tallest thing around
        var at = up != null && Random.value < .7f ? up.p.pos + Vector3.down * .7f : new Vector3(Random.Range(-10f, 10f), .2f, Random.Range(-11f, 9f)); var w = Kit.Spawn("s2_warn", at, null, 0); Kit.Sound("zap", at, 1); Core.marks.Add((at, Time.time + 1.5f)); later.Add((time + 1.5f, () => { if (w) w.Remove(); Kit.Fx("lightning", at); Core.Blast(at, 4.3f, 12); Kit.Burst(at, "#e8f0ff", 24); }));
    }
    void Blow(Vector3 acc, float dt) { foreach (var f in Core.All) { if (f.mode == Mode.Deck) f.p.rb.linearVelocity += acc * dt; else if (f.mode == Mode.Fly && !f.hit) f.p.rb.linearVelocity += acc * dt * .22f; } foreach (var e in Kit.ents.Values) if (!e.gone && e.rb && !e.rb.isKinematic && e.tag is Item i && !i.carried && i.fly <= 0 && i.name == "umbrella" && e.holders.Count == 0) e.rb.linearVelocity += acc * dt * .15f; }
    public override void Tick(float dt) {
        if (!man || man.gone) return; time += dt; flinchCool -= dt;
        if (sheltered) { calm += dt; if (calm > 3.5f) sink = Mathf.MoveTowards(sink, 4.2f, dt * .8f); } // sighs, then sits down in the pond
        var pos = new Vector3(sheltered ? man.pos.x : Mathf.Sin(time * .22f) * 4, -11.5f + Mathf.Sin(time * .8f) * .15f - sink, 48); Kit.MoveTo(man, pos, Quaternion.Euler(0, 180 + (sheltered ? 0 : Mathf.Sin(time * .3f) * 7), 0));
        for (int i = 0; i < buttons.Count; i++) Stick(buttons[i], rig, Spots[i].bone, Spots[i].off + Vector3.forward * turn[i] * .7f, new Vector3(0, 0, -turn[i] * 1440));
        Stick(zone, rig, "Head", new Vector3(.8f, 2.1f, 1.6f)); if (brolly) Stick(brolly, rig, "R Hand", new Vector3(0, .3f, .2f), new Vector3(0, 0, 6));
        for (int i = later.Count - 1; i >= 0; i--) if (i < later.Count && time >= later[i].at) { var go = later[i].go; later.RemoveAt(i); go(); }
        if (sheltered) {
            if (calm > 1.4f && !won) { rain.Set("rain", 0); rain.Set("wind", 0); ground.Set("amb", "forest:.4,wind:.12"); Kit.Env("kloofendal_28d_misty_puresky", 2.1f, "#ffe2b4", 34, 150, "#c3d0d6", 50, 380, 1); Kit.Sound("cheer", Kit.spawn, 1); Core.Big("inhale", 0.55f, man.pos + Vector3.up * 14, 2); Win(12); }
            if (sink > .1f && sink < 4.1f && Random.value < dt * 5) Kit.Fx("splash", new Vector3(pos.x + Random.Range(-4f, 4f), -2.8f, 46 + Random.Range(-2f, 2f)), 1, "#c9d8d8"); return;
        }
        // the wind he let out: long gusts, first one way and then the other
        if (off >= 2 && off < Buttons) { gustT -= dt; if (gustT < 0) { gustT = 7; gust = gust > 0 ? -1 : 1; Kit.Sound("whoosh", Core.basePos + Vector3.right * -gust * 10, 1.5f); } float k = gustT > 6 ? (7 - gustT) : gustT < 3 ? 0 : 1; rain.Set("wind", Mathf.Round(gust * k * 10)); if (k > 0) { Blow(Vector3.right * gust * k * (13 + Mathf.Min(N, 6)), dt); if (Random.value < dt * 8) Kit.Puff(new Vector3(-gust * 11, 1, Random.Range(-10f, 10f)), "#8f9aa2", 1.6f, 2); } }
        Guard(dt); if (off > 0 && off < Buttons && !Core.All.Any(x => x.mode == Mode.Cling) && (sew += dt) > 80) Slip(); if ((wave -= dt) < 0) { wave = Mathf.Max(10, 19 - off * 1.5f - N * .5f); Core.Surge(2.8f, "#93a3a3"); }
        hailCool -= dt; if (hailCool < 0) { hailCool = (off >= 3 ? Mathf.Max(3, 5.5f - N * .3f) : Mathf.Max(4, 6.5f - N * .3f)) * (1 - .05f * Core.Crowd) * (time < rage ? .75f : 1); Hail(off >= 3 ? 2 + N : 1 + (N + off) / 2); }
        if (off >= Buttons) {
            suckT += dt; bool now = suckT % 9 > 3 && suckT % 9 < 7.5f; if (now != sucking) { sucking = now; man.Set("suck", now ? 1 : 0); if (now) Core.Big("groan", 0.55f, zone.pos, 1.3f); else { Kit.Sound("whoosh", zone.pos, 2); Kit.Puff(zone.pos + Vector3.back * 2, "#4c5761", 5, 16); hailCool = Mathf.Min(hailCool, .3f); } }
            rain.Set("wind", 0); if (sucking) { Blow((zone.pos - Core.basePos).normalized * 16, dt); if (Random.value < dt * 1.6f) Core.Big("inhale", 0.55f, zone.pos, 2); }
        }
        if (off >= Buttons) { boltCool -= dt; if (boltCool < 0) { boltCool = Mathf.Max(2.4f, 6 - N * .45f); for (int i = 0; i <= N / 4; i++) Bolt(); } }
        else if (off >= 1) { boltCool -= dt; if (boltCool < 0) { boltCool = 9 - off * 1.5f; Bolt(); } } // it is already leaking
    }
    public override (string, Ent) Aim() { var b = buttons.FirstOrDefault(x => x && !x.gone); return b && off < Buttons ? ($"Pull the glowing buttons off his coat, {Buttons - off} left", b) : ("Help the Weatherman", zone); }
    public override (string, string) Load(string i) => i == "propane" ? ("The storm is out and he is freezing. The gas bottle warms him up", "his face") : ("He is warm now. Give him the umbrella against the rain", "his face");
    public override string UseOf(string i) => i == "propane" ? off < Buttons ? "warms him up, later" : "warms him up" : i == "umbrella" ? off < Buttons ? "keeps him dry, later" : "keeps him dry" : "helps you steer";
    public override string State => $"off {off} warm {warm:0}";
    public override string BotItem() => off >= Buttons && !sheltered ? warm > 0 ? "umbrella" : "propane" : null;
    public override Vector3 BotAim(float s) {
        if (!man) return new Vector3(0, 4, 48); var move = new Vector3((Mathf.Sin((time + s) * .22f) - Mathf.Sin(time * .22f)) * 4, 0, 0); if (off >= Buttons && zone && !zone.gone) return zone.pos + move; var b = buttons.FirstOrDefault(x => x && !x.gone); return b ? b.pos + move : man.pos + Vector3.up * 13;
    }
}
