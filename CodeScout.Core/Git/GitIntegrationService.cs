using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using CodeScout.Core.Models;
using CodeScout.Core.Roslyn;
using CodeScout.Core.Storage;

namespace CodeScout.Core.Git
{
    public interface IGitIntegrationService
    {
        GitRemoteStatus CheckRemoteDriftStatus();
        SemanticGitDiff ComputeSemanticGitDiff();
        StagedContractCheckResult VerifyStagedChanges();
    }

    public class GitIntegrationService : IGitIntegrationService
    {
        private readonly string _workspaceRoot;
        private readonly IBaselineStorageService _storage;
        private readonly IRoslynContractExtractor _roslyn;
        private readonly IInvariantRuleEngine _ruleEngine;

        public GitIntegrationService(
            IBaselineStorageService storage,
            IRoslynContractExtractor roslyn,
            IInvariantRuleEngine ruleEngine,
            string? workspaceRoot = null)
        {
            _storage = storage;
            _roslyn = roslyn;
            _ruleEngine = ruleEngine;
            _workspaceRoot = workspaceRoot ?? Directory.GetCurrentDirectory();
        }

        public GitRemoteStatus CheckRemoteDriftStatus()
        {
            var status = new GitRemoteStatus();

            if (!IsGitRepo())
            {
                status.IsGitRepository = false;
                status.DriftNotice = "Local workspace is not a Git repository. Operating in 100% offline local-first mode.";
                return status;
            }

            status.IsGitRepository = true;
            status.CurrentBranch = RunGitCommand("rev-parse --abbrev-ref HEAD").Trim();
            if (string.IsNullOrEmpty(status.CurrentBranch)) status.CurrentBranch = "main";

            // Check upstream tracking branch (e.g. origin/main)
            var upstream = RunGitCommand("rev-parse --abbrev-ref @{u}").Trim();
            if (!string.IsNullOrEmpty(upstream) && !upstream.Contains("fatal:"))
            {
                status.RemoteTrackingBranch = upstream;
            }

            // Check commits behind/ahead safely without pulling (rev-list count)
            var counts = RunGitCommand("rev-list --left-right --count HEAD...@{u}").Trim();
            if (!string.IsNullOrEmpty(counts) && !counts.Contains("fatal:"))
            {
                var parts = counts.Split('\t', ' ');
                if (parts.Length >= 2 && int.TryParse(parts[0], out var ahead) && int.TryParse(parts[1], out var behind))
                {
                    status.AheadCount = ahead;
                    status.BehindCount = behind;
                    status.HasRemoteDrift = behind > 0;

                    if (status.HasRemoteDrift)
                    {
                        status.DriftNotice = $"Remote branch '{status.RemoteTrackingBranch}' has {behind} new commit(s). Run 'git pull' to synchronize.";
                    }
                    else
                    {
                        status.DriftNotice = $"Local branch '{status.CurrentBranch}' is in sync with '{status.RemoteTrackingBranch}'.";
                    }
                }
            }
            else
            {
                status.DriftNotice = $"Branch '{status.CurrentBranch}' (local tracking). Zero unmerged remote drift detected.";
            }

            return status;
        }

