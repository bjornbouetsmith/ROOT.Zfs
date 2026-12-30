using System.Collections.Generic;
using System.Linq;
using Xunit;
using ROOT.Zfs.Public.Arguments.Pool;
using ROOT.Zfs.Public.Data.Pools;

namespace ROOT.Zfs.Tests.Public.Arguments.Pool;

public class VDevCreationArgsTest
{
    [InlineData(VDevCreationType.Mirror, new[] { "/dev/sda", "/dev/sdb" }, "mirror /dev/sda /dev/sdb")]
    [InlineData(VDevCreationType.Raidz1, new[] { "/dev/sda", "/dev/sdb" }, "raidz1 /dev/sda /dev/sdb")]
    [InlineData(VDevCreationType.Raidz2, new[] { "/dev/sda", "/dev/sdb", "/dev/sdc" }, "raidz2 /dev/sda /dev/sdb /dev/sdc")]
    [InlineData(VDevCreationType.Raidz3, new[] { "/dev/sda", "/dev/sdb", "/dev/sdc", "/dev/sdd" }, "raidz3 /dev/sda /dev/sdb /dev/sdc /dev/sdd")]
    [InlineData(VDevCreationType.Cache, new[] { "/dev/sde" }, "cache /dev/sde")]
    [InlineData(VDevCreationType.Log, new[] { "/dev/sdf" }, "log /dev/sdf")]
    [InlineData(VDevCreationType.Spare, new[] { "/dev/sdg" }, "spare /dev/sdg")]
    [InlineData(VDevCreationType.Special, new[] { "/dev/sdh" }, "special /dev/sdh")]
    [InlineData(VDevCreationType.Dedup, new[] { "/dev/sdi" }, "dedup /dev/sdi")]
    [Theory]
    public void ToStringTest(VDevCreationType type, string[] devices, string expected)
    {
        var args = new VDevCreationArgs
        {
            Type = type,
            Devices = devices
        };

        Assert.Equal(expected, args.ToString());
    }

