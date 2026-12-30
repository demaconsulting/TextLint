## SharpYaml Verification

This document provides the verification evidence for the SharpYaml OTS software item. Requirements
for this OTS item are defined in the SharpYaml OTS Software Requirements document.

### Required Functionality

SharpYaml parses the `.textlint.yaml` settings file into a node tree of mappings, sequences, and scalars, resolves
anchors and aliases, keeps scalar text as written, and reports the start position of every node and of every syntax
error. It also refuses, as an ordinary failure, a file nested beyond the configured depth and a document whose aliases
expand beyond the configured limit. The settings loader depends on all of this to map settings, to report positioned
configuration errors, and to survive a hostile file.

### Verification Approach

SharpYaml is a runtime dependency on the critical path of every settings load, so it is verified by
transitive evidence from the library test suite rather than by a dedicated OTS test project: the
settings loader unit tests parse real YAML text with the real library, and each scenario below names a
specific test whose outcome can only be correct if the library behaves as required. A passing run of those
tests on every supported platform is the evidence that all three requirements are satisfied. SharpYaml is not
mocked anywhere in the library tests. The version is a plain (minimum) version, so a newer release is
checked by re-running these tests, which fail when the behavior changes.

### Test Scenarios

#### SettingsLoader_Parse_AllSupportedKeys_MapsEveryValue

**Scenario**: YAML text using plain and quoted scalars, block lists, and a boolean is parsed and mapped.

**Expected**: Every value reaches the settings, proving the node tree presents mappings, sequences, and
scalars correctly.

**Requirement coverage**: `TextLint-OTS-SharpYaml-ParseYaml`.

#### SettingsLoader_Parse_FlowAndBlockLists_BothMap

**Scenario**: One list is written in flow style and one in block style.

**Expected**: Both parse into sequences with their items in order.

**Requirement coverage**: `TextLint-OTS-SharpYaml-ParseYaml`.

#### SettingsLoader_Parse_AnchorsAndAliases_AreResolved

**Scenario**: A value is anchored and reused through an alias.

**Expected**: The alias resolves to the anchored value.

**Requirement coverage**: `TextLint-OTS-SharpYaml-ParseYaml`.

#### SettingsLoader_Parse_EnableGlobDotYes_ReportsError

**Scenario**: A boolean setting is given the YAML 1.1 spelling `yes`.

**Expected**: The scalar keeps the text `yes`, so the loader rejects it rather than reading it as a boolean.

**Requirement coverage**: `TextLint-OTS-SharpYaml-ParseYaml`.

#### SettingsLoader_Parse_MergeKey_IsUnsupportedSetting

**Scenario**: A top-level `<<` key is given a mapping.

**Expected**: The key is an ordinary key, not a merge, so the loader reports it by name.

**Requirement coverage**: `TextLint-OTS-SharpYaml-ParseYaml`.

#### SettingsLoader_Parse_MalformedYaml_ReportsLineAndColumn

**Scenario**: A flow list that is never closed is parsed.

**Expected**: The parser fails with a position inside the text, which the loader reports as a line and column.

**Requirement coverage**: `TextLint-OTS-SharpYaml-SourcePositions`.

#### SettingsLoader_Parse_FilesNotAList_ReportsErrorAtValue

**Scenario**: A value of the wrong type is parsed on a known line.

**Expected**: The node carries the exact line and column of the value, 2 and 8, counting from one.

**Requirement coverage**: `TextLint-OTS-SharpYaml-SourcePositions`.

#### SettingsLoader_Parse_DuplicateKey_ReportsErrorAtDuplicate

**Scenario**: A key is given twice.

**Expected**: The failure is at the position of the second occurrence.

**Requirement coverage**: `TextLint-OTS-SharpYaml-SourcePositions`.

#### SettingsLoader_Parse_UnknownAlias_ReportsPositionOfAlias

**Scenario**: An alias with no matching anchor is parsed on a known line and column.

**Expected**: The failure is at the alias, line 3, column 5, counting from one.

**Requirement coverage**: `TextLint-OTS-SharpYaml-SourcePositions`.

#### SettingsLoader_Parse_AliasedValueInError_ReportsPositionOfAnchor

**Scenario**: A value is used twice, once through an alias, and is in error both times.

**Expected**: Both errors carry the position of the anchored node.

**Requirement coverage**: `TextLint-OTS-SharpYaml-SourcePositions`.

#### SettingsLoader_Parse_NestingBeyondLimit_ReportsError

**Scenario**: A value nested 70 levels deep is parsed with the nesting limit of 64.

**Expected**: The library fails with a reason that names the limit, at a position on the line of the value.

**Requirement coverage**: `TextLint-OTS-SharpYaml-Limits`.

#### SettingsLoader_Parse_NestingOneHundredThousandLevels_ReportsErrorWithoutOverflow

**Scenario**: A value nested 100,000 levels deep is parsed.

**Expected**: The library fails with a reason and a position, and the test process survives.

**Requirement coverage**: `TextLint-OTS-SharpYaml-Limits`.

#### SettingsLoader_Parse_AliasExpansionBeyondLimit_ReportsError

**Scenario**: Seven levels of aliases, each repeating the level below ten times, are deserialized with the alias
expansion limit of 100,000 nodes.

**Expected**: The library fails with a reason that names the limit instead of building millions of nodes.

**Requirement coverage**: `TextLint-OTS-SharpYaml-Limits`.
