# Migrating from Python yamllint

YamlLint is a .NET replacement for Python's yamllint, and for yamlfix when it fixes files. It keeps the configuration
format, the rule names and options, the messages, and the `# yamllint` directives of yamllint, so a project can move
without rewriting its configuration. This chapter lists what stays the same, what is different on the command line, how
`--fix` replaces yamlfix, and the known differences in the checks. Both tools use the command name `yamllint`; see
*Installation* for how to keep them apart. The built-in help has a short version of this chapter: `yamllint help
migration`.

## What Stays the Same

- **Configuration files.** `.yamllint`, `.yamllint.yaml`, and `.yamllint.yml` are found the same way, in the current
  directory and then each parent, and use the same keys: `extends` (`default` or `relaxed`, or another file), `rules`,
  `ignore`, `ignore-from-file`, and `yaml-files`.
- **Rules.** All 23 rules have the names, options, defaults, and levels of yamllint 1.38, and report the same
  messages and positions except for the cases listed under *Known Differences*.
- **Directives.** `# yamllint disable`, `enable`, `disable-line`, and `disable-file`, with `rule:<id>` words, work in
  the same way.
- **Quoted words in the configuration.** As in yamllint, a configuration that writes an option that needs text as an
  unquoted YAML 1.1 boolean, such as `truthy: allowed-values: [on, off]`, is rejected with the file, line, and column;
  write `['on', 'off']`. A boolean option accepts `yes` and `on` as well as `true`.
- **Formats and exit codes.** The `standard`, `parsable`, and `github` formats, `-c`, `-d`, `-s`, `--no-warnings`, and
  `--list-files` behave as in yamllint, and the exit codes are 0, 1, and 2 (warnings only, with `--strict`).

## Command-Line Differences

- **Formats.** `-f json` is added. As in yamllint, `-f auto` is the default and chooses `github` under GitHub Actions
  (`GITHUB_ACTIONS` is `true`), so `-f github` is not needed in a workflow; otherwise it chooses `standard`. There is no
  `colored` format, so `auto` never colors the output.
- **No standard input.** The `-` argument that reads YAML from standard input is not supported; pass file or folder
  paths.
- **Configuration search.** The search for a configuration file does not stop at the home directory, and the
  `YAMLLINT_CONFIG_FILE` environment variable and the user-level configuration file are not consulted. The `locale`
  key is accepted and not used.
- **More options.** `--fix`, `--dry-run`, `--unsafe-fixes`, `--silent`, `--log`, `--validate`, `--results`, `--depth`,
  and the `help`
  command are added.
- **Messages.** `standard` prints a summary and pointers to `yamllint help <rule>` after the problems.

## Replacing yamlfix

`yamllint --fix` does the work of yamlfix with the rules of the configuration that lints the files. There is no
separate formatter configuration: the rules and options in `.yamllint.yaml` decide what is fixed, so a file that is
fixed also lints clean for the problems that have a fix. A rule that is disabled, a file that a rule ignores, and a line
that a directive switches off are not changed. The settings of yamlfix are not read; express the style that you want
as yamllint rules, for example `quoted-strings`, `line-length`, `indentation`, and `document-start`.

`--fix` refuses any fix that would change what the YAML loads to, and never changes a file that does not parse. Use
`yamllint --fix --dry-run .` to review the changes first, and see *Fixing Files* for what is fixed.

**Differences from yamlfix.** yamlfix rewrites how some values are written by default, for example the truthy words. A
plain `yamllint --fix` changes formatting only, and never a value: the data must be
identical under YAML 1.1 and under YAML 1.2, where `yes` is text and `010` is the number 10. The fixes that rewrite a
value or sort keys (`truthy`, `octal-values`, `float-values`, and `key-ordering`) are an opt-in: add `--unsafe-fixes`,
preferably after `--dry-run`. A repeated key (`key-duplicates`) is never fixed, with or without the option, because
every
fix deletes or merges data; resolve it by hand.

## Moving a Project

1. Install the tool in a local tool manifest (see *Installation*).
2. Run `yamllint .` with the existing configuration, and compare the problems with those of the Python tool. Differences
   are the cases listed under *Known Differences*.
3. Run `yamllint --fix --dry-run .` to review the fixes, then `yamllint --fix .` to apply them. Add `--unsafe-fixes`
   only when you also want values rewritten and keys sorted.
4. Replace the CI step with `yamllint --strict .`, or with `yamllint -f github --strict .` for annotations.

## Known Differences

The rules report the message and position of Python's yamllint 1.38. The differences that are known are these:

- A file that does not parse is checked up to the error, and a few findings near the error can differ: yamllint holds
  back the last tokens before an error, and the YAML parser of this tool is stricter in some places (for example a
  comment that follows a plain scalar and is followed by more text) and reports its error earlier.
- The YAML parser follows YAML 1.2 where PyYAML follows YAML 1.1, so the library adds PyYAML's rules for the places
  where the two differ most: a tab where a token can start (`a:<tab>1`, `[ots]<tab>`), a bare document after `...`, a
  colon without a key, a `?` or a colon where PyYAML does not expect one in a flow collection, an anchor name with a
  character other than a letter, a digit, a hyphen, or an underscore, and a malformed `%YAML` directive are reported
  as `syntax` problems at the position and with the reason of yamllint, and the file is not fixed. A few rare texts
  that PyYAML rejects are still accepted: a tag with a character that PyYAML cannot read (`!]!str`), an anchor name
  that PyYAML ends at a colon in other places than before a second key (`key: &a: x`), and a directive in the
  content of a top-level block scalar.
