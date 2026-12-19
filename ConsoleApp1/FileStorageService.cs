using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ConsoleApp1;

/// <summary>Stores expenses as JSON beside the application executable.</summary>
public sealed class FileStorageService : IExpenseStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath;

    /// <summary>Creates a JSON storage service using the given path or expenses.json.</summary>
    public FileStorageService(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(AppContext.BaseDirectory, "expenses.json");
    }

    /// <summary>Loads expenses, returning an empty list when no data file exists.</summary>
    public List<Expense> Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return new List<Expense>();
            }

            string json = File.ReadAllText(_filePath);
            List<Expense>? expenses = JsonSerializer.Deserialize<List<Expense>>(json, JsonOptions);
            return expenses ?? throw new InvalidDataException("The expense file contains no valid JSON array.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Could not parse expense data in '{_filePath}'.", exception);
        }
        catch (IOException exception)
        {
            throw new IOException($"Could not read expense data from '{_filePath}'.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new UnauthorizedAccessException($"Access denied while reading '{_filePath}'.", exception);
        }
    }

    /// <summary>Writes the full expense collection to the JSON data file.</summary>
    public void Save(IReadOnlyCollection<Expense> expenses)
    {
        try
        {
            string json = JsonSerializer.Serialize(expenses, JsonOptions);
            File.WriteAllText(_filePath, json);
        }
        catch (IOException exception)
        {
            throw new IOException($"Could not save expense data to '{_filePath}'.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new UnauthorizedAccessException($"Access denied while saving '{_filePath}'.", exception);
        }
    }
}
