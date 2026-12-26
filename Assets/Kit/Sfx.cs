using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using UnityEngine; using Object = UnityEngine.Object; using Random = UnityEngine.Random;
/// Real recordings only, from Resources/Sfx/<name>/1..n (made with sfx.py, see SOUND.md). Runs on every machine; the host makes everybody hear something with Kit.Sound / Kit.Fx.
public static class Sfx {
    class Voice { public AudioSource s; public AudioLowPassFilter low; public float vol, score, born; public bool loud; public string name; }
    class Bank { public AudioClip[] c; public int last = -1; public float at = -9; public Vector3 pos; public float vol; }
    static readonly Dictionary<string, Bank> banks = new Dictionary<string, Bank>(); static Dictionary<string, int> index; static readonly HashSet<string> told = new HashSet<string>();
    static readonly List<Voice> voices = new List<Voice>(); internal static readonly List<Handle> loops = new List<Handle>(); static AudioSource flat; static Runner run; static AudioReverbZone zone; static float duck = 1, duckTo = 1, hold, wet; static AnimationCurve fall;
    public const int Voices = 24, SameName = 4;

    // ---- mixing tables. Every file has the same loudness; what makes a thing quiet or loud is here (games may change or add lines in Register)
    /// relative volume of a name (1 if not listed)
    public static readonly Dictionary<string, float> Gain = new Dictionary<string, float> { ["click"] = .6f, ["pop"] = .7f, ["squeak"] = .6f, ["creak"] = .7f, ["ding"] = .7f, ["buzz"] = .6f, ["jump"] = .8f, ["land"] = .8f, ["whoosh"] = .7f, ["mumble"] = .55f, ["huh"] = .6f, ["snore"] = .8f, ["glass"] = .9f, ["tick"] = .5f, ["gasp"] = .7f, ["cork"] = .7f, ["bubble"] = .6f, ["ratchet"] = .7f, ["cough"] = .6f, ["owl"] = .5f, ["wolf"] = .5f };
    /// how far a name carries, in metres (70 if not listed). Up to 1/14 of it the sound has full volume
    public static readonly Dictionary<string, float> Reach = new Dictionary<string, float> { ["boom"] = 260, ["cannon"] = 300, ["thunder"] = 500, ["roar"] = 220, ["horn"] = 150, ["scream"] = 110, ["honk"] = 100, ["moo"] = 100, ["step"] = 32, ["click"] = 35, ["pop"] = 35, ["mumble"] = 40, ["huh"] = 40, ["buzz"] = 40, ["jump"] = 40, ["tick"] = 30, ["bubble"] = 40, ["gong"] = 200, ["applause"] = 150, ["wolf"] = 200 };
    /// names that push everything else down for a moment
    public static readonly HashSet<string> Ducks = new HashSet<string> { "boom", "cannon", "thunder", "roar" };
    /// names that are the same recording as another one
    public static readonly Dictionary<string, string> Alias = new Dictionary<string, string> { ["blab"] = "mumble", ["throw"] = "whoosh", ["grab"] = "pop", ["snap"] = "crack" };
    /// natural pitch spread of a name (.05 if not listed)
    public static readonly Dictionary<string, float> Spread = new Dictionary<string, float> { ["ding"] = .015f, ["horn"] = .02f, ["laugh"] = .03f, ["scream"] = .03f, ["cry"] = .03f, ["mumble"] = .03f, ["step"] = .08f, ["land"] = .08f, ["thud"] = .08f };

