// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System.Collections.ObjectModel;
using System.Globalization;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     An immutable, typed value of a rule option, as written in a yamllint configuration or built in code.
/// </summary>
/// <remarks>
///     Options reach the rules as a dictionary of option name to <see cref="OptionValue"/>. A single value
///     type keeps the configuration loader independent of the individual rules: the loader converts YAML
///     nodes into values (recording where each one was written), and each rule validates the kinds and
///     ranges it accepts. The source position is carried so that a problem with an option can be reported
///     at the place where the option was written. Two values are equal when their kind and content are
///     equal; the source position does not take part in equality, because it describes where a value was
///     written, not what it is. Instances are immutable and safe for concurrent use.
/// </remarks>
public sealed class OptionValue : IEquatable<OptionValue>
{
    /// <summary>
    ///     The boolean content, meaningful when <see cref="Kind"/> is <see cref="OptionKind.Boolean"/>.
    /// </summary>
    private readonly bool _boolean;

    /// <summary>
    ///     The integer content, meaningful when <see cref="Kind"/> is <see cref="OptionKind.Integer"/>.
    /// </summary>
    private readonly int _integer;

    /// <summary>
    ///     The text content, meaningful when <see cref="Kind"/> is <see cref="OptionKind.Text"/>.
    /// </summary>
    private readonly string? _text;

    /// <summary>
    ///     The list content, meaningful when <see cref="Kind"/> is <see cref="OptionKind.List"/>.
    /// </summary>
    private readonly ReadOnlyCollection<string>? _list;

    /// <summary>
    ///     Initializes a new instance of the <see cref="OptionValue"/> class.
    /// </summary>
    /// <param name="kind">The kind of the value.</param>
    /// <param name="boolean">The boolean content, used when <paramref name="kind"/> is Boolean.</param>
    /// <param name="integer">The integer content, used when <paramref name="kind"/> is Integer.</param>
    /// <param name="text">The text content, used when <paramref name="kind"/> is Text.</param>
    /// <param name="list">The list content, used when <paramref name="kind"/> is List.</param>
    /// <param name="line">The 1-based source line, or <see langword="null"/> when not loaded from a file.</param>
    /// <param name="column">The 1-based source column, or <see langword="null"/> when not loaded from a file.</param>
    private OptionValue(
        OptionKind kind,
        bool boolean,
        int integer,
        string? text,
        ReadOnlyCollection<string>? list,
        int? line,
        int? column)
    {
        Kind = kind;
        _boolean = boolean;
        _integer = integer;
        _text = text;
        _list = list;
        Line = line;
        Column = column;
    }

    /// <summary>
    ///     Gets the kind of value held.
    /// </summary>
    public OptionKind Kind { get; }

    /// <summary>
    ///     Gets the 1-based source line where the value was written, or <see langword="null"/> when the
    ///     value was not loaded from a file.
    /// </summary>
    public int? Line { get; }

    /// <summary>
    ///     Gets the 1-based source column where the value was written, or <see langword="null"/> when the
    ///     value was not loaded from a file.
    /// </summary>
    public int? Column { get; }

    /// <summary>
    ///     Creates a boolean option value.
    /// </summary>
    /// <param name="value">The flag.</param>
    /// <returns>A value of kind <see cref="OptionKind.Boolean"/> without a source position.</returns>
    public static OptionValue Boolean(bool value) => new(OptionKind.Boolean, value, 0, null, null, null, null);

    /// <summary>
    ///     Creates an integer option value.
    /// </summary>
    /// <param name="value">The whole number.</param>
    /// <returns>A value of kind <see cref="OptionKind.Integer"/> without a source position.</returns>
    public static OptionValue Integer(int value) => new(OptionKind.Integer, false, value, null, null, null, null);

    /// <summary>
    ///     Creates a text option value.
    /// </summary>
    /// <param name="value">The text. Must not be <see langword="null"/>.</param>
    /// <returns>A value of kind <see cref="OptionKind.Text"/> without a source position.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static OptionValue Text(string value)
    {
        // A null text would make the value indistinguishable from a missing option, so reject it here
        ArgumentNullException.ThrowIfNull(value);
        return new OptionValue(OptionKind.Text, false, 0, value, null, null, null);
    }

    /// <summary>
    ///     Creates a list option value. The values are copied, so later changes to the source do not affect
    ///     the option value.
    /// </summary>
    /// <param name="values">The text values. Must not be <see langword="null"/> or contain <see langword="null"/>.</param>
    /// <returns>A value of kind <see cref="OptionKind.List"/> without a source position.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="values"/> is <see langword="null"/> or contains <see langword="null"/>.
    /// </exception>
    public static OptionValue List(IEnumerable<string> values)
    {
        // Copy eagerly so that the value stays immutable even if the caller mutates its collection later
        ArgumentNullException.ThrowIfNull(values);
        var copy = values.ToArray();
        if (copy.Any(item => item is null))
        {
            throw new ArgumentNullException(nameof(values), "A list option must not contain null values.");
        }

        return new OptionValue(OptionKind.List, false, 0, null, new ReadOnlyCollection<string>(copy), null, null);
    }

