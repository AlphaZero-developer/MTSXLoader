using System;
using System.Collections;
using System.Net;
using Mirror;
using UnityEngine;

internal static class MarketNetwork
{
    internal static IEnumerator Run(mainScript main, games db, Func<int,int,gameScript> create,
        string[] config, Action<string> log)
    {
        bool server = config[0] == "host";
        var transport = new GameObject("Local sales test").AddComponent<TelepathyTransport>();
        transport.port = ushort.Parse(config[1]);
        Transport.active = transport;
        var mp = main.mpCalls_;
        mp.enabled = false;
        mp.isServer = server;
        mp.isClient = !server;
        main.multiplayer = true;
        main.myID = main.myPubS_.myID = server ? 100000 : 100001;
        var local = create(1991, 8);
        var reply = create(1991, 8);
        local.myID = 704;
        reply.myID = 705;
        db.arrayGamesScripts = new[] { local, reply };
        float deadline = Time.realtimeSinceStartup + 48;
        void WaitFor(string step)
        {
            if (Time.realtimeSinceStartup > deadline) throw new TimeoutException(step);
        }
        if (server)
        {
            NetworkServer.OnConnectedEvent = connection =>
            {
                if (!IPAddress.TryParse(connection.address, out var address) ||
                    !IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address))
                {
                    log("Rejected non-loopback peer");
                    connection.Disconnect();
                    return;
                }
                log("Loopback connected");
                connection.isAuthenticated = true;
            };
            NetworkServer.Listen(1);
            NetworkServer.RegisterHandler<mpCalls.c_GameSell>(mp.CLIENT_Get_GameSell);
            log("LISTEN " + transport.port);
            while (NetworkServer.connections.Count == 0) { WaitFor("connect"); yield return null; }
            UnityEngine.Random.InitState(1342330);
            local.SellGame();
            log("host sent " + local.sellsTotal);
            while (reply.sellsTotal == 0) { WaitFor("client sale"); yield return null; }
        }
        else
        {
            NetworkClient.OnConnectedEvent = () => NetworkClient.connection.isAuthenticated = true;
            NetworkClient.Connect("127.0.0.1");
            NetworkClient.RegisterHandler<mpCalls.s_GameSell>(mp.SERVER_Get_GameSell);
            while (local.sellsTotal == 0)
            {
                if (!NetworkClient.active) throw new Exception("Client disconnected");
                WaitFor("server sale");
                yield return null;
            }
            log("client received " + local.sellsTotal);
            UnityEngine.Random.InitState(1342330);
            reply.SellGame();
            mp.CLIENT_Send_GameSell(reply);
        }
        log($"SYNC {config[0]} {local.sellsTotal} {reply.sellsTotal}");
        if (local.sellsTotal != 1077 || reply.sellsTotal != local.sellsTotal ||
            local.sellsPerWeek[0] != 1077 || reply.sellsPerWeek[0] != 1077)
            throw new Exception("Unexpected synchronized demand");
        yield return new WaitForSecondsRealtime(1);
        if (server) NetworkServer.Shutdown();
        else NetworkClient.Shutdown();
    }
}
