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
using DemaConsulting.YamlLint.Fixing;

namespace DemaConsulting.YamlLint.Verify.FixCheck;

/// <summary>
///     The result of fixing one text.
/// </summary>
/// <param name="Text">The fixed text; when the fixer refused, the text it was given.</param>
/// <param name="RefusedReason">Why the fixer refused to fix the text (for example because the fix would change the data), or <see langword="null"/> when it fixed the text.</param>
internal sealed record FixAttempt(string Text, string? RefusedReason = null);

/// <summary>
///     The one place where the verifier reaches the fix engine of the library.
/// </summary>
/// <remarks>
///     fix-check knows the fixer only through this interface, so the library API of the fixer can change without
///     touching the checks. The single class that calls the fix engine is
///     <see cref="YamlFixerAdapter"/>.
/// </remarks>
internal interface IYamlFixAdapter
{
    /// <summary>
    ///     Gets the name shown in the report.
    /// </summary>
    string Name { get; }

    /// <summary>
    ///     Gets a value indicating whether the fixer also runs the unsafe fixes, which may change how a value is
    ///     written (the YAML 1.2 reading) or the order of keys: fix-check then skips the YAML 1.2 data check and
    ///     expects no problem of a rule that has no fix to be gone.
    /// </summary>
    bool UnsafeFixes => false;

    /// <summary>
    ///     Determines whether the fixer can be called.
    /// </summary>
    /// <param name="reason">Receives why it cannot be called, or the empty string.</param>
    /// <returns><see langword="true"/> when <see cref="Fix"/> can be called.</returns>
    bool IsAvailable(out string reason);

    /// <summary>
    ///     Fixes a text in memory.
    /// </summary>
    /// <param name="text">The YAML text. Must not be null.</param>
    /// <param name="displayPath">The path to show in messages. Must not be null.</param>
    /// <param name="settings">The settings that decide which problems are fixed. Must not be null.</param>
    /// <returns>The fixed text, or the refusal.</returns>
    FixAttempt Fix(string text, string displayPath, YamlLintSettings settings);
}

/// <summary>
///     The adapter of the fix engine of the library (<c>YamlFixer</c>).
/// </summary>
/// <remarks>
///     <para>
///         This is the single place that calls the fix engine: <see cref="Fix"/> calls
///         <c>YamlFixer.FixText(text, displayPath, settings, options)</c> and maps the <c>FixedFile</c> into a
///         <see cref="FixAttempt"/>. If the API of the fixer changes, only the body of <see cref="Fix"/> changes;
///         nothing else in the verifier depends on the fixer.
///     </para>
///     <para>
///         The engine refuses a fix that would change the data of the file and still applies the others, and it
///         leaves the problem in the file. The adapter therefore returns the text that the engine produced and no
///         refusal, so that the checks of fix-check (data, comments, stability, lint clean) look at what the engine
///         wrote; a refused fix shows up as a problem that is left (the lint-clean check) with the rule that it
///         belongs to. Use <c>--fixer identity</c> to exercise the checks without a fixer.
///     </para>
/// </remarks>
internal sealed class YamlFixerAdapter : IYamlFixAdapter
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="YamlFixerAdapter"/> class.
    /// </summary>
    /// <param name="unsafeFixes">Whether the unsafe fixes of the library are enabled.</param>
    public YamlFixerAdapter(bool unsafeFixes = false) => UnsafeFixes = unsafeFixes;

    /// <inheritdoc />
    public string Name => UnsafeFixes ? "YamlFixer (library, with unsafe fixes)" : "YamlFixer (library)";

    /// <inheritdoc />
    public bool UnsafeFixes { get; }

    /// <inheritdoc />
    public bool IsAvailable(out string reason)
    {
        reason = string.Empty;
        return true;
    }

    /// <inheritdoc />
    public FixAttempt Fix(string text, string displayPath, YamlLintSettings settings)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(displayPath);
        ArgumentNullException.ThrowIfNull(settings);
        var fixedFile = YamlFixer.FixText(text, displayPath, settings, new FixOptions { UnsafeFixes = UnsafeFixes });
        return new FixAttempt(fixedFile.FixedText);
    }
}

/// <summary>
///     A fixer that changes nothing: it makes the data, comment and stability checks pass trivially and the
///     lint-clean check fail for every problem, which tests the checks themselves.
/// </summary>
internal sealed class IdentityFixAdapter : IYamlFixAdapter
{
    /// <inheritdoc />
    public string Name => "identity (changes nothing)";

    /// <inheritdoc />
    public bool IsAvailable(out string reason)
    {
        reason = string.Empty;
        return true;
    }

    /// <inheritdoc />
    public FixAttempt Fix(string text, string displayPath, YamlLintSettings settings)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(displayPath);
        ArgumentNullException.ThrowIfNull(settings);
        return new FixAttempt(text);
    }
}
