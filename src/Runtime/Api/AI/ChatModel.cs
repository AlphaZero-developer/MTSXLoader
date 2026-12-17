using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mgs.ModApi.AI;

public interface ITextModel
{
    Task<string> CompleteAsync(string prompt, CancellationToken token);
}

public sealed class ChatModel : ITextModel, IDisposable
{
    readonly HttpClient client;
    readonly Uri endpoint;
    readonly string model;

    public static ChatModel FromEnvironment()
    {
        string Read(string name) => Environment.GetEnvironmentVariable(name);
        if (!Uri.TryCreate(Read("MGS_CHAT_URL"), UriKind.Absolute, out var url))
            throw new ArgumentException("Expected absolute MGS_CHAT_URL");
        return new ChatModel(url, Read("MGS_CHAT_MODEL"), Read("MGS_CHAT_TOKEN"));
    }

    public ChatModel(Uri endpoint, string model, string bearerToken = null)
    {
        if (!ChatEndpoint.Valid(endpoint))
            throw new ArgumentException("Use HTTPS or loopback HTTP without inline credentials");
        if (string.IsNullOrWhiteSpace(model)) throw new ArgumentException("Model required");
        this.endpoint = endpoint;
        this.model = model;
        client = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = !endpoint.IsLoopback
        }) { MaxResponseContentBufferSize = 262144, Timeout = TimeSpan.FromSeconds(60) };
        if (!string.IsNullOrEmpty(bearerToken))
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
    }

    [DataContract] sealed class Message
    {
        [DataMember] public string role;
        [DataMember] public string content;
    }
    [DataContract] sealed class Request
    {
        [DataMember] public string model;
        [DataMember] public Message[] messages;
        [DataMember] public bool stream = false;
    }
    [DataContract] sealed class Choice { [DataMember] public Message message = null; }
    [DataContract] sealed class Response { [DataMember] public Choice[] choices = null; }

    public async Task<string> CompleteAsync(string prompt, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(prompt) || prompt.Length > 16384)
            throw new ArgumentException("Expected 1..16384 characters");
        token.ThrowIfCancellationRequested();
        using var buffer = new MemoryStream();
        var request = new Request
        {
            model = model,
            messages = new[] {new Message {role = "user", content = prompt}}
        };
        new DataContractJsonSerializer(typeof(Request)).WriteObject(buffer, request);
        using var body = new ByteArrayContent(buffer.ToArray());
        body.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var response = await client.PostAsync(endpoint, body, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var data = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        var reply = (Response)new DataContractJsonSerializer(typeof(Response)).ReadObject(data);
        var text = reply?.choices?.Length > 0 ? reply.choices[0]?.message?.content : null;
        return !string.IsNullOrWhiteSpace(text) ? text : throw new InvalidDataException("Empty reply");
    }

    public void Dispose() => client.Dispose();
}
