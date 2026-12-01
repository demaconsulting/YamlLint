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

using System.Text.RegularExpressions;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Reads and validates the typed options of one rule, collecting every problem instead of stopping at
///     the first.
/// </summary>
/// <remarks>
///     Each rule declares the option names it supports when it creates a reader. The reader immediately
///     reports options that the rule does not know (so that a misspelled option is never silently ignored),
///     and each <c>Read</c> method then returns the explicitly set value or the rule's default, reporting a
///     problem when the value has the wrong kind or is out of range. Reading never throws for bad option
///     values; the problems are turned into a <see cref="RuleCreation"/> by <see cref="RuleCreation.FromReader"/>.
///     Option names are matched case-sensitively, as yamllint does. A reader is a short-lived helper for
///     one creation call and is not safe for concurrent use; the rules it helps to create are.
/// </remarks>
internal sealed class OptionReader
{
    /// <summary>
    ///     The explicitly set options of the rule.
    /// </summary>
    private readonly IReadOnlyDictionary<string, OptionValue> _options;

    /// <summary>
    ///     The problems found so far, in the order found.
    /// </summary>
    private readonly List<RuleOptionProblem> _problems = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="OptionReader"/> class and reports unknown options.
    /// </summary>
    /// <param name="options">The explicitly set options. Must not be <see langword="null"/>.</param>
    /// <param name="knownOptions">The names of the options that the rule supports. May be empty.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="options"/> or <paramref name="knownOptions"/> is <see langword="null"/>.
    /// </exception>
    public OptionReader(IReadOnlyDictionary<string, OptionValue> options, params string[] knownOptions)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(knownOptions);
        _options = options;

