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

namespace DemaConsulting.YamlLint.Tests.FileSelection;

/// <summary>
///     Unit tests for <see cref="IgnorePatternSet"/>: the gitignore pattern grammar and matching.
/// </summary>
/// <remarks>
///     Each theory row is one pattern block (lines separated by line feeds), one path, whether the path is a
///     directory, and whether the path is expected to be ignored. The theories are grouped by the aspect of
///     the grammar that they exercise.
/// </remarks>
public class IgnorePatternSetTests
{
    /// <summary>
    ///     Validates the line grammar: blank lines, comments, escaped first characters, trailing spaces, and
    ///     line endings.
    /// </summary>
    /// <param name="block">The pattern block.</param>
    /// <param name="path">The path to test.</param>
    /// <param name="expected">Whether the path is expected to be ignored.</param>
    [Theory]
    [InlineData("", "a.yaml", false)]
    [InlineData("\n\n  \n", "a.yaml", false)]
    [InlineData("# a comment", "# a comment", false)]
    [InlineData("# foo\nfoo", "foo", true)]
    [InlineData("\\#file", "#file", true)]
    [InlineData("\\#file", "file", false)]
    [InlineData("\\!file", "!file", true)]
    [InlineData("!file", "file", false)]
    [InlineData("foo   ", "foo", true)]
    [InlineData("foo\\ ", "foo ", true)]
    [InlineData("foo\\ ", "foo", false)]
    [InlineData("  foo", "foo", false)]
    [InlineData("  foo", "  foo", true)]
    [InlineData("foo\r\nbar\r\n", "bar", true)]
    [InlineData("foo\r\nbar\r\n", "foo", true)]
    [InlineData("/", "a", false)]
    [InlineData("!", "a", false)]
    [InlineData("foo//bar", "foo/bar", true)]
    public void IgnorePatternSet_IsIgnored_Syntax_MatchesExpected(string block, string path, bool expected)
    {
        // Arrange: parse the pattern block in its plain form
        var set = IgnorePatternSet.Parse(block);

        // Act: test the path as a file
        var ignored = set.IsIgnored(path);

        // Assert: the grammar decides
        Assert.Equal(expected, ignored);
    }

    /// <summary>
    ///     Validates negation: the last matching pattern decides, including re-inclusion below an ignored
    ///     directory.
    /// </summary>
    /// <param name="block">The pattern block.</param>
    /// <param name="path">The path to test.</param>
    /// <param name="expected">Whether the path is expected to be ignored.</param>
    [Theory]
    [InlineData("*.yaml\n!keep.yaml", "keep.yaml", false)]
    [InlineData("*.yaml\n!keep.yaml", "other.yaml", true)]
    [InlineData("*.yaml\n!keep.yaml", "sub/keep.yaml", false)]
    [InlineData("!keep.yaml\n*.yaml", "keep.yaml", true)]
    [InlineData("*.yaml\n!keep.yaml\nkeep.yaml", "keep.yaml", true)]
    [InlineData("/bin/\n!/bin/*.lint-me-anyway.yaml", "bin/x.lint-me-anyway.yaml", false)]
    [InlineData("/bin/\n!/bin/*.lint-me-anyway.yaml", "bin/x.yaml", true)]
    [InlineData("/bin/\n!/bin/*.lint-me-anyway.yaml", "bin/sub/x.lint-me-anyway.yaml", true)]
    [InlineData("docs/\n!docs/keep.yaml", "docs/keep.yaml", false)]
    [InlineData("docs/\n!docs/keep.yaml", "docs/other.yaml", true)]
    [InlineData("!foo", "foo", false)]
    public void IgnorePatternSet_IsIgnored_Negation_LastMatchingPatternDecides(string block, string path, bool expected)
    {
        // Arrange: parse the patterns in list form, one element per line
        var set = IgnorePatternSet.Parse(block.Split('\n'));

        // Act: test the path as a file
        var ignored = set.IsIgnored(path);

        // Assert: the last matching pattern decides
        Assert.Equal(expected, ignored);
    }

