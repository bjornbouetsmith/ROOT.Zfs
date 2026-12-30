using Xunit;
using ROOT.Zfs.Public.Arguments.Pool;
using ROOT.Zfs.Public.Data.Pools;

namespace ROOT.Zfs.Tests.Public.Arguments.Pool;

public class DraigVDevCreationArgsTest
{
    [Fact]
    public void ToStringTest()
    {
        var args = new DraigVDevCreationArgs
        {
            Type = VDevCreationType.DRaid1,
            DraidArgs = new DraidArgs
            {
                DataDevices = 4,
                Children = 6,
                Spares = 5
            },
            Devices = ["/dev/sda", "/dev/sdb"]
        };

        Assert.Equal("draid1:4d:6c:5s /dev/sda /dev/sdb", args.ToString());
    }

    [Fact]
    public void ValidateShouldUseInheritedValidation()
    {
        var args = new DraigVDevCreationArgs
        {
            Type = VDevCreationType.DRaid1,
            DraidArgs = new DraidArgs
            {
                DataDevices = 4,
                Children = 6,
                Spares = 5
            },
            Devices = ["/dev/sda"]
        };

        var valid = args.Validate(out var errors);

        Assert.True(valid);
        Assert.Null(errors);
    }

    [Fact]
    public void ValidateWithNoDevicesShouldFail()
    {
        var args = new DraigVDevCreationArgs
        {
            Type = VDevCreationType.DRaid1,
            DraidArgs = new DraidArgs(),
            Devices = []
        };

        var valid = args.Validate(out var errors);

        Assert.False(valid);
        Assert.Equal(["Please provide the proper amount of minimum devices"], errors);
    }
}
