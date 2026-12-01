// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

namespace DemaConsulting.YamlLint.Verify.Python;

/// <summary>
///     Runs Python yamllint, the reference of lint-diff.
/// </summary>
/// <remarks>
///     This is the seam between the verifier and Python: the tests of the comparison use a fake, the real run uses
///     <see cref="PythonYamllint"/>.
/// </remarks>
internal interface ITheirLinter
{
    /// <summary>
    ///     Checks that yamllint can be run.
    /// </summary>
    /// <returns>A text that names the version, or the reason it cannot be run.</returns>
    Task<(bool Available, string Description)> PreflightAsync();

    /// <summary>
    ///     Lints files with one configuration.
    /// </summary>
    /// <param name="config">The configuration. Must not be null.</param>
    /// <param name="files">The full paths of the files. Must not be null.</param>
    /// <param name="jobs">The number of yamllint processes that run at the same time.</param>
    /// <param name="timeout">The time limit for one process.</param>
    /// <returns>The result for every file, keyed by the full path.</returns>
    Task<IReadOnlyDictionary<string, TheirResult>> LintAsync(ConfigChoice config, IReadOnlyList<string> files, int jobs, TimeSpan timeout);
}

/// <summary>
///     The outcome of loading one text with PyYAML.
/// </summary>
/// <param name="Loaded">Whether PyYAML could load every document.</param>
/// <param name="Data">The canonical form of the loaded data (a JSON text), or <see langword="null"/> when it could not be loaded.</param>
/// <param name="Error">The reason it could not be loaded, or <see langword="null"/>.</param>
internal sealed record PyYamlLoad(bool Loaded, string? Data, string? Error);

/// <summary>
///     Loads YAML texts with Python PyYAML, the independent parser of fix-check.
/// </summary>
/// <remarks>
///     The seam between the verifier and Python for the data check: the tests use a fake.
/// </remarks>
internal interface IPyYamlLoader
{
    /// <summary>
    ///     Checks that PyYAML can be run.
    /// </summary>
    /// <returns>A text that names the version, or the reason it cannot be run.</returns>
    Task<(bool Available, string Description)> PreflightAsync();

    /// <summary>
    ///     Loads texts in one Python process.
    /// </summary>
    /// <param name="texts">The YAML texts. Must not be null.</param>
    /// <param name="timeout">The time limit.</param>
    /// <returns>One result per text, in order.</returns>
    /// <exception cref="TimeoutException">Thrown when the time limit stopped Python.</exception>
    /// <exception cref="InvalidOperationException">Thrown when Python failed or gave an unusable answer.</exception>
    Task<IReadOnlyList<PyYamlLoad>> LoadAsync(IReadOnlyList<string> texts, TimeSpan timeout);
}
