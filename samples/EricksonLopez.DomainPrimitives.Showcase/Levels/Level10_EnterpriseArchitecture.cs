// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Financial;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 10 - Enterprise Reference Architecture: Clean Architecture multi-layer composition.
/// </summary>
public sealed class Level10_EnterpriseArchitecture : ILevel
{
    public int LevelNumber => 10;
    public string Title => "Enterprise Reference Architecture (Clean Architecture)";

    public Task RunAsync() => RunCoreAsync();

    public static async Task RunCoreAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 10: ENTERPRISE REFERENCE ARCHITECTURE (DOMAIN -> APPLICATION -> INFRA)");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        var repository = new InMemorySubscriptionRepository();
        var useCase = new CreateSubscriptionHandler(repository);

        var outcome = await useCase.HandleAsync(
            rawCustomerId: CustomerId.Create().Value,
            rawEmail: "  CFO@GlobalCorp.COM ",
            principal: 1_200.00m,
            startDate: new DateOnly(2026, 1, 1),
            months: 4);

        Console.WriteLine($"   Enterprise UseCase Result: Success={outcome.IsSuccess}, SubscriptionId={outcome.SubscriptionId}, Slices={outcome.Slices.Count}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 10 Enterprise Architecture completed successfully.");
        Console.ResetColor();
    }

    // Domain Layer
    private sealed class SubscriptionAggregate
    {
        public OrderId Id { get; }
        public CustomerId CustomerId { get; }
        public CustomerEmail BillingEmail { get; private set; }
        public OrderAmount Principal { get; }
        public OrderStatus Status { get; private set; }

        public SubscriptionAggregate(OrderId id, CustomerId customerId, CustomerEmail billingEmail, OrderAmount principal)
        {
            Id = id;
            CustomerId = customerId;
            BillingEmail = billingEmail;
            Principal = principal;
            Status = OrderStatus.Confirmed;
        }

        public void UpdateBillingEmail(CustomerEmail newEmail) => BillingEmail = newEmail;
        public void MarkShipped() => Status = OrderStatus.Shipped;
    }

    // Application Port
    private interface ISubscriptionRepository
    {
        Task SaveAsync(SubscriptionAggregate aggregate);
    }

    // Infrastructure Adapter
    private sealed class InMemorySubscriptionRepository : ISubscriptionRepository
    {
        private readonly List<SubscriptionAggregate> _store = [];
        public Task SaveAsync(SubscriptionAggregate aggregate)
        {
            _store.Add(aggregate);
            return Task.CompletedTask;
        }
    }

    // Application Handler
    private sealed class CreateSubscriptionHandler
    {
        private readonly ISubscriptionRepository _repository;
        public CreateSubscriptionHandler(ISubscriptionRepository repository) => _repository = repository;

        public async Task<(bool IsSuccess, OrderId SubscriptionId, IReadOnlyList<AmortizationSlice> Slices, PrimitiveError Error)> HandleAsync(
            Guid rawCustomerId,
            string rawEmail,
            decimal principal,
            DateOnly startDate,
            int months)
        {
            if (!CustomerId.TryCreate(rawCustomerId, out var customerId, out var idErr))
                return (false, OrderId.Empty, Array.Empty<AmortizationSlice>(), idErr);

            if (!CustomerEmail.TryCreate(rawEmail, out var email, out var emailErr))
                return (false, OrderId.Empty, Array.Empty<AmortizationSlice>(), emailErr);

            if (!OrderAmount.TryCreate(principal, out var amount, out var amtErr))
                return (false, OrderId.Empty, Array.Empty<AmortizationSlice>(), amtErr);

            if (!AmortizationScheduleCalculator.TryCalculateLinear(amount.Value, months, startDate, out var slices, out var calcErr))
                return (false, OrderId.Empty, Array.Empty<AmortizationSlice>(), calcErr);

            var aggregate = new SubscriptionAggregate(OrderId.Create(), customerId, email, amount);
            await _repository.SaveAsync(aggregate);
            return (true, aggregate.Id, slices, PrimitiveError.None);
        }
    }
}
