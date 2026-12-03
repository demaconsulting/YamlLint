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
///     Describes one implemented rule to the catalog: its identifier and how to create it from options.
/// </summary>
/// <remarks>
///     Every rule class exposes one static descriptor. The catalog lists the descriptors of the implemented
///     rules, which is the single place that changes when a rule becomes implemented. The factory validates
///     the options and returns a <see cref="RuleCreation"/>; it must not throw for invalid options. A
///     descriptor is immutable and safe for concurrent use as long as the factory is.
/// </remarks>
/// <param name="Id">The identifier of the rule, which is also its yamllint name.</param>
/// <param name="Create">
///     The factory that validates the explicitly set options (rule defaults apply to options that are absent)
///     and creates the rule.
/// </param>
/// <param name="Fixability">
///     How much of what the rule reports the fixing engine can fix; <see cref="RuleFixability.None"/> for a
///     rule that does not implement <see cref="IFixableRule"/>. A rule that implements the interface must
///     state <see cref="RuleFixability.Partial"/> or <see cref="RuleFixability.Full"/>.
/// </param>
/// <param name="Safety">
///     Whether the fixes of the rule are applied by default or only with unsafe fixes; the default is
///     <see cref="FixSafety.Safe"/>, which is also the value of a rule without a fix.
/// </param>
internal sealed record RuleDescriptor(
    string Id,
    Func<IReadOnlyDictionary<string, OptionValue>, RuleCreation> Create,
    RuleFixability Fixability = RuleFixability.None,
    FixSafety Safety = FixSafety.Safe);
