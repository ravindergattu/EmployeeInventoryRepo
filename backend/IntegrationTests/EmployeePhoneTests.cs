using Inventory.Application;
using Inventory.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Inventory.IntegrationTests;

public sealed class EmployeePhoneTests
{
    [Test]
    public async Task PhoneCanBeSavedPreservedAndCleared()
    {
        await using var database = CreateDatabase();
        var commands = new CommandHandlers(database);
        var queries = new QueryHandlers(database);
        var ct = TestContext.CurrentContext.CancellationToken;
        var create = new SaveEmployee(0, "Phone fixture", "phone@example.test", "QA", Phone: "+911234567890");
        var id = await commands.Handle(create, ct);
        var withoutPhone = create with { Id = id, Phone = null };

        await commands.Handle(withoutPhone, ct);
        Assert.That((await queries.Handle(new EmployeesQuery(), ct)).Single().Phone, Is.EqualTo("+91 1234567890"));

        await commands.Handle(withoutPhone with { Phone = "" }, ct);
        Assert.That((await queries.Handle(new EmployeesQuery(), ct)).Single().Phone, Is.Null);
    }

    [TestCase("1234567890")]
    [TestCase("+91 123456789")]
    [TestCase("+91 12345678901")]
    [TestCase("+01234567890")]
    public async Task InvalidPhoneCannotModifyAnExistingEmployee(string phone)
    {
        await using var database = CreateDatabase();
        var commands = new CommandHandlers(database);
        var queries = new QueryHandlers(database);
        var ct = TestContext.CurrentContext.CancellationToken;
        var create = new SaveEmployee(0, "Original name", "phone@example.test", "QA", Phone: "+1 1234567890");
        var id = await commands.Handle(create, ct);

        Assert.ThrowsAsync<ArgumentException>(() => commands.Handle(
            create with { Id = id, Name = "Should not be saved", Phone = phone }, ct));
        var employee = (await queries.Handle(new EmployeesQuery(), ct)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(employee.Name, Is.EqualTo("Original name"));
            Assert.That(employee.Phone, Is.EqualTo("+1 1234567890"));
        });
    }

    private static InventoryDb CreateDatabase() => new(new DbContextOptionsBuilder<InventoryDb>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
