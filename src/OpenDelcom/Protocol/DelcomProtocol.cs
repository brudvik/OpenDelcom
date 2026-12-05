using System.Buffers.Binary;

namespace OpenDelcom.Protocol;

/// <summary>
/// Low-level encoder and decoder for the Delcom USB HID indicator protocol (generation 2, PID <c>0xB080</c>).
/// </summary>
/// <remarks>
/// <para>
/// Most applications should use <see cref="DelcomLight"/>, which wraps this class. Use
/// <see cref="DelcomProtocol"/> directly to send a command that <see cref="DelcomLight"/> does not cover,
/// through <see cref="DelcomLight.Execute"/> with a <see cref="Commands.SendReportCommand"/>.
/// </para>
/// <para>
/// All communication uses HID <em>feature reports</em>. A write command has this layout:
/// </para>
/// <list type="table">
///   <listheader><term>Byte</term><description>Meaning</description></listheader>
///   <item><term>0</term><description>Major command: <see cref="WriteCommand8"/> (8-byte report) or <see cref="WriteCommand16"/> (16-byte report). This is also the HID report ID.</description></item>
///   <item><term>1</term><description>Minor command, which selects the operation.</description></item>
///   <item><term>2</term><description>Data LSB, the first parameter.</description></item>
///   <item><term>3</term><description>Data MSB, the second parameter.</description></item>
///   <item><term>4–7</term><description>Data HID, extra parameters.</description></item>
///   <item><term>8–15</term><description>Data external, only in 16-byte reports.</description></item>
/// </list>
/// <para>
/// Reads use a GET_REPORT request where the report ID selects what to read
/// (<see cref="ReadPortsReportId"/> or <see cref="ReadFirmwareReportId"/>). The device returns raw data
/// starting at byte 0; it does not echo the report ID.
/// </para>
/// <para>See <c>docs/protocol.md</c> in the repository for the full description and its sources.</para>
/// </remarks>
public static class DelcomProtocol
{
    /// <summary>The USB vendor ID of Delcom Products Inc.</summary>
    public const ushort VendorId = 0x0FC5;

    /// <summary>The USB product ID of the generation 2 HID visual signal indicator.</summary>
    public const ushort ProductIdVisualIndicator = 0xB080;

    /// <summary>The HID usage page of the vendor-defined control collection.</summary>
    public const ushort ControlUsagePage = 0xFF00;

    /// <summary>The length in bytes of a long report and of the device's feature report buffer.</summary>
    public const int ReportLength = 16;

    /// <summary>The length in bytes of a short (8-byte) write report.</summary>
    public const int ShortReportLength = 8;

    /// <summary>Major command for an 8-byte write report.</summary>
    public const byte WriteCommand8 = 101;

    /// <summary>Major command for a 16-byte write report.</summary>
    public const byte WriteCommand16 = 102;

    /// <summary>Report ID that reads the firmware information (serial number, version, date).</summary>
    public const byte ReadFirmwareReportId = 10;

    /// <summary>Report ID that reads the port state (button, LEDs, flash enable).</summary>
    public const byte ReadPortsReportId = 100;

    /// <summary>Minor command: set and reset individual port 1 pins. LSB = pins to drive low (LED on), MSB = pins to drive high (LED off).</summary>
    public const byte MinorSetResetPort1 = 12;

    /// <summary>Minor command: enable or disable flash mode. LSB = pins to disable, MSB = pins to enable.</summary>
    public const byte MinorFlashControl = 20;

    /// <summary>Minor command for the flash duty cycle of port 1 pin 0. Add the pin number for pins 1 and 2. LSB = high (LED off) time, MSB = low (LED on) time.</summary>
    public const byte MinorDutyCycleBase = 21;

    /// <summary>Minor command: restart (synchronize) the flash timers of the pins in LSB, applying their phase delays.</summary>
    public const byte MinorSynchronizeFlash = 25;

    /// <summary>Minor command for the initial phase delay of port 1 pin 0. Add the pin number for pins 1 and 2. LSB = delay.</summary>
    public const byte MinorPhaseDelayBase = 26;

