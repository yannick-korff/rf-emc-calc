# RF Calc

RF Calc is a calculator for common RF and EMC conversions. It is written in C# with Blazor WebAssembly and runs entirely in the browser, so no installation and no server are needed.

**Live version:** https://yynnck.github.io/rf-emc-calc/

In the following, the available calculators, the formulas used and the structure of the project are described. The last sections explain how the project is built and where the limits of the calculations are.

## Calculators

The following table gives an overview of the six calculators.

| Calculator | Description |
|---|---|
| Level converter | Converts voltage, power and current levels between linear and logarithmic units (V, dBµV, W, dBm, A, dBµA and others) across a given impedance. Peak values and amplitude modulation are included. |
| Wavelength and frequency | Converts between frequency and wavelength in free space or in a cable. λ, λ/2 and λ/4 are shown. |
| Field strength and transmit power | Calculates the field strength from the transmit power, the cable loss, the antenna gain and the distance. The reverse direction gives the power that is needed for a target field strength. |
| Receiver reading → field strength | Corrects the reading of an EMI receiver by the antenna factor, the cable loss, an attenuator and a preamplifier, as it is done for radiated emission measurements. |
| Antenna factor ↔ gain | Converts between the antenna factor and the antenna gain at a given frequency and impedance. |
| VSWR ↔ return loss | Calculates VSWR, return loss, reflection coefficient and mismatch loss from one of these values. |

All results can be copied with a click. A decimal comma is accepted as well as a decimal point.

## Formulas

All voltages, currents and field strengths are RMS values. Field quantities refer to the far field in free space with the free-space impedance Z₀ = 120π Ω ≈ 377 Ω.

### Levels

Voltage, current and power are linked via the impedance R. Thus:

- `P = U² / R` and `I = U / R`
- `dBµV = dBm + 10·lg(R / Ω) + 90`, at 50 Ω: `dBµV = dBm + 106.99`
- `dBµA = dBµV − 20·lg(R / Ω)`, at 50 Ω: `dBµA = dBµV − 33.98`

Amplitude quantities like voltage, current and field strength are converted into dB with 20·lg, power quantities with 10·lg.

### Peak values and amplitude modulation

The peak values assume a sinusoidal carrier, so the peak value is √2 times the RMS value. With amplitude modulation of the depth m, the levels of the unmodulated carrier change as follows:

- Peak amplitude: factor `1 + m`
- Peak envelope power (PEP): factor `(1 + m)²`
- Average power: factor `1 + m² / 2`

For 80 % AM according to IEC 61000-4-3, this gives the factors 1.8, 3.24 and 1.32.

### Wavelength

In a cable, the wave is slower than in free space by the velocity factor VF, which depends on the permittivity εr of the dielectric. It follows that:

- `λ = VF · c₀ / f`
- `VF = 1 / √εr`

### Field strength

The power of an isotropic antenna spreads evenly over a sphere with the area 4π·d². The antenna gain G concentrates this power in the main direction. Thus:

- `S = P · G / (4π · d²)`
- `E = √(30 · P · G) / d`
- `H = E / Z₀`, so `dBµA/m = dBµV/m − 51.53`

The power P is the power at the antenna input, so the cable loss is subtracted from the transmit power first.

### Radiated emission

The field strength at the antenna follows from the receiver reading and everything between the antenna and the receiver:

`E [dBµV/m] = U [dBµV] + AF [dB/m] + cable loss [dB] + attenuator [dB] − preamplifier gain [dB]`

### Antenna factor

The antenna factor follows from the effective aperture of the antenna:

- `AF = (1 / λ) · √(4π · Z₀ / (Z · G))`
- at 50 Ω: `AF [dB/m] = 20·lg(f / MHz) − G [dBi] − 29.77`

### Mismatch

VSWR, return loss and the magnitude of the reflection coefficient |Γ| describe the same mismatch. Thus:

- `|Γ| = (VSWR − 1) / (VSWR + 1)`
- `Return loss = −20·lg|Γ|`
- `Mismatch loss = −10·lg(1 − |Γ|²)`

## Project structure

The formulas are separated from the user interface and placed in a class library without any dependencies. This serves testability, maintainability and reusability, because the formulas can be tested without a browser and used in other projects later.

```
src/
  RfCalc.Core/         formulas only, no dependencies
  RfCalc.Web/          Blazor WebAssembly user interface
tests/
  RfCalc.Core.Tests/   xUnit tests against known reference values
.github/workflows/     runs the tests, then publishes the app to GitHub Pages
```

The user interface only reads the inputs, calls the formulas in RfCalc.Core and formats the results.

## Development

The .NET 10 SDK is needed. The app is started locally with:

```bash
dotnet run --project src/RfCalc.Web
```

The unit tests are run with:

```bash
dotnet test RfCalc.slnx
```

The tests check the formulas against textbook values, for example 0 dBm at 50 Ω = 106.99 dBµV or VSWR 2 = 9.54 dB return loss.

## Deployment

Every push to the branch main runs the unit tests. If all tests pass, the app is built and published to GitHub Pages. Pull requests are tested, but not published.

The workflow is defined in `.github/workflows/pages.yml`. For the first deployment, GitHub Pages has to be enabled once in the repository under **Settings → Pages → Source: GitHub Actions**.

## Limitations

The calculations are textbook formulas for quick estimates. They do not replace calibrated measurements.

- **Free space:** Reflections, for example from the ground or the walls of a chamber, are not taken into account.
- **Near field:** The warning below λ/2π and λ is a rule of thumb for small antennas. For electrically large antennas, the far field only starts at about 2D²/λ, which is not checked.
- **Cable presets:** The velocity factors are typical values. The exact value is given in the data sheet of the cable and can differ between manufacturers, especially for foam dielectrics.
- **Antenna factors:** For accredited measurements, the calibrated antenna factor and cable loss tables of the actual equipment are used instead of calculated values.
- **Free-space impedance:** In line with EMC practice, Z₀ = 120π Ω is used. The difference to the measured value of 376.73 Ω is below 0.01 dB.

## License

The project is published under the MIT License (see [LICENSE](LICENSE)).
