### SettingsLoader

![Configuration Structure](ConfigurationView.svg)

#### Purpose

`SettingsLoader` reads a `.textlint.yaml` file and maps it onto `TextLintSettings`. Its single
responsibility is to turn file content into either settings or a complete list of positioned
errors, so that callers handle every configuration failure through one path. It also defines the
supporting result types it returns, which have no unit of their own: `SettingsLoadResult` and
`SettingsDiagnostic`.

#### Data Model

`SettingsLoader` is a static partial class with no state. Its implementation is split over three source files:
`SettingsLoader.cs` reads the file and the top-level settings, `SettingsLoader.Overrides.cs` reads the
`overrides` setting, and `SettingsLoader.Yaml.cs` loads the text into SharpYaml's node tree. All three are one unit.

**SettingsLoadResult** is the outcome of a load. `Settings` is non-null exactly when `Diagnostics`
is empty (the constructor discards the settings when there are errors, which enforces the invariant
in one place); `Succeeded` reports whether settings are present. `Diagnostics` lists the errors in
source order and is a snapshot: the constructor copies the supplied list into an immutable array, so
neither the producer's list nor a cast of the exposed list to a mutable interface can change it.
Instances are immutable.

**SettingsDiagnostic** is one error. It carries `Message`, `FilePath` (the path supplied to the
loader, or null), and `Line` and `Column` (1-based, null when the problem has no position, such
as an unreadable file). Every diagnostic is an error: there is no warning severity, because a file
with any problem produces no settings. `ToString` formats the compiler style
`file(line,column): error: message`, omitting parts that are unknown. Instances are immutable, and
only the loader creates them.

The supported keys and the rule for each are:

| Key | Accepted value | Absent or null |
| :-------------------- | :------------------------------------------------------------ | :-------------- |
| `version` | Any scalar, carried as text | No version |
| `enabled` | Unquoted `true` or `false` (lower, title, or upper case) | `true` |
| `files` | An ordered list of text values, each a valid glob pattern | Empty list |
| `ignorePaths` | A list of text values, each a valid glob pattern, none `!` | Empty list |
| `enableGlobDot` | Unquoted `true` or `false` (lower, title, or upper case) | `false` |
| `language` | Text naming supported languages (`en`, `en-US`, `en-GB`) | `en` |
| `words` | A list of text values, each a usable word-list entry | Empty list |
| `ignoreWords` | A list of text values, each a usable word-list entry | Empty list |
| `flagWords` | A list of usable entries; suggestion forms are also allowed | Empty list |
| `minWordLength` | An unquoted whole number of at least 1 | 4 |
| `maxFileSize` | A number with optional unit, as described below; 0 = no limit | No limit (0) |
| `ignoreRegExpList` | A list of text values, each a usable pattern or known name | Empty list |
| `patterns` | A list of mappings with a `name` and a `pattern` | Empty list |
| `ignoreRandomStrings` | Unquoted `true` or `false` (lower, title, or upper case) | `true` |
| `minRandomLength` | An unquoted whole number of at least 1 | 40 |
| `overrides` | A list of mappings, each with a `filename` and settings | Empty list |

#### Key Methods

**LoadAsync**: Reads a file and maps it.

- *Parameters*: `string path` - the settings file; `CancellationToken cancellationToken`.
- *Returns*: `Task<SettingsLoadResult>`.
- *Preconditions*: `path` is non-null and non-empty.
- *Postconditions*: the result holds settings or diagnostics, never both.

Steps: (1) reject a null or empty path; (2) read the whole file as text asynchronously, honoring
the cancellation token and a byte-order mark; (3) convert an input/output, access, or unsupported-path
failure into a single diagnostic that names the file and has no position; (4) otherwise pass the text
and the path to `Parse`.

**Parse** (internal, no file system): Maps text and a source name to a result. It exists so the core
of loading is testable without files and so the public surface stays minimal; a public text overload
would be a further feature with its own requirement.

