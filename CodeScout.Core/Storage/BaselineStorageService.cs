using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using CodeScout.Core.Models;

namespace CodeScout.Core.Storage
{
    public interface IBaselineStorageService
    {
        ContractStore GetCurrentStore();
        EndpointContract GetContract(string route);
        void SaveStore(ContractStore store);
        void PromoteContract(string route, string newVersion, EndpointContract newContract);
        void ResetToDefault();
        string GetConfigPath();
        event Action<ContractStore>? OnBaselineUpdated;
    }

    public class BaselineStorageService : IBaselineStorageService, IDisposable
    {
        private readonly string _workspaceRoot;
        private readonly string _configDirectory;
        private readonly string _contractsFilePath;
        private readonly object _fileLock = new();
        private ContractStore _cachedStore;
        private FileSystemWatcher? _fileWatcher;

        public event Action<ContractStore>? OnBaselineUpdated;

        public BaselineStorageService(string? workspaceRoot = null)
        {
            _workspaceRoot = workspaceRoot ?? Directory.GetCurrentDirectory();
            _configDirectory = Path.Combine(_workspaceRoot, ".codescout");
            _contractsFilePath = Path.Combine(_configDirectory, "contracts.json");

            _cachedStore = LoadOrInitialize();
            InitializeFileWatcher();
        }

        public ContractStore GetCurrentStore() => _cachedStore;

        public string GetConfigPath() => _contractsFilePath;

        public EndpointContract GetContract(string route)
        {
            if (_cachedStore.Endpoints.TryGetValue(route, out var contract))
                return contract;

            // Match by DTO name or route pattern
            var cleanRoute = route.TrimStart('/').ToLowerInvariant();
            foreach (var kvp in _cachedStore.Endpoints)
            {
                if (!string.IsNullOrEmpty(kvp.Value.DtoName) && kvp.Value.DtoName.Equals(cleanRoute, StringComparison.OrdinalIgnoreCase))
                    return kvp.Value;
                if (kvp.Key.TrimStart('/').Equals(cleanRoute, StringComparison.OrdinalIgnoreCase))
                    return kvp.Value;
            }

            return new EndpointContract { Route = route };
        }

        public void SaveStore(ContractStore store)
        {
            lock (_fileLock)
            {
                store.LastSyncTimestamp = DateTime.UtcNow.ToString("o");
                var json = JsonSerializer.Serialize(store, new JsonSerializerOptions { WriteIndented = true });
                if (!Directory.Exists(_configDirectory))
                {
                    Directory.CreateDirectory(_configDirectory);
                }
                File.WriteAllText(_contractsFilePath, json);
                _cachedStore = store;
            }
        }

        public void PromoteContract(string route, string newVersion, EndpointContract newContract)
        {
            newContract.Version = newVersion;
            newContract.Status = "IN_SYNC";
            _cachedStore.Endpoints[route] = newContract;
            SaveStore(_cachedStore);
        }

        public void ResetToDefault()
        {
            var defaultStore = CreateDefaultSeedStore();
            SaveStore(defaultStore);
        }

        private ContractStore LoadOrInitialize()
        {
            lock (_fileLock)
            {
                if (File.Exists(_contractsFilePath))
                {
                    try
                    {
                        var json = File.ReadAllText(_contractsFilePath);
                        var store = JsonSerializer.Deserialize<ContractStore>(json);
                        if (store != null) return store;
                    }
                    catch
                    {
                        // Parse error fallback
                    }
                }

                // If not found or corrupted, initialize new seed store
                var seed = CreateDefaultSeedStore();
                SaveStore(seed);
                return seed;
            }
        }

        private void InitializeFileWatcher()
        {
            try
            {
                if (!Directory.Exists(_configDirectory))
                {
                    Directory.CreateDirectory(_configDirectory);
                }

                _fileWatcher = new FileSystemWatcher(_configDirectory, "contracts.json")
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size
                };

                _fileWatcher.Changed += (s, e) => HandleFileChanged();
                _fileWatcher.Created += (s, e) => HandleFileChanged();
                _fileWatcher.EnableRaisingEvents = true;
            }
            catch
            {
                // FileWatcher permission guard
            }
        }

        private void HandleFileChanged()
        {
            // Debounce file lock contention from git pull
            System.Threading.Thread.Sleep(50);
            try
            {
                lock (_fileLock)
                {
                    if (File.Exists(_contractsFilePath))
                    {
                        var json = File.ReadAllText(_contractsFilePath);
                        var updated = JsonSerializer.Deserialize<ContractStore>(json);
                        if (updated != null)
                        {
                            _cachedStore = updated;
                            OnBaselineUpdated?.Invoke(updated);
                        }
                    }
                }
            }
            catch
            {
                // Non-blocking retry on write lock
            }
        }

        private ContractStore CreateDefaultSeedStore()
        {
            return new ContractStore
            {
                ProjectName = "CodeScout",
                SchemaVersion = "1.0.0",
                LastSyncTimestamp = DateTime.UtcNow.ToString("o"),
                Endpoints = new Dictionary<string, EndpointContract>(),
                ConsumerTopology = new List<ConsumerDependency>()
            };
        }

        public void Dispose()
        {
            _fileWatcher?.Dispose();
        }
    }
}