    /// <summary>
    ///     Validates anchoring: a slash at the start or in the middle anchors a pattern to the root, while a
    ///     pattern without one is matched at any depth.
    /// </summary>
    /// <param name="block">The pattern block.</param>
    /// <param name="path">The path to test.</param>
    /// <param name="expected">Whether the path is expected to be ignored.</param>
    [Theory]
    [InlineData("foo", "foo", true)]
    [InlineData("foo", "a/foo", true)]
    [InlineData("foo", "a/b/foo", true)]
    [InlineData("foo", "foobar", false)]
    [InlineData("/foo", "foo", true)]
    [InlineData("/foo", "a/foo", false)]
    [InlineData("a/foo", "a/foo", true)]
    [InlineData("a/foo", "b/a/foo", false)]
    [InlineData("a/foo", "foo", false)]
    [InlineData("a/b", "a/b/c.yaml", true)]
    [InlineData("a/b", "x/a/b/c.yaml", false)]
    [InlineData("foo", "./foo", true)]
    [InlineData("foo", "", false)]
    public void IgnorePatternSet_IsIgnored_Anchoring_MatchesExpected(string block, string path, bool expected)
    {
        // Arrange: parse the pattern block followed by a comment line
        var set = IgnorePatternSet.Parse(block + "\n# a trailing comment");

        // Act: test the path explicitly as a file
        var ignored = set.IsIgnored(path, isDirectory: false);

        // Assert: anchoring decides where the pattern applies
        Assert.Equal(expected, ignored);
    }

    /// <summary>
    ///     Validates directory handling: a trailing slash restricts a pattern to directories, and a pattern
    ///     that matches a directory also covers everything below it.
    /// </summary>
    /// <param name="block">The pattern block.</param>
    /// <param name="path">The path to test.</param>
    /// <param name="isDirectory">Whether the path is a directory.</param>
    /// <param name="expected">Whether the path is expected to be ignored.</param>
    [Theory]
    [InlineData("foo/", "foo", false, false)]
    [InlineData("foo/", "foo", true, true)]
    [InlineData("foo/", "foo/", false, true)]
    [InlineData("foo/", "foo/x", false, true)]
    [InlineData("foo/", "x/foo/y/z", false, true)]
    [InlineData("foo/", "x/foo", true, true)]
    [InlineData("foo/", "x/foo", false, false)]
    [InlineData("/build/", "build/out.yaml", false, true)]
    [InlineData("/build/", "src/build/out.yaml", false, false)]
    [InlineData("build/", "src/build/out.yaml", false, true)]
    [InlineData("a/b/", "a/b", true, true)]
    [InlineData("a/b/", "a/b", false, false)]
    [InlineData("a/b/", "a/b/c.yaml", false, true)]
    [InlineData("node_modules", "src/node_modules/x/y.yaml", false, true)]
    [InlineData("*.d/", "x.d/y.yaml", false, true)]
    [InlineData("*.d/", "x.d", false, false)]
    public void IgnorePatternSet_IsIgnored_Directories_TrailingSlashAndParents(
        string block, string path, bool isDirectory, bool expected)
    {
        // Arrange: parse the pattern block
        var set = IgnorePatternSet.Parse(block);

        // Act: test the path
        var ignored = set.IsIgnored(path, isDirectory);

        // Assert: directory-only patterns need a directory, and parents cover their children
        Assert.Equal(expected, ignored);
    }

