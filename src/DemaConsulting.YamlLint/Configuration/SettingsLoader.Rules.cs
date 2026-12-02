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

using System.Globalization;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Rules;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     The part of <see cref="SettingsLoader"/> that reads the <c>rules</c> mapping: rule names, the three value
///     forms, levels, and options.
/// </summary>
public static partial class SettingsLoader
{
    /// <summary>
    ///     The rule value that enables a rule with its default level and options.
    /// </summary>
    private const string EnableValue = "enable";

    /// <summary>
    ///     The rule value that disables a rule.
    /// </summary>
    private const string DisableValue = "disable";

    /// <summary>
    ///     The key of a rule mapping that sets the level.
    /// </summary>
    private const string LevelKey = "level";

    /// <summary>
    ///     The largest edit distance at which a rule name is suggested for a misspelled one.
    /// </summary>
    private const int MaxSuggestionDistance = 2;

    /// <summary>
    ///     The names of the options that hold a list of text values, whose unquoted booleans and numbers are errors.
    /// </summary>
    private static readonly HashSet<string> ListOptionNames =
        new(["allowed-values", "ignored-keys", "extra-required", "extra-allowed"], StringComparer.Ordinal);

    /// <summary>
    ///     Reads the value of the <c>rules</c> key.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>What the file says about each rule it names; rules in error are left out.</returns>
    private static Dictionary<string, RuleOverride> MapRules(YamlNode value, LoadContext context, List<SettingsDiagnostic> own)
    {
        var rules = new Dictionary<string, RuleOverride>(StringComparer.Ordinal);

        // An empty "rules:" is the same as no rules
        if (IsNull(value))
        {
            return rules;
        }

        if (value is not YamlMappingNode mapping)
        {
            own.Add(At($"\"{RulesKey}\" must be a mapping of rule names to settings", value.Start, context.SourceName));
            return rules;
        }

        foreach (var (key, ruleValue) in mapping.Children)
        {
            if (key is not YamlScalarNode { Value: { } id })
            {
                own.Add(At("a rule name must be text", key.Start, context.SourceName));
            }
            else if (!RuleCatalog.IsKnown(id))
            {
                own.Add(At(UnknownRuleMessage(id), key.Start, context.SourceName));
            }
            else if (MapRule(id, ruleValue, context, own) is { } rule)
            {
                rules[id] = rule;
            }
        }

        return rules;
    }

    /// <summary>
    ///     Builds the message about a rule name that yamllint does not define.
    /// </summary>
    /// <param name="id">The unknown name.</param>
    /// <returns>The message, with a suggestion when a known name is close.</returns>
    private static string UnknownRuleMessage(string id)
    {
        // Suggest the closest known name when it is a plausible typo
        var best = RuleCatalog.RuleIds
            .Select(known => (Name: known, Distance: EditDistance(id, known)))
            .OrderBy(candidate => candidate.Distance)
            .First();
        var hint = best.Distance <= MaxSuggestionDistance ? $"; did you mean \"{best.Name}\"?" : string.Empty;
        return $"unknown rule \"{id}\"{hint} Run \"yamllint help rules\" to list the rules.";
    }

    /// <summary>
    ///     Reads the value of one rule.
    /// </summary>
    /// <param name="id">The rule name.</param>
    /// <param name="value">The value node: <c>enable</c>, <c>disable</c>, or a mapping.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>What the file says about the rule, or <see langword="null"/> when it is in error.</returns>
    private static RuleOverride? MapRule(string id, YamlNode value, LoadContext context, List<SettingsDiagnostic> own)
    {
        switch (value)
        {
            case YamlScalarNode { Value: EnableValue }:
                return new RuleOverride(true, null, new Dictionary<string, OptionValue>(), null);
            case YamlScalarNode { Value: DisableValue }:
                return new RuleOverride(false, null, new Dictionary<string, OptionValue>(), null);
            case YamlMappingNode mapping:
                return MapRuleMapping(id, mapping, context, own);
            default:
                own.Add(At($"the settings of rule \"{id}\" must be \"{EnableValue}\", \"{DisableValue}\", or a mapping of level and options", value.Start, context.SourceName));
                return null;
        }
    }

