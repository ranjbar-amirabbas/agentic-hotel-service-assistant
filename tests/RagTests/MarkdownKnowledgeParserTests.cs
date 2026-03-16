using FluentAssertions;
using HotelGuestAgenticSupportPlatform.RAG;

namespace RagTests;

public sealed class MarkdownKnowledgeParserTests
{
    [Fact]
    public void ParseFile_ExtractsTitleTagsAndChunks()
    {
        var parser = new MarkdownKnowledgeParser();
        var filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.md");

        File.WriteAllText(
            filePath,
            """
            ---
            title: Late Checkout Policy
            tags: [checkout, policy]
            ---

            ## Policy

            Late checkout can be requested subject to availability.

            ## Notes

            Front desk should confirm room number and departure date.
            """);

        try
        {
            var chunks = parser.ParseFile(filePath);

            chunks.Should().NotBeEmpty();
            chunks.Should().OnlyContain(chunk => chunk.Title == "Late Checkout Policy");
            chunks.Should().OnlyContain(chunk => chunk.Tags.Contains("checkout"));
            chunks.Select(x => x.Text).Should().Contain(text => text.Contains("Late checkout"));
        }
        finally
        {
            File.Delete(filePath);
        }
    }
}
