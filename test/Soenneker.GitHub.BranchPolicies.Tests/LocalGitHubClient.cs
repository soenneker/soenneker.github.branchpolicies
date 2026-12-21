using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Octokit;
using Octokit.Internal;
using Soenneker.GitHub.Client.Abstract;

namespace Soenneker.GitHub.BranchPolicies.Tests;

internal sealed class LocalGitHubClient : HttpMessageHandler, IGitHubClientUtil
{
    private readonly GitHubClient _client;
    internal int Lookups { get; private set; }
    internal int Calls { get; private set; }

    internal LocalGitHubClient()
    {
        _client = new GitHubClient(new Connection(new ProductHeaderValue("tests"), new HttpClientAdapter(() => this)));
    }

    public ValueTask<GitHubClient> Get(string token, CancellationToken cancellationToken = default) => Get(cancellationToken);

    public ValueTask<GitHubClient> Get(CancellationToken cancellationToken = default)
    {
        Lookups++;
        return new(_client);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"restrictions":{"teams":[{"slug":"one"}],"users":[{"login":"two"}]}}""", Encoding.UTF8, "application/json")
        });
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
