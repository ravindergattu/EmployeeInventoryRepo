namespace Inventory.Domain;
public class Employee { public int Id {get;set;} public string Name {get;set;}=""; public string Email {get;set;}=""; public string Department {get;set;}=""; public bool Active {get;set;}=true; public string? AddressLine1 { get; set; } public string? Phone { get; set; } }
public class Asset { public int Id {get;set;} public string Tag {get;set;}=""; public string Name {get;set;}=""; public string Category {get;set;}=""; public string Status {get;set;}="Available"; public int? EmployeeId {get;set;} public Employee? Employee {get;set;} public byte[] Version {get;set;}=[]; }
public class Allocation { public int Id {get;set;} public int AssetId {get;set;} public int EmployeeId {get;set;} public DateTime AssignedAt {get;set;} public DateTime? ReturnedAt {get;set;} }
