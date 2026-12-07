namespace WpfFactory.Sample.Customers.Application;

// A null term matches all customers; otherwise match substrings in name or tax ID,
// ignoring case but not accents.
public sealed record CustomerSearchCriteria(string? Term);
