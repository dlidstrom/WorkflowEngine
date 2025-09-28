namespace Workflows;

public static class TypeSafeWorkflowExample1
{
  // Define reusable named steps with better logging
  private static readonly WorkflowStepBase ValidateOrderData = SimpleStepBuilder.New(
    "ValidateOrderData",
    [],
    [],
    null,
    Functions.Try(async ctx =>
    {
      string? customerId = ctx.GetProperty(WorkflowProperties.CustomerId);
      decimal amount = ctx.GetProperty(WorkflowProperties.OrderAmount);
      //List<string> items = ctx.GetProperty(WorkflowProperties.OrderItems, []);

      // Log validation details
      // var validationProps = new Dictionary<string, object?>
      // {
      //     ["customerId"] = customerId,
      //     ["amount"] = amount,
      //     ["itemCount"] = items.Count
      // };

      if (string.IsNullOrEmpty(customerId))
      {
        throw new InvalidOperationException("Customer ID is required");
      }

      if (amount <= 0)
      {
        throw new InvalidOperationException("Order amount must be positive");
      }

      ctx.SetProperty(WorkflowProperties.OrderId, Guid.NewGuid().ToString());
      ctx.SetProperty(WorkflowProperties.OrderCreatedAt, DateTime.UtcNow);
      ctx.SetProperty(WorkflowProperties.OrderStatus, "validated");

      await Task.Delay(50);
    }, "Order validation failed"));

  private static readonly StepBuilder ProcessPayment = SimpleStepBuilder.New(
    "ProcessPayment",
    [],
    [],
    null,
    Functions.Try(async ctx =>
    {
      string orderId = ctx.GetProperty(WorkflowProperties.OrderId, "");
      decimal amount = ctx.GetProperty(WorkflowProperties.OrderAmount);
      //object? paymentData = ctx.GetProperty(WorkflowProperties.EventData);

      await Task.Delay(100);

      string transactionId = Guid.NewGuid().ToString();
      ctx.SetProperty(WorkflowProperties.TransactionId, transactionId);
      ctx.SetProperty(WorkflowProperties.PaymentSuccessful, true);
      ctx.SetProperty(WorkflowProperties.OrderStatus, "paid");

      // Log payment details
      ctx.LogEvent("ProcessPayment", LogEventTypes.Completed, "Payment processed successfully",
        new Dictionary<string, PropertyValue>
        {
          ["transactionId"] = transactionId,
          ["amount"] = amount,
          ["orderId"] = orderId
        });
    }, "Payment processing failed"));

  private static readonly StepBuilder CheckInventory = SimpleStepBuilder.New(
    "CheckInventory",
    [],
    [],
    null,
    Functions.Custom(async (step, ctx, ct) =>
    {
      List<string> items = ctx.GetProperty(WorkflowProperties.OrderItems, []);

      await Task.Delay(75, ct);

      int availableQty = items.Count * 10; // Mock inventory
      ctx.SetProperty(WorkflowProperties.AvailableQuantity, availableQty);

      Dictionary<string, PropertyValue> inventoryProps = new()
      {
        ["requestedItems"] = PropertyValue.Simple(items.Count),
        ["availableQuantity"] = PropertyValue.Simple(availableQty),
        ["itemList"] = PropertyValue.SmallObject(items)
      };

      {
#pragma warning disable CA2201
        if (Random.Shared.Next(0, 10) < 9)
        {
          throw new Exception("Something unexpected happened");
        }
#pragma warning restore CA2201
      }

      if (availableQty >= items.Count)
      {
        ctx.SetProperty(WorkflowProperties.InventoryReserved, true);
        ctx.SetProperty(WorkflowProperties.ReservedItems, items);
        ctx.SetProperty(WorkflowProperties.OrderStatus, "inventory_reserved");

        // Log successful inventory reservation
        ctx.LogEvent("CheckInventory", LogEventTypes.Completed, "Inventory reserved", inventoryProps);

        return WorkflowResult.Success(ctx);
      }

      // Log inventory shortage
      ctx.LogEvent("CheckInventory", LogEventTypes.Failed, "Insufficient inventory", inventoryProps);

      return WorkflowResult.Failure(ctx, "Insufficient inventory");
    }));

  private static readonly WorkflowStepBase ShipOrder = SimpleStepBuilder.New(
    "ShipOrder",
    [],
    [],
    null,
    Functions.Try(async ctx =>
      {
        await Task.Delay(50);
        string trackingNumber = $"TRK{Guid.NewGuid():N}";
        ctx.SetProperty(WorkflowProperties.TrackingNumber, trackingNumber);
        ctx.SetProperty(WorkflowProperties.ShippedAt, DateTime.UtcNow);
        ctx.SetProperty(WorkflowProperties.ShippingCarrier, "FastShip");
        ctx.SetProperty(WorkflowProperties.OrderStatus, "shipped");

        // Log shipping details
        ctx.LogEvent("ShipOrder", LogEventTypes.Completed, "Order shipped",
              new Dictionary<string, PropertyValue>
              {
                ["trackingNumber"] = PropertyValue.Simple(trackingNumber),
                ["carrier"] = PropertyValue.Simple("FastShip"),
                ["orderId"] = PropertyValue.Simple(ctx.GetProperty(WorkflowProperties.OrderId, "-1"))
              });
      }, "Shipping failed"));

  private static readonly WorkflowStepBase FailedShipOrder = SimpleStepBuilder.New(
    "ShipOrderFailed",
    [],
    [],
    null,
    (step, ctx, ct) => Task.FromResult(WorkflowResult.Failure(ctx, "not possible to order")));

