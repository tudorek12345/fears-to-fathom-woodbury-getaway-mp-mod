using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using WoodburySpectatorSync.Net;

static class Program
{
    static void Main()
    {
        var input = Console.OpenStandardInput(); var output = Console.OpenStandardOutput();
        string mode = Environment.GetEnvironmentVariable("WSS_FAKE_SPACEWAR");
        bool pair = mode != null && mode.StartsWith("pair-");
        bool guest = pair && Environment.GetEnvironmentVariable("WSS_MODE") == "CoopClient";
        ulong self = guest ? 200UL : 100UL;
        PipeStream pipe = null;
        int sends = 0; bool first = true;
        try
        {
            for (;;)
            {
                // Match the native helper's one-time UTF-8 startup preamble handling.
                var prefix = SpacewarWire.Exact(input, 4);
                if (first && prefix[0] == 0xef && prefix[1] == 0xbb && prefix[2] == 0xbf)
                {
                    var tail = SpacewarWire.Exact(input, 3);
                    prefix = new byte[] { prefix[3], tail[0], tail[1], tail[2] };
                }
                first = false;
                int size = BitConverter.ToInt32(prefix, 0);
                if (size < 9 || size > SpacewarWire.MaxFrame) throw new IOException("Invalid fixture frame size: " + size);
                var body = SpacewarWire.Exact(input, size);
                var wire = new MemoryStream(); wire.Write(prefix, 0, 4); wire.Write(body, 0, body.Length); wire.Position = 0;
                var frame = SpacewarWire.Read(wire); wire.Dispose();
                if (frame.Op == SpacewarOp.Init)
                    Send(output, SpacewarOp.Ready, 1, SpacewarWire.Data(w => { w.Write(480u); w.Write(self); SpacewarWire.Text(w, "Fixture"); }));
                else if (frame.Op == SpacewarOp.Host || frame.Op == SpacewarOp.Join)
                {
                    bool host = frame.Op == SpacewarOp.Host;
                    if (pair)
                    {
                        if (host == guest) throw new IOException("Wrong peer role.");
                        if (host)
                        {
                            var server = new NamedPipeServerStream(mode, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                            pipe = server;
                            Send(output, SpacewarOp.Lobby, 2, SpacewarWire.Data(w =>
                            {
                                w.Write(900UL); w.Write(100UL); w.Write(0UL); w.Write((byte)0);
                            }));
                            var wait = server.BeginWaitForConnection(null, null);
                            if (!wait.AsyncWaitHandle.WaitOne(90000)) return;
                            server.EndWaitForConnection(wait);
                        }
                        else
                        {
                            var client = new NamedPipeClientStream(".", mode, PipeDirection.InOut, PipeOptions.Asynchronous);
                            pipe = client;
                            client.Connect(30000);
                        }
                    }
                    Send(output, SpacewarOp.Lobby, 2, SpacewarWire.Data(w =>
                    {
                        w.Write(900UL); w.Write(host || pair ? 100UL : 200UL); w.Write(guest ? 100UL : 200UL);
                        w.Write((byte)(mode == "crowded" ? 2 : 1)); w.Write(guest ? 100UL : 200UL);
                        if (mode == "crowded") w.Write(300UL);
                    }));
                    if (pair)
                    {
                        new Thread(() =>
                        {
                            try { for (;;) SpacewarWire.Write(output, SpacewarWire.Read(pipe)); }
                            catch (IOException) { try { Send(output, SpacewarOp.PeerLeft, 2, BitConverter.GetBytes(guest ? 100UL : 200UL)); } catch (IOException) { } }
                        }) { IsBackground = true }.Start();
                    }
                }
                else if (frame.Op == SpacewarOp.Send)
                {
                    sends++;
                    if (pair)
                    {
                        if (BitConverter.ToUInt64(frame.Data, 0) != (guest ? 100UL : 200UL)) return;
                        Buffer.BlockCopy(BitConverter.GetBytes(self), 0, frame.Data, 0, 8);
                        Send(pipe, SpacewarOp.Packet, 2, frame.Data);
                        continue;
                    }
                    if (mode == "dropped-probe" && sends == 1) continue;
                    if (mode == "retry" && sends == 1) { Send(output, SpacewarOp.RelayRetry, 2, BitConverter.GetBytes(200UL)); continue; }
                    if (mode == "lobby-only") continue;
                    if (mode == "route-delay" && sends == 1) System.Threading.Thread.Sleep(400);
                    if (mode == "route-error") { Send(output, SpacewarOp.Error, 2, SpacewarWire.Data(w => {w.Write((byte)1); SpacewarWire.Text(w,"fixture route failure 5008");})); continue; }
                    if (mode == "disconnect" && sends > 1) { Send(output, SpacewarOp.PeerLeft, 2, BitConverter.GetBytes(200UL)); continue; }
                    if (mode == "spoof") Send(output, SpacewarOp.Packet, 2, SpacewarWire.Data(w => { w.Write(300UL); w.Write(new byte[] { 99, 99 }); }));
                    Send(output, SpacewarOp.Packet, 2, frame.Data);
                }
            }
        }
        catch (IOException) { }
        finally { pipe?.Dispose(); }
    }
    static void Send(Stream stream, SpacewarOp op, uint request, byte[] data) =>
        SpacewarWire.Write(stream, new SpacewarFrame { Op = op, Request = request, Data = data });
}
