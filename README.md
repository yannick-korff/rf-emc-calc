# RF EMC Calc

RF EMC Calc is a calculator for common RF and EMC conversions. It is written in C# with Blazor WebAssembly and runs entirely in the browser, so no installation and no server are needed.

**Live version:** https://yannick-korff.github.io/rf-emc-calc/

In the following, the available calculators, the formulas used and the structure of the project are described. The last sections explain how the project is built and where the limits of the calculations are.

## Calculators

The following table gives an overview of the twenty-four calculators.

| Calculator | Description |
|---|---|
| Level converter | Converts voltage, power and current levels between linear and logarithmic units (V, dBµV, W, dBm, A, dBµA and others) across a given impedance. Peak values and amplitude modulation are included, starting from the carrier, the average power or the PEP. A time waveform shows the peak, the RMS value and, with AM, the carrier peak. |
| Field strength units | Converts the electric field, the magnetic field and the power density in the far field (V/m, dBµV/m, A/m, dBµA/m, µT, dBpT, W/m², mW/cm²). |
| dB ↔ ratio | Converts between dB and the linear ratio for power and for voltage, also in percent. |
| dB level sum | Adds two levels in dB, uncorrelated and coherent in phase or in antiphase, or takes the noise floor out of a reading. |
| Wavelength and frequency | Converts between frequency and wavelength in free space or in a cable. λ, λ/2 and λ/4 are shown. For a given length, the propagation delay is shown as well. |
| Coax impedance | Calculates the characteristic impedance of a coaxial line from its diameters and the dielectric, or the outer diameter for a target impedance, with C', L', the delay per meter and the TE₁₁ cutoff. |
| Reactance and resonance | Calculates the reactance of an inductor and a capacitor, of both in series and their resonance frequency, or the L or C for a wanted resonance. A chart shows the impedance over the frequency. |
| Decoupling capacitors | Shows the impedance of up to three capacitor types with ESL, ESR and count in parallel, their self-resonances, the anti-resonances between them and the ranges below a target impedance. |
| Rise time ↔ bandwidth | Converts between the rise time (10–90 % or 20–80 %) and the 3 dB bandwidth, for one pole or a flat response, for example to check whether an oscilloscope is fast enough. |
| RC filter | Calculates the capacitor of an RC low-pass or high-pass for a corner frequency, with the nearest standard value from E6 to E96, or the corner of given R and C, with an optional load and the frequency response. |
| LC filter design | Designs a Butterworth or Chebyshev low-pass, high-pass, band-pass or band-stop as an LC ladder that starts with a shunt or a series element, shows the order needed for an attenuation and the frequency response calculated from the element values. |
| EMI line filter | Estimates the common-mode and differential-mode corners and attenuation of a mains filter with choke, X and Y capacitors, the leakage current, also with an open neutral, and the discharge resistor for one or two X capacitors. |
| VSWR ↔ return loss | Calculates VSWR, return loss, reflection coefficient and mismatch loss from one of these values or from the complex load impedance, and the mismatch uncertainty with a second port. A Smith chart shows the VSWR circle and the load. |
| L matching network | Calculates the series and shunt elements that match a load R + jX to the source, usually 50 Ω, with all two or four solutions and their Q. A Smith chart shows the path of each solution from the load into the center. |
| Attenuator pad | Calculates the resistors of a π or T attenuator for a given attenuation between equal or different impedances, how much the nearest E24 or E96 values deviate and the power in each resistor. |
| Field strength and transmit power | Calculates the field strength from the transmit power, the cable loss, the antenna gain and the distance. The reverse direction gives the power that is needed for a target field strength. Free space or over a ground plane, with a check of the field region. |
| Near field and far field | Shows the limit of the reactive near field (λ/2π, or 0.62·√(D³/λ) for large antennas), λ and 2D²/λ and where the far field of an antenna with the size D starts. A distance axis shows the three field regions. |
| Free-space path loss | Calculates the loss between two antennas and the received power with the Friis equation, with other losses and a check of the far field. |
| Antenna factor ↔ gain | Converts between the antenna factor and the antenna gain at a given frequency and impedance. |
| Receiver reading → field strength | Corrects the reading of an EMI receiver by the antenna factor, the cable loss, an attenuator and a preamplifier, as it is done for radiated emission measurements. A waterfall chart shows how much each term adds. |
| Receiver noise floor | Calculates the noise floor of a receiver from the RBW and the noise figure, optionally with a preamplifier and a loss in front of the chain, such as the antenna cable. |
| Trapezoid spectrum | Shows the spectrum of a clock or PWM signal with its envelope and harmonics, calculated from amplitude, frequency, duty cycle, rise time and fall time. |
| Radiated immunity power | Estimates the amplifier power for a radiated immunity test according to IEC 61000-4-3, including the peak envelope power of the 80 % AM, the antenna mismatch and a margin. |
| Conducted immunity power | Estimates the amplifier power for a conducted immunity test according to IEC 61000-4-6, including the 6 dB attenuator, the 80 % AM and a margin. |

All results can be copied with a click. A decimal comma is accepted as well as a decimal point.

### Navigation

The bar at the top shows the path of the selected card, for example `~/rf-emc-calc/filters/lc-filter`. Every card has its own link, like `…/rf-emc-calc/#lc-filter`, which opens the page directly at that card. The buttons at the top right of each card do the following:

