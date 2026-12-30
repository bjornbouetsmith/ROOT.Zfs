using System.Collections.Generic;
using ROOT.Zfs.Public.Data;
using ROOT.Zfs.Public.Data.Pools;

namespace ROOT.Zfs.Public.Arguments.Pool;

/// <summary>
/// Arguments for specifying a vdev when creating a pool
/// </summary>
public class VDevCreationArgs
{
    private const int MaxRaidzOrDraidDevices = 255;

    private readonly record struct VDevRule(
        int MinimumDevices,
        int? MaximumDevices,
        bool IsNormal,
        bool IsDraid,
        bool IsSingleGroupDirective);

    private static readonly Dictionary<VDevCreationType, VDevRule> _Rules = new()
    {
        { VDevCreationType.Mirror, new VDevRule(2, null, IsNormal: true, IsDraid: false, IsSingleGroupDirective: false) },
        { VDevCreationType.Raidz1, new VDevRule(2, MaxRaidzOrDraidDevices, IsNormal: true, IsDraid: false, IsSingleGroupDirective: false) },
        { VDevCreationType.Raidz2, new VDevRule(3, MaxRaidzOrDraidDevices, IsNormal: true, IsDraid: false, IsSingleGroupDirective: false) },
        { VDevCreationType.Raidz3, new VDevRule(4, MaxRaidzOrDraidDevices, IsNormal: true, IsDraid: false, IsSingleGroupDirective: false) },
        { VDevCreationType.DRaid1, new VDevRule(2, MaxRaidzOrDraidDevices, IsNormal: true, IsDraid: true, IsSingleGroupDirective: false) },
        { VDevCreationType.DRaid2, new VDevRule(3, MaxRaidzOrDraidDevices, IsNormal: true, IsDraid: true, IsSingleGroupDirective: false) },
        { VDevCreationType.DRaid3, new VDevRule(4, MaxRaidzOrDraidDevices, IsNormal: true, IsDraid: true, IsSingleGroupDirective: false) },
        { VDevCreationType.Cache, new VDevRule(1, null, IsNormal: false, IsDraid: false, IsSingleGroupDirective: true) },
        { VDevCreationType.Log, new VDevRule(1, null, IsNormal: false, IsDraid: false, IsSingleGroupDirective: true) },
        { VDevCreationType.Spare, new VDevRule(1, null, IsNormal: false, IsDraid: false, IsSingleGroupDirective: true) },
        { VDevCreationType.Dedup, new VDevRule(1, null, IsNormal: false, IsDraid: false, IsSingleGroupDirective: false) },
        { VDevCreationType.Special, new VDevRule(1, null, IsNormal: false, IsDraid: false, IsSingleGroupDirective: false) },
    };

    /// <summary>
    /// The type of vdev to create
    /// </summary>
    public VDevCreationType Type { get; set; }

    /// <summary>
    /// The list of devices that should be part of this vdev
    /// </summary>
    public IList<string> Devices { get; set; }

    /// <summary>
    /// Determines whether the specified vdev type is a normal data-bearing vdev
    /// </summary>
    /// <param name="type">The vdev creation type</param>
    /// <returns>true if the vdev type is a normal data vdev; false otherwise</returns>
    public static bool IsNormalVdev(VDevCreationType type)
    {
        return _Rules.TryGetValue(type, out var rule) && rule.IsNormal;
    }

    /// <summary>
    /// Determines whether the specified vdev type is an auxiliary/support vdev (<c>log</c>, <c>spare</c>, <c>cache</c>, <c>special</c>, or <c>dedup</c>)
    /// </summary>
    /// <param name="type">The vdev creation type</param>
    /// <returns>true if the vdev type is an auxiliary vdev; false otherwise</returns>
    public static bool IsAuxiliaryVdev(VDevCreationType type)
    {
        return _Rules.TryGetValue(type, out var rule) && !rule.IsNormal;
    }

    /// <summary>
    /// Determines whether the specified vdev type is a distributed RAID (<c>draid1</c>, <c>draid2</c>, or <c>draid3</c>) vdev
    /// </summary>
    /// <param name="type">The vdev creation type</param>
    /// <returns>true if the vdev type is a dRAID vdev; false otherwise</returns>
    public static bool IsDraid(VDevCreationType type)
    {
        return _Rules.TryGetValue(type, out var rule) && rule.IsDraid;
    }

    /// <summary>
    /// Determines whether OpenZFS allows the specified vdev directive keyword at most once per command (<c>log</c>, <c>spare</c>, or <c>cache</c>)
    /// </summary>
    /// <param name="type">The vdev creation type</param>
    /// <returns>true if only one group of this type is allowed per command; false otherwise</returns>
    public static bool IsSingleGroupDirective(VDevCreationType type)
    {
        return _Rules.TryGetValue(type, out var rule) && rule.IsSingleGroupDirective;
    }

    /// <summary>
    /// Gets the device count limits configured for a supported <see cref="VDevCreationType"/>
    /// </summary>
    /// <param name="type">The vdev creation type</param>
    /// <param name="minimumDevices">The minimum required device count</param>
    /// <param name="maximumDevices">The maximum supported device count, or null if unbounded</param>
    /// <returns>true if the vdev type is supported; false otherwise</returns>
    public static bool TryGetDeviceCountBounds(VDevCreationType type, out int minimumDevices, out int? maximumDevices)
    {
        if (_Rules.TryGetValue(type, out var rule))
        {
            minimumDevices = rule.MinimumDevices;
            maximumDevices = rule.MaximumDevices;
            return true;
        }

        minimumDevices = 0;
        maximumDevices = null;
        return false;
    }

    /// <summary>
    /// Converts this instance into what is required for zpool create
    /// </summary>
    public override string ToString()
    {
        return $"{Type.AsString()} {string.Join(' ', Devices)}";
    }

    /// <summary>
    /// Validates that the vdev arguments are correct and will not cause runtime errors when passed onto to zpool
    /// </summary>
    /// <param name="errors">The error messages if any</param>
    /// <returns>true if valid;false otherwise</returns>
    public virtual bool Validate(out IList<string> errors)
    {
        errors = null;
        VDevRule rule = default;
        var hasRule = Type.IsSupported() && _Rules.TryGetValue(Type, out rule);
        if (!hasRule)
        {
            errors ??= new List<string>();
            errors.Add($"Unsupported vdev type '{Type}'");
        }

        if ((Devices?.Count ?? 0) == 0)
        {
            errors ??= new List<string>();
            errors.Add("Please provide the proper amount of minimum devices");
            return false;
        }

        if (hasRule)
        {
            if (Devices.Count < rule.MinimumDevices)
            {
                errors ??= new List<string>();
                errors.Add(Type == VDevCreationType.Mirror
                    ? "Please provide at least two devices when creating a mirror"
                    : $"{Type} requires at least {rule.MinimumDevices} devices");
            }
            else if (rule.MaximumDevices.HasValue && Devices.Count > rule.MaximumDevices.Value)
            {
                errors ??= new List<string>();
                errors.Add($"{Type} supports at most {rule.MaximumDevices.Value} devices");
            }
        }

        foreach (var device in Devices)
        {
            Args.ValidateString(device, false, ref errors);
        }

        return errors == null;
    }
}
