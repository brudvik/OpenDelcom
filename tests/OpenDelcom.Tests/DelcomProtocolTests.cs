using OpenDelcom.Protocol;

namespace OpenDelcom.Tests;

/// <summary>Byte-level tests of the protocol encoder and decoder. Expected values come from hardware captures.</summary>
public class DelcomProtocolTests
{
    [Fact]
    public void SetLeds_EncodesMinor12WithOnMaskInLsbAndOffMaskInMsb()
    {
        byte[] report = DelcomProtocol.SetLeds(LightColors.Green, LightColors.Red | LightColors.Yellow);

        Assert.Equal(new byte[] { 101, 12, 0x01, 0x06, 0, 0, 0, 0 }, report);
    }

    [Fact]
    public void SetFlashing_EncodesDisableMaskThenEnableMask()
    {
        Assert.Equal(new byte[] { 101, 20, 0x05, 0x02, 0, 0, 0, 0 }, DelcomProtocol.SetFlashing(LightColors.Green | LightColors.Yellow, LightColors.Red));
    }

    [Theory]
    [InlineData(0, 21)]
    [InlineData(1, 22)]
    [InlineData(2, 23)]
    public void SetDutyCycle_UsesMinorPerPinWithOffTimeInLsb(int pin, byte minor)
    {
        Assert.Equal(new byte[] { 101, minor, 150, 50, 0, 0, 0, 0 }, DelcomProtocol.SetDutyCycle(pin, offUnits: 150, onUnits: 50));
    }

    [Fact]
    public void SetDutyCycle_RejectsInvalidPin()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DelcomProtocol.SetDutyCycle(3, 1, 1));
    }

    [Fact]
    public void SetPhaseDelay_UsesMinor26PlusPin()
    {
        Assert.Equal(new byte[] { 101, 28, 40, 0, 0, 0, 0, 0 }, DelcomProtocol.SetPhaseDelay(2, 40));
    }

    [Fact]
    public void SetBuzzer_UsesSixteenByteReportWithTimingInDataExternal()
    {
        byte[] report = DelcomProtocol.SetBuzzer(true, periodUnits: 4, repeat: 3, onUnits: 2, offUnits: 1);

        Assert.Equal(new byte[] { 102, 70, 1, 4, 0, 0, 0, 0, 3, 2, 1, 0, 0, 0, 0, 0 }, report);
    }

    [Fact]
    public void SetPower_RejectsPercentAbove100()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DelcomProtocol.SetPower(LightColors.Red, 101));
    }

    [Theory]
    [InlineData(1000, 4)]
    [InlineData(2000, 2)]
    [InlineData(3906, 1)]
    [InlineData(16, 244)]
    public void FrequencyToBuzzerPeriod_RoundsToNearest256MicrosecondUnit(int hz, byte expected)
    {
        Assert.Equal(expected, DelcomProtocol.FrequencyToBuzzerPeriod(hz));
    }

    [Theory]
    [InlineData(15)]
    [InlineData(4000)]
    public void FrequencyToBuzzerPeriod_RejectsOutOfRange(int hz)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DelcomProtocol.FrequencyToBuzzerPeriod(hz));
    }

    [Fact]
    public void ToUnits_RoundsToNearestUnit()
    {
        Assert.Equal(20, DelcomProtocol.ToUnits(TimeSpan.FromMilliseconds(256), DelcomProtocol.FlashTimeUnit));
    }

    [Fact]
    public void ToUnits_RejectsZeroUnlessAllowed()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DelcomProtocol.ToUnits(TimeSpan.Zero, DelcomProtocol.BuzzerTimeUnit));
        Assert.Equal(0, DelcomProtocol.ToUnits(TimeSpan.Zero, DelcomProtocol.BuzzerTimeUnit, allowZero: true));
    }

    [Fact]
    public void ToUnits_RejectsMoreThan255Units()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DelcomProtocol.ToUnits(TimeSpan.FromSeconds(4), DelcomProtocol.FlashTimeUnit));
    }

    [Fact]
    public void ParseFirmware_DecodesRealDeviceResponse()
    {
        // Captured from a real indicator (serial 196314, firmware 64, 22 March 2021).
        byte[] response = [0xDA, 0xFE, 0x02, 0x00, 0x40, 0x16, 0x03, 0x15, 0, 0, 0, 0, 0, 0, 0, 0];

        FirmwareInfo info = DelcomProtocol.ParseFirmware(response);

        Assert.Equal(196314u, info.SerialNumber);
        Assert.Equal(64, info.Version);
        Assert.Equal(new DateOnly(2021, 3, 22), info.Date);
    }

    [Fact]
    public void ParseFirmware_ReturnsNullDateForInvalidDate()
    {
        Assert.Null(DelcomProtocol.ParseFirmware(new byte[8]).Date);
    }

    [Fact]
    public void ParsePorts_DecodesActiveLowBits()
    {
        PortState state = DelcomProtocol.ParsePorts([0x7E, 0xFA, 0x00, 0x00]);

        Assert.True(state.IsButtonPressed);
        Assert.Equal(LightColors.Green | LightColors.Yellow, state.LitColors);
    }

    [Fact]
    public void GetPins_ReturnsPinNumbersInOrder()
    {
        Assert.Equal([0, 2], DelcomProtocol.GetPins(LightColors.Green | LightColors.Yellow));
    }
}
