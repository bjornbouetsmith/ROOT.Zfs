using System;
using Xunit;
using ROOT.Zfs.Public.Arguments.Pool;
using ROOT.Zfs.Public.Data.Pools;

namespace ROOT.Zfs.Tests.Public.Arguments.Pool;

public class PoolCreateArgsTest
{
    private readonly ITestOutputHelper _output;

    public PoolCreateArgsTest(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void NameShouldBeSet()
    {
        var args = new PoolCreateArgs();

        var valid = args.Validate(out var errors);
        Assert.False(valid);

        Assert.Equal(2, errors.Count);
        Assert.Contains(errors, e => e.Contains("Name cannot be empty"));
        Assert.Contains(errors, e => e.Contains("Please provide vdevs"));
    }

    [Fact]
    public void VDevsMustBeSpecified()
    {
        var args = new PoolCreateArgs { PoolName = "tank" };

        var valid = args.Validate(out var errors);
        Assert.False(valid);
        var error = Assert.Single(errors);
        Assert.Contains("Please provide vdevs", error);

        args.VDevs = Array.Empty<VDevCreationArgs>();
        valid = args.Validate(out errors);
        Assert.False(valid);
        error = Assert.Single(errors);
        Assert.Contains("Please provide vdevs", error);
    }

    [Fact]
    public void AnyTypeOfVdevShouldRequireAtLeastOneDevice()
    {
        var args = new PoolCreateArgs
        {
            PoolName = "tank",
            VDevs =
            [
                new VDevCreationArgs
                {
                    Type = VDevCreationType.Mirror,
                }
            ]
        };
        var valid = args.Validate(out var errors);
        Assert.False(valid);
        _output.WriteLine(string.Join(Environment.NewLine, errors));
        var error = Assert.Single(errors);
        Assert.Contains("Please provide the proper amount of minimum", error);
    }

    [Fact]
    public void MirrorShouldRequireAtLeastTwoDevices()
    {
        var args = new PoolCreateArgs
        {
            PoolName = "tank",
            VDevs =
            [
                new VDevCreationArgs
                {
                    Type = VDevCreationType.Mirror,
                    Devices = ["/dev/sda"]
                }
            ]
        };
        var valid = args.Validate(out var errors);
        Assert.False(valid);
        _output.WriteLine(string.Join(Environment.NewLine, errors));
        var error = Assert.Single(errors);
        Assert.Contains("Please provide at least two devices", error);
    }

    [InlineData(VDevCreationType.Special)]
    [InlineData(VDevCreationType.Cache)]
    [InlineData(VDevCreationType.Spare)]
    [InlineData(VDevCreationType.Log)]
    [InlineData(VDevCreationType.Dedup)]
    [Theory]
    public void AuxiliaryOnlyPoolShouldFailValidation(VDevCreationType auxiliaryType)
    {
        var args = new PoolCreateArgs
        {
            PoolName = "tank",
            VDevs =
            [
                new VDevCreationArgs
                {
                    Type = auxiliaryType,
                    Devices = ["/dev/sda"]
                }
            ]
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        var error = Assert.Single(errors);
        Assert.Contains("At least one normal data vdev is required", error);
    }

    [Fact]
    public void NormalVdevWithSpecialDedupAndSingleDirectivesShouldSucceed()
    {
        var args = new PoolCreateArgs
        {
            PoolName = "tank",
            VDevs =
            [
                new VDevCreationArgs { Type = VDevCreationType.Mirror, Devices = ["/dev/sda", "/dev/sdb"] },
                new VDevCreationArgs { Type = VDevCreationType.Special, Devices = ["/dev/sdc"] },
                new VDevCreationArgs { Type = VDevCreationType.Dedup, Devices = ["/dev/sdd"] },
                new VDevCreationArgs { Type = VDevCreationType.Log, Devices = ["/dev/sde"] },
                new VDevCreationArgs { Type = VDevCreationType.Cache, Devices = ["/dev/sdf"] },
                new VDevCreationArgs { Type = VDevCreationType.Spare, Devices = ["/dev/sdg"] }
            ]
        };

        var valid = args.Validate(out var errors);

        Assert.True(valid);
        Assert.Null(errors);
    }

    [InlineData(VDevCreationType.Log)]
    [InlineData(VDevCreationType.Spare)]
    [InlineData(VDevCreationType.Cache)]
    [Theory]
    public void MultipleSingleGroupDirectivesShouldFailValidation(VDevCreationType directiveType)
    {
        var args = new PoolCreateArgs
        {
            PoolName = "tank",
            VDevs =
            [
                new VDevCreationArgs { Type = VDevCreationType.Mirror, Devices = ["/dev/sda", "/dev/sdb"] },
                new VDevCreationArgs { Type = directiveType, Devices = ["/dev/sdc"] },
                new VDevCreationArgs { Type = directiveType, Devices = ["/dev/sdd"] }
            ]
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        var error = Assert.Single(errors);
        Assert.Equal($"Only one {directiveType} vdev group is allowed per command", error);
    }

    [Fact]
    public void NullVDevEntryShouldReportValidationErrorWithoutThrowing()
    {
        var args = new PoolCreateArgs
        {
            PoolName = "tank",
            VDevs =
            [
                new VDevCreationArgs { Type = VDevCreationType.Mirror, Devices = ["/dev/sda", "/dev/sdb"] },
                null
            ]
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        var error = Assert.Single(errors);
        Assert.Equal("VDev entry cannot be null", error);
    }

    [Fact]
    public void DuplicateDevicePathsAcrossVDevsShouldFailValidationAndAggregateErrors()
    {
        var args = new PoolCreateArgs
        {
            PoolName = "tank",
            VDevs =
            [
                new VDevCreationArgs { Type = VDevCreationType.Mirror, Devices = ["/dev/sda"] },
                new VDevCreationArgs { Type = VDevCreationType.Spare, Devices = ["%2Fdev%2Fsda"] }
            ]
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Contains("Please provide at least two devices when creating a mirror", errors);
        Assert.Contains("Duplicate device '/dev/sda' cannot be used multiple times", errors);
    }
}
