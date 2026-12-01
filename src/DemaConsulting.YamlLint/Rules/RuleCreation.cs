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

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     The outcome of creating a rule from a set of options: either a rule, a list of option problems, or
///     neither when the rule is known but not yet implemented.
/// </summary>
/// <remarks>
///     Creation reports every option problem at once rather than stopping at the first, so a user can fix
///     a configuration in one pass. A result with no rule and no problems means that the rule name is valid
///     but the rule is not checked by this version; its options were accepted without validation. The
///     result is immutable and safe for concurrent use.
/// </remarks>
internal sealed class RuleCreation
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="RuleCreation"/> class.
    /// </summary>
    /// <param name="rule">The created rule, or <see langword="null"/>.</param>
    /// <param name="problems">The option problems. Must not be <see langword="null"/>.</param>
    private RuleCreation(ILintRule? rule, IReadOnlyList<RuleOptionProblem> problems)
    {
        Rule = rule;
        Problems = problems;
    }

    /// <summary>
    ///     Gets the created rule, or <see langword="null"/> when creation failed or the rule is not implemented.
    /// </summary>
    public ILintRule? Rule { get; }

    /// <summary>
    ///     Gets the option problems; empty when creation succeeded or the rule is not implemented.
    /// </summary>
    public IReadOnlyList<RuleOptionProblem> Problems { get; }

    /// <summary>
    ///     Creates the result of a successful creation.
    /// </summary>
    /// <param name="rule">The created rule. Must not be <see langword="null"/>.</param>
    /// <returns>A result holding the rule and no problems.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="rule"/> is <see langword="null"/>.</exception>
    public static RuleCreation Success(ILintRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return new RuleCreation(rule, []);
    }

    /// <summary>
    ///     Creates the result of a failed creation.
    /// </summary>
    /// <param name="problems">The option problems. Must not be <see langword="null"/> or empty.</param>
    /// <returns>A result holding the problems and no rule.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="problems"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="problems"/> is empty.</exception>
    public static RuleCreation Failure(IReadOnlyList<RuleOptionProblem> problems)
    {
        // A failure without a problem could not be told apart from "not implemented" and would hide the cause
        ArgumentNullException.ThrowIfNull(problems);
        if (problems.Count == 0)
        {
            throw new ArgumentException("A failed creation must report at least one problem.", nameof(problems));
        }

        return new RuleCreation(null, [.. problems]);
    }

    /// <summary>
    ///     Completes the creation of a rule from a reader that has read all of the rule's options: builds
    ///     the rule when no problem was found, otherwise reports every problem.
    /// </summary>
    /// <param name="reader">The reader that the rule's factory used to read its options. Must not be <see langword="null"/>.</param>
    /// <param name="build">
    ///     The factory that builds the rule from the values already read. It is called only when the reader
    ///     found no problem. Must not be <see langword="null"/>.
    /// </param>
    /// <returns>A successful result holding the built rule, or a failed result holding every problem.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="reader"/> or <paramref name="build"/> is <see langword="null"/>.
    /// </exception>
    public static RuleCreation FromReader(OptionReader reader, Func<ILintRule> build)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(build);
        return reader.Problems.Count == 0 ? Success(build()) : Failure(reader.Problems);
    }

    /// <summary>
    ///     Creates the result for a rule that is known by name but not checked by this version.
    /// </summary>
    /// <returns>A result holding neither a rule nor problems.</returns>
    public static RuleCreation NotImplemented() => new(null, []);
}