    // ---- one-shots
    /// at a place, on this machine only. pitch .5 = an octave lower and twice as long: good for giants (.45-.8), keep people within .9-1.1
    public static void Play(string n, Vector3 p, float vol = 1, float pitch = 1) {
        if (!run) return; var ear = Ear; float reach = Reach.TryGetValue(n, out var rr) ? rr : 70, d = Vector3.Distance(ear, p); if (d > reach) return; string look = n; pitch *= Who(ref look, p); var b = Find(look); if (b == null) return;
        float v = Mathf.Clamp01(vol * (Gain.TryGetValue(n, out var g) ? g : 1)), now = Time.unscaledTime; if (now - b.at < .05f && (b.pos - p).sqrMagnitude < 16 && v <= b.vol * 1.3f) return; // a pile falling over is a few thuds, not fifty
        bool loud = Ducks.Contains(n); float near = reach / 14, score = v * Mathf.Min(1, near / Mathf.Max(near, d)) + (loud ? .5f : 0); Voice pick = null, weak = null, weakSame = null; int same = 0;
        foreach (var o in voices) { bool on = o.s.isPlaying; if (!on) { pick = pick ?? o; continue; } float sc = o.score * Mathf.Clamp01(1 - (now - o.born) * .12f); if (weak == null || sc < weak.score) weak = o; if (o.name == look) { same++; if (weakSame == null || o.born < weakSame.born) weakSame = o; } }
        if (same >= SameName) pick = weakSame; else if (pick == null) { if (weak == null || weak.score > score) return; pick = weak; }
        b.at = now; b.pos = p; b.vol = v; var s = pick.s; s.Stop(); s.transform.position = p; s.clip = Next(b); float sp = Spread.TryGetValue(n, out var q) ? q : .05f; s.pitch = Mathf.Clamp(pitch * Random.Range(1 - sp, 1 + sp), .25f, 3); s.maxDistance = reach; s.minDistance = near; s.priority = loud ? 20 : 128; s.reverbZoneMix = wet;
        float muffle = d > 4 && Blocked(ear, p) ? .22f : 1; if (muffle < 1) v *= .65f; pick.low.cutoffFrequency = Mathf.Clamp(22000 * Mathf.Exp(-d / 90) * muffle, 900, 22000); pick.low.enabled = pick.low.cutoffFrequency < 15000;
        pick.vol = v * Random.Range(.9f, 1); pick.loud = loud; pick.name = look; pick.score = score; pick.born = now; if (loud && score > .85f) { duckTo = Mathf.Lerp(.75f, .4f, v); hold = .25f; } s.volume = pick.vol * (loud ? 1 : duck); s.Play();
    }
    /// no place: buttons, stings
    public static void Play2D(string n, float vol = 1, float pitch = 1) { if (!run) return; var b = Find(n); if (b == null) return; flat.pitch = pitch; flat.PlayOneShot(Next(b), vol * (Gain.TryGetValue(n, out var g) ? g : 1)); }
    /// what somebody sounds like while words appear: one short real mumble, hum or "huh", by their sex and size. Signs stay silent: nobody stands there. voice: "m", "f" or "" = look who is there
    public static void Talk(string s, Vector3 p, string voice = "", float pitch = 1) {
        if (!run || string.IsNullOrWhiteSpace(s) || s.Length < 2 || Time.unscaledTime - talked < 1.1f && (p - talkAt).sqrMagnitude < 25) return; if (voice == "") { Rig who = null; float best = 9; foreach (var r in Object.FindObjectsByType<Rig>()) { if (r.rag) continue; float h = Mathf.Max(1, r.height), d = Vector3.Distance(p, r.transform.position + Vector3.up * h * .9f) / h; if (d < 1 && d < best) { best = d; who = r; } } if (!who) return; voice = Woman(who) ? "f" : "m"; pitch *= Size(who.height); }
        talked = Time.unscaledTime; talkAt = p; string n = s.TrimEnd().EndsWith("?") && Has("huh_" + voice) ? "huh_" : "mumble_"; Reach[n + voice] = 40 + 40 * (1 - pitch) * 4; Gain[n + voice] = .55f; Play(n + voice, p, 1, pitch);
    } static float talked = -9; static Vector3 talkAt;
    /// pitch for a body of this height: 1.8 m = 1, 6 m = .74, 25 m = .52
    public static float Size(float height) => Mathf.Clamp(Mathf.Pow(1.8f / Mathf.Max(.5f, height), .25f), .45f, 1.25f);
    /// is there a recording with this name?
    public static bool Has(string n) => Bank0(n) != null;

