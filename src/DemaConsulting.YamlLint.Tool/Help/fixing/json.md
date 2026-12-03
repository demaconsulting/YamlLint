---
title: Fixing in JSON reports
summary: The fixable field of each problem and the fix object of a fix run.
tags:
  - reference
see-also:
  - output-formats
  - fixing
examples:
  - name: file
    kind: source
    language: yaml
    save-as: colon.yaml
    description: A file with one colon that has two spaces after it.
    content: |
      ---
      key:  value
  - name: dry-run-json
    kind: command
    language: shell
    description: Preview the fix as JSON. The diff is in the fix object. Exits 1.
    content: '{{tool}} --fix --dry-run -f json colon.yaml'
    exit: 1
    expect: '"dryRun": true'
---
With `-f json` every problem has two booleans: `fixable` says whether a plain
`--fix` has a fix for it, and `unsafeFixable` says whether only `--fix
--unsafe-fixes` has one (never both `true`). In a lint run they tell an agent
which problems the tool can repair, and how. The `summary` has the number of
problems that are `unsafeFixable`.

A fix run (`--fix`, with or without `--dry-run`) adds an object `fix` after
`summary`, as the command from
[[#dry-run-json]]
shows for the file from
[[#file]]:

```json
"fix": {
  "dryRun": false,
  "filesChanged": 1,
  "applied": 1,
  "files": [
    { "file": "colon.yaml", "changed": true, "written": true, "applied": 1,
      "passes": 1, "reachedPassLimit": false, "refused": [] }
  ]
}
```

| Field | Meaning |
| --- | --- |
| `dryRun` | `true` for `--dry-run`, which writes nothing. |
| `filesChanged`, `applied` | The number of files that changed and of fixes applied. |
| `files[]` | The files that changed or had a refused fix. |
| `files[].changed`, `written` | The text changed; the file was written (`false` for a dry run). |
| `files[].applied`, `passes` | The fixes applied, and the passes that changed the text. |
| `files[].reachedPassLimit` | `true` when 10 passes were not enough; run the fix again. |
| `files[].refused[]` | Fixes left out, each with `rule`, `line`, `column`, `message`, and `reason`. |
| `files[].diff` | Only for a dry run: the unified diff of the change, as text. |

The `problems` of a fix run are the ones that remain after the fix, and
`summary.exitCode` is the exit code that [[fixing]] describes. See
[[output-formats]] for the other fields.