        public SemanticGitDiff ComputeSemanticGitDiff()
        {
            var diffResult = new SemanticGitDiff();

            if (!IsGitRepo())
            {
                diffResult.Summary = "Local workspace (Non-Git). File evaluation active.";
                return diffResult;
            }

            // 1. Get textual diff stats (lines added / lines deleted)
            var numstat = RunGitCommand("diff --stat HEAD").Trim();
            if (!string.IsNullOrEmpty(numstat))
            {
                var lines = numstat.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                diffResult.Summary = lines.LastOrDefault() ?? "No uncommitted Git modifications.";
            }

            // 2. Extract diffed C# files
            var changedFilesRaw = RunGitCommand("diff --name-only HEAD").Trim();
            var changedFiles = changedFilesRaw
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                .ToList();

            diffResult.TotalFilesChanged = changedFiles.Count;

            var store = _storage.GetCurrentStore();

            foreach (var relPath in changedFiles)
            {
                var fullPath = Path.Combine(_workspaceRoot, relPath);
                if (File.Exists(fullPath))
                {
                    var fileContent = File.ReadAllText(fullPath);
                    var candidate = _roslyn.ExtractFromSourceText(fileContent);

                    // Find matching baseline
                    EndpointContract? baseline = null;
                    foreach (var ep in store.Endpoints.Values)
                    {
                        if (ep.Route.Equals(candidate.Route, StringComparison.OrdinalIgnoreCase) ||
                            ep.DtoName.Equals(candidate.DtoName, StringComparison.OrdinalIgnoreCase) ||
                            ep.ControllerName.Equals(candidate.ControllerName, StringComparison.OrdinalIgnoreCase))
                        {
                            baseline = ep;
                            break;
                        }
                    }

                    if (baseline != null)
                    {
                        var eval = _ruleEngine.EvaluateContractDelta(baseline, candidate, store.ConsumerTopology);
                        if (eval.HasViolation)
                        {
                            foreach (var v in eval.Violations)
                            {
                                diffResult.ContractMutations.Add(v);
                            }
                        }
                    }
                    else
                    {
                        diffResult.ContractAdditions.Add($"New Endpoint/Model: {candidate.Route} ({candidate.DtoName})");
                    }
                }
            }

            diffResult.IsSafeToMerge = diffResult.ContractMutations.Count == 0;
            return diffResult;
        }

        public StagedContractCheckResult VerifyStagedChanges()
        {
            var result = new StagedContractCheckResult();

            if (!IsGitRepo())
            {
                result.OutputMessage = "Non-Git repository. Pre-commit check skipped.";
                return result;
            }

            var stagedFilesRaw = RunGitCommand("diff --cached --name-only").Trim();
            var stagedCsFiles = stagedFilesRaw
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                .ToList();

            result.StagedFilesChecked = stagedCsFiles;

            if (stagedCsFiles.Count == 0)
            {
                result.IsCompliant = true;
                result.ExitCode = 0;
                result.OutputMessage = "No C# files staged for commit. Pre-commit invariant check passed.";
                return result;
            }

            var store = _storage.GetCurrentStore();

            foreach (var relPath in stagedCsFiles)
            {
                var fullPath = Path.Combine(_workspaceRoot, relPath);
                if (File.Exists(fullPath))
                {
                    var fileContent = File.ReadAllText(fullPath);
                    var candidate = _roslyn.ExtractFromSourceText(fileContent);

                    foreach (var baseline in store.Endpoints.Values)
                    {
                        if (baseline.Route.Equals(candidate.Route, StringComparison.OrdinalIgnoreCase) ||
                            baseline.DtoName.Equals(candidate.DtoName, StringComparison.OrdinalIgnoreCase))
                        {
                            var eval = _ruleEngine.EvaluateContractDelta(baseline, candidate, store.ConsumerTopology);
                            if (eval.HasViolation)
                            {
                                foreach (var v in eval.Violations)
                                {
                                    result.Violations.Add(v);
                                }
                            }
                        }
                    }
                }
            }

            result.IsCompliant = result.Violations.Count == 0;
            result.ExitCode = result.IsCompliant ? 0 : 1;

            if (result.IsCompliant)
            {
                result.OutputMessage = $"[CodeScout Sentinel] ✅ {stagedCsFiles.Count} staged file(s) verified. All contracts compliant.";
            }
            else
            {
                result.OutputMessage = $"[CodeScout Sentinel] 🚨 COMMIT BLOCKED! {result.Violations.Count} breaking invariant violation(s) staged across {stagedCsFiles.Count} file(s).";
            }

            return result;
        }

        private bool IsGitRepo()
        {
            return Directory.Exists(Path.Combine(_workspaceRoot, ".git")) ||
                   !string.IsNullOrEmpty(RunGitCommand("rev-parse --is-inside-work-tree").Trim());
        }

        private string RunGitCommand(string args)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = args,
                    WorkingDirectory = _workspaceRoot,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                if (process == null) return string.Empty;

                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit(3000);
                return output;
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
