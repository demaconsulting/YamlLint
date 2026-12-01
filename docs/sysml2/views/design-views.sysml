// Views rendered into docs/design/generated/ for the Design document.
// Per SysML2Tools syntax, 'expose' is only valid inside a named 'view' usage
// (not a 'view def' definition), and it - not 'render' - is what scopes the
// rendered diagram content.
//
// The repository holds two systems: the YamlLint library and the YamlLintTool command-line tool.
// The YamlLint library is flat - it has no subsystems or units yet - so it needs only the one
// system view.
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

    view RulesView {
        expose RulesSubsystem;
    }

    view ToolchainView : InterconnectionView {
        expose OtsTools::Toolchain;
        filter not (@SysML::Documentation);
    }
}
