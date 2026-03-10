using System;
using System.Linq;
using AppTechCommerce.Orders;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Modularity;
using Volo.Abp.Timing;
using Xunit;

namespace AppTechCommerce.Orders;

public abstract class Order_Tests<TStartupModule> : AppTechCommerceDomainTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly OrderManager _orderManager;
    private readonly IClock _clock;

    protected Order_Tests()
    {
        _orderManager = GetRequiredService<OrderManager>();
        _clock        = GetRequiredService<IClock>();
    }

    private Order CreatePendingOrder()
        => _orderManager.Create(Guid.NewGuid(), [(Guid.NewGuid(), 1, 10m)]);

    // ── Cancel ────────────────────────────────────────────────────────────────

    [Fact]
    public void Cancel_Should_Set_Status_To_Cancelled_When_Pending()
    {
        var order = CreatePendingOrder();

        order.Cancel(_clock.Now);

        order.Status.ShouldBe(OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Set_Status_To_Cancelled_When_Processing()
    {
        var order = CreatePendingOrder();
        order.StartProcessing(_clock.Now);

        order.Cancel(_clock.Now);

        order.Status.ShouldBe(OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_Already_Cancelled()
    {
        var order = CreatePendingOrder();
        order.Cancel(_clock.Now);

        var ex = Should.Throw<BusinessException>(() => order.Cancel(_clock.Now));

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderAlreadyCancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_Completed()
    {
        var order = CreatePendingOrder();
        order.StartProcessing(_clock.Now);
        order.Complete(_clock.Now);

        var ex = Should.Throw<BusinessException>(() => order.Cancel(_clock.Now));

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderCannotBeCancelled);
    }

    // ── StartProcessing ───────────────────────────────────────────────────────

    [Fact]
    public void StartProcessing_Should_Set_Status_To_Processing_When_Pending()
    {
        var order = CreatePendingOrder();

        order.StartProcessing(_clock.Now);

        order.Status.ShouldBe(OrderStatus.Processing);
    }

    [Fact]
    public void StartProcessing_Should_Throw_When_Already_Processing()
    {
        var order = CreatePendingOrder();
        order.StartProcessing(_clock.Now);

        var ex = Should.Throw<BusinessException>(() => order.StartProcessing(_clock.Now));

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderInvalidStatusTransition);
    }

    [Fact]
    public void StartProcessing_Should_Throw_When_Cancelled()
    {
        var order = CreatePendingOrder();
        order.Cancel(_clock.Now);

        var ex = Should.Throw<BusinessException>(() => order.StartProcessing(_clock.Now));

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderInvalidStatusTransition);
    }

    // ── Complete ──────────────────────────────────────────────────────────────

    [Fact]
    public void Complete_Should_Set_Status_To_Completed_When_Processing()
    {
        var order = CreatePendingOrder();
        order.StartProcessing(_clock.Now);

        order.Complete(_clock.Now);

        order.Status.ShouldBe(OrderStatus.Completed);
    }

    [Fact]
    public void Complete_Should_Throw_When_Pending()
    {
        var order = CreatePendingOrder();

        var ex = Should.Throw<BusinessException>(() => order.Complete(_clock.Now));

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderInvalidStatusTransition);
    }

    [Fact]
    public void Complete_Should_Throw_When_Cancelled()
    {
        var order = CreatePendingOrder();
        order.Cancel(_clock.Now);

        var ex = Should.Throw<BusinessException>(() => order.Complete(_clock.Now));

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderInvalidStatusTransition);
    }

    // ── StatusHistory ─────────────────────────────────────────────────────────

    [Fact]
    public void Create_Should_Record_Initial_Pending_Transition()
    {
        var order = CreatePendingOrder();

        order.StatusHistory.Count.ShouldBe(1);
        var entry = order.StatusHistory.Single();
        entry.FromStatus.ShouldBeNull();
        entry.ToStatus.ShouldBe(OrderStatus.Pending);
    }

    [Fact]
    public void StartProcessing_Should_Append_History_Entry()
    {
        var order = CreatePendingOrder();

        order.StartProcessing(_clock.Now);

        order.StatusHistory.Count.ShouldBe(2);
        order.StatusHistory.ShouldContain(h =>
            h.FromStatus == OrderStatus.Pending && h.ToStatus == OrderStatus.Processing);
    }

    [Fact]
    public void Complete_Should_Record_Full_Lifecycle_In_History()
    {
        var order = CreatePendingOrder();
        order.StartProcessing(_clock.Now);

        order.Complete(_clock.Now);

        order.StatusHistory.Count.ShouldBe(3);
        order.StatusHistory.ShouldContain(h => h.FromStatus == null                  && h.ToStatus == OrderStatus.Pending);
        order.StatusHistory.ShouldContain(h => h.FromStatus == OrderStatus.Pending   && h.ToStatus == OrderStatus.Processing);
        order.StatusHistory.ShouldContain(h => h.FromStatus == OrderStatus.Processing && h.ToStatus == OrderStatus.Completed);
    }

    [Fact]
    public void Cancel_From_Pending_Should_Append_History_Entry()
    {
        var order = CreatePendingOrder();

        order.Cancel(_clock.Now);

        order.StatusHistory.Count.ShouldBe(2);
        order.StatusHistory.ShouldContain(h =>
            h.FromStatus == OrderStatus.Pending && h.ToStatus == OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_From_Processing_Should_Record_Processing_As_FromStatus()
    {
        var order = CreatePendingOrder();
        order.StartProcessing(_clock.Now);

        order.Cancel(_clock.Now);

        order.StatusHistory.Count.ShouldBe(3);
        order.StatusHistory.ShouldContain(h =>
            h.FromStatus == OrderStatus.Processing && h.ToStatus == OrderStatus.Cancelled);
    }

    [Fact]
    public void History_Entries_Should_Have_Non_Decreasing_OccurredAt_Timestamps()
    {
        var order = CreatePendingOrder();
        order.StartProcessing(_clock.Now);
        order.Complete(_clock.Now);

        var timestamps = order.StatusHistory.Select(h => h.OccurredAt).ToList();

        for (var i = 1; i < timestamps.Count; i++)
            timestamps[i].ShouldBeGreaterThanOrEqualTo(timestamps[i - 1]);
    }
}
