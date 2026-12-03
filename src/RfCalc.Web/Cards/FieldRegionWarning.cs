namespace RfCalc.Web.Cards;

/// <summary>
/// The warning that the cards with far-field formulas show when the distance is too small.
/// Field strength, path loss and radiated immunity use the same text, so it is written only once.
/// </summary>
public static class FieldRegionWarning
{
    /// <summary>
    /// The warning for the distance, or null in the far field. Without the antenna size,
    /// the antenna is taken as small compared to λ.
    /// </summary>
    public static string? For(double distanceMeter, double frequencyHz, double? antennaSizeMeter)
    {
        double wavelength = Wavelength.InFreeSpaceMeter(frequencyHz);

        switch (FarField.GetFieldRegion(distanceMeter, frequencyHz, antennaSizeMeter))
        {
            case FieldRegion.ReactiveNearField:
                double reactiveLimit = antennaSizeMeter is double size
                    ? FarField.ReactiveNearFieldLimitMeter(size, wavelength)
                    : FarField.ReactiveNearFieldLimitMeter(wavelength);
                return $"The distance is in the reactive near field, below {Meter(reactiveLimit)}. "
                    + "E and H are not linked by Z₀ here, so the far-field formula does not apply.";

            case FieldRegion.Transition:
                return $"The distance is below λ ({Meter(wavelength)}). The far-field formula only gives an estimate here.";

            case FieldRegion.RadiatingNearField:
                double farFieldStart = FarField.FarFieldStartDistanceMeter(antennaSizeMeter!.Value, wavelength);
                return $"The distance is below 2·D²/λ ({Meter(farFieldStart)}). "
                    + "The antenna is not a point source yet, so its gain does not apply here.";

            default:
                return null;
        }
    }

    private static string Meter(double meter)
    {
        return $"{NumberFormatting.Format(meter, Scale.Linear)} m";
    }
}
