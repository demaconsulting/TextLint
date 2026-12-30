## SharpYaml

This document describes the integration and usage design for the `SharpYaml` OTS software item (the NuGet package of
the same name).

### Purpose

SharpYaml is a YAML parser for .NET. It is chosen to read the `.textlint.yaml` settings file because it exposes a
node tree (mappings, sequences, and scalars) and parsing events in which every node and every syntax error carries a
line and column, which is what positioned configuration errors need; because the tree and the events do not rely on
reflection, so the library stays compatible with trimming and Native AOT; and because it lets the loader bound what it
reads: a nesting limit, a limit on alias expansion, and the YAML 1.2 Core schema. It is faster and uses less memory
than the library it replaced, which has no limit on nesting (a deeply nested file overflows the stack,
which ends the process and cannot be caught). It is a runtime dependency of the library and flows to consumers of the
package.

### Features Used

- `YamlSerializer.Deserialize<YamlElement>(string, YamlSerializerOptions)` to build the node tree of the first
  document, with `MaxDepth`, `MaxAliasExpansion`, and `Schema = YamlSchemaKind.Core` set explicitly
- `YamlValue` (including the scalar `Value` and `Style`), `YamlMapping` (enumerated as key and value pairs), and
  `YamlSequence` to read settings; the `Scalar`, `MappingStart`, and `SequenceStart` events of the nodes to obtain the
  zero-based start `Mark` (line and column) of each node
- `Parser.CreateParser(TextReader, int)` and the events (`DocumentStart`, `NodeEvent` with its `Anchor`, `AnchorAlias`,
  `Scalar`, `MappingStart`, `MappingEnd`, `SequenceStart`, `SequenceEnd`) to read the whole text with the same nesting
  limit, without building a tree
- `YamlException` (`Reason` and `Start`) to report every failure, including the ones that the loader raises itself
- Anchors and aliases, resolved by the deserializer (a node produced from an alias keeps the position of its anchor)

Deliberately not used: the unbounded model loader (`YamlStream.Load`), which has no limit on alias expansion; the
overloads that take a `Stream`, which decode strictly and throw for a byte that is not UTF-8; and the typed
deserializer for the settings, which would make the library reflection-dependent and hide node positions.

### Integration Pattern

SharpYaml is consumed as a package reference with a plain (minimum) version in the library. `SettingsLoader` is the only
unit that uses it, in its `SettingsLoader.Yaml.cs` part (see *SettingsLoader Design*): each load reads the settings text
as events once, to find what the tree does not check, and then builds the tree with the bounded deserializer, and the
rest of the loader maps the nodes onto settings by hand. No state is shared between loads and nothing needs disposal or
initialization. SharpYaml types are confined to `SettingsLoader` and appear in no public signature, so the package can
be upgraded without changing the library's public API.

- **Fixed limits, stated explicitly.** The nesting limit is 64 levels, on the event parser and on the deserializer,
  and the alias expansion limit is 100,000 nodes. A fresh `YamlSerializerOptions` means the defaults of the library,
  so the constants are always stated. The nesting limit is the only protection between a hostile file and a stack
  overflow.
- **Text only.** The text is read from a file with the byte-order mark honored and an undecodable byte replaced, and
  is given to SharpYaml as a string.
- **First document only.** `Deserialize` reads the first document and ignores the rest, even a malformed one, so the
  loader reads the whole text as events first: a syntax error in any document fails the load, an alias must name an
  anchor defined earlier in its own document, and a second document is refused.
- **Repeated keys.** A mapping with a repeated key loads, so the loader refuses a repeated key, with its position,
  in the events pass (keys are compared by their text, plain or quoted).
- **Merge keys.** `<<` is an ordinary key, which the loader reports as an unsupported setting.
- **Tags.** The deserializer accepts any tag and does not check a Core tag against its value, so the events pass
  refuses a tag outside the seven tags of the Core schema and a Core tag that does not match its node, with its
  position, and the readers of a boolean, a whole number, and null honor the tag, so a tag never converts a value.
- **Positions.** Marks count from zero; the loader converts them to the 1-based line and column of its diagnostics in
  one place.

The package reference is a plain (minimum) version. The behavior that the loader relies on (the limits, the reasons and
positions of errors) can change between releases, so the settings loader tests that the OTS requirements name check it,
and a release that changes it fails them. The license conclusion of the project files carries no version, and its
declared license is the guard: if a release declares another license, the build warns and the license is reviewed
again. The plain version is a minimum in the `DemaConsulting.TextLint` package, so a consumer can use a newer SharpYaml
release.
