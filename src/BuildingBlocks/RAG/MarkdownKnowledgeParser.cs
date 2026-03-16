using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace HotelGuestAgenticSupportPlatform.RAG;

public sealed class MarkdownKnowledgeParser
{
    public IReadOnlyList<KnowledgeChunkRecord> ParseDirectory(string directoryPath)
    {
        if (!Directory.Exists(directoryPath))
        {
            return [];
        }

        var files = Directory.GetFiles(directoryPath, "*.md", SearchOption.TopDirectoryOnly);
        var chunks = new List<KnowledgeChunkRecord>();

        foreach (var file in files)
        {
            chunks.AddRange(ParseFile(file));
        }

        return chunks;
    }

    public IReadOnlyList<KnowledgeChunkRecord> ParseFile(string filePath)
    {
        var content = File.ReadAllText(filePath);
        var lines = content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var tags = new List<string>();
        var title = Path.GetFileNameWithoutExtension(filePath);
        var bodyStart = 0;

        if (lines.Length > 0 && lines[0] == "---")
        {
            for (var i = 1; i < lines.Length; i++)
            {
                if (lines[i] == "---")
                {
                    bodyStart = i + 1;
                    break;
                }

                var parts = lines[i].Split(':', 2, StringSplitOptions.TrimEntries);
                if (parts.Length != 2)
                {
                    continue;
                }

                if (parts[0].Equals("title", StringComparison.OrdinalIgnoreCase))
                {
                    title = parts[1].Trim();
                }

                if (parts[0].Equals("tags", StringComparison.OrdinalIgnoreCase))
                {
                    tags.AddRange(
                        parts[1]
                            .Trim('[', ']')
                            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Select(tag => tag.Trim('"')));
                }
            }
        }

        var body = string.Join('\n', lines.Skip(bodyStart)).Trim();
        var sections = Regex.Split(body, @"(?=^##\s)", RegexOptions.Multiline)
            .Where(section => !string.IsNullOrWhiteSpace(section))
            .ToArray();

        if (sections.Length == 0)
        {
            sections = [body];
        }

        var chunks = new List<KnowledgeChunkRecord>();

        foreach (var section in sections)
        {
            foreach (var chunk in ChunkText(section.Trim(), 700, 120))
            {
                chunks.Add(
                    new KnowledgeChunkRecord(
                        ComputeId(filePath, chunk),
                        filePath,
                        title,
                        tags,
                        chunk));
            }
        }

        return chunks;
    }

    private static IReadOnlyList<string> ChunkText(string text, int maxLength, int overlap)
    {
        if (text.Length <= maxLength)
        {
            return [text];
        }

        var results = new List<string>();
        var start = 0;

        while (start < text.Length)
        {
            var length = Math.Min(maxLength, text.Length - start);
            var chunk = text.Substring(start, length).Trim();
            results.Add(chunk);

            if (start + length >= text.Length)
            {
                break;
            }

            start += Math.Max(1, maxLength - overlap);
        }

        return results;
    }

    private static string ComputeId(string filePath, string chunk)
    {
        var input = $"{filePath}:{chunk}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash).ToLowerInvariant()[..24];
    }
}