- `link`: Copies the link to the card.
- `share`: Copies a link that also holds all inputs of the card, for example `…/#lc-filter?type=BandPass&response=Chebyshev&order=3&frequency=433…`. Whoever opens it sees the same calculation. Every input has a name in the link, so old links still work when a card gets a new input. A missing or invalid value keeps the value that the card has at that moment, which is its default on a freshly opened page.
- `☆`: Pins the card to the top of the page. The pinned cards are only saved in the own browser.

A click into a card or on one of its buttons selects it. The selected card keeps a green border, also after a link, a jump or the search, and `j`, `l` and the arrow keys go on from it.

The address in the browser always names the selected card, for example `…/#l-matching`, no matter how it was selected. A shared link with inputs fills in its card and then also shows only the card. Scrolling does not change the address.

| Key | Action |
|---|---|
| `/` or Ctrl+K | Search the calculators |
| `1` … `7` | Jump to a group: levels, lines, filters, matching, fields, emission, immunity |
| `j` / `l` | Previous / next card, like on YouTube |
| ← ↑ / → ↓ | Previous / next card. In input fields and in the search, the arrow keys keep their usual function. |
| `?` | List of the shortcuts |
| Esc | Close the search or the list |

On touch devices like phones and tablets, the buttons at the bottom right open the search and the groups. This depends on the input, not on the width of the window.

## Formulas

All voltages, currents and field strengths are RMS values. Field quantities refer to the far field in free space with the free-space impedance $`Z_0 = 120\pi\,\Omega \approx 377\,\Omega`$.

### Levels

Voltage, current and power are linked by the resistance $`R`$:

```math
P = \frac{U^2}{R}, \qquad I = \frac{U}{R}
```

For the logarithmic units, it follows that:

```math
U\,[\text{dBµV}] = P\,[\text{dBm}] + 10 \lg \frac{R}{\Omega} + 90
```

```math
I\,[\text{dBµA}] = U\,[\text{dBµV}] - 20 \lg \frac{R}{\Omega}
```

At 50 Ω, the offsets are 106.99 dB from dBm to dBµV and 33.98 dB from dBµV to dBµA. Voltage, current and field strength are converted to dB with $`20 \lg`$. Power is converted with $`10 \lg`$. The disturbance power of CISPR 14-1 is given in dBpW, which is dBm + 90 dB.

### Adding levels

Levels in dB cannot be added directly. For uncorrelated signals like noise, the powers add. For coherent signals at the same frequency, the amplitudes add with their phase. In phase gives the highest sum, antiphase the lowest:

```math
L_\mathrm{uncorrelated} = 10 \lg \left(10^{L_1/10} + 10^{L_2/10}\right), \qquad
L_\mathrm{in\,phase} = 20 \lg \left(10^{L_1/20} + 10^{L_2/20}\right), \qquad
L_\mathrm{antiphase} = 20 \lg \left|10^{L_1/20} - 10^{L_2/20}\right|
```

Two equal levels therefore give 3 dB more, 6 dB more or cancel completely. In the same way, the noise floor $`L_\mathrm{N}`$ can be taken out of a reading $`L_\mathrm{M}`$: the signal alone is $`10 \lg (10^{L_\mathrm{M}/10} - 10^{L_\mathrm{N}/10})`$. Both must be RMS readings in the same bandwidth. A reading 10 dB above the noise is 0.46 dB too high. A reading 3 dB above the noise is half noise, and the signal alone is 3.02 dB lower.

### Peak values and amplitude modulation

The peak values assume a sine carrier, so the peak is $`\sqrt{2}`$ times the RMS value. AM uses a sine modulating signal with the depth $`m`$. $`U`$ and $`P`$ are the RMS voltage and the power of the unmodulated carrier:

```math
\hat{U} = \sqrt{2}\,U\,(1 + m), \qquad
P_\mathrm{PEP} = P\,(1 + m)^2, \qquad
\bar{P} = P \left(1 + \frac{m^2}{2}\right), \qquad
U_\mathrm{rms} = U \sqrt{1 + \frac{m^2}{2}}
```

For 80 % AM, as used in IEC 61000-4-3 and IEC 61000-4-6, the factors are 1.8, 3.24 and 1.32. In dB, this is 5.11 dB for the peak and the PEP, and 1.21 dB for the average power. The level converter can also start from the average power, which a power meter shows, or from the PEP, which an amplifier must deliver. To get the carrier, it divides a power by 1.32 or 3.24 and a voltage or current by 1.149 or 1.8. The average power is not the reading of the average detector of a receiver, which shows the carrier itself for sine AM.

### Field strength units

In the far field of free space, the electric field, the magnetic field and the power density are linked by the free-space impedance. The flux density follows from the magnetic field with $`\mu_0 = 4\pi \cdot 10^{-7}`$ H/m:

```math
E = Z_0 H, \qquad S = \frac{E^2}{Z_0}, \qquad B = \mu_0 H
```

So $`H`$ in dBµA/m is $`E`$ in dBµV/m minus 51.53 dB, and $`B`$ in dBpT is $`H`$ in dBµA/m plus 1.98 dB. 1 mW/cm² is 10 W/m². In the near field, only units of the same quantity can be converted.

### Wavelength

In a cable, the wave is slower than in free space by the velocity factor $`\mathrm{VF}`$, which depends on the permittivity $`\varepsilon_r`$ of the dielectric. It follows that:

```math
\lambda = \frac{\mathrm{VF} \cdot c_0}{f}, \qquad \mathrm{VF} = \frac{1}{\sqrt{\varepsilon_r}}
```

