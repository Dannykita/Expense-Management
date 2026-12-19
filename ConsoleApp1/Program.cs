using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ConsoleApp1;

/// <summary>Runs the interactive expense-management application.</summary>
internal static class Program
{
    private static ExpenseManager? _manager;
    private static readonly CultureInfo IndianCulture = CultureInfo.GetCultureInfo("en-IN");

    /// <summary>Loads saved data and starts the menu loop.</summary>
    private static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        try
        {
            _manager = new ExpenseManager(new FileStorageService());
            Console.WriteLine("Expense data loaded successfully.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or OverflowException)
        {
            Console.WriteLine($"Could not load saved expenses: {exception.Message}");
            Console.WriteLine("The application will exit without changing the saved data. Correct the data file or access permissions and try again.");
            return;
        }

        try
        {
            RunMenu();
        }
        catch (IOException exception)
        {
            Console.WriteLine($"Console input failed: {exception.Message}");
        }
    }

    /// <summary>Displays the menu repeatedly until the user chooses to exit.</summary>
    private static void RunMenu()
    {
        bool running = true;
        while (running)
        {
            DisplayMenu();
            string choice = ReadRequiredText("Choose an option: ");
            Console.WriteLine();

            try
            {
                switch (choice)
                {
                    case "1": AddExpense(); break;
                    case "2": DisplayExpenses(_manager!.GetAll(), "All expenses"); break;
                    case "3": FilterExpensesByCategory(); break;
                    case "4": FilterExpensesByDate(); break;
                    case "5": UpdateExpense(); break;
                    case "6": DeleteExpense(); break;
                    case "7": DisplaySummary(); break;
                    case "8": LoadSampleData(); break;
                    case "9": ExportExpensesAsCsv(); break;
                    case "10": ExportExpensesAsText(); break;
                    case "0": running = false; break;
                    default: Console.WriteLine("Please choose a listed menu number."); break;
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                Console.WriteLine($"The operation could not be completed: {exception.Message}");
            }

            if (running)
            {
                Console.WriteLine("\nPress Enter to return to the menu...");
                ReadConsoleLine();
            }
        }

        Console.WriteLine("Goodbye!");
    }

    /// <summary>Prints the application menu.</summary>
    private static void DisplayMenu()
    {
        if (!Console.IsOutputRedirected)
        {
            Console.Clear();
        }

        Console.WriteLine("====================================");
        Console.WriteLine("       EXPENSE MANAGEMENT SYSTEM");
        Console.WriteLine("====================================");
        Console.WriteLine("1. Add expense");
        Console.WriteLine("2. View all expenses");
        Console.WriteLine("3. Filter by category");
        Console.WriteLine("4. Filter by date");
        Console.WriteLine("5. Edit expense by ID");
        Console.WriteLine("6. Delete expense by ID");
        Console.WriteLine("7. Category and total summary");
        Console.WriteLine("8. Load sample data (replaces current data)");
        Console.WriteLine("9. Export expenses as CSV");
        Console.WriteLine("10. Export expenses as text file");
        Console.WriteLine("0. Exit");
        Console.WriteLine("------------------------------------");
    }

    /// <summary>Prompts for expense details, creates the record, and confirms it.</summary>
    private static void AddExpense()
    {
        Expense expense = _manager!.Add(ReadRequiredText("Title: "), ReadAmount(), ReadRequiredText("Category: "), ReadDate("Date (e.g. 2026-12-19): "));
        Console.WriteLine($"Expense added with ID {expense.Id}.");
    }

    /// <summary>Prompts for a category and displays matching records.</summary>
    private static void FilterExpensesByCategory()
    {
        string category = ReadRequiredText("Category: ");
        DisplayExpenses(_manager!.FilterByCategory(category), $"Expenses in category '{category}'");
    }

    /// <summary>Prompts for a date and displays expenses from that date.</summary>
    private static void FilterExpensesByDate()
    {
        DateTime date = ReadDate("Date (e.g. 2026-12-19): ");
        DisplayExpenses(_manager!.FilterByDate(date), $"Expenses on {date:yyyy-MM-dd}");
    }

    /// <summary>Prompts for an existing ID and replacement expense details.</summary>
    private static void UpdateExpense()
    {
        int id = ReadPositiveInt("Expense ID to edit: ");
        if (_manager!.Update(id, ReadRequiredText("New title: "), ReadAmount(), ReadRequiredText("New category: "), ReadDate("New date (e.g. 2026-12-19): ")))
        {
            Console.WriteLine("Expense updated.");
        }
        else
        {
            Console.WriteLine($"No expense found with ID {id}.");
        }
    }

    /// <summary>Prompts for an ID and removes the matching expense.</summary>
    private static void DeleteExpense()
    {
        int id = ReadPositiveInt("Expense ID to delete: ");
        Console.WriteLine(_manager!.Delete(id) ? "Expense deleted." : $"No expense found with ID {id}.");
    }

    /// <summary>Displays category totals and the overall amount spent.</summary>
    private static void DisplaySummary()
    {
        Console.WriteLine("Category summary");
        Console.WriteLine("----------------");
        var categoryTotals = _manager!.GetCategoryTotals();
        if (categoryTotals.Count == 0)
        {
            Console.WriteLine("No expenses recorded.");
        }
        else
        {
            foreach (var category in categoryTotals)
            {
                Console.WriteLine($"{category.Key,-20} {FormatRupees(category.Value),16}");
            }
        }

        Console.WriteLine("----------------");
        Console.WriteLine($"Overall total:       {FormatRupees(_manager.GetTotal())}");
    }

    /// <summary>Replaces current records with the built-in demonstration data.</summary>
    private static void LoadSampleData()
    {
        _manager!.LoadSampleData();
        Console.WriteLine("Sample data loaded and saved. Existing expenses were replaced.");
    }

    /// <summary>Exports all current expenses to a spreadsheet-friendly CSV file.</summary>
    private static void ExportExpensesAsCsv()
    {
        string filePath = Path.Combine(AppContext.BaseDirectory, "expenses-export.csv");
        var csv = new StringBuilder();
        csv.AppendLine("Id,Title,Amount,Category,Date");

        foreach (Expense expense in _manager!.GetAll())
        {
            csv.Append(expense.Id.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(CsvEscape(expense.Title)).Append(',')
                .Append(expense.Amount.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                .Append(CsvEscape(expense.Category)).Append(',')
                .AppendLine(expense.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        File.WriteAllText(filePath, csv.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        Console.WriteLine($"CSV export saved to: {filePath}");
    }

    /// <summary>Exports all current expenses to a readable plain-text report.</summary>
    private static void ExportExpensesAsText()
    {
        string filePath = Path.Combine(AppContext.BaseDirectory, "expenses-export.txt");
        var report = new StringBuilder();
        report.AppendLine("EXPENSE MANAGEMENT REPORT");
        report.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        report.AppendLine(new string('-', 72));

        var expenses = _manager!.GetAll();
        if (expenses.Count == 0)
        {
            report.AppendLine("No expenses recorded.");
        }
        else
        {
            foreach (Expense expense in expenses)
            {
                report.AppendLine($"ID: {expense.Id} | Date: {expense.Date:yyyy-MM-dd} | Category: {expense.Category} | Title: {expense.Title} | Amount: {FormatRupees(expense.Amount)}");
            }
        }

        report.AppendLine(new string('-', 72));
        report.AppendLine($"Total: {FormatRupees(_manager.GetTotal())}");
        File.WriteAllText(filePath, report.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        Console.WriteLine($"Text report saved to: {filePath}");
    }

    private static string CsvEscape(string value)
    {
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    /// <summary>Prints a table of expenses or a clear empty-result message.</summary>
    private static void DisplayExpenses(System.Collections.Generic.IReadOnlyList<Expense> expenses, string heading)
    {
        Console.WriteLine(heading);
        Console.WriteLine(new string('-', 76));
        if (expenses.Count == 0)
        {
            Console.WriteLine("No expenses found.");
            return;
        }

        Console.WriteLine($"{"ID",-5} {"Date",-12} {"Category",-18} {"Title",-25} {"Amount",12}");
        foreach (Expense expense in expenses)
        {
            Console.WriteLine($"{expense.Id,-5} {expense.Date,-12:yyyy-MM-dd} {expense.Category,-18} {expense.Title,-25} {FormatRupees(expense.Amount),16}");
        }

        Console.WriteLine(new string('-', 76));
        Console.WriteLine($"Displayed total: {FormatRupees(expenses.Sum(expense => expense.Amount))}");
    }

    private static string FormatRupees(decimal amount)
    {
        return $"INR {amount.ToString("N2", IndianCulture)}";
    }

    /// <summary>Reads a non-empty line, retrying after empty input.</summary>
    private static string ReadRequiredText(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? value = ReadConsoleLine();
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }

            Console.WriteLine("Input cannot be empty. Try again.");
        }
    }

    /// <summary>Reads a positive decimal amount and rejects invalid or non-positive values.</summary>
    private static decimal ReadAmount()
    {
        while (true)
        {
            Console.Write("Amount: ");
            string? input = ReadConsoleLine();
            if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal amount) && amount > 0)
            {
                return amount;
            }

            Console.WriteLine("Enter a valid amount greater than zero.");
        }
    }

    /// <summary>Reads a valid positive integer, retrying on malformed input.</summary>
    private static int ReadPositiveInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(ReadConsoleLine(), out int value) && value > 0)
            {
                return value;
            }

            Console.WriteLine("Enter a valid positive whole number.");
        }
    }

    /// <summary>Reads a date using the current culture or ISO yyyy-MM-dd format.</summary>
    private static DateTime ReadDate(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = ReadConsoleLine();
            if (DateTime.TryParse(input, CultureInfo.CurrentCulture, DateTimeStyles.None, out DateTime date) ||
                DateTime.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return date.Date;
            }

            Console.WriteLine("Enter a valid date (for example, 2026-12-19).");
        }
    }

    private static string? ReadConsoleLine()
    {
        try
        {
            return Console.ReadLine();
        }
        catch (IOException exception)
        {
            throw new IOException("Unable to read console input.", exception);
        }
    }
}
