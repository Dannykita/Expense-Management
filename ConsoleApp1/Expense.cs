using System;

namespace ConsoleApp1;

/// <summary>Represents one validated expense record.</summary>
public sealed class Expense
{
    /// <summary>Creates an expense after validating its fields.</summary>
    [System.Text.Json.Serialization.JsonConstructor]
    public Expense(int id, string title, decimal amount, string category, DateTime date)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "Expense ID must be positive.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be empty.", nameof(title));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new ArgumentException("Category cannot be empty.", nameof(category));
        }

        Id = id;
        Title = title.Trim();
        Amount = amount;
        Category = category.Trim();
        Date = date.Date;
    }

    /// <summary>Gets the unique expense identifier.</summary>
    public int Id { get; }

    /// <summary>Gets the expense title.</summary>
    public string Title { get; }

    /// <summary>Gets the expense amount.</summary>
    public decimal Amount { get; }

    /// <summary>Gets the expense category.</summary>
    public string Category { get; }

    /// <summary>Gets the expense date.</summary>
    public DateTime Date { get; }
}