    /// <summary>Minor command: set LED power (PWM duty cycle, 0–100 %). LSB = pin mask, MSB = percent. Not supported by every firmware.</summary>
    public const byte MinorPower = 34;

    /// <summary>Minor command (16-byte report): control the buzzer, on models that have one.</summary>
    public const byte MinorBuzzer = 70;

    /// <summary>The number of LED pins on port 1 (green, red, yellow/blue).</summary>
    public const int LedPinCount = 3;

    /// <summary>The largest value of a one-byte time or delay parameter.</summary>
    public const int MaxUnits = byte.MaxValue;

    /// <summary>The lowest buzzer frequency in hertz (period of 255 × 256 µs).</summary>
    public const int MinBuzzerFrequency = 16;

    /// <summary>The highest buzzer frequency in hertz (period of 1 × 256 µs).</summary>
    public const int MaxBuzzerFrequency = 3906;

    /// <summary>
    /// The duration of one unit of the flash duty cycle and phase delay parameters with the
    /// default prescaler: about 12.8 ms. Measured on firmware version 64 (25 units ≈ 333 ms,
    /// 150 units ≈ 1.93 s), so the longest on or off time is about 3.26 s.
    /// </summary>
    public static readonly TimeSpan FlashTimeUnit = TimeSpan.FromMicroseconds(12_800);

    /// <summary>The duration of one unit of the buzzer on and off times: 50 ms.</summary>
    public static readonly TimeSpan BuzzerTimeUnit = TimeSpan.FromMilliseconds(50);

    /// <summary>The duration of one unit of the buzzer tone period: 256 µs.</summary>
    public static readonly TimeSpan BuzzerPeriodUnit = TimeSpan.FromMicroseconds(256);

    /// <summary>
    /// Creates an 8-byte write report (major command <see cref="WriteCommand8"/>).
    /// </summary>
    /// <param name="minor">The minor command.</param>
    /// <param name="lsb">The data LSB (byte 2).</param>
    /// <param name="msb">The data MSB (byte 3).</param>
    /// <param name="dataHid">Up to 4 optional bytes for bytes 4–7.</param>
    /// <returns>A new 8-byte report.</returns>
    /// <exception cref="ArgumentException"><paramref name="dataHid"/> is longer than 4 bytes.</exception>
    public static byte[] CreateShortCommand(byte minor, byte lsb, byte msb, ReadOnlySpan<byte> dataHid = default)
    {
        if (dataHid.Length > 4)
        {
            throw new ArgumentException("Data HID can hold at most 4 bytes.", nameof(dataHid));
        }

        var report = new byte[ShortReportLength];
        report[0] = WriteCommand8;
        report[1] = minor;
        report[2] = lsb;
        report[3] = msb;
        dataHid.CopyTo(report.AsSpan(4));
        return report;
    }

    /// <summary>
    /// Creates a 16-byte write report (major command <see cref="WriteCommand16"/>).
    /// </summary>
    /// <param name="minor">The minor command.</param>
    /// <param name="lsb">The data LSB (byte 2).</param>
    /// <param name="msb">The data MSB (byte 3).</param>
    /// <param name="dataHid">Up to 4 bytes for bytes 4–7.</param>
    /// <param name="dataExternal">Up to 8 bytes for bytes 8–15.</param>
    /// <returns>A new 16-byte report.</returns>
    /// <exception cref="ArgumentException">A data span is too long.</exception>
    public static byte[] CreateLongCommand(byte minor, byte lsb, byte msb, ReadOnlySpan<byte> dataHid, ReadOnlySpan<byte> dataExternal)
    {
        if (dataHid.Length > 4)
        {
            throw new ArgumentException("Data HID can hold at most 4 bytes.", nameof(dataHid));
        }

        if (dataExternal.Length > 8)
        {
            throw new ArgumentException("Data external can hold at most 8 bytes.", nameof(dataExternal));
        }

        var report = new byte[ReportLength];
        report[0] = WriteCommand16;
        report[1] = minor;
        report[2] = lsb;
        report[3] = msb;
        dataHid.CopyTo(report.AsSpan(4));
        dataExternal.CopyTo(report.AsSpan(8));
        return report;
    }

