namespace RfCalc.Core;

/// <summary>
/// Typical velocity factors of common cables and dielectrics.
/// </summary>
/// <remarks>
/// The values are typical values. The exact velocity factor of a cable is given in its data sheet
/// and can differ between manufacturers, especially for foam dielectrics.
/// </remarks>
public sealed class CablePreset
{
    public static readonly CablePreset Rg58 = new("RG-58 (solid PE)", 0.66);
    public static readonly CablePreset Rg213 = new("RG-213 (solid PE)", 0.66);
    public static readonly CablePreset FoamPe = new("Foam PE", 0.85);
    // 0.69 belongs to εr = 2.1, as in the coax calculator. RG-316 and RG-142 data sheets give 0.69 to 0.695.
    public static readonly CablePreset Ptfe = new("PTFE", 0.69);

    /// <summary>
    /// All presets in the order in which they are shown in the user interface.
    /// </summary>
    public static IReadOnlyList<CablePreset> All { get; } = [Rg58, Rg213, FoamPe, Ptfe];

    private CablePreset(string name, double velocityFactor)
    {
        Name = name;
        VelocityFactor = velocityFactor;
    }

    public string Name { get; }

    public double VelocityFactor { get; }

    public static CablePreset FromName(string name)
    {
        foreach (CablePreset preset in All)
        {
            if (preset.Name == name)
            {
                return preset;
            }
        }

        throw new ArgumentException($"Unknown cable preset \"{name}\".", nameof(name));
    }

    public override string ToString()
    {
        return Name;
    }
}
