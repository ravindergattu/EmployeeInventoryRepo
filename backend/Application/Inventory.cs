using System.Text.RegularExpressions;
using Inventory.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;
namespace Inventory.Application;
public interface IInventoryDb { DbSet<Employee> Employees {get;} DbSet<Asset> Assets {get;} DbSet<Allocation> Allocations {get;} Task<int> SaveChangesAsync(CancellationToken ct); }
public record EmployeesQuery : IRequest<List<Employee>>;
public record AssetsQuery : IRequest<List<Asset>>;
public record HistoryQuery : IRequest<List<Allocation>>;
public record SaveEmployee(int Id,string Name,string Email,string Department,bool Active=true,string? AddressLine1=null,string? Phone=null): IRequest<int>;
public record SaveAsset(int Id,string Tag,string Name,string Category): IRequest<int>;
public record AssignAsset(int AssetId,int EmployeeId): IRequest<Unit>;
public record ReturnAsset(int AssetId): IRequest<Unit>;
public class QueryHandlers(IInventoryDb db): IRequestHandler<EmployeesQuery,List<Employee>>, IRequestHandler<AssetsQuery,List<Asset>>, IRequestHandler<HistoryQuery,List<Allocation>> {
 public Task<List<Employee>> Handle(EmployeesQuery q,CancellationToken ct)=>db.Employees.AsNoTracking().OrderBy(x=>x.Name).ToListAsync(ct);
 public Task<List<Asset>> Handle(AssetsQuery q,CancellationToken ct)=>db.Assets.AsNoTracking().OrderBy(x=>x.Tag).ToListAsync(ct);
 public Task<List<Allocation>> Handle(HistoryQuery q,CancellationToken ct)=>db.Allocations.AsNoTracking().OrderByDescending(x=>x.AssignedAt).ToListAsync(ct);
}
public class CommandHandlers(IInventoryDb db): IRequestHandler<SaveEmployee,int>, IRequestHandler<SaveAsset,int>, IRequestHandler<AssignAsset,Unit>, IRequestHandler<ReturnAsset,Unit> {
 private static readonly Regex PhoneFormat = new(@"\A(?<code>\+[1-9][0-9]{0,2}) ?(?<number>[0-9]{10})\z",
     RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

 public async Task<int> Handle(SaveEmployee q,CancellationToken ct){
 if(string.IsNullOrWhiteSpace(q.Name)||string.IsNullOrWhiteSpace(q.Email)||string.IsNullOrWhiteSpace(q.Department)) throw new ArgumentException("All employee fields required");
 if(q.AddressLine1 is { Length: > 500 }) throw new ArgumentException("Address Line1 cannot exceed 500 characters.");
 string? phone = null;
 if (!string.IsNullOrWhiteSpace(q.Phone))
 {
     var match = PhoneFormat.Match(q.Phone.Trim());
     if (!match.Success)
         throw new ArgumentException("Phone must include a country calling code (+) and exactly 10 national digits.");
     phone = $"{match.Groups["code"].Value} {match.Groups["number"].Value}";
 }
 var e=q.Id==0?new Employee():await db.Employees.FindAsync([q.Id],ct)??throw new KeyNotFoundException();
 if(!q.Active && await db.Assets.AnyAsync(a=>a.EmployeeId==q.Id,ct)) throw new InvalidOperationException("Return assigned assets first");
 e.Name=q.Name.Trim();e.Email=q.Email.Trim();e.Department=q.Department.Trim();e.Active=q.Active;if(q.AddressLine1 is not null)e.AddressLine1=q.AddressLine1;
 if (q.Phone is not null)
     e.Phone = phone;
 if(q.Id==0)db.Employees.Add(e);await db.SaveChangesAsync(ct);return e.Id;}
 public async Task<int> Handle(SaveAsset q,CancellationToken ct){
 if(string.IsNullOrWhiteSpace(q.Tag)||string.IsNullOrWhiteSpace(q.Name)||string.IsNullOrWhiteSpace(q.Category))throw new ArgumentException("All asset fields required");
 var a=q.Id==0?new Asset():await db.Assets.FindAsync([q.Id],ct)??throw new KeyNotFoundException();a.Tag=q.Tag.Trim();a.Name=q.Name.Trim();a.Category=q.Category.Trim();if(q.Id==0)db.Assets.Add(a);await db.SaveChangesAsync(ct);return a.Id;}
 public async Task<Unit> Handle(AssignAsset q,CancellationToken ct){var a=await db.Assets.FindAsync([q.AssetId],ct)??throw new KeyNotFoundException();if(a.Status!="Available")throw new InvalidOperationException("Asset unavailable");if(!await db.Employees.AnyAsync(e=>e.Id==q.EmployeeId&&e.Active,ct))throw new InvalidOperationException("Active employee required");a.EmployeeId=q.EmployeeId;a.Status="Allocated";db.Allocations.Add(new Allocation{AssetId=a.Id,EmployeeId=q.EmployeeId,AssignedAt=DateTime.UtcNow});await db.SaveChangesAsync(ct);return Unit.Value;}
 public async Task<Unit> Handle(ReturnAsset q,CancellationToken ct){var a=await db.Assets.FindAsync([q.AssetId],ct)??throw new KeyNotFoundException();if(a.Status!="Allocated")throw new InvalidOperationException("Asset not allocated");var h=await db.Allocations.SingleAsync(x=>x.AssetId==a.Id&&x.ReturnedAt==null,ct);h.ReturnedAt=DateTime.UtcNow;a.EmployeeId=null;a.Status="Available";await db.SaveChangesAsync(ct);return Unit.Value;}
}
