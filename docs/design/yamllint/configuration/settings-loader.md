### SettingsLoader

![Configuration Structure](ConfigurationView.svg)

#### Purpose

`SettingsLoader` reads a yamllint-format configuration from the events of the SharpYaml parser, builds a small node
tree from them, maps it to
`YamlLintSettings`, and reports every error with its file, and with its line and column when the error has a
position. It resolves `extends`, reads the
ignore files, converts the options of every rule to `OptionValue` and has the implemented rules validate them.
It is the only unit of the subsystem that uses SharpYaml.

#### Data Model

- `SettingsLoadResult` (public sealed immutable class): `Settings` (or `null`), `Diagnostics`, and `Succeeded`.
  Settings are present exactly when there are no diagnostics.
- `SettingsDiagnostic` (public sealed immutable class): `Message`, `FilePath`, `Line`, `Column` (1-based, `null`
  when the problem has no position), and a `ToString` in the form `file(line,column): error: message`.
- `LoadContext` (private record): the source name, the base directory for relative paths, and the chain of full
  paths of the files being loaded, for cycle detection.
- `YamlNode`, `YamlScalarNode`, `YamlSequenceNode`, `YamlMappingNode` (internal classes), and `YamlNodeReader` (internal
  static class): the node tree of one configuration document with the 1-based start and end position of each node, and
  the reader that builds it from the events of `ParsedEvents`. SharpYaml has no node model that reports positions and
  rejects duplicate keys, so the reader does it: a mapping key that appears twice is an error at the second key
  (`Duplicate key`), an alias to an anchor that is not defined is an error at the start of the text (as before), an
  alias shares the node of its
  anchor and is never expanded, a document that nests deeper than 100 levels is an error, and a text with more than one
  document or no content is reported as before (the empty node of an empty document is placed where the next token ends,
  as the reader before SharpYaml placed it). The marks are mapped back from the relaxed copy of the text, so that
  every position is a position of the file.
- `SettingsLoader` is a static partial class in three files: the entry points, the document mapping, and `extends`;
  the rules (`SettingsLoader.Rules.cs`); the ignored paths, file patterns, and locale (`SettingsLoader.Ignore.cs`).

#### Key Methods

**Parse(yaml, sourceName, baseDirectory)**, **ParseConfigData(data, baseDirectory)**, and
**LoadFileAsync(path, cancellationToken)**: The entry points. `ParseConfigData` returns a preset for the text
`default` or `relaxed` (ignoring surrounding white space) and otherwise parses the data with the source name
`<config-data>`. `LoadFileAsync` reads the file, with byte order marks honored, and uses the directory of the file
for relative paths. A file that cannot be read is a diagnostic with the file name and no position.

**Document mapping** (algorithm): (1) drop a leading byte order mark; (2) read the events through `ParsedEvents` and
build the node tree with `YamlNodeReader`; a `YamlException` (bad syntax, a repeated key, an undefined alias, a
nesting deeper than the limit) is reported at the start that the exception carries, mapped back to the text and made
1-based, with the reason in the words of the former reader, and any other failure of the parser (a global tag that is
not a URI) at the end of the last event that was read, or at 1:1; (3) no document, or a null document, is an empty
configuration; more than one document, or a root that is not a mapping, is an error; (4) resolve `extends` first;
(5) map the other keys in document order: `rules`, `ignore`, `ignore-from-file`, `yaml-files`, `locale`; any other
key is an error that lists the valid keys; (6) apply the resulting layer on top of the extended settings with
`SettingsOverlay`. The settings of a file that extends nothing are those of a new `YamlLintSettings`: no rule is
enabled. An empty file is valid and enables nothing.

**Extends**: the value must be non-empty text. The names `default` and `relaxed` select the presets (even when a
file of that name exists). Anything else is a path, resolved against the directory of the file that extends it
(for text without a file, against the base directory or the current directory). A path that is already in the
chain is a cycle and an error at the `extends` value; a file that cannot be read is an error at the value. The
extended file is loaded the same way, with its own errors collected separately and returned after those of the
extending file.

