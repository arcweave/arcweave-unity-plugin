using UnityEngine;

namespace Arcweave
{
    ///<summary>Identifies this plugin to Arcweave's web API.</summary>
    public static class ArcweavePluginInfo
    {
        ///<summary>The plugin version. Keep it equal to the first version in Changelog.md: the release workflow checks it.</summary>
        public const string Version = "4.0.1";

        ///<summary>The name of the request header that tells the web API which client sent the request.</summary>
        public const string CLIENT_HEADER = "X-Arcweave-Client";

        ///<summary>The value of the client header, eg. <c>unity-plugin/4.0.1 (Unity 6000.0.1f1)</c>.</summary>
        public static string ClientHeaderValue => $"unity-plugin/{Version} (Unity {Application.unityVersion})";
    }
}
