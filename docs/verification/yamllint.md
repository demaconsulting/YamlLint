# YamlLint

## Verification Approach

System-level verification combines three kinds of evidence. Requirement evidence comes from package
inspection and assembly inspection; the project configuration check is a design-constraint guard
that is not linked to a requirement:

- **Package inspection**: after packing the library, the build pipeline runs FileAssert
  (`.fileassert.yaml`, tag `packages`) against the real `DemaConsulting.YamlLint.<version>.nupkg`
  and its `.snupkg`. The checks assert the package id, the `lib/net10.0` and `lib/net11.0` assemblies and XML
  documentation, and the publisher, license, README, and icon metadata. This is the evidence for
  the NuGet package requirement, because it inspects the artifact that is actually published.
  The library package id is a prefix of the tool package id, so the build asserts the library
  package after packing only the library and before packing the tool.
- **Project configuration** *(guard, not requirement evidence)*: FileAssert (tag `library-project`)
  checks that the library project file enables `IsAotCompatible` and `TreatWarningsAsErrors`,
  guarding the Trimming and Native AOT design constraint described in the system design.
- **Assembly inspection**: unit-test-style checks in `YamlLintTests.cs` load the compiled
  `DemaConsulting.YamlLint` assembly by name and inspect its identity, metadata, target framework,
  trim-compatibility marker, and referenced assemblies through reflection. The library exposes no
  public types yet, so there is no behavior to exercise. No mocking is used.

The trim and AOT analyzers run on every build with warnings treated as errors, so any trim- or
AOT-unsafe construct fails the build; the assembly-level test confirms the resulting assembly
carries the trim-compatibility marker. These checks verify analyzer configuration only and are not
linked to a requirement, because Native AOT support is a design constraint in this release and no
Native AOT consumer is published or run.

## Test Environment

Package and project checks run in the build job on Windows, Linux, and macOS, against the package
produced by `dotnet pack` in that job; FileAssert is the only tool required. Assembly tests run
under xUnit on .NET 10.0 and .NET 11.0 on the same platforms. The test project references the
library project, so the library assembly is present beside the test assembly. No services or
special configuration are required.

## Acceptance Criteria

- All FileAssert package and project checks pass on every build.
- The library package contains exactly one `net10.0` and one `net11.0` assembly, each with its XML
  documentation, and its nuspec names the package `DemaConsulting.YamlLint` with the publisher, MIT
  license, README, and icon metadata.
- A symbols package is produced alongside the library package.
- The library project enables `IsAotCompatible` and `TreatWarningsAsErrors` (design-constraint
  guard).
- All system-level tests pass on every supported platform with zero failures.
- The library assembly name equals the NuGet package name.
- The product and company metadata identify the package and DEMA Consulting.
- The assembly targets the .NET runtime it runs on (.NET 10 and .NET 11).
- The assembly declares itself trimmable.
- The assembly does not reference the tool assembly.

## Test Scenarios

**YamlLint_Package_Packed_ContainsLibraryAssemblies**: FileAssert inspects the produced library
package and finds exactly one `lib/net10.0/DemaConsulting.YamlLint.dll` and one
`lib/net11.0/DemaConsulting.YamlLint.dll` (and no other framework folder), their XML documentation
files, and the companion `.snupkg`. This scenario is tested by
`YamlLint_Package_Packed_ContainsLibraryAssemblies`.

**YamlLint_Package_Packed_HasPackageMetadata**: FileAssert inspects the nuspec inside the produced
library package and finds the id `DemaConsulting.YamlLint`, the author, the MIT license expression,
and the README and icon references, with `README.md` and `Icon.png` present in the package. This
scenario is tested by `YamlLint_Package_Packed_HasPackageMetadata`.

**YamlLint_Project_Configured_EnablesTrimAotAnalyzersAsErrors**: FileAssert inspects the library
project file and finds `IsAotCompatible` and `TreatWarningsAsErrors` both set to `true`. This is a
design-constraint guard and is not linked to a requirement. This scenario is tested by
`YamlLint_Project_Configured_EnablesTrimAotAnalyzersAsErrors`.

**YamlLint_Assembly_Loaded_HasPackageName**: The library assembly is loaded by name and its simple
name is `DemaConsulting.YamlLint`. This scenario also serves as the per-platform evidence that the
library builds and runs on Windows, Linux, and macOS. This scenario is tested by
`YamlLint_Assembly_Loaded_HasPackageName`.

**YamlLint_Assembly_Loaded_HasPackageMetadata**: The loaded assembly's product metadata is
`DemaConsulting.YamlLint` and its company metadata is `DEMA Consulting`. This scenario is tested by
`YamlLint_Assembly_Loaded_HasPackageMetadata`.

**YamlLint_Assembly_Loaded_TargetsRunningRuntime**: The loaded assembly's target framework attribute
names the major .NET version the test runs on. Run under each target framework of the test project,
it proves the library supports the .NET 10 and .NET 11 runtimes. This scenario is tested by
`YamlLint_Assembly_Loaded_TargetsRunningRuntime`.

**YamlLint_Assembly_Loaded_IsMarkedTrimCompatible**: The loaded assembly carries the `IsTrimmable`
assembly metadata set to `True`, guarding the Trimming and Native AOT design constraint: the marker
is emitted only when the project enables `IsAotCompatible`. This is not linked to a requirement.
This scenario is tested by `YamlLint_Assembly_Loaded_IsMarkedTrimCompatible`.

**YamlLint_Assembly_Loaded_DoesNotReferenceTool**: The loaded assembly's referenced-assembly list
does not include `DemaConsulting.YamlLint.Tool`, proving the library is usable without the tool
and that the dependency direction (tool depends on library) is not inverted. This scenario is
tested by `YamlLint_Assembly_Loaded_DoesNotReferenceTool`.
