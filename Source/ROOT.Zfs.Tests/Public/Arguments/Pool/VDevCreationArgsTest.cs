using System;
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
    [InlineData(VDevCreationType.DRaid1)]
    [InlineData(VDevCreationType.DRaid2)]
    [InlineData(VDevCreationType.DRaid3)]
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
    [Theory]
    public void ValidateRaidzBelowMinimumShouldFail(VDevCreationType type, int minimum)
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
    [Theory]
    public void ValidateRaidzAtMinimumShouldSucceed(VDevCreationType type, int minimum)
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
    [Theory]
    public void ValidateRaidzAboveMinimumShouldSucceed(VDevCreationType type, int minimum)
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
        return Enumerable.Range(0, count).Select(i => $"/dev/sd{(char)('a' + i)}").ToList();
    }
}