The wave needs the time $`t = l / (\mathrm{VF} \cdot c_0)`$ for the length $`l`$, so 1 m of cable with a solid PE dielectric takes about 5 ns instead of 3.34 ns in free space.

### Coax impedance

The characteristic impedance of a coaxial line only depends on the ratio of the inner diameter $`D`$ of the outer conductor to the diameter $`d`$ of the inner conductor and on the dielectric:

```math
Z_0 = \frac{60\,\Omega}{\sqrt{\varepsilon_r}} \ln \frac{D}{d}, \qquad
C' = \frac{\sqrt{\varepsilon_r}}{c_0 \, Z_0}, \qquad
L' = \frac{Z_0 \sqrt{\varepsilon_r}}{c_0}
```

For 50 Ω, the ratio $`D/d`$ is about 2.3 with air and 3.5 with solid PE. A 50 Ω cable with solid PE has about 100 pF/m and 250 nH/m. L' is the high-frequency value, without the inductance inside the inner conductor.

The formulas hold for the TEM mode. Above the cutoff of the first higher mode TE₁₁, higher modes can propagate as well. The cutoff is reached at about the frequency where the mean circumference is one wavelength in the dielectric (Pozar, Microwave Engineering). The exact value is a few percent higher, so the estimate errs on the safe side:

```math
f_\mathrm{TE11} \approx \frac{c_0}{\sqrt{\varepsilon_r}\,\pi\,(D + d)/2}
```

For 1 mm and 3.5 mm with solid PE, this is about 28 GHz.

### Reactance and resonance

The reactance of an inductor rises with the frequency, and the reactance of a capacitor falls with it. At the resonance frequency $`f_0`$, both are equal:

```math
X_L = 2\pi f L, \qquad X_C = \frac{1}{2\pi f C}, \qquad f_0 = \frac{1}{2\pi\sqrt{LC}}
```

The reverse direction gives the part for a wanted resonance, $`C = 1/((2\pi f_0)^2 L)`$ and the same for $`L`$. A real capacitor has a small series inductance (ESL). Above $`f_0`$, it acts as an inductor, and its impedance rises with the frequency. 100 nF with 1 nH ESL resonate at 15.9 MHz, and at 100 MHz the impedance is about 0.61 Ω.

### Decoupling capacitors

A real capacitor has a series inductance ESL and a series resistance ESR, so $`Z = \mathrm{ESR} + j(\omega\,\mathrm{ESL} - 1/(\omega C))`$. Above its self-resonance $`f_0 = 1/(2\pi\sqrt{\mathrm{ESL} \cdot C})`$, it acts as an inductor. Between the self-resonances of two capacitors in parallel, the larger one is already inductive and the smaller one still capacitive. Together, they form a parallel resonant circuit, so the impedance has a peak there, the anti-resonance. In this model, only the ESR damps it, so the ESR must be greater than zero.

Several equal capacitors in parallel act like one with $`n \cdot C`$, $`\mathrm{ESL}/n`$ and $`\mathrm{ESR}/n`$. The ESL should include the pads and vias, which often add more than the part itself, and $`C`$ should be the value at the DC bias. An optional target impedance shows the frequency ranges in which $`|Z|`$ stays below it, including narrow anti-resonances between two sample points. A range that ends at the edge of the chart is marked, because it may go on beyond it. This is the target impedance method for power supplies: the target is the allowed ripple divided by the current step. The model has no plane capacitance and no spreading inductance, and all capacitors sit at one point.

### RC filter

An RC low-pass or high-pass of the first order has the corner $`f_c = 1/(2\pi R C)`$ and an attenuation of $`10 \lg(1 + \Omega^2)`$, with $`\Omega = f / f_c`$ for a low-pass and $`\Omega = f_c / f`$ for a high-pass. A frequency alone does not fix R and C, because only their product counts. So R is chosen, and $`C = 1/(2\pi f_c R)`$ follows. The nearest standard value shifts the corner by up to 22 % with E6, 12 % with E12, 7.4 % with E24 and 1.5 % with E96, and the calculator shows the shifted corner.

For the low-pass, R includes the source resistance. The high-pass assumes a source with 0 Ω. Its output is taken across R alone, so a source resistance $`R_s`$ would move the corner to $`1/(2\pi (R + R_s) C)`$ and add a passband loss of $`20 \lg((R + R_s)/R)`$. An optional load $`R_L`$ is in parallel to the output. Then $`R \parallel R_L`$ sets the corner, and the low-pass loses $`20 \lg((R + R_L)/R_L)`$ in the passband. For example, 1 kΩ with a 10 kΩ load moves the corner up by 10 % and loses 0.83 dB.

### LC filter design

The ladder is designed from the normalized low-pass prototype values $`g_1 \dots g_n`$. For Butterworth, $`g_k = 2 \sin\frac{(2k-1)\pi}{2n}`$. For Chebyshev, they follow from the ripple, as given in Pozar, Microwave Engineering, chapter 8.3. With $`\omega_c = 2\pi f_c`$, the elements of a low-pass are:

```math
C_k = \frac{g_k}{Z_0\,\omega_c} \;\text{(shunt)}, \qquad L_k = \frac{g_k\,Z_0}{\omega_c} \;\text{(series)}
```

For a high-pass, each shunt capacitor becomes a shunt inductor $`Z_0 / (g_k\,\omega_c)`$ and each series inductor a series capacitor $`1 / (g_k\,Z_0\,\omega_c)`$. For a band-pass and a band-stop with the center $`f_0 = \sqrt{f_1 f_2}`$ and the bandwidth $`B = f_2 - f_1`$ between the corners, every element becomes an LC resonator tuned to $`f_0`$, as in Pozar, chapter 8.4.

