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

using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     A rule that is ready to run: the rule itself with the level and the ignored paths of its settings.
/// </summary>
/// <remarks>
///     Instances are created once per lint run by <see cref="DocumentLinter.Configure"/> and shared by all
///     files. They are immutable and safe for concurrent use.
/// </remarks>
/// <param name="Rule">The rule, created with the options of its settings.</param>
/// <param name="Level">The level at which the rule reports.</param>
/// <param name="Ignore">The paths that the rule skips, or <see langword="null"/> when it skips none.</param>
internal sealed record ConfiguredRule(ILintRule Rule, RuleLevel Level, IgnorePatternSet? Ignore);
