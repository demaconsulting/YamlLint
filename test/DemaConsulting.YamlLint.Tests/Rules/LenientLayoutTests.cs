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

using System.Diagnostics;
using System.Text;
using DemaConsulting.YamlLint.Rules;
using SharpYaml.Events;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="LenientLayout"/>, the single pass that plans the spaces of <see cref="RelaxedText"/>,
///     and for the work that the relaxation does on large and hostile texts.
/// </summary>
/// <remarks>
///     The plan is read as the offsets where spaces go and how many. The bound tests build texts of about one megabyte
///     whose every line is a place to relax and check that reading them takes a few seconds at most, which a design that
///     parsed the text again for every place could not do, and that the number of spaces stays within the budget.
/// </remarks>
public class LenientLayoutTests
{
    /// <summary>
    ///     The factor of the time that a well-formed text of the same size takes, which a text of about one megabyte that is
    ///     relaxed may take to plan and read. The time of the well-formed text follows the speed of the machine, so the bound
    ///     holds on a slow one; a design that parsed the text again for every place takes thousands of times as long.
    /// </summary>
    private const int BoundFactor = 50;

    /// <summary>
    ///     Measures the time that reading a well-formed text of about one megabyte takes, as the best of three reads.
    /// </summary>
    /// <returns>The time to read the text.</returns>
    private static TimeSpan Baseline()
    {
        var text = Megabyte(i => $"k{i}: value {i}\n");
        var best = TimeSpan.MaxValue;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var watch = Stopwatch.StartNew();
            Assert.Null(ParsedEvents.Read(text).Failure);
            watch.Stop();
            best = watch.Elapsed < best ? watch.Elapsed : best;
        }

