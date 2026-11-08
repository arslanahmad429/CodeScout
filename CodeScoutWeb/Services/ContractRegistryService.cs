using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Services
{
    public interface IContractRegistryService
    {
        EndpointContract GetContract(string route);
        List<EndpointContract> GetAllContracts();
        List<ConsumerDependency> GetConsumersForEndpoint(string route);
        void UpdateContract(string route, string newVersion, Dictionary<string, PropertyDef> properties, string rawCode);
        void ResetToDefault();
    }

    public class ContractRegistryService : IContractRegistryService
    {
        private readonly ConcurrentDictionary<string, EndpointContract> _contracts = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<ConsumerDependency> _dependencies = new();

        public ContractRegistryService()
        {
            SeedInitialState();
        }

        public EndpointContract GetContract(string route)
        {
            if (_contracts.TryGetValue(route, out var contract))
            {
                return contract;
            }

            // Fallback default
            return _contracts.Values.FirstOrDefault() ?? new EndpointContract();
        }

        public List<EndpointContract> GetAllContracts()
        {
            return _contracts.Values.ToList();
        }

        public List<ConsumerDependency> GetConsumersForEndpoint(string route)
        {
            return _dependencies.Where(d => d.ProducerEndpointRoute.Equals(route, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        public void UpdateContract(string route, string newVersion, Dictionary<string, PropertyDef> properties, string rawCode)
        {
            if (_contracts.TryGetValue(route, out var contract))
            {
                contract.Version = newVersion;
                contract.Properties = new Dictionary<string, PropertyDef>(properties, StringComparer.OrdinalIgnoreCase);
                contract.RawCode = rawCode;
                contract.LastUpdated = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            }
        }

        public void ResetToDefault()
        {
            _contracts.Clear();
            _dependencies.Clear();
            SeedInitialState();
        }

        private void SeedInitialState()
        {
            // 1. OrderService -> /api/orders/checkout (OrderDto)
            var orderCode = @"public class OrderDto
{
    public int OrderId { get; set; }
    public decimal Amount { get; set; }
    public string UserId { get; set; }
    public string Status { get; set; }
}";

            var orderProps = new Dictionary<string, PropertyDef>(StringComparer.OrdinalIgnoreCase)
            {
                ["OrderId"] = new PropertyDef { Name = "OrderId", Type = "int", LineNumber = 3 },
                ["Amount"] = new PropertyDef { Name = "Amount", Type = "decimal", LineNumber = 4 },
                ["UserId"] = new PropertyDef { Name = "UserId", Type = "string", LineNumber = 5 },
                ["Status"] = new PropertyDef { Name = "Status", Type = "string", LineNumber = 6 }
            };

            _contracts["/api/orders/checkout"] = new EndpointContract
            {
                Route = "/api/orders/checkout",
                ServiceName = "OrderService",
                DtoName = "OrderDto",
                RawCode = orderCode,
                Properties = orderProps,
                Version = "v1.0",
                LastUpdated = "2026-11-05 14:00"
            };

            // 2. ProductCatalog -> /api/products/details
            var productCode = @"public class ProductDto
{
    public int ProductId { get; set; }
    public string Title { get; set; }
    public decimal Price { get; set; }
    public string Category { get; set; }
}";
            var prodProps = new Dictionary<string, PropertyDef>(StringComparer.OrdinalIgnoreCase)
            {
                ["ProductId"] = new PropertyDef { Name = "ProductId", Type = "int", LineNumber = 3 },
                ["Title"] = new PropertyDef { Name = "Title", Type = "string", LineNumber = 4 },
                ["Price"] = new PropertyDef { Name = "Price", Type = "decimal", LineNumber = 5 },
                ["Category"] = new PropertyDef { Name = "Category", Type = "string", LineNumber = 6 }
            };
            _contracts["/api/products/details"] = new EndpointContract
            {
                Route = "/api/products/details",
                ServiceName = "CatalogService",
                DtoName = "ProductDto",
                RawCode = productCode,
                Properties = prodProps,
                Version = "v1.2",
                LastUpdated = "2026-11-04 11:20"
            };

            // 3. UserAuth -> /api/auth/profile
            var userCode = @"public class UserProfileDto
{
    public int UserId { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
}";
            var userProps = new Dictionary<string, PropertyDef>(StringComparer.OrdinalIgnoreCase)
            {
                ["UserId"] = new PropertyDef { Name = "UserId", Type = "int", LineNumber = 3 },
                ["Email"] = new PropertyDef { Name = "Email", Type = "string", LineNumber = 4 },
                ["PhoneNumber"] = new PropertyDef { Name = "PhoneNumber", Type = "string", LineNumber = 5 }
            };
            _contracts["/api/auth/profile"] = new EndpointContract
            {
                Route = "/api/auth/profile",
                ServiceName = "AuthService",
                DtoName = "UserProfileDto",
                RawCode = userCode,
                Properties = userProps,
                Version = "v2.0",
                LastUpdated = "2026-11-02 09:15"
            };

            // Registered Consumer Dependencies for OrderService
            _dependencies.Add(new ConsumerDependency
            {
                ConsumerServiceName = "BillingService",
                ProducerEndpointRoute = "/api/orders/checkout",
                RequiredFields = new List<string> { "OrderId", "Amount" },
                Severity = "FATAL_CRASH",
                FailureReason = "Throws NullReferenceException when calculating payment gateway credit card charges."
            });

            _dependencies.Add(new ConsumerDependency
            {
                ConsumerServiceName = "MobileApp (iOS / Android)",
                ProducerEndpointRoute = "/api/orders/checkout",
                RequiredFields = new List<string> { "OrderId", "Amount", "Status" },
                Severity = "DESERIALIZATION_FAILURE",
                FailureReason = "Client JSON deserialization parser crashes on missing or mutated primitive types upon receipt."
            });

            _dependencies.Add(new ConsumerDependency
            {
                ConsumerServiceName = "NotificationWorker",
                ProducerEndpointRoute = "/api/orders/checkout",
                RequiredFields = new List<string> { "OrderId", "UserId" },
                Severity = "DELIVERY_FAILURE",
                FailureReason = "Cannot resolve customer recipient profile to dispatch SMS / Email receipt."
            });

            // Dependencies for CatalogService
            _dependencies.Add(new ConsumerDependency
            {
                ConsumerServiceName = "SearchIndexingWorker",
                ProducerEndpointRoute = "/api/products/details",
                RequiredFields = new List<string> { "ProductId", "Title", "Price" },
                Severity = "INDEX_CORRUPTION",
                FailureReason = "Elasticsearch schema mapping failure on missing or altered price."
            });
        }
    }
}
