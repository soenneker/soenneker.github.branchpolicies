using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;

namespace Soenneker.GitHub.BranchPolicies.Tests;

public sealed class RequestTests
{
    [Test]
    public async Task Review_update_uses_the_same_client(CancellationToken cancellationToken)
    {
        using var client = new LocalGitHubClient();
        var util = new GitHubBranchPoliciesUtil(NullLogger<GitHubBranchPoliciesUtil>.Instance, client);
        await util.AddBranchReviewPolicy("repo", "owner", cancellationToken: cancellationToken);
        if (client.Lookups != 1 || client.Calls != 2)
            throw new InvalidOperationException("Expected one client and two branch requests.");
    }
}
