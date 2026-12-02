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

namespace DemaConsulting.YamlLint.Tests.TestSupport;

/// <summary>
///     Settings for tests that are about the line-based rules, the engine, or the files, and not about the
///     token-based rules.
/// </summary>
/// <remarks>
///     The default settings also enable the token-based rules, which complain about test documents that have
///     no document start marker or that have an unusual comment. Tests that exercise something else build their
///     settings from <see cref="LineRules"/>, which is the default settings with those rules turned off, so that
///     a document needs no marker just to be clean. The token-based rules have their own tests.
/// </remarks>
internal static class TestSettings
{
    /// <summary>
    ///     The names of the rules that read the tokens of a document and are therefore turned off in
    ///     <see cref="LineRules"/>.
    /// </summary>
    private static readonly string[] TokenRuleIds = ["anchors", "braces", "brackets", "colons", "commas", "comments", "comments-indentation", "hyphens", "indentation", "document-start", "document-end", "truthy", "key-duplicates"];

    /// <summary>
    ///     Gets the default settings with the token-based rules turned off.
    /// </summary>
    public static YamlLintSettings LineRules { get; } =
        TokenRuleIds.Aggregate(YamlLintSettings.Default, (settings, id) => settings.WithRule(id, RuleSettings.Disable()));
}
