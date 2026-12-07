namespace WpfFactory.Sample.Customers.Application;

public sealed record CustomerDto(Guid Id, long Version, string Name, string? TaxId, string? Email, string? Phone);
