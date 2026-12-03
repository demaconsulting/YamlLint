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

using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="ScalarResolver"/>.
/// </summary>
public class ScalarResolverTests
{
    /// <summary>
    ///     Validates that every spelling that the YAML 1.1 loader types resolves to the canonical form of its
    ///     type and value: null, boolean, integer in every base, floating point, infinity, not-a-number, the
    ///     timestamp, and the merge key.
    /// </summary>
    /// <param name="value">The scalar.</param>
    /// <param name="expected">The expected canonical form.</param>
    [Theory]
    [InlineData("", "null")]
    [InlineData("~", "null")]
    [InlineData("null", "null")]
    [InlineData("Null", "null")]
    [InlineData("NULL", "null")]
    [InlineData("yes", "bool:true")]
    [InlineData("Yes", "bool:true")]
    [InlineData("YES", "bool:true")]
    [InlineData("true", "bool:true")]
    [InlineData("True", "bool:true")]
    [InlineData("TRUE", "bool:true")]
    [InlineData("on", "bool:true")]
    [InlineData("On", "bool:true")]
    [InlineData("ON", "bool:true")]
    [InlineData("no", "bool:false")]
    [InlineData("No", "bool:false")]
    [InlineData("NO", "bool:false")]
    [InlineData("false", "bool:false")]
    [InlineData("False", "bool:false")]
    [InlineData("FALSE", "bool:false")]
    [InlineData("off", "bool:false")]
    [InlineData("Off", "bool:false")]
    [InlineData("OFF", "bool:false")]
    [InlineData("0", "int:0")]
    [InlineData("8", "int:8")]
    [InlineData("-12", "int:-12")]
    [InlineData("+12", "int:12")]
    [InlineData("-0", "int:0")]
    [InlineData("010", "int:8")]
    [InlineData("00", "int:0")]
    [InlineData("0_7", "int:7")]
    [InlineData("-010", "int:-8")]
    [InlineData("0x1F", "int:31")]
    [InlineData("0x1f", "int:31")]
    [InlineData("-0xA", "int:-10")]
    [InlineData("0b101", "int:5")]
    [InlineData("-0b11", "int:-3")]
    [InlineData("0b1_0", "int:2")]
    [InlineData("1_000", "int:1000")]
    [InlineData("1_0_0", "int:100")]
    [InlineData("1_", "int:1")]
    [InlineData("1__", "int:1")]
    [InlineData("1:30", "int:90")]
    [InlineData("-1:30", "int:-90")]
    [InlineData("190:20:30", "int:685230")]
    [InlineData("123456789012345678901234567890", "int:123456789012345678901234567890")]
    [InlineData("1.0", "float:1")]
    [InlineData("1.00", "float:1")]
    [InlineData("1.5", "float:1.5")]
    [InlineData("-1.5", "float:-1.5")]
    [InlineData("+1.5", "float:1.5")]
    [InlineData(".5", "float:0.5")]
    [InlineData("1.", "float:1")]
    [InlineData("1_0.5", "float:10.5")]
    [InlineData("1.5e+3", "float:1500")]
    [InlineData("1.5E+3", "float:1500")]
    [InlineData("1.5e-3", "float:0.0015")]
    [InlineData(".5e+3", "float:500")]
    [InlineData("1.e+5", "float:100000")]
    [InlineData("1_.", "float:1")]
    [InlineData("-1.e-5", "float:-1E-05")]
    [InlineData("9999999999999999999999.", "float:1E+22")]
    [InlineData("1:30.5", "float:90.5")]
    [InlineData("1:30.", "float:90")]
    [InlineData("0:0.", "float:0")]
    [InlineData("1:59.", "float:119")]
    [InlineData(".inf", "float:inf")]
    [InlineData(".Inf", "float:inf")]
    [InlineData(".INF", "float:inf")]
    [InlineData("+.inf", "float:inf")]
    [InlineData("-.inf", "float:-inf")]
    [InlineData("-.Inf", "float:-inf")]
    [InlineData("-.INF", "float:-inf")]
    [InlineData(".nan", "float:nan")]
    [InlineData(".NaN", "float:nan")]
    [InlineData(".NAN", "float:nan")]
    [InlineData("2001-12-14", "timestamp:2001-12-14")]
    [InlineData("2001-12-14t21:59:43.10-05:00", "timestamp:2001-12-14t21:59:43.10-05:00")]
    [InlineData("2001-12-14T21:59:43.10-05:00", "timestamp:2001-12-14T21:59:43.10-05:00")]
    [InlineData("2001-12-14 21:59:43.10 -5", "timestamp:2001-12-14 21:59:43.10 -5")]
    [InlineData("2001-12-14T21:59:43Z", "timestamp:2001-12-14T21:59:43Z")]
    [InlineData("2001-1-1 1:02:03", "timestamp:2001-1-1 1:02:03")]
    [InlineData("2001-12-14T21:59:43", "timestamp:2001-12-14T21:59:43")]
    [InlineData("<<", "merge")]
    public void ScalarResolver_Canonical_TypedSpelling_ReturnsCanonicalForm(string value, string expected)
    {
        // Arrange: a spelling that the loader reads as a typed value

        // Act: resolve
        var canonical = ScalarResolver.Canonical(value);

        // Assert: the canonical form carries the type and the value
        Assert.Equal(expected, canonical);
    }