    /// <summary>
    /// Creates a command that turns LEDs on and off without touching the others (minor 12).
    /// </summary>
    /// <param name="turnOn">The colors to turn on (pins driven low).</param>
    /// <param name="turnOff">The colors to turn off (pins driven high).</param>
    /// <returns>The report.</returns>
    public static byte[] SetLeds(LightColors turnOn, LightColors turnOff) =>
        CreateShortCommand(MinorSetResetPort1, (byte)turnOn, (byte)turnOff);

    /// <summary>
    /// Creates a command that enables or disables flash mode per LED (minor 20).
    /// </summary>
    /// <param name="disable">The colors whose flashing stops.</param>
    /// <param name="enable">The colors that start flashing.</param>
    /// <returns>The report.</returns>
    public static byte[] SetFlashing(LightColors disable, LightColors enable) =>
        CreateShortCommand(MinorFlashControl, (byte)disable, (byte)enable);

    /// <summary>
    /// Creates a command that sets the flash duty cycle of one LED pin (minors 21–23).
    /// </summary>
    /// <param name="pin">The pin number, 0–2.</param>
    /// <param name="offUnits">How long the LED is off in each cycle, in <see cref="FlashTimeUnit"/> units.</param>
    /// <param name="onUnits">How long the LED is on in each cycle, in <see cref="FlashTimeUnit"/> units.</param>
    /// <returns>The report.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pin"/> is not 0, 1 or 2.</exception>
    public static byte[] SetDutyCycle(int pin, byte offUnits, byte onUnits)
    {
        ValidatePin(pin);
        return CreateShortCommand((byte)(MinorDutyCycleBase + pin), offUnits, onUnits);
    }

    /// <summary>
    /// Creates a command that sets the phase delay applied when a pin's flash timer is synchronized (minors 26–28).
    /// </summary>
    /// <param name="pin">The pin number, 0–2.</param>
    /// <param name="delayUnits">The delay in <see cref="FlashTimeUnit"/> units.</param>
    /// <returns>The report.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pin"/> is not 0, 1 or 2.</exception>
    public static byte[] SetPhaseDelay(int pin, byte delayUnits)
    {
        ValidatePin(pin);
        return CreateShortCommand((byte)(MinorPhaseDelayBase + pin), delayUnits, 0);
    }

    /// <summary>
    /// Creates a command that restarts the flash timers of the given LEDs together (minor 25).
    /// Each timer starts after its phase delay.
    /// </summary>
    /// <param name="colors">The colors to synchronize.</param>
    /// <returns>The report.</returns>
    public static byte[] SynchronizeFlashing(LightColors colors) =>
        CreateShortCommand(MinorSynchronizeFlash, (byte)colors, 0);

    /// <summary>
    /// Creates a command that sets LED power through pulse-width modulation (minor 34).
    /// </summary>
    /// <remarks>Not every firmware supports this command. Devices without support ignore it.</remarks>
    /// <param name="colors">The colors to change.</param>
    /// <param name="percent">The power level, 0–100.</param>
    /// <returns>The report.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="percent"/> is outside 0–100.</exception>
    public static byte[] SetPower(LightColors colors, int percent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(percent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percent, 100);
        return CreateShortCommand(MinorPower, (byte)colors, (byte)percent);
    }

    /// <summary>
    /// Creates a command that starts or stops the buzzer (16-byte report, minor 70).
    /// </summary>
    /// <param name="enable"><see langword="true"/> to start the buzzer, <see langword="false"/> to stop it.</param>
    /// <param name="periodUnits">The tone period in <see cref="BuzzerPeriodUnit"/> units (1–255). See <see cref="FrequencyToBuzzerPeriod"/>.</param>
    /// <param name="repeat">How many beeps to play, 1–255. 0 beeps until the buzzer is stopped.</param>
    /// <param name="onUnits">The length of each beep in <see cref="BuzzerTimeUnit"/> units.</param>
    /// <param name="offUnits">The pause between beeps in <see cref="BuzzerTimeUnit"/> units.</param>
    /// <returns>The report.</returns>
    public static byte[] SetBuzzer(bool enable, byte periodUnits, byte repeat, byte onUnits, byte offUnits) =>
        CreateLongCommand(MinorBuzzer, enable ? (byte)1 : (byte)0, periodUnits, default, [repeat, onUnits, offUnits]);

