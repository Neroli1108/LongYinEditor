using System.Diagnostics;
using System.Runtime.InteropServices;
using LongYinEditor.Models;

namespace LongYinEditor.Services;

public class MemoryEditorService : IDisposable
{
    #region Win32 API

    private const uint PROCESS_ALL_ACCESS = 0x001F0FFF;
    private const uint PROCESS_VM_READ = 0x0010;
    private const uint PROCESS_VM_WRITE = 0x0020;
    private const uint PROCESS_VM_OPERATION = 0x0008;
    private const uint PROCESS_QUERY_INFORMATION = 0x0400;

    private const uint MEM_COMMIT = 0x1000;
    private const uint PAGE_READWRITE = 0x04;
    private const uint PAGE_EXECUTE_READWRITE = 0x40;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(nint hObject);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadProcessMemory(nint hProcess, nint lpBaseAddress, byte[] lpBuffer, int nSize, out int lpNumberOfBytesRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteProcessMemory(nint hProcess, nint lpBaseAddress, byte[] lpBuffer, int nSize, out int lpNumberOfBytesWritten);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern int VirtualQueryEx(nint hProcess, nint lpAddress, out MEMORY_BASIC_INFORMATION lpBuffer, int dwLength);

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORY_BASIC_INFORMATION
    {
        public nint BaseAddress;
        public nint AllocationBase;
        public uint AllocationProtect;
        public nint RegionSize;
        public uint State;
        public uint Protect;
        public uint Type;
    }

    #endregion

    private nint _processHandle;
    private Process? _gameProcess;
    private System.Timers.Timer? _refreshTimer;
    private System.Timers.Timer? _lockTimer;
    private readonly List<MemoryEntry> _entries = new();

    public bool IsAttached => _processHandle != nint.Zero && _gameProcess is { HasExited: false };
    public string? ProcessStatus { get; private set; }

    public event Action? OnValuesRefreshed;

    /// <summary>
    /// Attach to the running game process.
    /// </summary>
    public bool Attach()
    {
        Detach();

        var processes = Process.GetProcessesByName(GameConstants.ProcessName);
        if (processes.Length == 0)
        {
            ProcessStatus = "Game not found. Please start the game first.";
            return false;
        }

        _gameProcess = processes[0];

        try
        {
            _processHandle = OpenProcess(PROCESS_ALL_ACCESS, false, _gameProcess.Id);
            if (_processHandle == nint.Zero)
            {
                ProcessStatus = $"Failed to open process (Error: {Marshal.GetLastWin32Error()}). Try running as Administrator.";
                return false;
            }

            ProcessStatus = $"Attached to {GameConstants.ProcessName}.exe (PID: {_gameProcess.Id})";

            // Start refresh timer
            _refreshTimer = new System.Timers.Timer(1000);
            _refreshTimer.Elapsed += (_, _) => RefreshValues();
            _refreshTimer.Start();

            // Start lock timer (faster interval for locked values)
            _lockTimer = new System.Timers.Timer(100);
            _lockTimer.Elapsed += (_, _) => ApplyLockedValues();
            _lockTimer.Start();

            return true;
        }
        catch (Exception ex)
        {
            ProcessStatus = $"Error attaching: {ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// Detach from the game process.
    /// </summary>
    public void Detach()
    {
        _refreshTimer?.Stop();
        _refreshTimer?.Dispose();
        _refreshTimer = null;

        _lockTimer?.Stop();
        _lockTimer?.Dispose();
        _lockTimer = null;

        if (_processHandle != nint.Zero)
        {
            CloseHandle(_processHandle);
            _processHandle = nint.Zero;
        }

        _gameProcess = null;
        ProcessStatus = "Detached";
    }

    /// <summary>
    /// Read an integer value from memory at the specified address.
    /// </summary>
    public int ReadInt32(nint address)
    {
        var buffer = new byte[4];
        ReadProcessMemory(_processHandle, address, buffer, 4, out _);
        return BitConverter.ToInt32(buffer, 0);
    }

    /// <summary>
    /// Read a float value from memory.
    /// </summary>
    public float ReadFloat(nint address)
    {
        var buffer = new byte[4];
        ReadProcessMemory(_processHandle, address, buffer, 4, out _);
        return BitConverter.ToSingle(buffer, 0);
    }

    /// <summary>
    /// Read a long value from memory.
    /// </summary>
    public long ReadInt64(nint address)
    {
        var buffer = new byte[8];
        ReadProcessMemory(_processHandle, address, buffer, 8, out _);
        return BitConverter.ToInt64(buffer, 0);
    }

    /// <summary>
    /// Read a double value from memory.
    /// </summary>
    public double ReadDouble(nint address)
    {
        var buffer = new byte[8];
        ReadProcessMemory(_processHandle, address, buffer, 8, out _);
        return BitConverter.ToDouble(buffer, 0);
    }

    /// <summary>
    /// Read a pointer (IntPtr) from memory.
    /// </summary>
    public nint ReadPointer(nint address)
    {
        var buffer = new byte[8]; // 64-bit
        ReadProcessMemory(_processHandle, address, buffer, 8, out _);
        return (nint)BitConverter.ToInt64(buffer, 0);
    }

    /// <summary>
    /// Write an integer value to memory.
    /// </summary>
    public bool WriteInt32(nint address, int value)
    {
        var buffer = BitConverter.GetBytes(value);
        return WriteProcessMemory(_processHandle, address, buffer, 4, out _);
    }

    /// <summary>
    /// Write a float value to memory.
    /// </summary>
    public bool WriteFloat(nint address, float value)
    {
        var buffer = BitConverter.GetBytes(value);
        return WriteProcessMemory(_processHandle, address, buffer, 4, out _);
    }

    /// <summary>
    /// Write a long value to memory.
    /// </summary>
    public bool WriteInt64(nint address, long value)
    {
        var buffer = BitConverter.GetBytes(value);
        return WriteProcessMemory(_processHandle, address, buffer, 8, out _);
    }

    /// <summary>
    /// Write a double value to memory.
    /// </summary>
    public bool WriteDouble(nint address, double value)
    {
        var buffer = BitConverter.GetBytes(value);
        return WriteProcessMemory(_processHandle, address, buffer, 8, out _);
    }

    /// <summary>
    /// Write a value to the given entry based on its type.
    /// </summary>
    public bool WriteEntry(MemoryEntry entry, string value)
    {
        if (entry.Address == nint.Zero) return false;

        if (entry.ValueType == typeof(int) && int.TryParse(value, out var intVal))
            return WriteInt32(entry.Address, intVal);
        if (entry.ValueType == typeof(float) && float.TryParse(value, out var floatVal))
            return WriteFloat(entry.Address, floatVal);
        if (entry.ValueType == typeof(long) && long.TryParse(value, out var longVal))
            return WriteInt64(entry.Address, longVal);
        if (entry.ValueType == typeof(double) && double.TryParse(value, out var dblVal))
            return WriteDouble(entry.Address, dblVal);

        return false;
    }

    /// <summary>
    /// Read a value from memory for the given entry.
    /// </summary>
    public string ReadEntry(MemoryEntry entry)
    {
        if (entry.Address == nint.Zero) return "?";

        try
        {
            if (entry.ValueType == typeof(int))
                return ReadInt32(entry.Address).ToString();
            if (entry.ValueType == typeof(float))
                return ReadFloat(entry.Address).ToString("F2");
            if (entry.ValueType == typeof(long))
                return ReadInt64(entry.Address).ToString();
            if (entry.ValueType == typeof(double))
                return ReadDouble(entry.Address).ToString("F2");
        }
        catch { }

        return "?";
    }

    /// <summary>
    /// Resolve a pointer chain: base + offsets[0] -> +offsets[1] -> ... -> final address.
    /// </summary>
    public nint ResolvePointerChain(nint baseAddress, long[] offsets)
    {
        var addr = baseAddress;
        for (int i = 0; i < offsets.Length - 1; i++)
        {
            addr = ReadPointer(addr + (nint)offsets[i]);
            if (addr == nint.Zero) return nint.Zero;
        }
        return addr + (nint)offsets[^1];
    }

    /// <summary>
    /// Scan process memory for a 4-byte integer value. Returns first N matches.
    /// </summary>
    public List<nint> ScanForInt32(int value, int maxResults = 100)
    {
        var results = new List<nint>();
        if (!IsAttached) return results;

        var searchBytes = BitConverter.GetBytes(value);
        var address = nint.Zero;

        while (results.Count < maxResults)
        {
            var result = VirtualQueryEx(_processHandle, address, out var mbi, Marshal.SizeOf<MEMORY_BASIC_INFORMATION>());
            if (result == 0) break;

            if (mbi.State == MEM_COMMIT &&
                (mbi.Protect == PAGE_READWRITE || mbi.Protect == PAGE_EXECUTE_READWRITE))
            {
                var regionSize = (int)mbi.RegionSize;
                if (regionSize > 0 && regionSize < 100_000_000) // Skip huge regions
                {
                    var buffer = new byte[regionSize];
                    if (ReadProcessMemory(_processHandle, mbi.BaseAddress, buffer, regionSize, out var bytesRead) && bytesRead > 0)
                    {
                        for (int i = 0; i <= bytesRead - 4; i += 4)
                        {
                            if (buffer[i] == searchBytes[0] && buffer[i + 1] == searchBytes[1] &&
                                buffer[i + 2] == searchBytes[2] && buffer[i + 3] == searchBytes[3])
                            {
                                results.Add(mbi.BaseAddress + i);
                                if (results.Count >= maxResults) break;
                            }
                        }
                    }
                }
            }

            address = mbi.BaseAddress + mbi.RegionSize;
            if (address.ToInt64() < 0) break; // Overflow check
        }

        return results;
    }

    /// <summary>
    /// Scan for a float value in process memory.
    /// </summary>
    public List<nint> ScanForFloat(float value, float tolerance = 0.01f, int maxResults = 100)
    {
        var results = new List<nint>();
        if (!IsAttached) return results;

        var address = nint.Zero;

        while (results.Count < maxResults)
        {
            var result = VirtualQueryEx(_processHandle, address, out var mbi, Marshal.SizeOf<MEMORY_BASIC_INFORMATION>());
            if (result == 0) break;

            if (mbi.State == MEM_COMMIT &&
                (mbi.Protect == PAGE_READWRITE || mbi.Protect == PAGE_EXECUTE_READWRITE))
            {
                var regionSize = (int)mbi.RegionSize;
                if (regionSize > 0 && regionSize < 100_000_000)
                {
                    var buffer = new byte[regionSize];
                    if (ReadProcessMemory(_processHandle, mbi.BaseAddress, buffer, regionSize, out var bytesRead) && bytesRead > 0)
                    {
                        for (int i = 0; i <= bytesRead - 4; i += 4)
                        {
                            var readVal = BitConverter.ToSingle(buffer, i);
                            if (Math.Abs(readVal - value) <= tolerance)
                            {
                                results.Add(mbi.BaseAddress + i);
                                if (results.Count >= maxResults) break;
                            }
                        }
                    }
                }
            }

            address = mbi.BaseAddress + mbi.RegionSize;
            if (address.ToInt64() < 0) break;
        }

        return results;
    }

    /// <summary>
    /// Filter a previous scan result by re-checking which addresses now hold a new value.
    /// </summary>
    public List<nint> FilterScanInt32(List<nint> candidates, int newValue)
    {
        var results = new List<nint>();
        foreach (var addr in candidates)
        {
            var buffer = new byte[4];
            if (ReadProcessMemory(_processHandle, addr, buffer, 4, out _))
            {
                if (BitConverter.ToInt32(buffer, 0) == newValue)
                    results.Add(addr);
            }
        }
        return results;
    }

    /// <summary>
    /// Filter a previous float scan result.
    /// </summary>
    public List<nint> FilterScanFloat(List<nint> candidates, float newValue, float tolerance = 0.01f)
    {
        var results = new List<nint>();
        foreach (var addr in candidates)
        {
            var buffer = new byte[4];
            if (ReadProcessMemory(_processHandle, addr, buffer, 4, out _))
            {
                var val = BitConverter.ToSingle(buffer, 0);
                if (Math.Abs(val - newValue) <= tolerance)
                    results.Add(addr);
            }
        }
        return results;
    }

    public void RegisterEntries(IEnumerable<MemoryEntry> entries)
    {
        _entries.Clear();
        _entries.AddRange(entries);
    }

    private void RefreshValues()
    {
        if (!IsAttached) return;

        foreach (var entry in _entries)
        {
            if (entry.Address != nint.Zero)
                entry.CurrentValue = ReadEntry(entry);
        }

        OnValuesRefreshed?.Invoke();
    }

    private void ApplyLockedValues()
    {
        if (!IsAttached) return;

        foreach (var entry in _entries.Where(e => e.IsLocked && e.Address != nint.Zero))
        {
            WriteEntry(entry, entry.NewValue);
        }
    }

    public void Dispose()
    {
        Detach();
        GC.SuppressFinalize(this);
    }
}