    /// <summary>
    ///     Validates that every spelling that is close to a typed value but not one of YAML 1.1 is text: near
    ///     booleans and nulls, numbers in the wrong base or with a bad digit, floating point numbers without a
    ///     dot or a sign of the exponent, unknown spellings of infinity, and dates that are not timestamps.
    /// </summary>
    /// <param name="value">The scalar.</param>
    [Theory]
    [InlineData("y")]
    [InlineData("n")]
    [InlineData("yEs")]
    [InlineData("tRUE")]
    [InlineData("oN")]
    [InlineData("nuLL")]
    [InlineData("nil")]
    [InlineData("yes ")]
    [InlineData("08")]
    [InlineData("09")]
    [InlineData("0X1F")]
    [InlineData("0B11")]
    [InlineData("0x")]
    [InlineData("0xG")]
    [InlineData("0o10")]
    [InlineData("1:60")]
    [InlineData("_1")]
    [InlineData("1,000")]
    [InlineData("12abc")]
    [InlineData("--1")]
    [InlineData("1e3")]
    [InlineData("1.5e3")]
    [InlineData("-.5")]
    [InlineData("1.2.3")]
    [InlineData("._5")]
    [InlineData("inf")]
    [InlineData(".iNf")]
    [InlineData("nan")]
    [InlineData(".nAn")]
    [InlineData("-.nan")]
    [InlineData("2001-1-1")]
    [InlineData("2001-12-14x")]
    [InlineData("01-12-14")]
    [InlineData("2001-12-14T21:59")]
    [InlineData("2001/12/14")]
    [InlineData("<<<")]
    [InlineData("< <")]
    [InlineData("hello")]
    [InlineData("hello world")]
    [InlineData("a: b")]
    [InlineData("héllo")]
    [InlineData("/path/to/file")]
    [InlineData("true story")]
    public void ScalarResolver_Canonical_UntypedSpelling_ReturnsTextWithMarker(string value)
    {
        // Arrange: a spelling that the loader reads as text

        // Act: resolve
        var canonical = ScalarResolver.Canonical(value);

        // Assert: the form is the text with the marker, so that it never equals a typed value
        Assert.Equal("str:" + value, canonical);
    }

    /// <summary>
    ///     Validates that different spellings of one number have one canonical form and different numbers have different forms.
    /// </summary>
    [Fact]
    public void ScalarResolver_Canonical_SpellingsOfOneNumber_ShareOneForm()
    {
        // Arrange: spellings of the number 8 and of the float 1.5
        string[] eight = ["8", "010", "0x8", "0b1000", "+8", "8_"];
        string[] oneAndAHalf = ["1.5", "1.50", "+1.5", "0_1.5", "1_.5"];

        // Act: resolve all
        var eights = eight.Select(ScalarResolver.Canonical).Distinct().ToList();
        var halves = oneAndAHalf.Select(ScalarResolver.Canonical).Distinct().ToList();

        // Assert: one form each, and the two forms differ
        Assert.Multiple(
            () => Assert.Single(eights),
            () => Assert.Single(halves),
            () => Assert.NotEqual(eights[0], halves[0]));
    }

    /// <summary>
    ///     Validates that a null scalar is rejected.
    /// </summary>
    [Fact]
    public void ScalarResolver_Canonical_NullValue_ThrowsArgumentNullException()
    {
        // Arrange: no preparation is needed

        // Act and assert: null is rejected
        Assert.Throws<ArgumentNullException>(() => ScalarResolver.Canonical(null!));
    }

