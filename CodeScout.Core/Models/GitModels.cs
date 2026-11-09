using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CodeScout.Core.Models
{
    public class GitRemoteStatus
    {
        [JsonPropertyName("isGitRepository")]
        public bool IsGitRepository { get; set; }

        [JsonPropertyName("currentBranch")]
        public string CurrentBranch { get; set; } = "unknown";

        [JsonPropertyName("remoteTrackingBranch")]
        public string RemoteTrackingBranch { get; set; } = "origin/main";

        [JsonPropertyName("hasRemoteDrift")]
        public bool HasRemoteDrift { get; set; }

        [JsonPropertyName("behindCount")]
        public int BehindCount { get; set; }

        [JsonPropertyName("aheadCount")]
        public int AheadCount { get; set; }

        [JsonPropertyName("lastFetchTimestamp")]
        public string? LastFetchTimestamp { get; set; }

        [JsonPropertyName("driftNotice")]
        public string? DriftNotice { get; set; }
    }

    public class SemanticGitDiff
    {
        [JsonPropertyName("totalFilesChanged")]
        public int TotalFilesChanged { get; set; }

        [JsonPropertyName("linesAdded")]
        public int LinesAdded { get; set; }

        [JsonPropertyName("linesDeleted")]
        public int LinesDeleted { get; set; }

        [JsonPropertyName("contractAdditions")]
        public List<string> ContractAdditions { get; set; } = new();

        [JsonPropertyName("contractMutations")]
        public List<InvariantViolation> ContractMutations { get; set; } = new();

        [JsonPropertyName("isSafeToMerge")]
        public bool IsSafeToMerge { get; set; } = true;

        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;
    }

    public class StagedContractCheckResult
    {
        [JsonPropertyName("isCompliant")]
        public bool IsCompliant { get; set; } = true;

        [JsonPropertyName("exitCode")]
        public int ExitCode { get; set; } = 0;

        [JsonPropertyName("stagedFilesChecked")]
        public List<string> StagedFilesChecked { get; set; } = new();

        [JsonPropertyName("violations")]
        public List<InvariantViolation> Violations { get; set; } = new();

        [JsonPropertyName("outputMessage")]
        public string OutputMessage { get; set; } = string.Empty;
    }
}