Steps: (1) load the text with SharpYaml into its node tree (see `LoadDocument` below), converting a failure into
one diagnostic at the position SharpYaml reports, with its reason as the message (a failure stops loading, so it is
the only diagnostic); (2) no document, as for an empty or comment-only file, yields default settings (more
than one document is a failure of step 1, at the start of the root node of the second); (3) a null root yields
defaults and a
root that is not a mapping yields an error at the root; (4) collect the names that the `patterns` key defines (see
`CollectPatternNames` below); (5) for each key and value of the root mapping,
in document order, apply the rule in the table above.

**LoadDocument** (private, in `SettingsLoader.Yaml.cs`): Loads the text into SharpYaml's node tree (`YamlElement`) with
`YamlSerializer.Deserialize<YamlElement>` and explicit options: the YAML 1.2 Core schema, a nesting limit of 64 levels,
and a limit of 100,000 nodes on alias expansion. The nesting limit protects against a stack overflow, which ends the
process and cannot be caught; the alias limit protects against an alias bomb. The unbounded model loader
(`YamlStream.Load`) is never used, and the text is always given as a string. Because the deserializer reads only the
first document and accepts a repeated key, `CheckEvents` first reads the whole text as parsing events (no tree is built,
and the same nesting limit applies). It fails, in the order of the text, for a syntax error, an alias of an anchor that
its own document did not define earlier, a key that a mapping holds twice (compared by text, so `a` and `'a'` repeat
each other, and an alias of a scalar key repeats it), and, once the rest of the text has been read, a second document.
It also fails, at the node, for a tag outside the Core schema (anything but `!!str`, `!!int`, `!!float`, `!!bool`,
`!!null`, `!!seq`, and `!!map`) and for a Core tag that does not match its node: `CheckTag` matches the text of a scalar
with the Core schema rules of the tag (`!!str` fits any text), and a collection with `!!seq` or `!!map` only. A tag
therefore never converts a value: the readers of a boolean, a whole number, and null (`TryReadBoolean`,
`TryReadWholeNumber`, and `IsNull`) take a scalar with no tag only when it is written plain, a scalar with the matching
tag whatever its quoting, and nothing else, so `!!str true` is text. A merge key (`<<`) is an ordinary key and an
unsupported setting. Every failure is a `YamlException` with the position of the problem, which `Describe` turns into
its reason and `At` into a 1-based line and column.

**At** (private): Creates a diagnostic at a node or at a mark. SharpYaml counts lines and columns from zero, so
`At` is the one place where they are converted to the 1-based positions that diagnostics document. A node that
an alias produced keeps the position of the anchor it copies.

**CollectPatternNames** (private): Collects the names that the `patterns` setting defines, without reporting any
problem. It runs before the keys are applied because `ignoreRegExpList` may come before `patterns` in the file and
refers to the names defined in it, as in cspell.

- *Algorithm*: find the top-level `patterns` key; when its value is a list, take the `name` of every item that is a
  mapping and whose `name` is a text value, whatever else is wrong with the definition.
- *Postconditions*: the result is a set of names compared ignoring letter case. A definition that is itself in error
  (a bad pattern, for example) still contributes its name, so one mistake is reported once, at the definition, and not
  again as an unknown name at every use.

Mapping rules in detail:

- Keys are matched with exact (ordinal) comparison, so they are case-sensitive; `Files` is not `files`.
  A key that is not
  plain text is an error at the key.
- A key outside the supported set is an error at the key, `'caseSensitive' is not a supported setting.`,
  naming the key; its value, including any nested content, is not inspected.
- A value is null when it is an unquoted empty value, `~`, or `null`; null is treated as absent for
  every key, which keeps a commented-out list from breaking a file.
- A list value that is not a sequence is one error at the value. Each item that is not text is an
  error at the item. Each text item is checked with the glob rules; if they reject it,
  the error carries the message, which names the pattern and the reason, at the item's
  position. Every bad item is reported, not just the first. The `files` list is an ordered list: each item is
  checked with `OrderedGlobList.ValidateEntry`, which accepts one leading `!` (and rejects any other use of it, as
  `GlobPatternExpander` does), so a mistake is reported as the user wrote it. A first item that starts with `!` is the
  error `Invalid glob pattern '!x': '!' must follow a pattern it can remove files from; put it after the pattern it
  excludes` at that item. The `ignorePaths` list is checked with `GlobPatternExpander` and cannot re-include files,
  so an item that starts with `!` is the error `'ignorePaths' cannot re-include files; narrow 'files' instead.` at
  the item.
