package OtsDependencies {
    private import SoftwareItemMetadata::*;

    // Runtime OTS (off-the-shelf) dependencies of the TextLint library and the textlint tool. They ship as
    // package dependencies, so they are modeled here; the build, test, and documentation tools are in tools.sysml.

    part def YamlDotNet {
        doc /* YAML parsing library; its node model with source positions is used to read .textlint.yaml. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/yamldotnet.md");
            verificationFiles = ("docs/verification/ots/yamldotnet.md");
            requirementFiles = ("docs/reqstream/ots/yamldotnet.yaml");
        }
    }

    part def FileSystemGlobbing {
        doc /* Microsoft.Extensions.FileSystemGlobbing: matches include and exclude glob patterns against a directory tree. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/filesystemglobbing.md");
            verificationFiles = ("docs/verification/ots/filesystemglobbing.md");
            requirementFiles = ("docs/reqstream/ots/filesystemglobbing.yaml");
        }
    }

    part def HelpCards {
        doc /* DemaConsulting.HelpCards: serves the built-in help of the textlint tool from embedded help cards. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/help-cards.md");
            verificationFiles = ("docs/verification/ots/help-cards.md");
            requirementFiles = ("docs/reqstream/ots/help-cards.yaml");
        }
    }

    part def TestResults {
        doc /* DemaConsulting.TestResults: writes the self-validation results of the textlint tool as TRX or JUnit XML. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/test-results.md");
            verificationFiles = ("docs/verification/ots/test-results.md");
            requirementFiles = ("docs/reqstream/ots/test-results.yaml");
        }
    }
}
