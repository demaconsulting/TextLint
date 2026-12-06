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

using System.Text.RegularExpressions;
using DemaConsulting.TextLint.Tool.Cli;

namespace DemaConsulting.TextLint.Tool.Tests.TestSupport;

/// <summary>
///     Assertions on the topic index that the help command prints.
/// </summary>
/// <remarks>
///     The index is a header line, <c>Help topics (textlint help &lt;topic&gt;):</c>, followed by one row per
///     topic: the topic id, at least two spaces, and the start of its description. A topic id counts as listed
///     only when it begins a row, so an id that merely appears in a description does not satisfy the check.
/// </remarks>
internal static class HelpIndexAssert
{
    /// <summary>
    ///     Asserts that the output holds the header of the topic index.
    /// </summary>
    /// <param name="output">The text the help command printed.</param>
    /// <param name="title">The start of the header line, such as <c>Help topics</c>.</param>
    public static void HasHeader(string output, string title = "Help topics")
    {
        Assert.Matches(
            $"(?m)^{Regex.Escape(title)}.* \\({Regex.Escape(HelpCommand.ToolName)} help <topic>\\):[ \\t]*\\r?$",
            output);
    }

    /// <summary>
    ///     Asserts that the output holds a row of the topic index for the topic.
    /// </summary>
    /// <param name="output">The text the help command printed.</param>
    /// <param name="topic">The topic id.</param>
    public static void HasRow(string output, string topic)
    {
        Assert.Matches($"(?m)^[ \\t]*{Regex.Escape(topic)}[ \\t]{{2,}}\\S", output);
    }

    /// <summary>
    ///     Asserts that the output holds the header of the topic index and a row for every root topic.
    /// </summary>
    /// <param name="output">The text the help command printed.</param>
    public static void ListsEveryRootTopic(string output)
    {
        HasHeader(output);
        foreach (var topic in HelpCommand.RootCardIds)
        {
            HasRow(output, topic);
        }
    }
}