- `enabled` is read exactly as `enableGlobDot` is; anything else is the error `Expected true or false for 'enabled'.`
  at the value.
- `enableGlobDot` accepts only the unquoted spellings `true`/`True`/`TRUE` and `false`/`False`/`FALSE`, or those
  spellings under the tag `!!bool`;
  quoted values and YAML 1.1 spellings such as `yes` are errors rather than guesses, and so is a plain spelling under
  another tag such as `!!str true`.
- `language` must be a scalar (any other shape is the error `Expected a text value for 'language'.`
  at the value). The text is passed to `SpellingDictionary.ForLanguages`, which accepts one name or a
  comma-separated list, in any letter case and with spaces around the names, and rejects an unsupported
  name or an empty name. Its `ArgumentException` becomes the diagnostic with the framework's appended
  parameter name removed, so the message is, for example,
  `The language 'fr' is not supported. Supported languages: en, en-GB, en-US.` The text is stored as
  written. A quoted empty string is text, not null, and is therefore reported as an empty language name.
- `words`, `ignoreWords`, and `flagWords` are lists handled like the glob lists, except that each text
  item is passed to `WordTokenizer.TryParseListEntry`, with suggestion forms allowed only for `flagWords`.
  A rejected entry is the error `Cannot use the '<key>' entry '<entry>': <problem>` at the item, where
  the problem is the tokenizer's reason: the entry is blank, has no word before its suggestions, uses the
  forbidden-word marker `!`, contains white space, contains a character that cannot be part of a word
  (such as `@`, or `:` in a list that does not take suggestions), or has no letter or digit. The entries
  are stored as written, so the spell checker interprets them again with the same rules.
- `minWordLength` must be an unquoted run of digits that fits a 32-bit integer and is at least 1; a sign,
  a fraction, quotes, or any other text is the error
  `Expected a whole number of at least 1 for 'minWordLength'.` at the value.
- `maxFileSize` is parsed by the size grammar below; text that does not match, a value that is not a
  scalar, a size that does not fit a 64-bit integer, or a positive size below one byte is the error
  `Expected a size such as 100000, 500K, or 1.5MB (units B, K, KB, M, MB, G, GB) or 0 for no limit,
  for 'maxFileSize'.` at the value.
- `ignoreRegExpList` is a list handled like the glob lists, except that each text item is checked as an entry of the
  pattern settings: an item that has the shape of a name (see *PatternCatalog*) must be a name that `patterns` defines,
  wherever in the file, or a predefined name, compared ignoring letter case; any other item is parsed by
  `PatternParser`, exactly as the spell checker will parse it. A rejected item is the error
  `Cannot use the 'ignoreRegExpList' entry '<entry>': <problem>` at the item, where the problem is the reason of the
  parser (a blank entry, an unsupported flag or construct, an invalid regular expression) or the sentence of
  `PatternCatalog.CheckReference` for a name that is not defined, which advises writing a literal word between slashes.
  The entries are stored as written.
- `patterns` is a list of mappings, each with a `name` and a `pattern`. A null value is an empty list. Every problem is
  reported at the node that holds it, so one pass finds them all: a value that is not a list is
  `Expected a list of patterns, each with a 'name' and a 'pattern'.` at the value, and an item that is not a mapping is
  `Expected a pattern with a 'name' and a 'pattern'.` at the item. In a definition, `description` is accepted and not
  kept; any other key is `'<key>' is not a supported key of a pattern; use 'name' and 'pattern'.` at the key; a missing
  key is `A pattern needs a 'name'.` or `A pattern needs a 'pattern'.` at the mapping. A `name` that is not text is
  `Expected a text value for 'name'.`; a name that does not have the shape of a name, is predefined, or repeats an
  earlier one (ignoring letter case) is `Cannot use the pattern name '<name>': <problem>`, using the sentences of
  `PatternCatalog.CheckDefinitionName` and `a pattern with this name is already defined.`, at the name. A `pattern` that
  is a list is rejected with advice to give each pattern its own name and list the names in `ignoreRegExpList`, because
  cspell allows a list and this design does not; one that is not text is `Expected a text value for 'pattern'.`; one
  that `PatternParser` rejects is `Cannot use the pattern '<name>' ('<expression>'): <problem>` at the expression. Only
  complete, valid definitions are kept, in the order written, with the name and the expression as written.