  private static readonly WorkflowStepBase ConditionalShipping = ConditionalStepBuilder.New(
    "ConditionalShipping",
    [],
    [],
    null)
    .WithCondition(ctx => ctx.GetProperty(WorkflowProperties.InventoryReserved))
    .WithTrueStep(ShipOrder)
    .WithFalseStep(FailedShipOrder);

  private static Workflow CreateOrderWorkflow()
  {
    return WorkflowBuilder.Create("TypeSafeOrderProcessing")
      // Clean, readable workflow definition with structured logging
      .AddStep(ValidateOrderData)
      .AddParallelStep("Parallel", [], [], null, x => x.AddBranch(ProcessPayment).AddBranch(CheckInventory))
      .AddStep(ConditionalShipping)
      .AddConditionalStep(
          "Conditional",
          [],
          [],
          null,
          x => x.WithCondition(ctx => ctx.GetProperty(WorkflowProperties.InventoryReserved))
            .WithTrueStep(ShipOrder)
            .WithFalseStep(FailedShipOrder))
      .AddTransformStep(
          WorkflowProperties.ReservedItems,
          WorkflowProperties.ReservedItemCount,
          x => x.Count,
          true)
      .OnError(
          ctx => string.IsNullOrEmpty(ctx.GetProperty(WorkflowProperties.OrderId)),
          FailedShipOrder)
      .Build();
  }

  // Usage examples:
  public static Workflow CreateWorkflow()
  {
    return WorkflowBuilder.Create("ComplexWorkflow")
        // Example 1: Parallel with nested conditional
        .AddProperties(x => x.SetProperty(WorkflowProperties.PaymentSuccessful, true))
        .AddParallelStep(
          "Parallel 1",
          [WorkflowProperties.PaymentSuccessful],
          [],
          TimeSpan.FromSeconds(10),
          x =>
            x.AddBranch(
              x => x.SimpleStep("Branch1", [], [], null, Functions.Success()))
            .AddBranch(
              x => x.ConditionalStep("Branch2", [], [], null, cs =>
              cs.WithCondition(ctx => ctx.GetProperty(WorkflowProperties.PaymentSuccessful))
                .WithTrueStep(
                  ts => ts.ParallelStep(
                    "NestedParallel1",
                    [],
                    [],
                    null,
                    pss => pss
                      .AddBranch(x => x.SimpleStep("NestedParallel1", [], [], null, Functions.Success()))
                      .AddBranch(x => x.SimpleStep("NestedParallel2", [], [], null, Functions.Success()))))
              .WithFalseStep(
                x => x.SimpleStep("FalseBranch", [], [], null, Functions.Success())))))

        // Example 2: Conditional with nested parallel in both branches
        .AddConditionalStep(
            "Conditional 2",
            [],
            [],
            null,
            x =>
              x.WithCondition(ctx => ctx.GetProperty(WorkflowProperties.PaymentSuccessful))
                .WithTrueStep(x => x.ParallelStep("Parallel", [], [], null, c => c
                  .AddBranch(x => x.SimpleStep("TrueParallel1", [], [], null, Functions.Success()))
                  .AddBranch(x => x.SimpleStep("TrueParallel2", [], [], null, Functions.Success()))))
                .WithFalseStep(x => x.ParallelStep("FalseBranch", [], [], null, c => c
                  .AddBranch(x => x.SimpleStep("FalseParallel1", [], [], null, Functions.Success()))
                  .AddBranch(x => x.SimpleStep("FalseParallel2", [], [], null, Functions.Success())))))
        .Build();
  }

  public static async Task<(Workflow, WorkflowResult)> RunComplexWorkflow()
  {
    WorkflowEngine engine = new("default-engine");
    Workflow workflow = CreateWorkflow();
    WorkflowResult result = await engine.RunWorkflowAsync(workflow);
    return (workflow, result);
  }

  public static async Task<(Workflow, WorkflowResult)> RunExample()
  {
    WorkflowEngine engine = new("default-engine");
    Workflow workflow = CreateOrderWorkflow();
    WorkflowContext context = new(engine.Name, "OrderWorkflow");

    // Type-safe property setting
    context.SetProperty(WorkflowProperties.CustomerId, "customer 123");
    context.SetProperty(WorkflowProperties.OrderAmount, 99.99m);
    context.SetProperty(WorkflowProperties.OrderItems, ["Product A", "Product B"]);

    WorkflowResult result = await engine.RunWorkflowAsync(workflow, context);

    if (result.IsSuccess)
    {
      // Type-safe property access
      string? orderId = result.Context.GetProperty(WorkflowProperties.OrderId);
      string? status = result.Context.GetProperty(WorkflowProperties.OrderStatus);
      string? trackingNumber = result.Context.GetProperty(WorkflowProperties.TrackingNumber);

      Console.WriteLine($"Order {orderId} completed with status: {status}");
      if (!string.IsNullOrEmpty(trackingNumber))
      {
        Console.WriteLine($"Tracking number: {trackingNumber}");
      }
    }
    else
    {
      Console.WriteLine($"Workflow failed: {result.ErrorMessage}");
    }

    return (workflow, result);
  }

  // Extension method to add custom logging to any step
  private static void LogEvent(
      this WorkflowContext context,
      string stepName,
      string eventType,
      string message,
      IDictionary<string, PropertyValue>? properties = null)
  {
    LogEntry logEntry = new()
    {
      StepName = stepName,
      EventType = eventType,
      Message = message,
      Properties = new Properties(properties),
      WorkflowName = context.WorkflowName,
      WorkflowEngineName = context.WorkflowEngineName,
      StepIndex = context.CurrentStepIndex
    };

    context.ExecutionLog.Add(logEntry);
  }
}
