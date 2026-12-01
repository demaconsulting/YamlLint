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

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     Everything that one configuration file says, before it is applied to the settings it extends.
/// </summary>
/// <remarks>
///     A member that is <see langword="null"/> or absent means that the file does not state it, so the value of
///     the settings that the file extends stays. Instances are immutable once built and safe for concurrent use.
/// </remarks>
/// <param name="YamlFiles">The file patterns, or <see langword="null"/> when the file gives none.</param>
/// <param name="Ignore">The ignored paths, or <see langword="null"/> when the file gives none.</param>
/// <param name="Locale">The locale, or <see langword="null"/> when the file gives none.</param>
/// <param name="Rules">What the file says about each rule it mentions, by rule name.</param>
internal sealed record ConfigLayer(
    IReadOnlyList<string>? YamlFiles,
    IgnorePatternSet? Ignore,
    string? Locale,
    IReadOnlyDictionary<string, RuleOverride> Rules);
