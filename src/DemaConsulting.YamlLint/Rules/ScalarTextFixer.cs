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

using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Makes the fixes of the line-based rules safe for the text of scalars that span lines: a fix that touches
///     the lines of a multi-line scalar is kept when the scalar loads to the same value, and otherwise the scalar
///     is written another way that has no such lines.
/// </summary>
/// <remarks>
///     <para>
///         The whitespace and the blank lines inside a block scalar or a multi-line scalar can be part of its value,
///         so deleting them is a fix only when the value stays the same. <see cref="Fix"/> applies the edits of the
///         rule to a copy of the text and compares the values of all scalars before and after; when they differ,
///         it plans the rewrite of the scalar as a double-quoted scalar with escaped line breaks
///         (<see cref="LineWrapPlanner"/>), which keeps the value and has no trailing spaces and no blank lines,
///         and the edits of the rule are dropped. One instance serves one document and one analysis. It is not
///         safe for concurrent use.
///     </para>
/// </remarks>
internal sealed class ScalarTextFixer
{
    /// <summary>
    ///     The document.
    /// </summary>
    private readonly SourceDocument _document;

    /// <summary>
    ///     The context of the fix.
    /// </summary>
    private readonly FixContext _context;

    /// <summary>
    ///     The rewrites that were planned, by the offset where the scalar starts.
    /// </summary>
    private readonly Dictionary<int, IReadOnlyList<TextEdit>> _rewrites = [];

    /// <summary>
    ///     The planner of the rewrites; created when the first rewrite is needed.
    /// </summary>
    private LineWrapPlanner? _planner;

    /// <summary>
    ///     The values of the scalars of the document; read when first needed.
    /// </summary>
    private List<string>? _values;

    /// <summary>
    ///     The scalar tokens that span lines, in text order; read when first needed.
    /// </summary>
    private List<SourceToken>? _spanning;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ScalarTextFixer"/> class.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="context">The context of the fix. Must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public ScalarTextFixer(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);

        _document = document;
        _context = context;
    }

    /// <summary>
    ///     Finds the multi-line scalar that contains an offset.
    /// </summary>
    /// <param name="offset">The offset in the text.</param>
    /// <returns>The scalar token, or <see langword="null"/> when the offset is not inside a scalar that spans lines.</returns>
    public SourceToken? ScalarAt(int offset)
    {
        // The scalars that span lines do not overlap, so the one that starts last before the offset is the candidate
        _spanning ??= [.. _document.Tokens.Tokens.Where(token => token.Kind == TokenKind.Scalar && token.Start.Line != token.End.Line)];
        var low = 0;
        var high = _spanning.Count - 1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            var token = _spanning[middle];
            if (offset < token.Start.Index)
            {
                high = middle - 1;
            }
            else if (offset >= token.End.Index)
            {
                low = middle + 1;
            }
            else
            {
                return token;
            }
        }

        return null;
    }

    /// <summary>
    ///     Gives the edits that fix a place inside a multi-line scalar without changing its value.
    /// </summary>
    /// <param name="scalar">The scalar that contains the place. Must not be <see langword="null"/>.</param>
    /// <param name="edits">The edits that the rule wants to make. Must not be <see langword="null"/>.</param>
    /// <param name="appended">The text that a rewrite of the scalar is followed by, when the edits add it to the document.</param>
    /// <returns>
    ///     <paramref name="edits"/> when they keep the value of every scalar; otherwise the edits that rewrite the
    ///     scalar, which are empty when the scalar cannot be rewritten.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public IReadOnlyList<TextEdit> Fix(SourceToken scalar, IReadOnlyList<TextEdit> edits, string appended = "")
    {
        ArgumentNullException.ThrowIfNull(scalar);
        ArgumentNullException.ThrowIfNull(edits);

        if (KeepsValues(edits))
        {
            return edits;
        }

        if (!_rewrites.TryGetValue(scalar.Start.Index, out var rewrite))
        {
            _planner ??= new LineWrapPlanner(_document, _context.MaxLineLength, static _ => false, _context.NewLine);
            rewrite = _planner.PlanScalarRewrite(scalar);
            _rewrites[scalar.Start.Index] = rewrite;
        }

        // The text that the rewrite is followed by goes with the last edit, which ends the scalar
        if (appended.Length == 0 || rewrite.Count == 0)
        {
            return rewrite;
        }

        var last = rewrite[^1];
        return [.. rewrite.Take(rewrite.Count - 1), new TextEdit(last.Start, last.Length, last.Replacement + appended)];
    }

    /// <summary>
    ///     Determines whether applying edits leaves the value of every scalar of the document as it is.
    /// </summary>
    /// <param name="edits">The edits.</param>
    /// <returns><see langword="true"/> when the edited text has the same scalar values.</returns>
    private bool KeepsValues(IReadOnlyList<TextEdit> edits)
    {
        _values ??= ValuesOf(_document.Text);
        var text = _document.Text;
        foreach (var edit in edits.OrderByDescending(e => e.Start))
        {
            text = text[..edit.Start] + edit.Replacement + text[edit.End..];
        }

        var after = ValuesOf(text);
        return _values is not null && after is not null && _values.SequenceEqual(after, StringComparer.Ordinal);
    }

    /// <summary>
    ///     Reads the values of the scalars of a text in document order.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The values; <see langword="null"/> when the text does not parse.</returns>
    private static List<string>? ValuesOf(string text)
    {
        var values = new List<string>();
        try
        {
            using var reader = new StringReader(text);
            var parser = new Parser(reader);
            while (parser.MoveNext())
            {
                if (parser.Current is Scalar scalar)
                {
                    values.Add(scalar.Value);
                }
            }
        }
        catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
        {
            return null;
        }

        return values;
    }
}