- `ignoreRandomStrings` is read exactly as `enableGlobDot` is; anything else is the error
  `Expected true or false for 'ignoreRandomStrings'.` at the value. `minRandomLength` is read exactly as `minWordLength`
  is; anything else is `Expected a whole number of at least 1 for 'minRandomLength'.` at the value.
- Errors are collected across the whole mapping. If any exist, no settings are returned.

**ReadOverrides** (private, in `SettingsLoader.Overrides.cs`): Reads the `overrides` list. A null value is an empty
list; a value that is not a list is `Expected a list of overrides, each with a 'filename'.` at the value; an item that
is not a mapping is `Expected an override with a 'filename'.` at the item. Each mapping is read on its own, so a
mistake in one override does not hide the mistakes in the others, and only complete, valid overrides are kept.

**TryReadOverride** (private): Reads and validates one override mapping.

- *Algorithm*: (1) collect the pattern names the override defines itself and add them to the top-level names, so that
  an `ignoreRegExpList` entry may use a top-level name or the override's own, whichever comes first in the file; a
  name that only another override defines is unknown and is reported by the existing `ignoreRegExpList` rule at the
  entry; (2) read the keys in document order, applying the rule of each; (3) check the override as a whole; (4) put
  the diagnostics of this override in source order (a stable sort by line and column), because the whole-override
  checks run after the keys but may point earlier in the file. The rest of the file is already in document order,
  so the diagnostics of all overrides are in source order.
- *Keys*: `filename` is one glob or an ordered list of globs, with the meaning of the `files` list (a scalar is a list
  of one; a mapping is `Expected a glob or a list of globs for 'filename'.`; a first item that starts with `!` is the
  error above). `words`, `ignoreWords`, `flagWords`, `ignoreRegExpList`, `patterns`, `language`, `minWordLength`,
  `ignoreRandomStrings`, and `minRandomLength` are read by the same readers as at the top level, so an entry is
  validated identically in both places; a null value leaves the setting unset. `enabled` is a boolean, with the error
  above, and a null `enabled` is unset too. A key with a null value (no value, `~`, or `null`) is absent in every
  respect: it is not a setting for the whole-override checks below, exactly as at the top level. A key that is not
  text is the error `Setting names must be text.` at the key.
- *Rejected keys*: `files`, `ignorePaths`, and `enableGlobDot` are the error `Overrides cannot change which files are
  selected; use the top-level '<key>' setting.` at the key; `languageId` and `dictionaries` are `'<key>' is not
  supported in an override.`; `maxFileSize` is `'maxFileSize' is not supported in an override; it applies to the whole
  run.`; a nested `overrides` is `Nested 'overrides' are not supported.`; any other key, including `name`, is
  `'<key>' is not a supported setting.`, all at the key.
- *Whole-override checks*: a missing, null, or empty `filename` is `An override needs a 'filename'.` at the start of
  the mapping; an override with a `filename` and no setting is `This override changes nothing: add settings, or remove
  it.` at the start of the mapping; `enabled: false` together with any other setting is `This override skips its
  files, so its other settings have no effect; remove them, or remove 'enabled: false' to apply them.` at the
  `enabled` key (`enabled: true` may be combined with other settings).
- *Postconditions*: a kept override carries `SourceName`, and the `Line` and `Column` of the start of its mapping, which
  is the position that notes later report (for `- filename: x` at line 14, `.textlint.yaml(14,5)`).

