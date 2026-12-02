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

using DemaConsulting.YamlLint.Verify.Cli;
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify.Tests.Verification;

/// <summary>
///     Unit tests for <see cref="SuppressionSet"/> and <see cref="SuppressionEntry"/>.
/// </summary>
public class SuppressionSetTests
{
    /// <summary>
    ///     Creates a finding.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="line">The line.</param>
    /// <param name="config">The configuration name.</param>
    /// <param name="detail">The detail.</param>
    /// <returns>The finding.</returns>
    private static Finding Make(FindingKind kind = FindingKind.OursOnly, string rule = "colons", int line = 3, string config = "default", string detail = "d") =>
        new("/x/f.yaml", config, kind, rule, line, 1, detail);

    /// <summary>
    ///     Validates that a suppression with only a reason covers every failure.
    /// </summary>
    [Fact]
    public void SuppressionSet_Apply_ReasonOnly_CoversEveryFailure()
    {
        // Arrange: an entry without any narrowing field
        var set = SuppressionSet.Parse("""{ "suppressions": [ { "reason": "everything is intended" } ] }""", "s.json");

        // Act: apply it to a failure
        var applied = set.Apply(Make(), "a/f.yaml");

        // Assert: suppressed with the reason
        Assert.True(applied.IsSuppressed);
        Assert.False(applied.IsUnexpected);
        Assert.Equal("everything is intended", applied.SuppressionReason);
    }

    /// <summary>
    ///     Validates that an informational finding is never marked.
    /// </summary>
    [Fact]
    public void SuppressionSet_Apply_InformationalFinding_IsNeverMarked()
    {
        // Arrange: an entry that covers everything
        var set = SuppressionSet.Parse("""{ "suppressions": [ { "reason": "r" } ] }""", "s.json");

        // Act: apply it to an informational finding
        var applied = set.Apply(Make(FindingKind.MessageDiffers), "a/f.yaml");

        // Assert: unchanged, and the entry stays unused
        Assert.Null(applied.SuppressionReason);
        Assert.Single(set.Unused);
    }

    /// <summary>
    ///     Validates that each narrowing field must match.
    /// </summary>
    /// <param name="entry">The entry JSON.</param>
    /// <param name="covers">Whether the finding of the test is covered.</param>
    [Theory]
    [InlineData("""{ "kind": "ours-only", "reason": "r" }""", true)]
    [InlineData("""{ "kind": "theirs-only", "reason": "r" }""", false)]
    [InlineData("""{ "rule": "colons", "reason": "r" }""", true)]
    [InlineData("""{ "rule": "commas", "reason": "r" }""", false)]
    [InlineData("""{ "config": "DEFAULT", "reason": "r" }""", true)]
    [InlineData("""{ "config": "relaxed", "reason": "r" }""", false)]
    [InlineData("""{ "line": 3, "reason": "r" }""", true)]
    [InlineData("""{ "line": 4, "reason": "r" }""", false)]
    [InlineData("""{ "contains": "d", "reason": "r" }""", true)]
    [InlineData("""{ "contains": "other", "reason": "r" }""", false)]
    [InlineData("""{ "path": "a/*.yaml", "reason": "r" }""", true)]
    [InlineData("""{ "path": "**/f.yaml", "reason": "r" }""", true)]
    [InlineData("""{ "path": "b/**", "reason": "r" }""", false)]
    [InlineData("""{ "path": "a/{f,g}.yaml", "reason": "r" }""", true)]
    [InlineData("""{ "path": "**/{g,f}.{yml,yaml}", "reason": "r" }""", true)]
    [InlineData("""{ "path": "a/{g,h}.yaml", "reason": "r" }""", false)]
    [InlineData("""{ "path": "{b,a}/**", "reason": "r" }""", true)]
    [InlineData("""{ "kind": "ours-only", "rule": "colons", "line": 3, "path": "a/f.yaml", "reason": "r" }""", true)]
    [InlineData("""{ "kind": "ours-only", "rule": "colons", "line": 9, "path": "a/f.yaml", "reason": "r" }""", false)]
    public void SuppressionSet_Apply_Fields_NarrowTheMatch(string entry, bool covers)
    {
        // Arrange: a set with one entry
        var set = SuppressionSet.Parse($$"""{ "suppressions": [ {{entry}} ] }""", "s.json");

        // Act: apply it
        var applied = set.Apply(Make(), "a/f.yaml");

        // Assert: covered or not
        Assert.Equal(covers, applied.IsSuppressed);
    }

    /// <summary>
    ///     Validates that the first covering entry wins and only it counts as used.
    /// </summary>
    [Fact]
    public void SuppressionSet_Apply_TwoEntries_FirstWinsAndOthersStayUnused()
    {
        // Arrange: two entries that both cover the finding
        var set = SuppressionSet.Parse("""{ "suppressions": [ { "reason": "first" }, { "rule": "colons", "reason": "second" } ] }""", "s.json");

        // Act: apply
        var applied = set.Apply(Make(), "a/f.yaml");

        // Assert: the first reason, the second entry unused
        Assert.Equal("first", applied.SuppressionReason);
        Assert.Equal("second", Assert.Single(set.Unused).Reason);
        Assert.Equal(1, set.Entries[0].Uses);
    }

