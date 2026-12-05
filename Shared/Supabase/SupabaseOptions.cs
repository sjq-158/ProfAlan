namespace ProfAlan.Shared.Supabase;

public sealed record SupabaseOptions(string Url, string AnonKey)
{
    public bool IsConfigured => Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && AnonKey.Length > 20;
}
