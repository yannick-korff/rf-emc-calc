using RfCalc.Web.Cards;
using RfCalc.Web.Layout;

namespace RfCalc.Web;

/// <summary>
/// What makes this calculator RF EMC Calc: its names and texts for the shared layout and navigation,
/// and all its cards in the order of the page, grouped by topic.
/// </summary>
/// <remarks>
/// A new card is only added to <see cref="Catalog"/>. The page, the search, the path in the header,
/// the keyboard shortcuts and the phone menu all take it from there.
/// </remarks>
public static class CalculatorApp
{
    public static CardCatalog Catalog { get; } = new(
        groups:
        [
            "levels", "lines", "filters", "matching", "fields", "emission", "immunity",
        ],
        cards:
        [
            new("level-converter", "Level converter", "levels", typeof(LevelConverterCard), isWide: true),
            new("field-units", "Field strength units", "levels", typeof(FieldUnitsCard)),
            new("db-ratio", "dB ↔ ratio", "levels", typeof(DecibelRatioCard)),
            new("db-sum", "dB level sum", "levels", typeof(LevelSumCard)),

            new("wavelength", "Wavelength and frequency", "lines", typeof(WavelengthCard)),
            new("coax", "Coax impedance", "lines", typeof(CoaxImpedanceCard)),
            new("reactance", "Reactance and resonance", "lines", typeof(ReactanceCard)),
            new("decoupling", "Decoupling capacitors", "lines", typeof(DecouplingCard)),
            new("rise-time", "Rise time ↔ bandwidth", "lines", typeof(RiseTimeCard)),

            new("rc-filter", "RC filter", "filters", typeof(RcFilterCard)),
            new("lc-filter", "LC filter design", "filters", typeof(LcFilterCard), isWide: true),
            new("emi-filter", "EMI line filter", "filters", typeof(EmiFilterCard), isWide: true),

            new("vswr", "VSWR ↔ return loss", "matching", typeof(MismatchCard)),
            new("l-matching", "L matching network", "matching", typeof(LMatchingCard), isWide: true),
            new("attenuator", "Attenuator pad", "matching", typeof(AttenuatorPadCard)),

            new("field-strength", "Field strength and transmit power", "fields", typeof(FieldStrengthCard)),
            new("near-far-field", "Near field and far field", "fields", typeof(FarFieldCard)),
            new("path-loss", "Free-space path loss", "fields", typeof(PathLossCard)),
            new("antenna-factor", "Antenna factor ↔ gain", "fields", typeof(AntennaFactorCard)),

            new("receiver", "Receiver reading → field strength", "emission", typeof(ReceiverCard)),
            new("noise-floor", "Receiver noise floor", "emission", typeof(NoiseFloorCard)),
            new("trapezoid", "Trapezoid spectrum", "emission", typeof(TrapezoidCard), isWide: true),

            new("radiated-immunity", "Radiated immunity power", "immunity", typeof(RadiatedImmunityCard)),
            new("conducted-immunity", "Conducted immunity power", "immunity", typeof(ConductedImmunityCard)),
        ]);

    public static CalcKitOptions Options { get; } = new()
    {
        Name = "RF EMC Calc",
        Id = "rf-emc-calc",
        HomeTitle = "RF EMC Calc – RF and EMC calculators in the browser",
        Subtitle = "RF and EMC calculator that runs entirely in the browser.",
        SourceUrl = "https://github.com/yannick-korff/rf-emc-calc",
        SearchExample = "vswr or filter",
        Catalog = Catalog,
        PageExtras = typeof(PageDatalists),
    };
}
