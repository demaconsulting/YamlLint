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
///     Unit tests for <see cref="OptionValue"/>, <see cref="OptionKind"/>, and <see cref="OptionReader"/>.
/// </summary>
public class RuleOptionsTests
{
    /// <summary>
    ///     Builds an option dictionary from name and value pairs.
    /// </summary>
    /// <param name="options">The options to include.</param>
    /// <returns>The dictionary.</returns>
    private static Dictionary<string, OptionValue> Options(params (string Name, OptionValue Value)[] options) =>
        options.ToDictionary(o => o.Name, o => o.Value, StringComparer.Ordinal);

    /// <summary>
    ///     Validates that each factory creates a value of the matching kind with the matching content.
    /// </summary>
    [Fact]
    public void OptionValue_Factories_EachKind_HoldContent()
    {
        // Arrange / Act: create one value of every kind
        var boolean = OptionValue.Boolean(true);
        var integer = OptionValue.Integer(7);
        var text = OptionValue.Text("unix");
        var list = OptionValue.List(["a", "b"]);

        // Assert: kinds and content are exposed through the matching accessors
        Assert.Equal(OptionKind.Boolean, boolean.Kind);
        Assert.True(boolean.TryGetBoolean(out var booleanValue) && booleanValue);
        Assert.Equal(OptionKind.Integer, integer.Kind);
        Assert.True(integer.TryGetInteger(out var integerValue) && integerValue == 7);
        Assert.Equal(OptionKind.Text, text.Kind);
        Assert.True(text.TryGetText(out var textValue) && textValue == "unix");
        Assert.Equal(OptionKind.List, list.Kind);
        Assert.True(list.TryGetList(out var listValue));
        Assert.Equal(["a", "b"], listValue);
    }

    /// <summary>
    ///     Validates that an accessor for another kind fails and gives a neutral value.
    /// </summary>
    [Fact]
    public void OptionValue_TryGet_WrongKind_ReturnsFalse()
    {
        // Arrange: an integer value
        var value = OptionValue.Integer(5);

        // Act: ask for every other kind
        var isBoolean = value.TryGetBoolean(out var booleanValue);
        var isText = value.TryGetText(out var textValue);
        var isList = value.TryGetList(out var listValue);

        // Assert: all fail with neutral values
        Assert.False(isBoolean);
        Assert.False(booleanValue);
        Assert.False(isText);
        Assert.Equal(string.Empty, textValue);
        Assert.False(isList);
        Assert.Empty(listValue);
        Assert.False(OptionValue.Text("x").TryGetInteger(out var integerValue));
        Assert.Equal(0, integerValue);
    }

    /// <summary>
    ///     Validates that a value created in code has no source position.
    /// </summary>
    [Fact]
    public void OptionValue_Position_CreatedInCode_IsNull()
    {
        // Arrange / Act: create a value without a position
        var value = OptionValue.Integer(1);

        // Assert: no line or column
        Assert.Null(value.Line);
        Assert.Null(value.Column);
    }

    /// <summary>
    ///     Validates that a position can be stored on a copy without changing the original or the equality.
    /// </summary>
    [Fact]
    public void OptionValue_WithPosition_Positioned_StoresPositionOnCopy()
    {
        // Arrange: a value without a position
        var original = OptionValue.Integer(80);

        // Act: record a position
        var positioned = original.WithPosition(3, 9);

        // Assert: the copy carries the position, the original does not, and the two are still equal
        Assert.Equal(3, positioned.Line);
        Assert.Equal(9, positioned.Column);
        Assert.Null(original.Line);
        Assert.Equal(original, positioned);
    }

    /// <summary>
    ///     Validates that a position below 1 is rejected.
    /// </summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void OptionValue_WithPosition_BelowOne_ThrowsArgumentOutOfRangeException(int line, int column)
    {
        // Arrange: a value to position
        var value = OptionValue.Boolean(true);

        // Act / Assert: a line or column below 1 is rejected
        Assert.Throws<ArgumentOutOfRangeException>(() => value.WithPosition(line, column));
    }

