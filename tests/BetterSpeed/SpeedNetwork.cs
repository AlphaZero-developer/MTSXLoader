using System;
using System.Collections;
using System.Net;
using Mirror;
using System.Linq;
using UnityEngine.UI;
using UnityEngine;

internal static class SpeedNetwork
{
    internal static IEnumerator Run(mainScript main, Transform[] row,
        string[] config, Action<string> log)
    {
        bool server = config[0] == "host";
        var transport = new GameObject("Local speed test").AddComponent<TelepathyTransport>();
        transport.port = ushort.Parse(config[1]);
        Transport.active = transport;
        var mp = main.mpCalls_;
        mp.enabled = false;
        mp.isServer = server;
        mp.isClient = !server;
        mp.playersMP.Clear();
        mp.playersMP.Add(new player_mp(100000) { playerReady = true });
        mp.playersMP.Add(new player_mp(100001) { playerReady = true });
        main.multiplayer = true;
        main.settings_autoPauseForMultiplayer = false;
        main.settings_allGamespeed = false;
        main.SetGameSpeed(1);
        yield return null;
        if (!server)
        {
            var blocked = row[2].GetComponent<Button>();
            if (blocked.IsInteractable()) throw new Exception("Client permission");
            blocked.onClick.Invoke();
            if (main.GetGameSpeed() != 1) throw new Exception("Unauthorized change");
            log("Client locked");
        }
        main.settings_allGamespeed = true;
        yield return null;
        if (!row[0].GetComponent<Button>().IsInteractable()) throw new Exception("Controls");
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
            NetworkServer.RegisterHandler<mpCalls.c_GameSpeed>(mp.CLIENT_Get_GameSpeed);
            log("LISTEN " + transport.port);
            while (NetworkServer.connections.Count == 0) { WaitFor("connect"); yield return null; }
            while (!NetworkServer.connections.Values.Any(c => c.isAuthenticated))
            {
                WaitFor("authenticated");
                yield return null;
            }
        }
        else
        {
            NetworkClient.OnConnectedEvent = () => NetworkClient.connection.isAuthenticated = true;
            NetworkClient.Connect("127.0.0.1");
            NetworkClient.RegisterHandler<mpCalls.s_GameSpeed>(mp.SERVER_Get_GameSpeed);
        }
        foreach (var factor in new[] { 5, 10, 25, 1 })
        {
            if (server == (factor == 5 || factor == 25))
            {
                yield return new WaitForSecondsRealtime(.35f);
                var control = factor == 1 ? main.guiMain_.uiObjects[204].transform :
                    row.Single(t => t.name == "BetterSpeed" + factor);
                control.GetComponent<Button>().onClick.Invoke();
            }
            while (main.GetGameSpeed() != factor)
            {
                WaitFor("speed " + factor + " actual " + main.GetGameSpeed());
                yield return null;
            }
            if (!main.multiplayer) throw new Exception("Session ended");
            log("SYNC " + config[0] + " " + factor);
            yield return null;
        }
        yield return new WaitForSecondsRealtime(1);
        if (server) NetworkServer.Shutdown();
        else NetworkClient.Shutdown();
    }
}
