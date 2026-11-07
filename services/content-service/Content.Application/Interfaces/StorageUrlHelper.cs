using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Content.Application.Interfaces;

public static class StorageUrlHelper
{
    public static string? ExtractStorageKey(string? urlOrKey)
    {
        if (string.IsNullOrWhiteSpace(urlOrKey)) return null;

        var clean = urlOrKey.Trim();

        if (Uri.TryCreate(clean, UriKind.Absolute, out var uri))
        {
            clean = Uri.UnescapeDataString(uri.AbsolutePath);
        }

        clean = clean.TrimStart('/');
        const string mediaPrefix = "api/content/media/";
        if (clean.StartsWith(mediaPrefix, StringComparison.OrdinalIgnoreCase))
        {
            clean = clean[mediaPrefix.Length..];
        }

        if (clean.Contains("..")) return null;

        return string.IsNullOrWhiteSpace(clean) ? null : clean;
    }

    public static List<string> ExtractStorageKeysFromMarkdown(string? markdown)
    {
        var keys = new List<string>();
        if (string.IsNullOrWhiteSpace(markdown)) return keys;

        var matches = Regex.Matches(markdown, @"!\[.*?\]\((.*?)\)");
        foreach (Match match in matches)
        {
            if (match.Groups.Count > 1)
            {
                var url = match.Groups[1].Value.Trim();
                var key = ExtractStorageKey(url);
                if (!string.IsNullOrWhiteSpace(key) && !keys.Contains(key))
                {
                    keys.Add(key);
                }
            }
        }
        return keys;
    }
}
