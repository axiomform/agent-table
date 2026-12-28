namespace AgentTable.IO;

public static class WorkspacePaths
{
    private const string State = ".agent-table";

    public static string Settings(string root) => Path.Combine(root, "agent-table.yaml");
    public static string Backups(string root) => Path.Combine(root, State, "backups");
    internal static string Transactions(string root) => Path.Combine(root, State, "transactions");

    public static bool IsIgnoredDirectory(string name) =>
        name.Equals(State, StringComparison.OrdinalIgnoreCase) ||
        name.Equals(".git", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Generated", StringComparison.OrdinalIgnoreCase);
}
