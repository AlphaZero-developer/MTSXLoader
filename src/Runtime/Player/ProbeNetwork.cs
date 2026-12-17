using System;
using System.IO;
using System.Reflection;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Mgs.ModApi;
using Mgs.ModApi.AI;
using UnityEngine;

namespace Mgs.Host;

internal sealed partial class PlayerProbe : MonoBehaviour
{
    sealed class TestGenerator : Mod, ITextModel
    {
        public override string Id => "probe.generator";
        internal Context Api;
        public override void Load(Context c) => Api = c;
        public Task<string> CompleteAsync(string prompt, CancellationToken token) =>
            NetworkTest(prompt, token);
    }

    readonly Rival pilot = new Rival(90, -1, 3, 0, 52, 0, 0, 0, 0, true, true, false);
    int baseline;
    void BeginStrategy(TestGenerator model)
    {
        var mods = Plugin.Mods;
        mods.Start();
        mods.Tick();
        mods.SetPlannerModel("examples.council", model);
        testObject.GetComponent<characterScript>().s_motivation = 90;
        testObject.GetComponent<mainScript>().week++;
        mods.Tick();
        Check(mods.Pending == 1, "XML planner queued");
        var control = new Rival(90, -1, 2, 0, 52, 0, 0, 0, 0, true, true, false);
        baseline = mods.Plan(control);
        Check(mods.Plan(pilot) == baseline - 3, "XML local neural policy");
        mods.SetStrategyModel("examples.pilot", model);
        Check(mods.Plan(pilot) == baseline - 3, "local policy during HTTP");
        BeginAdvice(model);
    }

    void VerifyStrategy()
    {
        var mods = Plugin.Mods;
        Check(mods.Plan(pilot) == baseline + 2 && mods.Pending == 0, "bounded HTTP strategy choice");
        VerifyAdvice();
        mods.SetStrategyModel("examples.pilot", null);
        Check(mods.Plan(pilot) == baseline - 3, "local policy after disconnect");
        var main = testObject.GetComponent<mainScript>();
        var worker = testObject.GetComponent<characterScript>();
        float Speed() => (float)typeof(characterScript).GetMethod("GetWorkSpeed", Flags).Invoke(worker, null);
        float speed = Speed();
        var path = Path.Combine(Plugin.Root, "planner.sav");
        File.WriteAllText(path, "probe");
        mods.Save(path, 0);
        mods.Load(path, 0);
        mods.Tick();
        Check(speed > 0 && Math.Abs(Speed() - speed) < .001, "planner defers until next week");
        main.week++;
        mods.Tick();
        Check(Math.Abs(Speed() - speed * 1.15f) < .001, "HTTP planner choice after load in native work speed");
        mods.Save(path, 0);
        mods.Load(path, 0);
        mods.Tick();
        main.week++;
        mods.Tick();
        Check(Math.Abs(Speed() - speed * 1.15f) < .001, "planner duration survives reload");
        main.week++;
        mods.Tick();
        Check(Math.Abs(Speed() - speed) < .001 && mods.Errors == 0, "planner effect expired");
        mods.SetPlannerModel("examples.council", null);
    }

    static async Task<string> NetworkTest(string prompt, CancellationToken token)
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        try
        {
            var port = ((IPEndPoint)server.LocalEndpoint).Port;
            using var model = new ChatModel(new Uri($"http://127.0.0.1:{port}/chat"), "test");
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
            stop.CancelAfter(5000);
            var accept = server.AcceptTcpClientAsync();
            var result = model.CompleteAsync(prompt, stop.Token);
            if (await Task.WhenAny(accept, result) == result) await result;
            using var client = await accept;
            using var stream = client.GetStream();
            var reader = new StreamReader(stream);
            int length = 0;
            while (await reader.ReadLineAsync() is { Length: > 0 } line)
                if (line.StartsWith("Content-Length:")) length = int.Parse(line.Split(':')[1]);
            if (length <= 0 || length > 1024) throw new InvalidDataException("Invalid request");
            await reader.ReadBlockAsync(new char[length], 0, length);
            string answer = prompt == "test" ? "Silent Meridian" :
                prompt.StartsWith("Plan production.") ? "0,1,1,0,1,2,1,1,2" :
                prompt.StartsWith("Plan next week.") ? "1" : "2";
            var body = "{\"choices\":[{\"message\":{\"content\":\"" + answer + "\"}}]}";
            var response = Encoding.ASCII.GetBytes(
                $"HTTP/1.1 200 OK\r\nContent-Length: {body.Length}\r\n\r\n{body}");
            await stream.WriteAsync(response, 0, response.Length);
            return await result;
        }
        finally { server.Stop(); }
    }
}
