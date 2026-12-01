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

using DemaConsulting.YamlLint.Configuration;

namespace DemaConsulting.YamlLint.Tool.Tests.TestSupport;

/// <summary>
///     Prepares the working directory of a help example before its command runs: it supplies the files that
///     the help runner cannot save, and shields the example from configuration files outside the directory.
/// </summary>
/// <remarks>
///     The runner of the help examples saves every <c>source</c> example with LF line endings and exactly one
///     final line feed, so a file without a final line feed cannot be shown as an example. Such a file is
///     defined here, in C#, because the editor and formatting settings of the repository insert a final
///     newline into every checked-in text file. Bad YAML is never checked in as a <c>.yaml</c> file.
/// </remarks>
internal static class HelpExampleFixtures
{
    /// <summary>
    ///     The content of the example file <c>no-final-newline.yaml</c>: a document start marker and one line
    ///     without a line feed.
    /// </summary>
    public const string NoFinalNewlineYaml = "---\nname: demo";

    /// <summary>
    ///     The configuration that stops the search for a configuration file inside the working directory.
    /// </summary>
    public const string StopperConfiguration = "---\nextends: default\n";

    /// <summary>
    ///     The files that a command may name and the runner does not save, by file name.
    /// </summary>
    private static readonly Dictionary<string, string> Fixtures = new(StringComparer.Ordinal)
    {
        ["no-final-newline.yaml"] = NoFinalNewlineYaml
    };

    /// <summary>
    ///     Gets the names of the fixture files.
    /// </summary>
    public static IReadOnlyCollection<string> FixtureNames => Fixtures.Keys;

    /// <summary>
    ///     Prepares a working directory for one command: writes each fixture that the command names, and
    ///     writes a configuration file when the directory has none, so that the search for a configuration
    ///     file ends there and a stray file in a parent folder cannot change the result.
    /// </summary>
    /// <param name="workingDirectory">The working directory of the command.</param>
    /// <param name="arguments">The arguments of the command.</param>
    public static void Prepare(string workingDirectory, IEnumerable<string> arguments)
    {
        foreach (var argument in arguments)
        {
            if (Fixtures.TryGetValue(argument, out var content))
            {
                File.WriteAllText(Path.Combine(workingDirectory, argument), content);
            }
        }

        var hasConfiguration = SettingsLocator.FileNames.Any(name => File.Exists(Path.Combine(workingDirectory, name)));
        if (!hasConfiguration)
        {
            File.WriteAllText(Path.Combine(workingDirectory, SettingsLocator.FileNames[1]), StopperConfiguration);
        }
    }
}