The first element at the source can be a shunt or a series element. Both give the same response. For an odd order, a low-pass that starts with a series element has one more inductor and one less capacitor. For an even order, both have the same number. A Chebyshev filter of even order has its full ripple loss where the ladder is a direct connection, for example at DC for a low-pass. Only a load that differs from $`Z_0`$ can give this loss. Its load is $`Z_0 / g_{n+1}`$ if the last element is in series and $`Z_0 \cdot g_{n+1}`$ if it is a shunt, for example 25.2 Ω or 99.2 Ω for 50 Ω, 0.5 dB ripple and $`n = 4`$. All parts are lossless.

All four types share the same attenuation formula, because each frequency is mapped onto the frequency axis $`\Omega`$ of the low-pass prototype, with the fractional bandwidth $`\Delta = B / f_0`$:

```math
\Omega_\mathrm{LP} = \frac{f}{f_c}, \quad
\Omega_\mathrm{HP} = \frac{f_c}{f}, \quad
\Omega_\mathrm{BP} = \frac{1}{\Delta}\left(\frac{f}{f_0} - \frac{f_0}{f}\right), \quad
\Omega_\mathrm{BS} = \frac{1}{\Omega_\mathrm{BP}}
```

```math
A_\mathrm{Butterworth} = 10 \lg \left(1 + \Omega^{2n}\right), \qquad
A_\mathrm{Chebyshev} = 10 \lg \left(1 + \varepsilon^2 \, T_n^2(\Omega)\right)
```

Here $`\varepsilon^2 = 10^{r/10} - 1`$ follows from the ripple $`r`$ in dB, and $`T_n`$ is the Chebyshev polynomial of the order $`n`$.

Solved for $`n`$ and rounded up, this gives the order needed for an attenuation at a frequency. The frequency response in the chart is calculated from the element values with ABCD matrices, and the unit tests check it against these formulas for all four types.

### EMI line filter

For common-mode noise, the choke has its full inductance $`L_\mathrm{CM}`$, and both Y capacitors are in parallel. For differential-mode noise, only the leakage inductance of the choke acts, together with the X capacitor at the mains side. $`L_\mathrm{leak}`$ is the leakage inductance of the whole differential-mode loop, so of both windings in series. A value measured on one winding with the other one shorted already is this loop value. Only a value given for each winding alone counts twice:

```math
f_\mathrm{CM} = \frac{1}{2\pi\sqrt{L_\mathrm{CM} \cdot 2 C_Y}}, \qquad
f_\mathrm{DM} = \frac{1}{2\pi\sqrt{L_\mathrm{leak} \cdot C_X}}
```

Above each corner, the attenuation is estimated with 40 dB per decade. This holds far above the corner and when the choke faces the low impedance and the capacitor the high impedance. For differential-mode noise, the mains side with the LISN is the high impedance and the bulk capacitor of the device the low one. Near the corner, the real filter can amplify, and above a few MHz, the winding capacitance of the choke and the ESL of the capacitors reduce the attenuation.

The leakage current of one Y capacitor is $`I = U \cdot 2\pi f \cdot C_Y`$. With an open neutral, the load pulls N up to the potential of L, and both Y capacitors carry this current, so the leakage doubles. The X capacitors need a discharge resistor of at most $`R = t / (C_{X,\mathrm{total}} \ln(\hat{U} / U_\mathrm{safe}))`$, starting at the mains peak without a load. With one X capacitor on each side of the choke, $`C_{X,\mathrm{total}} = 2 C_X`$, because the choke connects both for the direct voltage. The limits come from the safety standard of the device.

### Rise time and bandwidth

For a system with one dominant pole, like an RC low-pass, the 10–90 % rise time $`t_r`$ and the 3 dB bandwidth are linked by:

```math
\mathrm{BW} = \frac{\ln 9}{2\pi\,t_r} \approx \frac{0.35}{t_r}
```

Oscilloscopes up to about 1 GHz have a nearly Gaussian response and come close to this. Faster scopes with a flat response use 0.4 to 0.45, and the calculator offers 0.45 for them. A rise time measured from 20 % to 80 % is converted with the edge of one pole, which needs $`RC \ln 4`$ instead of $`RC \ln 9`$, so $`t_{10\text{–}90} = 1.58 \cdot t_{20\text{–}80}`$.

The knee frequency $`0.5 / t_r`$ (Johnson and Graham) is a rule of thumb for signal integrity: most of the energy of the edge lies below it. For the emission, the spectrum above it can still matter.

### Field strength

The power of an isotropic antenna spreads evenly over a sphere with the area $`4\pi d^2`$. The antenna gain $`G`$ concentrates this power in the main direction. $`G`$ is the gain in the direction of the point of interest, not the directivity. Thus:

```math
S = \frac{P \cdot G}{4\pi d^2}, \qquad
E = \sqrt{S \cdot Z_0} = \frac{\sqrt{30 \cdot P \cdot G}}{d}, \qquad
H = \frac{E}{Z_0}
```

In dB, H in dBµA/m is E in dBµV/m minus 51.53 dB, because $`20 \lg (120\pi) = 51.53`$. The power $`P`$ is the power at the antenna input, so the cable loss is subtracted from the transmit power first.