    /// <summary>
    ///     Validates the wildcards <c>*</c>, <c>?</c>, and <c>**</c>.
    /// </summary>
    /// <param name="block">The pattern block.</param>
    /// <param name="path">The path to test.</param>
    /// <param name="expected">Whether the path is expected to be ignored.</param>
    [Theory]
    [InlineData("*.yaml", "a.yaml", true)]
    [InlineData("*.yaml", "dir/a.yaml", true)]
    [InlineData("*.yaml", ".hidden.yaml", true)]
    [InlineData("*.yaml", "a.yml", false)]
    [InlineData("a*", "abc", true)]
    [InlineData("a*", "a", true)]
    [InlineData("a*", "ba", false)]
    [InlineData("*b*", "abc", true)]
    [InlineData("a*b*c", "aXbYc", true)]
    [InlineData("a*b*c", "aXbY", false)]
    [InlineData("?.yaml", "a.yaml", true)]
    [InlineData("?.yaml", "ab.yaml", false)]
    [InlineData("?.yaml", ".yaml", false)]
    [InlineData("a?b", "a/b", false)]
    [InlineData("a/*.yaml", "a/b.yaml", true)]
    [InlineData("a/*.yaml", "a/b/c.yaml", false)]
    [InlineData("a/*/c.yaml", "a/x/c.yaml", true)]
    [InlineData("a/*/c.yaml", "a/c.yaml", false)]
    [InlineData("a**b", "a_long_b", true)]
    [InlineData("a**b", "a/b", false)]
    [InlineData("**.yaml", "d/x.yaml", true)]
    [InlineData("**", "anything/at/all", true)]
    [InlineData("**/foo", "foo", true)]
    [InlineData("**/foo", "a/foo", true)]
    [InlineData("**/foo", "a/b/foo", true)]
    [InlineData("**/foo", "a/b/foo/c", true)]
    [InlineData("**/foo", "a/b/bar", false)]
    [InlineData("foo/**", "foo/a", true)]
    [InlineData("foo/**", "foo/a/b", true)]
    [InlineData("foo/**", "foo", false)]
    [InlineData("foo/**", "x/foo/a", false)]
    [InlineData("a/**/b", "a/b", true)]
    [InlineData("a/**/b", "a/x/b", true)]
    [InlineData("a/**/b", "a/x/y/b", true)]
    [InlineData("a/**/b", "a/xb", false)]
    [InlineData("a/**/b", "z/a/b", false)]
    [InlineData("/**/foo", "foo", true)]
    [InlineData("/**/foo", "a/foo", true)]
    [InlineData("a/**/**/b", "a/x/y/b", true)]
    [InlineData("Foo", "foo", false)]
    [InlineData("Foo", "Foo", true)]
    [InlineData("caf?", "caf\u00e9", true)]
    [InlineData("a?", "a\U0001F600", true)]
    [InlineData("a?", "a\U0001F600b", false)]
    public void IgnorePatternSet_IsIgnored_Wildcards_MatchExpected(string block, string path, bool expected)
    {
        // Arrange: parse the pattern block with Windows line endings
        var set = IgnorePatternSet.Parse(block.Replace("\n", "\r\n", StringComparison.Ordinal));

        // Act: test the path as a file
        var ignored = set.IsIgnored(path);

        // Assert: wildcards respect segment boundaries and case
        Assert.Equal(expected, ignored);
    }

