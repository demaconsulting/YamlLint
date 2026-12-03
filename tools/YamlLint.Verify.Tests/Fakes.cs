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
using DemaConsulting.YamlLint.Verify.Checks;
using DemaConsulting.YamlLint.Verify.FixCheck;
using DemaConsulting.YamlLint.Verify.Python;

namespace DemaConsulting.YamlLint.Verify.Tests;

/// <summary>
///     A fake of Python yamllint that answers from a table.
/// </summary>
internal sealed class FakeTheirLinter : ITheirLinter
{
    /// <summary>
    ///     Gets or sets whether the preflight succeeds.
    /// </summary>
    public bool Available { get; set; } = true;

    /// <summary>
    ///     Gets the problems to report for a path (by file name); a file that is not listed has none.
    /// </summary>
    public Dictionary<string, TheirResult> ByFileName { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Gets the configurations that were asked for.
    /// </summary>
    public List<string> ConfigsAsked { get; } = [];

    /// <inheritdoc />
    public Task<(bool Available, string Description)> PreflightAsync() =>
        Task.FromResult((Available, Available ? "fake yamllint 0.0" : "fake yamllint is not available"));

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<string, TheirResult>> LintAsync(ConfigChoice config, IReadOnlyList<string> files, int jobs, TimeSpan timeout)
    {
        ConfigsAsked.Add(config.Name);
        IReadOnlyDictionary<string, TheirResult> result = files.ToDictionary(
            static file => file,
            file => ByFileName.TryGetValue(Path.GetFileName(file), out var known) ? known : new TheirResult([], null, false),
            StringComparer.OrdinalIgnoreCase);
        return Task.FromResult(result);
    }
}

/// <summary>
///     A fake of PyYAML that returns the text itself as the canonical data, or a failure.
/// </summary>
internal sealed class FakePyYamlLoader : IPyYamlLoader
{
    /// <summary>
    ///     Gets or sets whether the preflight succeeds.
    /// </summary>
    public bool Available { get; set; } = true;

    /// <summary>
    ///     Gets or sets a function that turns a text into its load; the default uses the data model of the verifier.
    /// </summary>
    public Func<string, PyYamlLoad> Load { get; set; } = static text => FromModel(YamlDataModel.Load(text));

    /// <summary>
    ///     Gets or sets an exception to throw instead of answering.
    /// </summary>
    public Exception? Throw { get; set; }

    /// <summary>
    ///     Converts a load of the data model into a load of PyYAML.
    /// </summary>
    /// <param name="model">The load of the data model.</param>
    /// <returns>The same outcome as a PyYAML load.</returns>
    public static PyYamlLoad FromModel(ModelLoad model) => new(model.Loaded, model.Canonical, model.Error);

    /// <inheritdoc />
    public Task<(bool Available, string Description)> PreflightAsync() =>
        Task.FromResult((Available, Available ? "fake PyYAML 0.0" : "fake PyYAML is not available"));

    /// <inheritdoc />
    public Task<IReadOnlyList<PyYamlLoad>> LoadAsync(IReadOnlyList<string> texts, TimeSpan timeout)
    {
        if (Throw is not null)
        {
            throw Throw;
        }

        IReadOnlyList<PyYamlLoad> loads = [.. texts.Select(Load)];
        return Task.FromResult(loads);
    }
}

/// <summary>
///     A fixer that applies a function to the text.
/// </summary>
internal sealed class FakeFixer : IYamlFixAdapter
{
    /// <summary>
    ///     Gets or sets the function that fixes a text; the default changes nothing.
    /// </summary>
    public Func<string, FixAttempt> Behavior { get; set; } = static text => new FixAttempt(text);

    /// <summary>
    ///     Gets or sets whether the fixer reports itself as available.
    /// </summary>
    public bool Available { get; set; } = true;

    /// <summary>
    ///     Gets the number of calls.
    /// </summary>
    public int Calls { get; private set; }

    /// <summary>
    ///     Gets or sets whether the fixer reports that it runs the unsafe fixes.
    /// </summary>
    public bool UnsafeFixes { get; set; }

    /// <inheritdoc />
    public string Name => "fake fixer";

    /// <inheritdoc />
    public bool IsAvailable(out string reason)
    {
        reason = Available ? string.Empty : "the fake fixer is not available";
        return Available;
    }

    /// <inheritdoc />
    public FixAttempt Fix(string text, string displayPath, YamlLintSettings settings)
    {
        Calls++;
        return Behavior(text);
    }
}