Over a conducting ground plane, as on an open area test site, the wave reflected by the ground can add in phase to the direct wave. The calculator then doubles the field (+6 dB), which is the highest possible value. The real gain depends on the heights of both antennas and on the frequency. In the reverse direction, the doubled field gives the lowest power that can reach the target field, so free space is the safer estimate for sizing an amplifier. With the frequency and the optional antenna size $`D`$, the calculator checks the field region, as described in the section on near field and far field.

### Radiated immunity

In IEC 61000-4-3, the test level is the RMS field strength $`E`$ of the unmodulated carrier. The carrier power at the amplifier output follows from the field strength formula above and the cable loss $`a_\mathrm{cable}`$. During the test, the carrier is modulated with 80 % AM, so the amplifier has to deliver the peak envelope power without saturation. Thus:

```math
P_\mathrm{carrier} = \frac{(E \cdot d)^2}{30 \cdot G} \cdot 10^{a_\mathrm{cable}/10}, \qquad
P_\mathrm{PEP} = P_\mathrm{carrier}\,(1 + m)^2
```

For 10 V/m at 3 m with an antenna gain of 6 dBi, this gives a carrier power of 7.5 W and a peak envelope power of 24.4 W. The field at the envelope peak, 18 V/m, is an RMS value over one RF period like the test level. A mismatched antenna reflects part of the power, so the amplifier needs $`1 / (1 - |\Gamma|^2)`$ times the power, for example 0.51 dB more at VSWR 2. If $`G`$ comes from the antenna factor, it is a realized gain that already includes the mismatch, so the VSWR is then set to 1.

The formula assumes free space and the far field at the test distance, with $`G`$ as the gain at the test frequency and $`d`$ measured to the phase center of the antenna. At 80 MHz, 3 m is below one wavelength, which the calculator points out with the frequency. In a real test, the field is calibrated instead of calculated. The margin covers the field uniformity of 0 to +6 dB, reflections in the chamber and the compression of the amplifier.

### Conducted immunity

In IEC 61000-4-6, the test level $`U_0`$ is the open-circuit voltage of a source with 150 Ω. It is made of the 50 Ω of the amplifier and the attenuator and of 100 Ω inside the CDN. The CDN adds the 100 Ω in series, so the attenuator output is a 50 Ω source with the EMF $`U_0`$. Its available power into 50 Ω gives the power to rate the amplifier for:

```math
P_\mathrm{carrier} = \frac{(U_0 / 2)^2}{50\,\Omega} \cdot 10^{a_\mathrm{att}/10}, \qquad
P_\mathrm{PEP} = P_\mathrm{carrier}\,(1 + m)^2
```

For 10 V with a 6 dB attenuator, this gives 2 W carrier power into 50 Ω, 2.6 W average power and 6.4 W peak envelope power. The CDN with the EUT is not a matched load, so less power actually flows into it. The EUT with 150 Ω sees $`U_0 / 2`$, and the measuring receiver behind the 150 Ω to 50 Ω adapter sees $`U_0 / 6`$.

### Free-space path loss

The power of the transmitting antenna spreads over a sphere, and the receiving antenna collects the part that falls on its effective aperture. This gives the Friis equation:

```math
\mathrm{FSPL} = 20 \lg \frac{4\pi d}{\lambda}, \qquad
P_\mathrm{rx} = P_\mathrm{tx} + G_\mathrm{tx} + G_\mathrm{rx} - \mathrm{FSPL}
```

All values are in dB, dBm and dBi. In practical units, $`\mathrm{FSPL} = 20 \lg(d/\mathrm{m}) + 20 \lg(f/\mathrm{Hz}) - 147.55`$, so 1 km at 1 GHz gives 92.45 dB (ITU-R P.525). The equation assumes free space, both antennas in each other's main beam and in each other's far field. Polarization, mismatch and cable losses can be entered as other losses, which are subtracted from the received power. With the size of the larger antenna, the calculator checks 2·D²/λ.

### Near field and far field

$`D`$ is the largest dimension of the antenna, for a device under test including its cables. In the reactive near field, energy is stored in the field and swings back and forth, mostly in E for a short dipole and in H for a loop. For a small antenna, it ends at $`\lambda / 2\pi`$. For an antenna that is large compared to the wavelength, it reaches farther (Balanis, Antenna Theory). The calculator uses the larger of both limits, so the second one decides above $`D = 0.4\,\lambda`$:

```math
d_\mathrm{R} = \max\left(\frac{\lambda}{2\pi},\ 0.62 \sqrt{\frac{D^3}{\lambda}}\right)
```

The far field starts where the distance is at least one wavelength and beyond the Fraunhofer distance:

```math
d_\mathrm{F} = \frac{2 D^2}{\lambda}
```

If $`D`$ is smaller than $`0.71\,\lambda`$, λ decides. Otherwise $`2 D^2/\lambda`$ decides, for example 6.7 m for $`D`$ = 1 m at 1 GHz. Between the reactive near field and the far field, a large antenna has its radiating near field, where its pattern and gain do not apply yet. For a small antenna, the region between $`\lambda / 2\pi`$ and λ is a transition region. There, the far-field formulas give an estimate. For a short dipole, E is closer than H. For a loop, H is closer than E. All limits are rules of thumb with soft boundaries.

### Radiated emission

The field strength at the antenna follows from the receiver reading and everything between the antenna and the receiver:

```math
E\,[\text{dBµV/m}] = U\,[\text{dBµV}] + \mathrm{AF}\,[\text{dB/m}] + a_\mathrm{cable} + a_\mathrm{att} - g_\mathrm{preamp}
```

