using System.Globalization;
using WpfFactory.Sample.Domain.Customers;
using Xunit;

namespace WpfFactory.Sample.Domain.Tests.Customers;

public class CustomerTests
{
    [Fact]
    public void Create_WithValidValues_CreatesCustomer()
    {
        var customer = Customer.Create("Jane Smith", "AB123", "jane@example.com", "+34 123 456");

        Assert.NotEqual(Guid.Empty, customer.Id);
        Assert.Equal(1, customer.Version);
        Assert.Equal("Jane Smith", customer.Name);
        Assert.Equal("AB123", customer.TaxId);
        Assert.Equal("jane@example.com", customer.Email);
        Assert.Equal("+34 123 456", customer.Phone);
    }

    [Fact]
    public void Create_GeneratesDistinctIds()
    {
        var first = Customer.Create("Jane");
        var second = Customer.Create("John");

        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Rehydrate_WithExistingId_PreservesId()
    {
        var id = Guid.NewGuid();

        var customer = Customer.Rehydrate(id, 7, "Jane");

        Assert.Equal(id, customer.Id);
        Assert.Equal(7, customer.Version);
    }

    [Fact]
    public void Rehydrate_WithEmptyId_Throws()
    {
        var exception = Assert.Throws<ArgumentException>(() => Customer.Rehydrate(Guid.Empty, 1, "Jane"));

        Assert.Equal("id", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(long.MinValue)]
    public void Rehydrate_WithInvalidVersion_Throws(long version)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => Customer.Rehydrate(Guid.NewGuid(), version, "Jane"));

        Assert.Equal("version", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\r\n ")]
    public void Create_WithMissingName_Throws(string? name)
    {
        var exception = Assert.Throws<ArgumentException>(() => Customer.Create(name));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void Create_TrimsNameWithoutChangingInternalSpaces()
    {
        var customer = Customer.Create("  Jane  Smith  ");

        Assert.Equal("Jane  Smith", customer.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void Create_WithMissingOptionalValues_StoresNull(string? value)
    {
        var customer = Customer.Create("Jane", value, value, value);

        Assert.Null(customer.TaxId);
        Assert.Null(customer.Email);
        Assert.Null(customer.Phone);
    }

    [Fact]
    public void Create_NormalizesTaxIdUsingInvariantCulture()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            var customer = Customer.Create("Jane", "  id-123  ");

            Assert.Equal("ID-123", customer.TaxId);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Theory]
    [InlineData("jane@example.com")]
    [InlineData("  jane+work@example.com  ")]
    public void Create_WithValidEmail_StoresTrimmedEmail(string email)
    {
        var customer = Customer.Create("Jane", email: email);

        Assert.Equal(email.Trim(), customer.Email);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("@example.com")]
    [InlineData("jane@")]
    [InlineData("jane@@example.com")]
    [InlineData("jane smith@example.com")]
    public void Create_WithInvalidEmail_Throws(string email)
    {
        var exception = Assert.Throws<ArgumentException>(() => Customer.Create("Jane", email: email));

        Assert.Equal("email", exception.ParamName);
    }

    [Fact]
    public void Create_TrimsPhoneWithoutAdvancedValidation()
    {
        var customer = Customer.Create("Jane", phone: "  ext. 12  ");

        Assert.Equal("ext. 12", customer.Phone);
    }

    [Fact]
    public void Update_WithValidValues_ChangesDetailsAndPreservesId()
    {
        var customer = Customer.Rehydrate(Guid.NewGuid(), 7, "Jane", "OLD", "old@example.com", "123");
        var id = customer.Id;

        customer.Update("  John Smith  ", "  new-id  ", "  john@example.com  ", "  ext. 42  ");

        Assert.Equal(id, customer.Id);
        Assert.Equal(7, customer.Version);
        Assert.Equal("John Smith", customer.Name);
        Assert.Equal("NEW-ID", customer.TaxId);
        Assert.Equal("john@example.com", customer.Email);
        Assert.Equal("ext. 42", customer.Phone);
    }

    [Fact]
    public void Update_CanClearOptionalValues()
    {
        var customer = Customer.Rehydrate(Guid.NewGuid(), 7, "Jane", "OLD", "old@example.com", "123");

        customer.Update("Jane", " ", null, "");

        Assert.Null(customer.TaxId);
        Assert.Null(customer.Email);
        Assert.Null(customer.Phone);
    }

    [Theory]
    [InlineData(" ", "valid@example.com")]
    [InlineData("John", "invalid")]
    public void Update_WithInvalidValues_DoesNotChangeCustomer(string name, string email)
    {
        var customer = Customer.Rehydrate(Guid.NewGuid(), 7, "Jane", "OLD", "old@example.com", "123");
        var id = customer.Id;

        Assert.Throws<ArgumentException>(() => customer.Update(name, "new", email, "456"));

        Assert.Equal(id, customer.Id);
        Assert.Equal(7, customer.Version);
        Assert.Equal("Jane", customer.Name);
        Assert.Equal("OLD", customer.TaxId);
        Assert.Equal("old@example.com", customer.Email);
        Assert.Equal("123", customer.Phone);
    }
}
