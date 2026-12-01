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

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     The stage of a fixing pass in which the fixes of a rule are applied.
/// </summary>
/// <remarks>
///     A pass applies the fixes of the lowest stage that has any and then checks the document again, so a
///     later stage decides on text that the earlier stages have already cleaned up: wrapping a line only after
///     its spaces are fixed, for example, avoids wrapping lines that the other fixes make short enough.
/// </remarks>
internal enum FixPhase
{
    /// <summary>
    ///     Fixes that rewrite content in a way that is equivalent for the loaded data, such as the spelling of
    ///     a value; they come first because they change how long and how complex the text is.
    /// </summary>
    Content = 0,

    /// <summary>
    ///     Fixes of whitespace, markers, and comments that do not move content between lines.
    /// </summary>
    Layout = 1,

    /// <summary>
    ///     Fixes that move content to other lines to keep lines short.
    /// </summary>
    Wrapping = 2
}
