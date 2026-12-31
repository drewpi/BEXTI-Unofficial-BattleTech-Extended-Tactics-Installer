namespace BextInstaller;

/// <summary>A mod of the community spreadsheet that the window names with a link. The installer does not install it.</summary>
public class ListedMod
{
    public string Group;
    public string Name;
    public string Author;
    public string Link;
    public string Description;

    /// <summary>"yes", "no" or "unknown", as for <see cref="Mod.Ucu"/>.</summary>
    public string Ucu = "unknown";

    public string Note = "";
    public bool AiGenerated;
}
