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

            // Return first endpoint or empty fallback
            foreach (var ep in _cachedStore.Endpoints.Values)
                return ep;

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
            var store = new ContractStore
            {
                ProjectName = "ECommerce_Core",
                SchemaVersion = "1.0.0",
                LastSyncTimestamp = DateTime.UtcNow.ToString("o")
            };

            // Order Checkout Endpoint
            var orderCode = @"public class OrderDto
{
    public int OrderId { get; set; }
    public decimal Amount { get; set; }
    public string UserId { get; set; }
    public string Status { get; set; }
}";

            var orderContract = new EndpointContract
            {
                Route = "/api/orders/checkout",
                HttpMethod = "POST",
                ServiceName = "OrderService",
                ControllerName = "OrderController",
                ActionName = "Checkout",
                DtoName = "OrderDto",
                ReturnType = "IActionResult",
                Version = "v1.0",
                Status = "IN_SYNC",
                RawCode = orderCode,
                ImpactedConsumers = new() { "MobileApp_Checkout", "PaymentGateway_Service", "NotificationWorker" }
            };

            orderContract.Properties["OrderId"] = new PropertyDef { Name = "OrderId", Type = "int", LineNumber = 3 };
            orderContract.Properties["Amount"] = new PropertyDef { Name = "Amount", Type = "decimal", LineNumber = 4 };
            orderContract.Properties["UserId"] = new PropertyDef { Name = "UserId", Type = "string", LineNumber = 5 };
            orderContract.Properties["Status"] = new PropertyDef { Name = "Status", Type = "string", LineNumber = 6 };

            orderContract.Parameters["id"] = new ParameterDef { Name = "id", Type = "int", Source = "FromRoute", LineNumber = 1 };

            store.Endpoints[orderContract.Route] = orderContract;

            // Product Details Endpoint
            var productContract = new EndpointContract
            {
                Route = "/api/products/details",
                HttpMethod = "GET",
                ServiceName = "ProductCatalog",
                ControllerName = "ProductController",
                ActionName = "GetDetails",
                DtoName = "ProductDto",
                ReturnType = "IActionResult",
                Version = "v1.2",
                Status = "IN_SYNC",
                RawCode = "public class ProductDto { public int ProductId { get; set; } public string Sku { get; set; } }",
                ImpactedConsumers = new() { "Web_Storefront", "Inventory_Sync" }
            };
            productContract.Properties["ProductId"] = new PropertyDef { Name = "ProductId", Type = "int", LineNumber = 2 };
            productContract.Properties["Sku"] = new PropertyDef { Name = "Sku", Type = "string", LineNumber = 3 };
            store.Endpoints[productContract.Route] = productContract;

            // Registered Consumer Dependencies
            store.ConsumerTopology.Add(new ConsumerDependency
            {
                ConsumerServiceName = "BillingService",
                ConsumerType = "Microservice",
                ProducerEndpointRoute = "/api/orders/checkout",
                RequiredFields = new() { "OrderId", "Amount" },
                FailureMode = "NullReferenceException on payment charge"
            });

            store.ConsumerTopology.Add(new ConsumerDependency
            {
                ConsumerServiceName = "MobileApp_Checkout",
                ConsumerType = "MobileApp",
                ProducerEndpointRoute = "/api/orders/checkout",
                RequiredFields = new() { "OrderId", "Amount", "Status" },
                FailureMode = "JSON deserializer rejects missing primitive"
            });

            store.ConsumerTopology.Add(new ConsumerDependency
            {
                ConsumerServiceName = "NotificationWorker",
                ConsumerType = "Worker",
                ProducerEndpointRoute = "/api/orders/checkout",
                RequiredFields = new() { "OrderId", "UserId" },
                FailureMode = "SMS receipt cannot resolve customer UserId"
            });

            store.ConsumerTopology.Add(new ConsumerDependency
            {
                ConsumerServiceName = "Web_Storefront",
                ConsumerType = "WebStorefront",
                ProducerEndpointRoute = "/api/products/details",
                RequiredFields = new() { "ProductId", "Sku" },
                FailureMode = "Catalog renders empty item card"
            });

            return store;
        }

        public void Dispose()
        {
            _fileWatcher?.Dispose();
        }
    }
}