**Rules**: `rules` must be a mapping (an empty `rules:` is accepted). Each key must be one of the 23 rule names; an
unknown name is an error at the key whose message suggests the closest name within an edit distance of two and points to
`yamllint help rules`. A value is `enable`, `disable`, or a mapping; anything else is an error at the value. In a
mapping, `level` must be `error` or `warning`, `ignore` and `ignore-from-file` are the rule's ignored paths (never
both), and every other key is an option. An option value is converted by style and spelling: a quoted scalar is text; an
unquoted word that YAML 1.1 reads as a boolean (`true`, `false`, `yes`, `no`, `on`, `off`, each in lower case, with a
capital letter, or in upper case) is a boolean, as in yamllint, which loads its configuration with YAML 1.1; an unquoted
whole number is an integer (a number outside the range of an integer stays text, so the rule reports it); another
unquoted scalar is text; a sequence of scalars is a list; null, a mapping, and a sequence with a non-scalar are errors.
Every list option of yamllint holds text, so an item of a list that is an unquoted boolean word or number is an error at
the item that names the option and shows the quoted spelling (`'on'`). Each converted value records the line and column
where it was written.

**Option validation**: after the mapping of a rule is read, `RuleCatalog.Create(id, options)` is called. For an
implemented rule it returns every option problem (unknown option, wrong type, out of range, wrong choice), and the
loader reports each as an error at the position of the option's value, prefixed with the rule name and followed by
a pointer to `yamllint help <rule>`. For a rule that is not implemented, creation accepts the options unchecked.
Only the options of the file being read are validated, so the position of an error is always in that file.

**Ignored paths**: `ignore` is a block string (one pattern per line) or a list of strings; `ignore-from-file` is a
path or a list of paths, read relative to the base directory of the file, each file contributing its lines. Every
unreadable file is reported at its own item. A mapping that gives both forms is an error at the key that comes
second in the file, whichever form that is. `yaml-files` must be a list of strings. `locale` must be text.

**Text values**: wherever a setting needs text (an ignore pattern or block, an ignore file path, a `yaml-files` pattern,
and `locale`), the node must be a scalar that is text: a quoted, literal, or folded scalar always is, and an unquoted
scalar is text unless YAML would read it as null, a YAML 1.1 boolean (`true`, `on`, `no`, and the like), or a number (an
integer, a floating-point number, `.inf`, `.nan`, or a hexadecimal or octal integer). An unquoted `locale: true` or a
`yaml-files` item `1` is therefore a shape error at the node, with the message of the setting, instead of being read as
the text `true` or `1`. Quote the value to use such text.

**Error order**: the errors of a file are sorted by line and column (stably), followed by the errors of the files
that it extends in the order in which they were reached. A configuration with any error returns no settings.

#### Error Handling

Configuration problems are data (`SettingsDiagnostic`), never exceptions. Programming errors throw:
`ArgumentNullException` for `null` text or data, and `ArgumentNullException` or `ArgumentException` for a `null` or
empty path. `LoadFileAsync` throws `OperationCanceledException` when its token is canceled; the other entry points
are synchronous and not cancelable. I/O errors while reading a file (`IOException`, `UnauthorizedAccessException`,
`NotSupportedException`, and invalid paths) become diagnostics.

#### Dependencies

- **SharpYaml** (OTS) — `Parser`, its events, `Mark`, and `YamlException`, through `ParsedEvents` of the Rules
  subsystem.
- **SettingsModel** — the presets, the overlay, and the model that is returned.
- **RuleCatalog** (Rules subsystem) — rule names, rule creation, and option validation.
- **OptionValue** (Rules subsystem) — the converted option values.
- **IgnorePatternSet** (FileSelection subsystem) — the ignored paths.
- **.NET BCL** — file reading and paths.

#### Callers

- **LintCommand** (tool) — loads the configuration that the user named or that was
  discovered.
- Applications that embed the library.
