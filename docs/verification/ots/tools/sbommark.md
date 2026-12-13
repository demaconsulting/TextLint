## SbomMark Verification

This document provides the verification evidence for the `SbomMark` OTS software item.

### Required Functionality

SbomMark embeds a CycloneDX 1.6 and an SPDX 2.3 SBOM in the library package and the tool package during
`dotnet pack`, and its `sbommark` command verifies that the SBOMs describe the files of each package and
checks them against a conformance profile.

### Verification Approach

SbomMark is verified by three complementary layers of evidence. First, the CI build job runs
`dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx`, exercising
SbomMark's built-in self-validation suite and recording the results for ReqStream.

Second, after both packages are packed the CI build job loops over the packages in `packages/*.nupkg`
and, for each package it just built, runs `dotnet sbommark verify <package>` and
`dotnet sbommark check <package> --profile ntia-2021`. Either command exits with an error on any finding,
so a package whose SBOMs do not match its files, or that lacks an NTIA 2021 minimum element, fails the
build. An informational step also runs `dotnet sbommark check <package> --profile bsi-tr-03183-2` for each
package; it reports the BSI TR-03183-2 status and never fails the job.

Third, the CI build job runs FileAssert on each package right after it is packed
(`fileassert-packages-{os}.trx` for the library package and `fileassert-tool-package-{os}.trx` for the tool
package), which asserts that the package contains exactly one CycloneDX 1.6 and one SPDX 2.3 SBOM at their
standard paths.

### Test Scenarios

#### SbomMarkTool_GenerateBothFormats

**Scenario**: SbomMark self-validation generates the SBOMs of a package.

**Expected**: Writes both a CycloneDX and an SPDX document.

**Requirement coverage**: `TextLint-OTS-SbomMark`.

#### SbomMarkTool_VerifyPackage

**Scenario**: SbomMark self-validation verifies a package against its embedded SBOMs.

**Expected**: Reports that the package matches its SBOMs.

**Requirement coverage**: `TextLint-OTS-SbomMark`.

#### SbomMark_LibraryPackageSboms

**Scenario**: After `dotnet pack`, FileAssert checks the entries of the library package.

**Expected**: The package contains one `_manifest/cyclonedx_1.6/manifest.cdx.json` entry that names
CycloneDX and one `_manifest/spdx_2.3/manifest.spdx.json` entry that names SPDX-2.3.

**Requirement coverage**: `TextLint-OTS-SbomMark`.

#### SbomMark_ToolPackageSboms

**Scenario**: After `dotnet pack`, FileAssert checks the entries of the tool package.

**Expected**: The package contains one `_manifest/cyclonedx_1.6/manifest.cdx.json` entry that names
CycloneDX and one `_manifest/spdx_2.3/manifest.spdx.json` entry that names SPDX-2.3.

**Requirement coverage**: `TextLint-OTS-SbomMark`.