    /// <summary>
    ///     Validates character classes: lists, ranges, negation, POSIX names, escapes, and unterminated
    ///     brackets.
    /// </summary>
    /// <param name="block">The pattern block.</param>
    /// <param name="path">The path to test.</param>
    /// <param name="expected">Whether the path is expected to be ignored.</param>
    [Theory]
    [InlineData("[ab].yaml", "a.yaml", true)]
    [InlineData("[ab].yaml", "b.yaml", true)]
    [InlineData("[ab].yaml", "c.yaml", false)]
    [InlineData("[a-c]x", "bx", true)]
    [InlineData("[a-c]x", "dx", false)]
    [InlineData("[a-cx-z]x", "yx", true)]
    [InlineData("[!a]x", "bx", true)]
    [InlineData("[!a]x", "ax", false)]
    [InlineData("[^a]x", "bx", true)]
    [InlineData("[^a]x", "ax", false)]
    [InlineData("[]]x", "]x", true)]
    [InlineData("[]]x", "ax", false)]
    [InlineData("[!]]x", "ax", true)]
    [InlineData("[!]]x", "]x", false)]
    [InlineData("[a-]x", "-x", true)]
    [InlineData("[[:digit:]]x", "1x", true)]
    [InlineData("[[:digit:]]x", "ax", false)]
    [InlineData("[[:alpha:]_]x", "_x", true)]
    [InlineData("[[:upper:]]x", "ax", false)]
    [InlineData("[[:upper:]]x", "Ax", true)]
    [InlineData("[[:bogus:]]x", "ax", false)]
    [InlineData("[a\\]]b", "ab", true)]
    [InlineData("[a\\]]b", "]b", true)]
    [InlineData("[a\\]]b", "cb", false)]
    [InlineData("[z-a]x", "ax", false)]
    [InlineData("[a", "[a", true)]
    [InlineData("[a", "a", false)]
    [InlineData("a[", "a[", true)]
    [InlineData("[]", "[]", true)]
    public void IgnorePatternSet_IsIgnored_CharacterClasses_MatchExpected(string block, string path, bool expected)
    {
        // Arrange: parse the pattern block after a comment line
        var set = IgnorePatternSet.Parse("# the patterns follow\n" + block);

        // Act: test the path as a file, and confirm that stating the file kind explicitly changes nothing
        var ignored = set.IsIgnored(path);
        Assert.Equal(ignored, set.IsIgnored(path, isDirectory: false));

        // Assert: classes match one character; an unterminated bracket is ordinary
        Assert.Equal(expected, ignored);
    }

    /// <summary>
    ///     Validates that a backslash makes the next character ordinary.
    /// </summary>
    /// <param name="block">The pattern block.</param>
    /// <param name="path">The path to test.</param>
    /// <param name="expected">Whether the path is expected to be ignored.</param>
    [Theory]
    [InlineData("\\*.yaml", "*.yaml", true)]
    [InlineData("\\*.yaml", "a.yaml", false)]
    [InlineData("a\\?b", "a?b", true)]
    [InlineData("a\\?b", "axb", false)]
    [InlineData("a\\[b", "a[b", true)]
    [InlineData("\\\\foo", "\\foo", true)]
    [InlineData("foo\\", "foo\\", true)]
    public void IgnorePatternSet_IsIgnored_Escapes_MakeNextCharacterOrdinary(string block, string path, bool expected)
    {
        // Arrange: parse the pattern block after a blank line
        var set = IgnorePatternSet.Parse("\n" + block);

        // Act: test the path as a file
        var ignored = set.IsIgnored(path, false);

        // Assert: escaped characters match only themselves
        Assert.Equal(expected, ignored);
    }

    /// <summary>
    ///     Validates that the empty set ignores nothing and reports that it is empty.
    /// </summary>
    [Fact]
    public void IgnorePatternSet_Empty_IgnoresNothing()
    {
        // Arrange: the empty set
        var set = IgnorePatternSet.Empty;

        // Act: test a path and read the properties
        var ignored = set.IsIgnored("a/b.yaml");

        // Assert: nothing is ignored and the set is empty
        Assert.False(ignored);
        Assert.True(set.IsEmpty);
        Assert.Empty(set.Patterns);
        Assert.False(set.HasNegation);
    }

    /// <summary>
    ///     Validates that blank lines and comments do not count as patterns, so a block of them is empty.
    /// </summary>
    [Fact]
    public void IgnorePatternSet_Parse_OnlyBlankAndComments_IsEmpty()
    {
        // Arrange: a block without patterns
        const string block = "\n# comment\n   \n";

        // Act: parse the block
        var set = IgnorePatternSet.Parse(block);

        // Assert: the set is empty
        Assert.True(set.IsEmpty);
    }

    /// <summary>
    ///     Validates that the patterns are kept in order, without blank lines, comments, and unescaped
    ///     trailing spaces.
    /// </summary>
    [Fact]
    public void IgnorePatternSet_Patterns_ListsEffectiveLinesInOrder()
    {
        // Arrange: a block with a comment, a blank line, trailing spaces, and an escaped trailing space
        const string block = "# top\n*.tmp  \n\n!keep.tmp\nname\\ ";

        // Act: parse the block
        var set = IgnorePatternSet.Parse(block);

        // Assert: only the effective lines remain, in order
        Assert.Equal(["*.tmp", "!keep.tmp", "name\\ "], set.Patterns);
        Assert.False(set.IsEmpty);
    }

