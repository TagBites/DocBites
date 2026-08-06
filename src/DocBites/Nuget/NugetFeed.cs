using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DocBites.Nuget
{
    public class NugetFeed
    {
        public const string DefaultServiceIndexUrl = "https://api.nuget.org/v3/index.json";
        private const string PackageBaseAddressType = "PackageBaseAddress/3.0.0";

        private readonly HttpClient _client = new HttpClient();
        private string _packageBaseAddress;

        public string ServiceIndexUrl { get; }

        /// <summary>
        /// Password of the basic authorization header sent to the feed.
        /// </summary>
        public string Token { get; set; }
        public string User { get; set; }

        public NugetFeed(string serviceIndexUrl = null)
        {
            ServiceIndexUrl = string.IsNullOrEmpty(serviceIndexUrl) ? DefaultServiceIndexUrl : serviceIndexUrl;
        }


        /// <summary>
        /// Downloads and opens the package, the caller disposes the result.
        /// An empty <paramref name="version"/> takes the latest stable one.
        /// </summary>
        public async Task<NugetPackage> GetPackageAsync(string id, string version, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(id);

            var baseAddress = await GetPackageBaseAddressAsync(token).ConfigureAwait(false);
            var name = id.ToLowerInvariant();

            if (string.IsNullOrEmpty(version))
                version = await GetLatestVersionAsync(baseAddress, id, name, token).ConfigureAwait(false);

            var fileName = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".nupkg");
            var address = $"{baseAddress}{name}/{version.ToLowerInvariant()}/{name}.{version.ToLowerInvariant()}.nupkg";

            using (var response = await SendAsync(address, token).ConfigureAwait(false))
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                    throw new NugetPackageException(NugetPackageErrorType.VersionNotFound, $"Package {id} {version} does not exist.");

                EnsureAvailable(response, id);

                using var content = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                using var file = new FileStream(fileName, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous);
                await content.CopyToAsync(file, token).ConfigureAwait(false);
            }

            try
            {
                return new NugetPackage(id, version, fileName);
            }
            catch
            {
                File.Delete(fileName);
                throw;
            }
        }

        private async Task<string> GetPackageBaseAddressAsync(CancellationToken token)
        {
            if (_packageBaseAddress != null)
                return _packageBaseAddress;

            using var response = await SendAsync(ServiceIndexUrl, token).ConfigureAwait(false);
            EnsureAvailable(response, null);

            using var content = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using var index = await JsonDocument.ParseAsync(content, cancellationToken: token).ConfigureAwait(false);

            var address = index.RootElement.GetProperty("resources").EnumerateArray()
                .Where(x => x.TryGetProperty("@type", out var type) && type.GetString() == PackageBaseAddressType)
                .Select(x => x.GetProperty("@id").GetString())
                .FirstOrDefault();

            if (string.IsNullOrEmpty(address))
                throw new NugetPackageException(NugetPackageErrorType.FeedUnavailable, $"Feed {ServiceIndexUrl} does not publish the {PackageBaseAddressType} resource.");

            return _packageBaseAddress = address.EndsWith("/", StringComparison.Ordinal) ? address : address + "/";
        }
        private async Task<string> GetLatestVersionAsync(string baseAddress, string id, string name, CancellationToken token)
        {
            using var response = await SendAsync($"{baseAddress}{name}/index.json", token).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new NugetPackageException(NugetPackageErrorType.PackageNotFound, $"Package {id} does not exist.");

            EnsureAvailable(response, id);

            using var content = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using var index = await JsonDocument.ParseAsync(content, cancellationToken: token).ConfigureAwait(false);

            var versions = index.RootElement.GetProperty("versions").EnumerateArray()
                .Select(x => x.GetString())
                .ToList();

            var latest = versions.LastOrDefault(x => !x.Contains('-')) ?? versions.LastOrDefault();
            if (latest == null)
                throw new NugetPackageException(NugetPackageErrorType.PackageNotFound, $"Package {id} has no published version.");

            return latest;
        }

        private Task<HttpResponseMessage> SendAsync(string address, CancellationToken token)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, address);

            if (!string.IsNullOrEmpty(Token))
            {
                var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{User}:{Token}"));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            }

            return _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        }
        private void EnsureAvailable(HttpResponseMessage response, string id)
        {
            if (response.IsSuccessStatusCode)
                return;

            var what = id == null ? $"Feed {ServiceIndexUrl}" : $"Package {id}";
            throw new NugetPackageException(NugetPackageErrorType.FeedUnavailable, $"{what} responded {(int)response.StatusCode} {response.ReasonPhrase}.");
        }

        /// <summary>
        /// Splits a source written as <c>Name@Version</c>, where the version is optional.
        /// </summary>
        public static (string Id, string Version) ParseSource(string source)
        {
            ArgumentNullException.ThrowIfNull(source);

            var index = source.LastIndexOf('@');

            return index > 0 && index < source.Length - 1
                ? (source.Substring(0, index), source.Substring(index + 1))
                : (source, null);
        }
    }
}
