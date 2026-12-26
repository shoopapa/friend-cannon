// Host-authoritative LAN netcode over TCP. Games never touch this: use Kit.
using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.IO; using System.Net; using System.Net.Sockets; using System.Text; using System.Threading; using UnityEngine;
public class Conn {
    public TcpClient c; public Player player; public volatile bool dead; readonly BlockingCollection<byte[]> q = new BlockingCollection<byte[]>(); readonly MemoryStream now = new MemoryStream(); public readonly ConcurrentQueue<byte[]> inq = new ConcurrentQueue<byte[]>(); public int waiting;
    public Conn(TcpClient t) {
        c = t; c.NoDelay = true; var s = c.GetStream();
        new Thread(() => { try { foreach (var b in q.GetConsumingEnumerable()) { s.Write(b, 0, b.Length); Interlocked.Add(ref waiting, -b.Length); } } catch { } Kill(); }) { IsBackground = true }.Start();
        new Thread(() => { try { var r = new BinaryReader(new BufferedStream(s, 65536)); while (true) { int n = r.ReadInt32(); if (n < 0 || n > 8000000) break; var b = r.ReadBytes(n); if (b.Length < n) break; inq.Enqueue(b); } } catch { } Kill(); }) { IsBackground = true }.Start();
    }
    public void Send(byte[] b) { if (dead) return; now.Write(BitConverter.GetBytes(b.Length), 0, 4); now.Write(b, 0, b.Length); }
    public void Flush() { if (dead || now.Length == 0) return; var b = now.ToArray(); now.SetLength(0); Interlocked.Add(ref waiting, b.Length); try { q.Add(b); } catch { } }
    public void Kill() { if (dead) return; dead = true; try { q.CompleteAdding(); c.Close(); } catch { } }
}
public static class Net {
    public static bool host, on; public static string status = "", bye = ""; public static string Version => Application.version; public static readonly List<Conn> conns = new List<Conn>(); public static Conn server; static TcpListener lis; static UdpClient beacon, ear; static float nextB; static volatile TcpClient pend; static volatile string err; public static readonly Dictionary<string, float> found = new Dictionary<string, float>();
    public static int Port; static string Tag => "GOOFY|" + Application.productName;
    public static byte[] Pack(byte t, Action<BinaryWriter> f) { var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(t); f?.Invoke(w); return m.ToArray(); }
    public static void All(byte t, Action<BinaryWriter> f) { if (!host || conns.Count == 0) return; var b = Pack(t, f); foreach (var c in conns) if (c.player != null) c.Send(b); }
    public static bool Host() { try { lis = new TcpListener(IPAddress.Any, Port); lis.Start(); } catch (Exception e) { status = "Can't host: " + (e.Message.Contains("in use") || e.Message.Contains("Only one usage") ? "this game is already open on this computer." : e.Message); return false; } try { beacon = new UdpClient { EnableBroadcast = true }; } catch { } host = on = true; return true; }
    public static void Join(string ip) { status = "Looking for " + ip + "..."; new Thread(() => { try { var t = new TcpClient(); if (!t.ConnectAsync(ip.Trim(), Port).Wait(4000)) throw new Exception("nobody is hosting there"); pend = t; } catch (Exception e) { err = e.InnerException?.Message ?? e.Message; } }) { IsBackground = true }.Start(); }
    public static void Stop() { foreach (var c in conns) c.Kill(); conns.Clear(); server?.Kill(); server = null; try { lis?.Stop(); beacon?.Close(); ear?.Close(); } catch { } lis = null; beacon = ear = null; host = on = false; }
    public static string IP { get { try { using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0); s.Connect("192.168.255.254", 9); return ((IPEndPoint)s.LocalEndPoint).Address.ToString(); } catch { return "127.0.0.1"; } } }
    public static void Poll() {
        if (err != null) { status = "Couldn't join: " + err + ". Is everyone on the same Wi-Fi? Did the host allow the firewall?"; err = null; } if (pend != null) { server = new Conn(pend); pend = null; on = true; status = ""; bye = ""; server.Send(Pack(1, w => w.Write(Version))); }
        if (host) { while (lis.Pending()) conns.Add(new Conn(lis.AcceptTcpClient())); if (Time.unscaledTime > nextB && beacon != null && !Kit.Test) { nextB = Time.unscaledTime + 1; var b = Encoding.UTF8.GetBytes(Tag); try { beacon.Send(b, b.Length, new IPEndPoint(IPAddress.Broadcast, Port + 100)); } catch { } } }
        else if (!on && !Kit.Test) { try { if (ear == null) { ear = new UdpClient(); ear.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); ear.Client.Bind(new IPEndPoint(IPAddress.Any, Port + 100)); } while (ear.Available > 0) { IPEndPoint ep = null; if (Encoding.UTF8.GetString(ear.Receive(ref ep)) == Tag) found[ep.Address.ToString()] = Time.unscaledTime; } } catch { } }
    }
    public static void Flush() { server?.Flush(); foreach (var c in conns) c.Flush(); }
}