    [Fact]
    public void ValidateWithNullDevicesShouldFail()
    {
        var args = new VDevCreationArgs
        {
            Type = VDevCreationType.Mirror,
            Devices = null
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal(["Please provide the proper amount of minimum devices"], errors);
    }

    [Fact]
    public void ValidateWithEmptyDevicesShouldFail()
    {
        var args = new VDevCreationArgs
        {
            Type = VDevCreationType.Raidz1,
            Devices = []
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal(["Please provide the proper amount of minimum devices"], errors);
    }

    [Fact]
    public void ValidateMirrorWithOneDeviceShouldFail()
    {
        var args = new VDevCreationArgs
        {
            Type = VDevCreationType.Mirror,
            Devices = ["/dev/sda"]
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal(["Please provide at least two devices when creating a mirror"], errors);
    }

    [Fact]
    public void ValidateMirrorWithTwoDevicesShouldSucceed()
    {
        var args = new VDevCreationArgs
        {
            Type = VDevCreationType.Mirror,
            Devices = ["/dev/sda", "/dev/sdb"]
        };

        var valid = args.Validate(out var errors);

        Assert.True(valid);
        Assert.Null(errors);
    }

    [InlineData(VDevCreationType.Cache)]
    [InlineData(VDevCreationType.Log)]
    [InlineData(VDevCreationType.Spare)]
    [InlineData(VDevCreationType.Dedup)]
    [InlineData(VDevCreationType.Special)]
    [Theory]
    public void ValidateSingleDeviceTypesShouldSucceed(VDevCreationType type)
    {
        var args = new VDevCreationArgs
        {
            Type = type,
            Devices = ["/dev/sda"]
        };

        var valid = args.Validate(out var errors);

        Assert.True(valid);
        Assert.Null(errors);
    }

    [InlineData(VDevCreationType.Raidz1, 2)]
    [InlineData(VDevCreationType.Raidz2, 3)]
    [InlineData(VDevCreationType.Raidz3, 4)]
    [InlineData(VDevCreationType.DRaid1, 2)]
    [InlineData(VDevCreationType.DRaid2, 3)]
    [InlineData(VDevCreationType.DRaid3, 4)]
    [Theory]
    public void ValidateRaidzAndDraidBelowMinimumShouldFail(VDevCreationType type, int minimum)
    {
        var args = new VDevCreationArgs
        {
            Type = type,
            Devices = CreateDevices(minimum - 1)
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal([$"{type} requires at least {minimum} devices"], errors);
    }

    [InlineData(VDevCreationType.Raidz1, 2)]
    [InlineData(VDevCreationType.Raidz2, 3)]
    [InlineData(VDevCreationType.Raidz3, 4)]
    [InlineData(VDevCreationType.DRaid1, 2)]
    [InlineData(VDevCreationType.DRaid2, 3)]
    [InlineData(VDevCreationType.DRaid3, 4)]
    [Theory]
    public void ValidateRaidzAndDraidAtMinimumShouldSucceed(VDevCreationType type, int minimum)
    {
        var args = new VDevCreationArgs
        {
            Type = type,
            Devices = CreateDevices(minimum)
        };

        var valid = args.Validate(out var errors);

        Assert.True(valid);
        Assert.Null(errors);
    }

    [InlineData(VDevCreationType.Raidz1, 2)]
    [InlineData(VDevCreationType.Raidz2, 3)]
    [InlineData(VDevCreationType.Raidz3, 4)]
    [InlineData(VDevCreationType.DRaid1, 2)]
    [InlineData(VDevCreationType.DRaid2, 3)]
    [InlineData(VDevCreationType.DRaid3, 4)]
    [Theory]
    public void ValidateRaidzAndDraidAboveMinimumShouldSucceed(VDevCreationType type, int minimum)
    {
        var args = new VDevCreationArgs
        {
            Type = type,
            Devices = CreateDevices(minimum + 1)
        };

        var valid = args.Validate(out var errors);

        Assert.True(valid);
        Assert.Null(errors);
    }

    [InlineData(VDevCreationType.Raidz1)]
    [InlineData(VDevCreationType.Raidz2)]
    [InlineData(VDevCreationType.Raidz3)]
    [InlineData(VDevCreationType.DRaid1)]
    [InlineData(VDevCreationType.DRaid2)]
    [InlineData(VDevCreationType.DRaid3)]
    [Theory]
    public void ValidateRaidzAndDraidAtMaximum255DevicesShouldSucceed(VDevCreationType type)
    {
        var args = new VDevCreationArgs
        {
            Type = type,
            Devices = CreateDevices(255)
        };

        var valid = args.Validate(out var errors);

        Assert.True(valid);
        Assert.Null(errors);
    }

    [InlineData(VDevCreationType.Raidz1)]
    [InlineData(VDevCreationType.Raidz2)]
    [InlineData(VDevCreationType.Raidz3)]
    [InlineData(VDevCreationType.DRaid1)]
    [InlineData(VDevCreationType.DRaid2)]
    [InlineData(VDevCreationType.DRaid3)]
    [Theory]
    public void ValidateRaidzAndDraidAboveMaximum255DevicesShouldFail(VDevCreationType type)
    {
        var args = new VDevCreationArgs
        {
            Type = type,
            Devices = CreateDevices(256)
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal([$"{type} supports at most 255 devices"], errors);
    }

    [Fact]
    public void ValidateUnsupportedEnumValueShouldFailWithoutThrowing()
    {
        var unsupported = (VDevCreationType)(-999);
        var args = new VDevCreationArgs
        {
            Type = unsupported,
            Devices = ["/dev/sda"]
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal([$"Unsupported vdev type '{unsupported}'"], errors);
    }

    [InlineData(VDevCreationType.Mirror, true, false, false, false, 2, null)]
    [InlineData(VDevCreationType.Raidz1, true, false, false, false, 2, 255)]
    [InlineData(VDevCreationType.Raidz2, true, false, false, false, 3, 255)]
    [InlineData(VDevCreationType.Raidz3, true, false, false, false, 4, 255)]
    [InlineData(VDevCreationType.DRaid1, true, false, true, false, 2, 255)]
    [InlineData(VDevCreationType.DRaid2, true, false, true, false, 3, 255)]
    [InlineData(VDevCreationType.DRaid3, true, false, true, false, 4, 255)]
    [InlineData(VDevCreationType.Cache, false, true, false, true, 1, null)]
    [InlineData(VDevCreationType.Log, false, true, false, true, 1, null)]
    [InlineData(VDevCreationType.Spare, false, true, false, true, 1, null)]
    [InlineData(VDevCreationType.Dedup, false, true, false, false, 1, null)]
    [InlineData(VDevCreationType.Special, false, true, false, false, 1, null)]
    [Theory]
    public void ClassificationAndBoundsHelpersShouldMatchPerTypeRules(
        VDevCreationType type,
        bool isNormal,
        bool isAuxiliary,
        bool isDraid,
        bool isSingleGroup,
        int expectedMin,
        int? expectedMax)
    {
        Assert.Equal(isNormal, VDevCreationArgs.IsNormalVdev(type));
        Assert.Equal(isAuxiliary, VDevCreationArgs.IsAuxiliaryVdev(type));
        Assert.Equal(isDraid, VDevCreationArgs.IsDraid(type));
        Assert.Equal(isSingleGroup, VDevCreationArgs.IsSingleGroupDirective(type));
        Assert.True(VDevCreationArgs.TryGetDeviceCountBounds(type, out var min, out var max));
        Assert.Equal(expectedMin, min);
        Assert.Equal(expectedMax, max);
    }

    [Fact]
    public void ClassificationAndBoundsHelpersShouldReturnFalseForUnsupportedType()
    {
        const VDevCreationType unsupported = (VDevCreationType)(-999);
        Assert.False(VDevCreationArgs.IsNormalVdev(unsupported));
        Assert.False(VDevCreationArgs.IsAuxiliaryVdev(unsupported));
        Assert.False(VDevCreationArgs.IsDraid(unsupported));
        Assert.False(VDevCreationArgs.IsSingleGroupDirective(unsupported));
        Assert.False(VDevCreationArgs.TryGetDeviceCountBounds(unsupported, out _, out _));
    }

    [Fact]
    public void ValidateWithBlankDeviceShouldFail()
    {
        var args = new VDevCreationArgs
        {
            Type = VDevCreationType.Raidz1,
            Devices = [" ", "/dev/sdb"]
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal(["device cannot be empty"], errors);
    }

    [Fact]
    public void ValidateWithNullDeviceShouldFail()
    {
        var args = new VDevCreationArgs
        {
            Type = VDevCreationType.Spare,
            Devices = [null]
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal(["device cannot be empty"], errors);
    }

    [Fact]
    public void ValidateWithInvalidDeviceCharactersShouldFail()
    {
        var args = new VDevCreationArgs
        {
            Type = VDevCreationType.Spare,
            Devices = ["/dev/sda!"]
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal(["device contains invalid characters only '[0-9]|[a-z]|[A-Z]|_|-|/|:|.' is allowed"], errors);
    }

    [Fact]
    public void ValidateWithUrlEncodedDeviceShouldSucceed()
    {
        var args = new VDevCreationArgs
        {
            Type = VDevCreationType.Spare,
            Devices = ["%2Fdev%2Fsda"]
        };

        var valid = args.Validate(out var errors);

        Assert.True(valid);
        Assert.Null(errors);
    }

    [Fact]
    public void ValidateMirrorWithTooFewAndInvalidDevicesShouldReportBothErrors()
    {
        var args = new VDevCreationArgs
        {
            Type = VDevCreationType.Mirror,
            Devices = ["/dev/sda!"]
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal(
            [
                "Please provide at least two devices when creating a mirror",
                "device contains invalid characters only '[0-9]|[a-z]|[A-Z]|_|-|/|:|.' is allowed"
            ],
            errors);
    }

    private static IList<string> CreateDevices(int count)
    {
        return Enumerable.Range(0, count)
            .Select(i => i < 26 ? $"/dev/sd{(char)('a' + i)}" : $"/dev/disk{i}")
            .ToList();
    }
}
