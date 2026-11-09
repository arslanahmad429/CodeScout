namespace CodeScout.Contracts
{
    // Production API Contract (Route: /api/orders/checkout)
    // Downstream consumers: BillingService, MobileApp_Checkout, PaymentGateway_Service
    public class OrderDto
    {
        public int OrderId { get; set; }
        public decimal Amount { get; set; }
        public string UserId { get; set; }
        public string Status { get; set; }
    }
}
