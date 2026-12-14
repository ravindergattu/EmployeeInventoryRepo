using Inventory.Application;using Inventory.Infrastructure;using MediatR;using Microsoft.EntityFrameworkCore;
var b=WebApplication.CreateBuilder(args);b.Services.AddDbContext<InventoryDb>(o=>o.UseSqlServer(b.Configuration.GetConnectionString("Inventory")));b.Services.AddScoped<IInventoryDb>(s=>s.GetRequiredService<InventoryDb>());b.Services.AddMediatR(c=>c.RegisterServicesFromAssemblyContaining<EmployeesQuery>());b.Services.AddEndpointsApiExplorer();b.Services.AddSwaggerGen();var app=b.Build();
app.Use(async (ctx,next)=>{try{await next();}catch(Exception e) when(e is ArgumentException or InvalidOperationException or KeyNotFoundException or DbUpdateException){ctx.Response.StatusCode=e is KeyNotFoundException?404:e is DbUpdateException or InvalidOperationException?409:400;await ctx.Response.WriteAsJsonAsync(new {message=e is DbUpdateException?"Database conflict or duplicate value":e.Message});}});
if(app.Environment.IsDevelopment()){app.UseSwagger();app.UseSwaggerUI();}
app.UseDefaultFiles();
app.UseStaticFiles();
if (app.Configuration.GetValue<bool>("PilotSmokeFailure"))
{
    app.Use(async (context, next) =>
    {
        if (HttpMethods.IsGet(context.Request.Method) && context.Request.Path == "/api/history")
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }

        await next(context);
    });
}
using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<InventoryDb>().Database;
    await database.EnsureCreatedAsync();
    await using var schemaUpdate = await database.BeginTransactionAsync();
    await database.ExecuteSqlRawAsync("""
        DECLARE @lockResult int;
        EXEC @lockResult = sys.sp_getapplock @Resource = N'EmployeeInventory.SchemaUpdate',
            @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
        IF @lockResult < 0 THROW 51001, 'Could not acquire the EmployeeInventory schema lock.', 1;
        IF COL_LENGTH('dbo.Employees', 'AddressLine1') IS NULL
            ALTER TABLE dbo.Employees ADD AddressLine1 nvarchar(500) NULL;
        IF COL_LENGTH('dbo.Employees', 'Phone') IS NULL
            ALTER TABLE dbo.Employees ADD Phone nvarchar(15) NULL;
        """);
    await schemaUpdate.CommitAsync();
}
app.MapGet("/api/employees",(ISender s,CancellationToken ct)=>s.Send(new EmployeesQuery(),ct));app.MapGet("/api/assets",(ISender s,CancellationToken ct)=>s.Send(new AssetsQuery(),ct));app.MapGet("/api/history",(ISender s,CancellationToken ct)=>s.Send(new HistoryQuery(),ct));app.MapPost("/api/employees",(SaveEmployee c,ISender s,CancellationToken ct)=>s.Send(c,ct));app.MapPost("/api/assets",(SaveAsset c,ISender s,CancellationToken ct)=>s.Send(c,ct));app.MapPost("/api/assign",(AssignAsset c,ISender s,CancellationToken ct)=>s.Send(c,ct));app.MapPost("/api/return",(ReturnAsset c,ISender s,CancellationToken ct)=>s.Send(c,ct));app.Run();
