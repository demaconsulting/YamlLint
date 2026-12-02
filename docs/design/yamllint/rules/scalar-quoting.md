### ScalarQuoting

![Rules Structure](RulesView.svg)

#### Purpose

`ScalarQuoting` decides whether a string needs quotes to keep its value when it is written as a plain scalar. The rule
`quoted-strings` needs the decision for `required: only-when-needed`, to report quotes that do not change the value, and
a later fix needs the same decision to add or remove quotes without changing the data. One helper gives both the same
answer.

#### Data Model

`ScalarQuoting` is an internal static class without mutable state. It holds the compiled regular expressions of the
implicit types of YAML 1.1 (boolean, float, integer, null, timestamp, and the merge and value indicators), each with a
time limit, and the flow indicators `,`, `[`, `]`, `{`, and `}`.

#### Key Methods

**ScalarQuoting.ResolvesToString(value)**: Decides whether a text, written as a plain scalar, loads as a string under
the implicit resolvers of YAML 1.1, which PyYAML and yamllint use. A text that is a boolean (`true`, `yes`, `on`, and
their forms), a null (`~`, `null`, and the empty text), an integer (including `0o7`, `0x1f`, `1_000`, and `1:30`), a
floating-point number (including `.5`, `1.`, `.inf`, and `.nan`), a timestamp, `<<`, or `=` is not a string. Other text
is.

**ScalarQuoting.CanBePlain(value, inFlow)**: Decides whether a text can be written as one plain scalar that reads back
with the same value. The empty text, a text with a tab, a line break (including U+0085, U+2028, and U+2029), a control
character, a character that YAML does not allow, or a lone surrogate, and, inside a flow collection, a text with a comma
or a bracket or brace, cannot. For the rest, the text is scanned with the YAML scanner as the value of a block mapping
entry (`key: ` followed by the text), and it can be plain when the scanner reads exactly one plain scalar with the same
value; a text that the scanner rejects, or reads as an indicator, a comment, a mapping, or a scalar with another value
(a leading or trailing space, ` #`, `: `, a leading `-`, `?`, `:`, `#`, `&`, `*`, `!`, `|`, `>`, `%`, `@`, `` ` ``, a
quote, `[`, or `{`), cannot. A tab is treated as not plain although YAML allows a tab inside a plain scalar, as yamllint
does.

**ScalarQuoting.RequiresQuotes(value, inFlow)**: `true` when the text does not resolve to a string or cannot be plain.
For any string, writing it without quotes when this is `false` loads the same string.

**ScalarQuoting.IsAmbiguousInFlow(value, isKey)**: `true` when a plain spelling of the value inside a flow collection is
read differently by some loader: the text starts with a colon, ends with a colon, or has a question mark, or, for a key,
has a colon. The quoted-strings rule does not report the quotes of such a string as redundant, and its fix never removes
them.

#### Error Handling

A `null` value throws `ArgumentNullException`, naming the value. The scanner exceptions are caught and mean that the
text cannot be plain. The decision never depends on the culture of the current thread.

#### Dependencies

- **YamlDotNet** (OTS) — the `Scanner` and its tokens, to decide whether a text reads back as one plain scalar.
- **.NET BCL** — `Regex` with a time limit, `Rune`, and LINQ.

#### Callers

- **QuotedStringsRule** — decides whether the quotes of a string are redundant.
- A later fix — decides whether quotes can be removed from, or must be added to, a string.
