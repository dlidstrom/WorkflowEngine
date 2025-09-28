namespace Workflows;

public static class WorkflowProperties
{
  public static PropertyKey<T> Create<T>(string key) => new(key);

  public static readonly PropertyKey<SomeLargeClass> LargeClass = nameof(LargeClass);
  public static readonly PropertyKey<SmallerClass> SmallerClass = nameof(SmallerClass);
  public static readonly PropertyKey<SmallerClass> SmallerClass2 = nameof(SmallerClass2);

  // Pre-defined properties
  public static readonly PropertyKey<bool> ConditionResult = "workflow.conditionResult";
  public static readonly PropertyKey<bool> BranchTaken = "workflow.branchTaken";

  // Order processing properties
  public static readonly PropertyKey<string> OrderId = "order.id";
  public static readonly PropertyKey<string> CustomerId = "order.customerId";
  public static readonly PropertyKey<decimal> OrderAmount = "order.amount";
  public static readonly PropertyKey<List<string>> OrderItems = "order.items";
  public static readonly PropertyKey<DateTime> OrderCreatedAt = "order.createdAt";
  public static readonly PropertyKey<string> OrderStatus = "order.status";

  // Payment properties
  public static readonly PropertyKey<string> TransactionId = "payment.transactionId";
  public static readonly PropertyKey<bool> PaymentSuccessful = "payment.successful";

  // Inventory properties
  public static readonly PropertyKey<bool> InventoryReserved = "inventory.reserved";
  public static readonly PropertyKey<int> AvailableQuantity = "inventory.availableQuantity";
  public static readonly PropertyKey<List<string>> ReservedItems = "inventory.reservedItems";
  public static readonly PropertyKey<int> ReservedItemCount = "inventory.reservedItems.count";

  // Shipping properties
  public static readonly PropertyKey<string> TrackingNumber = "shipping.trackingNumber";
  public static readonly PropertyKey<DateTime> ShippedAt = "shipping.shippedAt";
  public static readonly PropertyKey<string> ShippingCarrier = "shipping.carrier";
}
