## YamlDotNet Verification

This document provides the verification evidence for the YamlDotNet OTS software item. Requirements for this OTS
item are defined in the YamlDotNet OTS Software Requirements document.

### Required Functionality

YamlDotNet is the YAML library used by the `DemaConsulting.YamlLint` library. YamlLint depends on it to report
the exact line and column of every key, value, comment, and syntax error, to fail on malformed input, to report
comments only where a comment is written, to load configuration files into a node model that rejects duplicate
keys, and to be used from many threads with independent instances. The token-based rules also depend on it to read
every token of a text with its offset, and every comment with its place between the tokens.

### Verification Approach

YamlDotNet has no self-validation mode. It is verified by integration tests in the dedicated OTS test project
`test/OtsSoftwareTests` (`YamlDotNetTests.cs`), which reference the YamlDotNet package directly and not the
YamlLint projects. Each scenario describes a behavior that YamlLint relies on and that the tests confirm, by
reading the events, tokens, or nodes of small YAML texts and asserting on them. No files are needed. The
scenarios that record places where the library does less than YamlLint needs or fails in an unexpected way pin the
behavior that the YamlLint units compensate for, so that a library update that changes it is noticed. The
scenarios without a requirement record library behavior (accepted duplicate keys and undefined aliases in the
event parser, a leading byte order mark, deep nesting, parallel use) and are accepted as valid tests.

### Test Scenarios

#### Block mapping keys and values carry 1-based positions

**Scenario**: A two-entry block mapping is read event by event.

**Expected**: The scalars are the keys and values in order, their start positions are 1-based (line 1 column 1,
line 1 column 14, line 2 column 1, line 2 column 7), and their end positions follow the last character of each
scalar (1:12, 1:17, 2:5, 2:11).

#### Flow mapping entries carry positions

**Scenario**: A flow mapping on one line is read.

**Expected**: The mapping is reported as flow style, and the scalars start in columns 2, 5, 8, and 11 of line 1 and
end in columns 3, 6, 9, and 12.

#### Scanner tokens carry 1-based positions

**Scenario**: A two-entry block mapping is read token by token with the scanner.

**Expected**: The scalar tokens start at line 1 column 1, line 1 column 14, line 2 column 1, and line 2 column 7 and
end at 1:12, 1:17, 2:5, and 2:11, and the value indicators start at 1:12 and 2:5.

#### Scalar nodes of the node model carry positions

**Scenario**: A two-entry block mapping is loaded into the node model.

**Expected**: The key and value scalar nodes start at the same 1-based positions as the parser scalars and end at the
same end positions.

#### CRLF input is numbered like LF input

**Scenario**: The same three-line document is read with LF and with CRLF line endings.

**Expected**: Every scalar has the same line and column in both.

#### Bad indentation throws a positioned exception

**Scenario**: A nested mapping followed by a key indented one space is read.

**Expected**: A YAML exception is thrown whose start is line 3, column 2, and whose message is not empty.

#### An unclosed flow sequence throws

**Scenario**: A flow sequence that is never closed is read with the parser.

**Expected**: A YAML exception is thrown whose start is line 2, column 1.

#### Tab indentation throws a YAML exception

**Scenario**: A nested mapping indented with a tab is read.

**Expected**: A YAML exception is thrown and its start has a line of at least 1.

#### The scanner fails on an unclosed flow sequence without a position

**Scenario**: A flow sequence that is never closed is read with the scanner.

**Expected**: Tokens are delivered, then an `InvalidOperationException` is thrown instead of a YAML exception, so
a caller must treat any exception from the scanner as a failure.

#### Several documents parse

**Scenario**: Two documents separated by a document marker are read.

**Expected**: Two document starts appear without failure, and the second is on line 2.

#### Comments are reported with text, inline flag, and position

**Scenario**: A comment on its own line and a trailing comment are read with a scanner that reports comments.

**Expected**: Two comment tokens appear with the texts `top` and `inline`, the inline flags false and true, and
the positions 1:1 and 2:6.

#### A hash inside a scalar is not a comment

**Scenario**: A hash inside a double-quoted, a single-quoted, and a literal block scalar is read.

**Expected**: No comment token appears.

#### Tokens before a scanner failure are kept

