using Microsoft.Extensions.Logging;
using System;

namespace Soenneker.GitHub.BranchPolicies;

internal static class GitHubBranchPoliciesLog
{
    internal static readonly Action<ILogger, string?, string?, Exception?> Get =
        LoggerMessage.Define<string?, string?>(LogLevel.Debug, default, "Getting branch policy for repository ({repo}) for branch ({branch}) ...");

    internal static readonly Action<ILogger, string?, string?, Exception?> NotFound =
        LoggerMessage.Define<string?, string?>(LogLevel.Debug, default, "Branch protection not found for repository ({repo}) for branch ({branch})");

    internal static readonly Action<ILogger, string?, Exception?> AddStatusChecks =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Adding branch status check policy for branch ('{branch}')...");

    internal static readonly Action<ILogger, string?, Exception?> AddReview =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Adding branch review policy for branch ('{branch}')...");

    internal static readonly Action<ILogger, string?, string?, Exception?> Delete =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Removing branch policy for repository ({repo}) for branch ({branch}) ...");
}
