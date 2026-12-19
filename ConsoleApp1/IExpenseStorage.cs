using System.Collections.Generic;

namespace ConsoleApp1;

/// <summary>Defines persistence operations for expense records.</summary>
public interface IExpenseStorage
{
    /// <summary>Loads all persisted expenses.</summary>
    List<Expense> Load();

    /// <summary>Persists the supplied expense collection.</summary>
    void Save(IReadOnlyCollection<Expense> expenses);
}
