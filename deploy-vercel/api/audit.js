export default function handler(req, res) {
  res.setHeader('Access-Control-Allow-Origin', '*');
  res.setHeader('Access-Control-Allow-Methods', 'GET, OPTIONS');
  res.setHeader('Access-Control-Allow-Headers', 'Content-Type');

  if (req.method === 'OPTIONS') {
    return res.status(200).end();
  }

  return res.status(200).json({
    projectName: "CodeScout Microservice Mesh",
    integrityScore: 100,
    scannedEndpointsCount: 4,
    brokenCount: 0,
    endpoints: [
      {
        route: "/api/orders/checkout",
        serviceName: "OrderService",
        controllerName: "OrderController",
        actionName: "Checkout",
        dtoName: "OrderDto",
        version: "v1.0",
        status: "IN_SYNC",
        impactedConsumers: ["BillingService", "MobileApp (iOS / Android)", "NotificationWorker"]
      },
      {
        route: "/api/billing/charge",
        serviceName: "BillingService",
        controllerName: "BillingController",
        actionName: "ChargeCard",
        dtoName: "ChargeRequestDto",
        version: "v1.0",
        status: "IN_SYNC",
        impactedConsumers: ["PaymentGatewayWorker"]
      },
      {
        route: "/api/catalog/products",
        serviceName: "CatalogService",
        controllerName: "ProductController",
        actionName: "GetProducts",
        dtoName: "ProductDto",
        version: "v1.2",
        status: "IN_SYNC",
        impactedConsumers: ["WebStorefront", "SearchIndexer"]
      },
      {
        route: "/api/auth/token",
        serviceName: "IdentityService",
        controllerName: "AuthController",
        actionName: "GenerateToken",
        dtoName: "TokenResponseDto",
        version: "v1.0",
        status: "IN_SYNC",
        impactedConsumers: ["GatewayReverseProxy", "MobileApp (iOS / Android)"]
      }
    ]
  });
}
