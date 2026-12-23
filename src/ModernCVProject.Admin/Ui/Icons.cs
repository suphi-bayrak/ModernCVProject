namespace ModernCVProject.Admin.Ui;

/// <summary>Site ve panelin ortak ikonları ve logosu.</summary>
public static class Icons
{
    private static readonly Dictionary<string, string> Paths = new()
    {
        ["home"] = "M4 11l8-7 8 7v9h-5v-6H9v6H4z",
        ["box"] = "M4 8l8-4 8 4v8l-8 4-8-4zM4 8l8 4 8-4M12 12v8",
        ["work"] = "M4 8h16v11H4zM9 8V5h6v3M4 13h16",
        ["bolt"] = "M13 3L5 14h6l-1 7 8-11h-6z",
        ["cap"] = "M3 9l9-4 9 4-9 4zM7 11v5c3 2 7 2 10 0v-5M21 9v6",
        ["mail"] = "M4 6h16v12H4zM4 7l8 6 8-6",
        ["chat"] = "M5 5h14v11h-8l-5 4v-4H5zM12 7.500c.3 2 1 2.700 3 3-2 .3-2.700 1-3 3-.3-2-1-2.700-3-3 2-.3 2.700-1 3-3z",
        ["users"] = "M9 11a3.5 3.5 0 100-7 3.5 3.5 0 000 7zM3 20c0-4 3-6 6-6s6 2 6 6M16 4.5a3.5 3.5 0 010 6.500M18 14.500c2 .8 3 2.700 3 5.500",
        ["gear"] = "M4 7h9M17 7h3M4 17h3M11 17h9M15 9.500a2.500 2.500 0 100-5 2.500 2.500 0 000 5zM9 19.500a2.500 2.500 0 100-5 2.500 2.500 0 000 5z",
        ["bell"] = "M6 17V11a6 6 0 0112 0v6l1.500 1.500h-15zM10 21h4",
        ["menu"] = "M4 7h16M4 12h16M4 17h16",
        ["x"] = "M6 6l12 12M18 6L6 18",
        ["plus"] = "M12 5v14M5 12h14",
        ["edit"] = "M5 19l1-4L16 5l3 3L9 18zM14 7l3 3",
        ["trash"] = "M5 7h14M10 7V4h4v3M7 7l1 13h8l1-13M10 11v5M14 11v5",
        ["eye"] = "M2 12c3-5 6.500-7 10-7s7 2 10 7c-3 5-6.500 7-10 7s-7-2-10-7zM12 15a3 3 0 100-6 3 3 0 000 6z",
        ["search"] = "M11 18a7 7 0 100-14 7 7 0 000 14zM16 16l5 5",
        ["play"] = "M8 5l11 7-11 7z",
        ["pause"] = "M9 5v14M15 5v14",
        ["up"] = "M12 19V5M6 11l6-6 6 6",
        ["out"] = "M14 4h6v16h-6M4 12h11M11 8l4 4-4 4",
        ["ok"] = "M5 13l5 5L20 7",
        ["warn"] = "M12 4l9 16H3zM12 10v4M12 17v.5",
        ["reply"] = "M9 7L4 12l5 5M4 12h9c4 0 7 2 7 6",
        ["site"] = "M12 21a9 9 0 100-18 9 9 0 000 18zM3 12h18M12 3c3 3 3 15 0 18M12 3c-3 3-3 15 0 18",
        ["go"] = "M5 12h14M13 6l6 6-6 6",
        ["copy"] = "M9 9h11v11H9zM5 15H4V4h11v1",
        ["lock"] = "M6 11h12v9H6zM8.500 11V8a3.500 3.500 0 017 0v3M12 14.500v2",
        ["more"] = "M6 9l6 6 6-6",
        ["down"] = "M12 4v11M7 11l5 5 5-5M5 20h14",
    };

    public const string LogoMark = """<svg class="mark" viewBox="0 0 40 40" aria-hidden="true"><rect width="40" height="40" rx="10" fill="#d5e4b4"/><path fill="#264b3a" d="M4 33L17.500 17L23 24L26 21L36 33Z"/><path stroke="#264b3a" stroke-width="2.400" stroke-linecap="round" d="M17.500 18V6.500"/><path fill="#346f54" d="M18.500 6.500C22 4.500 25 8.500 30 6.500V14C25 16 22 12 18.500 14Z"/></svg>""";

    public static string Svg(string name) =>
        $"""<svg class="ic" viewBox="0 0 24 24" aria-hidden="true"><path d="{Paths[name]}"/></svg>""";
}
