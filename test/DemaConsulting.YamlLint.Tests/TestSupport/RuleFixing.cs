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

using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Tests.TestSupport;

/// <summary>
///     Helpers for the tests of the fixes of a single rule through the internal <see cref="IFixableRule"/>
///     contract.
/// </summary>
/// <remarks>
///     Every analysis made through these helpers also checks the contract that all fixable rules share: the
///     findings of <see cref="IFixableRule.Analyze"/> are those of <see cref="ILintRule.Check"/>.
/// </remarks>
internal static class RuleFixing
{
    /// <summary>
    ///     Creates an option of the kind integer.
    /// </summary>
    /// <param name="name">The name of the option.</param>
    /// <param name="value">The value of the option.</param>
    /// <returns>The option as a pair of name and value.</returns>
    public static (string Name, OptionValue Value) Int(string name, int value) => (name, OptionValue.Integer(value));

    /// <summary>
    ///     Creates an option of the kind boolean.
    /// </summary>
    /// <param name="name">The name of the option.</param>
    /// <param name="value">The value of the option.</param>
    /// <returns>The option as a pair of name and value.</returns>
    public static (string Name, OptionValue Value) Bool(string name, bool value) => (name, OptionValue.Boolean(value));

    /// <summary>
    ///     Creates an option of the kind text.
    /// </summary>
    /// <param name="name">The name of the option.</param>
    /// <param name="value">The value of the option.</param>
    /// <returns>The option as a pair of name and value.</returns>
    public static (string Name, OptionValue Value) Str(string name, string value) => (name, OptionValue.Text(value));

    /// <summary>
    ///     Creates a rule from its descriptor and options, as a fixable rule.
    /// </summary>
    /// <param name="descriptor">The descriptor of the rule.</param>
    /// <param name="options">The options of the rule.</param>
    /// <returns>The rule.</returns>
    public static IFixableRule Create(RuleDescriptor descriptor, params (string Name, OptionValue Value)[] options)
    {
        var creation = descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));
        return Assert.IsType<IFixableRule>(creation.Rule, exactMatch: false);
    }

    /// <summary>
    ///     Analyzes a text with the default fix context (line feed) and checks that the findings are those of
    ///     <see cref="ILintRule.Check"/>.
    /// </summary>
    /// <param name="descriptor">The descriptor of the rule.</param>
    /// <param name="text">The text.</param>
    /// <param name="options">The options of the rule.</param>
    /// <returns>The fixes, in the order of the rule.</returns>
    public static List<RuleFix> Analyze(RuleDescriptor descriptor, string text, params (string Name, OptionValue Value)[] options) =>
        Analyze(descriptor, text, FixContext.Default, options);

    /// <summary>
    ///     Analyzes a text and checks that the findings are those of <see cref="ILintRule.Check"/>.
    /// </summary>
    /// <param name="descriptor">The descriptor of the rule.</param>
    /// <param name="text">The text.</param>
    /// <param name="context">The fix context.</param>
    /// <param name="options">The options of the rule.</param>
    /// <returns>The fixes, in the order of the rule.</returns>
    public static List<RuleFix> Analyze(
        RuleDescriptor descriptor,
        string text,
        FixContext context,
        params (string Name, OptionValue Value)[] options)
    {
        var rule = Create(descriptor, options);
        var document = SourceDocument.Create(text);
        var fixes = rule.Analyze(document, context).ToList();
        Assert.Equal(rule.Check(SourceDocument.Create(text)).ToList(), fixes.Select(f => f.Finding).ToList());
        return fixes;
    }

    /// <summary>
    ///     Applies the edits of all fixes of a list to a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="fixes">The fixes.</param>
    /// <returns>The text after the edits.</returns>
    public static string Apply(string text, IEnumerable<RuleFix> fixes) =>
        TextEditor.Apply(text, fixes.SelectMany(f => f.Edits));

    /// <summary>
    ///     Analyzes a text with the default fix context and applies all the edits.
    /// </summary>
    /// <param name="descriptor">The descriptor of the rule.</param>
    /// <param name="text">The text.</param>
    /// <param name="options">The options of the rule.</param>
    /// <returns>The text after the edits.</returns>
    public static string Fixed(RuleDescriptor descriptor, string text, params (string Name, OptionValue Value)[] options) =>
        Apply(text, Analyze(descriptor, text, options));

    /// <summary>
    ///     Analyzes a text with the given fix context and applies all the edits.
    /// </summary>
    /// <param name="descriptor">The descriptor of the rule.</param>
    /// <param name="text">The text.</param>
    /// <param name="context">The fix context.</param>
    /// <param name="options">The options of the rule.</param>
    /// <returns>The text after the edits.</returns>
    public static string Fixed(
        RuleDescriptor descriptor,
        string text,
        FixContext context,
        params (string Name, OptionValue Value)[] options) =>
        Apply(text, Analyze(descriptor, text, context, options));
}
