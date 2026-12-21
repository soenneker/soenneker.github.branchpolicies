using System;
using System.Collections.Generic;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Octokit;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;
using Soenneker.GitHub.BranchPolicies.Abstract;
using Soenneker.GitHub.Client.Abstract;

namespace Soenneker.GitHub.BranchPolicies;

/// <inheritdoc cref="IGitHubBranchPoliciesUtil" />
public sealed class GitHubBranchPoliciesUtil : IGitHubBranchPoliciesUtil
{
    private readonly ILogger<GitHubBranchPoliciesUtil> _logger;
    private readonly IGitHubClientUtil _gitHubClientUtil;

    public GitHubBranchPoliciesUtil(ILogger<GitHubBranchPoliciesUtil> logger, IGitHubClientUtil gitHubClientUtil)
    {
        _logger = logger;
        _gitHubClientUtil = gitHubClientUtil;
    }

    public async ValueTask<BranchProtectionSettings?> GetBranchPolicy(string repo, string owner, string branch = "main", CancellationToken cancellationToken = default)
    {
        GitHubClient client = await _gitHubClientUtil.Get(cancellationToken).NoSync();
        return await ReadBranchPolicy(client, repo, owner, branch).NoSync();
    }

    private async ValueTask<BranchProtectionSettings?> ReadBranchPolicy(GitHubClient client, string repo, string owner, string branch)
    {
        GitHubBranchPoliciesLog.Get(_logger, repo, branch, null);

        try
        {
            return await client.Repository.Branch.GetBranchProtection(owner, repo, branch).NoSync();
        }
        catch (NotFoundException)
        {
            GitHubBranchPoliciesLog.NotFound(_logger, repo, branch, null);
            return null;
        }
    }

    public async ValueTask AddBranchStatusCheckPolicy(string repo, string owner, List<string> contexts, string branch = "main", CancellationToken cancellationToken = default)
    {
        GitHubBranchPoliciesLog.AddStatusChecks(_logger, branch, null);

        var requiredStatusChecksUpdate = new BranchProtectionRequiredStatusChecksUpdate(false, contexts);
        await (await _gitHubClientUtil.Get(cancellationToken).NoSync()).Repository.Branch
            .UpdateRequiredStatusChecks(owner, repo, branch, requiredStatusChecksUpdate)
            .NoSync();
    }

    public async ValueTask AddBranchReviewPolicy(string repo, string owner, string branch = "main", CancellationToken cancellationToken = default)
    {
        GitHubBranchPoliciesLog.AddReview(_logger, branch, null);

        GitHubClient client = await _gitHubClientUtil.Get(cancellationToken).NoSync();
        BranchProtectionSettings? existing = await ReadBranchPolicy(client, repo, owner, branch).NoSync();

        var requiredReviewsUpdate = new BranchProtectionRequiredReviewsUpdate(false, true, 1,
            existing?.RequiredPullRequestReviews?.RequireLastPushApproval ?? false);

        BranchProtectionRequiredStatusChecksUpdate? statusChecks = existing?.RequiredStatusChecks is { } currentChecks
            ? new BranchProtectionRequiredStatusChecksUpdate(currentChecks.Strict, currentChecks.Contexts)
            : null;

        BranchProtectionPushRestrictionsUpdate? restrictions = CreateRestrictionsUpdate(existing?.Restrictions);

        var settings = new BranchProtectionSettingsUpdate(
            statusChecks,
            requiredReviewsUpdate,
            restrictions,
            existing?.RequiredSignatures?.Enabled ?? false,
            existing?.EnforceAdmins?.Enabled ?? false,
            existing?.RequiredLinearHistory?.Enabled ?? false,
            existing?.AllowForcePushes?.Enabled,
            existing?.AllowDeletions?.Enabled ?? false,
            existing?.BlockCreations?.Enabled ?? false,
            existing?.RequiredConversationResolution?.Enabled ?? false,
            existing?.LockBranch?.Enabled ?? false);

        cancellationToken.ThrowIfCancellationRequested();
        await client.Repository.Branch.UpdateBranchProtection(owner, repo, branch, settings).NoSync();
    }

    public async ValueTask DeleteBranchPolicy(string repo, string owner, string branch = "main", CancellationToken cancellationToken = default)
    {
        GitHubBranchPoliciesLog.Delete(_logger, repo, branch, null);

        await (await _gitHubClientUtil.Get(cancellationToken).NoSync()).Repository.Branch.DeleteBranchProtection(owner, repo, branch).NoSync();
    }

    private static BranchProtectionPushRestrictionsUpdate? CreateRestrictionsUpdate(BranchProtectionPushRestrictions? restrictions)
    {
        if (restrictions == null)
            return null;

        var slugs = new List<string>(restrictions.Teams.Count);
        foreach (var team in restrictions.Teams)
            if (!string.IsNullOrEmpty(team.Slug))
                slugs.Add(team.Slug);

        var logins = new List<string>(restrictions.Users.Count);
        foreach (var user in restrictions.Users)
            if (!string.IsNullOrEmpty(user.Login))
                logins.Add(user.Login);

        var teams = new BranchProtectionTeamCollection(slugs);
        var users = new BranchProtectionUserCollection(logins);
        return new BranchProtectionPushRestrictionsUpdate(teams, users);
    }
}
