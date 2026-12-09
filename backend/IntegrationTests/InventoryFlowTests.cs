using Inventory.Application;
using Inventory.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Inventory.IntegrationTests;

public sealed class InventoryFlowTests
{
    [Test]
    public async Task AssignmentAndReturnPersistAnAllocation()
    {
        var options = new DbContextOptionsBuilder<InventoryDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var database = new InventoryDb(options);
        var commands = new CommandHandlers(database);
        var queries = new QueryHandlers(database);
        var employee = await commands.Handle(new SaveEmployee(0, "Pilot Employee", "pilot@example.test", "QA"), default);
        var asset = await commands.Handle(new SaveAsset(0, "PILOT-01", "Pilot laptop", "Laptop"), default);
        await commands.Handle(new AssignAsset(asset, employee), default);
        Assert.That((await queries.Handle(new AssetsQuery(), default)).Single().Status, Is.EqualTo("Allocated"));

        await commands.Handle(new ReturnAsset(asset), default);

        var history = (await queries.Handle(new HistoryQuery(), default)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(history.EmployeeId, Is.EqualTo(employee));
            Assert.That(history.ReturnedAt, Is.Not.Null);
        });
        Assert.That((await queries.Handle(new AssetsQuery(), default)).Single().Status, Is.EqualTo("Available"));
    }
}
