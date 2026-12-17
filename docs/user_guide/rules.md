# Rules

Every rule has a name, a level, and optionally options. All 23 rules of yamllint are checked, and
`yamllint help <rule>` explains each one: what it checks, its options with their defaults, a failing and a corrected
example, and how to fix the problem.

## The Rules

The columns `default` and `relaxed` give the level of the rule in each preset (`off` reports nothing). The column
`Fix` tells whether `yamllint --fix` fixes the problems of the rule: `yes` fixes them all, `partial` fixes most and
leaves a few forms reported, `unsafe` fixes them only with `--unsafe-fixes` because the fix changes how a value is
written or the order of keys, and `no` is never fixed; see *Fixing Files*.

| Rule | Checks | `default` | `relaxed` | Fix |
| --- | --- | --- | --- | --- |
| `line-length` | Lines longer than `max` (default 80) characters | error | warning | partial |
| `trailing-spaces` | Spaces or tabs at the end of a line | error | error | partial |
| `new-line-at-end-of-file` | A missing line break at the end of the file | error | error | partial |
| `new-lines` | A line break style other than `type` (`unix`, `dos`, `platform`) | error | error | yes |
| `empty-lines` | More than `max` blank lines in a row, or at the start or end | error | warning | partial |
| `document-start` | A document that does not start with `---` (or does, if forbidden) | warning | off | partial |
| `document-end` | A document that does not end with `...` (or does, if forbidden) | off | off | partial |
| `colons` | Spaces before a colon or too many after it, and after a question mark | error | warning | yes |
| `commas` | Spaces before a comma, or too few or too many after it | error | warning | yes |
| `hyphens` | More than 1 space after the hyphen of a list entry | error | warning | yes |
| `indentation` | A line not indented like its level | error | warning | partial |
| `braces` | A forbidden flow mapping `{...}`, or spaces inside the braces | error | warning | partial |
| `brackets` | A forbidden flow sequence `[...]`, or spaces inside the brackets | error | warning | partial |
| `comments` | A comment with no space after `#`, or too close to its content | warning | off | yes |
| `comments-indentation` | A comment on its own line not indented like the content around it | warning | off | yes |
| `truthy` | A plain `yes`, `no`, `on`, `off`, or other boolean spelling not allowed | warning | off | unsafe |
| `octal-values` | A plain number such as `010` or `0o10` that a loader may read as octal | off | off | unsafe |
| `float-values` | A float such as `.5`, `10e-6`, `.nan`, or `.inf` that an option forbids | off | off | unsafe |
| `empty-values` | A mapping value or a hyphen with no content, which loads as null | off | off | partial |
| `anchors` | An alias of an undeclared anchor; with options, a repeated or unused anchor | error | error | partial |
| `key-duplicates` | A key that a mapping has more than once | error | error | no |
| `key-ordering` | A key that sorts before the key before it, by Unicode code point | off | off | unsafe |
| `quoted-strings` | A string that is not quoted, wrongly quoted, or redundantly quoted | off | off | partial |

In the `relaxed` preset `braces` and `brackets` allow `max-spaces-inside: 1`, `indentation` uses
`indent-sequences: consistent`, and `line-length` uses `allow-non-breakable-inline-mappings: true`.

The always-on `syntax` problem reports YAML that cannot be parsed. It is not one of the 23 rules and cannot be
configured; its column is approximate for some errors, and only `# yamllint disable-file` suppresses it. The topic
`yamllint help syntax` explains how to fix it. `yamllint help rules` shows the same table for the installed version.

## Rule Options

A rule is set in the `rules` section of the configuration (see *Configuration*). These are the options of the rules,
with their defaults in parentheses:

- `line-length`: `max` (80), `allow-non-breakable-words` (`true`), and `allow-non-breakable-inline-mappings` (`false`).
- `new-lines`: `type` (`unix`; `dos` or `platform`).
- `empty-lines`: `max` (2), `max-start` (0), and `max-end` (0).
- `document-start`, `document-end`: `present` (`true`; `false` forbids the marker).
- `colons`: `max-spaces-before` (0) and `max-spaces-after` (1).
- `commas`: `max-spaces-before` (0), `min-spaces-after` (1), and `max-spaces-after` (1).
- `hyphens`: `max-spaces-after` (1).
- `indentation`: `spaces` (`consistent`; or a whole number from 1), `indent-sequences` (`true`; `false`, `whatever`, or
  `consistent`), and `check-multi-line-strings` (`false`).
- `braces` and `brackets`: `forbid` (`false`; `true` or `non-empty`), `min-spaces-inside` (0),
  `max-spaces-inside` (0), `min-spaces-inside-empty` (-1), and `max-spaces-inside-empty` (-1).
- `comments`: `require-starting-space` (`true`), `ignore-shebangs` (`true`), and `min-spaces-from-content` (2).
- `comments-indentation`: no options.
- `truthy`: `allowed-values` (`['true', 'false']`; a list of the 18 words `yes`, `Yes`, `YES`, `no`, `No`, `NO`,
  `true`, `True`, `TRUE`, `false`, `False`, `FALSE`, `on`, `On`, `ON`, `off`, `Off`, `OFF`; write them quoted, as
  yamllint requires, because an unquoted `on` or `true` is a boolean) and `check-keys` (`true`).
- `octal-values`: `forbid-implicit-octal` (`true`) and `forbid-explicit-octal` (`true`).
- `float-values`: `require-numeral-before-decimal`, `forbid-scientific-notation`, `forbid-nan`, and `forbid-inf` (all
  `false`).
- `empty-values`: `forbid-in-block-mappings`, `forbid-in-flow-mappings`, and `forbid-in-block-sequences` (all `true`).
- `anchors`: `forbid-undeclared-aliases` (`true`), `forbid-duplicated-anchors` (`false`), and
  `forbid-unused-anchors` (`false`).
- `key-duplicates`: `forbid-duplicated-merge-keys` (`false`).
- `key-ordering`: `ignored-keys` (an empty list of regular expressions; a key that one of them matches anywhere is left
  out of the check).
- `quoted-strings`: `quote-type` (`any`; `single`, `double`, or `consistent`), `required` (`true`; `false` or
  `only-when-needed`), `extra-required` and `extra-allowed` (empty lists of regular expressions; `extra-required`
  is not allowed with `required: true`, and `extra-allowed` only with `only-when-needed`), `allow-quoted-quotes`
  (`false`), and `check-keys` (`false`). A string needs quotes when it would load as another type (`"true"`, `"8080"`,
  `"2001-01-01"`, `""`) or would not read back as the same plain text.

Every option that counts spaces is an unquoted whole number from -1 up, and -1 switches that check off. For the
empty-collection options of `braces` and `brackets`, -1 means that the option for a collection that is not empty
applies. The `forbid` option takes `true`, `false`, or the word `non-empty`; `present`, `require-starting-space`,
`ignore-shebangs`, the options of `anchors` and `key-duplicates`, `allow-quoted-quotes`, and `check-keys` take
`true` or `false`. A value below -1, a fraction, a quoted number, or a word where a number is
expected is a configuration error that names the option. `spaces` of `indentation` is a whole number from 1 or the word
`consistent`, and `indent-sequences` takes `true`, `false`, `whatever`, or `consistent`.
