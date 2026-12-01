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

using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     What one configuration file says about one rule, before it is applied to the settings it extends.
/// </summary>
/// <remarks>
///     The three value forms of a rule in a configuration all reduce to this: <c>disable</c> is
///     <see cref="Enabled"/> <see langword="false"/>, <c>enable</c> is enabled with nothing else, and a
///     mapping is enabled with a level, options, and an ignore set when it gives them. Instances are
///     immutable once built and safe for concurrent use.
/// </remarks>
/// <param name="Enabled">Whether the rule runs.</param>
/// <param name="Level">The level the file states, or <see langword="null"/> when it states none.</param>
/// <param name="Options">The options that the file sets, with the positions where they were written.</param>
/// <param name="Ignore">The ignore set that the file gives the rule, or <see langword="null"/> when it gives none.</param>
internal sealed record RuleOverride(
    bool Enabled,
    RuleLevel? Level,
    IReadOnlyDictionary<string, OptionValue> Options,
    IgnorePatternSet? Ignore);
