### HelpCommand

![Cli Structure](CliView.svg)

#### Purpose

`HelpCommand` answers the `yamllint help` command from the help cards that are embedded in the
tool assembly. It is the only unit that references the HelpCards library.

#### Data Model

**ToolName**: `string` constant — `yamllint`, the name of the tool as the user types it. The
usage lines, the index preamble, and the `{{tool}}` token of the cards are derived from it.

**RootCardIds**: `string[]` — the ids of the root cards, which are the topics that `yamllint help` lists. It is the one
list of topics; a missing or extra root card fails the catalog. It holds thirty-three ids: the usage topics
(`getting-started`, `command-line`, `configuration`, `directives`, `output-formats`, `rules`, `syntax`,
`self-validation`), the `fixing` topic, the `migration` topic (for repositories that move from the Python tools
`yamllint` and `yamlfix`; aliases `migrate`, `python`, and `yamlfix`), and one card for each rule that the library
checks (`line-length`, `trailing-spaces`, `new-line-at-end-of-file`, `new-lines`, `empty-lines`, `document-start`,
`document-end`, `colons`, `commas`, `hyphens`, `braces`, `brackets`, `comments`, `comments-indentation`, `indentation`,
`truthy`, `octal-values`, `float-values`, `empty-values`, `anchors`, `key-duplicates`, `key-ordering`,
`quoted-strings`). The rule cards are root cards because HelpCards has no suffix lookup: `yamllint help line-length`
must resolve to the card `line-length`. The `fixing` card has the aliases `fix` and `autofix` and three child cards,
`fixing/rules` (which rules are fixed and what is left), `fixing/long-lines` (how `line-length` is fixed), and
`fixing/json` (the `fixable` and `unsafeFixable` fields and the `fix` object); the children are not root cards, so they
are reached with
`yamllint help fixing rules`. The cards `command-line` and `fixing` explain `--unsafe-fixes` and that a fix never
changes a value, and a test checks that they, the cards of the four rules with unsafe fixes, and the card of
`key-duplicates` say so.

**PurposeTags**: `string[]` (private) — `tutorial`, `reference`, and `troubleshooting`. Every card
carries at least one of these tags.

**AllowedTags**: `string[]` (private) — the closed tag vocabulary: the purpose tags and `rule`. The
tag `rule` marks the card of a lint rule and of the `syntax` problem, so that `yamllint help --tag
rule` lists them.

**Cards**: `HelpSource` (private, static) — the cards embedded in the tool assembly. Creating the
source reads nothing.

**InstallHeading**, **InstallLines**: `string` constant and `string[]` — the install instructions that the help index
(as an index section) and the usage text of `--help` (written by `Program`) both show: the NuGet package
`DemaConsulting.YamlLint.Tool`, the commands of the local tool manifest and of the global install, and the warnings
that `DemaConsulting.YamlLint` is the library and that `pip install yamllint` is Python's different tool. They are
defined once so that the two places cannot differ.

**Topic names**: a card lists the likely names of its topic as `aliases` (for example `format`, `output`, and `report`
for `output-formats`; `install`, `setup`, `ci`, and `pip` for `getting-started`; `config` and `presets` for
`configuration`; `windows` and `crlf` for `new-lines`, and `gitignore` for `configuration`, so that the help
search finds them). HelpCards resolves an alias like an id and suggests only ids and aliases, so every suggestion
resolves. An alias is never the name of a rule or the id of a card, so that `yamllint help comments` can only mean
the rule; a test enforces that.

**Default**: `HelpCommand` (static) — the instance used by the tool; it writes to the console.

**_cli**: `HelpCli` — the command-line helper of HelpCards, created from `CreateOptions`. It is
immutable and keeps no state between calls.

**Help cards**: the Markdown files under `src/DemaConsulting.YamlLint.Tool/Help/`, embedded by the HelpCards build
targets. The rules for writing them are in the *Help Cards* section of `CONTRIBUTING.md`. Every rule card has the same
skeleton so that an agent learns it once: what the rule checks; a *Reported as* section with the exact message and
column and the failing YAML; a *How to fix* section with numbered steps and the corrected YAML; an *Options* section
that lists the options with their defaults; and, when needed, a *Details* section. The *How to fix* section opens with
the line `Fixable: yes`, `partial`, `unsafe`, or `no`, which says whether `yamllint --fix` fixes the problems of the
rule (`unsafe`: only `yamllint --fix --unsafe-fixes` does, for `truthy`, `octal-values`, `float-values`, and
`key-ordering`; `no`: never, as for `key-duplicates`); the word is the one that the library reports for the rule
(`RuleCatalog.GetFixability` and `GetFixSafety`), and a test fails when a card and the library disagree. The card of the
`syntax` problem says `no` and that a file with a syntax error is never changed. The data file
`Help/trailing-spaces/spaces.txt` holds the one example that needs trailing spaces, which a card cannot carry in its
front matter; HelpCards saves it unchanged as `spaces.yaml`. Command examples cannot save a configuration under the name
`.yamllint.yaml`, so they name their configuration files with `-c`.

**Rule status**: the `rules` card lists all 23 yamllint rule ids, each with its level in the two presets and the word
that says whether `--fix` fixes the problems of the rule (`yes`, `partial`, `unsafe`, or `no`, from the library). A test
compares this list with `RuleCatalog`, so a rule that becomes checked cannot ship without its card and its entry.

#### Key Methods

**TryRun**: Runs the help command when the arguments start with the `help` verb.

- *Parameters*: `string[] args` — the command-line arguments of the tool; `out int exitCode` —
  receives the exit code when the command was answered.
- *Returns*: `bool` — `true` when the command was answered; `false` when the tool should continue
  with its own option parser.
- *Preconditions*: None.
- *Postconditions*: When `false` is returned, nothing was written.

Delegates to `HelpCli.TryRun`, which builds the catalog only after the verb was recognized.

**Footer**: Gets the one-line pointer to the help command that ends the usage text, without
building the catalog.

**CreateOptions**: Creates the options of the command-line helper.

- *Parameters*: optional `TextWriter` output and error writers (`null` for the console).
- *Returns*: `HelpCliOptions` — the tool name, the version from `Program.Version`, the catalog
  configuration (the embedded cards, `AllowedTags` with `PurposeTags` required, and `RootCardIds`),
  the usage lines, the
  index preamble, the index section with the install instructions, and the writers.
- *Preconditions*: None.
- *Postconditions*: `GetCatalogConfiguration` of the options gives the tests the composition that
  the tool ships.

**Create**: Creates a help command that writes to the given writers; used by tests.

#### Error Handling

`TryRun` does not throw for user input; the library writes errors to the error writer and sets the
exit code (see *Help Command* in the system design). The validation test reports every card defect
at build time, so a defective catalog is not shipped.

The command is answered before the options are parsed, so no `Context` exists and the output and
error providers of HelpCards are not used: routing the answers through a `Context` would mean
parsing the options a second time just for help.

#### Dependencies

- **HelpCards** (OTS) — `HelpCli`, `HelpCliOptions`, `HelpSource`, and `HelpCatalogBuilder`; see
  *HelpCards*, the OTS integration design.
- **Program** — `Program.Version` supplies the version shown in the index and the `{{version}}`
  token.

#### Callers

- **Program** — `Program.Main` calls `HelpCommand.Default.TryRun` before `Context.Create`, and
  `Program.PrintHelp` ends the usage text with `HelpCommand.Default.Footer` and shows
  `InstallHeading` and `InstallLines`.
