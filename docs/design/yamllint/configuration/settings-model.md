### SettingsModel

![Configuration Structure](ConfigurationView.svg)

#### Purpose

`SettingsModel` is the immutable description of a lint run and the place where the meaning of `extends` is defined.
It holds the settings of every rule, the file patterns, the ignored paths, and the locale; it provides the built-in
`default` and `relaxed` configurations as ready-made settings; and it applies what a configuration file says on top
of the settings that the file extends.

#### Data Model

- `YamlLintSettings` (public sealed immutable record): `YamlFiles` (patterns; default `*.yaml`, `*.yml`,
  `.yamllint`), `Ignore` (an `IgnorePatternSet` or `null`), `Locale` (text or `null`), and `Rules` (a dictionary
  that always holds all 23 rule names in catalog order). A new instance enables no rule.
- `RuleSettings` (public sealed immutable record): `Enabled`, `Level`, `Options` (only the options set
  explicitly, by name, as `OptionValue`), and `Ignore`.
- `RuleLevel` (public enumeration): `Warning` and `Error`.
- `Presets` (internal static class): the `default` and `relaxed` settings, built in code.
- `ConfigLayer` and `RuleOverride` (internal records): what one configuration file says about the top-level values
  and about each rule it mentions, before it is applied.
- `SettingsOverlay` (internal static class): applies a layer on top of settings.

#### Key Methods

**YamlLintSettings.WithRule(ruleId, rule), WithRules(map), GetRule(ruleId)**: Access to one rule or all rules.

- *Parameters*: a rule name and settings, or a function from name and settings to new settings.
- *Returns*: new settings, or the settings of one rule.
- *Preconditions*: the name is one of the 23 rule names of `RuleCatalog`.
- *Postconditions*: the original is unchanged; the result holds all 23 rules.

**Rules initialization**: Assigning a rule dictionary validates every name against `RuleCatalog`, rejects a `null`
value, and builds a complete dictionary in catalog order in which a missing rule is disabled. `YamlFiles` and the
options of `RuleSettings` are copied when assigned, so a caller that keeps and changes its collection does not change
the settings; an option with a `null` name or value is rejected with `ArgumentNullException` at the assignment, as
`RuleSettings.Enable` does. The collections that the properties return (including the file patterns of the shared
presets) are read-only wrappers (`ReadOnlyCollection<string>` and `ReadOnlyDictionary`), so casting them to an array,
list, or dictionary cannot change the settings.

**Presets**: `default` enables `anchors`, `braces`, `brackets`, `colons`, `commas`, `empty-lines`, `hyphens`,
`indentation`, `key-duplicates`, `line-length`, `new-line-at-end-of-file`, `new-lines`, and `trailing-spaces` at
error level and `comments`, `comments-indentation`, `document-start`, and `truthy` at warning level; it leaves
`document-end`, `empty-values`, `float-values`, `key-ordering`, `octal-values`, and `quoted-strings` disabled.
`relaxed` is built from `default`: `braces` and `brackets` become warnings with `max-spaces-inside` 1; `colons`,
`commas`, `empty-lines`, and `hyphens` become warnings; `indentation` becomes a warning with `indent-sequences`
`consistent`; `line-length` becomes a warning with `allow-non-breakable-inline-mappings` true; `comments`,
`comments-indentation`, `document-start`, and `truthy` are disabled. The presets are code rather than parsed text so
that they cannot fail to load.

**SettingsOverlay.Apply(baseSettings, layer)**: Applies one file on top of the settings it extends.

- *Algorithm*: for each rule that the layer mentions: a layer that disables the rule gives disabled settings
  (nothing of the base remains); if the base rule is disabled, the rule starts again from the layer alone, at
  error level unless the layer states a level; otherwise the level is the layer's when stated and the base level
  otherwise, the options are the base options with the layer's options on top (option by option), and the ignore
  set is the layer's when it gives one and the base's otherwise. A layer that only says `enable` therefore keeps
  an enabled base rule as it is. The file patterns, ignored paths, and locale are the layer's when it states them
  and the base's otherwise.
- *Differences from yamllint*: the child's ignore list replaces the base list (yamllint keeps the base list, so a
  child could never change it).

#### Error Handling

Programming errors throw: `ArgumentNullException` for `null` arguments and `ArgumentException` for a rule name that
yamllint does not define. The model has no I/O and reports no configuration errors; those belong to the loader.

#### Dependencies

- **RuleCatalog** and **OptionValue** (Rules subsystem) — the rule names and the option values.
- **IgnorePatternSet** (FileSelection subsystem) — the ignored paths.
- **.NET BCL** — collections.

#### Callers

- **SettingsLoader** — the presets, the overlay, and the model it returns.
- **YamlLinter** (linting subsystem) — reads the settings of each rule.
- Applications that embed the library, for settings built in code.
