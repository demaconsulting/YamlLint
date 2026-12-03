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

using DemaConsulting.YamlLint.Verify.Checks;

namespace DemaConsulting.YamlLint.Verify.Tests.Checks;

/// <summary>
///     Unit tests for <see cref="YamlDataModel"/>.
/// </summary>
public class YamlDataModelTests
{
    /// <summary>
    ///     Loads a text that must be valid and returns its canonical form.
    /// </summary>
    /// <param name="text">The YAML text.</param>
    /// <returns>The canonical form.</returns>
    private static string Canon(string text)
    {
        var load = YamlDataModel.Load(text);
        Assert.True(load.Loaded, load.Error);
        return load.Canonical!;
    }

    /// <summary>
    ///     Validates that spellings that load to the same data have the same canonical form.
    /// </summary>
    /// <param name="left">One spelling.</param>
    /// <param name="right">The other spelling.</param>
    [Theory]
    [InlineData("a: yes", "a: true")]
    [InlineData("a: On", "a: true")]
    [InlineData("a: off", "a: false")]
    [InlineData("a: 010", "a: 8")]
    [InlineData("a: 0x1F", "a: 31")]
    [InlineData("a: 0b101", "a: 5")]
    [InlineData("a: 1_000", "a: 1000")]
    [InlineData("a: 1:30", "a: 90")]
    [InlineData("a: 1.0", "a: 1.00")]
    [InlineData("a: .INF", "a: .inf")]
    [InlineData("a: ~", "a: null")]
    [InlineData("a:", "a: null")]
    [InlineData("a: 'x'", "a: \"x\"")]
    [InlineData("a: x", "a: 'x'")]
    [InlineData("a: 8", "a: !!int '8'")]
    [InlineData("a: |\n  x\n", "a: \"x\\n\"")]
    [InlineData("a: [1, 2]", "a:\n  - 1\n  - 2")]
    [InlineData("a: {b: 1}", "a:\n  b: 1")]
    [InlineData("a: 1\nb: 2", "b: 2\na: 1")]
    [InlineData("a: 1\na: 2", "a: 2")]
    [InlineData("a: &x [1]\nb: *x", "a: &y [1]\nb: *y")]
    [InlineData("a: &x [1]\nb: *x", "a: [1]\nb: [1]")]
    [InlineData("# comment\na: 1 # trailing", "a: 1")]
    [InlineData("---\na: 1\n...\n", "a: 1")]
    public void YamlDataModel_Load_SameData_HasSameCanonicalForm(string left, string right)
    {
        // Arrange and act: load both spellings
        var first = Canon(left);
        var second = Canon(right);

        // Assert: the data is the same
        Assert.Equal(first, second);
    }

    /// <summary>
    ///     Validates the YAML 1.2 reading: the words and numbers that only YAML 1.1 reads as another type are text or
    ///     other numbers there, and the spellings that both schemas read alike have the same form.
    /// </summary>
    [Fact]
    public void YamlDataModel_Load_Yaml12_ResolvesWithTheCoreSchema()
    {
        // Arrange: loads of the same text under both schemas
        static string Yaml12(string text) => YamlDataModel.Load(text, yaml12: true).Canonical!;

        // Act and assert: yes is text and 010 is ten for YAML 1.2, and the shared spellings agree
        Assert.Multiple(
            () => Assert.NotEqual(Yaml12("a: yes"), Yaml12("a: true")),
            () => Assert.Equal(Yaml12("a: 'yes'"), Yaml12("a: yes")),
            () => Assert.NotEqual(Yaml12("a: 010"), Yaml12("a: 8")),
            () => Assert.Equal(Yaml12("a: 010"), Yaml12("a: 10")),
            () => Assert.Equal(Yaml12("a: 0o10"), Yaml12("a: 8")),
            () => Assert.Equal(Yaml12("a: 0x1F"), Yaml12("a: 31")),
            () => Assert.Equal(Yaml12("a: 1e3"), Yaml12("a: 1000.0")),
            () => Assert.Equal(Yaml12("a: .5"), Yaml12("a: 0.5")),
            () => Assert.Equal(Yaml12("a: True"), Yaml12("a: !!bool true")),
            () => Assert.Equal(Yaml12("a: ~"), Yaml12("a:")),
            () => Assert.Equal(Yaml12("a: 2001-01-01"), Yaml12("a: '2001-01-01'")),
            () => Assert.Equal(YamlDataModel.Load("a: true").Canonical, YamlDataModel.Load("a: True", yaml12: false).Canonical));
    }

    /// <summary>
    ///     Validates that texts that load to different data have different canonical forms.
    /// </summary>
    /// <param name="left">One text.</param>
    /// <param name="right">The other text.</param>
    [Theory]
    [InlineData("a: '8'", "a: 8")]
    [InlineData("a: 'yes'", "a: yes")]
    [InlineData("a: 'null'", "a: null")]
    [InlineData("a: 'true'", "a: true")]
    [InlineData("a: 089", "a: 89")]
    [InlineData("a: 1e3", "a: 1000.0")]
    [InlineData("a: 1", "b: 1")]
    [InlineData("a: 1", "a: 2")]
    [InlineData("a: [1, 2]", "a: [2, 1]")]
    [InlineData("a: 1", "- 1")]
    [InlineData("a: 1\nb: 2", "a: 1")]
    [InlineData("a: !Ref x", "a: x")]
    [InlineData("a: !Ref x", "a: !Sub x")]
    [InlineData("a: x", "a: x\n---\nb: 1")]
    [InlineData("a: 2001-12-14", "a: '2001-12-14'")]
    [InlineData("a: 10", "a: 0o10")]
    public void YamlDataModel_Load_DifferentData_HasDifferentCanonicalForm(string left, string right)
    {
        // Arrange and act: load both texts
        var first = Canon(left);
        var second = Canon(right);

        // Assert: the data differs
        Assert.NotEqual(first, second);
    }