    /// <summary>
    ///     Validates the reading under the core schema of YAML 1.2: only <c>true</c> and <c>false</c> are booleans, an
    ///     integer is decimal, <c>0o</c> octal, or <c>0x</c> hexadecimal, and the YAML 1.1 forms (words such as
    ///     <c>yes</c>, a leading zero, underscores, sexagesimal numbers, binary, timestamps) are text or other numbers.
    /// </summary>
    /// <param name="value">The scalar.</param>
    /// <param name="expected">The expected canonical form.</param>
    [Theory]
    [InlineData("", "null")]
    [InlineData("~", "null")]
    [InlineData("Null", "null")]
    [InlineData("true", "bool:true")]
    [InlineData("True", "bool:true")]
    [InlineData("FALSE", "bool:false")]
    [InlineData("yes", "str:yes")]
    [InlineData("On", "str:On")]
    [InlineData("no", "str:no")]
    [InlineData("10", "int:10")]
    [InlineData("-7", "int:-7")]
    [InlineData("+7", "int:7")]
    [InlineData("010", "int:10")]
    [InlineData("0o10", "int:8")]
    [InlineData("0x1F", "int:31")]
    [InlineData("0o17", "int:15")]
    [InlineData("-17", "int:-17")]
    [InlineData("+17", "int:17")]
    [InlineData("-0x1", "str:-0x1")]
    [InlineData("+0x1", "str:+0x1")]
    [InlineData("+0o10", "str:+0o10")]
    [InlineData("-0o10", "str:-0o10")]
    [InlineData("0x", "str:0x")]
    [InlineData("0o", "str:0o")]
    [InlineData("0o8", "str:0o8")]
    [InlineData("0xG", "str:0xG")]
    [InlineData("+", "str:+")]
    [InlineData("-", "str:-")]
    [InlineData("1\n", "str:1\n")]
    [InlineData("123456789012345678901234567890", "int:123456789012345678901234567890")]
    [InlineData("-123456789012345678901234567890", "int:-123456789012345678901234567890")]
    [InlineData("0xFFFFFFFFFFFFFFFFFFFFFFFF", "int:79228162514264337593543950335")]
    [InlineData("0b101", "str:0b101")]
    [InlineData("1_000", "str:1_000")]
    [InlineData("1:30", "str:1:30")]
    [InlineData("1.5", "float:1.5")]
    [InlineData(".5", "float:0.5")]
    [InlineData("1e3", "float:1000")]
    [InlineData("1.5E-3", "float:0.0015")]
    [InlineData("-.inf", "float:-inf")]
    [InlineData(".NaN", "float:nan")]
    [InlineData("2001-01-01", "str:2001-01-01")]
    [InlineData("<<", "merge")]
    [InlineData("text", "str:text")]
    public void ScalarResolver_CanonicalYaml12_Spelling_ReturnsTheCoreSchemaForm(string value, string expected)
    {
        // Arrange: the spelling

        // Act: resolve it under YAML 1.2
        var form = ScalarResolver.CanonicalYaml12(value);

        // Assert: the form of the core schema
        Assert.Equal(expected, form);
    }

    /// <summary>
    ///     Validates that the two schemas agree on the spellings that they read alike and differ on the others.
    /// </summary>
    [Fact]
    public void ScalarResolver_CanonicalYaml12_AgainstYamlOneOne_AgreesOnSharedSpellingsAndDiffersOnTheOthers()
    {
        // Arrange: spellings that both schemas read alike, and spellings that only YAML 1.1 types
        string[] shared = ["true", "FALSE", "null", "~", "12", "1.5", ".inf", "text"];
        string[] differing = ["yes", "off", "010", "0b11", "1_000", "1:30", "2001-01-01", "0o10"];

        // Act and assert: the forms agree for the first group and differ for the second
        Assert.Multiple(
            () => Assert.All(shared, value => Assert.Equal(ScalarResolver.Canonical(value), ScalarResolver.CanonicalYaml12(value))),
            () => Assert.All(differing, value => Assert.NotEqual(ScalarResolver.Canonical(value), ScalarResolver.CanonicalYaml12(value))));
    }

    /// <summary>
    ///     Validates that no spelling that resembles a number makes either resolver throw.
    /// </summary>
    [Fact]
    public void ScalarResolver_Canonical_NumberLikeEdgeSpellings_NeverThrow()
    {
        // Arrange: incomplete, signed, prefixed, underscored, sexagesimal, and very long spellings
        string[] values =
        [
            "0b", "0x", "0o", "+", "-", "+0", "-0", "0b_", "0x_", "0_", "-0_", "1_", "_1", "1__0", "1:30", "1:", ":30",
            "1:60", "+1:30", "-1:30.5", "1:30.", ".", "0.", ".0", "-.", "1e", "1.e+", "1.0e+999", "-0x1", "+0o10", "-0o7",
            "0xZ", "0b2", "08", "09_", new string('9', 5000), "-" + new string('7', 3000), "0x" + new string('F', 3000),
            "0o" + new string('7', 3000), "0b" + new string('1', 3000), "1" + string.Concat(Enumerable.Repeat(":59", 500))
        ];

        // Act and assert: neither resolver throws
        Assert.All(values, value =>
        {
            Assert.NotNull(ScalarResolver.Canonical(value));
            Assert.NotNull(ScalarResolver.CanonicalYaml12(value));
        });
    }

    /// <summary>
    ///     Validates that a null scalar is rejected by the YAML 1.2 reading.
    /// </summary>
    [Fact]
    public void ScalarResolver_CanonicalYaml12_NullValue_ThrowsArgumentNullException()
    {
        // Arrange: no preparation is needed

        // Act and assert: null is rejected
        Assert.Throws<ArgumentNullException>(() => ScalarResolver.CanonicalYaml12(null!));
    }
}
