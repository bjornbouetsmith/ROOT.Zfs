using System;
using System.Collections.Generic;
using ROOT.Zfs.Public.Data.Pools;

namespace ROOT.Zfs.Public.Arguments.Pool;

/// <summary>
/// Contains whats common between create pool and add device(s) to a poool
/// </summary>
public abstract class PoolAddCreateArgs : PoolNameArgs
{
    /// <inheritdoc />
    protected PoolAddCreateArgs(string command) : base(command)
    {
    }

    /// <summary>
    /// All the vdevs, spares, cache, logs etc.
    /// </summary>
    public IList<VDevCreationArgs> VDevs { get; set; }

    /// <summary>
    /// Validates that the pool creation arguments contains the minimum required information
    /// </summary>
    public override bool Validate(out IList<string> errors)
    {
        base.Validate(out errors);

        if (VDevs == null || VDevs.Count == 0)
        {
            errors ??= new List<string>();
            errors.Add("Please provide vdevs for the pool");
            return false;
        }

        var hasNormalVdev = false;
        HashSet<VDevCreationType> seenSingleGroupDirectives = null;
        HashSet<VDevCreationType> reportedDuplicateDirectives = null;
        HashSet<string> seenDevices = null;
        HashSet<string> reportedDuplicateDevices = null;

        foreach (var vdevArg in VDevs)
        {
            if (vdevArg == null)
            {
                errors ??= new List<string>();
                errors.Add("VDev entry cannot be null");
                continue;
            }

            if (IsNormalVdevType(vdevArg.Type))
            {
                hasNormalVdev = true;
            }

            if (IsSingleGroupDirectiveType(vdevArg.Type))
            {
                seenSingleGroupDirectives ??= new HashSet<VDevCreationType>();
                if (!seenSingleGroupDirectives.Add(vdevArg.Type))
                {
                    reportedDuplicateDirectives ??= new HashSet<VDevCreationType>();
                    if (reportedDuplicateDirectives.Add(vdevArg.Type))
                    {
                        errors ??= new List<string>();
                        errors.Add($"Only one {vdevArg.Type} vdev group is allowed per command");
                    }
                }
            }

            if (!vdevArg.Validate(out var vdevErrors))
            {
                errors ??= new List<string>();
                foreach (var error in vdevErrors)
                {
                    errors.Add(error);
                }
            }

            if (vdevArg.Devices != null)
            {
                foreach (var rawDevice in vdevArg.Devices)
                {
                    var decoded = Decode(rawDevice);
                    if (string.IsNullOrWhiteSpace(decoded))
                    {
                        continue;
                    }

                    seenDevices ??= new HashSet<string>(StringComparer.Ordinal);
                    if (!seenDevices.Add(decoded))
                    {
                        reportedDuplicateDevices ??= new HashSet<string>(StringComparer.Ordinal);
                        if (reportedDuplicateDevices.Add(decoded))
                        {
                            errors ??= new List<string>();
                            errors.Add($"Duplicate device '{decoded}' cannot be used multiple times");
                        }
                    }
                }
            }
        }

        if (!hasNormalVdev)
        {
            errors ??= new List<string>();
            errors.Add("At least one normal data vdev is required");
        }

        return errors == null;
    }

    private static bool IsNormalVdevType(VDevCreationType type)
    {
        return type is VDevCreationType.Mirror
            or VDevCreationType.Raidz1
            or VDevCreationType.Raidz2
            or VDevCreationType.Raidz3
            or VDevCreationType.DRaid1
            or VDevCreationType.DRaid2
            or VDevCreationType.DRaid3;
    }

    private static bool IsSingleGroupDirectiveType(VDevCreationType type)
    {
        return type is VDevCreationType.Log
            or VDevCreationType.Spare
            or VDevCreationType.Cache;
    }
}
