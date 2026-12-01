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

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     How serious the problems of a rule are.
/// </summary>
/// <remarks>
///     <para>
///         Errors make a lint run fail; warnings are reported but let the run succeed unless strict mode is
///         requested. The level is a property of the rule's settings, not of the rule itself.
///     </para>
///     <para>
///         <b>Showing a level as text.</b> <c>ToString()</c> gives the member names <c>Error</c> and <c>Warning</c>.
///         Configuration files and the output of the <c>yamllint</c> tool use the lower case words <c>error</c> and
///         <c>warning</c>; get them with <c>level.ToString().ToLowerInvariant()</c>, and read them back with
///         <c>Enum.Parse&lt;RuleLevel&gt;(text, ignoreCase: true)</c>. The library offers no other conversion,
///         because the lower case form is a presentation of the two members and not a separate value.
///     </para>
/// </remarks>
public enum RuleLevel
{
    /// <summary>
    ///     Problems of the rule are warnings.
    /// </summary>
    Warning,

    /// <summary>
    ///     Problems of the rule are errors. This is the level of a rule that does not state one.
    /// </summary>
    Error
}
