using System;

namespace Mgs.ModApi.AI;

internal static class ChatEndpoint
{
    internal static bool Valid(Uri endpoint) => endpoint != null && endpoint.IsAbsoluteUri &&
        (endpoint.Scheme == "https" || (endpoint.Scheme == "http" && endpoint.IsLoopback)) &&
        endpoint.Host.Length != 0 && endpoint.UserInfo == "" && endpoint.Query == "" && endpoint.Fragment == "";
}