    /// <summary>
    /// Converts a buzzer frequency to the tone period parameter of <see cref="SetBuzzer"/>.
    /// </summary>
    /// <param name="frequencyHz">The frequency in hertz, <see cref="MinBuzzerFrequency"/>–<see cref="MaxBuzzerFrequency"/>.</param>
    /// <returns>The period in 256 µs units, rounded to the nearest supported value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The frequency is outside the supported range.</exception>
    public static byte FrequencyToBuzzerPeriod(int frequencyHz)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(frequencyHz, MinBuzzerFrequency);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(frequencyHz, MaxBuzzerFrequency);
        double period = 1.0 / (frequencyHz * BuzzerPeriodUnit.TotalSeconds);
        return (byte)Math.Clamp(Math.Round(period), 1, MaxUnits);
    }

    /// <summary>
    /// Converts a duration to a number of time units, rounding to the nearest unit.
    /// </summary>
    /// <param name="duration">The duration to convert.</param>
    /// <param name="unit">The length of one unit, such as <see cref="FlashTimeUnit"/>.</param>
    /// <param name="allowZero">Whether a result of 0 units is valid.</param>
    /// <param name="paramName">The parameter name used in exceptions.</param>
    /// <returns>The number of units, 0–255.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The duration does not fit in one byte of units.</exception>
    public static byte ToUnits(TimeSpan duration, TimeSpan unit, bool allowZero = false, string? paramName = null)
    {
        double units = Math.Round(duration / unit);
        double min = allowZero ? 0 : 1;
        if (units < min || units > MaxUnits)
        {
            throw new ArgumentOutOfRangeException(
                paramName ?? nameof(duration),
                duration,
                $"The duration must be between {unit * min} and {unit * MaxUnits}.");
        }

        return (byte)units;
    }

    /// <summary>
    /// Decodes the response to a <see cref="ReadPortsReportId"/> request.
    /// </summary>
    /// <param name="data">The raw response, at least 4 bytes.</param>
    /// <returns>The decoded port state.</returns>
    /// <exception cref="ArgumentException"><paramref name="data"/> is shorter than 4 bytes.</exception>
    public static PortState ParsePorts(ReadOnlySpan<byte> data)
    {
        if (data.Length < 4)
        {
            throw new ArgumentException("The port report must contain at least 4 bytes.", nameof(data));
        }

        return new PortState(data[0], data[1], data[2], data[3]);
    }

    /// <summary>
    /// Decodes the response to a <see cref="ReadFirmwareReportId"/> request.
    /// </summary>
    /// <remarks>
    /// Layout: bytes 0–3 serial number (little-endian), byte 4 version, byte 5 day, byte 6 month,
    /// byte 7 year since 2000.
    /// </remarks>
    /// <param name="data">The raw response, at least 8 bytes.</param>
    /// <returns>The decoded firmware information.</returns>
    /// <exception cref="ArgumentException"><paramref name="data"/> is shorter than 8 bytes.</exception>
    public static FirmwareInfo ParseFirmware(ReadOnlySpan<byte> data)
    {
        if (data.Length < 8)
        {
            throw new ArgumentException("The firmware report must contain at least 8 bytes.", nameof(data));
        }

        uint serial = BinaryPrimitives.ReadUInt32LittleEndian(data);
        byte version = data[4];
        int day = data[5];
        int month = data[6];
        int year = 2000 + data[7];

        DateOnly? date = month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)
            ? new DateOnly(year, month, day)
            : null;

        return new FirmwareInfo(serial, version, date);
    }

    /// <summary>Gets the port 1 pin numbers (0–2) of the given colors, lowest first.</summary>
    /// <param name="colors">The colors.</param>
    /// <returns>The pin numbers.</returns>
    public static IEnumerable<int> GetPins(LightColors colors)
    {
        for (int pin = 0; pin < LedPinCount; pin++)
        {
            if (((int)colors & (1 << pin)) != 0)
            {
                yield return pin;
            }
        }
    }

    private static void ValidatePin(int pin)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pin);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(pin, LedPinCount);
    }
}
