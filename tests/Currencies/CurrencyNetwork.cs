using System;
using System.Collections;
using System.Net;
using Mirror;
using System.Linq;
using UnityEngine.UI;
using UnityEngine;

internal static class CurrencyNetwork
{
    internal static IEnumerator Run(mainScript main, Button trigger, Transform grid, Text amount,
        string[] config, Action<string> log)
    {
        bool server = config[0] == "host";
        var transport = new GameObject("Local currency test").AddComponent<TelepathyTransport>();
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
        main.myID = server ? 100000 : 100001;
        main.myPubS_.myID = main.myID;
        main.myPubS_.country = server ? 8 : 0;
        main.money = 100;
        main.year = 1976;
        main.month = 1;
        yield return null;
        log("AUTO studio=" + main.myPubS_.country);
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
            NetworkServer.RegisterHandler<mpCalls.c_Money>(mp.CLIENT_Get_Money);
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
            NetworkClient.RegisterHandler<mpCalls.s_Money>(mp.SERVER_Get_Money);
        }
        var host = mp.playersMP[0];
        var client = mp.playersMP[1];
        if (server)
        {
            host.money = main.money;
            mp.SERVER_Send_Money();
            while (client.money != 100) { WaitFor("client balance"); yield return null; }
        }
        else
        {
            while (host.money != 100) { WaitFor("host balance"); yield return null; }
            mp.CLIENT_Send_Money();
        }

        var raw = server ? client.money : host.money;
        var chat = new GameObject("PanelMultiplayerChat", typeof(RectTransform));
        chat.transform.SetParent(amount.transform.parent, false);
        var message = UnityEngine.Object.Instantiate(amount, chat.transform);
        message.text = "$100";
        amount.text = main.GetMoney(raw, false);
        amount.SetVerticesDirty();
        string visible = null, chatText = null;
        void Observe() { visible = amount.text; chatText = message.text; }
        Canvas.preWillRenderCanvases += Observe;
        try { Canvas.ForceUpdateCanvases(); }
        finally { Canvas.preWillRenderCanvases -= Observe; }
        log($"SYNC {config[0]} raw={raw} display={visible} chat={chatText}");
        if (main.money != 100 || raw != 100 || amount.text != "100" || chatText != "$100" ||
            visible.Replace(',', '.') != (server ? "75.8" : "100"))
            throw new Exception("Currency isolation");
        yield return new WaitForSecondsRealtime(1);
        if (server) NetworkServer.Shutdown();
        else NetworkClient.Shutdown();
    }
}