    /// <summary>
    ///     Returns a copy of this value that records where it was written in a source file.
    /// </summary>
    /// <param name="line">The 1-based source line. Must be at least 1.</param>
    /// <param name="column">The 1-based source column. Must be at least 1.</param>
    /// <returns>A new value equal to this one with the position set; this instance is not changed.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="line"/> or <paramref name="column"/> is less than 1.
    /// </exception>
    public OptionValue WithPosition(int line, int column)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(line, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(column, 1);
        return new OptionValue(Kind, _boolean, _integer, _text, _list, line, column);
    }

    /// <summary>
    ///     Gets the boolean content when the value is a boolean.
    /// </summary>
    /// <param name="value">Receives the flag, or <see langword="false"/> when the kind differs.</param>
    /// <returns><see langword="true"/> when <see cref="Kind"/> is <see cref="OptionKind.Boolean"/>.</returns>
    public bool TryGetBoolean(out bool value)
    {
        value = Kind == OptionKind.Boolean && _boolean;
        return Kind == OptionKind.Boolean;
    }

    /// <summary>
    ///     Gets the integer content when the value is an integer.
    /// </summary>
    /// <param name="value">Receives the number, or 0 when the kind differs.</param>
    /// <returns><see langword="true"/> when <see cref="Kind"/> is <see cref="OptionKind.Integer"/>.</returns>
    public bool TryGetInteger(out int value)
    {
        value = Kind == OptionKind.Integer ? _integer : 0;
        return Kind == OptionKind.Integer;
    }

    /// <summary>
    ///     Gets the text content when the value is text.
    /// </summary>
    /// <param name="value">Receives the text, or the empty string when the kind differs.</param>
    /// <returns><see langword="true"/> when <see cref="Kind"/> is <see cref="OptionKind.Text"/>.</returns>
    public bool TryGetText(out string value)
    {
        value = Kind == OptionKind.Text ? _text! : string.Empty;
        return Kind == OptionKind.Text;
    }

    /// <summary>
    ///     Gets the list content when the value is a list.
    /// </summary>
    /// <param name="value">
    ///     Receives a read-only view of the list, or an empty list when the kind differs. The view cannot be
    ///     cast to a mutable collection to change the value.
    /// </param>
    /// <returns><see langword="true"/> when <see cref="Kind"/> is <see cref="OptionKind.List"/>.</returns>
    public bool TryGetList(out IReadOnlyList<string> value)
    {
        value = Kind == OptionKind.List ? _list! : [];
        return Kind == OptionKind.List;
    }

    /// <summary>
    ///     Determines whether another value has the same kind and content. The source position is ignored.
    /// </summary>
    /// <param name="other">The value to compare with, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when both values hold the same kind and content.</returns>
    public bool Equals(OptionValue? other)
    {
        // Values of different kinds are never equal, whatever their stored content
        if (other is null || Kind != other.Kind)
        {
            return false;
        }

        return Kind switch
        {
            OptionKind.Boolean => _boolean == other._boolean,
            OptionKind.Integer => _integer == other._integer,
            OptionKind.Text => string.Equals(_text, other._text, StringComparison.Ordinal),
            _ => _list!.SequenceEqual(other._list!, StringComparer.Ordinal)
        };
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as OptionValue);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        // Mix the kind with the content so equal values hash alike and the position stays out of the hash
        var hash = new HashCode();
        hash.Add(Kind);
        switch (Kind)
        {
            case OptionKind.Boolean:
                hash.Add(_boolean);
                break;
            case OptionKind.Integer:
                hash.Add(_integer);
                break;
            case OptionKind.Text:
                hash.Add(_text, StringComparer.Ordinal);
                break;
            default:
                foreach (var item in _list!)
                {
                    hash.Add(item, StringComparer.Ordinal);
                }

                break;
        }

        return hash.ToHashCode();
    }

    /// <summary>
    ///     Returns a readable form of the value for use in messages.
    /// </summary>
    /// <returns>
    ///     The text of a flag (<c>true</c> or <c>false</c>), number, or text value; lists are shown in brackets
    ///     separated by commas.
    /// </returns>
    public override string ToString() => Kind switch
    {
        OptionKind.Boolean => _boolean ? "true" : "false",
        OptionKind.Integer => _integer.ToString(CultureInfo.InvariantCulture),
        OptionKind.Text => _text!,
        _ => "[" + string.Join(", ", _list!) + "]"
    };
}
