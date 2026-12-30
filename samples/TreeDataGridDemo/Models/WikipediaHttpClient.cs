using System.Net.Http;

namespace TreeDataGridDemo.Models
{
    internal static class WikipediaHttpClient
    {
        private const string UserAgent =
            "TreeDataGridSample/1.0 (https://github.com/wieslawsoltes/TreeDataGrid)";

        public static HttpClient Shared { get; } = Create();

        public static HttpClient Create(HttpMessageHandler? handler = null)
        {
            var result = handler is null ? new HttpClient() : new HttpClient(handler);
            result.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
            return result;
        }
    }
}
