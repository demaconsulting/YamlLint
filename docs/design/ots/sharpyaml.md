## SharpYaml

This document describes the integration and usage design for the `SharpYaml` OTS software item
(the `SharpYaml` NuGet package).

### Purpose

SharpYaml is the YAML library used by the `DemaConsulting.YamlLint` library. It turns YAML text into parsing
events and tokens with exact source positions. YamlLint needs this to report every configuration problem and every
YAML syntax problem at the line and column where it is written, and to find `# yamllint` directive comments in real
comments only. It is chosen because it is a maintained .NET YAML implementation that targets the platforms YamlLint
supports, exposes its low-level parser and scanner, enforces a nesting limit, and is compatible with trimming and
Native AOT when used without its serializer. The verification tool also uses its syntax tree with trivia and its
node model.

### Features Used

- The event-level `Parser` over a `StringReader`, created with an explicit nesting limit (1,000 levels) and advanced
  one event at a time to the end of the stream; used to find the first syntax error of a document and, in the
  `ParsedEvents` unit of the `Rules` subsystem, to give the structure of a document to the `SettingsLoader`, the
  `DataSnapshot`, the `LineWrapPlanner`, and the `ScalarTextFixer`
- The `Scanner` over a `LookAheadBuffer`, whose tokens give the extent of every token; used, in the token view of the
  `Rules` subsystem, to read every token of a document with its offset, so that the token-based rules can count the
  characters between tokens, and to find directive comments, which the scanner does not report as tokens, in the text
  between two tokens
- The marks of the parser and the scanner: the 0-based UTF-16 offset is relied on; the line and column are
  recomputed from it where the library mark is on a line that does not exist (the end of text without a final line
  break), and YamlLint adds one to a library line and column to report a position
- `YamlException`, whose start mark gives the position of a failure and whose `Reason` is the sentence without the
  position that the message carries
- In the verification tool only: the `YamlSyntaxTree` with trivia, which gives the comments of a file, and the
  `YamlStream` node model, which removes a key from a configuration and writes the rest back

Not used: the serializer and deserializer, type converters, static context generation, and any rendering.

Behaviors of the library that the design depends on and compensates for (each is pinned by the integration tests
in `test/OtsSoftwareTests` and linked to a requirement unless stated otherwise):

- The scanner reports no comment tokens. A comment is the text between two tokens that starts with a number sign,
  and a comment in the header of a block scalar is inside the extent of the scalar token; the `TokenStream` and
  `DirectiveMap` units find both and take the text of a comment from the document by offsets.
- The scanner does not fail on a flow collection that is never closed; the parser does. The syntax check therefore
  reads events, and maps the reason of the parser to the message that yamllint users know.
- Tab-indentation errors carry a coarse position.
- The reasons of the library differ from those of PyYAML in wording ("find" for "found", "intendation"), and carry
  a position prefix in the message; `TokenFailure` normalizes the words, takes the reason without the prefix, and
  names the offending character of a flow context the way PyYAML does.
- The library follows YAML 1.2 and is stricter than the readers of YAML 1.1 (libyaml, PyYAML, and the reader that this
  library used before, YamlDotNet), and YamlLint reports what YAML 1.2 does not allow as a `syntax` problem. There is no
  relaxation of the text and no second attempt: the text is scanned once and parsed once. Each layout that the former
  reader accepted and that is now a syntax problem, with the production of the YAML 1.2 specification that makes it
  invalid:
  - a flow collection whose content or closing indicator is at or left of the indentation of the block that holds it
    (`s-flow-line-prefix(n)` and `s-l+flow-in-block(n)`, which indent the flow node by `n+1`);
  - a quoted scalar whose continuation line is not indented (`s-flow-line-prefix(n)` in `s-double-next-line(n)` and
    `s-single-next-line(n)`), and a plain scalar of a flow collection that continues on such a line (the same
    production);
  - a comment that is not separated from the token before it by white space (`s-b-comment` requires
    `s-separate-in-line` before `c-nb-comment-text`), as in `{a: 1}# c`, `'a'# c`, `[a]# c`, and `[a,#c`;
  - an alias key written `*a:` (`ns-anchor-char` excludes only the flow indicators, so the colon belongs to the name of
    the alias; a key needs a space before its colon);
  - the characters `!`, `,`, `[`, `]`, `{`, and `}` in a shorthand tag, and the tag `!!` without a suffix
    (`c-ns-shorthand-tag` is a handle and `ns-tag-char+`, and `ns-tag-char` excludes `!` and `c-flow-indicator`), as in
    `!!m,ap`, `!a[`, `!a,`, and `!! x`;
  - a control character such as NUL, the vertical tab, and the form feed (`c-printable` excludes the C0 controls except
    tab, line feed, and carriage return); the former reader ended the text at NUL and took the others as white space;
  - a tab that indents the continuation line of a double-quoted scalar (`s-indent(n)` is spaces only; the
    yaml-test-suite case DK95 number 01, `foo: "bar` followed by a tab and `baz"`, is an error case), which SharpYaml
    rejects correctly.
