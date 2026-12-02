# Using YamlLint with AI Agents

An agent that has only the installed tool can learn it from the tool itself. `yamllint help` lists the topics,
`yamllint help <topic>` prints one with runnable examples, `yamllint help --search <words>` finds a topic, and
`--json` prints any help answer as JSON.

## Reading the Problems

Run the linter with `--format json`: every problem names its rule and carries a `helpCommand` such as
`yamllint help line-length`, which explains the rule and how to fix the file. The `fixable` field of a problem tells
whether `--fix` has a fix for it, and the `summary.exitCode` field repeats the exit code of the process:

```bash
yamllint --format json .
```

## Fixing the Files

An agent can preview a repair and then apply it, relying on the data guard to keep what the YAML loads to:

```bash
yamllint --fix --dry-run .
yamllint --fix .
yamllint --format json .
```

The last command reports what remains, which needs a decision or a manual edit. A fix that the data guard refused is
listed with its reason (see *Fixing Files*).

## Using the Library

A coding agent that builds on the library can read the API reference that ships in the package, one small page at a
time, starting at `api/api.md` (see *Using the Library*).