    // ---- loops: machines, fires, breathing
    public class Handle { internal AudioSource s, s2; internal AudioLowPassFilter low; internal Transform at; internal Vector3 off; internal bool follow, dead, bed; internal float cur, fade = .2f, muffle = 1, look; internal string name;
        /// set these any time, every frame if you like: changes are smoothed
        public float volume = 1, pitch = 1; public bool playing => !dead; public void Stop(float secs = .3f) { dead = true; fade = Mathf.Max(.02f, secs); } public Vector3 position { set { off = value; follow = false; } } }
    /// keeps sounding until Stop, or until the thing it hangs on is gone. The name must be made with "sfx.py loop"
    public static Handle Loop(string n, Transform on, float vol = 1, float pitch = 1) { var l = Start(n, vol, pitch, false); l.at = on; l.follow = on; if (on && l.s) l.s.transform.position = on.position; return l; }
    public static Handle Loop(string n, Vector3 at, float vol = 1, float pitch = 1) { var l = Start(n, vol, pitch, false); l.off = at; if (l.s) l.s.transform.position = at; return l; }
    static Handle Start(string n, float vol, float pitch, bool bed) {
        var l = new Handle { name = n, volume = vol, pitch = pitch, bed = bed }; var b = run ? Find(n) : null; if (b == null) { l.dead = true; return l; }
        var c = Next(b); float reach = Reach.TryGetValue(n, out var r) ? r : 60; AudioSource Src() { var s = Source("Loop " + n, bed ? 0 : 1); s.clip = c; s.loop = true; s.volume = 0; s.pitch = pitch; s.maxDistance = reach; s.minDistance = reach / 14; s.reverbZoneMix = bed ? 0 : wet; s.bypassReverbZones = bed; s.priority = bed ? 10 : 90; return s; }
        l.s = Src(); l.s.time = Random.value * c.length * .95f; l.s.Play(); if (bed) { l.s2 = Src(); l.s.panStereo = -.75f; l.s2.panStereo = .75f; l.s2.time = (l.s.time + c.length * .45f) % (c.length * .95f); l.s2.Play(); } else { l.low = l.s.gameObject.AddComponent<AudioLowPassFilter>(); l.low.enabled = false; } loops.Add(l); return l;
    }

    // ---- the place
    static readonly Dictionary<string, Handle> beds = new Dictionary<string, Handle>(); static readonly Dictionary<string, (float every, float vol, float next)> strays = new Dictionary<string, (float, float, float)>(); static string bedNow = "", roomNow = "none"; static bool byEnt;
    /// background of the place for THIS machine, crossfaded over 2.5 s. One name with a volume, or a mix: "night:.5,owl*25:.3" = night at .5, and an owl somewhere around about every 25 s. "" = silence.
    /// For everybody, late friends too: put it on any level Ent: Kit.Spawn("ground", ..., "amb", "night:.5,owl*25:.3", "room", "forest"). Or Kit.Fx("ambience", default, vol, name), which late friends miss.
    public static void Ambience(string n, float vol = 1) {
        n = n ?? ""; string key = n + "@" + vol.ToString(CultureInfo.InvariantCulture); if (key == bedNow) return; bedNow = key; var want = new Dictionary<string, float>(); strays.Clear();
        foreach (var part in n.Split(',')) { var a = part.Trim().Split(':'); if (a[0] == "") continue; float v = vol * (a.Length > 1 ? F(a[1], 1) : 1); var q = a[0].Split('*'); if (q.Length > 1) { float ev = F(q[1], 20); strays[q[0]] = (ev, v, Time.time + Random.Range(.2f, 1) * ev); } else want[a[0]] = v; }
        foreach (var k in beds.Keys.ToList()) if (!want.ContainsKey(k) || beds[k].dead) { beds[k].Stop(2.5f); beds.Remove(k); } foreach (var w in want) if (beds.TryGetValue(w.Key, out var l)) { l.volume = w.Value; l.fade = 2.5f; } else { l = Start(w.Key, w.Value, 1, true); l.fade = 2.5f; if (!l.dead) beds[w.Key] = l; }
    }
    /// echo of the place: none room kitchen hall theatre shop cave street forest mountains. For everybody: "room" on a level Ent, or Kit.Fx("room", default, 0, "hall")
    public static void Room(string preset) {
        preset = string.IsNullOrEmpty(preset) ? "none" : preset; if (preset == roomNow || !zone) return; roomNow = preset; var (r, w) = preset switch { "none" => (AudioReverbPreset.Off, 0f), "room" => (AudioReverbPreset.Livingroom, .7f), "kitchen" => (AudioReverbPreset.Room, .6f), "hall" => (AudioReverbPreset.Hallway, .6f), "theatre" => (AudioReverbPreset.Auditorium, .7f), "shop" => (AudioReverbPreset.Room, .75f), "cave" => (AudioReverbPreset.Cave, .55f), "street" => (AudioReverbPreset.City, .45f), "forest" => (AudioReverbPreset.Forest, .4f), "mountains" => (AudioReverbPreset.Mountains, .4f), _ => (Enum.TryParse<AudioReverbPreset>(preset, true, out var e) ? e : AudioReverbPreset.Off, .6f) };
        wet = w; zone.reverbPreset = r; zone.enabled = r != AudioReverbPreset.Off; foreach (var v in voices) v.s.reverbZoneMix = w; foreach (var l in loops) if (!l.bed && l.s) l.s.reverbZoneMix = w;
    }
    /// what every step sounds like, if looking at the surface name guesses wrong: grass wood concrete dirt gravel snow water. "" = look. Also "floor" on a level Ent
    public static string Floor = "";