    /// <summary>
    ///     Validates that comments and trailing commas are allowed in the file.
    /// </summary>
    [Fact]
    public void SuppressionSet_Parse_CommentsAndTrailingCommas_AreAllowed()
    {
        // Arrange: JSON with a comment and a trailing comma
        const string json = """
            {
              // known difference
              "suppressions": [
                { "reason": "r", },
              ]
            }
            """;

        // Act: parse
        var set = SuppressionSet.Parse(json, "s.json");

        // Assert: one entry
        Assert.Single(set.Entries);
    }

    /// <summary>
    ///     Validates that a malformed file is rejected with a usage error that names the problem.
    /// </summary>
    /// <param name="json">The file content.</param>
    /// <param name="message">Text the message must contain.</param>
    [Theory]
    [InlineData("not json", "not valid JSON")]
    [InlineData("[]", "must be an object")]
    [InlineData("""{ "other": [] }""", "must be an object")]
    [InlineData("""{ "suppressions": {} }""", "must be an object")]
    [InlineData("""{ "suppressions": [ 5 ] }""", "must be an object")]
    [InlineData("""{ "suppressions": [ { "rule": "x" } ] }""", "'reason' is required")]
    [InlineData("""{ "suppressions": [ { "reason": " " } ] }""", "'reason' is required")]
    [InlineData("""{ "suppressions": [ { "reason": "r", "kind": "nope" } ] }""", "not a failure kind")]
    [InlineData("""{ "suppressions": [ { "reason": "r", "kind": "message-differs" } ] }""", "not a failure kind")]
    [InlineData("""{ "suppressions": [ { "reason": "r", "line": 0 } ] }""", "'line' must be")]
    [InlineData("""{ "suppressions": [ { "reason": "r", "line": "3" } ] }""", "'line' must be")]
    [InlineData("""{ "suppressions": [ { "reason": "r", "rule": 1 } ] }""", "'rule' must be a string")]
    [InlineData("""{ "suppressions": [ { "reason": "r", "color": "x" } ] }""", "unknown field 'color'")]
    [InlineData("""{ "suppressions": [ { "reason": "r", "path": "a/{f.yaml" } ] }""", "not balanced")]
    public void SuppressionSet_Parse_InvalidFile_ThrowsUsageException(string json, string message)
    {
        // Arrange and act: parse the invalid content
        var exception = Assert.Throws<UsageException>(() => SuppressionSet.Parse(json, "s.json"));

        // Assert: the message names the file and the problem
        Assert.Contains("s.json", exception.Message, StringComparison.Ordinal);
        Assert.Contains(message, exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a file is read from disk and a missing file is a usage error.
    /// </summary>
    [Fact]
    public void SuppressionSet_Load_FileOnDisk_IsReadAndMissingFileThrows()
    {
        // Arrange: a file with one entry
        using var directory = new TemporaryDirectory();
        var path = directory.WriteFile("s.json", """{ "suppressions": [ { "reason": "r" } ] }""");

        // Act: load it and a file that is not there
        var set = SuppressionSet.Load(path);
        var missing = Record.Exception(() => SuppressionSet.Load(directory.PathOf("none.json")));

        // Assert: one entry; the missing file is a usage error
        Assert.Single(set.Entries);
        Assert.IsType<UsageException>(missing);
    }

    /// <summary>
    ///     Validates that the empty set is empty and changes nothing.
    /// </summary>
    [Fact]
    public void SuppressionSet_Empty_IsEmptyAndLeavesFindingsAlone()
    {
        // Arrange and act: apply the empty set
        var applied = SuppressionSet.Empty.Apply(Make(), "a/f.yaml");

        // Assert: nothing changes
        Assert.True(SuppressionSet.Empty.IsEmpty);
        Assert.True(applied.IsUnexpected);
    }

    /// <summary>
    ///     Validates that the entry constructor rejects a blank reason.
    /// </summary>
    [Fact]
    public void SuppressionEntry_Constructor_BlankReason_Throws()
    {
        // Arrange, act and assert: a reason is required
        Assert.Throws<ArgumentException>(() => new SuppressionEntry(null, null, null, null, null, null, " "));
    }

    /// <summary>
    ///     Validates that finding kinds round-trip through their names and the failure kinds are the first group.
    /// </summary>
    [Fact]
    public void FindingKinds_NameAndTryParse_RoundTripForEveryKind()
    {
        // Arrange and act and assert: every kind has a unique name that parses back
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var kind in Enum.GetValues<FindingKind>())
        {
            Assert.True(names.Add(kind.Name()));
            Assert.True(FindingKinds.TryParse(kind.Name(), out var parsed));
            Assert.Equal(kind, parsed);
        }

        Assert.False(FindingKinds.TryParse("nonsense", out _));
        Assert.True(FindingKind.NotLintClean.IsFailure());
        Assert.False(FindingKind.MessageDiffers.IsFailure());
        Assert.False(FindingKind.PyYamlSkipped.IsFailure());
    }
}
