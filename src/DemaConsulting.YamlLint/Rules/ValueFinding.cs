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
///     A finding of a value rule together with the edit that a fix would make to remove it.
/// </summary>
/// <remarks>
///     The rules for truthy, octal, float, and empty values report a <see cref="RuleFinding"/> through the
///     rule contract and expose the same findings with their edits through an <c>Analyze</c> method, which is
///     what a fix engine uses. Several findings of one scalar can share one edit, which a fix applies once. Instances
///     are immutable and safe for concurrent use.
/// </remarks>
/// <param name="Finding">The finding, exactly as the rule reports it.</param>
/// <param name="Edit">
///     The edit that removes the finding, or <see langword="null"/> when the finding cannot be fixed without
///     changing the data of the document (a forbidden NaN or infinite value) or without a result that the
///     rule allows.
/// </param>
internal readonly record struct ValueFinding(RuleFinding Finding, ValueEdit? Edit)
{
    /// <summary>
    ///     Turns the finding into the fix that the fix engine applies.
    /// </summary>
    /// <returns>The finding with the replacement of the scalar as its one edit, or the finding without an edit when it has none.</returns>
    public RuleFix ToFix() =>
        Edit is { } edit
            ? RuleFix.Of(Finding, TextEdit.Replace(edit.StartIndex, edit.EndIndex, edit.Replacement))
            : RuleFix.Unfixable(Finding);
}
