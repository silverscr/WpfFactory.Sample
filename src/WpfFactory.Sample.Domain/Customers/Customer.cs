namespace WpfFactory.Sample.Domain.Customers;

public sealed class Customer
{
    private Customer(Guid id, long version, string? name, string? taxId, string? email, string? phone)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Customer ID cannot be empty.", nameof(id));
        }

        if (version < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(version), "Customer version must be at least 1.");
        }

        Id = id;
        Version = version;
        Update(name, taxId, email, phone);
    }

    public Guid Id { get; }
    public long Version { get; }
    public string Name { get; private set; } = string.Empty;
    public string? TaxId { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }

    public static Customer Create(string? name, string? taxId = null, string? email = null, string? phone = null)
    {
        return new Customer(Guid.NewGuid(), 1, name, taxId, email, phone);
    }

    public static Customer Rehydrate(Guid id, long version, string? name, string? taxId = null, string? email = null, string? phone = null)
    {
        return new Customer(id, version, name, taxId, email, phone);
    }

    public void Update(string? name, string? taxId, string? email, string? phone)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Customer name is required.", nameof(name));
        }

        var normalizedName = name.Trim();
        var normalizedTaxId = NormalizeOptional(taxId)?.ToUpperInvariant();
        var normalizedEmail = NormalizeOptional(email);
        var normalizedPhone = NormalizeOptional(phone);

        if (normalizedEmail is not null)
        {
            var atIndex = normalizedEmail.IndexOf('@');
            if (atIndex <= 0 || atIndex == normalizedEmail.Length - 1 ||
                atIndex != normalizedEmail.LastIndexOf('@') || normalizedEmail.Any(char.IsWhiteSpace))
            {
                throw new ArgumentException("Customer email is invalid.", nameof(email));
            }
        }

        Name = normalizedName;
        TaxId = normalizedTaxId;
        Email = normalizedEmail;
        Phone = normalizedPhone;
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
