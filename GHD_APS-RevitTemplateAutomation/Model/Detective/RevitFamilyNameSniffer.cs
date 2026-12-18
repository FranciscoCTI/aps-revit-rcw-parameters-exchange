using GHD_RevitTemplateAutomation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

public static class RfaCategorySniffer
{

    /// <summary>
    /// Attempts to extract a Revit category token/name from an .RFA file WITHOUT opening it in Revit.
    /// Heuristic approach: reads file bytes, decodes to text, then regex-scans for category-like tokens.
    /// </summary>
    public static string TryExtractCategory(string rfaPath)
    {
        if (string.IsNullOrWhiteSpace(rfaPath))
            throw new ArgumentException("Path is null/empty.", nameof(rfaPath));

        byte[] bytes = File.ReadAllBytes(rfaPath);

        // 1) Decode into a "searchable" string:
        // RFA has mixed binary + text chunks. We decode with Latin1 to preserve 1:1 byte mapping
        // then strip lots of nulls to make regex scanning easier.
        string text = Encoding.GetEncoding("ISO-8859-1").GetString(bytes);
        text = text.Replace('\0', ' ');

        // Optional: reduce noise (keep printable range, whitespace)
        text = Sanitize(text);

        var allowedCategories = BackGroundLayer.AnnotationCategories;

        if (allowedCategories.Any(x=>text.ToUpper().Contains(x.ToUpper())))
        {
            var possibleCats = allowedCategories.Where(x => text.ToUpper().Contains(x.ToUpper()));

            return possibleCats.FirstOrDefault();
        }

        return null;
    }

    private static string Sanitize(string s)
    {
        // keep printable ASCII + whitespace; drop other control chars
        var sb = new StringBuilder(s.Length);
        foreach (char c in s)
        {
            if (c == '\r' || c == '\n' || c == '\t' || c == ' ')
                sb.Append(' ');
            else if (c >= 32 && c <= 126)
                sb.Append(c);
            else
                sb.Append(' ');
        }
        return sb.ToString();
    }
}