    /// <summary>
    ///     Validates equality and hash codes for equal and different values.
    /// </summary>
    [Fact]
    public void OptionValue_Equals_SameAndDifferentValues_ComparesKindAndContent()
    {
        // Arrange: equal pairs and differing values
        var list = OptionValue.List(["a", "b"]);

        // Act / Assert: equal content is equal with equal hash codes
        Assert.Equal(OptionValue.Boolean(true), OptionValue.Boolean(true));
        Assert.Equal(OptionValue.Text("a"), OptionValue.Text("a"));
        Assert.Equal(list, OptionValue.List(["a", "b"]));
        Assert.Equal(list.GetHashCode(), OptionValue.List(["a", "b"]).GetHashCode());
        Assert.Equal(OptionValue.Integer(2).GetHashCode(), OptionValue.Integer(2).GetHashCode());

        // Assert: different content, order, or kind is not equal
        Assert.NotEqual(OptionValue.Boolean(true), OptionValue.Boolean(false));
        Assert.NotEqual(OptionValue.Integer(1), OptionValue.Integer(2));
        Assert.NotEqual(OptionValue.Text("a"), OptionValue.Text("A"));
        Assert.NotEqual(list, OptionValue.List(["b", "a"]));
        Assert.NotEqual(OptionValue.Integer(1), OptionValue.Text("1"));
        Assert.False(list.Equals(null));
        Assert.False(list.Equals((object)"a"));
    }

    /// <summary>
    ///     Validates that a list value is a copy that later changes to the source do not affect.
    /// </summary>
    [Fact]
    public void OptionValue_List_SourceChangedLater_ValueUnchanged()
    {
        // Arrange: a mutable source list
        var source = new List<string> { "a" };
        var value = OptionValue.List(source);

        // Act: change the source
        source.Add("b");

        // Assert: the value still holds the original content
        Assert.True(value.TryGetList(out var list));
        Assert.Equal(["a"], list);
    }

    /// <summary>
    ///     Validates that null arguments to the factories are rejected.
    /// </summary>
    [Fact]
    public void OptionValue_Factories_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange: no values