    /// <summary>
    ///     Reads the mapping form of a rule: level, ignored paths, and options.
    /// </summary>
    /// <param name="id">The rule name.</param>
    /// <param name="mapping">The mapping.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>What the file says about the rule, or <see langword="null"/> when it is in error.</returns>
    private static RuleOverride? MapRuleMapping(string id, YamlMappingNode mapping, LoadContext context, List<SettingsDiagnostic> own)
    {
        var errorsBefore = own.Count;
        RuleLevel? level = null;
        var options = new Dictionary<string, OptionValue>(StringComparer.Ordinal);
        foreach (var (key, value) in mapping.Children)
        {
            if (key is not YamlScalarNode { Value: { } name })
            {
                own.Add(At($"an option name of rule \"{id}\" must be text", key.Start, context.SourceName));
            }
            else if (name == LevelKey)
            {
                level = ReadLevel(id, value, context, own);
            }
            else if (name is not (IgnoreKey or IgnoreFromFileKey) && TryReadOption(id, name, value, context, own) is { } option)
            {
                options[name] = option;
            }
        }

        // The ignored paths of the rule use the same two keys as the top level
        var ignore = ReadIgnore(mapping, context, own);

        // Implemented rules validate their options; the others accept them unchecked
        var problems = RuleCatalog.Create(id, options).Problems;
        foreach (var problem in problems)
        {
            own.Add(OptionProblem(id, problem, options, mapping, context));
        }

        return own.Count == errorsBefore ? new RuleOverride(true, level, options, ignore) : null;
    }

    /// <summary>
    ///     Reads the <c>level</c> of a rule.
    /// </summary>
    /// <param name="id">The rule name.</param>
    /// <param name="value">The value node.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>The level, or <see langword="null"/> when the value is not <c>error</c> or <c>warning</c>.</returns>
    private static RuleLevel? ReadLevel(string id, YamlNode value, LoadContext context, List<SettingsDiagnostic> own)
    {
        switch (value)
        {
            case YamlScalarNode { Value: "error" }:
                return RuleLevel.Error;
            case YamlScalarNode { Value: "warning" }:
                return RuleLevel.Warning;
            default:
                own.Add(At($"the level of rule \"{id}\" must be \"error\" or \"warning\"", value.Start, context.SourceName));
                return null;
        }
    }

    /// <summary>
    ///     Converts the YAML value of an option to an option value.
    /// </summary>
    /// <remarks>
    ///     An unquoted word that YAML 1.1 reads as a boolean (<c>true</c>, <c>false</c>, <c>yes</c>, <c>no</c>,
    ///     <c>on</c>, <c>off</c>, in three spellings of case) is a boolean, an unquoted whole number is an
    ///     integer, a sequence of scalars is a list, and everything else that is a scalar is text; the rule that
    ///     owns the option decides whether the kind is acceptable. A quoted scalar is always text. The options that
    ///     hold a list of text (<c>allowed-values</c>, <c>ignored-keys</c>, <c>extra-required</c>, and
    ///     <c>extra-allowed</c>) ask for quotes around an unquoted boolean or number in the list, as yamllint does,
    ///     which loads its configuration with YAML 1.1; any other option with a list is left to its rule, which
    ///     reports the kind that it expects.
    /// </remarks>
    /// <param name="id">The rule name.</param>
    /// <param name="name">The option name.</param>
    /// <param name="value">The value node.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <param name="own">Receives the errors.</param>
    /// <returns>The value with its position, or <see langword="null"/> when the YAML value cannot be an option value.</returns>
    private static OptionValue? TryReadOption(string id, string name, YamlNode value, LoadContext context, List<SettingsDiagnostic> own)
    {
        if (value is YamlSequenceNode items && ListOptionNames.Contains(name) && FirstTypedItem(items) is { } typed)
        {
            own.Add(At(TypedListItemMessage(id, name, typed), typed.Start, context.SourceName));
            return null;
        }

        var converted = value switch
        {
            YamlScalarNode scalar when !IsNull(scalar) => ConvertScalar(scalar),
            YamlSequenceNode sequence when sequence.Children.All(item => item is YamlScalarNode scalarItem && !IsNull(scalarItem)) =>
                OptionValue.List(sequence.Children.Cast<YamlScalarNode>().Select(item => item.Value!)),
            _ => null
        };

        if (converted is null)
        {
            own.Add(At($"option \"{name}\" of rule \"{id}\" must be a single value or a list of values", value.Start, context.SourceName));
            return null;
        }

        return converted.WithPosition(Math.Max((int)value.Start.Line, 1), Math.Max((int)value.Start.Column, 1));
    }

