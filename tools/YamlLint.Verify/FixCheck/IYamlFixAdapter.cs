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
///     touching the checks. The single class to update after the fix engine is integrated is
///     <see cref="YamlFixerAdapter"/>.
/// </remarks>
internal interface IYamlFixAdapter
{
    /// <summary>
    ///     Gets the name shown in the report.
    /// </summary>
    string Name { get; }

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
///         <b>This is the single place to update after the fix engine is integrated.</b> The engine is built on
///         another branch; until it is merged this adapter reports itself as unavailable and <c>fix-check</c>
///         stops with a setup error (use <c>--fixer identity</c> to exercise the checks without a fixer).
///     </para>
///     <para>
///         To integrate: (1) make <see cref="IsAvailable"/> return <see langword="true"/> and (2) make
///         <see cref="Fix"/> call the library, which is assumed to be
///         <c>YamlFixer.Fix(string text, string displayPath, YamlLintSettings settings)</c> returning the fixed text
///         and, when it refuses a fix that would change the data, a refusal reason; map that into a
///         <see cref="FixAttempt"/>. If the real signature differs, only the body of <see cref="Fix"/> changes.
///         Nothing else in the verifier depends on the fixer.
///     </para>
/// </remarks>
internal sealed class YamlFixerAdapter : IYamlFixAdapter
{
    /// <inheritdoc />
    public string Name => "YamlFixer (library)";

    /// <inheritdoc />
    public bool IsAvailable(out string reason)
    {
        reason = "The fix engine (YamlFixer) is not part of this build of the library yet; update "
            + "tools/YamlLint.Verify/FixCheck/YamlFixerAdapter.cs after the fix engine is integrated "
            + "(or use --fixer identity to test the checks themselves).";
        return false;
    }

    /// <inheritdoc />
    public FixAttempt Fix(string text, string displayPath, YamlLintSettings settings)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(displayPath);
        ArgumentNullException.ThrowIfNull(settings);
        throw new NotSupportedException("The fix engine of the library is not integrated yet (see YamlFixerAdapter).");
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