        // Act / Assert: null text, null list, and a null item are rejected
        Assert.Throws<ArgumentNullException>(() => OptionValue.Text(null!));
        Assert.Throws<ArgumentNullException>(() => OptionValue.List(null!));
        Assert.Throws<ArgumentNullException>(() => OptionValue.List(["a", null!]));
    }

    /// <summary>
    ///     Validates the readable form of each kind of value.
    /// </summary>
    [Fact]
    public void OptionValue_ToString_EachKind_IsReadable()
    {
        // Arrange / Act / Assert: each kind has a readable form
        Assert.Equal("true", OptionValue.Boolean(true).ToString());
        Assert.Equal("false", OptionValue.Boolean(false).ToString());
        Assert.Equal("80", OptionValue.Integer(80).ToString());
        Assert.Equal("dos", OptionValue.Text("dos").ToString());
        Assert.Equal("[a, b]", OptionValue.List(["a", "b"]).ToString());
    }

    /// <summary>
    ///     Validates that a reader returns the defaults when no options are set.
    /// </summary>
    [Fact]
    public void OptionReader_Read_NoOptions_ReturnsDefaults()
    {
        // Arrange: a reader over no options
        var reader = new OptionReader(Options(), "flag", "count", "mode", "items");

        // Act: read one option of each kind
        var flag = reader.ReadBoolean("flag", true);
        var count = reader.ReadInteger("count", 80);
        var mode = reader.ReadChoice("mode", "unix", "unix", "dos");
        var items = reader.ReadList("items", ["x"]);

        // Assert: the defaults are returned and nothing is reported
        Assert.True(flag);
        Assert.Equal(80, count);
        Assert.Equal("unix", mode);
        Assert.Equal(["x"], items);
        Assert.Empty(reader.Problems);
    }

    /// <summary>
    ///     Validates that a reader returns valid values that are set.
    /// </summary>
    [Fact]
    public void OptionReader_Read_ValidValues_ReturnsSetValues()
    {
        // Arrange: a reader over one valid option of each kind
        var reader = new OptionReader(
            Options(
                ("flag", OptionValue.Boolean(false)),
                ("count", OptionValue.Integer(120)),
                ("mode", OptionValue.Text("dos")),
                ("items", OptionValue.List(["a", "b"]))),
            "flag",
            "count",
            "mode",
            "items");

        // Act: read the options
        var flag = reader.ReadBoolean("flag", true);
        var count = reader.ReadInteger("count", 80);
        var mode = reader.ReadChoice("mode", "unix", "unix", "dos");
        var items = reader.ReadList("items", []);

        // Assert: the set values are returned and nothing is reported
        Assert.False(flag);
        Assert.Equal(120, count);
        Assert.Equal("dos", mode);
        Assert.Equal(["a", "b"], items);
        Assert.Empty(reader.Problems);
    }

    /// <summary>
    ///     Validates the inclusive boundaries of an integer range.
    /// </summary>
    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(10, true)]
    [InlineData(11, false)]
    public void OptionReader_ReadInteger_RangeBoundaries_AreInclusive(int value, bool valid)
    {
        // Arrange: a reader over an integer option and a range of 0 to 10
        var reader = new OptionReader(Options(("max", OptionValue.Integer(value))), "max");

        // Act: read with the range
        var result = reader.ReadInteger("max", 5, 0, 10);

        // Assert: valid values are returned; invalid ones give the default and a problem naming the range
        Assert.Equal(valid ? value : 5, result);
        Assert.Equal(valid ? 0 : 1, reader.Problems.Count);
        if (!valid)
        {
            Assert.Equal("max", reader.Problems[0].OptionName);
            Assert.Contains("from 0 to 10", reader.Problems[0].Message, StringComparison.Ordinal);
        }
    }

    /// <summary>
    ///     Validates that a wrong kind of value is reported with the option name and what is accepted.
    /// </summary>
    [Fact]
    public void OptionReader_Read_WrongKinds_ReportsProblems()
    {
        // Arrange: options with the wrong kind of value, and an integer with only a minimum
        var reader = new OptionReader(
            Options(
                ("flag", OptionValue.Text("yes")),
                ("count", OptionValue.Text("many")),
                ("mode", OptionValue.Text("mac")),
                ("items", OptionValue.Integer(1)),
                ("floor", OptionValue.Integer(-4))),
            "flag",
            "count",
            "mode",
            "items",
            "floor");

        // Act: read every option
        var flag = reader.ReadBoolean("flag", true);
        var count = reader.ReadInteger("count", 80);
        var mode = reader.ReadChoice("mode", "unix", "unix", "dos");
        var items = reader.ReadList("items", ["x"]);
        var floor = reader.ReadInteger("floor", 2);

        // Assert: defaults are returned and each problem names its option and what is accepted
        Assert.True(flag);
        Assert.Equal(80, count);
        Assert.Equal("unix", mode);
        Assert.Equal(["x"], items);
        Assert.Equal(2, floor);
        Assert.Equal(["flag", "count", "mode", "items", "floor"], reader.Problems.Select(p => p.OptionName));
        Assert.Contains("true or false", reader.Problems[0].Message, StringComparison.Ordinal);
        Assert.Contains("whole number at least 0", reader.Problems[1].Message, StringComparison.Ordinal);
        Assert.Contains("one of: unix, dos", reader.Problems[2].Message, StringComparison.Ordinal);
        Assert.Contains("list of text values", reader.Problems[3].Message, StringComparison.Ordinal);
        Assert.Contains("whole number at least 0", reader.Problems[4].Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a list option whose items must come from a set of choices returns the set list, including
    ///     the empty list and repeated items, and the default when it is not set.
    /// </summary>
    [Fact]
    public void OptionReader_ReadChoiceList_AcceptedValues_ReturnTheList()
    {
        // Arrange: readers over a list of choices, an empty list, a repeated item, and no option
        var valid = new OptionReader(Options(("items", OptionValue.List(["b", "a"]))), "items");
        var empty = new OptionReader(Options(("items", OptionValue.List([]))), "items");
        var repeated = new OptionReader(Options(("items", OptionValue.List(["a", "a"]))), "items");
        var unset = new OptionReader(Options(), "items");

        // Act: read each with the choices a, b, and c
        var validItems = valid.ReadChoiceList("items", ["c"], "a", "b", "c");
        var emptyItems = empty.ReadChoiceList("items", ["c"], "a", "b", "c");
        var repeatedItems = repeated.ReadChoiceList("items", ["c"], "a", "b", "c");
        var unsetItems = unset.ReadChoiceList("items", ["c"], "a", "b", "c");

        // Assert: the set lists are returned, the default when not set, and nothing is reported
        Assert.Equal(["b", "a"], validItems);
        Assert.Empty(emptyItems);
        Assert.Equal(["a", "a"], repeatedItems);
        Assert.Equal(["c"], unsetItems);
        Assert.All([valid, empty, repeated, unset], reader => Assert.Empty(reader.Problems));
    }

    /// <summary>
    ///     Validates that a list option whose items must come from a set of choices reports a value of another
    ///     kind, an item that is not a choice, and an item in another case, naming the option and the choices.
    /// </summary>
    /// <param name="kind">The kind of the invalid value.</param>
    [Theory]
    [InlineData("boolean")]
    [InlineData("integer")]
    [InlineData("text")]
    [InlineData("unknown")]
    [InlineData("case")]
    public void OptionReader_ReadChoiceList_OtherValues_ReportsProblem(string kind)
    {
        // Arrange: a reader over a value that is not a list of the choices
        OptionValue value = kind switch
        {
            "boolean" => OptionValue.Boolean(true),
            "integer" => OptionValue.Integer(1),
            "text" => OptionValue.Text("a"),
            "unknown" => OptionValue.List(["a", "d"]),
            _ => OptionValue.List(["A"])
        };
        var reader = new OptionReader(Options(("items", value)), "items");

        // Act: read with the choices a, b, and c
        var items = reader.ReadChoiceList("items", ["c"], "a", "b", "c");

        // Assert: the default is returned and the problem names the option and the choices
        Assert.Equal(["c"], items);
        var problem = Assert.Single(reader.Problems);
        Assert.Equal("items", problem.OptionName);
        Assert.Equal("option \"items\" must be a list of values from: a, b, c", problem.Message);
    }

    /// <summary>
    ///     Validates that the option that says which flow collections are forbidden accepts true, false, and the word
    ///     non-empty, and gives the default when it is not set.
    /// </summary>
    [Theory]
    [InlineData("true", "All")]
    [InlineData("false", "No")]
    [InlineData("non-empty", "NonEmpty")]
    [InlineData("", "No")]
    public void OptionReader_ReadFlowForbid_AcceptedValues_ReturnTheMode(string value, string expected)
    {
        // Arrange: a reader over the option set to a boolean or the word, or over no option for the empty row
        OptionValue? option = value switch
        {
            "true" => OptionValue.Boolean(true),
            "false" => OptionValue.Boolean(false),
            "non-empty" => OptionValue.Text(value),
            _ => null
        };
        var reader = new OptionReader(option is null ? Options() : Options(("forbid", option)), "forbid");

        // Act: read the option
        var mode = reader.ReadFlowForbid("forbid");

        // Assert: the mode is returned and nothing is reported
        Assert.Equal(expected, mode.ToString());
        Assert.Empty(reader.Problems);
    }

    /// <summary>
    ///     Validates that any other value of the option that says which flow collections are forbidden is reported with
    ///     the option name and what is accepted, and gives the default.
    /// </summary>
    [Theory]
    [InlineData("integer")]
    [InlineData("text")]
    [InlineData("case")]
    [InlineData("quoted")]
    [InlineData("list")]
    public void OptionReader_ReadFlowForbid_OtherValues_ReportsProblem(string kind)
    {
        // Arrange: a value that is neither a boolean nor the word non-empty
        OptionValue value = kind switch
        {
            "integer" => OptionValue.Integer(1),
            "text" => OptionValue.Text("empty"),
            "case" => OptionValue.Text("Non-Empty"),
            "quoted" => OptionValue.Text("true"),
            _ => OptionValue.List(["non-empty"])
        };
        var reader = new OptionReader(Options(("forbid", value)), "forbid");

        // Act: read the option
        var mode = reader.ReadFlowForbid("forbid");

        // Assert: the default is returned and the problem names the option and the accepted values
        Assert.Equal(ForbidMode.No, mode);
        var problem = Assert.Single(reader.Problems);
        Assert.Equal("forbid", problem.OptionName);
        Assert.Equal("option \"forbid\" must be true, false, or non-empty", problem.Message);
    }

    /// <summary>
    ///     Validates that the option that is a whole number or one word accepts a whole number from the minimum, the
    ///     word, and gives the default when it is not set.
    /// </summary>
    [Theory]
    [InlineData("1", 1)]
    [InlineData("4", 4)]
    [InlineData("2147483647", int.MaxValue)]
    [InlineData("consistent", null)]
    public void OptionReader_ReadIntegerOrWord_AcceptedValues_ReturnTheNumberOrNull(string value, int? expected)
    {
        // Arrange: a reader over the option set to a whole number or the word
        OptionValue option = int.TryParse(value, out var number) ? OptionValue.Integer(number) : OptionValue.Text(value);
        var reader = new OptionReader(Options(("spaces", option)), "spaces");

        // Act: read the option with the default 7 and the minimum 1
        var result = reader.ReadIntegerOrWord("spaces", 7, "consistent", 1);

        // Assert: the number, or null for the word, and nothing is reported
        Assert.Equal(expected, result);
        Assert.Empty(reader.Problems);
    }

    /// <summary>
    ///     Validates that the option that is a whole number or one word gives the default, whether a number or the
    ///     word, when it is not set.
    /// </summary>
    [Theory]
    [InlineData(7)]
    [InlineData(null)]
    public void OptionReader_ReadIntegerOrWord_NotSet_ReturnsTheDefault(int? defaultValue)
    {
        // Arrange: a reader over no options
        var reader = new OptionReader(Options(), "spaces");

        // Act: read the option with the default
        var result = reader.ReadIntegerOrWord("spaces", defaultValue, "consistent", 1);

        // Assert: the default and nothing is reported
        Assert.Equal(defaultValue, result);
        Assert.Empty(reader.Problems);
    }

    /// <summary>
    ///     Validates that any other value of the option that is a whole number or one word is reported with the
    ///     option name and what is accepted, and gives the default.
    /// </summary>
    [Theory]
    [InlineData("boolean")]
    [InlineData("text")]
    [InlineData("case")]
    [InlineData("quoted")]
    [InlineData("below")]
    [InlineData("list")]
    public void OptionReader_ReadIntegerOrWord_OtherValues_ReportsProblem(string kind)
    {
        // Arrange: a value that is neither a whole number from 1 nor the word
        OptionValue value = kind switch
        {
            "boolean" => OptionValue.Boolean(true),
            "text" => OptionValue.Text("many"),
            "case" => OptionValue.Text("Consistent"),
            "quoted" => OptionValue.Text("2"),
            "below" => OptionValue.Integer(0),
            _ => OptionValue.List(["consistent"])
        };
        var reader = new OptionReader(Options(("spaces", value)), "spaces");

        // Act: read the option with the default 7
        var result = reader.ReadIntegerOrWord("spaces", 7, "consistent", 1);

        // Assert: the default is returned and the problem names the option and the accepted values
        Assert.Equal(7, result);
        var problem = Assert.Single(reader.Problems);
        Assert.Equal("spaces", problem.OptionName);
        Assert.Equal("option \"spaces\" must be a whole number of at least 1 or consistent", problem.Message);
    }

    /// <summary>
    ///     Validates that the option that is a boolean or one of some words accepts both booleans and each word, and
    ///     gives the default when it is not set.
    /// </summary>
    [Theory]
    [InlineData("true", "true")]
    [InlineData("false", "false")]
    [InlineData("whatever", "whatever")]
    [InlineData("consistent", "consistent")]
    [InlineData("", "default")]
    public void OptionReader_ReadBooleanOrWord_AcceptedValues_ReturnTheValue(string value, string expected)
    {
        // Arrange: a reader over the option set to a boolean or a word, or over no option for the empty row
        OptionValue? option = value switch
        {
            "true" => OptionValue.Boolean(true),
            "false" => OptionValue.Boolean(false),
            "" => null,
            _ => OptionValue.Text(value)
        };
        var reader = new OptionReader(option is null ? Options() : Options(("sequences", option)), "sequences");

        // Act: read the option with the default and the two words
        var result = reader.ReadBooleanOrWord("sequences", "default", "whatever", "consistent");

        // Assert: the boolean as true or false, the word, or the default, and nothing is reported
        Assert.Equal(expected, result);
        Assert.Empty(reader.Problems);
    }

    /// <summary>
    ///     Validates that any other value of the option that is a boolean or one of some words is reported with the
    ///     option name and what is accepted, and gives the default.
    /// </summary>
    [Theory]
    [InlineData("integer")]
    [InlineData("text")]
    [InlineData("case")]
    [InlineData("quoted")]
    [InlineData("list")]
    public void OptionReader_ReadBooleanOrWord_OtherValues_ReportsProblem(string kind)
    {
        // Arrange: a value that is neither a boolean nor one of the words
        OptionValue value = kind switch
        {
            "integer" => OptionValue.Integer(1),
            "text" => OptionValue.Text("maybe"),
            "case" => OptionValue.Text("Whatever"),
            "quoted" => OptionValue.Text("true"),
            _ => OptionValue.List(["whatever"])
        };
        var reader = new OptionReader(Options(("sequences", value)), "sequences");

        // Act: read the option with the default
        var result = reader.ReadBooleanOrWord("sequences", "default", "whatever", "consistent");

        // Assert: the default is returned and the problem names the option and the accepted values
        Assert.Equal("default", result);
        var problem = Assert.Single(reader.Problems);
        Assert.Equal("sequences", problem.OptionName);
        Assert.Equal("option \"sequences\" must be true, false, or one of: whatever, consistent", problem.Message);
    }

    /// <summary>
    ///     Validates that the list of a list value cannot be used to change the value.
    /// </summary>
    [Fact]
    public void OptionValue_TryGetList_CastToMutableCollection_CannotChangeValue()
    {
        // Arrange: a list value
        var value = OptionValue.List(["a", "b"]);
        Assert.True(value.TryGetList(out var list));

        // Act: try every way to change the content through the returned list
        Assert.IsNotType<string[]>(list);
        var asList = Assert.IsAssignableFrom<IList<string>>(list);
        Assert.True(asList.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => asList[0] = "changed");

        // Assert: the value is unchanged
        Assert.True(value.TryGetList(out var after));
        Assert.Equal(["a", "b"], after);
        Assert.Equal(OptionValue.List(["a", "b"]), value);
    }

    /// <summary>
    ///     Validates that unknown option names are reported in ordinal order and name the allowed options.
    /// </summary>
    [Fact]
    public void OptionReader_Constructor_UnknownOptions_ReportsEachInOrdinalOrder()
    {
        // Arrange: two unknown options set in reverse order next to a known one
        var reader = new OptionReader(
            Options(("zeta", OptionValue.Integer(1)), ("max", OptionValue.Integer(2)), ("alpha", OptionValue.Integer(3))),
            "max",
            "min");

        // Act: read the problems found by construction
        var problems = reader.Problems;

        // Assert: the unknown names are reported in ordinal order with the allowed names
        Assert.Equal(["alpha", "zeta"], problems.Select(p => p.OptionName));
        Assert.All(problems, p => Assert.Contains("the allowed options are: max, min", p.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that a rule without options reports any option as unknown and says so.
    /// </summary>
    [Fact]
    public void OptionReader_Constructor_RuleWithoutOptions_ReportsAnyOption()
    {
        // Arrange / Act: a reader for a rule with no options over one option
        var reader = new OptionReader(Options(("extra", OptionValue.Boolean(true))));

        // Assert: the option is unknown and the message says that the rule has no options
        var problem = Assert.Single(reader.Problems);
        Assert.Equal("extra", problem.OptionName);
        Assert.Contains("this rule has no options", problem.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that option names are case-sensitive.
    /// </summary>
    [Fact]
    public void OptionReader_Constructor_DifferentCase_IsUnknown()
    {
        // Arrange / Act: an option whose name differs only in case
        var reader = new OptionReader(Options(("Max", OptionValue.Integer(1))), "max");

        // Assert: the option is unknown and the known one was not set
        Assert.Equal("Max", Assert.Single(reader.Problems).OptionName);
        Assert.Equal(80, reader.ReadInteger("max", 80));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void OptionReader_Constructor_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange: no options

        // Act / Assert: null options and null known names are rejected
        Assert.Throws<ArgumentNullException>(() => new OptionReader(null!));
        Assert.Throws<ArgumentNullException>(() => new OptionReader(Options(), (string[])null!));
    }

    /// <summary>
    ///     Validates that an option that is a boolean or a keyword is read as the flag or as the keyword.
    /// </summary>
    [Theory]
    [InlineData("true", true, false)]
    [InlineData("false", false, false)]
    [InlineData("keyword", false, true)]
    public void OptionReader_ReadFlagOrKeyword_AcceptedValues_ReturnTheFlagOrKeyword(string value, bool flag, bool isKeyword)
    {
        // Arrange: an option that holds a boolean or the keyword
        var option = value == "keyword" ? OptionValue.Text("only-when-needed") : OptionValue.Boolean(value == "true");
        var reader = new OptionReader(Options(("required", option)), "required");

        // Act: read it with a default of true
        var result = reader.ReadFlagOrKeyword("required", true, "only-when-needed");

        // Assert: the flag and the keyword are as written, and there is no problem
        Assert.Equal((flag, isKeyword), result);
        Assert.Empty(reader.Problems);
    }

    /// <summary>
    ///     Validates that an option that is not set gives the default flag and no keyword.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OptionReader_ReadFlagOrKeyword_NotSet_ReturnsTheDefaultFlag(bool defaultFlag)
    {
        // Arrange: a reader without the option
        var reader = new OptionReader(Options(), "required");

        // Act: read it
        var result = reader.ReadFlagOrKeyword("required", defaultFlag, "only-when-needed");

        // Assert: the default flag, no keyword, and no problem
        Assert.Equal((defaultFlag, false), result);
        Assert.Empty(reader.Problems);
    }

    /// <summary>
    ///     Validates that other text, a quoted boolean, a number, and a list are problems, with the default flag.
    /// </summary>
    [Theory]
    [InlineData("text")]
    [InlineData("quoted-true")]
    [InlineData("other-case")]
    [InlineData("integer")]
    [InlineData("list")]
    public void OptionReader_ReadFlagOrKeyword_OtherValues_ReportsProblemAndReturnsDefault(string kind)
    {
        // Arrange: values that are neither a boolean nor the keyword
        var option = kind switch
        {
            "text" => OptionValue.Text("sometimes"),
            "quoted-true" => OptionValue.Text("true"),
            "other-case" => OptionValue.Text("Only-When-Needed"),
            "integer" => OptionValue.Integer(1),
            _ => OptionValue.List(["only-when-needed"])
        };
        var reader = new OptionReader(Options(("required", option)), "required");

        // Act: read it with a default of true
        var result = reader.ReadFlagOrKeyword("required", true, "only-when-needed");

        // Assert: the default flag, and one problem that names the option and the choices
        Assert.Equal((true, false), result);
        var problem = Assert.Single(reader.Problems);
        Assert.Equal("required", problem.OptionName);
        Assert.Equal("option \"required\" must be true, false, or only-when-needed", problem.Message);
    }

    /// <summary>
    ///     Validates that the patterns of a list option are compiled in the order written and search anywhere.
    /// </summary>
    [Fact]
    public void OptionReader_ReadPatterns_ValidList_ReturnsPatternsThatSearchAnywhere()
    {
        // Arrange: an option with two patterns
        var reader = new OptionReader(Options(("ignored", OptionValue.List(["^name$", "x"]))), "ignored");

        // Act: read the patterns
        var patterns = reader.ReadPatterns("ignored");

        // Assert: two patterns, matching anywhere in a text, and no problem
        Assert.Equal(2, patterns.Count);
        Assert.Multiple(
            () => Assert.True(patterns.IsMatch("name")),
            () => Assert.True(patterns.IsMatch("a-x-b")),
            () => Assert.False(patterns.IsMatch("first-name")),
            () => Assert.Empty(reader.Problems));
    }

    /// <summary>
    ///     Validates that an option that is not set, or is an empty list, gives an empty set of patterns.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OptionReader_ReadPatterns_NotSetOrEmptyList_ReturnsEmptySet(bool set)
    {
        // Arrange: a reader with an empty list, or without the option
        var options = set ? Options(("ignored", OptionValue.List([]))) : Options();
        var reader = new OptionReader(options, "ignored");

        // Act: read the patterns
        var patterns = reader.ReadPatterns("ignored");

        // Assert: no pattern, nothing matches, and no problem
        Assert.Multiple(
            () => Assert.Equal(0, patterns.Count),
            () => Assert.False(patterns.IsMatch("anything")),
            () => Assert.Empty(reader.Problems));
    }

    /// <summary>
    ///     Validates that a pattern that is not a valid regular expression is a problem that quotes it, and that the
    ///     valid patterns are still returned.
    /// </summary>
    [Fact]
    public void OptionReader_ReadPatterns_InvalidPattern_ReportsProblemAndKeepsTheValidOnes()
    {
        // Arrange: an option with a valid and an invalid pattern, and another invalid one
        var reader = new OptionReader(Options(("ignored", OptionValue.List(["ok", "(", "[a"]))), "ignored");

        // Act: read the patterns
        var patterns = reader.ReadPatterns("ignored");

        // Assert: one pattern is kept, and each invalid one is a problem that names the option and quotes the pattern
        Assert.Equal(1, patterns.Count);
        Assert.Equal(
            ["option \"ignored\" contains an invalid regular expression: \"(\"", "option \"ignored\" contains an invalid regular expression: \"[a\""],
            reader.Problems.Select(p => p.Message));
        Assert.All(reader.Problems, p => Assert.Equal("ignored", p.OptionName));
    }

    /// <summary>
    ///     Validates that a value that is not a list of text is a problem and gives an empty set.
    /// </summary>
    [Fact]
    public void OptionReader_ReadPatterns_NotAList_ReportsProblemAndReturnsEmptySet()
    {
        // Arrange: an option that holds a text
        var reader = new OptionReader(Options(("ignored", OptionValue.Text("name"))), "ignored");

        // Act: read the patterns
        var patterns = reader.ReadPatterns("ignored");

        // Assert: no pattern, and a problem about the kind
        Assert.Equal(0, patterns.Count);
        Assert.Equal("option \"ignored\" must be a list of text values", Assert.Single(reader.Problems).Message);
    }

    /// <summary>
    ///     Validates that a problem that a rule adds is reported with the others, in the order added.
    /// </summary>
    [Fact]
    public void OptionReader_AddProblem_RuleProblem_IsReportedAfterTheReaderProblems()
    {
        // Arrange: a reader with an unknown option
        var reader = new OptionReader(Options(("other", OptionValue.Boolean(true))), "known");

        // Act: add a problem for a known option
        reader.AddProblem("known", "option \"known\" cannot be used here");

        // Assert: both problems, the unknown option first
        Assert.Equal(["other", "known"], reader.Problems.Select(p => p.OptionName));
        Assert.Equal("option \"known\" cannot be used here", reader.Problems[1].Message);
    }

    /// <summary>
    ///     Validates that a null name or message is rejected when a problem is added.
    /// </summary>
    [Fact]
    public void OptionReader_AddProblem_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange: a reader
        var reader = new OptionReader(Options(), "known");

        // Act / Assert: a null name and a null message are rejected
        Assert.Throws<ArgumentNullException>(() => reader.AddProblem(null!, "message"));
        Assert.Throws<ArgumentNullException>(() => reader.AddProblem("known", null!));
    }

    /// <summary>
    ///     Validates that the empty set matches nothing, and that a set copies the patterns that it is given.
    /// </summary>
    [Fact]
    public void PatternSet_Empty_MatchesNothing()
    {
        // Arrange: the empty set

        // Act: ask about two texts
        var set = PatternSet.Empty;

        // Assert: it holds no pattern and matches neither text
        Assert.Multiple(
            () => Assert.Equal(0, set.Count),
            () => Assert.False(set.IsMatch(string.Empty)),
            () => Assert.False(set.IsMatch("a")));
    }

    /// <summary>
    ///     Validates that a pattern that runs over its time limit is treated as not matching, and that the next
    ///     pattern is still tried.
    /// </summary>
    [Fact]
    public void PatternSet_IsMatch_PatternOverTheTimeLimit_IsTreatedAsNoMatch()
    {
        // Arrange: a pattern that backtracks without end on the text, with a very short limit, and one that matches
        var slow = new System.Text.RegularExpressions.Regex("(a+)+$", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromMilliseconds(1));
        var text = new string('a', 60) + "!";
        var withSlowOnly = new PatternSet([slow]);
        var withBoth = new PatternSet([slow, new System.Text.RegularExpressions.Regex("!")]);

        // Act: match
        var slowOnly = withSlowOnly.IsMatch(text);
        var both = withBoth.IsMatch(text);

        // Assert: the slow pattern does not match and does not throw, and the other pattern still does
        Assert.False(slowOnly);
        Assert.True(both);
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void PatternSet_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange: a set
        var set = PatternSet.Empty;

        // Act / Assert: a null list and a null text are rejected
        Assert.Throws<ArgumentNullException>(() => new PatternSet(null!));
        Assert.Throws<ArgumentNullException>(() => set.IsMatch(null!));
    }
}