    /// <summary>
    ///     Finds the first item of a list option that is an unquoted boolean or number.
    /// </summary>
    /// <param name="items">The sequence.</param>
    /// <returns>The scalar, or <see langword="null"/> when every item is text or not a scalar.</returns>
    private static YamlScalarNode? FirstTypedItem(YamlSequenceNode items) =>
        items.Children.OfType<YamlScalarNode>().FirstOrDefault(item => !IsNull(item) && !IsText(item));

    /// <summary>
    ///     Builds the message about an unquoted boolean or number in a list option.
    /// </summary>
    /// <param name="id">The rule name.</param>
    /// <param name="name">The option name.</param>
    /// <param name="item">The scalar.</param>
    /// <returns>The message that tells the user to quote the value.</returns>
    private static string TypedListItemMessage(string id, string name, YamlScalarNode item)
    {
        var text = item.Value ?? string.Empty;
        var kind = IsYaml11Boolean(text) ? "a boolean in YAML 1.1" : "a number or other non-text value";
        return $"option \"{name}\" of rule \"{id}\" must be a list of text values, but unquoted {text} is {kind}; " +
               $"write it quoted, as '{text}'";
    }

    /// <summary>
    ///     Converts a scalar to a boolean, integer, or text option value by its style and spelling.
    /// </summary>
    /// <param name="scalar">The scalar; not YAML null.</param>
    /// <returns>The option value.</returns>
    private static OptionValue ConvertScalar(YamlScalarNode scalar)
    {
        var text = scalar.Value ?? string.Empty;
        if (scalar.Style != ScalarStyle.Plain)
        {
            return OptionValue.Text(text);
        }

        return text switch
        {
            _ when TryReadYaml11Boolean(text, out var flag) => OptionValue.Boolean(flag),
            _ when int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) => OptionValue.Integer(number),
            _ => OptionValue.Text(text)
        };
    }

    /// <summary>
    ///     Builds the diagnostic for one problem that a rule found with its options.
    /// </summary>
    /// <param name="id">The rule name.</param>
    /// <param name="problem">The problem.</param>
    /// <param name="options">The options that were read.</param>
    /// <param name="mapping">The mapping of the rule, for a problem with the rule as a whole.</param>
    /// <param name="context">The source name, directory, and chain of the configuration.</param>
    /// <returns>The diagnostic, positioned at the option, or at the rule when the problem has no option.</returns>
    private static SettingsDiagnostic OptionProblem(
        string id,
        RuleOptionProblem problem,
        Dictionary<string, OptionValue> options,
        YamlMappingNode mapping,
        LoadContext context)
    {
        var message = $"rule \"{id}\": {problem.Message} (run \"yamllint help {id}\" for its options)";
        if (options.TryGetValue(problem.OptionName, out var option) && option.Line is { } line && option.Column is { } column)
        {
            return new SettingsDiagnostic(message, context.SourceName, line, column);
        }

        return At(message, mapping.Start, context.SourceName);
    }

    /// <summary>
    ///     Computes the edit distance between two names.
    /// </summary>
    /// <param name="a">The first name.</param>
    /// <param name="b">The second name.</param>
    /// <returns>The smallest number of single-character insertions, deletions, and substitutions that turns one into the other.</returns>
    private static int EditDistance(string a, string b)
    {
        // Classic two-row dynamic programming
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
        {
            previous[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var substitution = previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                current[j] = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), substitution);
            }

            (previous, current) = (current, previous);
        }

        return previous[b.Length];
    }
}