        // Report unknown options in a stable (ordinal) order so that messages do not depend on dictionary order
        var allowed = knownOptions.Length == 0
            ? "this rule has no options"
            : "the allowed options are: " + string.Join(", ", knownOptions);
        foreach (var name in options.Keys.Order(StringComparer.Ordinal).Where(n => !knownOptions.Contains(n, StringComparer.Ordinal)))
        {
            _problems.Add(new RuleOptionProblem(name, $"unknown option \"{name}\"; {allowed}"));
        }
    }

    /// <summary>
    ///     Gets the problems found so far, in the order found.
    /// </summary>
    public IReadOnlyList<RuleOptionProblem> Problems => _problems;

    /// <summary>
    ///     Reads a boolean option.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="defaultValue">The value used when the option is not set or is invalid.</param>
    /// <returns>The set value, or <paramref name="defaultValue"/>.</returns>
    public bool ReadBoolean(string name, bool defaultValue)
    {
        if (!_options.TryGetValue(name, out var option))
        {
            return defaultValue;
        }

        if (option.TryGetBoolean(out var value))
        {
            return value;
        }

        _problems.Add(new RuleOptionProblem(name, $"option \"{name}\" must be true or false"));
        return defaultValue;
    }

    /// <summary>
    ///     Reads a whole-number option and checks that it lies within an inclusive range.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="defaultValue">The value used when the option is not set or is invalid.</param>
    /// <param name="minimum">The smallest accepted value.</param>
    /// <param name="maximum">The largest accepted value.</param>
    /// <returns>The set value, or <paramref name="defaultValue"/>.</returns>
    public int ReadInteger(string name, int defaultValue, int minimum = 0, int maximum = int.MaxValue)
    {
        if (!_options.TryGetValue(name, out var option))
        {
            return defaultValue;
        }

        if (option.TryGetInteger(out var value) && value >= minimum && value <= maximum)
        {
            return value;
        }

        // Describe the accepted range in the way a user would say it
        var accepted = maximum == int.MaxValue
            ? $"at least {minimum}"
            : $"from {minimum} to {maximum}";
        _problems.Add(new RuleOptionProblem(name, $"option \"{name}\" must be a whole number {accepted}"));
        return defaultValue;
    }

    /// <summary>
    ///     Reads an option that must be either a whole number or one fixed word.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="defaultValue">The value used when the option is not set or is invalid; <see langword="null"/> stands for the word.</param>
    /// <param name="word">The accepted word, compared case-sensitively.</param>
    /// <param name="minimum">The smallest accepted whole number.</param>
    /// <returns>The whole number, or <see langword="null"/> when the word is set, or <paramref name="defaultValue"/>.</returns>
    public int? ReadIntegerOrWord(string name, int? defaultValue, string word, int minimum)
    {
        if (!_options.TryGetValue(name, out var option))
        {
            return defaultValue;
        }

        if (option.TryGetInteger(out var value) && value >= minimum)
        {
            return value;
        }

        if (option.TryGetText(out var text) && string.Equals(text, word, StringComparison.Ordinal))
        {
            return null;
        }

        _problems.Add(new RuleOptionProblem(name, $"option \"{name}\" must be a whole number of at least {minimum} or {word}"));
        return defaultValue;
    }

    /// <summary>
    ///     Reads an option that must be a boolean or one of a fixed set of words.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="defaultValue">The value used when the option is not set or is invalid.</param>
    /// <param name="words">The accepted words, compared case-sensitively.</param>
    /// <returns>
    ///     <c>true</c> or <c>false</c> for a boolean, the word for a word, or <paramref name="defaultValue"/>.
    /// </returns>
    public string ReadBooleanOrWord(string name, string defaultValue, params string[] words)
    {
        if (!_options.TryGetValue(name, out var option))
        {
            return defaultValue;
        }

        if (option.TryGetBoolean(out var flag))
        {
            return flag ? "true" : "false";
        }

        // The text must be exactly one of the words; a quoted true or false is text and is rejected as in the boolean options
        if (option.TryGetText(out var text) && words.Contains(text, StringComparer.Ordinal))
        {
            return text;
        }

        _problems.Add(new RuleOptionProblem(name, $"option \"{name}\" must be true, false, or one of: {string.Join(", ", words)}"));
        return defaultValue;
    }

    /// <summary>
    ///     Reads a text option that must be one of a fixed set of choices.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="defaultValue">The value used when the option is not set or is invalid.</param>
    /// <param name="choices">The accepted values, compared case-sensitively.</param>
    /// <returns>The set value, or <paramref name="defaultValue"/>.</returns>
    public string ReadChoice(string name, string defaultValue, params string[] choices)
    {
        if (!_options.TryGetValue(name, out var option))
        {
            return defaultValue;
        }

        if (option.TryGetText(out var value) && choices.Contains(value, StringComparer.Ordinal))
        {
            return value;
        }

        _problems.Add(new RuleOptionProblem(name, $"option \"{name}\" must be one of: {string.Join(", ", choices)}"));
        return defaultValue;
    }

    /// <summary>
    ///     Reads the option that says which flow collections a rule forbids: a boolean or the text <c>non-empty</c>.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <returns>
    ///     <see cref="ForbidMode.All"/> for <c>true</c>, <see cref="ForbidMode.No"/> for <c>false</c> and when the
    ///     option is not set or is invalid, and <see cref="ForbidMode.NonEmpty"/> for the text <c>non-empty</c>.
    /// </returns>
    public ForbidMode ReadFlowForbid(string name)
    {
        if (!_options.TryGetValue(name, out var option))
        {
            return ForbidMode.No;
        }

        if (option.TryGetBoolean(out var flag))
        {
            return flag ? ForbidMode.All : ForbidMode.No;
        }

        // The text must be exactly the word; a quoted true or false is text and is rejected as in the boolean options
        if (option.TryGetText(out var text) && string.Equals(text, "non-empty", StringComparison.Ordinal))
        {
            return ForbidMode.NonEmpty;
        }

        _problems.Add(new RuleOptionProblem(name, $"option \"{name}\" must be true, false, or non-empty"));
        return ForbidMode.No;
    }

    /// <summary>
    ///     Reads a list-of-text option.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="defaultValue">The value used when the option is not set or is invalid.</param>
    /// <returns>The set list, or <paramref name="defaultValue"/>.</returns>
    public IReadOnlyList<string> ReadList(string name, IReadOnlyList<string> defaultValue)
    {
        if (!_options.TryGetValue(name, out var option))
        {
            return defaultValue;
        }

        if (option.TryGetList(out var value))
        {
            return value;
        }

        _problems.Add(new RuleOptionProblem(name, $"option \"{name}\" must be a list of text values"));
        return defaultValue;
    }

    /// <summary>
    ///     Reads a list-of-text option whose items must all be among a fixed set of choices.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="defaultValue">The value used when the option is not set or is invalid.</param>
    /// <param name="choices">The accepted items, compared case-sensitively.</param>
    /// <returns>The set list, or <paramref name="defaultValue"/>.</returns>
    public IReadOnlyList<string> ReadChoiceList(string name, IReadOnlyList<string> defaultValue, params string[] choices)
    {
        if (!_options.TryGetValue(name, out var option))
        {
            return defaultValue;
        }

        if (option.TryGetList(out var value) && value.All(item => choices.Contains(item, StringComparer.Ordinal)))
        {
            return value;
        }

        _problems.Add(new RuleOptionProblem(name, $"option \"{name}\" must be a list of values from: {string.Join(", ", choices)}"));
        return defaultValue;
    }

    /// <summary>
    ///     Reads an option that is either a boolean or one fixed keyword, such as <c>true</c>, <c>false</c>, or
    ///     <c>only-when-needed</c>.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="defaultFlag">The flag used when the option is not set or is invalid.</param>
    /// <param name="keyword">The accepted keyword, compared case-sensitively.</param>
    /// <returns>
    ///     The flag and whether the keyword was given: <c>(flag, false)</c> for a boolean, <c>(false, true)</c> for
    ///     the keyword, and <c>(<paramref name="defaultFlag"/>, false)</c> when the option is not set or is invalid.
    /// </returns>
    public (bool Flag, bool IsKeyword) ReadFlagOrKeyword(string name, bool defaultFlag, string keyword)
    {
        if (!_options.TryGetValue(name, out var option))
        {
            return (defaultFlag, false);
        }

        if (option.TryGetBoolean(out var flag))
        {
            return (flag, false);
        }

        // The text must be exactly the keyword; a quoted true or false is text and is rejected as in the boolean options
        if (option.TryGetText(out var text) && string.Equals(text, keyword, StringComparison.Ordinal))
        {
            return (false, true);
        }

        _problems.Add(new RuleOptionProblem(name, $"option \"{name}\" must be true, false, or {keyword}"));
        return (defaultFlag, false);
    }

    /// <summary>
    ///     Reads a list-of-text option whose entries are regular expressions, and compiles them.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <returns>
    ///     The compiled expressions in the order written; an empty set when the option is not set or is invalid.
    ///     An entry that is not a valid regular expression is reported as a problem that names the option and
    ///     quotes the entry. The expressions search anywhere in the text they are applied to.
    /// </returns>
    public PatternSet ReadPatterns(string name)
    {
        var patterns = ReadList(name, []);
        var compiled = new List<Regex>();
        foreach (var pattern in patterns)
        {
            try
            {
                compiled.Add(new Regex(pattern, RegexOptions.CultureInvariant, PatternSet.MatchTimeout));
            }
            catch (ArgumentException)
            {
                _problems.Add(new RuleOptionProblem(name, $"option \"{name}\" contains an invalid regular expression: \"{pattern}\""));
            }
        }

        return new PatternSet(compiled);
    }

    /// <summary>
    ///     Reports a problem with an option that the individual <c>Read</c> methods cannot see, such as two
    ///     options that must not be used together.
    /// </summary>
    /// <param name="name">The name of the option that the problem is reported for.</param>
    /// <param name="message">The message that describes the problem. Must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> or <paramref name="message"/> is <see langword="null"/>.</exception>
    public void AddProblem(string name, string message)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(message);
        _problems.Add(new RuleOptionProblem(name, message));
    }
}
