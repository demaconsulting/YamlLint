# Examples

## Example 1: Lint the Current Directory

```bash
yamllint
```

## Example 2: Lint with a Preset and Machine-Readable Output

```bash
yamllint -d relaxed -f json src/ > yamllint.json
```

## Example 3: Fail a Pipeline on Warnings Too

```bash
yamllint --strict -c ci/yamllint.yaml .
```

## Example 4: Fix the Files, or Check in CI That Nothing Needs Fixing

```bash
yamllint --fix .
yamllint --fix --dry-run --no-warnings .
yamllint --fix --unsafe-fixes --dry-run .
```

The first command fixes the formatting, the second fails the pipeline when a file still needs a fix, and the third
previews the opt-in fixes that rewrite values and sort keys; run it without `--dry-run` to apply them.

## Example 5: Annotate a GitHub Pull Request

```bash
# In GitHub Actions the default format (auto) is github; --format github chooses it anywhere
yamllint --strict .
```

## Example 6: Check Which Files Are Linted

```bash
yamllint --list-files .
```

## Example 7: Read the Help for One Rule

```bash
yamllint help line-length
```

## Example 8: Silent Mode with Logging

```bash
yamllint --silent --log tool-output.log
```

## Example 9: Self-Validation with Results

```bash
yamllint --validate --results validation-results.trx
```