- A single line without a final line break gets line 1 from `document-end`, where yamllint reports line 0.
- **Layouts of YAML 1.1 that YAML 1.2 does not allow.** The YAML parser follows YAML 1.2 and does not make exceptions.
  The following layouts are a `syntax` problem, although PyYAML (and so yamllint) accepts them. Each entry names the
  production of the YAML 1.2 specification that makes it invalid, and says how to write it. The previous version of the
  tool, which used the parser YamlDotNet, accepted some of them (a single-quoted continuation, `}` or `'` followed by
  a comment, content of a flow collection at the indentation of its block, an alias key, and tag characters in block
  context).
  - *Flow content or a closing indicator at or left of the indentation of its block*: `args: [` / `  "x"` / `]`, or
    `args: [` / `"x",` / `  ]`. The lines of a flow collection must be indented more than the block that holds it
    (`s-flow-line-prefix(n)`, in `s-l+flow-in-block(n)`). Indent the lines, or write the closing indicator after the
    last item. A plain scalar that continues a flow collection on such a line was already a `syntax` problem. The
    `indentation` fix refuses to move a closing bracket to the indentation of its key, because the result would not
    parse.
  - *A quoted scalar with an unindented continuation line*: `key: "first line` / `continued"`, and the same with single
    quotes. The continuation lines must be indented (`s-flow-line-prefix(n)` in `s-double-next-line(n)` and
    `s-single-next-line(n)`; the yaml-test-suite case QB6E). The message names the continuation line: `continuation
    line of a quoted scalar must be indented more than its key`. Indent the lines further, or use a block scalar (`|`
    or `>`). A tab does not indent a continuation line (the yaml-test-suite case DK95, number 01).
  - *A comment that is glued to a token*: `{a: 1}# note`, `'a'# note`, `[a]# note`, `"a"# note`, `[a,#c`. A comment must
    be separated from the token before it by white space (`s-b-comment` requires `s-separate-in-line`).
  - *An alias key written `*a:`*. A colon is a valid character of the name of an alias (`ns-anchor-char`), so the alias
    is `a:`. Write a space before the colon: `*a : value`.
  - *Characters in a tag*: `!`, `,`, `[`, `]`, `{`, and `}` after the handle (`!!m,ap`, `!a[`, `!!map!`), and the tag
    `!!` without a suffix. A shorthand tag is a handle and one or more `ns-tag-char`, and that production excludes the
    exclamation mark and the flow indicators (`c-ns-shorthand-tag`). A tag that is directly followed by a comma
    (`a: !a, x`) was already a `syntax` problem.
  - *Control characters*: the null character, the vertical tab, and the form feed. They are not `c-printable`.
  - *A `%YAML` or `%TAG` directive after the content of a document without `...` between them* (the yaml-test-suite
    cases EB22, RHX7, 9HCY, and MUS6 are error cases; `l-directive-document`). Write `...` before the directive. This
    was a `syntax` problem in the previous version too.
  - These layouts are rare in real files: of the 7,234 YAML files of the repositories that were used to compare this
    tool with the previous version, none of the 4,766 files of the DEMA repositories uses one, and 5 of 2,468 files of
    other projects (Kubernetes manifests with a closing bracket in the column of its key) do.
- The next line, line separator, and paragraph separator characters (U+0085, U+2028, U+2029) are line breaks, as they
  are for PyYAML and were for the previous version, although YAML 1.2 reads them as ordinary characters. A text that
  holds one inside a plain scalar, a key, a double-quoted scalar, a comment, a block scalar, or a flow collection is
  a `syntax` problem, as before.
- A document that nests collections more than 1,000 levels deep is a `syntax` problem, and a configuration file that
  nests more than 100 levels is a configuration error.
- A comment on the last line of a file that has no final line break is checked, where yamllint can miss it.
- A carriage return that is not followed by a line feed, at the end of a file, is not a line break for the line rules,
  and the YAML parser reads it as one.
- A value below -1 for an option that counts spaces is a configuration error; yamllint accepts it and then reports
  every line. The same holds for a `spaces` of `indentation` below 1.
- With `check-multi-line-strings`, a blank line with a carriage return inside a multi-line scalar is not a continuation
  line for `indentation`, where yamllint reports it as not indented in a file with carriage return line feed endings.
- The scanner of the YAML parser reads `{key:}` and `[key:]` as a plain key that ends with a colon; the rules for
  truthy, octal, and float values check the key without the colon, and `empty-values` treats `{key:}` as an empty value,
  as yamllint does.
- `key-ordering` compares keys by Unicode code point, as yamllint documents. Python on Windows compares characters
  outside the Basic Multilingual Plane by their UTF-16 units, so it can order such keys differently. The `locale`
  option of yamllint, which sorts by locale, is not supported.
- The patterns of `ignored-keys`, `extra-required`, and `extra-allowed` are .NET regular expressions, searched anywhere
  in the text. They agree with Python's for common patterns, but a pattern with Python-only syntax, such as
  `(?P<name>...)`, is a configuration error. A pattern that cannot finish in two seconds does not match.
- `quoted-strings` decides that a string needs quotes with the scanner of this tool, so a string with an unusual
  character, such as a raw U+0085, can be decided differently. `anchors` accepts more characters in an anchor name than
  yamllint, and the rules after a character that only one of the scanners rejects are checked differently.
- `required: only-when-needed` treats a string that holds a tab as needing quotes, as yamllint does; `0o7` is a number.
- `required: only-when-needed` does not report the quotes of a string in a flow collection that has a question mark,
  starts or ends with a colon, or (for a key) has a colon: yamllint reports them, but a loader reads the text without
  quotes as something else, so no fix could settle the report.
