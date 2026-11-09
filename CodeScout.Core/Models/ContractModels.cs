using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CodeScout.Core.Models
{
    public class ContractStore
    {
        [JsonPropertyName("schemaVersion")]
        public string SchemaVersion { get; set; } = "1.0.0";

        [JsonPropertyName("projectName")]
        public string ProjectName { get; set; } = "DefaultProject";

        [JsonPropertyName("lastSyncTimestamp")]
        public string LastSyncTimestamp { get; set; } = DateTime.UtcNow.ToString("o");

        [JsonPropertyName("endpoints")]
        public Dictionary<string, EndpointContract> Endpoints { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        [JsonPropertyName("consumerTopology")]
        public List<ConsumerDependency> ConsumerTopology { get; set; } = new();
    }

    public class EndpointContract
    {
        [JsonPropertyName("route")]
        public string Route { get; set; } = string.Empty;

        [JsonPropertyName("httpMethod")]
        public string HttpMethod { get; set; } = "GET"; // GET, POST, PUT, DELETE, PATCH

        [JsonPropertyName("serviceName")]
        public string ServiceName { get; set; } = "Service";

        [JsonPropertyName("controllerName")]
        public string ControllerName { get; set; } = string.Empty;

        [JsonPropertyName("actionName")]
        public string ActionName { get; set; } = string.Empty;

        [JsonPropertyName("dtoName")]
        public string DtoName { get; set; } = string.Empty;

        [JsonPropertyName("returnType")]
        public string ReturnType { get; set; } = "IActionResult";

        [JsonPropertyName("version")]
        public string Version { get; set; } = "v1.0";

        [JsonPropertyName("rawCode")]
        public string RawCode { get; set; } = string.Empty;

        [JsonPropertyName("parameters")]
        public Dictionary<string, ParameterDef> Parameters { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        [JsonPropertyName("properties")]
        public Dictionary<string, PropertyDef> Properties { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        [JsonPropertyName("impactedConsumers")]
        public List<string> ImpactedConsumers { get; set; } = new();

        [JsonPropertyName("status")]
        public string Status { get; set; } = "IN_SYNC";
    }

    public class ParameterDef
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = "string";

        [JsonPropertyName("source")]
        public string Source { get; set; } = "FromQuery"; // FromRoute, FromQuery, FromBody, FromHeader

        [JsonPropertyName("isOptional")]
        public bool IsOptional { get; set; } = false;

        [JsonPropertyName("lineNumber")]
        public int LineNumber { get; set; } = 1;
    }

    public class PropertyDef
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = "string";

        [JsonPropertyName("isNullable")]
        public bool IsNullable { get; set; } = false;

        [JsonPropertyName("lineNumber")]
        public int LineNumber { get; set; } = 1;
    }

    public class ConsumerDependency
    {
        [JsonPropertyName("consumerServiceName")]
        public string ConsumerServiceName { get; set; } = string.Empty;

        [JsonPropertyName("consumerType")]
        public string ConsumerType { get; set; } = "Microservice"; // MobileApp, WebStorefront, Microservice, Worker

        [JsonPropertyName("producerEndpointRoute")]
        public string ProducerEndpointRoute { get; set; } = string.Empty;

        [JsonPropertyName("requiredFields")]
        public List<string> RequiredFields { get; set; } = new();

        [JsonPropertyName("failureMode")]
        public string FailureMode { get; set; } = "Deserialization Crash"; // Deserialization Crash, HTTP 400, HTTP 405, Missing Key
    }
}
