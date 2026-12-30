## SharpYaml Verification

This document provides the verification evidence for the SharpYaml OTS software item. Requirements for this OTS
item are defined in the SharpYaml OTS Software Requirements document.

### Required Functionality

SharpYaml is the YAML library used by the `DemaConsulting.YamlLint` library. YamlLint depends on it to report
the exact line and column of every key, value, comment, and syntax error, to fail on malformed input, to find
comments between the tokens, and to be used from many threads with independent instances. The token-based rules also
depend on it to read every token of a text with its offset. The places where the library is stricter or more lenient
than the reader that yamllint uses are recorded too, because the library compensates for them.

### Verification Approach

SharpYaml has no self-validation mode. It is verified by integration tests in the dedicated OTS test project
`test/OtsSoftwareTests` (`SharpYamlTests.cs`), which reference the SharpYaml package directly and not the
YamlLint projects. Each scenario describes a behavior that YamlLint relies on and that the tests confirm, by
reading the events, tokens, or syntax tree of small YAML texts and asserting on them. No files are needed. The
scenarios that record places where the library does less than YamlLint needs, or is stricter or more lenient than
yamllint, pin the behavior that the YamlLint units compensate for, so that a library update that changes it is
noticed.

### Test Scenarios

#### The assembly is the SharpYaml package

**Scenario**: The name and the informational version of the SharpYaml assembly are read.

**Expected**: The name is `SharpYaml` and the version is present. No version is named, so a newer release is accepted
while the scenarios below pass.

#### Block mapping keys and values carry 0-based positions

**Scenario**: A two-entry block mapping is read event by event.

**Expected**: The scalars are the keys and values in order, their start positions are 0-based (line 0 column 0,
line 0 column 13, line 1 column 0, line 1 column 6), and their end positions follow the last character of each
scalar (0:11, 0:16, 1:4, 1:10).

#### Flow mapping entries carry positions

**Scenario**: A flow mapping on one line is read.

**Expected**: The mapping is reported as flow style, and the scalars start in columns 1, 4, 7, and 10 of line 0 and
end in columns 2, 5, 8, and 11.

#### Scanner tokens carry 0-based positions

**Scenario**: A two-entry block mapping is read token by token with the scanner.

**Expected**: The scalar tokens start and end at the positions of the parser scalars, the value indicators start at
0:11 and 1:4, and the scalar offsets are 0, 13, 17, and 23.

#### CRLF input is numbered like LF input

**Scenario**: The same three-line document is read with LF and with CRLF line endings.

**Expected**: Every scalar has the same line and column in both.

#### Bad indentation throws a positioned exception

**Scenario**: A nested mapping followed by a key indented one space is read.

**Expected**: A YAML exception is thrown whose start is line 2, column 1, and whose reason is not empty and does not
carry the position prefix.

#### An unclosed flow sequence throws

**Scenario**: A flow sequence that is never closed is read with the parser.

**Expected**: A YAML exception is thrown whose start is line 1, column 0 and whose reason is `While parsing a node,
did not find expected node content.`

#### Tab indentation throws a YAML exception

**Scenario**: A nested mapping indented with a tab is read.

**Expected**: A YAML exception is thrown whose start line is at least 1 and whose reason is `Tabs cannot be used for
indentation.`

#### The scanner reads an unclosed flow sequence to the end of the stream

**Scenario**: A flow sequence that is never closed is read with the scanner and with the parser.

**Expected**: The scanner delivers its tokens to the stream end without a failure, and the parser throws.

#### Several documents parse

**Scenario**: Two documents separated by a document marker are read.

**Expected**: Two document starts appear without failure, and the second is on line 1 (0-based).

#### Syntax errors have the reasons that YamlLint repeats

**Scenario**: Six invalid texts are read: an unterminated single quote, a character that cannot start a token, a
mapping value after a mapping value, a block scalar followed by a badly indented line, a version directive glued to a
comment, and an unknown escape.

**Expected**: Each throws a YAML exception with the pinned reason.

#### A comment is the text between two tokens

**Scenario**: A comment on its own line and a trailing comment are read with the scanner, and the text between each
token and the next is taken by offsets.

**Expected**: Exactly two of these gaps hold a number sign: `# top` with its line break and ` # inline` with its
line break.

#### A comment ends before a carriage return and keeps trailing spaces

**Scenario**: A comment with two trailing spaces and a carriage return and line feed is read.

**Expected**: The text after the value is ` # c  ` followed by the carriage return and line feed.

#### A hash inside a scalar stays inside the token

**Scenario**: A hash inside a double-quoted, a single-quoted, and a literal block scalar is read.

**Expected**: Three scalar tokens hold the number sign, and the extent of each token covers it.

#### A comment in a block scalar header is inside the scalar extent

**Scenario**: A literal block scalar with a comment after its indicator is read.

**Expected**: The scalar token is literal and the comment starts inside its extent.

#### Tokens before a scanner failure are kept

**Scenario**: A comment followed by a quoted scalar that is never closed is read with the scanner.

**Expected**: The scanner fails at offset 11 with the reason of an unterminated quoted scalar, and the key before the
failure was delivered first.

#### The scanner fails on a multi-line plain scalar followed by a key

**Scenario**: A comment, a plain scalar on one line, and a mapping key on the next line are read with the scanner.