**Scenario**: A comment followed by an unclosed flow sequence is read with the scanner.

**Expected**: The scanner fails, and the comment before the failure was delivered first.

#### Error tokens are reported without end on an invalid multi-line plain scalar

**Scenario**: A comment, a plain scalar on one line, and a mapping key on the next line are read with the scanner,
which is asked for at most 100 tokens.

**Expected**: The comment is delivered, error tokens follow, the limit of 100 tokens is reached, and no stream end
token appears, so a caller must stop at the first error token.

#### The node model maps block and flow collections with positions

**Scenario**: A block mapping that holds a flow mapping and a flow sequence is loaded.

**Expected**: The structure is mapped, the flow styles are reported, and the key and the flow mapping and sequence
nodes start at 3:3, 2:6, and 3:6.

#### The node model distinguishes scalar styles

**Scenario**: One value of each style (plain, double-quoted, single-quoted, literal) is loaded.

**Expected**: The styles are reported as such and the literal value keeps its line feed.

#### A duplicate key is rejected at the second key

**Scenario**: A mapping with the same key twice, the second on line 3, is loaded.

**Expected**: A YAML exception is thrown whose start is line 3, column 1.

#### Empty and comment-only input loads as no document

**Scenario**: Empty text, blank lines, and a comment-only text are loaded.

**Expected**: The stream has no document.

#### The parser accepts duplicate keys (pinned, no requirement)

**Scenario**: A mapping with the same key twice is read with the parser.

**Expected**: All four scalars arrive, and the second occurrence has its own position on line 2.

#### The parser accepts an undefined alias (pinned, no requirement)

**Scenario**: A value that is an alias to an anchor that is not defined is read.

**Expected**: One alias event appears and nothing is thrown.

#### A leading byte order mark does not fail (pinned, no requirement)

**Scenario**: A text that starts with the byte order mark character followed by a mapping is read.

**Expected**: The stream parses and holds one mapping.

#### Deeply nested flow input parses without exhausting the stack (pinned, no requirement)

**Scenario**: A flow sequence nested 1,000 levels deep is read on a thread with a 256 KiB stack, so that any
recursion in the parser would fail.

**Expected**: Reading finishes without an exception, and the deepest level seen is 1,000. The wait for the parsing
thread is bounded at 60 seconds and fails the test with an explicit message when it expires, so a parser that never
finishes cannot hang the test run; the parsing thread is a background thread, so it cannot keep the test host alive.

#### Independent parsers give identical results on many threads (pinned, no requirement)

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

**Expected**: The value indicator has the offset 4 and the column 5: the character counts twice in both.

#### Indicators have an extent and some tokens have none

**Scenario**: A text with a version directive, a document start, a simple key, an explicit key, a value, a block
entry, a flow entry, flow brackets and braces, and a document end is read.

**Expected**: Simple keys are empty and the explicit key is one character; the value, block entry, and flow entry
are one character; brackets, braces, the document end, and the directive have an end equal to their start; the document
start is three characters.

#### The end of the stream is on the line after the last line

**Scenario**: The text `a: 1` without a final line break is read.

**Expected**: The stream end has the offset 4 and the mark line 2, column 1.

#### Token start offsets never decrease

**Scenario**: Five texts with block and flow collections, an explicit key, directives and several documents, anchors,
aliases, tags, a block scalar, and nested block mappings are read.

**Expected**: No scanner failure, and, leaving the comments out, every token starts at or after the one before it.

#### A tab after a value indicator is accepted

**Scenario**: The text `a:` followed by a tab and `1` is read.

**Expected**: No failure, and the scalars `a` and `1` are read.

#### A comment in a block scalar header is reported before the scalar

**Scenario**: A literal block scalar with a comment after its indicator is read.

**Expected**: The comment comes before the scalar in stream order and starts inside the extent of the scalar.

#### A comment ends before a carriage return and keeps trailing spaces

**Scenario**: A comment with two trailing spaces and a carriage return and line feed is read.

**Expected**: The comment starts at the number sign (offset 5) and ends after the trailing spaces (offset 10).

#### A comment glued to a closing bracket is an error token

**Scenario**: A flow sequence directly followed by a comment without white space is read, with a bound on the number
of tokens because error tokens can repeat.

**Expected**: An error token is among the tokens.
