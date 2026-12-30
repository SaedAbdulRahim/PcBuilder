using PcBuilder.Business.Services;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;
using PcBuilder.Tests.Fakes;

namespace PcBuilder.Tests;

public class TicketServiceTests
{
    [Fact]
    public async Task UpdateTicketStatusAsync_ValidStepByStepTransitions_UpdatesStatusAndAppendsAuditLogs()
    {
        var uow = new FakeUnitOfWork();
        var ticket = new RepairTicket(deviceId: 1, faultDescription: "Cihaz açılmıyor.", estimatedCost: 1500m);
        await uow.RepairTickets.AddAsync(ticket);

        var service = new TicketService(uow);

        var step1 = await service.UpdateTicketStatusAsync(ticket.Id, TicketStatus.Diagnosing, "Arıza tespitine başlandı.");
        var step2 = await service.UpdateTicketStatusAsync(ticket.Id, TicketStatus.Repairing, "Anakart güç hattı onarılıyor.");
        var step3 = await service.UpdateTicketStatusAsync(ticket.Id, TicketStatus.Ready, "Onarım ve testler tamamlandı.", finalCost: 1750m);
        var step4 = await service.UpdateTicketStatusAsync(ticket.Id, TicketStatus.Delivered, "Müşteriye teslim edildi.");

        Assert.True(step1.IsSuccess);
        Assert.True(step2.IsSuccess);
        Assert.True(step3.IsSuccess);
        Assert.True(step4.IsSuccess);
        Assert.Equal(TicketStatus.Delivered, ticket.Status);
        Assert.Equal(1750m, ticket.FinalCost);
        Assert.NotNull(ticket.CompletedAt);

        var logs = await uow.TicketStatusLogs.GetAllAsync();
        Assert.Equal(4, logs.Count);
        Assert.Contains(logs, l => l.OldStatus == TicketStatus.Received && l.NewStatus == TicketStatus.Diagnosing);
        Assert.Contains(logs, l => l.OldStatus == TicketStatus.Ready && l.NewStatus == TicketStatus.Delivered);
    }

    [Fact]
    public async Task UpdateTicketStatusAsync_InvalidJumpFromReceivedToDelivered_FailsWithoutLogging()
    {
        var uow = new FakeUnitOfWork();
        var ticket = new RepairTicket(deviceId: 1, faultDescription: "Mavi ekran sorunu.", estimatedCost: 900m);
        await uow.RepairTickets.AddAsync(ticket);

        var service = new TicketService(uow);

        var result = await service.UpdateTicketStatusAsync(ticket.Id, TicketStatus.Delivered, "Atlama denemesi");

        Assert.False(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
        Assert.Equal(TicketStatus.Received, ticket.Status);
        Assert.Empty(await uow.TicketStatusLogs.GetAllAsync());
    }

    [Theory]
    [InlineData(TicketStatus.Delivered, TicketStatus.Repairing)]
    [InlineData(TicketStatus.Cancelled, TicketStatus.Diagnosing)]
    public async Task UpdateTicketStatusAsync_ReopeningTerminalTicket_IsRejected(
        TicketStatus terminalStatus,
        TicketStatus attemptedNextStatus)
    {
        var uow = new FakeUnitOfWork();
        var ticket = new RepairTicket(deviceId: 1, faultDescription: "Kapanmış kayıt.", estimatedCost: 500m)
        {
            Status = terminalStatus
        };
        await uow.RepairTickets.AddAsync(ticket);

        var service = new TicketService(uow);

        var result = await service.UpdateTicketStatusAsync(ticket.Id, attemptedNextStatus);

        Assert.False(result.IsSuccess);
        Assert.Equal(terminalStatus, ticket.Status);
    }

    [Fact]
    public async Task AddPartToTicketAsync_WithSufficientStock_DeductsStockAtomically()
    {
        var uow = new FakeUnitOfWork();
        var ticket = new RepairTicket(deviceId: 1, faultDescription: "SSD arızalı.", estimatedCost: 2500m)
        {
            Status = TicketStatus.Repairing
        };
        var ssd = new Storage("NV3 1TB", "Kingston", 2450m, initialStock: 5, capacityGb: 1000, storageType: "NVMe M.2");

        await uow.RepairTickets.AddAsync(ticket);
        await uow.HardwareParts.AddAsync(ssd);

        var service = new TicketService(uow);

        var result = await service.AddPartToTicketAsync(ticket.Id, ssd.Id, quantity: 2);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(3, ssd.StockQuantity);
        Assert.Equal(4900m, result.Data!.LineTotal);
        Assert.Equal(1, uow.CommittedTransactionsCount);
    }

    [Fact]
    public async Task AddPartToTicketAsync_WithInsufficientStock_RollsBackAndPreservesStock()
    {
        var uow = new FakeUnitOfWork();
        var ticket = new RepairTicket(deviceId: 1, faultDescription: "Ekran kartı değişimi.", estimatedCost: 48500m)
        {
            Status = TicketStatus.Repairing
        };
        var gpu = new Gpu("RTX 4080 Super", "Gigabyte", 48500m, initialStock: 1, vramGb: 16, tdpWatts: 320);

        await uow.RepairTickets.AddAsync(ticket);
        await uow.HardwareParts.AddAsync(gpu);

        var service = new TicketService(uow);

        var result = await service.AddPartToTicketAsync(ticket.Id, gpu.Id, quantity: 2);

        Assert.False(result.IsSuccess);
        Assert.Equal(1, gpu.StockQuantity);
        Assert.Equal(1, uow.RolledBackTransactionsCount);
        Assert.Empty(await uow.TicketParts.GetAllAsync());
    }

    [Fact]
    public async Task RemovePartFromTicketAndCancelTicket_RestoresConsumedHardwareStock()
    {
        var uow = new FakeUnitOfWork();
        var ticket = new RepairTicket(deviceId: 1, faultDescription: "RAM yükseltme.", estimatedCost: 3150m)
        {
            Status = TicketStatus.Repairing
        };
        var ram = new Ram("Fury Beast 32GB", "Kingston", 3150m, initialStock: 4, capacityGb: 32, memoryType: "DDR4", speedMhz: 3600);

        await uow.RepairTickets.AddAsync(ticket);
        await uow.HardwareParts.AddAsync(ram);

        var service = new TicketService(uow);

        // Deduct 2 units (stock: 4 -> 2)
        var added1 = await service.AddPartToTicketAsync(ticket.Id, ram.Id, quantity: 1);
        var added2 = await service.AddPartToTicketAsync(ticket.Id, ram.Id, quantity: 1);
        Assert.Equal(2, ram.StockQuantity);

        // Remove 1 TicketPart directly (stock: 2 -> 3)
        var removeResult = await service.RemovePartFromTicketAsync(added1.Data!.Id);
        Assert.True(removeResult.IsSuccess);
        Assert.Equal(3, ram.StockQuantity);

        // Cancel ticket -> remaining 1 consumed TicketPart is returned to stock (stock: 3 -> 4)
        var cancelResult = await service.UpdateTicketStatusAsync(ticket.Id, TicketStatus.Cancelled, "Müşteri vazgeçti.");
        Assert.True(cancelResult.IsSuccess);
        Assert.Equal(4, ram.StockQuantity);
        Assert.True(added2.Data!.Id > 0);
        Assert.Empty(await uow.TicketParts.GetAllAsync());
    }
}