**Expected**: The scanner fails at the colon (offset 16) with `Mapping values are not allowed in this context.`, and
the scalar `word key` was delivered.

#### Comments glued to a token are rejected

**Scenario**: A comment directly after `]`, `}`, a single-quoted scalar, and a double-quoted scalar is read.

**Expected**: The scanner fails at the number sign with the reason that a comment must be separated by white space.

#### Flow collections that are not indented are rejected

**Scenario**: Flow collections whose closing indicator is at the indentation of the block are read.

**Expected**: The scanner fails at the closing indicator (offsets 14, 21, and 8) with the reason about the
indentation of flow content and closing indicators.

#### Quoted scalar continuations that are not indented are rejected

**Scenario**: A single-quoted and a double-quoted scalar whose second line is not indented are read.

**Expected**: The scanner fails at the opening quote with the reason that a continuation must be indented.

#### Flow content that is not indented is rejected

**Scenario**: A plain scalar, a quoted scalar, and a comma at the start of a line of a flow sequence that is not
indented are read.

**Expected**: The scanner fails with the reason about the indentation of flow content for all three.

#### A tab after a value indicator is accepted

**Scenario**: The text `a:` followed by a tab and `1` is read.

**Expected**: No failure, and the scalars `a` and `1` are read.

#### Control characters and line separators follow YAML 1.2

**Scenario**: A control character, and the next line, line separator, and paragraph separator characters inside
scalars, are read.

**Expected**: The control character is rejected, and the separators stay part of the scalar text.

#### A block scalar ending in spaces without a line break

**Scenario**: A literal block scalar at the end of the text whose last line holds three spaces and no line break is
read.

**Expected**: The value is `x`, a line feed, a space, and a line feed.

#### The parser accepts duplicate keys, undefined aliases, and tags that are not URIs

**Scenario**: A mapping with the same key twice, a value that is an alias to an anchor that is not defined, and a
verbatim tag that is not a URI are read.

**Expected**: All four scalars arrive with the second key on line 1; one alias event with the name appears and is not
a node event; the tags are delivered as written. Nothing is thrown.

#### Tags are resolved

**Scenario**: A core tag, a local tag, and a tag of a handle that a directive defines are read.

**Expected**: The tags are `tag:yaml.org,2002:str`, `!local`, and `tag:x,2000:c`.

#### A leading byte order mark does not fail

**Scenario**: A text that starts with the byte order mark character followed by a mapping is read.

**Expected**: The stream parses and holds one mapping.

#### Deeply nested flow input parses without exhausting the stack

**Scenario**: A flow sequence nested 999 levels deep is read on a thread with a 256 KiB stack, so that any
recursion in the parser would fail, and then one nested 1,001 levels deep.

**Expected**: The first is read without an exception and the deepest level seen is 999; the second is refused with a
YAML exception about the nesting depth. The wait for the parsing thread is bounded at 60 seconds and fails the test
with an explicit message when it expires, so a parser that never finishes cannot hang the test run; the parsing thread
is a background thread, so it cannot keep the test host alive.

#### The default nesting limit is 64 levels

**Scenario**: A flow sequence nested 100 levels deep is read with the default limit.

**Expected**: A YAML exception is thrown whose reason names 64.

#### Independent parsers give identical results on many threads

**Scenario**: The same document is parsed by independent parser instances from up to 16 threads, 200 times.

**Expected**: Every result, as a list of values with their positions, equals the sequential result.

#### The scanner reports every kind of token

**Scenario**: A text with two directives, a document start and end, a block mapping and sequence, a flow sequence and
mapping, an explicit key, an alias, an anchor, a tag, and a scalar is read with the scanner.

**Expected**: Exactly the token kinds that the token view maps appear: anchor, alias, block end, block entry, block
mapping start, block sequence start, document end, document start, flow entry, flow mapping end and start, flow
sequence end and start, key, scalar, stream end and start, tag, tag directive, value, and version directive.

#### Token offsets count UTF-16 units

**Scenario**: A quoted key that holds a character outside the Basic Multilingual Plane is read, followed by a colon.

**Expected**: The value indicator has the offset 4, which is the position of the colon in the text: the character
counts twice.

#### Indicators have an extent

**Scenario**: A text with a version directive, a document start, a simple key, an explicit key, a value, a block
entry, a flow entry, flow brackets and braces, and a document end is read.

**Expected**: Simple keys are empty and the explicit key is one character; the value, block entry, flow entry,
brackets, and braces are one character; the document start and end are three characters and the directive covers its
text.

#### The end of the stream is on the line after the last line

**Scenario**: The text `a: 1` without a final line break is read.

**Expected**: The stream end has the offset 4 and the mark line 1, column 0.

#### The syntax tree gives the comments (pinned, no requirement)

**Scenario**: A text with a comment on its own line and a trailing comment is parsed into a syntax tree with trivia,
and an unclosed flow sequence is parsed too.

**Expected**: The comments are `# top` and `# inline`, and the second text throws.

#### The node model removes a key and writes the mapping back (pinned, no requirement)

**Scenario**: A configuration with an `ignore` block scalar is loaded, the key is removed, and the mapping is
written.

**Expected**: The other keys remain, in order, with their values.
