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

namespace DemaConsulting.YamlLint.Tool.Tests;

// Tests share Console state, so they must not run in parallel.
/// <summary>
/// Defines the Sequential test collection.
/// Tests in this collection are disabled from running in parallel to
/// prevent conflicts when sharing Console state.
/// </summary>
[CollectionDefinition("Sequential", DisableParallelization = true)]
public sealed class SequentialCollection { }

/// <summary>
///     Prepares the environment of the test process before any test runs.
/// </summary>
internal static class TestEnvironment
{
    /// <summary>
    ///     Removes the GitHub Actions variables from the process, once, at start-up.
    /// </summary>
    /// <remarks>
    ///     The default format of the tool depends on <c>GITHUB_ACTIONS</c>, which every GitHub Actions run sets,
    ///     and the tests that run the tool without a format expect the standard format wherever they run. This
    ///     runs before the first test, so no test races it. Tests of the variable pass their own environment to
    ///     the context, or set it for a child process.
    /// </remarks>
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void ClearGitHubActionsVariables()
    {
        Environment.SetEnvironmentVariable("GITHUB_ACTIONS", null);
        Environment.SetEnvironmentVariable("GITHUB_WORKFLOW", null);
    }
}
