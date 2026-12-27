## SbomMark

This document describes the integration and usage design for the `SbomMark` OTS software item.

### Purpose

SbomMark (`DemaConsulting.SbomMark.MSBuild` and `DemaConsulting.SbomMark.Tool`) is chosen to give the
library package and the tool package their software bill of materials (SBOM): a CycloneDX 1.6 and an
SPDX 2.3 document that describe each package, the components it contains, and the files it ships.
Consumers of the packages can use them to inventory their dependencies and match them against
vulnerability data.

### Features Used

- Generation of the SBOMs during `dotnet pack`, embedded in each package at
  `_manifest/cyclonedx_1.6/manifest.cdx.json` and `_manifest/spdx_2.3/manifest.spdx.json`
- Package verification (`sbommark verify`), which compares every file of the package with the files
  that the SBOM lists
- Conformance checking (`sbommark check --profile ntia-2021`), which evaluates the SBOM against the
  NTIA 2021 minimum elements
- Extraction (`sbommark extract`), which writes the embedded SBOMs as standalone files that carry the
  SHA-512 of the package, for the release assets
- The dependency report (`sbommark report`), which lists the shipped and the build-time components for
  the Build Notes
- Built-in self-validation suite (`--validate`)

### Integration Pattern

The MSBuild extension is a build-time package reference of both packable projects, the library and the
tool (`PrivateAssets="all"`), so it never becomes a dependency of either package. The identity of each
package in the SBOM comes from the nuspec of the package, and its supplier defaults to the package
authors. The projects set `SbomMarkConformance` to `ntia-2021`, so that `dotnet pack` evaluates the same
conformance profile as the CI gate. They also set `SbomMarkRandomIdentity` to `true` and
`SbomMarkNamespaceBaseUri` to `https://github.com/demaconsulting/TextLint/sbom`, so that every pack gives
its SBOMs a random SPDX document namespace and CycloneDX serial number under a namespace base that the
project owns: the default identity, derived from the package name and version, would be shared by the
different packages of the three CI operating systems and by every rebuild of a version. The projects list
`SBM3046` and `SBM3049` in `WarningsNotAsErrors`, so that a stale license review stays a visible warning and
does not fail a dependency bump. They list the reviewed license conclusions (`SbomMarkConclude`) of the
third-party packages each one ships, so that each of them carries a concluded license in the SBOM. The tool
project bundles the library, which is published as a package of the same release, so it lists the library in
`SbomMarkPublishedProjects`; the library then keeps its package identity and the version of the release
in the SBOM of the tool, and every shipped binary is recorded under the component that brought it. The
library references the dictionary builder only to run it during the build, so the builder is neither
shipped nor a component.

The `sbommark` command is also consumed as a dotnet tool restored from the tool manifest. The CI
build job runs `dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx`
before the build. After both packages are packed it loops over the packages in `packages/*.nupkg`
and, for each one, runs `dotnet sbommark verify <package>` and
`dotnet sbommark check <package> --profile ntia-2021`, which fail the build on any finding. A further
informational step runs `dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package and
never fails the job. The build job then runs `dotnet sbommark extract <package> --output packages` for each
package, and `dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark`, which asserts that
each package contains both SBOMs and that the extraction wrote one `<package-id>.<version>.cdx.json` and one
`.spdx.json` for each package, and stores the results as OTS evidence. The job uploads the extracted files
with the packages, so that the release attaches them as assets. The documentation job runs
`dotnet sbommark report <package> --depth 1 --dependencies all --group license --build-dependencies` on the
tool package of the Windows build, which bundles the library and so lists every shipped component, and
includes the result in the Build Notes; its FileAssert `build-notes` assertions check that the report lists
the shipped and the build-time components. Each invocation is a single process call with no persistent state.

The tool project sets `SbomMarkDecorationFile` to `sbom-decoration.yaml`, which credits Simon Cropp as the
supplier and manufacturer of the source-only Polyfill package, whose nuspec names only the package as its author,
and records the upstream source repository and a description of the package. The library project does not
reference Polyfill and sets no decoration file.
