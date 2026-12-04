namespace Lume.Protection.Core;

/// <summary>Describes a local rule for a DNS hostname and all of its subdomains.</summary>
public sealed record DomainRule(string Domain, DomainRuleAction Action);

public enum DomainRuleAction
{
    Allow,
    Block
}

public enum DomainDecision
{
    Allow,
    Block
}

/// <summary>The outcome of evaluating one hostname against a local rule set.</summary>
public sealed record DomainPolicyResult(
    string Hostname,
    DomainDecision Decision,
    DomainRule? MatchedRule);
