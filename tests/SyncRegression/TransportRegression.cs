using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using BepInEx.Logging;
using WoodburySpectatorSync.Config;
using WoodburySpectatorSync.Coop;
using WoodburySpectatorSync.Net;

static class TransportRegression
{
    static void Until(Func<bool> done, [System.Runtime.CompilerServices.CallerLineNumber] int line=0) { var timer=Stopwatch.StartNew(); while(!done()) { if(timer.ElapsedMilliseconds>5000) throw new Exception("Transport wait timed out at line "+line); Thread.Sleep(10); } }
    public static void Run(string fake, Action<bool,string> expect)
    {
        var root=Path.Combine(Path.GetTempPath(),"WoodburyTransport-"+Guid.NewGuid().ToString("N"));
        var helper=Path.Combine(root,"Spacewar"); Directory.CreateDirectory(helper);
        foreach(var file in Directory.GetFiles(fake)) File.Copy(file,Path.Combine(helper,Path.GetFileName(file)));
        BepInEx.Paths.PluginPath=root;
        var settings=new Settings(); settings.Transport.Value=CoopTransport.Spacewar;
        var logger=new ManualLogSource();
        try
        {
            Environment.SetEnvironmentVariable("WSS_FAKE_SPACEWAR","social-host");
            using (var idle = new SpacewarStream(helper))
            {
                Until(() => idle.SocialReady);
                expect(!idle.CanInvite && idle.LobbyId == 0 && idle.RefreshFriends(), "idle friends lookup without creating a room");
                Until(() => idle.HasList);
                var friends = idle.Friends;
                expect(friends.Length == 6 && friends[0].Name == "Avery" && friends[5].Status == "Offline", "clean, unique friends with offline last");
                expect(SteamFriend.Filter(friends,"  AVeR ").Length == 1 && SteamFriend.Filter(friends,"204")[0].Name == "Élodie", "name and ID search");
                expect(SteamFriend.Filter(friends,"missing").Length == 0 && SteamFriend.Filter(friends,"élo").Length == 1, "Unicode and empty results");
                var lobby = new CoopServer(logger,settings);
                try
                {
                    lobby.Start(idle); Until(() => idle.CanInvite);
                    expect(lobby.SteamSession == idle && !idle.Invite(400), "promote standby and reject unknown friend");
                    expect(idle.Invite(201), "invite request submitted");
                    Until(() => idle.SocialMessage == "Invite rejected");
                    expect(lobby.IsRunning && idle.Invite(200), "rejected invite leaves session usable");
                    Until(() => idle.RecentlyInvited(200));
                    expect(!idle.Invite(200) && idle.SocialReady && lobby.SpacewarLobbyId == 900, "invite acknowledged and double click blocked");
                }
                finally { lobby.Stop(); }
            }
            Environment.SetEnvironmentVariable("WSS_FAKE_SPACEWAR","social-guest");
            using (var guest = new SpacewarStream(helper))
            {
                Until(() => guest.SocialReady); guest.RefreshFriends();
                Until(() => guest.HasList && guest.Invitation != null);
                var offer = guest.Invitation;
                expect(offer.Host.Name == "Avery" && offer.Lobby == 900 && guest.LobbyId == 0, "invite waits for consent");
                guest.Dismiss(offer); expect(guest.Invitation == null && guest.LobbyId == 0, "decline stays idle");
                guest.RefreshFriends(); Until(() => guest.Invitation != null);
                guest.Dismiss(offer);
                expect(guest.Invitation != null,"old decline cannot clear a new invite");
                settings.SpacewarLobbyId.Value = guest.Invitation.Lobby;
                var joining = new CoopClient(logger,settings);
                try
                {
                    joining.Connect(guest,guest.Invitation.Host.Id);
                    Until(() => joining.IsConnected);
                    expect(guest.LobbyId == 900 && guest.Invitation == null && !guest.CanInvite, "invite promotes same helper to guest");
                }
                finally { joining.Disconnect(); }
            }
            using (var wrongOwner = new SpacewarStream(helper))
            {
                wrongOwner.StartSession(false, 900, null, 201);
                Until(() => wrongOwner.SocialFailed);
                expect(wrongOwner.LobbyId == 0, "refuse changed invitation owner");
            }
            Environment.SetEnvironmentVariable("WSS_FAKE_SPACEWAR","route-error");
            var client=new CoopClient(logger,settings); client.Connect();
            try
            {
                Until(()=>!client.IsRunning);
                expect(!client.IsConnected && client.LastDisconnectReason.Contains("fixture route failure 5008"),"client retains Spacewar join failure; actual: " + client.LastDisconnectReason + "; status: " + client.Status);
                Thread.Sleep(200);
                expect(client.Status.Contains("fixture route failure 5008"),"client cleanup does not erase failure");
            } finally { client.Disconnect(); }
            var server=new CoopServer(logger,settings); server.Start();
            try
            {
                Until(()=>!server.IsRunning);
                expect(server.SpacewarLobbyId==0,"failed negotiation removes stale lobby ID");
                expect(!server.IsClientConnected && server.ConnectionStatus.Contains("fixture route failure 5008"),"host retains Spacewar join failure; actual: " + server.LastDisconnectReason + "; status: " + server.ConnectionStatus);
            } finally { server.Stop(); }
            Environment.SetEnvironmentVariable("WSS_FAKE_SPACEWAR","disconnect");
            client=new CoopClient(logger,settings); client.Connect();
            try
            {
                Until(()=>client.IsConnected); client.Enqueue(new PingMessage()); Until(()=>!client.IsRunning);
                expect(client.LastDisconnectReason.Contains("peer disconnected"),"established Spacewar client departure has a reason");
                Thread.Sleep(200); expect(!client.IsRunning,"expired Spacewar lobby is not silently retried");
            } finally { client.Disconnect(); }
            server=new CoopServer(logger,settings); server.Start();
            try
            {
                Until(()=>server.IsClientConnected); server.Enqueue(new PingMessage()); Until(()=>!server.IsRunning);
                expect(server.LastDisconnectReason.Contains("peer disconnected"),"established Spacewar host departure has a reason");
            } finally { server.Stop(); }

            // Exercise the production host and guest across two independent helper processes.
            // Only Steam's remote peer is replaced by a private per-run named pipe.
            var oldMode=Environment.GetEnvironmentVariable("WSS_MODE");
            Environment.SetEnvironmentVariable("WSS_FAKE_SPACEWAR","pair-invite-"+Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("WSS_MODE","CoopHost");
            server=new CoopServer(logger,settings); server.Start();
            client=new CoopClient(logger,settings);
            try
            {
                Until(()=>server.SpacewarLobbyId==900);
                Environment.SetEnvironmentVariable("WSS_MODE","CoopClient");
                using (var listener = new SpacewarStream(helper))
                {
                    Until(() => listener.SocialReady);
                    expect(server.SteamSession.RefreshFriends(), "host queries Steam friends while waiting");
                    Until(() => server.SteamSession.HasList);
                    var friend = SteamFriend.Filter(server.SteamSession.Friends, "avery")[0];
                    expect(server.SteamSession.Invite(friend.Id), "invite searched friend over paired helpers");
                    Until(() => listener.Invitation != null && server.SteamSession.RecentlyInvited(friend.Id));
                    var invitation = listener.Invitation;
                    expect(invitation.Host.Id == 100 && !client.IsConnected && !server.IsClientConnected, "invite does not autojoin");
                    settings.SpacewarLobbyId.Value = invitation.Lobby;
                    client.Connect(listener,invitation.Host.Id);
                    Until(()=>server.IsClientConnected && client.IsConnected);
                    int active=server.ActiveSessionId;
                    client.Enqueue(new HelloMessage(Protocol.Version,Protocol.PluginVersion,81,"Guest"));
                    Message incoming=null;
                    Thread.Sleep(150);
                    expect(!server.TryDequeueIncoming(active+1,out incoming),"old session cannot take a new Hello");
                    Until(()=>server.TryDequeueIncoming(active,out incoming));
                    expect(incoming is HelloMessage hello && hello.ClientNonce==81,"Spacewar host received guest Hello");
                    server.Enqueue(new HelloAckMessage(Protocol.Version,Protocol.PluginVersion,active,true,"","Host"));
                    Until(()=>client.TryDequeue(out incoming));
                    expect(incoming is HelloAckMessage ack && ack.SessionId==active && ack.Accepted,"Spacewar guest received host acceptance");
                    for(int batch=0;batch<12;batch++)
                    {
                        for(int i=0;i<32;i++) server.Enqueue(new StoryFlagMessage("paired",batch*32+i));
                        client.Enqueue(new SceneActionIntentMessage(OuijaInput.Sample(active,1,batch+1,1,1,-1)));
                        for(int i=0;i<32;i++)
                        {
                            Until(()=>client.TryDequeue(out incoming));
                            expect(incoming is StoryFlagMessage flag && flag.Value==batch*32+i,"Spacewar reliable order");
                        }
                        Until(()=>server.TryDequeueIncoming(active,out incoming));
                        expect(incoming is SceneActionIntentMessage reply && reply.State.ActionSeq==batch+1 && reply.State.ActionId==OuijaInput.Action,"Spacewar guest reply");
                        Thread.Sleep(100);
                    }
                }
            }
            finally
            {
                client.Disconnect(); server.Stop();
                Environment.SetEnvironmentVariable("WSS_MODE",oldMode);
            }

            settings.Transport.Value=CoopTransport.Lan;
            var reservation=new TcpListener(IPAddress.Loopback,0); reservation.Start();
            settings.HostPort.Value=((IPEndPoint)reservation.LocalEndpoint).Port; reservation.Stop();
            server=new CoopServer(logger,settings); server.Start();
            try
            {
                for(int round=0;round<12;round++)
                {
                    Stream old;
                    using(var first=new TcpClient("127.0.0.1",settings.HostPort.Value))
                    {
                        Until(()=>server.IsClientConnected);
                        old=(Stream)typeof(CoopServer).GetField("_stream",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(server);
                    }
                    Until(()=>!server.IsClientConnected);
                    using(var next=new TcpClient("127.0.0.1",settings.HostPort.Value))
                    {
                        next.ReceiveTimeout=3000; Until(()=>server.IsClientConnected);
                        // Reproduce a late cleanup callback from the previous receiver.
                        typeof(CoopServer).GetMethod("DisconnectClient",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(server,new object[]{old,"late prior session failure"});
                        server.Enqueue(new StoryFlagMessage("reconnect",round));
                        byte[] payload; var result=TcpFraming.TryReadFrame(next.GetStream(),new byte[4],out payload);
                        expect(result==FrameReadResult.Success && Protocol.TryParsePayload(payload,out var message,out var error,out var detail) && message is StoryFlagMessage flag && flag.Value==round,"old receiver cannot kick replacement peer "+round);
                    }
                    Until(()=>!server.IsClientConnected);
                }
                client=new CoopClient(logger,settings); client.Connect();
                try
                {
                    Until(()=>server.IsClientConnected && client.IsConnected);
                    var hostLook=CharacterProfile.Default; hostLook.Outfit=2; hostLook.Top=7;
                    var clientLook=CharacterProfile.Default; clientLook.Face=3; clientLook.Hair=4; clientLook.Accessory=1;
                    server.Enqueue(new CharacterAppearanceMessage(44,1,hostLook));
                    client.Enqueue(new CharacterAppearanceMessage(44,2,clientLook));
                    Message receivedByHost=null, receivedByClient=null;
                    Until(()=>server.TryDequeueIncoming(out receivedByHost));
                    Until(()=>client.TryDequeue(out receivedByClient));
                    expect(receivedByHost is CharacterAppearanceMessage fromClient && fromClient.Profile.Equals(clientLook) && fromClient.Revision==2,"production client sends appearance over real TCP");
                    expect(receivedByClient is CharacterAppearanceMessage fromHost && fromHost.Profile.Equals(hostLook) && fromHost.Revision==1,"production host sends appearance over real TCP");
                }
                finally { client.Disconnect(); }
            } finally { server.Stop(); }
        }
        catch { foreach (var line in logger.Lines) Console.Error.WriteLine("Transport fixture: " + line); throw; }
        finally { Environment.SetEnvironmentVariable("WSS_FAKE_SPACEWAR",null); }
    }
}