Here, $`a_\mathrm{cable}`$ and $`a_\mathrm{att}`$ are the losses of the cable and the attenuator and $`g_\mathrm{preamp}`$ is the gain of the preamplifier, all in dB at the measured frequency. AF is the factor of an E-field antenna. A loop antenna has a factor in dB(S/m) and gives the magnetic field instead.

### Noise floor

A resistor at the temperature $`T_0 = 290\,\mathrm{K}`$ delivers the noise power $`k T_0 B`$, which is −173.98 dBm per hertz. The receiver adds its noise figure NF. With a preamplifier in front, the noise figures combine with the Friis formula, all values linear:

```math
P_\mathrm{N}\,[\text{dBm}] = -173.98 + 10 \lg \frac{B}{\mathrm{Hz}} + \mathrm{NF}, \qquad
F = F_1 + \frac{F_2 - 1}{G_1}
```

For 120 kHz RBW and a noise figure of 10 dB, the noise floor is −113.2 dBm or −6.2 dBµV at 50 Ω. A loss in front of the chain, for example the cable from the antenna to the preamplifier, adds directly to the noise figure, because at 290 K a loss $`L`$ has the noise figure $`L`$.

$`B`$ is the noise bandwidth of the filter. The CISPR bandwidths of 200 Hz, 9 kHz, 120 kHz and 1 MHz are 6 dB bandwidths. For a Gaussian filter, the noise bandwidth is about 0.75 times the 6 dB bandwidth, so the real noise floor is about 1.2 dB lower. The exact value depends on the receiver. The result is RMS noise. Peak and quasi-peak detectors show more, and the linear average detector shows about 1 dB less.

### Antenna factor

The antenna factor follows from the effective aperture of the antenna:

```math
\mathrm{AF} = \frac{1}{\lambda} \sqrt{\frac{4\pi \cdot Z_0}{Z \cdot G}}
```

$`Z_0`$ is the free-space impedance, $`Z`$ the load impedance and $`G`$ the linear gain. AF assumes a plane wave from the main beam, matched polarization and an antenna matched to the load. At 50 Ω and with $`Z_0 = 120\pi\,\Omega`$, this becomes in dB:

```math
\mathrm{AF}\,[\mathrm{dB/m}] = 20 \lg \frac{f}{\mathrm{MHz}} - G\,[\mathrm{dBi}] - 29.77
```

### Mismatch

VSWR, return loss and the magnitude of the reflection coefficient $`|\Gamma|`$ describe the same mismatch. Thus:

```math
|\Gamma| = \frac{\mathrm{VSWR} - 1}{\mathrm{VSWR} + 1}, \qquad
\mathrm{RL} = -20 \lg |\Gamma|, \qquad
\mathrm{ML} = -10 \lg \left(1 - |\Gamma|^2\right)
```

Here, RL is the return loss and ML is the mismatch loss, both in dB.

The reflection coefficient itself follows from the load impedance $`Z = R + jX`$ and the line impedance $`Z_0`$:

```math
\Gamma = \frac{Z - Z_0}{Z + Z_0}
```

For a purely resistive load, the VSWR is simply the greater of the two resistances divided by the smaller one, so 25 Ω and 100 Ω on a 50 Ω line both give a VSWR of 2. For the same R, any reactance increases the mismatch: 50 + j25 Ω on 50 Ω gives a VSWR of 1.64.

The mismatch loss and the delivered power assume a matched source and a lossless line. If the source, or another second port, is not matched, the wave reflected at the load is reflected again and adds with an unknown phase. The wave at the load is the forward wave divided by $`1 - \Gamma_1 \Gamma_2`$ (Pozar, Microwave Engineering), so the power at the load lies within the mismatch uncertainty, relative to the power with a matched source:

```math
-20 \lg \left(1 + |\Gamma_1|\,|\Gamma_2|\right) \;\dots\; -20 \lg \left(1 - |\Gamma_1|\,|\Gamma_2|\right)
```

VSWR 1.5 and VSWR 2 give −0.56 dB to +0.60 dB. Application notes on power measurement often write $`20 \lg(1 \pm |\Gamma_1|\,|\Gamma_2|)`$. That is the range of $`|1 - \Gamma_1 \Gamma_2|^2`$ itself, which is in the denominator of the power, so its limits are the other way round. This is a common term in the uncertainty budget of an EMC measurement, for example between the receiver input and the antenna.

### L matching network

An L network with one series reactance $`X`$ and one shunt susceptance $`B`$ matches a load $`Z_L = R_L + jX_L`$ to the source resistance $`Z_0`$. The shunt element can sit across the load if $`R_L^2 + X_L^2 \ge Z_0 R_L`$, which is always true for $`R_L > Z_0`$:

```math
B = \frac{X_L \pm \sqrt{R_L / Z_0}\,\sqrt{R_L^2 + X_L^2 - Z_0 R_L}}{R_L^2 + X_L^2}, \qquad
X = \frac{1}{B} + \frac{X_L Z_0}{R_L} - \frac{Z_0}{B R_L}
```

The series element can sit at the load and the shunt element across the source if $`R_L \le Z_0`$. If both conditions hold, there are four solutions, except at the limits, where two of them are the same:

```math
X = \pm \sqrt{R_L (Z_0 - R_L)} - X_L, \qquad
B = \pm \frac{\sqrt{(Z_0 - R_L) / R_L}}{Z_0}
```