    /// <summary>
    ///     Validates that a duplicate key keeps the last value, as loaders do.
    /// </summary>
    [Fact]
    public void YamlDataModel_Load_DuplicateKey_KeepsTheLastValue()
    {
        // Arrange and act: the first value is overridden
        var withDuplicate = Canon("a: 1\nb: 2\na: 3");
        var onlyLast = Canon("b: 2\na: 3");

        // Assert: the data is the same as without the first value
        Assert.Equal(onlyLast, withDuplicate);
    }

    /// <summary>
    ///     Validates that every document of a stream is part of the data.
    /// </summary>
    [Fact]
    public void YamlDataModel_Load_MultipleDocuments_EachIsCompared()
    {
        // Arrange and act: two documents in either order
        var forward = Canon("a: 1\n---\nb: 2\n");
        var backward = Canon("b: 2\n---\na: 1\n");

        // Assert: the order of the documents matters
        Assert.NotEqual(forward, backward);
        Assert.Contains("|", forward, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that an empty text has no documents and an explicitly empty document is null.
    /// </summary>
    [Fact]
    public void YamlDataModel_Load_EmptyTextAndEmptyDocument_Differ()
    {
        // Arrange and act: no document, and one empty document
        var none = Canon(string.Empty);
        var empty = Canon("---\n");

        // Assert: no document is nothing; an empty document is a null document
        Assert.Equal(string.Empty, none);
        Assert.Equal("n", empty);
    }

    /// <summary>
    ///     Validates that an undefined alias is invalid.
    /// </summary>
    [Fact]
    public void YamlDataModel_Load_UndefinedAlias_IsNotLoaded()
    {
        // Arrange and act: an alias without an anchor
        var load = YamlDataModel.Load("a: *missing\n");

        // Assert: not valid
        Assert.False(load.Loaded);
        Assert.Null(load.Canonical);
        Assert.NotNull(load.Error);
    }

    /// <summary>
    ///     Validates that a syntax error is invalid.
    /// </summary>
    [Fact]
    public void YamlDataModel_Load_SyntaxError_IsNotLoaded()
    {
        // Arrange and act: a flow sequence that is never closed
        var load = YamlDataModel.Load("a: [1, 2\n");

        // Assert: not valid
        Assert.False(load.Loaded);
    }

    /// <summary>
    ///     Validates that an anchor of an earlier document is not visible in the next one.
    /// </summary>
    [Fact]
    public void YamlDataModel_Load_AnchorFromEarlierDocument_IsNotVisible()
    {
        // Arrange and act: an alias in the second document of an anchor in the first
        var load = YamlDataModel.Load("a: &x 1\n---\nb: *x\n");

        // Assert: invalid, as YAML says
        Assert.False(load.Loaded);
    }

    /// <summary>
    ///     Validates that an anchor that refers to itself does not hang and has a stable canonical form.
    /// </summary>
    [Fact]
    public void YamlDataModel_Load_RecursiveAnchor_IsStable()
    {
        // Arrange and act: a sequence that contains itself, loaded twice
        var first = Canon("&a [*a]\n");
        var second = Canon("&b [*b]\n");

        // Assert: the cycle is marked and the names do not matter
        Assert.Contains("cycle", first, StringComparison.Ordinal);
        Assert.Equal(first, second);
    }

    /// <summary>
    ///     Validates that the resolution of plain scalars follows YAML 1.1.
    /// </summary>
    /// <param name="value">The plain scalar.</param>
    /// <param name="expected">The canonical form.</param>
    [Theory]
    [InlineData("yes", "b:true")]
    [InlineData("No", "b:false")]
    [InlineData("OFF", "b:false")]
    [InlineData("y", "s1:y")]
    [InlineData("12", "i:12")]
    [InlineData("-12", "i:-12")]
    [InlineData("+12", "i:12")]
    [InlineData("0", "i:0")]
    [InlineData("0o7", "s3:0o7")]
    [InlineData("1.5", "f:1.5")]
    [InlineData(".5", "f:0.5")]
    [InlineData("-.inf", "f:-Infinity")]
    [InlineData(".nan", "f:nan")]
    [InlineData("", "n")]
    [InlineData("Null", "n")]
    [InlineData("<<", "m")]
    [InlineData("2001-12-14", "t10:2001-12-14")]
    [InlineData("hello world", "s11:hello world")]
    public void YamlDataModel_ResolvePlain_FollowsYaml11(string value, string expected)
    {
        // Arrange and act: resolve the scalar
        var form = YamlDataModel.ResolvePlain(value);

        // Assert: the YAML 1.1 form
        Assert.Equal(expected, form);
    }
}
