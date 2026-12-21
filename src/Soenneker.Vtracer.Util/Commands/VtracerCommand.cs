using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using Soenneker.Vtracer.Util.Commands.Abstract;
using Soenneker.Utils.PooledStringBuilders;

namespace Soenneker.Vtracer.Util.Commands;
public sealed class VtracerCommand : IVtracerCommand
{
    private List<string>? _arguments;
    private List<KeyValuePair<string, string?>>? _options;
    private ReadOnlyCollection<string>? _readOnlyArguments;
    private ReadOnlyCollection<KeyValuePair<string, string?>>? _readOnlyOptions;

    public IReadOnlyList<string> Arguments => _readOnlyArguments ??= (_arguments ??= []).AsReadOnly();

    public IReadOnlyList<KeyValuePair<string, string?>> Options => _readOnlyOptions ??= (_options ??= []).AsReadOnly();

    public IVtracerCommand AddArgument(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        (_arguments ??= []).Add(Format(value));
        return this;
    }

    public IVtracerCommand AddOption(string name, object value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(value);
        ValidateName(name);
        (_options ??= []).Add(new KeyValuePair<string, string?>(name, Format(value)));
        return this;
    }

    public IVtracerCommand AddFlag(string name, bool enabled = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ValidateName(name);

        if (enabled)
            (_options ??= []).Add(new KeyValuePair<string, string?>(name, null));

        return this;
    }

    internal static string Build(IVtracerCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var builder = new PooledStringBuilder(stackalloc char[512]);

        try
        {
            var hasValue = false;

            var native = command as VtracerCommand;
            IReadOnlyList<KeyValuePair<string, string?>>? options = native is null ? command.Options : native._options;
            for (int i = 0; i < (options?.Count ?? 0); i++)
            {
                KeyValuePair<string, string?> option = options![i];
                if (native is null && !IsValidName(option.Key))
                    throw new InvalidOperationException($"'{option.Key}' is not a valid vtracer option name.");

                AppendSeparator(ref builder, ref hasValue);
                builder.Append("--");
                builder.Append(option.Key);

                if (option.Value is null)
                    continue;

                AppendSeparator(ref builder, ref hasValue);
                AppendQuoted(ref builder, option.Value);
            }

            IReadOnlyList<string>? arguments = native is null ? command.Arguments : native._arguments;
            for (int i = 0; i < (arguments?.Count ?? 0); i++)
            {
                AppendSeparator(ref builder, ref hasValue);
                AppendQuoted(ref builder, arguments![i]);
            }

            return builder.ToString();
        }
        finally
        {
            builder.Dispose();
        }
    }

    public override string ToString() => Build(this);

    private static void AppendSeparator(ref PooledStringBuilder builder, ref bool hasValue)
    {
        if (hasValue)
            builder.Append(' ');
        else
            hasValue = true;
    }

    private static void AppendQuoted(ref PooledStringBuilder builder, string value)
    {
        bool requiresQuotes = value.Length == 0;

        for (var index = 0; index < value.Length && !requiresQuotes; index++)
            requiresQuotes = char.IsWhiteSpace(value[index]) || value[index] == '"';

        if (!requiresQuotes)
        {
            builder.Append(value);
            return;
        }

        builder.Append('"');
        ReadOnlySpan<char> remaining = value;
        while (true)
        {
            int quote = remaining.IndexOf('"');
            ReadOnlySpan<char> segment = quote < 0 ? remaining : remaining[..quote];
            builder.Append(segment);
            // Double only backslashes immediately before a quote or the closing delimiter.
            int trailing = segment.Length - segment.TrimEnd('\\').Length;
            if (trailing != 0)
                builder.Append('\\', trailing);
            if (quote < 0)
                break;

            builder.Append("\\\"");
            remaining = remaining[(quote + 1)..];
        }
        builder.Append('"');
    }

    private static string Format(object value) => value switch
    {
        bool boolean => boolean ? "true" : "false",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    private static void ValidateName(string value)
    {
        if (!char.IsAsciiLetter(value[0]))
            throw new ArgumentException("Option names must begin with an ASCII letter.", nameof(value));

        if (!IsValidName(value))
            throw new ArgumentException("Option names may contain only ASCII letters, digits, hyphens, and underscores.", nameof(value));
    }

    private static bool IsValidName(string? value)
    {
        if (string.IsNullOrEmpty(value) || !char.IsAsciiLetter(value[0]))
            return false;

        foreach (char character in value)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not '-' and not '_')
                return false;
        }

        return true;
    }
}

