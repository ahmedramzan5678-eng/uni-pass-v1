using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace UniPass.Local
{
    // Only the launcher owns this non-inheritable handle. Closing the terminal also
    // closes the handle, even when PowerShell cannot run its finally block.
    public sealed class ChildJob : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Limits
        {
            public long ProcessTime, JobTime;
            public uint Flags;
            public UIntPtr MinWorkingSet, MaxWorkingSet;
            public uint MaxActive;
            public UIntPtr Affinity;
            public uint Priority, Scheduling;
            public ulong ReadOps, WriteOps, OtherOps, ReadBytes, WriteBytes, OtherBytes;
            public UIntPtr ProcessMemory, JobMemory, PeakProcess, PeakJob;
        }

        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern SafeFileHandle CreateJobObject(IntPtr securityAttributes, string name);
        [DllImport("kernel32.dll", SetLastError=true)]
        static extern bool SetInformationJobObject(SafeFileHandle handle, int info, ref Limits limits, uint size);
        [DllImport("kernel32.dll", SetLastError=true)]
        static extern bool AssignProcessToJobObject(SafeFileHandle handle, SafeProcessHandle process);

        readonly SafeFileHandle job;
        public ChildJob()
        {
            job=CreateJobObject(IntPtr.Zero,null);
            if(job.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
            var limits=new Limits { Flags=0x2000 }; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
            if(!SetInformationJobObject(job,9,ref limits,(uint)Marshal.SizeOf<Limits>()))
            {
                int error=Marshal.GetLastWin32Error();
                job.Dispose();
                throw new Win32Exception(error);
            }
        }
        public void Track(Process process)
        {
            if(!AssignProcessToJobObject(job,process.SafeHandle))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        public void Dispose() => job.Dispose();
    }
}