- Three rules of the former reader that cost one pass are kept, because they are not a relaxation: the next line, line
  separator, and paragraph separator characters (U+0085, U+2028, U+2029) are line breaks (`LineBreaks.Normalize`
  replaces each by a line feed of the same length), because the former reader rejected them in plain scalars, keys,
  double-quoted scalars, comments, block scalars, and flow collections, and counted them as lines, and YAML 1.2 would
  accept them as characters; a block scalar that ends the text in a line of only spaces without a line break has the
  value that the former reader gave, which keeps the refusal of the `new-line-at-end-of-file` fix; and a plain scalar of
  a flow collection that continues left of its block, and a tag that touches a comma, a closing bracket, or a closing
  brace, are failures, as they were (SharpYaml accepts both).
- The empty node of an empty document, an alias that is not defined, an alias that is the whole document, and a
  configuration nested deeper than 100 levels are reported at the place and with the words that the former reader used.
- The library accepts the layouts that PyYAML rejects (a tab after a colon, a bare document after `...`, an empty
  implicit key, reserved characters in a flow context); the `PyYamlStrictness` unit reports these as syntax
  errors, as yamllint does, on top of what the library reports.
- The parser does not reject duplicate keys, undefined aliases, or a tag that is not a URI; the configuration reader
  of the `Configuration` subsystem rejects the first two, with the position and the words of the former reader, and
  `ParsedEvents` rejects a global tag that is not a well-formed URI with the text that users know.
- The default nesting limit of the parser is 64 levels; YamlLint passes 1,000, a document that nests deeper is a
  positioned syntax problem, and a configuration file that nests deeper than 100 levels is a configuration error,
  as before.
- A leading byte order mark does not make the parser fail; the library strips the mark from the text before linting
  anyway.

### Integration Pattern

SharpYaml is consumed as a NuGet package reference of the `DemaConsulting.YamlLint` library, which flows to the tool
as a transitive runtime dependency, by the verification tool, and by the OTS integration test project. In the library
its use is confined to the `SettingsLoader`, `SyntaxChecker`, `DirectiveMap`, `TokenStream`, `ParsedEvents`,
`ScalarQuoting`, `DataSnapshot`, `LineWrapPlanner`, and `ScalarTextFixer` units; no SharpYaml type appears in a public
signature of the library. Each use creates its own `Parser` or `Scanner` over the text of one document and reads it to
the end on one thread; no instance is shared, so concurrent uses are independent. No initialization, configuration
file, or disposal is required. Exceptions from the library never escape those units: they become positioned
configuration diagnostics or `syntax` problems.

SharpYaml has no self-validation mode. The evidence for the behaviors that YamlLint depends on is the integration
test project `test/OtsSoftwareTests`, which exercises the library directly and does not reference the YamlLint
projects. The package is referenced with a plain (minimum) version in `src/DemaConsulting.YamlLint` and in the OTS test
project; the verification tool receives it through the library. A newer release is checked by the OTS tests, which fail
when it changes a behavior that this design depends on.