        return best;
    }

    /// <summary>
    ///     Gets the most time that a relaxed text of about one megabyte may take.
    /// </summary>
    /// <returns>The factor times the baseline, and two seconds for the jitter of a busy machine.</returns>
    private static TimeSpan Limit() => (BoundFactor * Baseline()) + TimeSpan.FromSeconds(2);

    /// <summary>
    ///     Builds a text of about a megabyte by repeating a unit.
    /// </summary>
    /// <param name="unit">Gives the unit of a number.</param>
    /// <param name="head">The text before the units.</param>
    /// <param name="tail">The text after the units.</param>
    /// <returns>The text.</returns>
    private static string Megabyte(Func<int, string> unit, string head = "", string tail = "")
    {
        var builder = new StringBuilder(head);
        var number = 0;
        while (builder.Length < 1024 * 1024)
        {
            builder.Append(unit(number++));
        }

        return builder.Append(tail).ToString();
    }

    /// <summary>
    ///     Gets the total of the spaces of a plan.
    /// </summary>
    /// <param name="plan">The plan.</param>
    /// <returns>The sum of the counts.</returns>
    private static long Total(List<(int Offset, int Count)> plan) => plan.Sum(item => (long)item.Count);

    /// <summary>
    ///     Validates the places that the plan finds in flow collections.
    /// </summary>
    [Fact]
    public void LenientLayout_Plan_FlowCollectionLines_AreIndentedToTheColumnOfTheCollection()
    {
        // Arrange: a closing bracket, a quoted scalar, a nested collection, and a plain scalar at the start of a line
        const string text = "key: [\n\"a\",\n[1],\nplain,\n]\nnext: 1\n";

        // Act: plan it
        var plan = LenientLayout.Plan(text);

        // Assert: the closer, the quote, and the comma-free scalar get the column of the collection (5 minus 0), the nested
        // collection one space, and the plain scalar nothing
        Assert.Equal(
            [(text.IndexOf("\"a\"", StringComparison.Ordinal), 5), (text.IndexOf("[1]", StringComparison.Ordinal), 1), (text.IndexOf("]\nnext", StringComparison.Ordinal), 5)],
            plan);
    }

    /// <summary>
    ///     Validates that the continuation lines of quoted scalars get what the readers before SharpYaml needed.
    /// </summary>
    [Fact]
    public void LenientLayout_Plan_QuotedContinuations_SingleToTheQuoteAndDoubleOnePerTab()
    {
        // Arrange: a single-quoted scalar and a double-quoted scalar with a tab, each continued at the start of a line
        const string text = "a: 'x\ny'\nb: \"x\n\ty\"\n";

        // Act: plan it
        var plan = LenientLayout.Plan(text);

        // Assert: three spaces to reach the opening quote of the first, and one for the tab of the second
        Assert.Equal([(text.IndexOf("y'", StringComparison.Ordinal), 3), (text.IndexOf("\ty", StringComparison.Ordinal), 1)], plan);
    }

    /// <summary>
    ///     Validates the places that are not a line start: the comment after a brace or a single quote, and the colon of
    ///     an alias key.
    /// </summary>
    [Fact]
    public void LenientLayout_Plan_MidLinePlaces_AreCommentsAfterBraceAndSingleQuoteAndAliasKeyColons()
    {
        // Arrange: comments glued to a brace, a single quote, a bracket and a double quote, and an alias key
        const string text = "a: {b: 1}# c\nd: 'e'# c\nf: [g]# c\nh: \"i\"# c\nj: &k 1\n*k: 2\n";

        // Act: plan it
        var plan = LenientLayout.Plan(text);

        // Assert: one space after the brace and after the single quote, one before the colon of the alias, and none
        // for the others, which are errors for the readers before SharpYaml too
        Assert.Equal(
            [(text.IndexOf("# c\nd", StringComparison.Ordinal), 1), (text.IndexOf("# c\nf", StringComparison.Ordinal), 1), (text.IndexOf(": 2", StringComparison.Ordinal), 1)],
            plan);
    }

    /// <summary>
    ///     Validates that text that only looks like a place is left alone: block scalar bodies, comments, plain scalars,
    ///     and plain scalar continuations.
    /// </summary>
    [Theory]
    [InlineData("run: |\n  if [[ -f x ]]; then echo [a,\n  'b\n  fi\nnext: 1\n")]
    [InlineData("a: foo [bar\nb: 'it''s'\nc: {d: 1}\n")]
    [InlineData("a: 1 # [x,\n# [y,\nb: 2\n")]
    [InlineData("a: foo\n  [bar\n  'baz\nb: 1\n")]
    [InlineData("a: >\n  {x,\n  y}\nb: 1\n")]
    [InlineData("- |\n  [x,\n- k: |\n    [y,\n  z: 1\n")]
    [InlineData("a: [1, 2] # [x\nb: \"y\" # '\n")]
    public void LenientLayout_Plan_LookAlikes_PlansNothing(string text) =>
        Assert.Empty(LenientLayout.Plan(text));

    /// <summary>
    ///     Validates that a block scalar ends where the indentation says, so the flow collection after it is found.
    /// </summary>
    [Fact]
    public void LenientLayout_Plan_FlowAfterBlockScalar_IsFound()
    {
        // Arrange: a block scalar with brackets, then a flow collection at the end of the block
        const string text = "a: |\n  [x,\nb: [\n]\n";

        // Act and assert: the closing bracket of the second key is planned
        Assert.Equal([(text.LastIndexOf(']'), 3)], LenientLayout.Plan(text));
    }

    /// <summary>
    ///     Validates which characters of a tag are planned for replacement: an exclamation mark after the secondary handle,
    ///     a bracket in a tag without a handle, and a comma that is not the last character, and nothing in a tag of a named
    ///     handle or for a comma that ends the tag.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="offsets">The offsets of the characters that are planned.</param>
    [Theory]
    [InlineData("a: !!m,ap x\n", new[] { 6 })]
    [InlineData("a: !!m!ap x\n", new[] { 6 })]
    [InlineData("a: !! x\n", new[] { 4 })]
    [InlineData("a: !a[ x\n", new[] { 5 })]
    [InlineData("a: !a]b,c x\n", new[] { 5, 7 })]
    [InlineData("a: !!a[b x\n", new int[0])]
    [InlineData("a: !h!a,b x\n", new int[0])]
    [InlineData("a: !a, x\n", new int[0])]
    [InlineData("a: x !b,c\n", new int[0])]
    [InlineData("a: \"!b,c\"\n", new int[0])]
    public void LenientLayout_Plan_TagCharacters_AreReplacedWhereTheFormerReaderAcceptedThem(string text, int[] offsets)
    {
        // Arrange and act: plan the text
        LenientLayout.Plan(text, out var replaced);

        // Assert: the planned characters are the ones that the former reader accepted
        Assert.Equal(offsets, replaced);
    }

    /// <summary>
    ///     Validates that the plan of a text with a thousand lines of every kind is made at once and agrees with what
    ///     the reader needs: the copy is read without a failure and every mark maps back.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_ManySitesOfEveryKind_AreAllRelaxedAndMapBack()
    {
        // Arrange: a thousand blocks that each need all the places
        var text = string.Concat(Enumerable.Range(0, 1000).Select(i =>
            $"k{i}:\n  a: [\n    1,\n  ]\n  b: 'x\n y'\n  c: {{d: 1}}# z\n  e: \"p\n\t\t\tq\"\n"));

        // Act: read it
        var parsed = ParsedEvents.Read(text);
        var scalars = parsed.Events.OfType<Scalar>().ToList();

        // Assert: no failure, and every scalar that starts with a letter or a digit is at the character that it names
        Assert.Null(parsed.Failure);
        Assert.True(parsed.Relaxed.IsRelaxed);
        foreach (var scalar in scalars.Where(s => s.Style == SharpYaml.ScalarStyle.Plain && s.Value.Length > 0))
        {
            var start = parsed.Relaxed.ToOriginal(scalar.Start);
            Assert.Equal(scalar.Value[0], text[start.Index]);
        }
    }

    /// <summary>
    ///     Validates that every relaxed place of a text with CRLF line endings maps back to the line and the column of the
    ///     text.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_CrlfText_MapsMarksToTheLinesOfTheText()
    {
        // Arrange: a flow sequence closed at the start of a line and a continued single-quoted scalar, with CRLF
        const string text = "key: [\r\n  1,\r\n]\r\nnext: 'a\r\nb'\r\nlast: 3\r\n";

        // Act: read it
        var parsed = ParsedEvents.Read(text);
        var marks = parsed.Events.OfType<Scalar>().Select(s => parsed.Relaxed.ToOriginal(s.Start)).Select(m => (m.Line, m.Column)).ToList();

        // Assert: accepted, and the scalars are where they are written
        Assert.Null(parsed.Failure);
        Assert.Equal([(0, 0), (1, 2), (3, 0), (3, 6), (5, 0), (5, 6)], marks);
    }

    /// <summary>
    ///     Validates that a character outside the Basic Multilingual Plane and a byte order mark do not move the marks:
    ///     the offsets count UTF-16 units and the columns follow them, as the reader counts.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_AstralCharactersAndByteOrderMark_KeepMarksOnTheirCharacters()
    {
        // Arrange: a quoted scalar with an astral character before a place to relax, and a mark of order at the start
        var emoji = char.ConvertFromUtf32(0x1F600);
        var text = $"\uFEFFa: \"{emoji}\" # c\nb: [\n\"{emoji}\",\n  x\n]\nc: 1\n";

        // Act: read it
        var parsed = ParsedEvents.Read(text);

        // Assert: accepted, and each scalar that starts with a plain letter or a quote is at that character
        Assert.Null(parsed.Failure);
        foreach (var scalar in parsed.Events.OfType<Scalar>().Where(s => s.Value.Length > 0))
        {
            var start = parsed.Relaxed.ToOriginal(scalar.Start);
            Assert.True(
                text[start.Index] == scalar.Value[0] || text[start.Index] == '"',
                $"The scalar '{scalar.Value}' is at offset {start.Index}.");
        }
    }

    /// <summary>
    ///     Validates the bound of the work: a text of a megabyte in which every line of one flow collection is a place is
    ///     read in a few seconds, and the spaces stay within the budget.
    /// </summary>
    [Fact]
    public void LenientLayout_Plan_OneFlowCollectionOfAMegabyteOfLines_IsLinearAndWithinTheBudget()
    {
        // Arrange: one flow collection whose every line is a quoted scalar at column 0
        var text = Megabyte(_ => "\"x\",\n", "k: [\n", "]\n");

        // Act: plan and read it, timed
        var limit = Limit();
        var watch = Stopwatch.StartNew();
        var plan = LenientLayout.Plan(text);
        var parsed = ParsedEvents.Read(text);
        watch.Stop();

        // Assert: no failure, one place for each line, the budget kept, and the time
        Assert.Null(parsed.Failure);
        Assert.True(plan.Count > 100_000);
        Assert.True(Total(plan) <= ((long)LenientLayout.BudgetPerCharacter * text.Length) + LenientLayout.BudgetBase);
        Assert.True(watch.Elapsed < limit, $"Reading took {watch.Elapsed}, the limit is {limit}.");
    }

    /// <summary>
    ///     Validates the bound of the work for texts that have a place in each of very many collections and scalars,
    ///     the shape that made a design with one parse for each place take minutes.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_ManySeparatePlacesInAMegabyte_FinishesInAFewSeconds()
    {
        // Arrange: separate flow collections, continued quoted scalars, glued comments, and alias keys
        var texts = new[]
        {
            Megabyte(i => $"k{i}: [\n\"x\",\n]\n"),
            Megabyte(i => $"k{i}: 'a\nb'\n"),
            Megabyte(i => $"k{i}: \"a\n\tb\"\n"),
            Megabyte(i => $"k{i}: {{a: 1}}# c\n"),
            Megabyte(i => $"*a: {i}\n", "x: &a 1\n"),
            Megabyte(i => $"? [a{i},\n b]\n: v\n"),
        };

        // Act: read each, timed one by one
        var limit = Limit();
        var failures = new List<Exception?>();
        var slowest = TimeSpan.Zero;
        foreach (var text in texts)
        {
            var watch = Stopwatch.StartNew();
            failures.Add(ParsedEvents.Read(text).Failure);
            watch.Stop();
            slowest = watch.Elapsed > slowest ? watch.Elapsed : slowest;
        }

        // Assert: every text is accepted, and none takes more than the limit
        Assert.All(failures, Assert.Null);
        Assert.True(slowest < limit, $"Reading took {slowest}, the limit is {limit}.");
    }

    /// <summary>
    ///     Validates the hostile text of the review: sixty kilobytes with ten thousand lines to relax was read in about
    ///     a minute by a design that rebuilt the text for each of them.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_TenThousandOffendingFlowLines_FinishesInMilliseconds()
    {
        // Arrange: ten thousand closing brackets and quoted scalars at column 0 in one flow collection
        var text = "k: [\n" + string.Concat(Enumerable.Repeat("\"x\",\n", 10_000)) + "]\n";

        // Act: read it, timed
        var watch = Stopwatch.StartNew();
        var parsed = ParsedEvents.Read(text);
        watch.Stop();

        // Assert: accepted in well under the limit
        Assert.Null(parsed.Failure);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"Reading took {watch.Elapsed}.");
    }

    /// <summary>
    ///     Validates that a line that is indented far beyond the budget is left to fail, not to grow without bound.
    /// </summary>
    [Fact]
    public void LenientLayout_Plan_FlowCollectionStartingFarRight_IsCappedPerLine()
    {
        // Arrange: a flow collection that starts at column 5,000, and a closer at column 0
        var text = "k: " + new string(' ', 5000) + "[\n]\n";

        // Act and assert: the closer gets at most the cap
        Assert.Equal([(text.LastIndexOf(']'), LenientLayout.MaxSpacesPerLine)], LenientLayout.Plan(text));
    }
}
