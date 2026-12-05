using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NN.Trainer;

/// <summary>Thrown for wrong command-line usage; Program prints the message and the help.</summary>
public class UsageException : Exception
{
    public UsageException(string message) : base(message) { }
}

/// <summary>
/// Minimal parser for <c>command --name value --name value ...</c>.
/// Every option that was passed must be read by the command, so a typo
/// like <c>--epoch 5</c> is reported instead of silently ignored.
/// </summary>
public sealed class CommandLine
{
    private readonly Dictionary<string, string> options = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);

    public string Command { get; }

    public CommandLine(string[] args)
    {
        if (args.Length == 0)
            throw new UsageException("No command given.");

        Command = args[0].ToLowerInvariant();

        for (int i = 1; i < args.Length; i++)
        {
            string key = args[i];
            if (!key.StartsWith("--") || key.Length < 3)
                throw new UsageException($"Expected an option like --name, got '{key}'.");
            if (i + 1 >= args.Length)
                throw new UsageException($"Option {key} has no value.");

            options[key[2..]] = args[++i];
        }
    }

    public string GetString(string name, string defaultValue)
    {
        used.Add(name);
        return options.TryGetValue(name, out string v) ? v : defaultValue;
    }

    public int GetInt(string name, int defaultValue)
    {
        string v = GetString(name, null);
        if (v == null) return defaultValue;
        return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int r)
            ? r : throw new UsageException($"--{name}: '{v}' is not an integer.");
    }

    public double GetDouble(string name, double defaultValue)
    {
        string v = GetString(name, null);
        if (v == null) return defaultValue;
        return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double r)
            ? r : throw new UsageException($"--{name}: '{v}' is not a number (use a dot: 0.1).");
    }

    public int[] GetIntList(string name, int[] defaultValue)
    {
        string v = GetString(name, null);
        if (v == null) return defaultValue;
        try
        {
            return v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => int.Parse(s, CultureInfo.InvariantCulture))
                    .ToArray();
        }
        catch (FormatException)
        {
            throw new UsageException($"--{name}: '{v}' is not a comma-separated list of integers.");
        }
    }

    public TEnum GetEnum<TEnum>(string name, TEnum defaultValue) where TEnum : struct, Enum
    {
        string v = GetString(name, null);
        if (v == null) return defaultValue;
        return Enum.TryParse(v, ignoreCase: true, out TEnum r)
            ? r : throw new UsageException($"--{name}: '{v}' must be one of {string.Join(", ", Enum.GetNames<TEnum>())}.");
    }

    /// <summary>Call after reading all options: fails on any option the command did not read.</summary>
    public void EnsureAllUsed()
    {
        string[] unknown = options.Keys.Where(k => !used.Contains(k)).ToArray();
        if (unknown.Length > 0)
            throw new UsageException($"Unknown option(s) for '{Command}': {string.Join(", ", unknown.Select(k => "--" + k))}.");
    }
}