**Size grammar** (`maxFileSize`): the leading run of digits and dots is the number, which must parse as a
plain decimal (a lone fraction such as `.5` is allowed; signs, exponents, and a second dot are not); the
rest of the text, with no white space allowed before it, is the unit, compared ignoring letter case:
none or `B` (1), `K` or `KB` (1024), `M` or `MB` (1024 squared), and `G` or `GB` (1024 cubed). The size
is the number times the unit, rounded down to whole bytes. Rounding down selects the same files as the
fractional size would, because a file has a whole number of bytes. A positive size that rounds down to 0
is rejected, because it would silently mean no limit, and `0` itself is the explicit no-limit value. A
size of `long.MaxValue` or more bytes is rejected as not representable; the largest accepted whole number
of gigabytes is 8589934591. Quoted values are accepted, because a size is text with a unit and quoting
carries no other meaning. Binary multiples are used because cspell uses them.

Settings are built by applying each key to the previous settings value with a `with` expression, so
the mapping is a sequence of small pure steps rather than mutation of a builder.

#### Error Handling

Content problems are converted to diagnostics and never thrown: SharpYaml exceptions for syntax errors (including bad
indentation and unknown aliases) and the failures that the loader raises itself for a repeated key, a second document, a
tag outside the Core schema or not matching its node, and a document nested or expanded beyond the fixed limits,
input/output and access failures when reading the file, wrong types or shapes, unsupported keys, invalid glob patterns,
an unsupported language, an unusable word-list entry, an invalid minimum word length or file size, an unusable
`ignoreRegExpList` entry or `patterns` definition, an invalid `ignoreRandomStrings`, `minRandomLength`, or `enabled`,
and every mistake in an override (the catalog above). The `ArgumentException` that `SpellingDictionary.ForLanguages`
throws is caught and converted locally, because it is the dictionary's way of describing a bad value, not a programming
error of the loader. The `InvalidPatternException` that `PatternParser.Parse` throws is caught and converted in the same
way, using its `Reason`, so the diagnostic can name the setting and the position instead of repeating the entry in the
exception message. Only programming errors propagate: a null path throws `ArgumentNullException`, an empty path throws
`ArgumentException`, and a canceled token throws `OperationCanceledException`. No logging is performed; the caller
decides how to present diagnostics. The loader is stateless and thread-safe.

#### Dependencies

- **SharpYaml** - parses the text into a node tree with source positions. Only the bounded node tree is used,
  never the reflection-based serializer, which keeps the library trim and AOT safe. No SharpYaml type
  appears in any public signature. See *SharpYaml Integration Design*.
- **TextLintSettings** - the value that is built.
- **GlobPatternExpander** (FileSelection subsystem) - validates the `ignorePaths` patterns at load time. This is a
  documented dependency of the Configuration subsystem on the FileSelection subsystem.
- **OrderedGlobList** (FileSelection subsystem) - validates each entry of `files` and of an override's `filename`
  through `ValidateEntry`, so the loader and the file selector agree on the ordered-list rules.
- **SpellingDictionary** (Dictionaries subsystem) - validates the `language` value through its
  `ForLanguages` method and supplies the list of supported languages for the message. This is a
  documented dependency of the Configuration subsystem on the Dictionaries subsystem. No dictionary data
  is loaded by the call.
- **WordTokenizer** (TextScanning subsystem) - interprets word-list entries through its
  `TryParseListEntry` method, so the loader and the spell checker agree on which entries are usable. This
  is a documented dependency of the Configuration subsystem on the TextScanning subsystem.
- **PatternParser** and **PatternCatalog** (TextScanning subsystem) - validate the entries of `ignoreRegExpList` and the
  definitions of `patterns` at load time: `PatternParser.Parse` for each pattern, with the `Reason` of its
  `InvalidPatternException`, and `PatternCatalog.IsNameShaped`, `CheckReference`, and `CheckDefinitionName` for
  names. The loader never
  builds the regular expression of the settings for use, so the work is done again, with the same rules, when a checker
  is created. This is a further documented dependency of the Configuration subsystem on the TextScanning subsystem.
- **.NET BCL** - file reading, number parsing, and text handling.

The alternative of duplicating the language names, the entry rules, the pattern rules, and the glob rules in the loader
was rejected because the copies would drift, and a value accepted at load time could then be rejected by the spell
checker or the file selector.

#### Callers

- **Library consumers** - load a settings file and print any diagnostics.
- **The textlint tool** - will load the settings file and print diagnostics in a later change.