    /// <summary>
    ///     Validates that parsing a list gives the same behavior as parsing the same lines as a block.
    /// </summary>
    [Fact]
    public void IgnorePatternSet_Parse_ListAndBlock_BehaveTheSame()
    {
        // Arrange: the same patterns as a list (one element holding two lines) and as a block
        string[] list = ["/bin/", "!/bin/keep.yaml\n*.tmp"];
        const string block = "/bin/\n!/bin/keep.yaml\n*.tmp";
        string[] paths = ["bin/a.yaml", "bin/keep.yaml", "x/y.tmp", "z.yaml"];

        // Act: parse both forms
        var fromList = IgnorePatternSet.Parse(list);
        var fromBlock = IgnorePatternSet.Parse(block);

        // Assert: patterns and decisions are identical
        Assert.Equal(fromBlock.Patterns, fromList.Patterns);
        Assert.Equal(paths.Select(p => fromBlock.IsIgnored(p)), paths.Select(p => fromList.IsIgnored(p)));
    }

    /// <summary>
    ///     Validates that only a set with a negation pattern reports a negation.
    /// </summary>
    [Fact]
    public void IgnorePatternSet_HasNegation_ReflectsNegationPatterns()
    {
        // Arrange: a set without and a set with a negation
        var without = IgnorePatternSet.Parse("*.tmp\nbuild/");
        var with = IgnorePatternSet.Parse("*.tmp\n!keep.tmp");

        // Act and assert: only the second has one
        Assert.False(without.HasNegation);
        Assert.True(with.HasNegation);
    }

    /// <summary>
    ///     Validates that a trailing slash on the tested path marks a directory without the flag.
    /// </summary>
    [Fact]
    public void IgnorePatternSet_IsIgnored_TrailingSlashPath_IsTreatedAsDirectory()
    {
        // Arrange: a directory-only pattern
        var set = IgnorePatternSet.Parse("cache/");

        // Act: test the same name as a file, as a directory, and with a trailing slash
        var asFile = set.IsIgnored("a/cache");
        var asDirectory = set.IsIgnored("a/cache", true);
        var withSlash = set.IsIgnored("a/cache/");

        // Assert: only the directory forms match
        Assert.False(asFile);
        Assert.True(asDirectory);
        Assert.True(withSlash);
    }

    /// <summary>
    ///     Validates that a set can be used from many threads with the same decisions.
    /// </summary>
    [Fact]
    public void IgnorePatternSet_IsIgnored_ConcurrentUse_GivesSameDecisions()
    {
        // Arrange: a set with several kinds of pattern and a list of paths with their sequential decisions
        var set = IgnorePatternSet.Parse("*.tmp\n/bin/\n!/bin/keep.yaml\n**/gen/**");
        string[] paths = ["a.tmp", "bin/x.yaml", "bin/keep.yaml", "src/gen/a.yaml", "src/a.yaml"];
        var expected = paths.Select(p => set.IsIgnored(p)).ToArray();

        // Act: test all paths many times in parallel
        var results = Enumerable.Range(0, 200)
            .AsParallel()
            .Select(_ => paths.Select(p => set.IsIgnored(p)).ToArray())
            .ToList();

        // Assert: every run equals the sequential decisions
        Assert.All(results, r => Assert.Equal(expected, r));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void IgnorePatternSet_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a valid set
        var set = IgnorePatternSet.Empty;

        // Act and assert: each null argument throws
        Assert.Throws<ArgumentNullException>(() => IgnorePatternSet.Parse((string)null!));
        Assert.Throws<ArgumentNullException>(() => IgnorePatternSet.Parse((IEnumerable<string>)null!));
        Assert.Throws<ArgumentNullException>(() => IgnorePatternSet.Parse(new string[] { "a", null! }));
        Assert.Throws<ArgumentNullException>(() => set.IsIgnored(null!));
    }
}
