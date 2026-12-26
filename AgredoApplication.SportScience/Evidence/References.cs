namespace AgredoApplication.SportScience.Evidence;

/// <summary>Every publication this package uses.</summary>
public static class References
{
    public static readonly Citation Mifflin1990 = new(
        "mifflin1990", "Mifflin et al.", 1990,
        "A new predictive equation for resting energy expenditure in healthy individuals",
        "https://doi.org/10.1093/ajcn/51.2.241");

    public static readonly Citation Tanaka2001 = new(
        "tanaka2001", "Tanaka, Monahan & Seals", 2001,
        "Age-predicted maximal heart rate revisited",
        "https://doi.org/10.1016/s0735-1097(00)01054-8");

    public static readonly Citation Jackson1990 = new(
        "jackson1990", "Jackson et al.", 1990,
        "Prediction of functional aerobic capacity without exercise testing",
        "https://doi.org/10.1249/00005768-199012000-00021");

    public static readonly Citation Uth2004 = new(
        "uth2004", "Uth et al.", 2004,
        "Estimation of VO2max from the ratio between HRmax and HRrest",
        "https://doi.org/10.1007/s00421-003-0988-y");

    public static readonly Citation Compendium2024 = new(
        "compendium2024", "Herrmann et al.", 2024,
        "2024 Adult Compendium of Physical Activities: A third update of the energy costs of human activities",
        "https://doi.org/10.1016/j.jshs.2023.10.010");

    public static readonly Citation Foster2001 = new(
        "foster2001", "Foster et al.", 2001,
        "A new approach to monitoring exercise training",
        "https://pubmed.ncbi.nlm.nih.gov/11708692/");

    public static readonly Citation Schoenfeld2017 = new(
        "schoenfeld2017", "Schoenfeld, Ogborn & Krieger", 2017,
        "Dose-response relationship between weekly resistance training volume and increases in muscle mass",
        "https://doi.org/10.1080/02640414.2016.1210197");

    public static readonly Citation Who2020 = new(
        "who2020", "Bull et al.", 2020,
        "World Health Organization 2020 guidelines on physical activity and sedentary behaviour",
        "https://doi.org/10.1136/bjsports-2020-102955");

    public static IReadOnlyList<Citation> All { get; } =
        [Mifflin1990, Tanaka2001, Jackson1990, Uth2004, Compendium2024, Foster2001, Schoenfeld2017, Who2020];
}
