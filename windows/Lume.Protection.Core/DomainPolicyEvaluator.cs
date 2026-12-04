using System.Globalization;
using System.Net;

namespace Lume.Protection.Core;

/// <summary>
/// Evaluates hostname rules only. This class does not receive DNS traffic or change system settings.
/// </summary>
public sealed class DomainPolicyEvaluator
{
    /// <summary>
    /// Evaluates a hostname. The most specific matching rule wins; a block wins when duplicate
    /// rules have the same specificity. Hostnames with no matching rule are allowed.
    /// </summary>
    public DomainPolicyResult Evaluate(string hostname, IEnumerable<DomainRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var normalizedHost = NormalizeDomain(hostname);
        DomainRule? bestRule = null;
        var bestSpecificity = -1;

        foreach (var rule in rules)
        {
            ArgumentNullException.ThrowIfNull(rule);
            var normalizedRuleDomain = NormalizeDomain(rule.Domain);

            if (!Matches(normalizedHost, normalizedRuleDomain))
            {
                continue;
            }

            var specificity = CountLabels(normalizedRuleDomain);
            if (specificity > bestSpecificity ||
                (specificity == bestSpecificity && rule.Action == DomainRuleAction.Block))
            {
                bestRule = rule with { Domain = normalizedRuleDomain };
                bestSpecificity = specificity;
            }
        }

        var decision = bestRule?.Action == DomainRuleAction.Block
            ? DomainDecision.Block
            : DomainDecision.Allow;

        return new DomainPolicyResult(normalizedHost, decision, bestRule);
    }

    /// <summary>
    /// Converts a DNS hostname to its lowercase ASCII form and rejects URLs, IP addresses,
    /// wildcards, empty labels, and invalid DNS label characters.
    /// </summary>
    public static string NormalizeDomain(string domain)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);

        var candidate = domain.Trim();
        if (candidate.EndsWith(".", StringComparison.Ordinal))
        {
            candidate = candidate[..^1];
        }

        string ascii;
        try
        {
            ascii = new IdnMapping { UseStd3AsciiRules = true }.GetAscii(candidate)
                .ToLowerInvariant();
        }
        catch (ArgumentException exception)
        {
            throw new ArgumentException("The value is not a valid DNS hostname.", nameof(domain), exception);
        }

        if (ascii.Length is 0 or > 253 ||
            IPAddress.TryParse(ascii, out _) ||
            ascii.Contains('*') ||
            ascii.Contains('/') ||
            ascii.Contains(':'))
        {
            throw new ArgumentException("The value must be a DNS hostname, not a URL, IP address, or wildcard.", nameof(domain));
        }

        var labels = ascii.Split('.');
        if (labels.Length < 2 || labels.Any(label => !IsValidLabel(label)))
        {
            throw new ArgumentException("The value must contain valid DNS labels and at least one dot.", nameof(domain));
        }

        return ascii;
    }

    private static bool Matches(string hostname, string ruleDomain) =>
        hostname.Equals(ruleDomain, StringComparison.Ordinal) ||
        hostname.EndsWith($".{ruleDomain}", StringComparison.Ordinal);

    private static int CountLabels(string domain) => domain.Count(character => character == '.') + 1;

    private static bool IsValidLabel(string label)
    {
        if (label.Length is 0 or > 63 || label[0] == '-' || label[^1] == '-')
        {
            return false;
        }

        return label.All(character => char.IsAsciiLetterOrDigit(character) || character == '-');
    }
}
