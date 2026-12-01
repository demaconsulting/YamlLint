// Views rendered into docs/design/generated/ for the Design document.
// Per SysML2Tools syntax, 'expose' is only valid inside a named 'view' usage
// (not a 'view def' definition), and it - not 'render' - is what scopes the
// rendered diagram content.
//
// The repository holds two systems: the YamlLint library and the YamlLintTool command-line tool.
// The YamlLint library has five subsystems (Configuration, FileSelection, Linting, Rules, and Fixing), each with
// its own view, and the tool has its own subsystem views.
package YamlLintDesignViews {
    private import StandardViewDefinitions::*;
    private import YamlLint::*;
    private import YamlLintTool::*;

    view SoftwareStructureView : InterconnectionView {
        expose YamlLint::YamlLintSystem;
        expose YamlLintTool::YamlLintToolSystem;
        filter not (@SysML::Documentation);
    }

    view YamlLintView {
        expose YamlLintSystem;
    }

    view YamlLintToolView {
        expose YamlLintToolSystem;
    }

    view CliView {
        expose CliSubsystem;
    }

    view SelfTestView {
        expose SelfTestSubsystem;
    }

    view UtilitiesView {
        expose UtilitiesSubsystem;
    }

    view ConfigurationView {
        expose ConfigurationSubsystem;
    }

    view FileSelectionView {
        expose FileSelectionSubsystem;
    }

    view LintingView {
        expose LintingSubsystem;
    }

    view RulesView {
        expose RulesSubsystem;
    }

    view FixingView {
        expose FixingSubsystem;
    }

    view ToolchainView : InterconnectionView {
        expose OtsTools::Toolchain;
        filter not (@SysML::Documentation);
    }
}
