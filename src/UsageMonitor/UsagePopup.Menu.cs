using UsageMonitor.Services;

namespace UsageMonitor;

// One account in the tray menu. NameKey is what a Rename is saved under (the usage-api account id, or the
// provider key when usage-api sent none). Toggle is the built-in show/hide flag for the four fixed slots and
// Antigravity; VisibilityId the per-account flag (Config.AccountVisibility) for the other accounts.
public sealed record AccountMenuEntry(string NameKey, string DefaultName, string? Email, UsagePopup.ProviderToggle? Toggle,
    string? VisibilityId);

// A provider's submenu: its accounts, then the options that apply to its accounts (e.g. Codex Spark bars).
public sealed record AccountMenuGroup(string Title, IReadOnlyList<AccountMenuEntry> Accounts,
    IReadOnlyList<(UsagePopup.ProviderToggle Key, string Label)> Options);

public partial class UsagePopup
{
    // Providers that are not accounts stay as plain toggles at the top level of the tray menu.
    private static readonly ProviderToggle[] GeneralToggleKeys =
        { ProviderToggle.OpenAi, ProviderToggle.OpenRouter, ProviderToggle.Jev, ProviderToggle.Gate, ProviderToggle.Zai, ProviderToggle.ZaiRequests };

    public static IReadOnlyList<(ProviderToggle Key, string Label)> GeneralProviderToggles =>
        ProviderToggles.Where(t => GeneralToggleKeys.Contains(t.Key)).ToArray();

    private static (ProviderToggle Key, string Label) Option(ProviderToggle key) => ProviderToggles.First(t => t.Key == key);

    // Codex and Claude accounts in their own submenus (Antigravity too when usage-api has its quota):
    // the built-in slots first, then every other account usage-api tracks, in usage-api's key order.
    public static IReadOnlyList<AccountMenuGroup> BuildAccountMenuGroups(IReadOnlyDictionary<string, AccountInfo>? accounts,
        IReadOnlyList<UsageAccount>? additional, AntigravityBlock? antigravity)
    {
        AccountInfo? Info(string key) => accounts != null && accounts.TryGetValue(key, out var info) ? info : null;
        AccountMenuEntry Fixed(string key, string name, ProviderToggle toggle) =>
            new(Info(key)?.Id ?? key, name, Info(key)?.Email, toggle, null);
        IEnumerable<AccountMenuEntry> Extra(string family) => (additional ?? Array.Empty<UsageAccount>())
            .Where(a => a.Key.StartsWith(family, StringComparison.Ordinal))
            .Select(a => new AccountMenuEntry(a.Id, ProviderLabel(a.Key), Info(a.Key)?.Email ?? AccountEmail(a), null, a.Id));

        var groups = new List<AccountMenuGroup>
        {
            new("Codex Accounts",
                new[] { Fixed("codex", "Codex #1", ProviderToggle.Codex), Fixed("codex2", "Codex #2", ProviderToggle.Codex2) }
                    .Concat(Extra("codex")).ToArray(),
                new[] { Option(ProviderToggle.CodexSpark) }),
            new("Claude Accounts",
                new[] { Fixed("claude", "Claude", ProviderToggle.Claude), Fixed("claude2", "Claude 2", ProviderToggle.Claude2) }
                    .Concat(Extra("claude")).ToArray(),
                new[] { Option(ProviderToggle.ClaudeDesign), Option(ProviderToggle.ClaudeFable), Option(ProviderToggle.Claude2Design) }),
        };
        if (antigravity != null)
            groups.Add(new("Antigravity",
                new[] { new AccountMenuEntry(AntigravityNameKey(antigravity), "Antigravity", null, ProviderToggle.Antigravity, null) },
                new[] { Option(ProviderToggle.AntigravityClaudeGpt) }));
        return groups;
    }

    // Antigravity has no account id in usage-api; its fixed account slot ("antigravity-personal") stands in.
    internal static string AntigravityNameKey(AntigravityBlock block) => "antigravity:" + block.Account;

    public IReadOnlyList<AccountMenuGroup> AccountMenuGroups =>
        BuildAccountMenuGroups(_lastStatus?.Accounts, _additionalAccounts, _lastStatus?.Antigravity);

    public string? GetAccountName(string nameKey) => _config.GetAccountName(nameKey);

    // "Work (Claude #4) — etdofresh@gmail.com" once renamed, "Claude #4 — etdofresh@gmail.com" before.
    public static string AccountMenuLabel(AccountMenuEntry entry, string? customName) =>
        (string.IsNullOrWhiteSpace(customName) ? entry.DefaultName : $"{customName} ({entry.DefaultName})")
        + (string.IsNullOrWhiteSpace(entry.Email) ? "" : " — " + entry.Email);

    public string AccountMenuLabel(AccountMenuEntry entry) => AccountMenuLabel(entry, GetAccountName(entry.NameKey));

    // Saves (or, with an empty name, clears) a display name and redraws the popup and the menu.
    public void SetAccountName(string nameKey, string? name)
    {
        _config.SetAccountName(nameKey, name);
        _accountsRenderKey = null;
        ReapplyProviderVisibility();
        AccountsChanged?.Invoke();
    }

    public bool IsAccountEntryVisible(AccountMenuEntry entry) =>
        entry.Toggle is { } toggle ? IsProviderVisible(toggle) : IsAccountVisible(entry.VisibilityId!);

    public void SetAccountEntryVisible(AccountMenuEntry entry, bool visible)
    {
        if (entry.Toggle is { } toggle) SetProviderVisible(toggle, visible);
        else SetAccountVisible(entry.VisibilityId!, visible);
    }

    // What the account submenus show; the menu is rebuilt only when this changes.
    private string? _menuSignature;
    private bool MenuSignatureChanged()
    {
        var signature = System.Text.Json.JsonSerializer.Serialize(AccountMenuGroups.Select(g => new
            { g.Title, Accounts = g.Accounts.Select(a => new { a.NameKey, a.DefaultName, a.Email, a.VisibilityId }) }));
        if (signature == _menuSignature) return false;
        _menuSignature = signature;
        return true;
    }
}
