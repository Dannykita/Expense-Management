using System;
using System.Collections.Generic;
using System.Linq;

namespace ConsoleApp1;

/// <summary>Provides expense CRUD, filtering, summaries, and persistence coordination.</summary>
public sealed class ExpenseManager
{
    private readonly IExpenseStorage _storage;
    private readonly List<Expense> _expenses;
    private int _nextId;

    /// <summary>Loads saved expenses from the configured storage provider.</summary>
    public ExpenseManager(IExpenseStorage storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _expenses = _storage.Load();
        _nextId = _expenses.Count == 0 ? 1 : checked(_expenses.Max(expense => expense.Id) + 1);
    }

    /// <summary>Returns a snapshot of all expenses in date and ID order.</summary>
    public IReadOnlyList<Expense> GetAll() => _expenses.OrderBy(expense => expense.Date).ThenBy(expense => expense.Id).ToList();

    /// <summary>Adds an expense and saves the updated collection.</summary>
    public Expense Add(string title, decimal amount, string category, DateTime date)
    {
        int nextId = checked(_nextId + 1);
        var expense = new Expense(_nextId, title, amount, category, date);
        _expenses.Add(expense);
        try
        {
            _storage.Save(_expenses);
            _nextId = nextId;
            return expense;
        }
        catch
        {
            _expenses.Remove(expense);
            throw;
        }
    }

    /// <summary>Finds expenses whose category matches without regard to letter case.</summary>
    public IReadOnlyList<Expense> FilterByCategory(string category)
    {
        return _expenses
            .Where(expense => string.Equals(expense.Category, category.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(expense => expense.Date)
            .ThenBy(expense => expense.Id)
            .ToList();
    }

    /// <summary>Finds expenses occurring on the specified calendar date.</summary>
    public IReadOnlyList<Expense> FilterByDate(DateTime date)
    {
        return _expenses.Where(expense => expense.Date.Date == date.Date).OrderBy(expense => expense.Id).ToList();
    }

    /// <summary>Replaces an expense's details while preserving its ID.</summary>
    public bool Update(int id, string title, decimal amount, string category, DateTime date)
    {
        int index = _expenses.FindIndex(expense => expense.Id == id);
        if (index < 0)
        {
            return false;
        }

        Expense previous = _expenses[index];
        _expenses[index] = new Expense(id, title, amount, category, date);
        try
        {
            _storage.Save(_expenses);
            return true;
        }
        catch
        {
            _expenses[index] = previous;
            throw;
        }
    }

    /// <summary>Removes the expense with the given ID and saves the updated collection.</summary>
    public bool Delete(int id)
    {
        int index = _expenses.FindIndex(expense => expense.Id == id);
        if (index < 0)
        {
            return false;
        }

        Expense removed = _expenses[index];
        _expenses.RemoveAt(index);
        try
        {
            _storage.Save(_expenses);
            return true;
        }
        catch
        {
            _expenses.Insert(index, removed);
            throw;
        }
    }

    /// <summary>Calculates the sum of all expense amounts.</summary>
    public decimal GetTotal() => _expenses.Sum(expense => expense.Amount);

    /// <summary>Calculates expense totals grouped by category.</summary>
    public IReadOnlyDictionary<string, decimal> GetCategoryTotals()
    {
        return _expenses
            .GroupBy(expense => expense.Category, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Sum(expense => expense.Amount), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Replaces current data with a small demonstration set and persists it.</summary>
    public void LoadSampleData()
    {
        List<Expense> original = new(_expenses);
        int originalNextId = _nextId;
        _expenses.Clear();
        _expenses.AddRange(new[]
        {
            new Expense(1, "Weekly groceries", 86.45m, "Food", DateTime.Today.AddDays(-3)),
            new Expense(2, "Bus pass", 32.00m, "Transport", DateTime.Today.AddDays(-2)),
            new Expense(3, "Lunch with team", 24.75m, "Food", DateTime.Today.AddDays(-1)),
            new Expense(4, "Notebook", 12.99m, "Shopping", DateTime.Today)
        });
        _nextId = 5;

        try
        {
            _storage.Save(_expenses);
        }
        catch
        {
            _expenses.Clear();
            _expenses.AddRange(original);
            _nextId = originalNextId;
            throw;
        }
    }
}
