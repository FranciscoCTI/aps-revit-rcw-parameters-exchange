using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

public static class JaroWinkler
{
    /// <summary>
    /// Optional: remove diacritics and lower-case to make comparisons accent-insensitive.
    /// Disable if you need accent-sensitive matching.
    /// </summary>
    public static string NormalizeBasic(string text)
    {
        if (text == null) return string.Empty;
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(capacity: normalized.Length);
        foreach (var c in normalized)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(c);
            if (cat != UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Jaro similarity in [0,1]. 1 = identical.
    /// </summary>
    public static double Jaro(string a, string b, bool normalize = true)
    {
        if (a == null) a = string.Empty;
        if (b == null) b = string.Empty;

        if (normalize)
        {
            a = NormalizeBasic(a);
            b = NormalizeBasic(b);
        }

        if (a == b) return 1.0;

        int la = a.Length, lb = b.Length;
        if (la == 0 || lb == 0) return 0.0;

        int matchDistance = Math.Max(0, Math.Max(la, lb) / 2 - 1);

        bool[] aMatches = new bool[la];
        bool[] bMatches = new bool[lb];

        // Count matches
        int matches = 0;
        for (int i = 0; i < la; i++)
        {
            int start = Math.Max(0, i - matchDistance);
            int end = Math.Min(i + matchDistance + 1, lb);

            for (int j = start; j < end; j++)
            {
                if (bMatches[j]) continue;
                if (a[i] != b[j]) continue;

                aMatches[i] = true;
                bMatches[j] = true;
                matches++;
                break;
            }
        }

        if (matches == 0) return 0.0;

        // Count transpositions
        int k = 0;
        int halfTranspositions = 0;
        for (int i = 0; i < la; i++)
        {
            if (!aMatches[i]) continue;
            while (!bMatches[k]) k++;
            if (a[i] != b[k]) halfTranspositions++;
            k++;
        }
        int transpositions = halfTranspositions / 2;

        double jaro = (matches / (double)la
                     + matches / (double)lb
                     + (matches - transpositions) / (double)matches) / 3.0;

        return jaro;
    }

    /// <summary>
    /// Jaro–Winkler similarity in [0,1]. 1 = identical.
    /// prefixScale typically 0.1 (Winkler's suggestion). maxPrefix usually 4.
    /// </summary>
    public static double JaroWinklerSimilarity(
        string a,
        string b,
        double prefixScale = 0.1,
        int maxPrefix = 4,
        bool normalize = true)
    {
        if (a == null) a = string.Empty;
        if (b == null) b = string.Empty;

        string aa = normalize ? NormalizeBasic(a) : a;
        string bb = normalize ? NormalizeBasic(b) : b;

        if (aa == bb) return 1.0;

        double jaro = Jaro(aa, bb, normalize: false); // already normalized above if needed

        // Common prefix length (up to maxPrefix)
        int prefix = 0;
        int bound = Math.Min(Math.Min(maxPrefix, aa.Length), bb.Length);
        for (int i = 0; i < bound; i++)
        {
            if (aa[i] == bb[i]) prefix++;
            else break;
        }

        return jaro + prefix * prefixScale * (1.0 - jaro);
    }

    /// <summary>
    /// Returns the most similar candidate with its score using Jaro–Winkler.
    /// </summary>
    public static (string Candidate, double Score) BestMatch(
        string query,
        IEnumerable<string> candidates,
        double prefixScale = 0.1,
        int maxPrefix = 4,
        bool normalize = true)
    {
        string best = null;
        double bestScore = double.NegativeInfinity;

        foreach (var c in candidates)
        {
            double s = JaroWinklerSimilarity(query, c, prefixScale, maxPrefix, normalize);
            if (s > bestScore)
            {
                best = c;
                bestScore = s;
            }
        }
        return (best ?? string.Empty, double.IsNegativeInfinity(bestScore) ? 0.0 : bestScore);
    }
}