    // ---- inside
    public static void Begin() {
        if (run) return; var o = new GameObject("Sound"); Object.DontDestroyOnLoad(o); run = o.AddComponent<Runner>(); fall = new AnimationCurve(); for (int i = 0; i <= 24; i++) { float x = Mathf.Pow(i / 24f, 2), v = Mathf.Min(1, 1 / 14f / Mathf.Max(x, .001f)) * (1 - Mathf.SmoothStep(0, 1, (x - .45f) / .55f)); fall.AddKey(new Keyframe(x, v)); } for (int i = 0; i < fall.length; i++) { fall.SmoothTangents(i, 0); }
        flat = Source("Flat", 0); flat.bypassReverbZones = true; for (int i = 0; i < Voices; i++) { var s = Source("Voice", 1); voices.Add(new Voice { s = s, low = s.gameObject.AddComponent<AudioLowPassFilter>() }); } var z = new GameObject("Room"); z.transform.SetParent(o.transform); zone = z.AddComponent<AudioReverbZone>(); zone.minDistance = 5000; zone.maxDistance = 6000; zone.enabled = false;
        index = new Dictionary<string, int>(); var t = Resources.Load<TextAsset>("Sfx/index"); if (t) foreach (var l in t.text.Split('\n')) { var a = l.Trim().Split(' '); if (a.Length == 2 && int.TryParse(a[1], out var c)) index[a[0]] = c; }
        Kit.OnFx("ambience", (p, f, s) => { if (!byEnt) Ambience(s, f); }); Kit.OnFx("room", (p, f, s) => { if (!byEnt) Room(s); }); run.StartCoroutine(Warm());
    }
    static System.Collections.IEnumerator Warm() { yield return null; foreach (var n in index.Keys.ToList()) { Bank0(n); yield return null; } } // load a bit per frame, so the first bang doesn't stutter
    static AudioSource Source(string n, float blend) { var s = new GameObject(n).AddComponent<AudioSource>(); s.transform.SetParent(run.transform); s.playOnAwake = false; s.spatialBlend = blend; s.dopplerLevel = 0; s.spread = 35; if (blend > 0) { s.rolloffMode = AudioRolloffMode.Custom; s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, fall); } return s; }
    static float F(string s, float d) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : d; static Vector3 Ear => Kit.cam ? Kit.cam.transform.position : Vector3.zero;
    static AudioClip Next(Bank b) { int i = b.c.Length < 2 ? 0 : b.last < 0 ? Random.Range(0, b.c.Length) : (b.last + Random.Range(1, b.c.Length)) % b.c.Length; b.last = i; return b.c[i]; }
    static Bank Bank0(string n) { if (banks.TryGetValue(n, out var b)) return b; var c = index != null && index.Count > 0 && !index.ContainsKey(n) ? null : Resources.LoadAll<AudioClip>("Sfx/" + n); return banks[n] = c != null && c.Length > 0 ? new Bank { c = c } : null; }
    static Bank Find(string n) { var b = Bank0(n) ?? (Alias.TryGetValue(n, out var a) ? Bank0(a) : null) ?? Bank0(n + "_" + (Random.value < .5f ? "m" : "f")); if (b == null && told.Add(n)) { if (made.Contains(n)) Debug.LogWarning("no recording for " + n); else Debug.LogError("no sound " + n + " (see SOUND.md)"); } return b; }
    static bool Woman(Rig r) { var n = r.name; return n.Contains("Female") || n.Contains("Woman") || n.Contains("Girl") || n.Contains("Elderly_F"); }
    /// ow, laugh, scream, jump...: a man's or a woman's, and every player keeps their own voice. step: by surface
    static float Who(ref string n, Vector3 p) {
        if (n == "step") { var f = Surface(p); n = Has("step_" + f) ? "step_" + f : "step_concrete"; return 1; } string a = Alias.TryGetValue(n, out var al) && !Has(n) ? al : n; if (!Has(a + "_m") || !Has(a + "_f")) return 1; Ent who = null; float best = 6; foreach (var e in Kit.ents.Values) if (e && !e.gone && e.kind == "player") { float d = (e.transform.position - p).sqrMagnitude; if (d < best) { best = d; who = e; } }
        if (!who) { n = a + (Random.value < .5f ? "_m" : "_f"); return 1; } int ix = (int)who.Num("ix"); n = a + (Kit.Skins[ix % Kit.Skins.Length].Contains("Female") ? "_f" : "_m"); return .94f + ix * 5 % 7 * .02f;
    }
    static readonly Dictionary<string, string> floors = new Dictionary<string, string>(); static readonly (string kind, string words)[] kinds = { ("snow", "snow ice frost"), ("wood", "wood plank parquet floorboard laminate deck pallet crate barrel"), ("dirt", "dirt mud soil earth path trail"), ("gravel", "gravel sand rock pebble cobble stone_ground rubble coast beach"), ("grass", "grass forest forrest leaves leaf hay straw moss field meadow ground"), ("water", "water sea") };
    static string Surface(Vector3 p) {
        string f = Floor != "" ? Floor : floorEnt; if (f != "") return f; if (!Physics.Raycast(p + Vector3.up * .6f, Vector3.down, out var h, 1.6f, ~(1 << 8), QueryTriggerInteraction.Ignore)) return "concrete"; var r = h.collider.GetComponent<Renderer>(); if (!r) r = h.collider.GetComponentInChildren<Renderer>(); if (!r) r = h.collider.GetComponentInParent<Renderer>(); var m = r ? r.sharedMaterial : null; if (!m) return "concrete";
        string k = m.name; if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") is Texture t && t) k += " " + t.name; if (floors.TryGetValue(k, out var s)) return s; string low = k.ToLower(); s = "concrete"; foreach (var x in kinds) if (x.words.Split(' ').Any(w => low.Contains(w))) { s = x.kind; break; } return floors[k] = s;
    } static string floorEnt = "";
    static readonly RaycastHit[] hits = new RaycastHit[8]; static bool Blocked(Vector3 a, Vector3 b) { var d = b - a; float l = d.magnitude - 1.5f; if (l <= .5f) return false; int c = Physics.RaycastNonAlloc(a, d.normalized, hits, l, 1, QueryTriggerInteraction.Ignore); for (int i = 0; i < c; i++) { var e = hits[i].collider.GetComponentInParent<Ent>(); if (e && e.isFixed && hits[i].distance > .6f) return true; } return false; }

    class Runner : MonoBehaviour {
        float scan; readonly Dictionary<Ent, (string key, Handle l)> on = new Dictionary<Ent, (string, Handle)>();
        void Update() {
            float dt = Time.unscaledDeltaTime; if (hold > 0) { hold -= dt; duck = Mathf.MoveTowards(duck, duckTo, dt * 8); } else duck = Mathf.MoveTowards(duck, 1, dt * .8f);
            foreach (var v in voices) if (v.s.isPlaying && !v.loud) v.s.volume = v.vol * duck; if (zone) zone.transform.position = Ear;
            for (int i = loops.Count - 1; i >= 0; i--) {
                var l = loops[i]; if (l.follow && !l.at) l.dead = true; float to = l.dead ? 0 : Mathf.Clamp01(l.volume * (Gain.TryGetValue(l.name, out var g) ? g : 1)); l.cur = Mathf.MoveTowards(l.cur, to, dt / l.fade * Mathf.Max(.3f, to, l.cur)); if (l.dead && l.cur <= .001f || !l.s) { if (l.s) Destroy(l.s.gameObject); if (l.s2) Destroy(l.s2.gameObject); loops.RemoveAt(i); continue; }
                float k = l.bed ? Mathf.Lerp(1, duck, .6f) : duck * Mathf.Lerp(.65f, 1, l.muffle); l.s.volume = l.cur * k * (l.bed ? .75f : 1); l.s.pitch = Mathf.Lerp(l.s.pitch, l.pitch, 1 - Mathf.Exp(-dt * 10)); if (l.s2) { l.s2.volume = l.s.volume; l.s2.pitch = l.s.pitch; }
                if (l.bed) continue; var p = l.follow && l.at ? l.at.position : l.follow ? l.s.transform.position : l.off; l.s.transform.position = p; l.look -= dt; if (l.look < 0) { l.look = .3f + Random.value * .15f; float d = Vector3.Distance(Ear, p); l.muffle = d < l.s.maxDistance && d > 4 && Blocked(Ear, p) ? 0 : 1; l.low.cutoffFrequency = Mathf.Clamp(22000 * Mathf.Exp(-d / 90) * (l.muffle > 0 ? 1 : .2f), 900, 22000); l.low.enabled = l.low.cutoffFrequency < 15000; }
            }
            foreach (var k in strays.Keys.ToList()) { var s = strays[k]; if (Time.time < s.next) continue; strays[k] = (s.every, s.vol, Time.time + s.every * Random.Range(.5f, 1.6f)); var a = Random.value * 6.28f; Play(k, Ear + new Vector3(Mathf.Cos(a), .25f, Mathf.Sin(a)) * Random.Range(10, 18), s.vol); }
            scan -= dt; if (scan > 0) return; scan = .25f; string amb = null, room = null, floor = "";
            // synced: any Ent may carry amb / room / floor (the place) and loop = "name:volume:pitch" (a machine). Friends who join late get them with the Ent.
            foreach (var e in Kit.ents.Values) { if (!e || e.gone || e.data.Count == 0) continue; if (e.data.TryGetValue("amb", out var v)) amb = v; if (e.data.TryGetValue("room", out v)) room = v; if (e.data.TryGetValue("floor", out v)) floor = v; if (e.data.TryGetValue("loop", out v)) { on.TryGetValue(e, out var was); if (was.key == v) continue; var a = v.Split(':'); float vo = a.Length > 1 ? F(a[1], 1) : 1, pi = a.Length > 2 ? F(a[2], 1) : 1; if (was.l != null && !was.l.dead && was.l.name == a[0]) { was.l.volume = vo; was.l.pitch = pi; on[e] = (v, was.l); } else { was.l?.Stop(); on[e] = (v, a[0] == "" ? null : Loop(a[0], e.transform, vo, pi)); } } }
            foreach (var e in on.Keys.Where(e => !e || e.gone).ToList()) { on[e].l?.Stop(); on.Remove(e); }
            floorEnt = floor; bool any = amb != null || room != null; if (any) { Ambience(amb ?? ""); Room(room ?? ""); } else if (byEnt || Kit.ents.Count == 0) { Ambience(""); Room(""); } byEnt = any;
        }
    }

    // ---- the old synthesizer is gone. These only keep old code compiling; delete every call (SOUND.md has the checklist)
    static readonly HashSet<string> made = new HashSet<string>(); const string Old = "No synthesized sounds: use a real recording (sfx.py, SOUND.md)";
    [Obsolete(Old)] public static void Make(string n, float len, Func<float, float, float> f) => made.Add(n);
    [Obsolete(Old)] public static float Noise() => 0; [Obsolete(Old)] public static float Sin(float x) => 0; [Obsolete(Old)] public static float Saw(float x) => 0; [Obsolete(Old)] public static float Sq(float x) => 0; [Obsolete(Old)] public static float Osc(float hz) => 0; [Obsolete(Old)] public static float Low(float x, float k) => 0;
}
