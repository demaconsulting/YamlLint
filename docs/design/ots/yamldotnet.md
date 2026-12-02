## YamlDotNet

This document describes the integration and usage design for the `YamlDotNet` OTS software item
(the `YamlDotNet` NuGet package).

### Purpose

YamlDotNet is the YAML library used by the `DemaConsulting.YamlLint` library. It turns YAML text into parsing
events, tokens, and a node model with exact source positions. YamlLint needs this to report every configuration
problem and every YAML syntax problem at the line and column where it is written, and to find `# yamllint`
directive comments in real comments only. It is chosen because it is a widely used, maintained .NET YAML
implementation that targets the platforms YamlLint supports, exposes its low-level parser and scanner, and is
compatible with trimming and Native AOT when used without its serializer.

### Features Used

- The event-level `Parser` over a `StringReader`, advanced one event at a time to the end of the stream; used
  to find the first syntax error of a document
- The `Scanner` created with comment reporting enabled, whose `Comment` tokens give the text, the inline flag,
  and the start position of each comment; used to find directive comments, and, in the token view of the `Rules`
  subsystem, to read every token and comment of a document with its offset, so that the token-based rules can count
  the characters between tokens
- The token marks of the scanner: only the 0-based UTF-16 offset is relied on; the line and column are recomputed
  from it, because the scanner marks are on a line that does not exist at the end of text without a final line break
  and the offset is what a later fix needs to edit the text
- The `YamlStream` node model with `YamlMappingNode`, `YamlSequenceNode`, and `YamlScalarNode`, including the
  scalar style and the 1-based start position of each node; used to read configuration files
- `Mark` positions, 1-based, used as the positions of problems
- `YamlException` and its derived exceptions, whose start mark gives the position of a failure and whose message
  carries no position prefix

Not used: the serializer and deserializer, type converters, static context generation, and any rendering.

Behaviors of the library that the design depends on and compensates for (each is pinned by the integration tests
in `test/OtsSoftwareTests` and linked to a requirement unless stated otherwise):

- The scanner can fail with an `InvalidOperationException` that carries no position, after it has delivered the
  tokens read so far. Callers treat any exception from the scanner or parser as a failure and use the end of the
  last successfully read token for the position.
- Tab-indentation errors carry a coarse position (the start of the enclosing collection).
- On some invalid input (for example a plain scalar followed on the next line by a mapping key) the scanner does
  not throw but reports `Error` tokens without end and without advancing. The directive reader therefore stops
  at the first error token and keeps the comments read before it, and so does the token view.
- The extents of some scanner tokens are empty: the flow brackets and braces, the document end marker, and the
  directives have an end equal to their start, and a simple key is empty by design. The token view normalizes the
  extents (a bracket or brace is one character, `...` is three, a directive covers its text) in one place.
- The scanner puts the end of the stream of text without a final line break on the line after the last line, so the
  token view recomputes every line and column from the offset with its own line table.
- A comment in the header of a block scalar (`key: | # comment`) is reported before the scalar token and inside its
  extent, which yamllint does not see; the token view drops it.
- A comment ends before the carriage return of a carriage return and line feed, and keeps trailing spaces; the token
  view takes the text of a comment from the document by offsets and never from the value of the token.
- The start offsets of the tokens never decrease, which the token view relies on to place comments with a binary
  search.
- The scanner is stricter than yamllint in one place that is known and accepted: a comment glued to a closing bracket or
  quote (`[a]# c`) is an error token, which makes the syntax check and the token view stop. It is more lenient in
  several (YAML 1.2 where PyYAML follows YAML 1.1), for example a tab between a colon and its value, a bare document
  after `...`, and an empty implicit key; the `PyYamlStrictness` unit of the `Rules` subsystem reports these as syntax
  errors, as yamllint does, on top of what the library reports.
- The event parser does not reject duplicate keys or undefined aliases (pinned without a requirement, because
  YamlLint's own scope does not include these checks in the parser); the node model rejects duplicate keys with
  the position of the second key, which the configuration loader relies on.
- A leading byte order mark does not make the parser fail (pinned without a requirement); the library strips the
  mark from the text before linting anyway.

### Integration Pattern

YamlDotNet is consumed as a NuGet package reference of the `DemaConsulting.YamlLint` library, which flows to the tool as
a transitive runtime dependency, and by the OTS integration test project. Its use is confined to the `SettingsLoader`,
`SyntaxChecker`, `DirectiveMap`, and `TokenStream` units; no YamlDotNet type appears in a public signature of the
library. Each use creates its own `Parser`, `Scanner`, or `YamlStream` over the text of one document and reads it to the
end on one thread; no instance is shared, so concurrent uses are independent. No initialization, configuration file, or
disposal is required. Exceptions from the library never escape those units: they become positioned configuration
diagnostics or `syntax` problems.

YamlDotNet has no self-validation mode. The evidence for the behaviors that YamlLint depends on is the
integration test project `test/OtsSoftwareTests`, which exercises the library directly and does not reference the
YamlLint projects. The package version is pinned in `src/DemaConsulting.YamlLint` and in the OTS test project, and
the two must match; upgrading requires re-running the OTS tests and a review of this design.
