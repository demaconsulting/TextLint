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

using System.Globalization;
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Integration;
using DemaConsulting.HelpCards.Testing;
using DemaConsulting.TextLint.Tool.Cli;

namespace DemaConsulting.TextLint.Tool.Tests.Cli;

/// <summary>
///     Unit tests for the HelpCommand class.
/// </summary>
public class HelpCommandTests
{
    /// <summary>
    ///     The widest line a printed help card may have.
    /// </summary>
    private const int MaxLineWidth = 120;

    /// <summary>
    ///     The terminal width at which the prose of a printed help card must fit: every line outside a
    ///     fenced code block, printed with <c>--width 80</c>, is at most this long.
    /// </summary>
    private const int TerminalWidth = 80;

    /// <summary>
    ///     The version the width test prints for the <c>{{version}}</c> token: a long prerelease version
    ///     with a commit hash, fixed so that the measured width does not depend on how the build stamps the
    ///     tool (a local build prints <c>0.0.0+hash</c>, a CI build <c>0.0.0-run.N+hash</c>).
    /// </summary>
    private const string RepresentativeVersion = "10.0.0-preview.123+0123456789abcdef0123456789abcdef01234567";

    /// <summary>
    ///     Test that the help verb alone prints the topic index and exits with code 0.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: run the help verb
        var answered = command.TryRun(["help"], out var exitCode);

        // Assert: the command answered, succeeded, and listed every root topic under the command header
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains($"{HelpCommand.ToolName} help <topic>", output.ToString());
        foreach (var topic in HelpCommand.RootCardIds)
        {
            Assert.Contains(topic, output.ToString());
        }
    }

    /// <summary>
    ///     Test that the shipped catalog passes validation with warnings treated as errors; the
    ///     validation covers the expected topics, the purpose tags, and the command examples.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_ShippedCatalog_PassesValidation()
    {
        // Arrange: validate exactly the composition the tool ships, with warnings as errors
        var configuration = HelpCommand.CreateOptions().GetCatalogConfiguration();
        var options = new HelpValidationOptions { WarningsAreErrors = true };

        // Act: validate the catalog; the validator throws an exception that lists every defect
        var exception = Record.Exception(() => HelpCardValidator.AssertValid(configuration, options));

        // Assert: no defect was found
        Assert.Null(exception);
    }

    /// <summary>
    ///     Test that every card prints in lines no wider than the maximum line width.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_EveryCard_FitsMaximumLineWidth()
    {
        // Arrange: the cards the tool ships
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());

        // Act: print every card with the shipped options but a fixed version, with its links and tokens
        // expanded, and measure its widest line
        var widths = catalog.Cards.Select(card =>
        {
            var (answered, exitCode, text) = PrintCard("help", card.Id);
            return (card.Id, Answered: answered, ExitCode: exitCode, Width: SplitLines(text).Max(line => line.Length));
        }).ToList();

        // Assert: every card was answered with exit code 0, and none has a line wider than the maximum
        Assert.NotEmpty(widths);
        Assert.All(widths, width =>
        {
            Assert.True(width.Answered, $"Card '{width.Id}' was not answered.");
            Assert.Equal(0, width.ExitCode);
            Assert.True(
                width.Width <= MaxLineWidth,
                $"Card '{width.Id}' has a line of {width.Width} characters; the maximum is {MaxLineWidth}.");
        });
    }

    /// <summary>
    ///     Test that every card printed as text at a width of 80 has no line wider than 80 characters outside
    ///     its fenced code blocks.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_EveryCardAtWidth80_ProseFitsTerminalWidth()
    {
        // Arrange: the cards the tool ships
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());

        // Act: print every card as text at a width of 80 with a fixed version, and collect the lines outside
        // fenced code blocks that are wider than 80 characters
        var results = catalog.Cards.Select(card =>
        {
            var (answered, exitCode, text) = PrintCard(
                "help", card.Id, "--format", "text", "--width", TerminalWidth.ToString(CultureInfo.InvariantCulture));
            var wide = ProseLines(text).Where(line => line.Length > TerminalWidth).ToList();
            return (card.Id, Answered: answered, ExitCode: exitCode, Wide: wide);
        }).ToList();

        // Assert: every card was answered with exit code 0, and no prose line is wider than the terminal
        Assert.NotEmpty(results);
        Assert.All(results, result =>
        {
            Assert.True(result.Answered, $"Card '{result.Id}' was not answered.");
            Assert.Equal(0, result.ExitCode);
            Assert.True(
                result.Wide.Count == 0,
                $"Card '{result.Id}' has prose lines wider than {TerminalWidth} characters:\n" +
                string.Join('\n', result.Wide));
        });
    }

    /// <summary>
    ///     Prints one help answer with the shipped options but the fixed <see cref="RepresentativeVersion"/>.
    /// </summary>
    /// <param name="args">The arguments of the help command, starting with <c>help</c>.</param>
    /// <returns>Whether the command was answered, its exit code, and the text it printed.</returns>
    private static (bool Answered, int ExitCode, string Text) PrintCard(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var shipped = HelpCommand.CreateOptions(output, error);
        var cli = HelpCli.Create(new HelpCliOptions
        {
            ToolName = shipped.ToolName,
            Version = RepresentativeVersion,
            ConfigureCatalog = shipped.ConfigureCatalog,
            CommandTemplate = shipped.CommandTemplate,
            DefaultWidth = shipped.DefaultWidth,
            Output = output,
            Error = error
        });
        var answered = cli.TryRun(args, out var exitCode);
        return (answered, exitCode, output.ToString());
    }

    /// <summary>
    ///     Splits printed text into lines without their line terminators.
    /// </summary>
    /// <param name="text">The printed text.</param>
    /// <returns>The lines of the text.</returns>
    private static IEnumerable<string> SplitLines(string text) =>
        text.Split('\n').Select(line => line.TrimEnd('\r'));

    /// <summary>
    ///     Gets the lines of printed text that lie outside fenced code blocks; the fence lines themselves are
    ///     skipped too.
    /// </summary>
    /// <param name="text">The printed text.</param>
    /// <returns>The prose lines of the text.</returns>
    private static IEnumerable<string> ProseLines(string text)
    {
        var inFence = false;
        foreach (var line in SplitLines(text))
        {
            var trimmed = line.TrimStart();
            if (trimmed.StartsWith("```", StringComparison.Ordinal) || trimmed.StartsWith("~~~", StringComparison.Ordinal))
            {
                inFence = !inFence;
                continue;
            }

            if (!inFence)
            {
                yield return line;
            }
        }
    }
}