A positive $`X`$ is an inductor and a negative $`X`$ a capacitor. For $`B`$, it is the other way round. The formulas follow Pozar, Microwave Engineering, chapter 5.1. If $`R_L = Z_0`$, the series element alone can cancel the reactance.

Each match is exact only at the given frequency. The calculator shows the quality factor $`Q = |X_n| / R_n`$, where $`Z_n = R_n + jX_n`$ is the impedance at the node between the two elements. A solution with only one element has no such node, so the Q of the load is shown. For a resistive load, it is $`Q = \sqrt{R_\mathrm{high} / R_\mathrm{low} - 1}`$ (Bowick, RF Circuit Design). The higher $`Q`$, the narrower the match. L and C are lossless.

### Attenuator pad

A resistive attenuator with three resistors lowers the signal by $`A`$ in dB and stays matched to $`Z_0`$ on both sides. With the voltage ratio $`K = 10^{A/20}`$:

```math
\pi:\; R_s = Z_0 \frac{K^2 - 1}{2K}, \quad R_p = Z_0 \frac{K + 1}{K - 1}
\qquad\qquad
\mathrm{T}:\; R_s = Z_0 \frac{K - 1}{K + 1}, \quad R_p = Z_0 \frac{2K}{K^2 - 1}
```

For 10 dB at 50 Ω, the π pad has 71.2 Ω in series and 96.2 Ω to ground on each side. With standard resistor values, the attenuation and the input impedance deviate a little, which the calculator shows. Tolerance and parasitics are not included.

Between two different impedances $`Z_1`$ and $`Z_2`$, the resistors follow from the power ratio $`N = 10^{A/10}`$ (Reference Data for Radio Engineers):

```math
\mathrm{T}:\; R_p = \frac{2\sqrt{N Z_1 Z_2}}{N - 1}, \quad R_{s1} = Z_1 \frac{N + 1}{N - 1} - R_p
\qquad\qquad
\pi:\; R_s = \frac{N - 1}{2} \sqrt{\frac{Z_1 Z_2}{N}}, \quad \frac{1}{R_{p1}} = \frac{N + 1}{Z_1 (N - 1)} - \frac{1}{R_s}
```

$`R_{s2}`$ and $`R_{p2}`$ follow in the same way with $`Z_2`$. Such a pad needs more than the minimum loss $`20 \lg(\sqrt{r} + \sqrt{r - 1})`$ with $`r = Z_\mathrm{high} / Z_\mathrm{low}`$, for example 5.72 dB from 75 Ω to 50 Ω. With an input power, the calculator shows the power in each resistor. In a 10 dB π pad between equal impedances, the shunt resistor at the input takes about half of it. Below about 6 dB, the resistor in the middle takes the most. The calculator marks the one with the highest power.

### Trapezoid spectrum

A clock or PWM signal is described as a periodic trapezoid between 0 and the amplitude $`A`$, with the period $`T`$, the pulse width $`\tau`$ between the 50 % points and the rise time $`t_r`$ and the fall time $`t_f`$. For a signal between $`-A`$ and $`+A`$, the amplitude is $`2A`$. Here $`t_r`$ is the whole edge from 0 to 100 %. The calculator takes the 10–90 % rise time, as datasheets give it, and converts it with $`t_r = t_{10\text{–}90} / 0.8`$. This holds for a straight edge. For a rounded edge like the one of an RC, the spectrum above $`f_2`$ is up to about 3 dB higher. The whole edge can also be entered directly. With equal edges, the amplitude of the $`n`$-th harmonic is:

```math
c_n = 2A\,\frac{\tau}{T} \left|\frac{\sin(n\pi\tau/T)}{n\pi\tau/T}\right| \left|\frac{\sin(n\pi t_r/T)}{n\pi t_r/T}\right|
```

The harmonics stay below an envelope with two corner frequencies:

```math
f_1 = \frac{1}{\pi\tau}, \qquad f_2 = \frac{1}{\pi t_r}
```

A duty cycle $`D`$ gives the same harmonics as $`1 - D`$, because the inverted signal only differs in the DC value. So $`\tau`$ is the shorter of the pulse and the pause. Below $`f_1`$, the envelope is flat at $`2A\tau/T`$. Between $`f_1`$ and $`f_2`$, it falls with 20 dB per decade, and above $`f_2`$ with 40 dB per decade. Above $`f_2`$, a slower edge lowers the level by 20 dB per decade of rise time.

With a different fall time $`t_f`$, the harmonics follow from the derivative of the signal, a pulse on each edge. With $`s_r = \mathrm{sinc}(n\pi t_r/T)`$ and $`s_f = \mathrm{sinc}(n\pi t_f/T)`$:

```math
c_n = \frac{A}{n\pi} \left| s_r - s_f\, e^{-j 2\pi n \tau / T} \right|
```

For equal edges, this is the formula above. The faster edge sets $`f_2`$ of the envelope.

The amplitudes $`c_n`$ are peak values, while the calculator shows RMS values as a spectrum analyzer does, which are lower by 3.01 dB. This needs a resolution bandwidth below the clock frequency. With a wider one, several harmonics fall into the filter, and the analyzer shows more.

## Conventions

EE Calc follows the same rules, so both tools look and work alike.

