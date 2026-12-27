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
- The library is stricter than the reader that yamllint uses in three places: a flow collection whose closing
  indicator or content starts at or left of the indentation of its block, a single-quoted scalar whose continuation
  line is not indented, and a comment glued to `}` or a closing quote. The `RelaxedText` class of the `Rules`
  subsystem inserts spaces at exactly those places in a copy of the text, which `LenientLayout` finds in one pass
  over the text (the work is linear in its length, with no loop of parses), and maps every offset and mark back to the
  original, so that documents that the former reader accepted are still accepted and every position is the position in
  the user's file. It is applied only after the library failed with a reason that the relaxation cures, and only as far
  as the former reader accepted: plain scalars of a flow collection, double-quoted continuation lines, and a comment
  glued to a closing bracket or a double quote stay errors.
- The library accepts the layouts that PyYAML rejects (a tab after a colon, a bare document after `...`, an empty
  implicit key, reserved characters in a flow context); the `PyYamlStrictness` unit reports these as syntax
  errors, as yamllint does, on top of what the library reports.
- The parser does not reject duplicate keys, undefined aliases, or a tag that is not a URI; the configuration reader
  of the `Configuration` subsystem rejects the first two, with the position and the words of the former reader, and
  `ParsedEvents` rejects a global tag that is not a well-formed URI with the text that users know.
- The library follows YAML 1.2 where the former reader followed YAML 1.1, and the unit compensates for it so that the
  behavior is the former one: the next line, line separator, and paragraph separator characters are line breaks again
  (`LineBreaks`), a block scalar at the end of the text that ends in spaces without a line break has the value that the
  former reader gave (`ParsedEvents`), a tag that has no node and that a comma and white space, a closing bracket, or a
  closing brace follows is a syntax problem as before, a plain scalar of a flow collection that continues on a line that
  is not indented more than its block is one too, and the empty node of an empty document is where the former reader
  put it.
- The differences from the former reader that are kept, because they follow YAML 1.2 and PyYAML and the former reader
  accepted text that yamllint rejects: a control character (the null character ended the text for the former reader, and
  the vertical tab and form feed were white space) is a syntax error; a continuation line of a plain scalar that starts
  with an alias and holds a colon (`key: 1` followed by `  *a: 2`) is a syntax error; and a plain scalar that starts
  with a colon in a document after a document with a flow collection is read as a scalar, where the former reader read a
  value indicator. The tags of a flow collection that hold an exclamation mark, a bracket, or a comma (`[!a[ x]`) are
  syntax errors, where the former reader accepted them; the same characters in a tag of a block collection are accepted
  as before (`LenientLayout` replaces them by a letter in the copy that is read, which moves nothing, and the token of
  the tag has the text of the file).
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
projects. The package version is pinned exactly in `src/DemaConsulting.YamlLint` and in the OTS test project, and the
two must match; the verification tool receives it through the library. Upgrading requires re-running the OTS tests and
a review of this design.
