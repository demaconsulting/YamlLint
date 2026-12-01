## ApiMark Verification

This document provides the verification evidence for the ApiMark OTS software item. Requirements for this OTS
item are defined in the ApiMark OTS Software Requirements document.

### Required Functionality

ApiMark shall generate Markdown API documentation from the library assembly and its XML documentation file, and
the documentation shall be packed into the `api/` folder of the NuGet package.

### Verification Approach

ApiMark is verified through artifact content validation using FileAssert. After the library package is built,
FileAssert asserts that the `.nupkg` archive contains `api/api.md` (which names the
`DemaConsulting.YamlLint.Linting` namespace), one page for each of the four namespaces `Configuration`,
`FileSelection`, `Linting`, and `Rules`, and at least 50 documentation files under `api/**/*.md`. Passing this
assertion proves that ApiMark executed and produced meaningful output that was bundled into the package. The
test is named in the OTS requirements and tracked by ReqStream.

### Test Environment

The standard CI build job after the Release build and the packing of the library. The test is selected by the
`packages` tag of `.fileassert.yaml` (`dotnet fileassert packages library-project`) and runs with the other
package assertions, before the tool package is packed. No network access or external services are required.

### Acceptance Criteria

- The FileAssert package assertion passes without error.
- The `.nupkg` archive contains exactly one `api/api.md` that mentions `DemaConsulting.YamlLint.Linting`.
- The `.nupkg` archive contains exactly one page for each namespace of the library.
- The `.nupkg` archive contains at least 50 files matching `api/**/*.md`.
- The requirement `YamlLint-OTS-ApiMark` is linked to the named test identifier in the ReqStream trace matrix.

### Test Scenarios

#### ApiMark_NuGetPackageContainsDocs

**Scenario**: The library is built and packed in Release configuration and FileAssert inspects the resulting
`.nupkg` archive for the generated API documentation.

**Expected**: The archive contains exactly one `api/api.md` naming the `DemaConsulting.YamlLint.Linting`
namespace, exactly one page for each of the four namespaces, and at least 50 `api/**/*.md` files.

**Requirement coverage**: `YamlLint-OTS-ApiMark`.

### Requirements Coverage

- **`YamlLint-OTS-ApiMark`**: ApiMark_NuGetPackageContainsDocs