- **Marked results:** A green, bold row with a "›" in front is the answer of the card, for example the needed amplifier power. A converter like the level converter has no single answer, so nothing is green there. The row that repeats the entered value is muted and tagged "input".
- **Labels:** An input shows its name and, if the hint or a formula of the card uses it, its symbol, for example "Inductance L". A fixed unit follows in brackets, for example "Cable loss (dB)". If a select box next to the field sets the unit, the label has none. "optional" goes last into the brackets. An index is lowered, as in f<sub>c</sub>. In the code, it is written with "_", as in "Corner f_c", and `SubscriptText` lowers it in labels and result tables. A hint is HTML and uses `<sub>` directly. Error messages are plain text, so they name the quantity in words.
- **Shared links:** The inputs use whole words in camelCase, for example `loadResistance`, and the unit of a field adds `Unit`, as in `frequencyUnit`. A select box stores the name of its option, for example `BandPass`. Symbols like `f` or `l` are not used, because they are ambiguous.

## Project structure

The formulas are separated from the user interface and placed in a class library without any dependencies. This serves testability, maintainability and reusability, because the formulas can be tested without a browser and used in other projects later.

```
src/
  RfCalc.Core/            formulas only, no dependencies
    Levels/               dB, level units and conversions, level sums, noise, modulation
    Lines/                wavelength, cables, reactance, rise time, decoupling capacitors
    Filters/              LC ladder filter, RC filter, EMI line filter, standard values
    Matching/             reflection, L matching network, attenuator pads
    Fields/               far field, field regions, path loss, antenna factor and gain
    Emission/             emission measurement, trapezoid spectrum
    Immunity/             radiated and conducted immunity test power
  RfCalc.Web/             Blazor WebAssembly user interface
    Cards/                one component per calculator
    Charts/               the charts and their common frequency axis
    Components/           shared parts of the cards: result tables, unit select boxes
    Inputs/               reading and formatting numbers, units
    Navigation/           catalog of the cards, jumps, links
    Sharing/              the inputs of a card in a shared link
    Layout/, Pages/       page frame, navigation bar, start page
    wwwroot/              own styles, scripts and index.html
tests/
  RfCalc.Core.Tests/      xUnit tests against known reference values
  RfCalc.Web.Tests/       bUnit tests that render every card
.github/workflows/        runs the tests, then publishes the app to GitHub Pages
```

The folders of RfCalc.Core follow the groups on the page. They all share the namespace `RfCalc.Core`, because the formulas are used together and a card often needs several groups. In RfCalc.Web, every folder is its own namespace.

The user interface only reads the inputs, calls the formulas in RfCalc.Core and formats the results.

The look comes from the shared [terminal style](https://github.com/yannick-korff/terminal-style), which other apps use as well. `index.html` loads it from https://yannick-korff.github.io/terminal-style/v1/terminal.css before the own `app.css`. The shared style holds the colors of both themes, the font, the header and footer, the cards, the input fields, the messages and the touch rules. `app.css` only holds what no other app needs, like the masonry layout, the navigation bar, the result tables and the charts. It uses the shared variables, for example `var(--accent)`.

On a wide screen, `js/masonry.js` places every card into the column that ends highest, so cards of different heights stack without gaps. Tall cards are marked with `isWide` in the catalog. They take two columns, and their content flows in two columns inside, so they get about half as high. The order of the cards stays the same, so a small gap can remain above a wide card.

## Development

The .NET 10 SDK is needed, in the version from `global.json` or a newer patch of it. The build on GitHub uses the same version. The app is started locally with:

```bash
dotnet run --project src/RfCalc.Web
```

Without an internet connection, the app starts without the shared style, because it is only loaded from GitHub Pages.

The unit tests are run with:

```bash
dotnet test RfCalc.slnx
```

The tests check the formulas against textbook values, for example 0 dBm at 50 Ω = 106.99 dBµV or VSWR 2 = 9.54 dB return loss.

A second test project renders every calculator card with bUnit. It checks that changed inputs come back from a shared link and that hostile values in a link, like `1e308` or `abc`, break no card. A new card is tested this way without writing a new test. A test of the page checks that every card has the title from the catalog as its heading.

## Deployment

Every push to the branch main runs the unit tests. If all tests pass, the app is built and published to GitHub Pages. Pull requests are tested, but not published.

The workflow is defined in `.github/workflows/pages.yml`. For the first deployment, GitHub Pages has to be enabled once in the repository under **Settings → Pages → Source: GitHub Actions**.

A change of the shared terminal style is published in its own repository and reaches this app without a new deployment, after up to 10 minutes of caching. A change that needs both, for example a new shared class that `app.css` builds on, is published in the terminal style first.

## Limitations

The calculations are textbook formulas for quick estimates. They do not replace calibrated measurements.

- **Free space:** Reflections, for example from the walls of a chamber, are not taken into account. The field strength calculator can add a ground reflection as the case where it doubles the field.
- **Near field:** The field-region warning in the field strength, path loss and radiated immunity calculators is a rule of thumb. Without the antenna size, it uses λ/2π and λ for a small antenna. With the antenna size $`D`$, the field strength and path loss calculators also use $`0.62\sqrt{D^3/\lambda}`$ and $`2D^2/\lambda`$. The radiated immunity calculator takes the antenna as small. For two antennas of similar size, a stricter far-field criterion may apply.
- **Cable presets:** The velocity factors are typical values. The exact value is given in the data sheet of the cable and can differ between manufacturers, especially for foam dielectrics.
- **Antenna factors:** For accredited measurements, the calibrated antenna factor and cable loss tables of the actual equipment are used instead of calculated values.
- **Free-space impedance:** In line with EMC practice, Z₀ = 120π Ω is used. The difference to the measured value of 376.73 Ω is below 0.01 dB.

## License

The project is published under the MIT License (see [LICENSE](LICENSE)).
