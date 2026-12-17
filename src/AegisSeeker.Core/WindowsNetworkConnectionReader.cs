using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace AegisSeeker.Core;

[SupportedOSPlatform("windows")]
public sealed class WindowsNetworkConnectionReader
{
    private const int AddressFamilyIpv4 = 2;
    private const int ErrorInsufficientBuffer = 122;
    private const int TcpTableOwnerPidAll = 5;
    private const int UdpTableOwnerPid = 1;
    private const int MaximumConnectionRows = 10_000;

    public IReadOnlyList<ProcessConnection> ReadConnections(DateTimeOffset? capturedAt = null)
    {
        var observedAt = (capturedAt ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var connections = new List<ProcessConnection>();
        ReadTcpConnections(observedAt, connections);
        ReadUdpEndpoints(observedAt, connections);
        var metadataCache = new Dictionary<int, ProcessMetadata>();
        return connections
            .Select(connection => AddProcessMetadata(connection, metadataCache))
            .OrderBy(connection => connection.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(connection => connection.Protocol)
            .ThenBy(connection => connection.LocalEndpoint, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static ProcessConnection AddProcessMetadata(
        ProcessConnection connection,
        IDictionary<int, ProcessMetadata> cache)
    {
        if (!cache.TryGetValue(connection.ProcessId, out var metadata))
        {
            metadata = ReadProcessMetadata(connection.ProcessId);
            cache.Add(connection.ProcessId, metadata);
        }

        return connection with
        {
            ExecutablePath = metadata.Path,
            FileCompany = metadata.Company,
            ProcessStartedAt = metadata.StartedAt
        };
    }

    private static ProcessMetadata ReadProcessMetadata(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            var startedAt = ReadProcessStartedAt(process);
            var path = ReadExecutablePath(process);
            var company = ReadFileCompany(path);
            return new ProcessMetadata(path, company, startedAt);
        }
        catch (ArgumentException)
        {
            return new ProcessMetadata(null, null, null);
        }
        catch (InvalidOperationException)
        {
            return new ProcessMetadata(null, null, null);
        }
        catch (Win32Exception)
        {
            return new ProcessMetadata(null, null, null);
        }
    }

    private static DateTimeOffset? ReadProcessStartedAt(Process process)
    {
        try
        {
            return new DateTimeOffset(process.StartTime);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? ReadExecutablePath(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? ReadFileCompany(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            var company = FileVersionInfo.GetVersionInfo(path).CompanyName;
            return string.IsNullOrWhiteSpace(company) ? null : company;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void ReadTcpConnections(DateTimeOffset observedAt, ICollection<ProcessConnection> connections)
    {
        var rowSize = Marshal.SizeOf<TcpRowOwnerPid>();
        var buffer = ReadTableBuffer(
            GetExtendedTcpTable,
            TcpTableOwnerPidAll,
            rowSize);
        var processNames = new Dictionary<int, string>();

        try
        {
            var count = ReadRowCount(buffer, MaximumConnectionRows);
            for (var index = 0; index < count; index++)
            {
                var row = Marshal.PtrToStructure<TcpRowOwnerPid>(IntPtr.Add(buffer, sizeof(uint) + index * rowSize));
                var state = row.State is >= (uint)TcpConnectionState.Closed and <= (uint)TcpConnectionState.DeleteTcb
                    ? (TcpConnectionState)row.State
                    : TcpConnectionState.DeleteTcb;
                var direction = SecurityPostureAdvisor.ClassifyDirection(state);
                var processId = checked((int)row.ProcessId);
                var remote = row.RemoteAddress == 0
                    ? "*:*"
                    : FormatEndpoint(row.RemoteAddress, row.RemotePort);
                connections.Add(new ProcessConnection(
                    observedAt,
                    GetProcessName(row.ProcessId, processNames),
                    processId,
                    ConnectionProtocol.Tcp,
                    direction,
                    FormatEndpoint(row.LocalAddress, row.LocalPort),
                    remote,
                    state.ToString(),
                    SecurityPostureAdvisor.DescribeDirection(direction)));
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static void ReadUdpEndpoints(DateTimeOffset observedAt, ICollection<ProcessConnection> connections)
    {
        var rowSize = Marshal.SizeOf<UdpRowOwnerPid>();
        var buffer = ReadTableBuffer(
            GetExtendedUdpTable,
            UdpTableOwnerPid,
            rowSize);
        var processNames = new Dictionary<int, string>();

        try
        {
            var count = ReadRowCount(buffer, MaximumConnectionRows);
            for (var index = 0; index < count; index++)
            {
                var row = Marshal.PtrToStructure<UdpRowOwnerPid>(IntPtr.Add(buffer, sizeof(uint) + index * rowSize));
                var processId = checked((int)row.ProcessId);
                connections.Add(new ProcessConnection(
                    observedAt,
                    GetProcessName(row.ProcessId, processNames),
                    processId,
                    ConnectionProtocol.Udp,
                    ConnectionDirection.DirectionUnknown,
                    FormatEndpoint(row.LocalAddress, row.LocalPort),
                    "Not provided by the Windows UDP endpoint table",
                    "Endpoint",
                    SecurityPostureAdvisor.DescribeDirection(ConnectionDirection.DirectionUnknown)));
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static IntPtr ReadTableBuffer(TableQuery query, int tableClass, int rowSize)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            uint bufferSize = 0;
            var result = query(IntPtr.Zero, ref bufferSize, false, AddressFamilyIpv4, tableClass, 0);
            if (result != ErrorInsufficientBuffer && result != 0)
            {
                throw new Win32Exception(result);
            }

            var maximumBufferSize = sizeof(uint) + (long)MaximumConnectionRows * rowSize;
            if (bufferSize > maximumBufferSize)
            {
                throw new InvalidOperationException("The Windows connection table exceeded the supported snapshot size.");
            }

            var buffer = Marshal.AllocHGlobal(checked((int)Math.Max(bufferSize, sizeof(uint))));
            result = query(buffer, ref bufferSize, false, AddressFamilyIpv4, tableClass, 0);
            if (result == 0)
            {
                return buffer;
            }

            Marshal.FreeHGlobal(buffer);
            if (result != ErrorInsufficientBuffer)
            {
                throw new Win32Exception(result);
            }
        }

        throw new Win32Exception(ErrorInsufficientBuffer, "The Windows connection table kept changing while it was read.");
    }

    private static int ReadRowCount(IntPtr buffer, int maximumRows)
    {
        var count = Marshal.ReadInt32(buffer);
        if (count < 0 || count > maximumRows)
        {
            throw new InvalidOperationException("The Windows connection table returned an invalid row count.");
        }

        return count;
    }

    private static string FormatEndpoint(uint address, uint port)
    {
        var ipAddress = new IPAddress(BitConverter.GetBytes(address));
        var hostOrderPort = unchecked((ushort)IPAddress.NetworkToHostOrder((short)(port & ushort.MaxValue)));
        return $"{ipAddress}:{hostOrderPort}";
    }

    private static string GetProcessName(uint processId, IDictionary<int, string> cache)
    {
        var id = checked((int)processId);
        if (cache.TryGetValue(id, out var cachedName))
        {
            return cachedName;
        }

        var processName = ReadProcessName(id);
        cache.Add(id, processName);
        return processName;
    }

    private static string ReadProcessName(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch (ArgumentException)
        {
            return "Process no longer available";
        }
        catch (InvalidOperationException)
        {
            return "Process no longer available";
        }
        catch (Win32Exception)
        {
            return "Process name unavailable";
        }
    }

    private delegate int TableQuery(
        IntPtr table,
        ref uint size,
        [MarshalAs(UnmanagedType.Bool)] bool order,
        int addressFamily,
        int tableClass,
        uint reserved);

    private sealed record ProcessMetadata(
        string? Path,
        string? Company,
        DateTimeOffset? StartedAt);

    [StructLayout(LayoutKind.Sequential)]
    private struct TcpRowOwnerPid
    {
        public uint State;
        public uint LocalAddress;
        public uint LocalPort;
        public uint RemoteAddress;
        public uint RemotePort;
        public uint ProcessId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct UdpRowOwnerPid
    {
        public uint LocalAddress;
        public uint LocalPort;
        public uint ProcessId;
    }

    [DllImport("iphlpapi.dll", SetLastError = true)]
    private static extern int GetExtendedTcpTable(
        IntPtr table,
        ref uint size,
        [MarshalAs(UnmanagedType.Bool)] bool order,
        int addressFamily,
        int tableClass,
        uint reserved);

    [DllImport("iphlpapi.dll", SetLastError = true)]
    private static extern int GetExtendedUdpTable(
        IntPtr table,
        ref uint size,
        [MarshalAs(UnmanagedType.Bool)] bool order,
        int addressFamily,
        int tableClass,
        uint reserved);
}
