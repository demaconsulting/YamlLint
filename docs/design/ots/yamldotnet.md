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
  and the start position of each comment; used to find directive comments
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
  at the first error token and keeps the comments read before it.
- The event parser does not reject duplicate keys or undefined aliases (pinned without a requirement, because
  YamlLint's own scope does not include these checks in the parser); the node model rejects duplicate keys with
  the position of the second key, which the configuration loader relies on.
- A leading byte order mark does not make the parser fail (pinned without a requirement); the library strips the
  mark from the text before linting anyway.

### Integration Pattern

YamlDotNet is consumed as a NuGet package reference of the `DemaConsulting.YamlLint` library, which flows to
the tool as a transitive runtime dependency, and by the OTS integration test project. Its use is confined to the
`SettingsLoader`, `SyntaxChecker`, and `DirectiveMap` units; no YamlDotNet type appears in a public signature
of the library. Each use creates its own `Parser`, `Scanner`, or `YamlStream` over the text of one document and
reads it to the end on one thread; no instance is shared, so concurrent uses are independent. No initialization,
configuration file, or disposal is required. Exceptions from the library never escape those units: they become
positioned configuration diagnostics or `syntax` problems.

YamlDotNet has no self-validation mode. The evidence for the behaviors that YamlLint depends on is the
integration test project `test/OtsSoftwareTests`, which exercises the library directly and does not reference the
YamlLint projects. The package version is pinned in `src/DemaConsulting.YamlLint` and in the OTS test project, and
the two must match; upgrading requires re-running the OTS tests and a review of this design.
